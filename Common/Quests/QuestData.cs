using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.ID;

namespace RPGLeveling.Common.Quests
{
	public enum QuestKind : byte { Fetch, Kill, Explore }

	/// <summary>When a quest can be offered. The order is also the reward tier (coins).</summary>
	public enum QuestStage : byte { Start, PostEye, PostEvil, PostSkeletron, PostQueenBee, PostGoblins, PostPirates, PostFrost, Hardmode, PostMech, PostPlantera, PostGolem }

	/// <summary>Extra rules for kill quests.</summary>
	[Flags]
	public enum KillRule : ushort { None = 0, NoPotion = 1, BelowHalfLife = 2, WithGun = 4, WithExplosive = 8, OneNight = 16, Party = 32, BloodMoon = 64, NewBestiary = 128, Night = 256 }

	public class QuestDef
	{
		public string Id;
		public int[] Requesters;
		/// <summary>Who asks, as one type (all town pets count as one asker, and so do all town slimes).</summary>
		public int Asker => Requesters[0];
		public QuestStage Stage;
		public QuestKind Kind;
		public bool Hard;
		public string Objective, Voice;

		// Fetch: any one option, and every requirement of that option. A requirement accepts any of its items.
		public readonly List<List<(int[] Items, int Count, string Name)>> Options = new() { new() };
		public int CoinCost; // copper, for "bring coins" quests

		// Kill and Explore
		public int Count = 1;
		public Func<int, Player, bool> KillMatch;
		public KillRule Rule;
		public Func<Player, int> ReachMask; // bits of the places reached right now; done when Count bits are set

		// Damar (23 Dec): progression quests (beat a boss, offered only until it's beaten) and level gates.
		public bool BossQuest, EvilBoss;
		public Func<bool> Until, Extra;
		/// <summary>The chain this belongs to (and which step, from 0), or null for an ordinary quest.</summary>
		public QuestChain Chain;
		public int Step;
		public bool LastStep => Chain != null && Step == Chain.Steps.Count - 1;

		public int MinLevel = -1; // -1: worked out from the stage (Hard and boss quests only)

		public QuestDef Need(int count, string name, params int[] items) { Options[^1].Add((items, count, name)); return this; }
		public QuestDef Or() { Options.Add(new()); return this; }
		public QuestDef Coins(int copper) { CoinCost = copper; return this; }
		public QuestDef Kill(int count, Func<int, Player, bool> match, KillRule rule = KillRule.None) { Kind = QuestKind.Kill; Count = count; KillMatch = match; Rule = rule; return this; }
		public QuestDef Reach(Func<Player, bool> at) { Kind = QuestKind.Explore; Count = 1; ReachMask = p => at(p) ? 1 : 0; return this; }
		public QuestDef ReachBits(int count, Func<Player, int> mask) { Kind = QuestKind.Explore; Count = count; ReachMask = mask; return this; }

		public bool StageMet => QuestData.StageMet(Stage) && (Extra == null || Extra()) && (Until == null || !Until());

		/// <summary>Beat a boss: offered until the world has beaten it. Taking part in the kill counts.</summary>
		public QuestDef Boss(Func<bool> beaten, params int[] types) { Kill(1, (n, _) => types.Contains(n)); BossQuest = true; Hard = true; Until = beaten; return this; }
		public QuestDef EvilBossQuest(Func<bool> beaten) { Kind = QuestKind.Kill; Count = 1; KillMatch = (_, _) => false; EvilBoss = true; BossQuest = true; Hard = true; Until = beaten; return this; }
		public QuestDef When(Func<bool> extra) { Extra = extra; return this; }
		public QuestDef Level(int level) { MinLevel = level; return this; }

		/// <summary>Player level needed before it's offered: Easy quests none, Hard quests 4 under the level cap of
		/// their stage, boss quests 2 under (the cap is set for that boss).</summary>
		public int LevelNeeded
		{
			get
			{
				if (MinLevel >= 0) return MinLevel;
				if (!Hard) return 0;
				int cap = Progression.LevelCap(QuestData.StageTier(Stage));
				return Math.Max(1, cap - (BossQuest ? 2 : 4));
			}
		}
	}

	public static class QuestData
	{
		public static readonly List<QuestDef> All = new();
		public static readonly Dictionary<string, QuestDef> ById = new();

		public static bool StageMet(QuestStage s) => s switch
		{
			QuestStage.Start => true,
			QuestStage.PostEye => NPC.downedBoss1,
			QuestStage.PostEvil => NPC.downedBoss2,
			QuestStage.PostSkeletron => NPC.downedBoss3,
			QuestStage.PostQueenBee => NPC.downedQueenBee,
			QuestStage.PostGoblins => NPC.downedGoblins,
			QuestStage.PostPirates => NPC.downedPirates,
			QuestStage.PostFrost => NPC.downedFrost,
			QuestStage.Hardmode => Main.hardMode,
			QuestStage.PostMech => NPC.downedMechBossAny,
			QuestStage.PostPlantera => NPC.downedPlantBoss,
			QuestStage.PostGolem => NPC.downedGolemBoss,
			_ => false,
		};

		/// <summary>The progression tier a stage belongs to (for level caps).</summary>
		public static int StageTier(QuestStage s) => s switch
		{
			QuestStage.Start => 0,
			QuestStage.PostEye => 1,
			QuestStage.PostEvil or QuestStage.PostQueenBee or QuestStage.PostGoblins => 2,
			QuestStage.PostSkeletron => 3,
			QuestStage.Hardmode or QuestStage.PostPirates or QuestStage.PostFrost => 4,
			QuestStage.PostMech => 5,
			QuestStage.PostPlantera => 7,
			_ => 8,
		};

		/// <summary>Coins for an Easy quest by stage (Hard pays double).</summary>
		public static int CoinReward(QuestStage s) => s switch
		{
			QuestStage.Start => 2500,
			QuestStage.PostEye => 5000,
			QuestStage.PostEvil or QuestStage.PostQueenBee or QuestStage.PostGoblins => 10000,
			QuestStage.PostSkeletron => 20000,
			QuestStage.Hardmode or QuestStage.PostPirates or QuestStage.PostFrost => 40000,
			QuestStage.PostMech => 60000,
			QuestStage.PostPlantera => 80000,
			_ => 100000,
		};

