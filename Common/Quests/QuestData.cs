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
			Q(Guide, S, false, "Bring 50 Wood and 20 Gel", "We're running out of beds again. Get me some wood, and gel for the torches, and I'll start on another house. You're better at roofs, though.")
				.Need(50, "Wood", ItemID.Wood).Need(20, "Gel", ItemID.Gel);
			Q(Guide, S, false, "Defeat 15 slimes", "Is it me, or are there more slimes every day? One was sitting in my chair this morning. Go and squash a few, would you?")
				.Kill(15, (n, _) => n >= 0 && n < NPCID.Count && ContentSamples.NpcsByNetId.TryGetValue(n, out var s) && s.aiStyle == NPCAIStyleID.Slime && !s.boss);
			Q(Guide, S, false, "Reach the Underground layer", "You've been up here a while, haven't you? Grab some torches and go and see what's underground. That's where all the good stuff is.")
				.Reach(p => p.ZoneRockLayerHeight || p.ZoneDirtLayerHeight && TY(p) > Main.worldSurface + 30);
			Q(Guide, S, true, "Bring 1 Life Crystal", "You know those big red hearts in the caves? Bring me one, will you? I've been telling people about them for years and I've never held one.")
				.Need(1, "Life Crystal", ItemID.LifeCrystal);
			Q(Guide, S, true, "Find a Living Tree's hidden room and open its chest", "Oh, here's a good one. Some of those giant trees have a room hidden under the roots, with a chest and everything. Go and find one!")
				.Reach(p => OpenChestStyle(p) == 12);
			Q(Guide, Eye, true, "Find a Shadow Orb or Crimson Heart", "So there's this thing at the bottom of the evil chasms, and it's got a pulse. I'm not going down there! You go. Oh, and take a hammer.")
				.Reach(p => NearTile(p, TileID.ShadowOrbs, 6));
			Q(Guide, Eye, false, "Defeat 25 Demon Eyes at night", "Do you get Demon Eyes at your window too? One stared at me all night. I ended up sleeping in the cupboard. Please do something.")
				.Kill(25, (n, _) => ContentSamples.NpcsByNetId.TryGetValue(n, out var s) && s.aiStyle == NPCAIStyleID.DemonEye, KillRule.Night);
			Q(Guide, Skel, true, "Reach the Dungeon's lowest level", "The Dungeon's open! I've always wondered how far down it goes. I'm not going to go and look, but I really do want to know.")
				.Reach(p => p.ZoneDungeon && TY(p) > Main.rockLayer);
			Q(Guide, HM, true, "Reach the far edge of the Underworld", "The Underworld's gone a bit odd since the Wall came down. Fancy a walk to the far end? I'll put the kettle on for when you're back.")
				.Reach(p => p.ZoneUnderworldHeight && (TX(p) < 250 || TX(p) > Main.maxTilesX - 250));

			// ---------- Merchant ----------
			Q(Merchant, S, false, "Bring 99 Torches", "I'm out of torches, and it's nearly dark! Get me a stack and I'll pay you properly.")
				.Need(99, "Torches", ItemID.Torch);
			Q(Merchant, S, false, "Bring 15 Copper or Tin Bars", "Got any copper going spare? Tin's fine too. People keep asking and I hate saying no to money.")
				.Need(15, "Copper or Tin Bars", ItemID.CopperBar, ItemID.TinBar);
			Q(Merchant, S, false, "Bring 10 Iron or Lead Bars", "I promised a man ten bars of iron and I don't have ten bars of iron. Help me out? He'll take lead.")
				.Need(10, "Iron or Lead Bars", ItemID.IronBar, ItemID.LeadBar);
			Q(Merchant, S, true, "Find a Gold Chest underground and open it", "I keep hearing about gold chests in the caves. Open one for me, will you? I want to know if it's worth sending someone.")
				.Reach(p => OpenChestStyle(p) == 1 && TY(p) > Main.worldSurface);
			Q(Merchant, S, false, "Bring 3 Gold or Platinum Bars", "A rich fellow wants gold bars and he hasn't asked the price. Quick, before he does! Platinum will do too.")
				.Need(3, "Gold or Platinum Bars", ItemID.GoldBar, ItemID.PlatinumBar);
			Q(Merchant, Eye, false, "Bring 10 Fallen Stars", "Wizards pay silly prices for Fallen Stars. Pick some up tonight, they're gone by morning.")
				.Need(10, "Fallen Stars", ItemID.FallenStar);
			Q(Merchant, HM, false, "Bring 10 Cobalt or Palladium Bars", "That new ore you've been digging up, cobalt or palladium or whatever you've got. I want to be the first to sell it.")
				.Need(10, "Cobalt or Palladium Bars", ItemID.CobaltBar, ItemID.PalladiumBar);
			Q(Merchant, HM, true, "Defeat 10 Mimics", "I bought a chest and it bit me! Go and kill some Mimics. No, I'm not getting my money back.")
				.Kill(10, Types(Mimics));

			// ---------- Nurse ----------
			Q(Nurse, S, false, "Bring 5 Lesser Healing Potions", "I've got one potion left and you people keep falling off things. Bring me some Lesser Healing Potions.")
				.Need(5, "Lesser Healing Potions", ItemID.LesserHealingPotion);
			Q(Nurse, S, false, "Bring 10 Mushrooms", "Could you pick me some mushrooms? The red ones. If they glow, leave them alone.")
				.Need(10, "Mushrooms", ItemID.Mushroom);
			Q(Nurse, Eye, false, "Bring 5 Healing Potions", "You lot are coming in with worse holes than before. I need proper Healing Potions now.")
				.Need(5, "Healing Potions", ItemID.HealingPotion);
			Q(Nurse, Eye, false, "Bring 3 Bottled Honey", "Get me some bottled honey. It's good for burns, and it's nice in tea.")
				.Need(3, "Bottled Honey", ItemID.BottledHoney);
			Q(Nurse, HM, true, "Bring 5 Greater Healing Potions", "What are you even fighting out there? The normal potions aren't doing it. I need Greater ones.")
				.Need(5, "Greater Healing Potions", ItemID.GreaterHealingPotion);
			Q(Nurse, HM, true, "Defeat 20 Hardmode enemies without drinking a healing potion", "You drink too many potions. Go and kill twenty things without one. If you cheat you start over.")
				.Kill(20, Any, KillRule.NoPotion);
			Q(Nurse, Plant, true, "Defeat 20 Dungeon enemies while below half life", "Everyone panics when they're bleeding. Go fight in the Dungeon at half health and practice not doing that.")
				.Kill(20, (_, p) => p.ZoneDungeon, KillRule.BelowHalfLife);

			// ---------- Demolitionist ----------
			Q(Demo, S, false, "Bring 20 Bombs", "I need twenty bombs! I want a door in this wall and I can't find my saw!")
				.Need(20, "Bombs", ItemID.Bomb);
			Q(Demo, S, false, "Defeat 10 Antlions", "Antlions got into my powder kegs! Kill some for me, will ya? I'd do it, but I'd lose the kegs.")
				.Kill(10, Types(NPCID.Antlion, NPCID.WalkingAntlion, NPCID.GiantWalkingAntlion, NPCID.FlyingAntlion, NPCID.GiantFlyingAntlion));
			Q(Demo, S, false, "Bring 5 Grenades and 5 Sticky Bombs", "I'm all out of grenades, and the sticky bombs are stuck to something. Get me five of each!")
				.Need(5, "Grenades", ItemID.Grenade).Need(5, "Sticky Bombs", ItemID.StickyBomb);
			Q(Demo, Skel, true, "Bring 10 Dynamite", "Ten sticks of dynamite, please! It's my birthday. All right, it isn't. Get me the dynamite anyway!")
				.Need(10, "Dynamite", ItemID.Dynamite);
			Q(Demo, Evil, false, "Reach the Underground Desert", "I dropped a bomb down a hole in the desert and never heard it land. Go see how deep it is down there!")
				.Reach(p => p.ZoneUndergroundDesert);
			Q(Demo, HM, true, "Defeat 30 enemies with explosives", "Swords are boring! Go and blow some monsters up. Bombs, rockets, I don't mind!")
				.Kill(30, Any, KillRule.WithExplosive);

			// ---------- Dye Trader ----------
			Q(Dye, S, true, "Bring 5 Strange Plants", "Have you seen any Strange Plants, my friend? I pay very well for them. You will not know the name, but you will know it when you see one.")
				.Need(5, "Strange Plants", ItemID.StrangePlant1, ItemID.StrangePlant2, ItemID.StrangePlant3, ItemID.StrangePlant4);
			Q(Dye, S, false, "Bring 10 Orange Bloodroot or Teal Mushrooms", "Everyone wants brown this year. Brown! Bring me some orange bloodroot, or teal mushrooms, before I go mad.")
				.Need(10, "Orange Bloodroot or Teal Mushrooms", ItemID.OrangeBloodroot, ItemID.TealMushroom);
			Q(Dye, S, false, "Bring 5 Yellow Marigolds and 5 Blue Berries", "I am out of green! No, no, you do not pick green. Bring me marigolds and blue berries, and I mix it.")
				.Need(5, "Yellow Marigolds", ItemID.YellowMarigold).Need(5, "Blue Berries", ItemID.BlueBerries);
			Q(Dye, HM, false, "Bring 10 Black Ink", "I need black ink. The squid will not like it, but the squid has no taste.")
				.Need(10, "Black Ink", ItemID.BlackInk);
			Q(Dye, HM, false, "Bring 5 Pink Prickly Pears", "There is a pink pear on the cactus in the desert. Bring me five, please. And wear gloves.")
				.Need(5, "Pink Prickly Pears", ItemID.PinkPricklyPear);

			// ---------- Arms Dealer ----------
			Q(Arms, Eye, false, "Bring 200 Musket Balls", "Some guy bought every round I had. Get me two hundred Musket Balls, would you?")
				.Need(200, "Musket Balls", ItemID.MusketBall);
			Q(Arms, Eye, false, "Defeat 20 enemies with a gun", "You buy guns off me, but can you shoot? Go drop twenty of anything and I'll believe you.")
				.Kill(20, Any, KillRule.WithGun);
			Q(Arms, Evil, false, "Defeat 30 Corruption or Crimson enemies", "That evil stuff is getting close to my shop. Go shoot some of it.")
				.Kill(30, (_, p) => p.ZoneCorrupt || p.ZoneCrimson);
			Q(Arms, Evil, true, "Bring 10 Meteorite Bars", "You see that meteor come down? Bring me some bars out of it. I want to try something.")
				.Need(10, "Meteorite Bars", ItemID.MeteoriteBar);
			Q(Arms, HM, true, "Defeat 5 Mimics", "I shot a chest yesterday. It started it. There's more of them down there, so watch yourself.")
				.Kill(5, Types(Mimics));
			Q(Arms, HM, false, "Bring 200 Silver or Tungsten Bullets", "I need silver bullets, there's a werewolf hanging around. Tungsten if you're short.")
				.Need(200, "Silver or Tungsten Bullets", ItemID.SilverBullet, ItemID.TungstenBullet);
			Q(Arms, Mec, true, "Defeat 50 enemies with a gun in one night", "I bet you can't shoot fifty of them in one night. When the sun's up, the bet's off.")
				.Kill(50, Any, KillRule.WithGun | KillRule.OneNight);

			// ---------- Dryad ----------
			Q(Dryad, Evil, false, "Bring 15 Daybloom and 10 Sunflowers", "There was a meadow here before the evil got to it. Bring me some Daybloom and Sunflowers and I'll plant it again.")
				.Need(15, "Daybloom", ItemID.Daybloom).Need(10, "Sunflowers", ItemID.Sunflower);
			Q(Dryad, Evil, true, "Defeat 40 enemies in the Corruption or Crimson", "The evil is spreading faster than I can clean it up. Could you go in there and kill some of what lives in it?")
				.Kill(40, (_, p) => p.ZoneCorrupt || p.ZoneCrimson);
			Q(Dryad, Evil, false, "Bring 30 Acorns", "You've cut down a lot of trees, you know. I counted. Bring me some acorns.")
				.Need(30, "Acorns", ItemID.Acorn);
			Q(Dryad, Evil, false, "Bring 10 Blinkroot and 10 Moonglow", "I'm making medicine and I've run out of Blinkroot and Moonglow. You'll find one in the caves and the other in the jungle.")
				.Need(10, "Blinkroot", ItemID.Blinkroot).Need(10, "Moonglow", ItemID.Moonglow);
			Q(Dryad, HM, false, "Stand in the Hallow at night", "Have you been to the Hallow at night yet? You should go. It's pretty, but don't sit down.")
				.Reach(p => p.ZoneHallow && !Main.dayTime);
			Q(Dryad, HM, false, "Bring 50 Pearlstone Blocks", "I'd like some Pearlstone to put around my trees. The evil doesn't like it much.")
				.Need(50, "Pearlstone Blocks", ItemID.PearlstoneBlock);
			Q(Dryad, HM, false, "Defeat 30 Hallow enemies", "People think the Hallow is the nice one. It spreads just the same. Kill some of what lives there, please.")
				.Kill(30, (_, p) => p.ZoneHallow);
			Q(Dryad, Plant, true, "Bring 1 Life Fruit", "Life Fruit is growing in the jungle again! I haven't seen one in two hundred years. Bring me one?")
				.Need(1, "Life Fruit", ItemID.LifeFruit);

			// ---------- Painter ----------
			Q(Painter, S, false, "Bring 30 herb seeds of any kind", "I make my own paint, and I'm out of seeds to grind. Any herb seeds will do, I'll work out the colour later.")
				.Need(30, "herb seeds", Seeds);
			Q(Painter, S, false, "Bring 20 Gel and 5 Lenses", "I need gel to thicken the paint, and a few lenses. The lenses are for me. I sat on my glasses.")
				.Need(20, "Gel", ItemID.Gel).Need(5, "Lenses", ItemID.Lens);
			Q(Painter, Evil, false, "Find an underground cabin and open its chest", "I left a painting in a cabin underground and I can't remember which one. If you find a cabin, look in the chest?")
				.Reach(p => (OpenChestStyle(p) is 0 or 1) && TY(p) > Main.worldSurface + 20);
			Q(Painter, HM, true, "Bring 5 Strange Plants or 5 Black Ink", "I'm painting the Dungeon and I've used up all my black. Bring me ink, or Strange Plants if you find those first.")
				.Need(5, "Strange Plants", ItemID.StrangePlant1, ItemID.StrangePlant2, ItemID.StrangePlant3, ItemID.StrangePlant4).Or().Need(5, "Black Ink", ItemID.BlackInk);

			// ---------- Golfer ----------
			Q(Golfer, S, true, "Reach the Ocean on both sides of the world", "How far do you think it is from one beach to the other? I'd like to know before I pick a club.")
				.ReachBits(2, p => p.ZoneBeach ? (TX(p) < Main.maxTilesX / 2 ? 1 : 2) : 0);
			Q(Golfer, S, false, "Defeat 20 Vultures or Antlions in the Desert", "A vulture took my ball, and the antlions took the other one. Could you clear some of them off?")
				.Kill(20, (n, p) => (p.ZoneDesert || p.ZoneUndergroundDesert) && (n == NPCID.Vulture || n == NPCID.Antlion || n == NPCID.WalkingAntlion || n == NPCID.FlyingAntlion));
			Q(Golfer, S, false, "Reach Space", "I hit one straight up last week and it never came down. Would you go up there and have a look?")
				.Reach(p => p.ZoneSkyHeight);
			Q(Golfer, HM, true, "Defeat 15 Wyverns or Harpies", "Something with wings keeps catching my drives. Get rid of a few, please, I'm running out of balls.")
				.Kill(15, Types(NPCID.WyvernHead, NPCID.Harpy));

			// ---------- Zoologist ----------
			Q(Zoo, S, false, "Defeat a kind of enemy you've never defeated before", "I've got a blank page in the Bestiary and it's bugging me! Go beat something you've never fought before!")
				.Kill(1, Any, KillRule.NewBestiary);
			Q(Zoo, S, false, "Bring 3 Bunnies and 2 Birds", "The shelter's way too quiet! Can you catch me some bunnies and a couple of birds? Use a net, okay? Be nice!")
				.Need(3, "Bunnies", ItemID.Bunny).Need(2, "Birds", ItemID.Bird, ItemID.BlueJay, ItemID.Cardinal);
			Q(Zoo, Eye, true, "Add 25 new Bestiary entries by defeating them", "I showed someone my Bestiary and they said it looked thin! Can you help me fill it in?")
				.Kill(25, Any, KillRule.NewBestiary);
			Q(Zoo, Evil, true, "Bring 1 Gold Critter", "I saw a gold bunny and nobody believes me! Any gold critter will do, I just want to show them!")
				.Need(1, "Gold Critter", GoldCritters);
			Q(Zoo, HM, true, "Add 50 new Bestiary entries by defeating them", "There's, like, a ton of new monsters out there now! I need fifty more for the Bestiary. Please?")
				.Kill(50, Any, KillRule.NewBestiary);
			Q(Zoo, HM, false, "Bring 5 Fairies or 20 Pixie Dust", "Have you ever caught a fairy? I want to see one up close! If you can't, Pixie Dust is okay too.")
				.Need(5, "Fairies", ItemID.FairyCritterPink, ItemID.FairyCritterGreen, ItemID.FairyCritterBlue).Or().Need(20, "Pixie Dust", ItemID.PixieDust);

			// ---------- Tavernkeep ----------
			Q(Tavern, Evil, false, "Bring 10 Ale", "The regulars drank the lot, and it's not even evening. Bring me some ale and you can have one of them.")
				.Need(10, "Ale", ItemID.Ale);
			Q(Tavern, Evil, true, "Beat the Old One's Army (defeat the Dark Mage)", "The Old One's Army followed me here. Set up the crystal and keep it standing until you've dealt with their Dark Mage.")
				.Kill(1, Types(NPCID.DD2DarkMageT1, NPCID.DD2DarkMageT3));
			Q(Tavern, Evil, false, "Bring 20 Defender Medals", "I'll take Defender Medals if you've got them. I'm saving up for a new sign.")
				.Need(20, "Defender Medals", ItemID.DefenderMedal);
			Q(Tavern, Mec, true, "Beat the Old One's Army tier 2 (defeat the Ogre)", "The army's back, and this time they've got an Ogre. Don't let it anywhere near the crystal. Or the bar.")
				.Kill(1, Types(NPCID.DD2OgreT2, NPCID.DD2OgreT3));

			// ---------- Goblin Tinkerer ----------
			Q(Goblin, Gob, false, "Bring 30 Spiky Balls", "My lot threw spiky balls everywhere and I stepped on one. Pick some up for me? I can melt them down.")
				.Need(30, "Spiky Balls", ItemID.SpikyBall);
			Q(Goblin, Gob, true, "Bring 5 Tattered Cloth", "Could you get me some Tattered Cloth? It's off the old uniforms. No reason. I just miss mine a bit.")
				.Need(5, "Tattered Cloth", ItemID.TatteredCloth);
			Q(Goblin, Gob, false, "Defeat 40 goblins", "The goblins still want me back, and they aren't asking nicely. Could you get rid of some?")
				.Kill(40, (n, _) => InSet(NPCID.Sets.BelongsToInvasionGoblinArmy, n));
			Q(Goblin, Gob, true, "Bring Rocket Boots or Hermes Boots", "I had an idea about boots. Get me Rocket Boots, or Hermes Boots, anything quick. You might not get them back.")
				.Need(1, "Rocket Boots or Hermes Boots", ItemID.RocketBoots, ItemID.HermesBoots, ItemID.FlurryBoots, ItemID.SailfishBoots, ItemID.SandBoots);
			Q(Goblin, HM, true, "Defeat a Goblin Summoner", "There's a Goblin Summoner with the army now. I went to school with her. Please get rid of her.")
				.Kill(1, Types(NPCID.GoblinSummoner));

			// ---------- Witch Doctor ----------
			Q(Witch, QB, false, "Bring 15 Jungle Spores and 10 Stingers", "I must brew tonight and I have no spores. Bring stingers also. Take them from the hornet, not from your arm.")
				.Need(15, "Jungle Spores", ItemID.JungleSpores).Need(10, "Stingers", ItemID.Stinger);
			Q(Witch, QB, false, "Defeat 25 Hornets or Man Eaters", "The hornets and the man eaters have grown bold. They took my lunch. Go and remind them.")
				.Kill(25, Types(NPCID.Hornet, NPCID.HornetFatty, NPCID.HornetHoney, NPCID.HornetLeafy, NPCID.HornetSpikey, NPCID.HornetStingy, NPCID.MossHornet, NPCID.ManEater));
			Q(Witch, QB, false, "Bring 10 Vines", "I need vines to tie my totems. Rope is not the same. Do not bring me rope.")
				.Need(10, "Vines", ItemID.Vine);
			Q(Witch, QB, true, "Bring 1 Nature's Gift", "There is a flower in the jungle that helps with magic. We call it Nature's Gift. I would like one, if you can find it.")
				.Need(1, "Nature's Gift", ItemID.NaturesGift);
			Q(Witch, HM, true, "Reach the Jungle Temple", "My people know of a temple under the jungle. I have never seen it. Find it, and tell me it is real.")
				.Reach(p => NearTile(p, TileID.LihzahrdBrick, 5));
			Q(Witch, Plant, true, "Defeat 20 Lihzahrds", "The Lihzahrds will not let me into the temple. I asked politely. You do not have to.")
				.Kill(20, Types(NPCID.Lihzahrd, NPCID.LihzahrdCrawler, NPCID.FlyingSnake));

			// ---------- Mechanic ----------
			Q(Mech, Skel, false, "Bring 100 Wire", "I'm redoing the wiring in here. Whoever did it last was an idiot. Can you get me some wire?")
				.Need(100, "Wire", ItemID.Wire);
			Q(Mech, Skel, false, "Defeat 20 Dungeon skeletons", "Those skeletons had me tied up down there for ages. Go smash some, and tell them I said hi.")
				.Kill(20, Types(NPCID.AngryBones, NPCID.AngryBonesBig, NPCID.AngryBonesBigMuscle, NPCID.AngryBonesBigHelmet));
			Q(Mech, Skel, false, "Bring 5 Pressure Plates and 2 Timers", "I'm building something for the front door. Get me some pressure plates and two timers, and use the back door from now on.")
				.Need(5, "Pressure Plates", ItemID.GrayPressurePlate, ItemID.BrownPressurePlate, ItemID.BluePressurePlate, ItemID.YellowPressurePlate, ItemID.RedPressurePlate, ItemID.GreenPressurePlate)
				.Need(2, "Timers", ItemID.Timer1Second, ItemID.Timer3Second, ItemID.Timer5Second, ItemID.TimerOneFourthSecond, ItemID.TimerOneHalfSecond);
			Q(Mech, Skel, false, "Defeat 5 Cursed Skulls", "Know what's worse than a skeleton? Just the skull, flying at you. Get rid of some for me?")
				.Kill(5, Types(NPCID.CursedSkull));
			Q(Mech, HM, true, "Bring a Mechanical Eye, Worm or Skull", "Bring me one of those mechanical summoning things. The eye, the worm or the skull, any of them. I want to take it apart.")
				.Need(1, "Mechanical Eye, Worm or Skull", ItemID.MechanicalEye, ItemID.MechanicalWorm, ItemID.MechanicalSkull);

			// ---------- Clothier ----------
			Q(Cloth, Skel, false, "Bring 15 Silk", "I've worn these rags since the curse and they smell of Dungeon. Bring me some silk and I'll make something decent.")
				.Need(15, "Silk", ItemID.Silk);
			Q(Cloth, Skel, true, "Defeat 3 Dark Casters", "The Dark Casters did this to me. I can still hear them some nights. Would you deal with a few?")
				.Kill(3, Types(NPCID.DarkCaster));
			Q(Cloth, Skel, false, "Bring 30 Cobwebs", "I need cobwebs for thread. The Dungeon had plenty, but I'm not going back in there.")
				.Need(30, "Cobwebs", ItemID.Cobweb);
			Q(Cloth, Skel, true, "Bring 1 Golden Key", "I left something locked up in the Dungeon and I haven't got the key. Any Golden Key will do. Don't ask what it is.")
				.Need(1, "Golden Key", ItemID.GoldenKey);

			// ---------- Stylist ----------
			Q(Stylist, S, false, "Bring 10 Silk", "Hon, my chairs are a disgrace. Get me some silk so I can cover them up.")
				.Need(10, "Silk", ItemID.Silk);
			Q(Stylist, HM, false, "Bring 5 Spider Fangs", "Spider Fangs make great hair clips, and the spiders owe me. Grab me a few?")
				.Need(5, "Spider Fangs", ItemID.SpiderFang);
			Q(Stylist, S, true, "Defeat 15 Black Recluses or Wall Creepers", "You know those spiders that had me hanging in a web? Go kill some. I'd come with you, but no.")
				.Kill(15, Types(NPCID.BlackRecluse, NPCID.BlackRecluseWall, NPCID.WallCreeper, NPCID.WallCreeperWall));

			// ---------- Party Girl ----------
			Q(Party, S, false, "Bring 30 Confetti or 10 Balloons", "We're out of confetti! How are we out of confetti?! Balloons work too!")
				.Need(30, "Confetti", ItemID.Confetti).Or().Need(10, "Balloons", ItemID.SillyBalloonPink, ItemID.SillyBalloonPurple, ItemID.SillyBalloonGreen);
			Q(Party, S, false, "Be in the world during a Party", "There's a party coming up and you have to be there! Everyone's going! Well, everyone who lives here!")
				.Reach(p => BirthdayParty.PartyIsUp);
			Q(Party, S, false, "Bring 5 Fireworks", "I need fireworks! The Demolitionist offered to help and I said no, so please find me some!")
				.Need(5, "Fireworks", ItemID.RedRocket, ItemID.GreenRocket, ItemID.BlueRocket, ItemID.YellowRocket);
			Q(Party, HM, false, "Defeat 25 enemies during a Party", "Zombies keep coming to my parties, and they never bring anything! Kick some out for me!")
				.Kill(25, Any, KillRule.Party);

			// ---------- Wizard ----------
			Q(Wizard, HM, false, "Bring 15 Pixie Dust and 5 Fallen Stars", "I'm working on a spell and I need Pixie Dust and a few stars. It might also need an egg. I'll look it up.")
				.Need(15, "Pixie Dust", ItemID.PixieDust).Need(5, "Fallen Stars", ItemID.FallenStar);
			Q(Wizard, HM, true, "Defeat 3 Chaos Elementals", "A Chaos Elemental keeps moving my furniture. It could be me, I suppose, but go and get rid of a few anyway.")
				.Kill(3, Types(NPCID.ChaosElemental));
			Q(Wizard, HM, false, "Bring 10 Crystal Shards", "Have you got any Crystal Shards? I had some. They could be in my other hat.")
				.Need(10, "Crystal Shards", ItemID.CrystalShard);
			Q(Wizard, HM, false, "Bring 5 Souls of Light and 5 Souls of Night", "I need Souls of Light and Souls of Night, five of each. Keep them in separate bags or you'll be sorry.")
				.Need(5, "Souls of Light", ItemID.SoulofLight).Need(5, "Souls of Night", ItemID.SoulofNight);
			Q(Wizard, Mec, false, "Bring 1 Spell Tome", "I can't find my spell book. Bring me any Spell Tome, they all start the same way.")
				.Need(1, "Spell Tome", ItemID.SpellTome);
			Q(Wizard, Plant, true, "Defeat 5 Necromancers or Ragged Casters", "Those casters in the Dungeon used to be in my class. They were awful then too. Go and stop a few of them.")
				.Kill(5, Types(NPCID.Necromancer, NPCID.NecromancerArmored, NPCID.RaggedCaster, NPCID.RaggedCasterOpenCoat));

			// ---------- Tax Collector ----------
			Q(Tax, HM, false, "Bring 5 Gold Coins for the town", "Your taxes are late. Five gold, and don't tell me you haven't got it. I can hear it jingling.")
				.Coins(50000);
			Q(Tax, HM, false, "Defeat 10 enemies during a Blood Moon", "Nobody answers the door on a Blood Moon! How am I meant to collect? Get those things off the street.")
				.Kill(10, Any, KillRule.BloodMoon);
			Q(Tax, Mec, true, "Bring 25 Gold Coins", "There's a new tax, twenty-five gold. What's it for? It's for asking questions.")
				.Coins(250000);

			// ---------- Pirate ----------
			Q(Pirate, Pir, true, "Defeat 50 Pirate Invasion enemies", "Me old crew's back, and they still say I owe 'em money! Sort 'em out, matey!")
				.Kill(50, (n, _) => InSet(NPCID.Sets.BelongsToInvasionPirate, n));
			Q(Pirate, Pir, false, "Bring 10 Bubbles or 3 Pirate Maps", "I be needin' a bath. Bring me some bubbles! Or some Pirate Maps, and I'll skip the bath.")
				.Need(10, "Bubbles", ItemID.Bubble).Or().Need(3, "Pirate Maps", ItemID.PirateMap);
			Q(Pirate, Pir, false, "Open a Water Chest on the ocean floor", "There be chests at the bottom of the sea, and me knees are too bad for divin'. Go open one for me!")
				.Reach(p => OpenChestStyle(p) == 17);
			Q(Pirate, Pir, true, "Defeat the Flying Dutchman", "The Flying Dutchman's been seen about! She owes me a leg! Sink her!")
				.Kill(1, Types(NPCID.PirateShip));

			// ---------- Steampunker ----------
			Q(Steam, Mec, true, "Bring 15 Hallowed Bars", "I need Hallowed Bars, about fifteen. The jetpack's a bit wobbly and I'd rather it wasn't.")
				.Need(15, "Hallowed Bars", ItemID.HallowedBar);
			Q(Steam, Mec, false, "Defeat 20 Hardmode Desert enemies", "I took the bike out in the desert and something ate the back wheel. Go and get even for me, love.")
				.Kill(20, (_, p) => Main.hardMode && (p.ZoneDesert || p.ZoneUndergroundDesert));
			Q(Steam, Mec, false, "Bring 5 Solutions", "I've run out of solution for the Clentaminator. Any colour's fine, it's only for testing.")
				.Need(5, "Solutions", ItemID.GreenSolution, ItemID.BlueSolution, ItemID.PurpleSolution, ItemID.DarkBlueSolution, ItemID.RedSolution, ItemID.SandSolution, ItemID.SnowSolution, ItemID.DirtSolution);
			Q(Steam, Mec, false, "Bring 30 Cogs", "Have you got any cogs? I sold you mine, didn't I? Well, I want some back.")
				.Need(30, "Cogs", ItemID.Cog);

			// ---------- Truffle ----------
			Q(Truffle, HM, false, "Bring 30 Glowing Mushrooms", "Could you fetch some Glowing Mushrooms? They're for company, not for eating! You weren't going to eat them, were you?")
				.Need(30, "Glowing Mushrooms", ItemID.GlowingMushroom);
			Q(Truffle, HM, false, "Defeat 25 Glowing Mushroom biome enemies", "Something at home keeps nibbling on me. Could you go and scare a few of them off? Please?")
				.Kill(25, (_, p) => p.ZoneGlowshroom);
			Q(Truffle, HM, true, "Bring 3 Glowing Snails", "I used to have pet snails. The glowing kind. Could you find me some? You'll need a Bug Net.")
				.Need(3, "Glowing Snails", ItemID.GlowingSnail);

			// ---------- Cyborg ----------
			Q(Cyborg, Plant, true, "Defeat 10 Martian enemies", "There are Martians about, and they keep trying to update me. Shoot some, will you?")
				.Kill(10, (n, _) => InSet(NPCID.Sets.BelongsToInvasionMartianMadness, n));
			Q(Cyborg, Plant, false, "Bring 10 Chlorophyte Bars", "My left arm needs replacing. Ten Chlorophyte Bars should cover it. Eleven if you want it to wave.")
				.Need(10, "Chlorophyte Bars", ItemID.ChlorophyteBar);
			Q(Cyborg, Plant, false, "Bring 50 Rockets", "I'm down to my last rocket, and I'm sitting on it. Bring me fifty more.")
				.Need(50, "Rockets", ItemID.RocketI);
			Q(Cyborg, Golem, true, "Defeat the Martian Saucer", "That saucer's been following me around for a week. Shoot it down. Aim for the guns first.")
				.Kill(1, Types(NPCID.MartianSaucerCore));

			// ---------- Santa Claus ----------
			Q(Santa, Frost, true, "Reach wave 5 of the Frost Moon", "Ho ho ho! Someone's sent monsters after my presents. Hold them off to wave 5 of the Frost Moon and you're on the nice list!")
				.Reach(p => Main.snowMoon && NPC.waveNumber >= 5);
			Q(Santa, Frost, false, "Bring 30 Snow Blocks and 10 Ice Blocks", "The workshop roof's come in again. Could you bring me some snow and ice? We build with what we've got.")
				.Need(30, "Snow Blocks", ItemID.SnowBlock).Need(10, "Ice Blocks", ItemID.IceBlock);
			Q(Santa, Frost, false, "Defeat 25 Frost Legion enemies", "Have you met those gangster snowmen? They told the children I'm retired! Go and melt a few.")
				.Kill(25, (n, _) => InSet(NPCID.Sets.BelongsToInvasionFrostLegion, n));

			// ---------- Princess ----------
			Q(Princess, S, false, "Bring 10 flowers or a Jungle Rose", "I'd love some flowers for my room! Any kind you like, or a Jungle Rose if you see one!")
				.Need(10, "flowers", Herbs).Or().Need(1, "Jungle Rose", ItemID.JungleRose);
			Q(Princess, HM, false, "Reach a Floating Island", "Is it true there are islands in the sky? With houses on them? Go and look, and tell me everything!")
				.Reach(p => p.ZoneSkyHeight && NearTile(p, TileID.Sunplate, 10));
			Q(Princess, Plant, true, "Bring 1 Prismatic Lacewing", "I saw a butterfly in the Hallow and it was every colour at once! Could you catch me one? Please be gentle!")
				.Need(1, "Prismatic Lacewing", ItemID.EmpressButterfly);
			Q(Princess, Plant, true, "Bring a Pumpkin Moon or Frost Moon boss drop", "I want something scary for my wall! Can you bring me a prize from the Pumpkin Moon or the Frost Moon?")
				.Need(1, "Pumpkin or Frost Moon boss drop", MoonBossDrops);

			// ---------- Travelling Merchant (Damar, 25 Dec) ----------
			// He leaves at dusk, so nothing here has to be handed to him in person: the Guide takes it too.
			Q(Traveller, S, false, "Visit the Desert, the Snow and the Jungle", "I'm thinking of trying the desert next, or the snow, or the jungle. Go and see if anyone lives there who isn't trying to bite.")
				.ReachBits(3, p => (p.ZoneDesert ? 1 : 0) | (p.ZoneSnow ? 2 : 0) | (p.ZoneJungle ? 4 : 0));
			Q(Traveller, S, false, "Bring 5 Coral and 5 Seashells", "I know a town a long way from the sea where they'll buy any old shell. Get me some, and coral too.")
				.Need(5, "Coral", ItemID.Coral).Need(5, "Seashells", ItemID.Seashell);
			Q(Traveller, S, false, "Bring 3 Sapphires and 3 Emeralds", "I've got a buyer for sapphires and emeralds. He says he's a sultan. He's paying, so he's a sultan.")
				.Need(3, "Sapphires", ItemID.Sapphire).Need(3, "Emeralds", ItemID.Emerald);
			Q(Traveller, S, true, "Bring 1 Magic Mirror or Ice Mirror", "Is it true you've got a mirror that takes you home? Do you know how much I walk? Find me one!")
				.Need(1, "Magic Mirror or Ice Mirror", ItemID.MagicMirror, ItemID.IceMirror);
			Q(Traveller, Evil, false, "Bring 10 Sturdy Fossils", "I sold a man a dinosaur last month, and now he wants to see it. Get me some fossils, quick.")
				.Need(10, "Sturdy Fossils", ItemID.FossilOre);
			Q(Traveller, HM, false, "Defeat 20 Mummies", "Mummies chased me for two days on the way here. Thin them out before I have to go back, would you?")
				.Kill(20, Types(NPCID.Mummy, NPCID.DarkMummy, NPCID.LightMummy, NPCID.BloodMummy));
			Q(Traveller, HM, true, "Visit Space, the Ocean and the Underworld", "I tell people I've been to space, to the sea and to the Underworld. I've been to the sea. Go and see the rest so I can get the details right.")
				.ReachBits(3, p => (p.ZoneSkyHeight ? 1 : 0) | (p.ZoneBeach ? 2 : 0) | (p.ZoneUnderworldHeight ? 4 : 0));
			Q(Traveller, Plant, true, "Bring 10 Ectoplasm", "A customer wants to buy a ghost. I told her Ectoplasm is a ghost in a jar. Get me ten, and don't tell her.")
				.Need(10, "Ectoplasm", ItemID.Ectoplasm);

			// ---------- Beat the next boss (Damar, 23 Dec): offered only until the world has beaten it ----------
			Q(Guide, S, true, "Defeat King Slime", "You're not going to believe this, but there's a slime with a crown on. It's huge! Somebody ought to fight it, and I'm looking at you.")
				.Boss(() => NPC.downedSlimeKing, NPCID.KingSlime);
			Q(Guide, S, true, "Defeat the Eye of Cthulhu", "You know when you feel like you're being watched? It's a giant eye. Make a Suspicious Looking Eye, use it at night, and go get it!")
				.Boss(() => NPC.downedBoss1, NPCID.EyeofCthulhu);
			Q(Guide, Eye, true, "Defeat the Eater of Worlds or the Brain of Cthulhu", "Keep smashing those orbs or hearts and something big is going to come and complain. Put some better gear on first, all right?")
				.EvilBossQuest(() => NPC.downedBoss2);
			Q(Merchant, Eye, true, "Defeat Queen Bee", "I can't keep honey on the shelf, and the Queen Bee is sitting on all of it. Do something about her, would you?")
				.Boss(() => NPC.downedQueenBee, NPCID.QueenBee);
			Q(Zoo, S, true, "Defeat Deerclops", "There's a giant deer thing in the snow with one eye! I want to draw it, but it keeps trying to eat me!")
				.Boss(() => NPC.downedDeerclops, NPCID.Deerclops);
			Q(Merchant, Evil, true, "Defeat Skeletron", "There's an old man by the Dungeon who won't buy a thing. He says he's cursed. Go and see him at night, maybe you can fix it.")
				.Boss(() => NPC.downedBoss3, NPCID.SkeletronHead);
			Q(Guide, Skel, true, "Defeat the Wall of Flesh", "Right, this one's awkward. There's a monster at the bottom of the world, and I'm sort of attached to it. Go and kill it. Don't worry about me.")
				.Boss(() => Main.hardMode, NPCID.WallofFlesh);
			Q(Mech, HM, true, "Defeat the Destroyer", "You know that giant mechanical worm? I may have helped draw it. They didn't give me a choice! Go and break it.")
				.Boss(() => NPC.downedMechBoss1, NPCID.TheDestroyer);
			Q(Mech, HM, true, "Defeat the Twins", "There's a pair of mechanical eyes out there, and one shoots fire. Take out both or you'll be at it all night.")
				.Boss(() => NPC.downedMechBoss2, NPCID.Retinazer, NPCID.Spazmatism);
			Q(Mech, HM, true, "Defeat Skeletron Prime", "They rebuilt Skeletron with a saw and a cannon. Who does that? Go for the head if the arms get annoying.")
				.Boss(() => NPC.downedMechBoss3, NPCID.SkeletronPrime);
			Q(Dryad, Mec, true, "Defeat Plantera", "The jungle woke up when you broke those machines. Look for a pink bulb down there. When you break it, start running.")
				.Boss(() => NPC.downedPlantBoss, NPCID.Plantera).When(() => NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3);
			Q(Witch, Plant, true, "Defeat Golem", "The Lihzahrds pray to a stone thing in their temple. Put a power cell on the altar and it will wake. Then break it.")
				.Boss(() => NPC.downedGolemBoss, NPCID.Golem);
			Q(Pirate, HM, true, "Defeat Duke Fishron", "There be a pig in the sea with wings and teeth. I ain't been drinkin'! Fish for him with a Truffle Worm, ye'll see!")
				.Boss(() => NPC.downedFishron, NPCID.DukeFishron);
			Q(Princess, HM, true, "Defeat the Empress of Light", "There's an Empress in the Hallow, but she only comes if you hurt one of her butterflies. I couldn't do it. Could you?")
				.Boss(() => NPC.downedEmpressOfLight, NPCID.HallowBoss);
			Q(Wizard, Golem, true, "Defeat the Lunatic Cultist", "There are some men in hoods chanting outside the Dungeon. I asked if I could join in and they were very rude. Stop them, would you?")
				.Boss(() => NPC.downedAncientCultist, NPCID.CultistBoss);
			Q(Guide, Golem, true, "Defeat the Moon Lord", "Well, this is it. It's the Moon Lord. I'd give you some advice, but you've been better at this than me for ages. Go get him!")
				.Boss(() => NPC.downedMoonlord, NPCID.MoonLordCore).When(() => NPC.downedTowers || NPC.downedAncientCultist);

			// ---------- Town pets and slimes ----------
			Q(Pets, S, false, "Bring 20 fish of any kind", "The pet pushes its empty bowl over to you and sits down next to it.")
				.Need(20, "fish", Fish);
			Q(Slimes, S, false, "Bring 50 Gel", "The town slime bounces against your leg, then against your bag. It can smell gel in there.")
				.Need(50, "Gel", ItemID.Gel);
			Q(Slimes, HM, true, "Take part in defeating Queen Slime", "The town slime is hiding under the table. Queen Slime wants it back.")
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
