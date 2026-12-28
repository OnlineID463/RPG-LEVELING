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
		public string Objective;
		private string voice, about, laterVoice, laterAbout;
		private Func<bool> later;
		private bool IsLater => later != null && later();
		/// <summary>What the NPC says when asking. Changes with the world when Later is set.</summary>
		public string Voice { get => IsLater ? laterVoice : voice; set => voice = value; }
		public string About { get => IsLater && laterAbout != null ? laterAbout : about; set => about = value; }
		/// <summary>Damar (28 Dec): every quest has a name, and a short overview for the Journal. A story step also has a line
		/// on how it ended, so the story still makes sense when the next step comes much later.</summary>
		public string Name, Recap;
		/// <summary>Damar (28 Dec): the Dye Trader's ordinary quests also pay dyes that match what was brought. Gets the items handed in.</summary>
		public Func<Dictionary<int, int>, List<(int Type, int Count)>> Dyes;
		public string DyeText;
		public QuestDef PaysDye(string text, Func<Dictionary<int, int>, List<(int, int)>> dyes) { DyeText = text; Dyes = dyes; return this; }
		/// <summary>Six of one dye, the number the Dye Trader gives for a Strange Plant.</summary>
		public QuestDef PaysDye(int dye) => PaysDye(QuestChain.Name(dye, DyeTrades.PerDye), _ => new() { (dye, DyeTrades.PerDye) });
		/// <summary>Damar (28 Dec): lines fit what has already happened. From then on the NPC says this instead.</summary>
		public QuestDef Later(Func<bool> when, string voice, string about = null) { later = when; laterVoice = voice; laterAbout = about; return this; }
		/// <summary>For a boss quest picked up earlier when this world has already beaten the boss.</summary>
		public QuestDef Again(string voice, string about = null) => Later(Until, voice, about);
		/// <summary>The name, with the story and the part for a story step.</summary>
		public string FullName => Chain == null ? Name : $"{Chain.Title}, part {Step + 1}: {Name}";
		public QuestDef Named(string name, string about, string recap = null) { Name = name; About = about; Recap = recap; return this; }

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
			Q(Guide, S, false, "Bring 50 Wood and 20 Gel", "So, uh, somebody slept on my floor last night. We really need another house. Can you get some wood and gel? I'll help! Well, I'll hold the ladder.")
				.Named("Not Enough Beds", "More people keep moving in and the town has run out of beds. The Guide wants to build another house.")
				.Need(50, "Wood", ItemID.Wood).Need(20, "Gel", ItemID.Gel);
			Q(Guide, S, false, "Defeat 15 slimes", "There was a slime in my chair this morning. Just sat there, like it lived here! Can you clear some of them out? I'd quite like my chair back.")
				.Named("Slime in My Chair", "Slimes are turning up all over town. One of them got into the Guide's house and sat in his chair.")
				.Kill(15, (n, _) => n >= 0 && n < NPCID.Count && ContentSamples.NpcsByNetId.TryGetValue(n, out var s) && s.aiStyle == NPCAIStyleID.Slime && !s.boss);
			Q(Guide, S, false, "Reach the Underground layer", "You haven't been down the caves yet? Oh, you've got to go, it's great! Take loads of torches, though. I got lost once and it was horrible.")
				.Named("What's Down There", "You've only seen the surface so far. The Guide thinks it's time you had a look underground.")
				.Reach(p => p.ZoneRockLayerHeight || p.ZoneDirtLayerHeight && TY(p) > Main.worldSurface + 30)
				.Later(() => NPC.downedBoss2 || Main.hardMode, "I finally went down the caves yesterday! For about a minute. Can you go down and see if my torch is still there?", "The Guide finally went down into the caves. He lasted about a minute and left his torch behind.");
			Q(Guide, S, true, "Bring 1 Life Crystal", "Okay, this is embarrassing. I tell everybody to go and find Life Crystals and I've never even seen one. Can you get me one? Don't tell anyone.")
				.Named("Never Held One", "The Guide tells everyone to look for Life Crystals, but he's never had one in his hands.")
				.Need(1, "Life Crystal", ItemID.LifeCrystal);
			Q(Guide, S, true, "Find a Living Tree's hidden room and open its chest", "Hey, did you know some of those giant trees have got a room under them? With a chest and everything! Go and have a look, then tell me what was in it.")
				.Named("Under the Roots", "Some giant trees have a secret room under their roots. The Guide wants you to find one and see what's in the chest.")
				.Reach(p => OpenChestStyle(p) == 12);
			Q(Guide, Eye, true, "Find a Shadow Orb or Crimson Heart", "So I went near one of those evil chasms and I could hear a heartbeat. I'm not even joking. Can you go and see what it is? I'm, uh, busy.")
				.Named("It Has a Pulse", "Something is beating at the bottom of the evil chasms. The Guide is far too scared to go and look himself.")
				.Reach(p => NearTile(p, TileID.ShadowOrbs, 6));
			Q(Guide, Eye, false, "Defeat 25 Demon Eyes at night", "I haven't slept in days. There's a Demon Eye at my window every night and it just stares at me. I've tried closing the curtains. Please, do something!")
				.Named("Eyes at the Window", "Demon Eyes stare in at the Guide's window every night. He's sleeping in a cupboard.")
				.Kill(25, (n, _) => ContentSamples.NpcsByNetId.TryGetValue(n, out var s) && s.aiStyle == NPCAIStyleID.DemonEye, KillRule.Night);
			Q(Guide, Skel, true, "Reach the Dungeon's lowest level", "The Dungeon's open! How deep do you reckon it goes? I'd come with you, but, you know... skeletons.")
				.Named("How Far Down", "Nobody could get into the Dungeon until now. The Guide has always wondered how deep it goes.")
				.Reach(p => p.ZoneDungeon && TY(p) > Main.rockLayer)
				.Later(() => Main.hardMode, "You've been in and out of that Dungeon for ages and you've never told me how deep it goes! Can you go right to the bottom and have a look?", "You've been to the Dungeon plenty of times. The Guide still wants to know how deep it goes.");
			Q(Guide, HM, true, "Reach the far edge of the Underworld", "Something's up with the Underworld. It's been weird ever since you killed the Wall. Can you go right to the far end and tell me what's there?")
				.Named("To the Far End", "The Underworld changed when the Wall of Flesh died. The Guide wants to know what it's like at the far end.")
				.Reach(p => p.ZoneUnderworldHeight && (TX(p) < 250 || TX(p) > Main.maxTilesX - 250));

			// ---------- Merchant ----------
			Q(Merchant, S, false, "Bring 40 Gel", "I'm out of torches and I've got no gel to make more! It's nearly dark! Get me some and I'll pay you properly.")
				.Named("Out of Torches", "The Merchant sold his last torch and has no gel to make more. It's getting dark.")
				.Need(40, "Gel", ItemID.Gel);
			Q(Merchant, S, false, "Bring 15 Copper or Tin Bars", "Got any copper going spare? Tin's fine too. People keep asking and I hate saying no to money.")
				.Named("Copper Going Spare", "Customers keep asking the Merchant for copper. He hates turning money away.")
				.Need(15, "Copper or Tin Bars", ItemID.CopperBar, ItemID.TinBar);
			Q(Merchant, S, false, "Bring 10 Iron or Lead Bars", "I promised a man ten bars of iron and I don't have ten bars of iron. Help me out? He'll take lead.")
				.Named("Ten Bars Short", "The Merchant promised a man ten bars of iron before he'd checked whether he had any.")
				.Need(10, "Iron or Lead Bars", ItemID.IronBar, ItemID.LeadBar);
			Q(Merchant, S, true, "Find a Gold Chest underground and open it", "I keep hearing about gold chests in the caves. Open one for me, will you? I want to know if it's worth sending someone.")
				.Named("Is It Worth It", "The Merchant has heard about gold chests in the caves. He wants you to open one and see if they're worth the trouble.")
				.Reach(p => OpenChestStyle(p) == 1 && TY(p) > Main.worldSurface);
			Q(Merchant, S, false, "Bring 3 Gold or Platinum Bars", "A rich fellow wants gold bars and he hasn't asked the price. Quick, before he does! Platinum will do too.")
				.Named("No Questions Asked", "A rich customer wants gold bars and hasn't asked the price. The Merchant wants to sell before he does.")
				.Need(3, "Gold or Platinum Bars", ItemID.GoldBar, ItemID.PlatinumBar);
			Q(Merchant, Eye, false, "Bring 10 Fallen Stars", "Wizards pay silly prices for Fallen Stars. Pick some up tonight, they're gone by morning.")
				.Named("Gone by Morning", "Wizards pay far too much for Fallen Stars. The Merchant wants some before the sun comes up.")
				.Need(10, "Fallen Stars", ItemID.FallenStar);
			Q(Merchant, HM, false, "Bring 10 Cobalt or Palladium Bars", "That new ore you've been digging up, cobalt or palladium or whatever you've got. I want to be the first to sell it.")
				.Named("First on the Market", "New ore has turned up underground. The Merchant wants to sell it before anyone else can.")
				.Need(10, "Cobalt or Palladium Bars", ItemID.CobaltBar, ItemID.PalladiumBar);
			Q(Merchant, HM, true, "Defeat 10 Mimics", "I bought a chest and it bit me! Go and kill some Mimics. No, I'm not getting my money back.")
				.Named("No Refunds", "The Merchant bought a chest and it bit him. He wants the rest of the Mimics dealt with.")
				.Kill(10, Types(Mimics));
			Q(Merchant, Skel, false, "Bring 15 Silk", "That old man from the Dungeon's all better and he's a tailor now! He still won't buy a thing, but he might if I sold silk. Bring me some, would you?")
				.Named("He Still Won't Buy", "The old man from the Dungeon is cured and has moved in as a tailor. The Merchant hopes to sell him some silk.")
				.Need(15, "Silk", ItemID.Silk).When(() => NPC.AnyNPCs(NPCID.Clothier));

			// ---------- Nurse ----------
			Q(Nurse, S, false, "Bring 5 Lesser Healing Potions", "I've got one potion left and you people keep falling off things. Bring me some Lesser Healing Potions.")
				.Named("Last Potion", "The Nurse has one potion left. People in this town keep falling off things.")
				.Need(5, "Lesser Healing Potions", ItemID.LesserHealingPotion);
			Q(Nurse, S, false, "Bring 10 Mushrooms", "Could you pick me some mushrooms? The red ones. If they glow, leave them alone.")
				.Named("Not the Glowing Ones", "The Nurse uses red mushrooms in her medicine. The glowing kind would be a bad idea.")
				.Need(10, "Mushrooms", ItemID.Mushroom);
			Q(Nurse, Eye, false, "Bring 5 Healing Potions", "You lot are coming in with worse holes than before. I need proper Healing Potions now.")
				.Named("Bigger Holes", "Your injuries are getting worse. The Nurse's weaker potions can't keep up.")
				.Need(5, "Healing Potions", ItemID.HealingPotion);
			Q(Nurse, Eye, false, "Bring 3 Bottled Honey", "Get me some bottled honey. It's good for burns. Nice in tea, too.")
				.Named("Good in Tea", "Honey works well on burns. The Nurse also likes it in her tea.")
				.Need(3, "Bottled Honey", ItemID.BottledHoney);
			Q(Nurse, HM, true, "Bring 5 Greater Healing Potions", "What are you even fighting out there? The normal potions aren't doing it. I need Greater ones.")
				.Named("The Strong Stuff", "Hardmode monsters hit harder than anything the Nurse has treated before. She needs stronger potions.")
				.Need(5, "Greater Healing Potions", ItemID.GreaterHealingPotion);
			Q(Nurse, HM, true, "Defeat 20 Hardmode enemies without drinking a healing potion", "You drink too many potions. Go and kill twenty things without one. If you cheat you start over.")
				.Named("Cutting Down", "The Nurse thinks you drink too many potions. She wants to see you manage without them.")
				.Kill(20, Any, KillRule.NoPotion);
			Q(Nurse, Plant, true, "Defeat 20 Dungeon enemies while below half life", "Everyone panics when they're bleeding. Go fight in the Dungeon at half health and practice not doing that.")
				.Named("Don't Panic", "People panic when they're hurt and make mistakes. The Nurse wants you to practise fighting in the Dungeon while injured.")
				.Kill(20, (_, p) => p.ZoneDungeon, KillRule.BelowHalfLife);

			// ---------- Demolitionist ----------
			Q(Demo, S, false, "Bring 100 Stone Blocks", "I only wanted a door in this wall and now there's no wall! Get me some stone, quick, before anyone sees!")
				.Named("A Door Would Be Nice", "The Demolitionist wanted a door in his wall, so he used a bomb. Now he needs stone for a new wall.")
				.Need(100, "Stone Blocks", ItemID.StoneBlock);
			Q(Demo, S, false, "Defeat 10 Antlions", "Antlions got into my powder kegs! Kill some for me, will ya? I'd do it, but I'd lose the kegs.")
				.Named("Antlions in the Powder", "Antlions have got into the Demolitionist's powder kegs. He can't use bombs on them without losing the kegs.")
				.Kill(10, Types(NPCID.Antlion, NPCID.WalkingAntlion, NPCID.GiantWalkingAntlion, NPCID.FlyingAntlion, NPCID.GiantFlyingAntlion));
			Q(Demo, S, false, "Bring 60 Gel", "My sticky bombs ain't sticky enough! One fell off the ceiling! Get me some gel, loads of it!")
				.Named("Not Sticky Enough", "One of the Demolitionist's sticky bombs fell off the ceiling. He wants more gel on the next batch.")
				.Need(60, "Gel", ItemID.Gel);
			Q(Demo, Skel, true, "Bring 10 Hellstone Bars", "I want to put Hellstone in my dynamite! Get me ten bars, please! It's my birthday. All right, it isn't. Get them anyway!")
				.Named("It's Not My Birthday", "The Demolitionist wants Hellstone for his birthday, to put in his dynamite. It isn't his birthday.")
				.Need(10, "Hellstone Bars", ItemID.HellstoneBar);
			Q(Demo, Evil, false, "Reach the Underground Desert", "I dropped a bomb down a hole in the desert and never heard it land. Go see how deep it is down there!")
				.Named("Never Heard It Land", "The Demolitionist dropped a bomb down a hole in the desert and never heard it land. He wants to know how deep it goes.")
				.Reach(p => p.ZoneUndergroundDesert);
			Q(Demo, HM, true, "Defeat 30 enemies with explosives", "Swords are boring! Go and blow some monsters up. Bombs, rockets, I don't mind!")
				.Named("Swords Are Boring", "The Demolitionist is tired of watching you use a sword. He wants to see some explosions.")
				.Kill(30, Any, KillRule.WithExplosive);

			// ---------- Dye Trader ----------
			Q(Dye, S, true, "Bring 5 Strange Plants", "Have you seen any Strange Plants, my friend? I pay very well for them. You will not know the name, but you will know it when you see one.")
				.Named("Worth Every Coin", "Strange Plants make the rarest dyes. The Dye Trader pays well for any you find.")
				.Need(5, "Strange Plants", ItemID.StrangePlant1, ItemID.StrangePlant2, ItemID.StrangePlant3, ItemID.StrangePlant4)
				.PaysDye("30 rare dyes", DyeTrades.Strange);
			Q(Dye, S, false, "Bring 10 Orange Bloodroot or Teal Mushrooms", "Everyone wants brown this year. Brown! Bring me some orange bloodroot, or teal mushrooms, before I go mad.")
				.Named("Anything but Brown", "Everyone is asking the Dye Trader for brown this year. He can't stand it and wants to work with a real colour.")
				.Need(10, "Orange Bloodroot or Teal Mushrooms", ItemID.OrangeBloodroot, ItemID.TealMushroom)
				.PaysDye("6 Orange or Teal Dye", DyeTrades.OrangeOrTeal);
			Q(Dye, S, false, "Bring 5 Yellow Marigolds and 5 Blue Berries", "I am out of green! No, no, you do not pick green. Bring me marigolds and blue berries. I will mix it.")
				.Named("How to Make Green", "The Dye Trader has no green left. He mixes it himself from yellow and blue.")
				.Need(5, "Yellow Marigolds", ItemID.YellowMarigold).Need(5, "Blue Berries", ItemID.BlueBerries).PaysDye(ItemID.GreenDye);
			Q(Dye, HM, false, "Bring 10 Black Ink", "I need black ink. The squid will not like it, but the squid has no taste.")
				.Named("Blacker Than Black", "The best black dye comes from squid. The Dye Trader isn't worried about what the squid think.")
				.Need(10, "Black Ink", ItemID.BlackInk).PaysDye(ItemID.BlackDye);
			Q(Dye, HM, false, "Bring 5 Pink Prickly Pears", "There is a pink pear on the cactus in the desert. Bring me five, please. And wear gloves.")
				.Named("Mind the Spines", "Pink pears grow on cactus in the desert. The Dye Trader wants them for a new pink.")
				.Need(5, "Pink Prickly Pears", ItemID.PinkPricklyPear).PaysDye(ItemID.PinkDye);

			// ---------- Arms Dealer ----------
			Q(Arms, Eye, false, "Bring 20 Iron or Lead Bars", "Some guy bought every round I had. Get me some iron or lead and I'll make more.")
				.Named("Sold Out", "One customer bought every bullet in the shop. The Arms Dealer needs metal to make more.")
				.Need(20, "Iron or Lead Bars", ItemID.IronBar, ItemID.LeadBar);
			Q(Arms, Eye, false, "Defeat 20 enemies with a gun", "You buy guns off me, but can you shoot? Go drop twenty of anything and I'll believe you.")
				.Named("Prove It", "The Arms Dealer sells you guns, but he isn't sure you can hit anything.")
				.Kill(20, Any, KillRule.WithGun);
			Q(Arms, Evil, false, "Defeat 30 Corruption or Crimson enemies", "That evil stuff is getting close to my shop. Go shoot some of it.")
				.Named("Too Close to the Shop", "The evil is spreading towards the Arms Dealer's shop. He'd like it to stop.")
				.Kill(30, (_, p) => p.ZoneCorrupt || p.ZoneCrimson);
			Q(Arms, Evil, true, "Bring 10 Meteorite Bars", "You see that meteor come down? Bring me some bars out of it. I want to try something.")
				.Named("Something New to Shoot", "A meteor came down nearby. The Arms Dealer wants to see what its metal can do.")
				.Need(10, "Meteorite Bars", ItemID.MeteoriteBar);
			Q(Arms, HM, true, "Defeat 5 Mimics", "I shot a chest yesterday. It started it. There's more of them down there, so watch yourself.")
				.Named("It Started It", "A chest attacked the Arms Dealer, so he shot it. There are more like it underground.")
				.Kill(5, Types(Mimics));
			Q(Arms, HM, false, "Bring 15 Silver or Tungsten Bars", "There's a werewolf hanging around and I'm out of silver. Get me some bars and I'll make the bullets. Tungsten if you're short.")
				.Named("Werewolf Problem", "There's a werewolf hanging around town at night. The Arms Dealer needs silver to make bullets.")
				.Need(15, "Silver or Tungsten Bars", ItemID.SilverBar, ItemID.TungstenBar);
			Q(Arms, Mec, true, "Defeat 50 enemies with a gun in one night", "I bet you can't shoot fifty of them in one night. When the sun's up, the bet's off.")
				.Named("Fifty by Sunrise", "The Arms Dealer has bet that you can't shoot fifty enemies in one night.")
				.Kill(50, Any, KillRule.WithGun | KillRule.OneNight);

			// ---------- Dryad ----------
			Q(Dryad, Evil, false, "Bring 20 Daybloom", "There was a meadow here before the evil got to it. Bring me some Daybloom and I'll plant it again.")
				.Named("The Old Meadow", "There was a meadow here before the evil reached it. The Dryad wants to plant it again.")
				.Need(20, "Daybloom", ItemID.Daybloom);
			Q(Dryad, Evil, true, "Defeat 40 enemies in the Corruption or Crimson", "The evil is spreading faster than I can clean it up. Could you go in there and kill some of what lives in it?")
				.Named("Holding It Back", "The evil is spreading faster than the Dryad can clean it up. She needs help thinning it out.")
				.Kill(40, (_, p) => p.ZoneCorrupt || p.ZoneCrimson);
			Q(Dryad, Evil, false, "Bring 5 Worms", "You've cut down a lot of trees, you know. I counted. I'm planting new ones and they need better soil, so could you find me some worms?")
				.Named("I Counted", "You've cut down a lot of trees. The Dryad has been keeping count. She's planting new ones and wants worms for the soil.")
				.Need(5, "Worms", ItemID.Worm, ItemID.EnchantedNightcrawler);
			Q(Dryad, Evil, false, "Bring 10 Blinkroot and 10 Moonglow", "I'm making medicine and I've run out of Blinkroot and Moonglow. You'll find one in the caves and the other in the jungle.")
				.Named("Two Kinds of Root", "The Dryad is making medicine and needs herbs from the caves and the jungle.")
				.Need(10, "Blinkroot", ItemID.Blinkroot).Need(10, "Moonglow", ItemID.Moonglow);
			Q(Dryad, HM, false, "Stand in the Hallow at night", "Have you been to the Hallow at night yet? You should go. It's pretty, but don't sit down.")
				.Named("Don't Sit Down", "The Hallow is beautiful at night. The Dryad thinks you should see it once, as long as you keep moving.")
				.Reach(p => p.ZoneHallow && !Main.dayTime);
			Q(Dryad, HM, false, "Bring 50 Clay Blocks", "I'm digging a ditch around my trees so the evil can't get to them. Could you bring me some clay to line it?")
				.Named("A Ditch Round the Trees", "The evil can't spread through clay. The Dryad wants to line a ditch with it to protect her trees.")
				.Need(50, "Clay Blocks", ItemID.ClayBlock);
			Q(Dryad, HM, false, "Defeat 30 Hallow enemies", "People think the Hallow is the nice one. It spreads just the same. Kill some of what lives there, please.")
				.Named("Not the Nice One", "People think the Hallow is harmless because it's pretty. The Dryad knows it spreads like the rest.")
				.Kill(30, (_, p) => p.ZoneHallow);
			Q(Dryad, Plant, true, "Bring 1 Life Fruit", "Life Fruit is growing in the jungle again! I haven't seen one in two hundred years. Bring me one?")
				.Named("Two Hundred Years", "Life Fruit is growing in the jungle again. The Dryad hasn't seen one in two hundred years.")
				.Need(1, "Life Fruit", ItemID.LifeFruit);

			// ---------- Painter ----------
			Q(Painter, S, false, "Bring 30 herb seeds of any kind", "I make my own paint but I'm out of seeds to grind. Any herb seeds will do, I'll work out the colour later.")
				.Named("Any Colour Will Do", "The Painter grinds seeds to make his paint but he's run out.")
				.Need(30, "herb seeds", Seeds);
			Q(Painter, S, false, "Bring 20 Gel and 5 Lenses", "I need gel to thicken the paint. A few lenses too. Those are for me, I sat on my glasses.")
				.Named("Sat on My Glasses", "The Painter needs gel for his paint. He needs lenses because he sat on his glasses.")
				.Need(20, "Gel", ItemID.Gel).Need(5, "Lenses", ItemID.Lens);
			Q(Painter, Evil, false, "Find an underground cabin and open its chest", "I left a painting in a cabin underground and I can't remember which one. If you find a cabin, look in the chest?")
				.Named("Wrong Cabin", "The Painter left a painting in a cabin underground. He can't remember which cabin.")
				.Reach(p => (OpenChestStyle(p) is 0 or 1) && TY(p) > Main.worldSurface + 20);
			Q(Painter, HM, true, "Bring 5 Strange Plants or 5 Black Ink", "I'm painting the Dungeon and I've used up all my black. Bring me ink, or Strange Plants if you find those first.")
				.Named("Out of Black", "The Painter is painting the Dungeon, which takes a lot of black.")
				.Need(5, "Strange Plants", ItemID.StrangePlant1, ItemID.StrangePlant2, ItemID.StrangePlant3, ItemID.StrangePlant4).Or().Need(5, "Black Ink", ItemID.BlackInk);

			// ---------- Golfer ----------
			Q(Golfer, S, true, "Reach the Ocean on both sides of the world", "How far do you think it is from one beach to the other? I'd like to know before I pick a club.")
				.Named("Beach to Beach", "The Golfer wants to know how far it is from one ocean to the other before he picks a club.")
				.ReachBits(2, p => p.ZoneBeach ? (TX(p) < Main.maxTilesX / 2 ? 1 : 2) : 0);
			Q(Golfer, S, false, "Defeat 20 Vultures or Antlions in the Desert", "A vulture took my ball and the antlions took the other one. Could you clear some of them off?")
				.Named("Stolen Balls", "Vultures and antlions keep taking the Golfer's golf balls.")
				.Kill(20, (n, p) => (p.ZoneDesert || p.ZoneUndergroundDesert) && (n == NPCID.Vulture || n == NPCID.Antlion || n == NPCID.WalkingAntlion || n == NPCID.FlyingAntlion));
			Q(Golfer, S, false, "Reach Space", "I hit one straight up last week and it never came down. Would you go up there and have a look?")
				.Named("What Goes Up", "The Golfer hit a ball straight up last week and it hasn't come down.")
				.Reach(p => p.ZoneSkyHeight);
			Q(Golfer, HM, true, "Defeat 15 Wyverns or Harpies", "Something with wings keeps catching my drives. Get rid of a few, please, I'm running out of balls.")
				.Named("Bird Trouble", "Something with wings keeps catching the Golfer's best shots in midair.")
				.Kill(15, Types(NPCID.WyvernHead, NPCID.Harpy));

			// ---------- Zoologist ----------
			Q(Zoo, S, false, "Defeat a kind of enemy you've never defeated before", "I've got a blank page in the Bestiary and it's bugging me! Go beat something you've never fought before!")
				.Named("The Blank Page", "There's an empty page in the Zoologist's Bestiary. She wants you to fight something you've never fought before.")
				.Kill(1, Any, KillRule.NewBestiary);
			Q(Zoo, S, false, "Bring 3 Bunnies and 2 Birds", "The shelter's way too quiet! Can you catch me some bunnies and a couple of birds? Use a net, okay? Be nice!")
				.Named("Too Quiet in Here", "The Zoologist's shelter has hardly any animals in it. She'd like some bunnies and birds.")
				.Need(3, "Bunnies", ItemID.Bunny).Need(2, "Birds", ItemID.Bird, ItemID.BlueJay, ItemID.Cardinal);
			Q(Zoo, Eye, true, "Add 25 new Bestiary entries by defeating them", "I showed someone my Bestiary and they said it looked thin! Can you help me fill it in?")
				.Named("Looking a Bit Thin", "Someone told the Zoologist that her Bestiary looked thin. She wants to prove them wrong.")
				.Kill(25, Any, KillRule.NewBestiary);
			Q(Zoo, Evil, true, "Bring 1 Gold Critter", "I saw a gold bunny and nobody believes me! Any gold critter will do, I just want to show them!")
				.Named("Nobody Believes Me", "The Zoologist saw a gold bunny and nobody believes her. She needs a gold critter to show them.")
				.Need(1, "Gold Critter", GoldCritters);
			Q(Zoo, HM, true, "Add 50 new Bestiary entries by defeating them", "There's, like, a ton of new monsters out there now! I need fifty more for the Bestiary. Please?")
				.Named("A Ton of New Monsters", "Hardmode brought in a lot of new monsters. The Zoologist's Bestiary is out of date.")
				.Kill(50, Any, KillRule.NewBestiary);
			Q(Zoo, HM, false, "Bring 5 Fairies or 20 Pixie Dust", "Have you ever caught a fairy? I want to see one up close! If you can't, Pixie Dust is okay too.")
				.Named("Ever Caught a Fairy", "The Zoologist has never seen a fairy up close and really wants to.")
				.Need(5, "Fairies", ItemID.FairyCritterPink, ItemID.FairyCritterGreen, ItemID.FairyCritterBlue).Or().Need(20, "Pixie Dust", ItemID.PixieDust);

			// ---------- Tavernkeep ----------
			Q(Tavern, Evil, false, "Bring 10 Mugs", "The regulars had a fight and smashed all my mugs. It's not even evening. Could you bring me ten new ones?")
				.Named("Not Even Evening", "The regulars had a fight and smashed every mug in the bar. The Tavernkeep has nothing to pour drinks into.")
				.Need(10, "Mugs", ItemID.Mug);
			Q(Tavern, Evil, true, "Beat the Old One's Army (defeat the Dark Mage)", "The Old One's Army followed me here. Set up the crystal and keep it standing until you've dealt with their Dark Mage.")
				.Named("They Followed Me", "The Old One's Army has followed the Tavernkeep to your world. A Dark Mage is leading the first attack.")
				.Kill(1, Types(NPCID.DD2DarkMageT1, NPCID.DD2DarkMageT3));
			Q(Tavern, Evil, false, "Bring 20 Defender Medals", "I'll take Defender Medals if you've got them. I'm saving up for a new sign.")
				.Named("A New Sign", "The Tavernkeep is saving Defender Medals to buy a new sign for the bar.")
				.Need(20, "Defender Medals", ItemID.DefenderMedal);
			Q(Tavern, Mec, true, "Beat the Old One's Army tier 2 (defeat the Ogre)", "The army's back. This time they've got an Ogre. Don't let it anywhere near the crystal. Or the bar.")
				.Named("Mind the Bar", "The Old One's Army is back with an Ogre. The Tavernkeep is worried about the crystal and about his bar.")
				.Kill(1, Types(NPCID.DD2OgreT2, NPCID.DD2OgreT3));

			// ---------- Goblin Tinkerer ----------
			Q(Goblin, Gob, false, "Bring 6 Leather", "My lot left spiky balls everywhere and I've stepped on three. Can you get me some leather? I need thicker soles.")
				.Named("Watch Your Step", "The goblins left spiky balls everywhere and the Goblin Tinkerer keeps stepping on them. He wants thicker soles on his boots.")
				.Need(6, "Leather", ItemID.Leather);
			Q(Goblin, Gob, true, "Bring 5 Tattered Cloth", "Could you get me some Tattered Cloth? It's off the old uniforms. No reason. I just miss mine a bit.")
				.Named("Old Uniforms", "The Goblin Tinkerer says there's no reason he wants cloth from goblin uniforms. He misses his own a bit.")
				.Need(5, "Tattered Cloth", ItemID.TatteredCloth);
			Q(Goblin, Gob, false, "Defeat 40 goblins", "The goblins still want me back. They aren't asking nicely. Could you get rid of some?")
				.Named("They Want Me Back", "The goblin army wants the Goblin Tinkerer back. He doesn't want to go.")
				.Kill(40, (n, _) => InSet(NPCID.Sets.BelongsToInvasionGoblinArmy, n));
			Q(Goblin, Gob, true, "Bring Hermes Boots or a similar pair", "I've had an idea about boots. Get me a quick pair, Hermes Boots or something like that. You might not get them back.")
				.Named("You Might Not Get Them Back", "The Goblin Tinkerer has an idea for new boots. He needs a fast pair to take apart.")
				.Need(1, "Hermes, Flurry, Sailfish or Dunerider Boots", ItemID.HermesBoots, ItemID.FlurryBoots, ItemID.SailfishBoots, ItemID.SandBoots);
			Q(Goblin, HM, true, "Defeat a Goblin Summoner", "There's a Goblin Summoner with the army now. I went to school with her. Please get rid of her.")
				.Named("An Old Classmate", "A Goblin Summoner has joined the army. The Goblin Tinkerer went to school with her and never liked her.")
				.Kill(1, Types(NPCID.GoblinSummoner));

			// ---------- Witch Doctor ----------
			Q(Witch, QB, false, "Bring 15 Jungle Spores and 10 Stingers", "I must brew tonight and I have no spores. Bring stingers also. Take them from the hornet, not from your arm.")
				.Named("Tonight's Brew", "The Witch Doctor is brewing tonight and his ingredients have run out.")
				.Need(15, "Jungle Spores", ItemID.JungleSpores).Need(10, "Stingers", ItemID.Stinger);
			Q(Witch, QB, false, "Defeat 25 Hornets or Man Eaters", "The hornets and the man eaters have grown bold. They took my lunch. Go and remind them.")
				.Named("They Took My Lunch", "Hornets and Man Eaters stole the Witch Doctor's lunch. He wants them to regret it.")
				.Kill(25, Types(NPCID.Hornet, NPCID.HornetFatty, NPCID.HornetHoney, NPCID.HornetLeafy, NPCID.HornetSpikey, NPCID.HornetStingy, NPCID.MossHornet, NPCID.ManEater));
			Q(Witch, QB, false, "Bring 10 Vines", "I need vines to tie my totems. Rope is not the same. Do not bring me rope.")
				.Named("Not Rope", "The Witch Doctor ties his totems up with vines. He won't accept rope.")
				.Need(10, "Vines", ItemID.Vine);
			Q(Witch, QB, true, "Bring 1 Nature's Gift", "There is a flower in the jungle that helps with magic. We call it Nature's Gift. I would like one, if you can find it.")
				.Named("Nature's Gift", "A rare flower in the jungle makes magic easier to use. The Witch Doctor has always wanted one.")
				.Need(1, "Nature's Gift", ItemID.NaturesGift);
			Q(Witch, HM, true, "Reach the Jungle Temple", "My people know of a temple under the jungle. I have never seen it. Find it and tell me it is real.")
				.Named("Is It Real", "The Witch Doctor's people tell stories about a temple under the jungle. He has never seen it.")
				.Reach(p => NearTile(p, TileID.LihzahrdBrick, 5))
				.Later(() => NPC.downedGolemBoss, "I hear the stone thing in the temple is broken. I would like to visit, but I have never been there. Go and make sure it is still standing.", "The Witch Doctor has never seen his people's temple. Now that Golem is broken, he's thinking of visiting.");
			Q(Witch, Plant, true, "Defeat 20 Lihzahrds", "The Lihzahrds will not let me into the temple. I asked politely. You do not have to.")
				.Named("I Asked Politely", "The Witch Doctor wants to visit the Jungle Temple, but the Lihzahrds won't let him in.")
				.Kill(20, Types(NPCID.Lihzahrd, NPCID.LihzahrdCrawler, NPCID.FlyingSnake));

			// ---------- Mechanic ----------
			Q(Mech, Skel, false, "Bring 20 Copper or Tin Bars", "I'm redoing the wiring in here. Whoever did it last was an idiot. They used rope! Can you get me some copper? Tin's fine too.")
				.Named("Bad Wiring", "The last person to wire this place used rope. The Mechanic is doing all of it again and needs copper.")
				.Need(20, "Copper or Tin Bars", ItemID.CopperBar, ItemID.TinBar);
			Q(Mech, Skel, false, "Defeat 20 Dungeon skeletons", "Those skeletons had me tied up down there for ages. Go smash some and tell them I said hi.")
				.Named("Tell Them I Said Hi", "The skeletons kept the Mechanic tied up in the Dungeon. She'd like some of them smashed.")
				.Kill(20, Types(NPCID.AngryBones, NPCID.AngryBonesBig, NPCID.AngryBonesBigMuscle, NPCID.AngryBonesBigHelmet));
			Q(Mech, Skel, false, "Bring 3 Dart Traps", "I'm building something for the front door. Get me some dart traps out of the caves. Oh, use the back door from now on.")
				.Named("Use the Back Door", "The Mechanic is building a trap for the front door. She suggests you stop using it.")
				.Need(3, "Dart Traps", ItemID.DartTrap);
			Q(Mech, Skel, false, "Defeat 5 Cursed Skulls", "Know what's worse than a skeleton? Just the skull, flying at you. Get rid of some for me?")
				.Named("Just the Skull", "Cursed Skulls used to fly past the Mechanic's cell. She hated them more than the skeletons.")
				.Kill(5, Types(NPCID.CursedSkull));
			Q(Mech, HM, true, "Bring a Mechanical Eye, Worm or Skull", "Bring me one of those mechanical summoning things. The eye, the worm or the skull, any of them. I want to take it apart.")
				.Named("Taking It Apart", "The Mechanic wants to see how the mechanical bosses are called, so she needs one of the summoning items.")
				.Need(1, "Mechanical Eye, Worm or Skull", ItemID.MechanicalEye, ItemID.MechanicalWorm, ItemID.MechanicalSkull);

			// ---------- Clothier ----------
			Q(Cloth, Skel, false, "Bring 15 Silk", "I've worn these rags since the curse and they smell of Dungeon. Bring me some silk and I'll make something decent.")
				.Named("Smells of Dungeon", "The Clothier is still wearing the clothes he was cursed in. They smell terrible.")
				.Need(15, "Silk", ItemID.Silk);
			Q(Cloth, Skel, true, "Defeat 3 Dark Casters", "The Dark Casters did this to me. I can still hear them some nights. Would you deal with a few?")
				.Named("The Ones Who Did It", "Dark Casters put the curse on the Clothier. He still hears them at night.")
				.Kill(3, Types(NPCID.DarkCaster));
			Q(Cloth, Skel, false, "Bring 30 Cobwebs", "I need cobwebs for thread. The Dungeon had plenty, but I'm not going back in there.")
				.Named("Thread", "The Clothier spins his thread from cobwebs. The Dungeon is full of them, but he won't go back there.")
				.Need(30, "Cobwebs", ItemID.Cobweb);
			Q(Cloth, Skel, true, "Bring 1 Golden Key", "I left something locked up in the Dungeon and I haven't got the key. Any Golden Key will do. Don't ask what it is.")
				.Named("Don't Ask What It Is", "The Clothier left something locked up in the Dungeon. He won't tell you what.")
				.Need(1, "Golden Key", ItemID.GoldenKey);

			// ---------- Stylist ----------
			Q(Stylist, S, false, "Bring 10 Silk", "Hon, my chairs are a disgrace. Get me some silk so I can cover them up.")
				.Named("A Disgrace of a Chair", "The chairs in the Stylist's salon are worn out. She wants to cover them in silk.")
				.Need(10, "Silk", ItemID.Silk);
			Q(Stylist, HM, false, "Bring 5 Spider Fangs", "Spider Fangs make great hair clips. The spiders owe me anyway! Grab me a few?")
				.Named("The Spiders Owe Me", "The Stylist makes hair clips out of Spider Fangs. After what the spiders did to her, she doesn't feel bad about it.")
				.Need(5, "Spider Fangs", ItemID.SpiderFang);
			Q(Stylist, S, true, "Defeat 15 Black Recluses or Wall Creepers", "You know those spiders that had me hanging in a web? Go kill some. I'd come with you, but no.")
				.Named("I'd Come With You, But No", "Spiders kept the Stylist hanging in a web. She wants revenge, but she won't go back to that cave.")
				.Kill(15, Types(NPCID.BlackRecluse, NPCID.BlackRecluseWall, NPCID.WallCreeper, NPCID.WallCreeperWall));

			// ---------- Party Girl ----------
			Q(Party, S, false, "Bring 5 Butterflies", "We're out of confetti! How are we out of confetti?! Catch me some butterflies and I'll let them all go at once instead!")
				.Named("How Are We Out", "The Party Girl has run out of confetti. She's never run out before. She wants to let butterflies go instead.")
				.Need(5, "Butterflies", ItemID.MonarchButterfly, ItemID.PurpleEmperorButterfly, ItemID.RedAdmiralButterfly, ItemID.UlyssesButterfly, ItemID.SulphurButterfly, ItemID.TreeNymphButterfly, ItemID.ZebraSwallowtailButterfly, ItemID.JuliaButterfly);
			Q(Party, S, false, "Be in the world during a Party", "There's a party coming up and you have to be there! Everyone's going! Well, everyone who lives here!")
				.Named("You Have to Be There", "There's a party coming up in town. The Party Girl won't let you miss it.")
				.Reach(p => BirthdayParty.PartyIsUp);
			Q(Party, S, false, "Bring 5 Fireflies", "I need something sparkly for tonight! The Demolitionist offered to help and I said no. Can you catch me some fireflies?")
				.Named("No Help Needed", "The Demolitionist offered to do fireworks. The Party Girl would rather have fireflies.")
				.Need(5, "Fireflies", ItemID.Firefly)
				.Later(() => !NPC.AnyNPCs(NPCID.Demolitionist), "I need something sparkly for tonight! I tried fireworks once and we don't talk about it. Can you catch me some fireflies?", "The Party Girl isn't allowed fireworks any more, so she wants fireflies.");
			Q(Party, HM, false, "Defeat 25 enemies during a Party", "Zombies keep coming to my parties. They never bring anything! Kick some out for me!")
				.Named("Not on the List", "Monsters keep turning up at the Party Girl's parties without a present. She wants them thrown out.")
				.Kill(25, Any, KillRule.Party);

			// ---------- Wizard ----------
			Q(Wizard, HM, false, "Bring 15 Pixie Dust and 5 Fallen Stars", "I'm working on a spell and I need Pixie Dust and a few stars. It might also need an egg. I'll look it up.")
				.Named("It Might Need an Egg", "The Wizard is working on a new spell. He's only sure about some of the ingredients.")
				.Need(15, "Pixie Dust", ItemID.PixieDust).Need(5, "Fallen Stars", ItemID.FallenStar);
			Q(Wizard, HM, true, "Defeat 3 Chaos Elementals", "A Chaos Elemental keeps moving my furniture. It could be me, I suppose, but go and get rid of a few anyway.")
				.Named("Who Moved the Table", "Someone keeps moving the Wizard's furniture. It's either a Chaos Elemental or the Wizard.")
				.Kill(3, Types(NPCID.ChaosElemental));
			Q(Wizard, HM, false, "Bring 10 Crystal Shards", "Have you got any Crystal Shards? I had some. They could be in my other hat.")
				.Named("In My Other Hat", "The Wizard had some Crystal Shards. He can't remember which hat he left them in.")
				.Need(10, "Crystal Shards", ItemID.CrystalShard);
			Q(Wizard, HM, false, "Bring 5 Souls of Light and 5 Souls of Night", "I need Souls of Light and Souls of Night, five of each. Keep them in separate bags or you'll be sorry.")
				.Named("Separate Bags", "The Wizard needs souls from both light and dark. They don't get on with each other.")
				.Need(5, "Souls of Light", ItemID.SoulofLight).Need(5, "Souls of Night", ItemID.SoulofNight);
			Q(Wizard, Mec, false, "Bring 5 Bowls of Soup", "I can't find my cookbook, so I've had nothing but crystals since Tuesday. Would you bring me some soup?")
				.Named("Nothing but Crystals", "The Wizard has lost his cookbook and can't remember how to make anything you can eat.")
				.Need(5, "Bowls of Soup", ItemID.BowlofSoup);
			Q(Wizard, Plant, true, "Defeat 5 Necromancers or Ragged Casters", "Those casters in the Dungeon used to be in my class. They were awful then too. Go and stop a few of them.")
				.Named("Bottom of the Class", "The casters in the Dungeon went to school with the Wizard. He says they were awful then too.")
				.Kill(5, Types(NPCID.Necromancer, NPCID.NecromancerArmored, NPCID.RaggedCaster, NPCID.RaggedCasterOpenCoat));

			// ---------- Tax Collector ----------
			Q(Tax, HM, false, "Bring 5 Gold Coins for the town", "Your taxes are late. Five gold! Don't tell me you haven't got it. I can hear it jingling.")
				.Named("Your Taxes Are Late", "The Tax Collector says you owe the town five gold. He can hear it in your pocket.")
				.Coins(50000);
			Q(Tax, HM, false, "Defeat 10 enemies during a Blood Moon", "Nobody answers the door on a Blood Moon! How am I meant to collect? Get those things off the street.")
				.Named("Nobody Answers the Door", "The Tax Collector can't collect during a Blood Moon because everyone's hiding. He wants the monsters off the street.")
				.Kill(10, Any, KillRule.BloodMoon);
			Q(Tax, Mec, true, "Bring 25 Gold Coins", "There's a new tax, twenty-five gold. What's it for? It's for asking questions.")
				.Named("The Question Tax", "There's a new tax on asking questions. If you ask what it's for, you've already paid it.")
				.Coins(250000);

			// ---------- Pirate ----------
			Q(Pirate, Pir, true, "Defeat 50 Pirate Invasion enemies", "Me old crew's back and they still say I owe 'em money! Sort 'em out, matey!")
				.Named("Me Old Crew", "The Pirate's old crew says he owes them money. He'd rather you settled it for him.")
				.Kill(50, (n, _) => InSet(NPCID.Sets.BelongsToInvasionPirate, n));
			Q(Pirate, Pir, false, "Bring 10 Bubbles or 3 Pirate Maps", "I be needin' a bath. Bring me some bubbles! Or some Pirate Maps and I'll skip the bath.")
				.Named("Bath Day", "The Pirate needs a bath and has no bubbles. If you find Pirate Maps instead, he'll skip it.")
				.Need(10, "Bubbles", ItemID.Bubble).Or().Need(3, "Pirate Maps", ItemID.PirateMap);
			Q(Pirate, Pir, false, "Open a Water Chest on the ocean floor", "There be chests at the bottom of the sea but me knees are too bad for divin'. Go open one for me!")
				.Named("Bad Knees", "There are chests on the sea floor and the Pirate is too old to dive for them.")
				.Reach(p => OpenChestStyle(p) == 17);
			Q(Pirate, Pir, true, "Defeat the Flying Dutchman", "The Flying Dutchman's been seen about! She owes me a leg! Sink her!")
				.Named("She Owes Me a Leg", "The Flying Dutchman took the Pirate's leg. Now she's back and he wants her sunk.")
				.Kill(1, Types(NPCID.PirateShip));

			// ---------- Steampunker ----------
			Q(Steam, Mec, true, "Bring 15 Hallowed Bars", "I need Hallowed Bars, about fifteen. The jetpack's a bit wobbly and I'd rather it wasn't.")
				.Named("A Bit Wobbly", "The Steampunker's jetpack shakes when she flies. Hallowed Bars should steady it.")
				.Need(15, "Hallowed Bars", ItemID.HallowedBar);
			Q(Steam, Mec, false, "Defeat 20 Hardmode Desert enemies", "I took the bike out in the desert and something ate the back wheel. Go and get even for me, love.")
				.Named("Something Ate My Wheel", "A monster in the desert ate the back wheel of the Steampunker's bike.")
				.Kill(20, (_, p) => Main.hardMode && (p.ZoneDesert || p.ZoneUndergroundDesert));
			Q(Steam, Mec, false, "Bring 50 Ebonstone or Crimstone Blocks", "I'm testing the Clentaminator and I've run out of things to clean. Bring me some Ebonstone or Crimstone, love.")
				.Named("Nothing Left to Clean", "The Steampunker is testing her Clentaminator and has already cleaned everything she had.")
				.Need(50, "Ebonstone or Crimstone Blocks", ItemID.EbonstoneBlock, ItemID.CrimstoneBlock);
			Q(Steam, Mec, false, "Bring 10 Adamantite or Titanium Bars", "I sold you all my good cogs, didn't I? Now I've got to make some more. Get me some adamantite or titanium, would you?")
				.Named("I Sold You Mine", "The Steampunker sold you too many of her cogs. Now she has to make new ones.")
				.Need(10, "Adamantite or Titanium Bars", ItemID.AdamantiteBar, ItemID.TitaniumBar);

			// ---------- Truffle ----------
			Q(Truffle, HM, false, "Bring 30 Glowing Mushrooms", "Could you fetch some Glowing Mushrooms? They're for company, not for eating! You weren't going to eat them, were you?")
				.Named("Company, Not Dinner", "The Truffle is lonely and wants some Glowing Mushrooms around the house. You're not to eat them.")
				.Need(30, "Glowing Mushrooms", ItemID.GlowingMushroom);
			Q(Truffle, HM, false, "Defeat 25 Glowing Mushroom biome enemies", "Something at home keeps nibbling on me. Could you go and scare a few of them off? Please?")
				.Named("Something's Nibbling", "Things in the glowing mushroom caves keep taking bites out of the Truffle.")
				.Kill(25, (_, p) => p.ZoneGlowshroom);
			Q(Truffle, HM, true, "Bring 3 Glowing Snails", "I used to have pet snails. The glowing kind. Could you find me some? You'll need a Bug Net.")
				.Named("Pet Snails", "The Truffle used to keep glowing snails and misses them.")
				.Need(3, "Glowing Snails", ItemID.GlowingSnail);

			// ---------- Cyborg ----------
			Q(Cyborg, Golem, true, "Defeat 10 Martian enemies", "There are Martians about and they keep trying to update me. Shoot some, will you?")
				.Named("Update Required", "Martians keep trying to install an update in the Cyborg and it doesn't want one.")
				.Kill(10, (n, _) => InSet(NPCID.Sets.BelongsToInvasionMartianMadness, n));
			Q(Cyborg, Plant, false, "Bring 10 Chlorophyte Bars", "My left arm needs replacing. Ten Chlorophyte Bars should cover it. Eleven if you want it to wave.")
				.Named("New Arm", "The Cyborg's left arm is worn out. Chlorophyte is good enough to build a new one.")
				.Need(10, "Chlorophyte Bars", ItemID.ChlorophyteBar);
			Q(Cyborg, Plant, false, "Bring 30 Explosive Powder", "I'm down to my last rocket and I'm sitting on it. Bring me some Explosive Powder and I'll make more.")
				.Named("Down to the Last One", "The Cyborg has one rocket left and is sitting on it so nobody takes it.")
				.Need(30, "Explosive Powder", ItemID.ExplosivePowder);
			Q(Cyborg, Golem, true, "Defeat the Martian Saucer", "That saucer's been following me around for a week. Shoot it down. Aim for the guns first.")
				.Named("Being Followed", "A Martian Saucer has been following the Cyborg around for a week.")
				.Kill(1, Types(NPCID.MartianSaucerCore));

			// ---------- Santa Claus ----------
			Q(Santa, Frost, true, "Reach wave 5 of the Frost Moon", "Ho ho ho! Someone's sent monsters after my presents. Hold them off to wave 5 of the Frost Moon and you're on the nice list!")
				.Named("Off the Naughty List", "Monsters are after the presents. Santa needs you to hold them off through the Frost Moon.")
				.Reach(p => Main.snowMoon && NPC.waveNumber >= 5);
			Q(Santa, Frost, false, "Bring 30 Snow Blocks and 10 Ice Blocks", "The workshop roof's come in again. Could you bring me some snow and ice? We build with what we've got.")
				.Named("The Roof's Come In", "The roof of Santa's workshop has collapsed again. They build with snow and ice up there.")
				.Need(30, "Snow Blocks", ItemID.SnowBlock).Need(10, "Ice Blocks", ItemID.IceBlock);
			Q(Santa, Frost, false, "Defeat 25 Frost Legion enemies", "Have you met those gangster snowmen? They told the children I'm retired! Go and melt a few.")
				.Named("Gangster Snowmen", "The Frost Legion told the children that Santa has retired. He hasn't.")
				.Kill(25, (n, _) => InSet(NPCID.Sets.BelongsToInvasionFrostLegion, n));

			// ---------- Princess ----------
			Q(Princess, S, false, "Bring 10 flowers or a Jungle Rose", "I'd love some flowers for my room! Any kind you like, or a Jungle Rose if you see one!")
				.Named("A Bit of Colour", "The Princess thinks her room looks plain and would love some flowers.")
				.Need(10, "flowers", Herbs).Or().Need(1, "Jungle Rose", ItemID.JungleRose);
			Q(Princess, HM, false, "Reach a Floating Island", "Is it true there are islands in the sky? With houses on them? Go and look, then tell me everything!")
				.Named("Houses in the Sky", "The Princess has heard about islands in the sky, but nobody will tell her if they're real.")
				.Reach(p => p.ZoneSkyHeight && NearTile(p, TileID.Sunplate, 10));
			Q(Princess, Plant, true, "Bring 1 Prismatic Lacewing", "I saw a butterfly in the Hallow and it was every colour at once! Could you catch me one? Please be gentle!")
				.Named("Every Colour at Once", "The Princess saw a Prismatic Lacewing in the Hallow and hasn't stopped talking about it.")
				.Need(1, "Prismatic Lacewing", ItemID.EmpressButterfly);
			Q(Princess, Plant, true, "Bring a Pumpkin Moon or Frost Moon boss drop", "I want something scary for my wall! Can you bring me a prize from the Pumpkin Moon or the Frost Moon?")
				.Named("Something Scary for the Wall", "The Princess wants a trophy from the Pumpkin Moon or the Frost Moon to hang in her room.")
				.Need(1, "Pumpkin or Frost Moon boss drop", MoonBossDrops);

			// ---------- Travelling Merchant (Damar, 25 Dec) ----------
			// He leaves at dusk, so nothing here has to be handed to him in person: the Guide takes it too.
			Q(Traveller, S, false, "Visit the Desert, the Snow and the Jungle", "I'm thinking of trying the desert next, or the snow, or the jungle. Go and see if anyone lives there who isn't trying to bite.")
				.Named("Where to Next", "The Travelling Merchant is choosing the next stop and wants to know if any of these places are safe.")
				.ReachBits(3, p => (p.ZoneDesert ? 1 : 0) | (p.ZoneSnow ? 2 : 0) | (p.ZoneJungle ? 4 : 0));
			Q(Traveller, S, false, "Bring 5 Coral and 5 Seashells", "I know a town a long way from the sea where they'll buy any old shell. Get me some shells and some coral.")
				.Named("Any Old Shell", "There's a town far from the sea that buys shells. The Travelling Merchant plans to sell them some.")
				.Need(5, "Coral", ItemID.Coral).Need(5, "Seashells", ItemID.Seashell);
			Q(Traveller, S, false, "Bring 3 Sapphires and 3 Emeralds", "I've got a buyer for sapphires and emeralds. He says he's a sultan. He's paying, so he's a sultan.")
				.Named("He Says He's a Sultan", "The Travelling Merchant has a buyer for sapphires and emeralds. He might not really be a sultan, but he pays like one.")
				.Need(3, "Sapphires", ItemID.Sapphire).Need(3, "Emeralds", ItemID.Emerald);
			Q(Traveller, S, true, "Bring 1 Magic Mirror or Ice Mirror", "Is it true you've got a mirror that takes you home? Do you know how much I walk? Find me one!")
				.Named("The Quick Way Home", "The Travelling Merchant walks everywhere and has just found out that magic mirrors exist.")
				.Need(1, "Magic Mirror or Ice Mirror", ItemID.MagicMirror, ItemID.IceMirror);
			Q(Traveller, Evil, false, "Bring 10 Sturdy Fossils", "I sold a man a dinosaur last month. Now he wants to see it. Get me some fossils, quick.")
				.Named("One Used Dinosaur", "The Travelling Merchant sold a man a dinosaur without having one. Now he wants to see it.")
				.Need(10, "Sturdy Fossils", ItemID.FossilOre);
			Q(Traveller, HM, false, "Defeat 20 Mummies", "Mummies chased me for two days on the way here. Thin them out before I have to go back, would you?")
				.Named("Two Days of Mummies", "Mummies chased the Travelling Merchant all the way here. The road back goes past them.")
				.Kill(20, Types(NPCID.Mummy, NPCID.DarkMummy, NPCID.LightMummy, NPCID.BloodMummy));
			Q(Traveller, HM, true, "Visit Space, the Ocean and the Underworld", "I tell people I've been to space, to the sea and to the Underworld. I've been to the sea. Go and see the rest so I can get the details right.")
				.Named("Get the Details Right", "The Travelling Merchant tells people about places they've never been. They want your notes so the stories hold up.")
				.ReachBits(3, p => (p.ZoneSkyHeight ? 1 : 0) | (p.ZoneBeach ? 2 : 0) | (p.ZoneUnderworldHeight ? 4 : 0));
			Q(Traveller, Plant, true, "Bring 10 Ectoplasm", "A customer wants to buy a ghost. I told her Ectoplasm is a ghost in a jar. Get me ten. Don't tell her!")
				.Named("Ghost in a Jar", "A customer wants to buy a ghost. The Travelling Merchant thinks Ectoplasm is close enough.")
				.Need(10, "Ectoplasm", ItemID.Ectoplasm);

			// ---------- Beat the next boss (Damar, 23 Dec): offered only until the world has beaten it ----------
			Q(Guide, S, true, "Defeat King Slime", "Okay, don't laugh. There's a giant slime out there and it's wearing a crown. No, really! You've got to go and fight it.")
				.Named("A Slime With a Crown", "The slimes have a king and he's enormous. The Guide thinks you're ready to fight him.")
				.Boss(() => NPC.downedSlimeKing, NPCID.KingSlime)
				.Again("So the giant slime's dead already? Huh. There's always another one, though. Can you go and get it? I'd like to stop checking under my bed.");
			Q(Guide, S, true, "Defeat the Eye of Cthulhu", "You know when it feels like someone's watching you? Yeah, well, it's a giant eye. Use a Suspicious Looking Eye at night and it'll come and find you.")
				.Named("Being Watched", "A giant eye has been watching the town at night. The Guide knows how to call it down.")
				.Boss(() => NPC.downedBoss1, NPCID.EyeofCthulhu)
				.Again("Somebody got the giant eye, but I still feel like I'm being watched. Can you use another Suspicious Looking Eye at night? Just to be sure.");
			Q(Guide, Eye, true, "Defeat the Eater of Worlds or the Brain of Cthulhu", "You know those orbs and hearts you keep smashing? Yeah, something really big is going to turn up if you carry on. Maybe get some better armour first?")
				.Named("They're Going to Complain", "Every orb or heart you smash makes something angrier. Sooner or later it will come to find you.")
				.EvilBossQuest(() => NPC.downedBoss2)
				.Again("That big thing in the evil's been beaten once, but there's definitely another one down there. Keep smashing those orbs and hearts and it'll turn up.");
			Q(Merchant, Eye, true, "Defeat Queen Bee", "I can't keep honey on the shelf. The Queen Bee is sitting on all of it. Do something about her, would you?")
				.Named("All of the Honey", "The Queen Bee has all the honey in the jungle. The Merchant has none to sell.")
				.Boss(() => NPC.downedQueenBee, NPCID.QueenBee)
				.Again("There's another Queen Bee down there and my honey's gone again. Go and see to this one too, would you?");
			Q(Zoo, S, true, "Defeat Deerclops", "There's a giant deer thing in the snow with one eye! I want to draw it, but it keeps trying to eat me!")
				.Named("It Won't Sit Still", "The Zoologist wants to draw a giant one-eyed deer in the snow, but it keeps trying to eat her.")
				.Boss(() => NPC.downedDeerclops, NPCID.Deerclops)
				.Again("The giant deer came back! I still haven't finished my drawing and it still keeps trying to eat me!");
			Q(Merchant, Evil, true, "Defeat Skeletron", "There's an old man by the Dungeon who won't buy a thing. He says he's cursed. Go and see him at night, maybe you can fix it.")
				.Named("The Old Man at the Door", "An old man stands outside the Dungeon and says he's cursed. The curse only shows itself at night.")
				.Boss(() => NPC.downedBoss3, NPCID.SkeletronHead)
				.Again("That old man's cured! He's a tailor now and he still won't buy a thing. He says there's a doll that brings Skeletron back, so finish it off, would you?", "The old man by the Dungeon is cured and works as a tailor now. Skeletron can still be brought back with a Clothier Voodoo Doll.");
			Q(Guide, Skel, true, "Defeat the Wall of Flesh", "So there's this thing in the Underworld and you kind of need to kill it. It's sort of linked to me, but it's fine. Don't worry about it. I'm trying not to.")
				.Named("Don't Worry About Me", "A monster is waiting at the bottom of the world. It's tied to the Guide's life but he wants you to kill it anyway.")
				.Boss(() => Main.hardMode, NPCID.WallofFlesh)
				.Again("So the wall's dead, but it can come back. You'd have to do the doll thing again. And, uh, so would I. It's fine! I'm trying not to think about it.");
			Q(Mech, HM, true, "Defeat the Destroyer", "You know that giant mechanical worm? I may have helped draw it. They didn't give me a choice! Go and break it.")
				.Named("I May Have Drawn It", "Whoever locked up the Mechanic made her help design a giant mechanical worm. She wants it broken.")
				.Boss(() => NPC.downedMechBoss1, NPCID.TheDestroyer)
				.Again("Somebody's built another one of those giant worms. It wasn't me this time, I swear! Go and break it.");
			Q(Mech, HM, true, "Defeat the Twins", "There's a pair of mechanical eyes out there and one shoots fire. Take out both or you'll be at it all night.")
				.Named("Both of Them", "A pair of mechanical eyes hunts at night. The Mechanic says you'll have to take out both.")
				.Boss(() => NPC.downedMechBoss2, NPCID.Retinazer, NPCID.Spazmatism)
				.Again("The mechanical eyes are back. I don't know who keeps fixing them. Take out both or you'll be at it all night.");
			Q(Mech, HM, true, "Defeat Skeletron Prime", "They rebuilt Skeletron with a saw and a cannon. Who does that? Go for the head if the arms get annoying.")
				.Named("Saw and Cannon", "Somebody rebuilt Skeletron out of metal and gave him weapons. The Mechanic can't believe it.")
				.Boss(() => NPC.downedMechBoss3, NPCID.SkeletronPrime)
				.Again("They've rebuilt Skeletron again! Who keeps paying for this? Go for the head if the arms get annoying.");
			Q(Dryad, Mec, true, "Defeat Plantera", "The jungle woke up when you broke those machines. Look for a pink bulb down there. When you break it, start running.")
				.Named("The Pink Bulb", "Breaking the machines woke something in the jungle. The Dryad says to look for a pink bulb.")
				.Boss(() => NPC.downedPlantBoss, NPCID.Plantera).When(() => NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3)
				.Again("Another pink bulb has grown in the jungle. It's the same as last time. When you break it, start running.");
			Q(Witch, Plant, true, "Defeat Golem", "The Lihzahrds pray to a stone thing in their temple. Put a power cell on the altar and it will wake. Then break it.")
				.Named("The Stone Thing", "The Lihzahrds pray to a stone giant in their temple. The Witch Doctor wants you to wake it and break it.")
				.Boss(() => NPC.downedGolemBoss, NPCID.Golem)
				.Again("The Lihzahrds have put their stone thing back together. Put another power cell on the altar. Then break it again.");
			Q(Pirate, HM, true, "Defeat Duke Fishron", "There be a pig in the sea with wings and teeth. I ain't been drinkin'! Fish for him with a Truffle Worm, ye'll see!")
				.Named("Pig in the Sea", "The Pirate swears there's a flying pig in the ocean. You can catch it with a Truffle Worm.")
				.Boss(() => NPC.downedFishron, NPCID.DukeFishron)
				.Again("There be another o' them flyin' pigs in the sea! I told ye I weren't drinkin'! Fish for him with a Truffle Worm!");
			Q(Princess, Plant, true, "Defeat the Empress of Light", "There's an Empress in the Hallow, but she only comes if you hurt one of her butterflies. I couldn't do it. Could you?")
				.Named("One of Her Butterflies", "An Empress lives in the Hallow and only comes if you hurt one of her butterflies. The Princess couldn't bring herself to do it.")
				.Boss(() => NPC.downedEmpressOfLight, NPCID.HallowBoss)
				.Again("The Empress came back and she's still cross about the butterflies! I couldn't hurt one. Could you?");
			Q(Wizard, Golem, true, "Defeat the Lunatic Cultist", "There are some men in hoods chanting outside the Dungeon. I asked if I could join in and they were very rude. Stop them, would you?")
				.Named("Very Rude Men", "Men in hoods are chanting outside the Dungeon. They wouldn't let the Wizard join in.")
				.Boss(() => NPC.downedAncientCultist, NPCID.CultistBoss)
				.Again("There are new men in hoods outside the Dungeon. It's the same chant and they're just as rude. Stop them, would you?");
			Q(Guide, Golem, true, "Defeat the Moon Lord", "Well, this is it. The Moon Lord! I was going to give you some tips, but you know way more than me by now. Good luck, yeah?")
				.Named("The Last One", "The Moon Lord is the last thing standing. The Guide has nothing left to teach you.")
				.Boss(() => NPC.downedMoonlord, NPCID.MoonLordCore).When(() => NPC.downedTowers || NPC.downedAncientCultist)
				.Again("The Moon Lord's been beaten once already, but that wasn't you, was it? So, uh, it's your turn! Good luck, yeah?");

			// ---------- Town pets and slimes ----------
			Q(Pets, S, false, "Bring 20 fish of any kind", "The pet pushes its empty bowl over to you and sits down next to it.")
				.Named("Empty Bowl", "One of the town pets is hungry and has decided that's your problem.")
				.Need(20, "fish", Fish);
			Q(Slimes, S, false, "Bring 50 Gel", "The town slime bounces against your leg, then against your bag. It can smell gel in there.")
				.Named("It Can Smell the Gel", "The town slime has worked out that you've got gel in your bag.")
				.Need(50, "Gel", ItemID.Gel);
			Q(Slimes, HM, true, "Take part in defeating Queen Slime", "The town slime is hiding under the table. Queen Slime wants it back.")
				.Named("Under the Table", "Queen Slime wants the town slime back. It doesn't want to go.")
				.Kill(1, Types(NPCID.QueenSlimeBoss))
				.Later(() => NPC.downedQueenSlime, "The town slime is hiding under the table again. Another Queen Slime has come to take it back.");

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