		// ---------- Shorthands ----------
		private static int[] N(params int[] t) => t;
		private static readonly int[] Guide = N(NPCID.Guide), Merchant = N(NPCID.Merchant), Nurse = N(NPCID.Nurse), Demo = N(NPCID.Demolitionist),
			Dye = N(NPCID.DyeTrader), Arms = N(NPCID.ArmsDealer), Dryad = N(NPCID.Dryad), Painter = N(NPCID.Painter), Golfer = N(NPCID.Golfer),
			Zoo = N(NPCID.BestiaryGirl), Tavern = N(NPCID.DD2Bartender), Goblin = N(NPCID.GoblinTinkerer), Witch = N(NPCID.WitchDoctor),
			Mech = N(NPCID.Mechanic), Cloth = N(NPCID.Clothier), Stylist = N(NPCID.Stylist), Party = N(NPCID.PartyGirl), Wizard = N(NPCID.Wizard),
			Tax = N(NPCID.TaxCollector), Pirate = N(NPCID.Pirate), Steam = N(NPCID.Steampunker), Truffle = N(NPCID.Truffle), Cyborg = N(NPCID.Cyborg),
			Santa = N(NPCID.SantaClaus), Princess = N(NPCID.Princess), Traveller = N(NPCID.TravellingMerchant),
			Pets = N(NPCID.TownCat, NPCID.TownDog, NPCID.TownBunny),
			Slimes = N(NPCID.TownSlimeBlue, NPCID.TownSlimeGreen, NPCID.TownSlimeOld, NPCID.TownSlimePurple, NPCID.TownSlimeRainbow, NPCID.TownSlimeRed, NPCID.TownSlimeYellow, NPCID.TownSlimeCopper);

		private static QuestDef Q(int[] who, QuestStage stage, bool hard, string objective, string voice)
		{
			var q = new QuestDef { Requesters = who, Stage = stage, Hard = hard, Objective = objective, Voice = voice, Kind = QuestKind.Fetch };
			All.Add(q);
			return q;
		}

		internal static Func<int, Player, bool> Types(params int[] t) { var set = new HashSet<int>(t); return (n, _) => set.Contains(n); }
		private static Func<int, Player, bool> Any => (_, _) => true;
		internal static bool InSet(bool[] set, int n) => n >= 0 && n < set.Length && set[n];
		private static int TX(Player p) => (int)(p.Center.X / 16f);
		private static int TY(Player p) => (int)(p.Center.Y / 16f);

		internal static bool NearTile(Player p, int tileType, int radius)
		{
			int cx = TX(p), cy = TY(p);
			for (int x = cx - radius; x <= cx + radius; x++)
				for (int y = cy - radius; y <= cy + radius; y++)
					if (WorldGen.InWorld(x, y, 2) && Main.tile[x, y].HasTile && Main.tile[x, y].TileType == tileType)
						return true;
			return false;
		}

		/// <summary>The style of the chest the player has open (TileID.Containers frame), or -1.</summary>
		private static int OpenChestStyle(Player p)
		{
			if (p.chest < 0 || p.chest >= Main.maxChests || Main.chest[p.chest] == null)
				return -1;
			Chest c = Main.chest[p.chest];
			if (!WorldGen.InWorld(c.x, c.y))
				return -1;
			Tile t = Main.tile[c.x, c.y];
			return t.HasTile && t.TileType == TileID.Containers ? t.TileFrameX / 36 : -1;
		}

		internal static readonly int[] Fish = N(ItemID.Bass, ItemID.AtlanticCod, ItemID.Trout, ItemID.Salmon, ItemID.Tuna, ItemID.RedSnapper, ItemID.Flounder,
			ItemID.NeonTetra, ItemID.ArmoredCavefish, ItemID.SpecularFish, ItemID.Damselfish, ItemID.CrimsonTigerfish, ItemID.Ebonkoi, ItemID.Hemopiranha,
			ItemID.PrincessFish, ItemID.Prismite, ItemID.Stinkfish, ItemID.FrostMinnow, ItemID.Shrimp, ItemID.VariegatedLardfish, ItemID.DoubleCod, ItemID.ChaosFish);
		private static readonly int[] Herbs = N(ItemID.Daybloom, ItemID.Moonglow, ItemID.Blinkroot, ItemID.Waterleaf, ItemID.Deathweed, ItemID.Fireblossom, ItemID.Shiverthorn, ItemID.Sunflower);
		private static readonly int[] Seeds = N(ItemID.DaybloomSeeds, ItemID.MoonglowSeeds, ItemID.BlinkrootSeeds, ItemID.WaterleafSeeds, ItemID.DeathweedSeeds, ItemID.FireblossomSeeds, ItemID.ShiverthornSeeds);
		private static readonly int[] GoldCritters = N(ItemID.GoldBird, ItemID.GoldBunny, ItemID.GoldButterfly, ItemID.GoldDragonfly, ItemID.GoldFrog, ItemID.GoldGoldfish,
			ItemID.GoldGrasshopper, ItemID.GoldLadyBug, ItemID.GoldMouse, ItemID.GoldSeahorse, ItemID.GoldWaterStrider, ItemID.GoldWorm, ItemID.SquirrelGold);
		private static readonly int[] Mimics = N(NPCID.Mimic, NPCID.IceMimic, NPCID.PresentMimic, NPCID.BigMimicCorruption, NPCID.BigMimicCrimson, NPCID.BigMimicHallow, NPCID.BigMimicJungle);
		private static readonly int[] MoonBossDrops = N(ItemID.SpookyHook, ItemID.SpookyTwig, ItemID.StakeLauncher, ItemID.CursedSapling, ItemID.NecromanticScroll,
			ItemID.TheHorsemansBlade, ItemID.BatScepter, ItemID.BlackFairyDust, ItemID.SpiderEgg, ItemID.RavenStaff, ItemID.CandyCornRifle, ItemID.JackOLanternLauncher,
			ItemID.ChristmasTreeSword, ItemID.Razorpine, ItemID.FestiveWings, ItemID.ChristmasHook, ItemID.ElfMelter, ItemID.ChainGun, ItemID.NorthPole,
			ItemID.SnowmanCannon, ItemID.BlizzardStaff, ItemID.BabyGrinchMischiefWhistle, ItemID.ReindeerBells);
		private static readonly int[] ExplosiveItems = N(ItemID.Bomb, ItemID.StickyBomb, ItemID.BouncyBomb, ItemID.Grenade, ItemID.StickyGrenade, ItemID.BouncyGrenade,
			ItemID.Beenade, ItemID.PartyGirlGrenade, ItemID.Dynamite, ItemID.StickyDynamite, ItemID.BouncyDynamite);

		public static bool HoldsGun(Player p) => p.HeldItem != null && p.HeldItem.useAmmo == AmmoID.Bullet;
		public static bool HoldsExplosive(Player p) => p.HeldItem != null && (p.HeldItem.useAmmo == AmmoID.Rocket || ExplosiveItems.Contains(p.HeldItem.type));

		public static void Load()
		{
			All.Clear();
			ById.Clear();
			const QuestStage S = QuestStage.Start, Eye = QuestStage.PostEye, Evil = QuestStage.PostEvil, Skel = QuestStage.PostSkeletron, QB = QuestStage.PostQueenBee,
				Gob = QuestStage.PostGoblins, Pir = QuestStage.PostPirates, Frost = QuestStage.PostFrost, HM = QuestStage.Hardmode, Mec = QuestStage.PostMech,
				Plant = QuestStage.PostPlantera, Golem = QuestStage.PostGolem;

			// ---------- Guide ----------
			Q(Guide, S, false, "Bring 50 Wood and 20 Gel", "A proper house needs proper materials. Wood for the walls, Gel for the torches.")
				.Need(50, "Wood", ItemID.Wood).Need(20, "Gel", ItemID.Gel);
			Q(Guide, S, false, "Defeat 15 slimes", "The slimes keep bouncing into the garden. Thin them out for me, would you?")
				.Kill(15, (n, _) => n >= 0 && n < NPCID.Count && ContentSamples.NpcsByNetId.TryGetValue(n, out var s) && s.aiStyle == NPCAIStyleID.Slime && !s.boss);
			Q(Guide, S, false, "Reach the Underground layer", "You'll never get stronger staying on the surface. Go and see what's down there.")
				.Reach(p => p.ZoneRockLayerHeight || p.ZoneDirtLayerHeight && TY(p) > Main.worldSurface + 30);
			Q(Guide, S, true, "Bring 1 Life Crystal", "Bring me a Life Crystal. I want to see the thing that makes you tougher with my own eyes.")
				.Need(1, "Life Crystal", ItemID.LifeCrystal);
			Q(Guide, S, true, "Find a Living Tree's hidden room and open its chest", "Some giant trees hide a room in their roots. Find one and open the chest inside.")
				.Reach(p => OpenChestStyle(p) == 12);
			Q(Guide, Eye, true, "Find a Shadow Orb or Crimson Heart", "Something pulses deep in the evil biome. Find out what. Carefully.")
				.Reach(p => NearTile(p, TileID.ShadowOrbs, 6));
			Q(Guide, Eye, false, "Defeat 25 Demon Eyes at night", "Those eyes stare in through my window every night. I'd sleep better without them.")
				.Kill(25, (n, _) => ContentSamples.NpcsByNetId.TryGetValue(n, out var s) && s.aiStyle == NPCAIStyleID.DemonEye, KillRule.Night);
			Q(Guide, Skel, true, "Reach the Dungeon's lowest level", "The old man's curse is lifted. Now see how deep that Dungeon really goes.")
				.Reach(p => p.ZoneDungeon && TY(p) > Main.rockLayer);
			Q(Guide, HM, true, "Reach the far edge of the Underworld", "The Underworld changed when that wall fell. Walk it to the edge of the world and come back.")
				.Reach(p => p.ZoneUnderworldHeight && (TX(p) < 250 || TX(p) > Main.maxTilesX - 250));

			// ---------- Merchant ----------
			Q(Merchant, S, false, "Bring 99 Torches", "Torches sell faster than I can stock them. Ninety-nine, if you'd be so kind.")
				.Need(99, "Torches", ItemID.Torch);
			Q(Merchant, S, false, "Bring 15 Copper or Tin Bars", "Customers keep asking for metal. Fifteen bars of copper or tin will do nicely.")
				.Need(15, "Copper or Tin Bars", ItemID.CopperBar, ItemID.TinBar);
			Q(Merchant, S, false, "Bring 10 Iron or Lead Bars", "I've got a buyer for ten bars of iron or lead. Good money in it for you, too.")
				.Need(10, "Iron or Lead Bars", ItemID.IronBar, ItemID.LeadBar);
			Q(Merchant, S, true, "Find a Gold Chest underground and open it", "They say gold chests lie in the caves. Open one and tell me if the rumours are true.")
				.Reach(p => OpenChestStyle(p) == 1 && TY(p) > Main.worldSurface);
			Q(Merchant, S, false, "Bring 3 Gold or Platinum Bars", "A nobleman wants gold, or platinum if you can't find it. Three bars.")
				.Need(3, "Gold or Platinum Bars", ItemID.GoldBar, ItemID.PlatinumBar);
			Q(Merchant, Eye, false, "Bring 10 Fallen Stars", "Fallen Stars fetch a fortune from wizards. Gather ten before they fade at dawn.")
				.Need(10, "Fallen Stars", ItemID.FallenStar);
			Q(Merchant, HM, false, "Bring 10 Cobalt or Palladium Bars", "New metals in the caves, new prices in my shop. Ten bars of cobalt or palladium.")
				.Need(10, "Cobalt or Palladium Bars", ItemID.CobaltBar, ItemID.PalladiumBar);
			Q(Merchant, HM, true, "Defeat 10 Mimics", "One of those chests bit me. Bit me! Ten of them, gone.")
				.Kill(10, Types(Mimics));

			// ---------- Nurse ----------
			Q(Nurse, S, false, "Bring 5 Lesser Healing Potions", "I'm running low on supplies. Five Lesser Healing Potions would keep this town breathing.")
				.Need(5, "Lesser Healing Potions", ItemID.LesserHealingPotion);
			Q(Nurse, S, false, "Bring 10 Mushrooms", "Mushrooms make a fine poultice. Ten of them, the red ones from the grass.")
				.Need(10, "Mushrooms", ItemID.Mushroom);
			Q(Nurse, Eye, false, "Bring 5 Healing Potions", "Patients keep coming in worse every week. Five Healing Potions, please.")
				.Need(5, "Healing Potions", ItemID.HealingPotion);
			Q(Nurse, Eye, false, "Bring 3 Bottled Honey", "Honey soothes everything. Three bottles for the clinic.")
				.Need(3, "Bottled Honey", ItemID.BottledHoney);
			Q(Nurse, HM, true, "Bring 5 Greater Healing Potions", "Hardmode wounds need Hardmode medicine. Five Greater Healing Potions.")
				.Need(5, "Greater Healing Potions", ItemID.GreaterHealingPotion);
			Q(Nurse, HM, true, "Defeat 20 Hardmode enemies without drinking a healing potion", "Let's test your discipline. Twenty Hardmode kills and not a single healing potion. Drinking one starts the count again.")
				.Kill(20, Any, KillRule.NoPotion);
			Q(Nurse, Plant, true, "Defeat 20 Dungeon enemies while below half life", "I want to see you keep your head when you're hurt. Twenty Dungeon kills below half life.")
				.Kill(20, (_, p) => p.ZoneDungeon, KillRule.BelowHalfLife);

			// ---------- Demolitionist ----------
			Q(Demo, S, false, "Bring 20 Bombs", "Twenty Bombs! I've got a wall that needs a new door.")
				.Need(20, "Bombs", ItemID.Bomb);
			Q(Demo, S, false, "Defeat 10 Antlions", "Antlions keep chewing my powder kegs. Ten of them, out of my desert.")
				.Kill(10, Types(NPCID.Antlion, NPCID.WalkingAntlion, NPCID.GiantWalkingAntlion, NPCID.FlyingAntlion, NPCID.GiantFlyingAntlion));
			Q(Demo, S, false, "Bring 5 Grenades and 5 Sticky Bombs", "A little bit of everything for the collection. Five Grenades, five Sticky Bombs.")
				.Need(5, "Grenades", ItemID.Grenade).Need(5, "Sticky Bombs", ItemID.StickyBomb);
			Q(Demo, Skel, true, "Bring 10 Dynamite", "Dynamite. Ten sticks. Don't ask what for.")
				.Need(10, "Dynamite", ItemID.Dynamite);
			Q(Demo, Evil, false, "Reach the Underground Desert", "There's a whole hive under the desert sand. Go have a look and come back in one piece.")
				.Reach(p => p.ZoneUndergroundDesert);
			Q(Demo, HM, true, "Defeat 30 enemies with explosives", "Nothing says hello like a good boom. Thirty kills with bombs, grenades, dynamite or rockets.")
				.Kill(30, Any, KillRule.WithExplosive);

			// ---------- Dye Trader ----------
			Q(Dye, S, true, "Bring 5 Strange Plants", "Strange Plants make the rarest dyes. Five of them, from wherever they grow.")
				.Need(5, "Strange Plants", ItemID.StrangePlant1, ItemID.StrangePlant2, ItemID.StrangePlant3, ItemID.StrangePlant4);
			Q(Dye, S, false, "Bring 10 Orange Bloodroot or Teal Mushrooms", "Orange or teal, darling, I need colour! Ten Orange Bloodroot or Teal Mushrooms.")
				.Need(10, "Orange Bloodroot or Teal Mushrooms", ItemID.OrangeBloodroot, ItemID.TealMushroom);
			Q(Dye, S, false, "Bring 5 Yellow Marigolds and 5 Blue Berries", "Yellow and blue make the most marvellous green. Five Marigolds, five Blue Berries.")
				.Need(5, "Yellow Marigolds", ItemID.YellowMarigold).Need(5, "Blue Berries", ItemID.BlueBerries);
			Q(Dye, HM, false, "Bring 10 Black Ink", "Black never goes out of fashion. Ten Black Ink, please.")
				.Need(10, "Black Ink", ItemID.BlackInk);
			Q(Dye, HM, false, "Bring 5 Pink Prickly Pears", "Pink Prickly Pears! Five! The desert's finest pigment.")
				.Need(5, "Pink Prickly Pears", ItemID.PinkPricklyPear);

			// ---------- Arms Dealer ----------
			Q(Arms, Eye, false, "Bring 200 Musket Balls", "I'm out of stock and the zombies aren't. Two hundred Musket Balls.")
				.Need(200, "Musket Balls", ItemID.MusketBall);
			Q(Arms, Eye, false, "Defeat 20 enemies with a gun", "Let's see if you can handle a firearm. Twenty kills with a gun in your hands.")
				.Kill(20, Any, KillRule.WithGun);
			Q(Arms, Evil, false, "Defeat 30 Corruption or Crimson enemies", "The evil biome's crawling closer to my shop. Push it back. Thirty kills in there.")
				.Kill(30, (_, p) => p.ZoneCorrupt || p.ZoneCrimson);
			Q(Arms, Evil, true, "Bring 10 Meteorite Bars", "Space rock makes the best guns. Ten Meteorite Bars and I'll owe you one.")
				.Need(10, "Meteorite Bars", ItemID.MeteoriteBar);
			Q(Arms, HM, true, "Defeat 5 Mimics", "Chests with teeth. I want five of them stuffed for the shop window.")
				.Kill(5, Types(Mimics));
			Q(Arms, HM, false, "Bring 200 Silver or Tungsten Bullets", "Silver bullets for the werewolves. Tungsten works too. Two hundred.")
				.Need(200, "Silver or Tungsten Bullets", ItemID.SilverBullet, ItemID.TungstenBullet);
			Q(Arms, Mec, true, "Defeat 50 enemies with a gun in one night", "One night, fifty kills, all with a gun. Dawn resets the count. Show me what you've got.")
				.Kill(50, Any, KillRule.WithGun | KillRule.OneNight);

			// ---------- Dryad ----------
			Q(Dryad, Evil, false, "Bring 15 Daybloom and 10 Sunflowers", "Help me replant what the evil burned. Fifteen Daybloom and ten Sunflowers.")
				.Need(15, "Daybloom", ItemID.Daybloom).Need(10, "Sunflowers", ItemID.Sunflower);
			Q(Dryad, Evil, true, "Defeat 40 enemies in the Corruption or Crimson", "The rot spreads with every creature it breeds. Cull forty of them, inside the evil itself.")
				.Kill(40, (_, p) => p.ZoneCorrupt || p.ZoneCrimson);
			Q(Dryad, Evil, false, "Bring 30 Acorns", "Thirty Acorns. Thirty new trees. That's how a forest fights back.")
				.Need(30, "Acorns", ItemID.Acorn);
			Q(Dryad, Evil, false, "Bring 10 Blinkroot and 10 Moonglow", "Blinkroot from below, Moonglow from the jungle. Ten of each for my remedies.")
				.Need(10, "Blinkroot", ItemID.Blinkroot).Need(10, "Moonglow", ItemID.Moonglow);
			Q(Dryad, HM, false, "Stand in the Hallow at night", "The Hallow sings at night. Go and listen, and tell me what you feel.")
				.Reach(p => p.ZoneHallow && !Main.dayTime);
			Q(Dryad, HM, false, "Bring 50 Pearlstone Blocks", "Pearlstone holds the Hallow's light. Fifty blocks to guard my grove.")
				.Need(50, "Pearlstone Blocks", ItemID.PearlstoneBlock);
			Q(Dryad, HM, false, "Defeat 30 Hallow enemies", "Even the Hallow's creatures run wild. Thirty of them, to keep the balance.")
				.Kill(30, (_, p) => p.ZoneHallow);
			Q(Dryad, Plant, true, "Bring 1 Life Fruit", "A Life Fruit, from the jungle Plantera guarded. I'd like to plant its seed.")
				.Need(1, "Life Fruit", ItemID.LifeFruit);

			// ---------- Painter ----------
			Q(Painter, S, false, "Bring 30 herb seeds of any kind", "I grind seeds into pigment. Thirty herb seeds, any kind.")
				.Need(30, "herb seeds", Seeds);
			Q(Painter, S, false, "Bring 20 Gel and 5 Lenses", "Gel for the binder, Lenses for... artistic reasons. Twenty and five.")
				.Need(20, "Gel", ItemID.Gel).Need(5, "Lenses", ItemID.Lens);
			Q(Painter, Evil, false, "Find an underground cabin and open its chest", "I left a painting in some cabin underground. Find a cabin, open the chest, tell me what's inside.")
				.Reach(p => (OpenChestStyle(p) is 0 or 1) && TY(p) > Main.worldSurface + 20);
			Q(Painter, HM, true, "Bring 5 Strange Plants or 5 Black Ink", "I'm working on a dark masterpiece. Five Strange Plants or five Black Ink.")
				.Need(5, "Strange Plants", ItemID.StrangePlant1, ItemID.StrangePlant2, ItemID.StrangePlant3, ItemID.StrangePlant4).Or().Need(5, "Black Ink", ItemID.BlackInk);

			// ---------- Golfer ----------
			Q(Golfer, S, true, "Reach the Ocean on both sides of the world", "Longest drive ever: one ocean to the other. Visit both beaches and I'll call it a hole in one.")
				.ReachBits(2, p => p.ZoneBeach ? (TX(p) < Main.maxTilesX / 2 ? 1 : 2) : 0);
			Q(Golfer, S, false, "Defeat 20 Vultures or Antlions in the Desert", "The desert course is full of hazards. Twenty Vultures or Antlions cleared off it.")
				.Kill(20, (n, p) => (p.ZoneDesert || p.ZoneUndergroundDesert) && (n == NPCID.Vulture || n == NPCID.Antlion || n == NPCID.WalkingAntlion || n == NPCID.FlyingAntlion));
			Q(Golfer, S, false, "Reach Space", "How high can a ball go? Go up to space and find out for me.")
				.Reach(p => p.ZoneSkyHeight);
			Q(Golfer, HM, true, "Defeat 15 Wyverns or Harpies", "Birds keep stealing my balls. Big birds. Fifteen Wyverns or Harpies.")
				.Kill(15, Types(NPCID.WyvernHead, NPCID.Harpy));

			// ---------- Zoologist ----------
			Q(Zoo, S, false, "Defeat a kind of enemy you've never defeated before", "A new entry for the Bestiary! Defeat something you've never beaten before.")
				.Kill(1, Any, KillRule.NewBestiary);
			Q(Zoo, S, false, "Bring 3 Bunnies and 2 Birds", "I'd love some company for the shelter. Three Bunnies and two Birds, caught in a Bug Net.")
				.Need(3, "Bunnies", ItemID.Bunny).Need(2, "Birds", ItemID.Bird, ItemID.BlueJay, ItemID.Cardinal);
			Q(Zoo, Eye, true, "Add 25 new Bestiary entries by defeating them", "My notebook has so many blank pages. Twenty-five new kinds of creature, please!")
				.Kill(25, Any, KillRule.NewBestiary);
			Q(Zoo, Evil, true, "Bring 1 Gold Critter", "A golden critter! Any kind! I promise I'll take good care of it.")
				.Need(1, "Gold Critter", GoldCritters);
			Q(Zoo, HM, true, "Add 50 new Bestiary entries by defeating them", "Hardmode means new species everywhere. Fifty new entries. I'll be so happy.")
				.Kill(50, Any, KillRule.NewBestiary);
			Q(Zoo, HM, false, "Bring 5 Fairies or 20 Pixie Dust", "Fairies are the cutest. Five of them, or twenty Pixie Dust if they won't come.")
				.Need(5, "Fairies", ItemID.FairyCritterPink, ItemID.FairyCritterGreen, ItemID.FairyCritterBlue).Or().Need(20, "Pixie Dust", ItemID.PixieDust);

			// ---------- Tavernkeep ----------
			Q(Tavern, Evil, false, "Bring 10 Ale", "Bar's dry. Ten Ale and the first round's on me.")
				.Need(10, "Ale", ItemID.Ale);
			Q(Tavern, Evil, true, "Beat the Old One's Army (defeat the Dark Mage)", "The Old One's Army wants this world. Hold the crystal and beat the Dark Mage at the end.")
				.Kill(1, Types(NPCID.DD2DarkMageT1, NPCID.DD2DarkMageT3));
			Q(Tavern, Evil, false, "Bring 20 Defender Medals", "Twenty Defender Medals. A man's got to pay for his ale somehow.")
				.Need(20, "Defender Medals", ItemID.DefenderMedal);
			Q(Tavern, Mec, true, "Beat the Old One's Army tier 2 (defeat the Ogre)", "They're back, and they brought an Ogre. Beat it.")
				.Kill(1, Types(NPCID.DD2OgreT2, NPCID.DD2OgreT3));

			// ---------- Goblin Tinkerer ----------
			Q(Goblin, Gob, false, "Bring 30 Spiky Balls", "My old army dropped these everywhere. Thirty Spiky Balls back, please.")
				.Need(30, "Spiky Balls", ItemID.SpikyBall);
			Q(Goblin, Gob, true, "Bring 5 Tattered Cloth", "Tattered Cloth from the invasion. Five pieces. For... sentimental reasons.")
				.Need(5, "Tattered Cloth", ItemID.TatteredCloth);
			Q(Goblin, Gob, false, "Defeat 40 goblins", "My kin attack again? Forty of them, and maybe they'll learn.")
				.Kill(40, (n, _) => InSet(NPCID.Sets.BelongsToInvasionGoblinArmy, n));
			Q(Goblin, Gob, true, "Bring Rocket Boots or Hermes Boots", "I need boots to tinker with. Rocket Boots, or Hermes Boots and their cousins.")
				.Need(1, "Rocket Boots or Hermes Boots", ItemID.RocketBoots, ItemID.HermesBoots, ItemID.FlurryBoots, ItemID.SailfishBoots, ItemID.SandBoots);
			Q(Goblin, HM, true, "Defeat a Goblin Summoner", "There's a Goblin Summoner in the army now. Shadowflame, nasty stuff. End it.")
				.Kill(1, Types(NPCID.GoblinSummoner));

			// ---------- Witch Doctor ----------
			Q(Witch, QB, false, "Bring 15 Jungle Spores and 10 Stingers", "My brews need spores and stingers. Fifteen and ten.")
				.Need(15, "Jungle Spores", ItemID.JungleSpores).Need(10, "Stingers", ItemID.Stinger);
			Q(Witch, QB, false, "Defeat 25 Hornets or Man Eaters", "The jungle grows too hungry. Twenty-five Hornets or Man Eaters.")
				.Kill(25, Types(NPCID.Hornet, NPCID.HornetFatty, NPCID.HornetHoney, NPCID.HornetLeafy, NPCID.HornetSpikey, NPCID.HornetStingy, NPCID.MossHornet, NPCID.ManEater));
			Q(Witch, QB, false, "Bring 10 Vines", "Vines, to bind the totems. Ten of them.")
				.Need(10, "Vines", ItemID.Vine);
			Q(Witch, QB, true, "Bring 1 Nature's Gift", "Nature's Gift grows deep in the jungle. Bring me one and I'll teach you its secret.")
				.Need(1, "Nature's Gift", ItemID.NaturesGift);
			Q(Witch, HM, true, "Reach the Jungle Temple", "My ancestors built a temple in the jungle. Find its door.")
				.Reach(p => NearTile(p, TileID.LihzahrdBrick, 5));
			Q(Witch, Plant, true, "Defeat 20 Lihzahrds", "The temple guardians forgot who they serve. Twenty Lihzahrds.")
				.Kill(20, Types(NPCID.Lihzahrd, NPCID.LihzahrdCrawler, NPCID.FlyingSnake));

			// ---------- Mechanic ----------
			Q(Mech, Skel, false, "Bring 100 Wire", "I'm rewiring the whole house. A hundred Wire, please.")
				.Need(100, "Wire", ItemID.Wire);
			Q(Mech, Skel, false, "Defeat 20 Dungeon skeletons", "Those skeletons kept me locked up for years. Twenty of them, for old times' sake.")
				.Kill(20, Types(NPCID.AngryBones, NPCID.AngryBonesBig, NPCID.AngryBonesBigMuscle, NPCID.AngryBonesBigHelmet));
			Q(Mech, Skel, false, "Bring 5 Pressure Plates and 2 Timers", "I'm building a trap that's a surprise. Five Pressure Plates and two Timers.")
				.Need(5, "Pressure Plates", ItemID.GrayPressurePlate, ItemID.BrownPressurePlate, ItemID.BluePressurePlate, ItemID.YellowPressurePlate, ItemID.RedPressurePlate, ItemID.GreenPressurePlate)
				.Need(2, "Timers", ItemID.Timer1Second, ItemID.Timer3Second, ItemID.Timer5Second, ItemID.TimerOneFourthSecond, ItemID.TimerOneHalfSecond);
			Q(Mech, Skel, false, "Defeat 5 Cursed Skulls", "Floating skulls give me the creeps. Five Cursed Skulls.")
				.Kill(5, Types(NPCID.CursedSkull));
			Q(Mech, HM, true, "Bring a Mechanical Eye, Worm or Skull", "I want to study how they made those machines. One summoning item, any of the three.")
				.Need(1, "Mechanical Eye, Worm or Skull", ItemID.MechanicalEye, ItemID.MechanicalWorm, ItemID.MechanicalSkull);

			// ---------- Clothier ----------
			Q(Cloth, Skel, false, "Bring 15 Silk", "Free at last, and I've nothing to wear. Fifteen Silk.")
				.Need(15, "Silk", ItemID.Silk);
			Q(Cloth, Skel, true, "Defeat 3 Dark Casters", "The Dark Casters taught me the curse. Three of them, please.")
				.Kill(3, Types(NPCID.DarkCaster));
			Q(Cloth, Skel, false, "Bring 30 Cobwebs", "Cobwebs spin into the finest thread. Thirty of them.")
				.Need(30, "Cobwebs", ItemID.Cobweb);
			Q(Cloth, Skel, true, "Bring 1 Golden Key", "There's a lock in my memories. Bring me a Golden Key.")
				.Need(1, "Golden Key", ItemID.GoldenKey);

			// ---------- Stylist ----------
			Q(Stylist, S, false, "Bring 10 Silk", "Ten Silk for my salon chairs, sweetie.")
				.Need(10, "Silk", ItemID.Silk);
			Q(Stylist, HM, false, "Bring 5 Spider Fangs", "Spider Fangs make the best hair pins. Five, please. Don't ask how I know.")
				.Need(5, "Spider Fangs", ItemID.SpiderFang);
			Q(Stylist, S, true, "Defeat 15 Black Recluses or Wall Creepers", "Those spiders that caught me in their web? Fifteen of them. Payback.")
				.Kill(15, Types(NPCID.BlackRecluse, NPCID.BlackRecluseWall, NPCID.WallCreeper, NPCID.WallCreeperWall));

			// ---------- Party Girl ----------
			Q(Party, S, false, "Bring 30 Confetti or 10 Balloons", "Party supplies! Thirty Confetti or ten Balloons!")
				.Need(30, "Confetti", ItemID.Confetti).Or().Need(10, "Balloons", ItemID.SillyBalloonPink, ItemID.SillyBalloonPurple, ItemID.SillyBalloonGreen);
			Q(Party, S, false, "Be in the world during a Party", "Come to my next party! You don't even have to dance. You do have to show up.")
				.Reach(p => BirthdayParty.PartyIsUp);
			Q(Party, S, false, "Bring 5 Fireworks", "Every party needs fireworks. Five rockets, any colour!")
				.Need(5, "Fireworks", ItemID.RedRocket, ItemID.GreenRocket, ItemID.BlueRocket, ItemID.YellowRocket);
			Q(Party, HM, false, "Defeat 25 enemies during a Party", "Party crashers! Twenty-five of them, while the party's on.")
				.Kill(25, Any, KillRule.Party);

			// ---------- Wizard ----------
			Q(Wizard, HM, false, "Bring 15 Pixie Dust and 5 Fallen Stars", "A spell of great power needs Pixie Dust and starlight. Fifteen and five.")
				.Need(15, "Pixie Dust", ItemID.PixieDust).Need(5, "Fallen Stars", ItemID.FallenStar);
			Q(Wizard, HM, true, "Defeat 3 Chaos Elementals", "Chaos Elementals warp space itself. Three of them, before they warp my tea.")
				.Kill(3, Types(NPCID.ChaosElemental));
			Q(Wizard, HM, false, "Bring 10 Crystal Shards", "Crystal Shards focus magic beautifully. Ten.")
				.Need(10, "Crystal Shards", ItemID.CrystalShard);
			Q(Wizard, HM, false, "Bring 5 Souls of Light and 5 Souls of Night", "Light and dark, in balance. Five Souls of each.")
				.Need(5, "Souls of Light", ItemID.SoulofLight).Need(5, "Souls of Night", ItemID.SoulofNight);
			Q(Wizard, Mec, false, "Bring 1 Spell Tome", "I seem to have misplaced my spellbook. Any Spell Tome will do.")
				.Need(1, "Spell Tome", ItemID.SpellTome);
			Q(Wizard, Plant, true, "Defeat 5 Necromancers or Ragged Casters", "Dark magic in the Dungeon. Five Necromancers or Ragged Casters.")
				.Kill(5, Types(NPCID.Necromancer, NPCID.NecromancerArmored, NPCID.RaggedCaster, NPCID.RaggedCasterOpenCoat));

			// ---------- Tax Collector ----------
			Q(Tax, HM, false, "Bring 5 Gold Coins for the town", "Taxes, my dear. Five gold for the town fund. Don't look at me like that.")
				.Coins(50000);
			Q(Tax, HM, false, "Defeat 10 enemies during a Blood Moon", "The Blood Moon's bad for business. Ten of those monsters, while it's up.")
				.Kill(10, Any, KillRule.BloodMoon);
			Q(Tax, Mec, true, "Bring 25 Gold Coins", "A generous donation to the town fund. Twenty-five gold. Generous!")
				.Coins(250000);

			// ---------- Pirate ----------
			Q(Pirate, Pir, true, "Defeat 50 Pirate Invasion enemies", "Me old crew's turned on me! Fifty of 'em, matey!")
				.Kill(50, (n, _) => InSet(NPCID.Sets.BelongsToInvasionPirate, n));
			Q(Pirate, Pir, false, "Bring 10 Bubbles or 3 Pirate Maps", "Bubbles for me bath or Pirate Maps for me treasure. Ten or three, yarr.")
				.Need(10, "Bubbles", ItemID.Bubble).Or().Need(3, "Pirate Maps", ItemID.PirateMap);
			Q(Pirate, Pir, false, "Open a Water Chest on the ocean floor", "There be treasure on the sea bed. Dive down, open a Water Chest.")
				.Reach(p => OpenChestStyle(p) == 17);
			Q(Pirate, Pir, true, "Defeat the Flying Dutchman", "The Flying Dutchman! Sink her, and the sea is ours!")
				.Kill(1, Types(NPCID.PirateShip));

			// ---------- Steampunker ----------
			Q(Steam, Mec, true, "Bring 15 Hallowed Bars", "Hallowed metal is perfect for my machines. Fifteen bars, please!")
				.Need(15, "Hallowed Bars", ItemID.HallowedBar);
			Q(Steam, Mec, false, "Defeat 20 Hardmode Desert enemies", "Sand in my gears from all the monsters. Twenty Hardmode desert monsters.")
				.Kill(20, (_, p) => Main.hardMode && (p.ZoneDesert || p.ZoneUndergroundDesert));
			Q(Steam, Mec, false, "Bring 5 Solutions", "Solutions for my Clentaminator. Five of them, any colour.")
				.Need(5, "Solutions", ItemID.GreenSolution, ItemID.BlueSolution, ItemID.PurpleSolution, ItemID.DarkBlueSolution, ItemID.RedSolution, ItemID.SandSolution, ItemID.SnowSolution, ItemID.DirtSolution);
			Q(Steam, Mec, false, "Bring 30 Cogs", "Thirty Cogs. A girl can never have too many cogs.")
				.Need(30, "Cogs", ItemID.Cog);

			// ---------- Truffle ----------
			Q(Truffle, HM, false, "Bring 30 Glowing Mushrooms", "My cousins! Er, I mean, thirty Glowing Mushrooms for my garden.")
				.Need(30, "Glowing Mushrooms", ItemID.GlowingMushroom);
			Q(Truffle, HM, false, "Defeat 25 Glowing Mushroom biome enemies", "Things in my biome keep trying to eat me. Twenty-five of them.")
				.Kill(25, (_, p) => p.ZoneGlowshroom);
			Q(Truffle, HM, true, "Bring 3 Glowing Snails", "Glowing Snails are rare and lovely. Three of them, caught in a Bug Net.")
				.Need(3, "Glowing Snails", ItemID.GlowingSnail);

			// ---------- Cyborg ----------
			Q(Cyborg, Plant, true, "Defeat 10 Martian enemies", "Martian signals detected. Ten of them, neutralised.")
				.Kill(10, (n, _) => InSet(NPCID.Sets.BelongsToInvasionMartianMadness, n));
			Q(Cyborg, Plant, false, "Bring 10 Chlorophyte Bars", "Chlorophyte. Ten bars. For upgrades.")
				.Need(10, "Chlorophyte Bars", ItemID.ChlorophyteBar);
			Q(Cyborg, Plant, false, "Bring 50 Rockets", "Ammunition reserves low. Fifty Rockets.")
				.Need(50, "Rockets", ItemID.RocketI);
			Q(Cyborg, Golem, true, "Defeat the Martian Saucer", "The Martian mothership. Bring it down.")
				.Kill(1, Types(NPCID.MartianSaucerCore));

			// ---------- Santa Claus ----------
			Q(Santa, Frost, true, "Reach wave 5 of the Frost Moon", "Ho ho ho! Survive the Frost Moon to wave 5 and you're on the nice list.")
				.Reach(p => Main.snowMoon && NPC.waveNumber >= 5);
			Q(Santa, Frost, false, "Bring 30 Snow Blocks and 10 Ice Blocks", "The workshop needs repairs. Thirty Snow Blocks, ten Ice Blocks.")
				.Need(30, "Snow Blocks", ItemID.SnowBlock).Need(10, "Ice Blocks", ItemID.IceBlock);
			Q(Santa, Frost, false, "Defeat 25 Frost Legion enemies", "Those snowmen give Christmas a bad name. Twenty-five of them.")
				.Kill(25, (n, _) => InSet(NPCID.Sets.BelongsToInvasionFrostLegion, n));

			// ---------- Princess ----------
			Q(Princess, S, false, "Bring 10 flowers or a Jungle Rose", "Flowers for the castle! Ten of any herb or Sunflower, or one Jungle Rose.")
				.Need(10, "flowers", Herbs).Or().Need(1, "Jungle Rose", ItemID.JungleRose);
			Q(Princess, HM, false, "Reach a Floating Island", "I've always wanted to see a floating island. Go and tell me all about it!")
				.Reach(p => p.ZoneSkyHeight && NearTile(p, TileID.Sunplate, 10));
			Q(Princess, Plant, true, "Bring 1 Prismatic Lacewing", "A Prismatic Lacewing! The prettiest thing in the Hallow. Just one.")
				.Need(1, "Prismatic Lacewing", ItemID.EmpressButterfly);
			Q(Princess, Plant, true, "Bring a Pumpkin Moon or Frost Moon boss drop", "A trophy from the Pumpkin Moon or the Frost Moon, for the royal hall.")
				.Need(1, "Pumpkin or Frost Moon boss drop", MoonBossDrops);

			// ---------- Travelling Merchant (Damar, 25 Dec) ----------
			// He leaves at dusk, so nothing here has to be handed to him in person: the Guide takes it too.
			Q(Traveller, S, false, "Visit the Desert, the Snow and the Jungle", "I've sold trinkets from every land but this one. Walk the sand, the snow and the jungle, and tell me what sells there.")
				.ReachBits(3, p => (p.ZoneDesert ? 1 : 0) | (p.ZoneSnow ? 2 : 0) | (p.ZoneJungle ? 4 : 0));
			Q(Traveller, S, false, "Bring 5 Coral and 5 Seashells", "Inland folk pay silly money for a bit of the sea. Five Coral, five Seashells.")
				.Need(5, "Coral", ItemID.Coral).Need(5, "Seashells", ItemID.Seashell);
			Q(Traveller, S, false, "Bring 3 Sapphires and 3 Emeralds", "A sultan I know collects blue and green. Three Sapphires and three Emeralds, uncut.")
				.Need(3, "Sapphires", ItemID.Sapphire).Need(3, "Emeralds", ItemID.Emerald);
			Q(Traveller, S, true, "Bring 1 Magic Mirror or Ice Mirror", "A mirror that takes you home! I haven't been home in years. Find me one, would you?")
				.Need(1, "Magic Mirror or Ice Mirror", ItemID.MagicMirror, ItemID.IceMirror);
			Q(Traveller, Evil, false, "Bring 10 Sturdy Fossils", "Old bones, new money. Ten Sturdy Fossils from under the desert.")
				.Need(10, "Sturdy Fossils", ItemID.FossilOre);
			Q(Traveller, HM, false, "Defeat 20 Mummies", "The desert road isn't safe since the mummies woke up. Twenty fewer and I might make it here on time.")
				.Kill(20, Types(NPCID.Mummy, NPCID.DarkMummy, NPCID.LightMummy, NPCID.BloodMummy));
			Q(Traveller, HM, true, "Visit Space, the Ocean and the Underworld", "The grand tour! Up to the stars, out to the sea and down to the fire. I'd go myself, but my knees...")
				.ReachBits(3, p => (p.ZoneSkyHeight ? 1 : 0) | (p.ZoneBeach ? 2 : 0) | (p.ZoneUnderworldHeight ? 4 : 0));
			Q(Traveller, Plant, true, "Bring 10 Ectoplasm", "Bottled ghost. There's a buyer for everything, my friend. Ten Ectoplasm.")
				.Need(10, "Ectoplasm", ItemID.Ectoplasm);

			// ---------- Beat the next boss (Damar, 23 Dec): offered only until the world has beaten it ----------
			Q(Guide, S, true, "Defeat King Slime", "There's a slime out there the size of a house, wearing a crown. Show it who's king.")
				.Boss(() => NPC.downedSlimeKing, NPCID.KingSlime);
			Q(Guide, S, true, "Defeat the Eye of Cthulhu", "Something is watching this town at night. A giant eye. Use a Suspicious Looking Eye and end it.")
				.Boss(() => NPC.downedBoss1, NPCID.EyeofCthulhu);
			Q(Guide, Eye, true, "Defeat the Eater of Worlds or the Brain of Cthulhu", "The heart of the evil biome has a guardian. Smash enough orbs or hearts and it will come for you. Be ready.")
				.EvilBossQuest(() => NPC.downedBoss2);
			Q(Merchant, Eye, true, "Defeat Queen Bee", "Honey's the best seller in the shop, but the Queen won't share. Go and have a word with her.")
				.Boss(() => NPC.downedQueenBee, NPCID.QueenBee);
			Q(Zoo, S, true, "Defeat Deerclops", "A huge one-eyed beast roams the snow. I'd love it in the Bestiary... from a safe distance.")
				.Boss(() => NPC.downedDeerclops, NPCID.Deerclops);
			Q(Merchant, Evil, true, "Defeat Skeletron", "An old man by the Dungeon is cursed. Talk to him at night and break the curse.")
				.Boss(() => NPC.downedBoss3, NPCID.SkeletronHead);
			Q(Guide, Skel, true, "Defeat the Wall of Flesh", "There's one last thing below the Underworld. I... know a lot about it. Please be careful.")
				.Boss(() => Main.hardMode, NPCID.WallofFlesh);
			Q(Mech, HM, true, "Defeat the Destroyer", "A mechanical worm, miles long. Someone built that. Take it apart.")
				.Boss(() => NPC.downedMechBoss1, NPCID.TheDestroyer);
			Q(Mech, HM, true, "Defeat the Twins", "Two mechanical eyes, built to work together. Break them both.")
				.Boss(() => NPC.downedMechBoss2, NPCID.Retinazer, NPCID.Spazmatism);
			Q(Mech, HM, true, "Defeat Skeletron Prime", "Skeletron came back as a machine. Saws, cannons, lasers. Shut it down.")
				.Boss(() => NPC.downedMechBoss3, NPCID.SkeletronPrime);
			Q(Dryad, Mec, true, "Defeat Plantera", "With the machines gone, the jungle stirs. A bulb glows pink under the mud. Free the jungle.")
				.Boss(() => NPC.downedPlantBoss, NPCID.Plantera).When(() => NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3);
			Q(Witch, Plant, true, "Defeat Golem", "The Lihzahrds built a stone god in their temple. Their altar wakes it. Put it back to sleep.")
				.Boss(() => NPC.downedGolemBoss, NPCID.Golem);
			Q(Pirate, HM, true, "Defeat Duke Fishron", "A beast in the sea, part pig, part shark, part dragon. Bait it with a Truffle Worm, matey!")
				.Boss(() => NPC.downedFishron, NPCID.DukeFishron);
			Q(Princess, HM, true, "Defeat the Empress of Light", "Kill a Prismatic Lacewing in the Hallow at night and a goddess appears. I want to meet her! Well, you can.")
				.Boss(() => NPC.downedEmpressOfLight, NPCID.HallowBoss);
			Q(Wizard, Golem, true, "Defeat the Lunatic Cultist", "Cultists chant outside the Dungeon. Stop them before they finish what they're summoning.")
				.Boss(() => NPC.downedAncientCultist, NPCID.CultistBoss);
			Q(Guide, Golem, true, "Defeat the Moon Lord", "This is it. The celestial towers fell, and the Moon Lord comes. End this.")
				.Boss(() => NPC.downedMoonlord, NPCID.MoonLordCore).When(() => NPC.downedTowers || NPC.downedAncientCultist);

			// ---------- Town pets and slimes ----------
			Q(Pets, S, false, "Bring 20 fish of any kind", "The pet looks at its empty bowl, then at you. Twenty fish, any kind.")
				.Need(20, "fish", Fish);
			Q(Slimes, S, false, "Bring 50 Gel", "The town slime wobbles hopefully. Fifty Gel would make it very happy.")
				.Need(50, "Gel", ItemID.Gel);
			Q(Slimes, HM, true, "Take part in defeating Queen Slime", "The town slime trembles. Queen Slime wants it back. Help it stay.")
				.Kill(1, Types(NPCID.QueenSlimeBoss));

			foreach (var q in All)
			{
				q.Id = $"{q.Requesters[0]}:{q.Objective}";
				ById[q.Id] = q;
			}
			QuestChains.Load();
		}

		public static void Unload() { All.Clear(); ById.Clear(); QuestChains.Unload(); }
	}
}
