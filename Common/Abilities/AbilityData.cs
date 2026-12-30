using System.Linq;
using System;
using System.Collections.Generic;
using RPGLeveling.Common.Players;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	public enum AbilityCategory { Combat, Class, Defense, Movement, Mining, Fishing, Utility, Events }

	/// <summary>Filters on the Abilities tab (Damar, 18 Dec). An ability can carry several.</summary>
	[Flags]
	public enum AbilityTag
	{
		None = 0, Offense = 1, Defense = 2, Support = 4, Mobility = 8, Utility = 16, Mining = 32, Fishing = 64, Building = 128, Class = 256, Events = 512,
	}

	public enum AbilityId
	{
		Scan, Bloodrush, CoupDeGrace, LastStand, AerialAce, BattleTrance, BountyHunter, GiantSlayer, OpeningStrike, ScanPlus,
		Guts, Rebound, Steadfast, Antidote, ThickSkin, IronStomach, LavaWader, DeepBreath, Riptide,
		Sprinter, AirStep, SafeLanding, Wayfinder,
		OreSense, Prospector, GemFinder, Excavator, DeepDelver,
		PatientAngler, CrateHunter, QuestBoard, MasterAngler, LavaLine,
		MagnetHands, Herbalist, NightOwl, Builder, BargainHunter, LuckyFind, ThriftyBrewer, HeartyMeals,
		Plunder, HarvestMoon, Frostbite, EterniaWard, Sunspot,
		HeavyBlows, Momentum, SteadyAim, QuickHands, ArcaneFocus, Meditation, PackLeader, DrillSergeant, GuardianAura,
		SwiftBuilder, Plasterer, ThriftyBuilder, LongArms, Bard, Lifeline,
		Heroics, LastManStanding, Enmity, LowProfile, ExploitWeakness, SpareHand, Attunement,
		Tidecaller, Ironhide, Borer, WatchfulEye, Stoneskin, Slayer,
		Virulence, LingeringVenom, Counterbalance,
		// 22 Dec (Damar)
		BloodPrice, Overchannel, Adversity, Relentless, Overkill, WarBand, LuckyStrike, IronWill, Stagger, FieldMedic,
		// 23 Dec (Damar)
		PeoplePerson,
		// 24 Dec (Damar)
		Slipstream,
		// 26 Dec (Damar)
		ManaFlow,
		// 26 Dec, playstyles (Damar)
		QuickChange, Ambush, Cavalier, Unburdened, SoloAct, MixedBattery, Hookshot, HomeTurf, Rescuer,
		// 27 Dec (Damar)
		Outbreak, BloodMagic, Deflect, RaiseDead, Pincushion, Payback, Spellweaver, SoulLink, VolatileBrew,
		Tamer, Demolitionist, Brewmaster, MixedMagazine, Lancer,
		// 30 Dec (Damar)
		GuardDogs, ManaWard, Grudge, TagTeam,
	}

	/// <summary>One unlock condition, such as "kill 1,000 enemies" or "Endurance 20". Progress is read from the player.</summary>
	public class Requirement
	{
		public string Text;
		public long Target;
		public Func<AbilityPlayer, long> Current;

		public static Requirement Count(string key, long target, string text) => new() { Text = text, Target = target, Current = a => a.Count(key) };
		public static Requirement Level(int level) => new() { Text = $"Reach level {level}", Target = level, Current = a => a.LP.Level };
		public static Requirement Stat(StatType s, int points) => new() { Text = $"{StatInfo.Name(s)} {points}", Target = points, Current = a => a.LP.Stat(s) };
		public static Requirement Flag(string key, string text) => Count(key, 1, text);
		/// <summary>Sum of several counters, e.g. kills of any mechanical boss.</summary>
		public static Requirement Sum(long target, string text, params string[] keys) => new() { Text = text, Target = target, Current = a => keys.Sum(a.Count) };
	}

	public class AbilityDef
	{
		public AbilityId Id;
		public string Name, Effect;
		public AbilityCategory Category;
		public int Cost, Icon;
		public Requirement[] Needs;

		/// <summary>An add-on's ability carries these itself. The key is its name in save files ("Mod/Name").</summary>
		internal string AddonKey;
		internal AbilityTag AddonTags;
		internal bool AddonHardmode;
		private bool FromAddon => AddonKey != null;

		/// <summary>Can only be unlocked in Hardmode, so it stays hidden before then (Damar).</summary>
		public bool Hardmode => FromAddon ? AddonHardmode : HardmodeOnly.Contains(Id);
		/// <summary>The Abilities tab filters this ability shows under.</summary>
		public AbilityTag Tags => FromAddon ? AddonTags : TagsOf.TryGetValue(Id, out var t) ? t : AbilityTag.Utility;

		private static readonly System.Collections.Generic.Dictionary<AbilityId, AbilityTag> TagsOf = new()
		{
			[AbilityId.Scan] = AbilityTag.Utility,
			[AbilityId.ScanPlus] = AbilityTag.Utility,
			[AbilityId.Bloodrush] = AbilityTag.Offense | AbilityTag.Defense,
			[AbilityId.CoupDeGrace] = AbilityTag.Offense,
			[AbilityId.LastStand] = AbilityTag.Offense,
			[AbilityId.AerialAce] = AbilityTag.Offense | AbilityTag.Mobility,
			[AbilityId.BattleTrance] = AbilityTag.Offense,
			[AbilityId.BountyHunter] = AbilityTag.Offense | AbilityTag.Utility,
			[AbilityId.GiantSlayer] = AbilityTag.Offense,
			[AbilityId.OpeningStrike] = AbilityTag.Offense,
			[AbilityId.QuickChange] = AbilityTag.Offense,
			[AbilityId.Ambush] = AbilityTag.Offense,
			[AbilityId.Cavalier] = AbilityTag.Offense | AbilityTag.Defense | AbilityTag.Mobility,
			[AbilityId.SoloAct] = AbilityTag.Offense | AbilityTag.Class,
			[AbilityId.MixedBattery] = AbilityTag.Offense | AbilityTag.Class,
			[AbilityId.Hookshot] = AbilityTag.Mobility | AbilityTag.Offense,
			[AbilityId.Rescuer] = AbilityTag.Support,
			[AbilityId.Outbreak] = AbilityTag.Offense,
			[AbilityId.BloodMagic] = AbilityTag.Offense | AbilityTag.Class,
			[AbilityId.Deflect] = AbilityTag.Defense | AbilityTag.Class,
			[AbilityId.RaiseDead] = AbilityTag.Offense | AbilityTag.Class,
			[AbilityId.Pincushion] = AbilityTag.Offense | AbilityTag.Class,
			[AbilityId.Payback] = AbilityTag.Offense | AbilityTag.Defense,
			[AbilityId.Spellweaver] = AbilityTag.Offense | AbilityTag.Class,
			[AbilityId.SoulLink] = AbilityTag.Support,
			[AbilityId.VolatileBrew] = AbilityTag.Support | AbilityTag.Offense,
			[AbilityId.Tamer] = AbilityTag.Utility,
			[AbilityId.MixedMagazine] = AbilityTag.Offense | AbilityTag.Class,
			[AbilityId.GuardDogs] = AbilityTag.Offense | AbilityTag.Class,
			[AbilityId.ManaWard] = AbilityTag.Defense | AbilityTag.Class,
			[AbilityId.Grudge] = AbilityTag.Offense,
			[AbilityId.Lancer] = AbilityTag.Offense | AbilityTag.Class | AbilityTag.Mobility,
			[AbilityId.Demolitionist] = AbilityTag.Offense | AbilityTag.Defense,
			[AbilityId.Brewmaster] = AbilityTag.Utility | AbilityTag.Offense,
			[AbilityId.HomeTurf] = AbilityTag.Defense | AbilityTag.Events | AbilityTag.Building,
			[AbilityId.Unburdened] = AbilityTag.Offense | AbilityTag.Mobility,
			[AbilityId.HeavyBlows] = AbilityTag.Offense | AbilityTag.Class,
			[AbilityId.Momentum] = AbilityTag.Offense | AbilityTag.Class | AbilityTag.Mobility,
			[AbilityId.SteadyAim] = AbilityTag.Offense | AbilityTag.Class,
			[AbilityId.QuickHands] = AbilityTag.Offense | AbilityTag.Class,
			[AbilityId.ArcaneFocus] = AbilityTag.Offense | AbilityTag.Class,
			[AbilityId.ManaFlow] = AbilityTag.Class | AbilityTag.Utility,
			[AbilityId.Meditation] = AbilityTag.Class | AbilityTag.Utility,
			[AbilityId.PackLeader] = AbilityTag.Offense | AbilityTag.Class,
			[AbilityId.DrillSergeant] = AbilityTag.Offense | AbilityTag.Class,
			[AbilityId.GuardianAura] = AbilityTag.Defense | AbilityTag.Support | AbilityTag.Class,
			[AbilityId.Guts] = AbilityTag.Defense,
			[AbilityId.Lifeline] = AbilityTag.Defense,
			[AbilityId.Rebound] = AbilityTag.Defense,
			[AbilityId.Steadfast] = AbilityTag.Defense,
			[AbilityId.Antidote] = AbilityTag.Defense,
			[AbilityId.ThickSkin] = AbilityTag.Defense,
			[AbilityId.IronStomach] = AbilityTag.Defense | AbilityTag.Utility,
			[AbilityId.LavaWader] = AbilityTag.Defense | AbilityTag.Mobility,
			[AbilityId.DeepBreath] = AbilityTag.Defense | AbilityTag.Mobility,
			[AbilityId.Riptide] = AbilityTag.Offense | AbilityTag.Mobility,
			[AbilityId.Sprinter] = AbilityTag.Mobility,
			[AbilityId.AirStep] = AbilityTag.Mobility,
			[AbilityId.SafeLanding] = AbilityTag.Mobility | AbilityTag.Defense,
			[AbilityId.Wayfinder] = AbilityTag.Mobility | AbilityTag.Utility,
			[AbilityId.OreSense] = AbilityTag.Mining | AbilityTag.Utility,
			[AbilityId.Prospector] = AbilityTag.Mining,
			[AbilityId.GemFinder] = AbilityTag.Mining,
			[AbilityId.Excavator] = AbilityTag.Mining,
			[AbilityId.DeepDelver] = AbilityTag.Mining,
			[AbilityId.Borer] = AbilityTag.Mining,
			[AbilityId.PatientAngler] = AbilityTag.Fishing,
			[AbilityId.CrateHunter] = AbilityTag.Fishing,
			[AbilityId.QuestBoard] = AbilityTag.Fishing | AbilityTag.Utility,
			[AbilityId.MasterAngler] = AbilityTag.Fishing,
			[AbilityId.LavaLine] = AbilityTag.Fishing,
			[AbilityId.Tidecaller] = AbilityTag.Fishing | AbilityTag.Mobility,
			[AbilityId.MagnetHands] = AbilityTag.Utility,
			[AbilityId.Herbalist] = AbilityTag.Utility,
			[AbilityId.NightOwl] = AbilityTag.Utility,
			[AbilityId.Builder] = AbilityTag.Building,
			[AbilityId.SwiftBuilder] = AbilityTag.Building,
			[AbilityId.Plasterer] = AbilityTag.Building,
			[AbilityId.ThriftyBuilder] = AbilityTag.Building,
			[AbilityId.LongArms] = AbilityTag.Building,
			[AbilityId.BargainHunter] = AbilityTag.Utility,
			[AbilityId.LuckyFind] = AbilityTag.Utility,
			[AbilityId.ThriftyBrewer] = AbilityTag.Utility,
			[AbilityId.HeartyMeals] = AbilityTag.Utility,
			[AbilityId.Bard] = AbilityTag.Support | AbilityTag.Class,
			[AbilityId.Heroics] = AbilityTag.Defense,
			[AbilityId.LastManStanding] = AbilityTag.Offense | AbilityTag.Defense | AbilityTag.Support,
			[AbilityId.Enmity] = AbilityTag.Defense | AbilityTag.Support,
			[AbilityId.LowProfile] = AbilityTag.Defense,
			[AbilityId.ExploitWeakness] = AbilityTag.Offense,
			[AbilityId.SpareHand] = AbilityTag.Utility,
			[AbilityId.Attunement] = AbilityTag.Utility,
			[AbilityId.Ironhide] = AbilityTag.Defense,
			[AbilityId.WatchfulEye] = AbilityTag.Utility,
			[AbilityId.Stoneskin] = AbilityTag.Defense,
			[AbilityId.Slayer] = AbilityTag.Offense,
			[AbilityId.Virulence] = AbilityTag.Offense,
			[AbilityId.LingeringVenom] = AbilityTag.Offense,
			[AbilityId.Counterbalance] = AbilityTag.Offense,
			[AbilityId.BloodPrice] = AbilityTag.Offense,
			[AbilityId.Overchannel] = AbilityTag.Offense,
			[AbilityId.Adversity] = AbilityTag.Offense,
			[AbilityId.Relentless] = AbilityTag.Offense,
			[AbilityId.Overkill] = AbilityTag.Offense,
			[AbilityId.WarBand] = AbilityTag.Offense,
			[AbilityId.TagTeam] = AbilityTag.Offense,
			[AbilityId.LuckyStrike] = AbilityTag.Offense,
			[AbilityId.IronWill] = AbilityTag.Defense,
			[AbilityId.Stagger] = AbilityTag.Defense,
			[AbilityId.FieldMedic] = AbilityTag.Support,
			[AbilityId.PeoplePerson] = AbilityTag.Support | AbilityTag.Offense,
			[AbilityId.Slipstream] = AbilityTag.Defense,
			[AbilityId.Plunder] = AbilityTag.Events | AbilityTag.Utility,
			[AbilityId.HarvestMoon] = AbilityTag.Events | AbilityTag.Offense,
			[AbilityId.Frostbite] = AbilityTag.Events | AbilityTag.Offense,
			[AbilityId.EterniaWard] = AbilityTag.Events | AbilityTag.Offense,
			[AbilityId.Sunspot] = AbilityTag.Events | AbilityTag.Offense,
		};
		/// <summary>Only exists in multiplayer: hidden and unusable in single player (Damar).</summary>
		public bool MultiplayerOnly => Id is AbilityId.LastManStanding or AbilityId.WarBand or AbilityId.TagTeam or AbilityId.FieldMedic or AbilityId.Rescuer or AbilityId.SoulLink;

		private static readonly System.Collections.Generic.HashSet<AbilityId> HardmodeOnly = new()
		{
			AbilityId.ScanPlus, AbilityId.Riptide, AbilityId.DeepDelver,
			AbilityId.Plunder, AbilityId.HarvestMoon, AbilityId.Frostbite, AbilityId.EterniaWard, AbilityId.Sunspot, AbilityId.LongArms, AbilityId.Lifeline,
			AbilityId.Heroics, AbilityId.LastManStanding, AbilityId.SpareHand, AbilityId.Attunement,
			AbilityId.Tidecaller, AbilityId.Ironhide, AbilityId.Borer, AbilityId.WatchfulEye, AbilityId.Stoneskin, AbilityId.Slayer,
			AbilityId.BloodPrice, AbilityId.WarBand, AbilityId.LuckyStrike, AbilityId.Stagger,
		};
	}

	public static class AbilityData
	{
		private static readonly int OwnCount = Enum.GetValues<AbilityId>().Length;

		/// <summary>Every ability: this mod's, then any that add-ons bring. An add-on's ids follow the enum's.</summary>
		public static AbilityDef[] All { get; private set; } = new AbilityDef[OwnCount];

		/// <summary>Counter keys the client tracks. Boss and event keys are added when the server credits the player.</summary>
		public static string BossKey(int npcType) => "boss_" + (NPCLoader.GetNPC(npcType)?.FullName ?? npcType.ToString()); // a modded NPC's number can change
		public static string EventKey(Systems.GameEvent e) => "event_" + e;

		private static void Add(AbilityId id, string name, AbilityCategory cat, int cost, int icon, string effect, params Requirement[] needs)
			=> All[(int)id] = new AbilityDef { Id = id, Name = name, Category = cat, Cost = cost, Icon = icon, Effect = effect, Needs = needs };

		static AbilityData()
		{
			var C = AbilityCategory.Combat; var D = AbilityCategory.Defense; var M = AbilityCategory.Movement;
			var Mi = AbilityCategory.Mining; var F = AbilityCategory.Fishing; var U = AbilityCategory.Utility; var E = AbilityCategory.Events;
			Requirement N(string k, long t, string s) => Requirement.Count(k, t, s);

			// Combat
			Add(AbilityId.Scan, "Scan", C, 1, ItemID.LifeformAnalyzer, "Shows the portrait, level and life bar of enemies and allies. Bosses get a big bar at the bottom of the screen", Requirement.Level(5));
			Add(AbilityId.Bloodrush, "Bloodrush", C, 4, ItemID.BloodySpine, "Your kills heal 0.8% of max life (once a second)", N("kills", 1000, "Kill 1,000 enemies"), Requirement.Stat(StatType.Devotion, 10),
				N("evilBossDefeats", 10, "Defeat the Eater of Worlds or Brain of Cthulhu 10 times"));
			Add(AbilityId.CoupDeGrace, "Coup de Grace", C, 3, ItemID.EyeoftheGolem, "+8% damage to enemies below 15% life", N("critKills", 650, "Finish 650 enemies with a critical hit"));
			Add(AbilityId.LastStand, "Last Stand", C, 3, ItemID.AnkhCharm, "+6% damage while below 20% life", N("lowLifeBossKills", 1, "Beat a boss while below 20% life"));
			Add(AbilityId.AerialAce, "Aerial Ace", C, 2, ItemID.ShinyRedBalloon, "+5% damage while in the air", N("airKills", 400, "Kill 400 enemies while airborne"), Requirement.Stat(StatType.Agility, 10));
			Add(AbilityId.BattleTrance, "Battle Trance", C, 4, ItemID.WarriorEmblem, "10 kills within 10 seconds gives +6% attack speed for 6 seconds", Requirement.Flag(EventKey(Systems.GameEvent.GoblinArmy), "Defeat the Goblin Army"), N("goblins", 300, "Kill 300 goblins"), Requirement.Stat(StatType.Agility, 15));
			Add(AbilityId.BountyHunter, "Bounty Hunter", C, 2, ItemID.GoldChest, "+25% XP from Elite enemies and +15% XP from bosses", N("elites", 30, "Kill 30 Elite enemies"));
			Add(AbilityId.GiantSlayer, "Giant Slayer", C, 3, ItemID.Ruler, "+6% damage to enemies 5 or more levels above you", N("underBossKills", 5, "Beat 5 bosses while 5+ levels below them"));
			Add(AbilityId.OpeningStrike, "Opening Strike", C, 4, ItemID.FeralClaws, "+12% damage on your first hit against an enemy at full life", N("kills", 2500, "Kill 2,500 enemies"));
			Add(AbilityId.QuickChange, "Quick Change", C, 3, ItemID.AvengerEmblem, "Hitting with a different damage type than your last weapon gives +8% damage for 3 s. Each type can do this once every 6 s. Whips count as summon; minions and sentries don't count",
				new Requirement { Text = "Kill 200 enemies with each of 3 damage types", Target = 3 * PlaystyleAbilitiesPlayer.SwitchKills, Current = PlaystyleAbilitiesPlayer.SwitchProgress });
			Add(AbilityId.Ambush, "Ambush", C, 3, ItemID.InvisibilityPotion, "Once every 18 s, your next weapon hit deals +40% damage. Getting hit makes it ready again at once. After 4 s without attacking or being hit, enemies are less likely to target you",
				Requirement.Stat(StatType.Agility, 10), N("backKills", 150, "Kill 150 enemies from behind"));
			Add(AbilityId.Cavalier, "Cavalier", C, 3, ItemID.HardySaddle, "+5% damage and +4 defense while riding a mount. Half of that on mounts that can fly forever, and nothing in minecarts",
				N("mountKills", 400, "Kill 400 enemies while riding a mount"));
			Add(AbilityId.Unburdened, "Unburdened", C, 4, ItemID.FamiliarShirt, "Each empty armor slot gives +4% damage and +7% movement speed. Vanity slots don't matter",
				N("bareKills", 500, "Kill 500 enemies with an armor slot empty"));
			Add(AbilityId.SoloAct, "Solo Act", C, 3, ItemID.BlandWhip, "Whips deal +20% damage while you have no minions or sentries out",
				Requirement.Stat(StatType.Command, 15), N("whipWeaponKills", 500, "Kill 500 enemies with a whip"));
			Add(AbilityId.MixedBattery, "Mixed Battery", C, 2, ItemID.HoundiusShootius, "Sentries deal +3% damage for each different kind of sentry you have out, up to +12%",
				Requirement.Stat(StatType.Command, 12), N("sentryKills", 300, "Kill 300 enemies with sentries"));
			Add(AbilityId.Hookshot, "Hookshot", M, 2, ItemID.GrapplingHook, "Letting go of a grappling hook gives +20% movement speed for 2 s, and your first weapon hit in that time deals +6% damage",
				Requirement.Stat(StatType.Agility, 10), N("grapples", 1000, "Grapple 1,000 times"));
			Add(AbilityId.HomeTurf, "Home Turf", D, 2, ItemID.Bed, "During invasions and events, being within 60 tiles of your bed gives +6 defense and +2 life per second. Not while another boss is around",
				N("placed", 10000, "Place 10,000 blocks"), Requirement.Sum(3, "Defeat 3 invasions", EventKey(Systems.GameEvent.GoblinArmy), EventKey(Systems.GameEvent.FrostLegion), EventKey(Systems.GameEvent.Pirates), EventKey(Systems.GameEvent.Martians), EventKey(Systems.GameEvent.OldOnesArmy)));
			Add(AbilityId.Rescuer, "Rescuer", U, 4, ItemID.CrossNecklace, "When a teammate dies, a ring marks the spot. Stand in it for 3 s to bring them back there with 30% life. Once per player per boss fight, and not for Hardcore characters. Multiplayer only",
				Requirement.Stat(StatType.Devotion, 15), N("allyBossKills", 50, "Defeat 50 bosses with an ally nearby"));
			Add(AbilityId.Outbreak, "Outbreak", C, 3, ItemID.VialofVenom, "When an enemy dies, the debuffs you put on it jump to up to 3 enemies within 12 tiles, for half the time they had left",
				N("debuffedKills", 1000, "Kill 1,000 enemies that have a debuff"), Requirement.Flag(BossKey(NPCID.QueenBee), "Defeat Queen Bee"));
			Add(AbilityId.BloodMagic, "Blood Magic", C, 4, ItemID.SharpTears, "When you don't have enough mana, magic weapons take the rest from your life instead: 1 life for every 2 mana, but never below 20% life. Those spells deal +10% damage",
				Requirement.Stat(StatType.Intelligence, 15), N("magicUses", 2000, "Use magic weapons 2,000 times"));
			Add(AbilityId.Deflect, "Deflect", C, 4, ItemID.SquireShield, "The first swing after you click with a melee weapon parries for 0.33 seconds: hits from the front are blocked, attackers take double the damage back (up to 1,000) and shots fly back at the enemy. Ready again 2 seconds after. Autoswing doesn't trigger it",
				Requirement.Stat(StatType.Endurance, 10), N("meleeWeaponKills", 1500, "Kill 1,500 enemies with melee weapons"));
			Add(AbilityId.RaiseDead, "Raise Dead", C, 4, ItemID.AbigailsFlower, "Every 10 kills, the last enemy you killed rises as a ghost and fights for you for 10 seconds. Stronger enemies make stronger ghosts, and minion damage bonuses apply. Takes no minion slot. Bosses can't be raised",
				Requirement.Stat(StatType.Spirit, 15), N("minionKills", 1000, "Kill 1,000 enemies with minions"));
			Add(AbilityId.Pincushion, "Pincushion", C, 3, ItemID.BoneJavelin, "Thrown weapons stay stuck in an enemy, up to 8. Stop throwing for 1 second and they all rip out, each dealing 40% of its hit again. Explosives don't stick",
				Requirement.Stat(StatType.Throwing, 12), N("thrownKills", 1000, "Kill 1,000 enemies with thrown weapons"));
			Add(AbilityId.Payback, "Payback", C, 4, ItemID.ThornsPotion, "Damage you take from enemies is stored, up to half your max life. Once it's full, your next melee hit releases a blast for 5 times that much within 15 tiles",
				Requirement.Stat(StatType.Endurance, 15), N("damageTaken", 20000, "Take 20,000 damage"));
			Add(AbilityId.Spellweaver, "Spellweaver", C, 3, ItemID.SpellTome, "Hit with 3 different magic weapons within 6 seconds, and the third sets off a burst for 150% of its damage within 6 tiles (8 second cooldown)",
				Requirement.Stat(StatType.Intelligence, 12), N("magicUses", 3000, "Use magic weapons 3,000 times"));
			Add(AbilityId.SoulLink, "Soul Link", U, 3, ItemID.BandofRegeneration, "You're linked to the nearest ally within 40 tiles: you take 30% of the damage they would take, and half of your life regeneration also heals them. Stops while you're at 25% life or less. Multiplayer only",
				Requirement.Stat(StatType.Devotion, 12), N("allyKills", 300, "Kill 300 enemies with an ally nearby"));
			Add(AbilityId.VolatileBrew, "Volatile Brew", U, 4, ItemID.ToxicFlask, "Right-click with a buff potion, flask or healing potion to throw it (10 second cooldown). You and allies within 6 tiles get a buff or flask for half its time, and enemies get a matching debuff for 6 seconds. A healing potion heals its full amount and gives Potion Sickness. Anyone already sick heals 1% of it, and is sick for 1 second longer",
				new Requirement { Text = "Finish the first 2 steps of the Witch Doctor's quest chain", Target = 2, Current = a => a.Player.GetModPlayer<Quests.QuestPlayer>().StepsDone("totem") },
				Requirement.Stat(StatType.Wisdom, 10), N("buffPotions", 150, "Drink 150 buff potions"));
			Add(AbilityId.GuardDogs, "Guard Dogs", C, 3, ItemID.Bone, "When an enemy hits you, your minions all go for it for 4 seconds and deal +25% damage to it",
				Requirement.Stat(StatType.Spirit, 15), N("minionKills", 1000, "Kill 1,000 enemies with minions"));
			Add(AbilityId.ManaWard, "Mana Ward", D, 4, ItemID.CelestialCuffs, "A quarter of the damage you take comes out of your mana instead, at 2 mana for each life saved. It stops working when you run out of mana",
				Requirement.Stat(StatType.Wisdom, 15), N("magicHitsTaken", 500, "Take 500 hits from enemies while holding a magic weapon"));
			Add(AbilityId.Grudge, "Grudge", C, 2, ItemID.Tombstone, "+8% damage to the last boss that killed you, until you beat it",
				N("bossDeaths", 10, "Die to bosses 10 times"));
			Add(AbilityId.TagTeam, "Tag Team", C, 2, ItemID.TeamDye, "+2% damage to an enemy for each other player who hit it in the last 3 seconds (up to 3 players)",
				N("allyKills", 300, "Kill 300 enemies with an ally nearby"));
			Add(AbilityId.Tamer, "Tamer", U, 3, ItemID.DogWhistle, "Your pet and your light pet each give a small bonus. Every pet has its own, and light pets help with things like mining, building and fishing. With this equipped, a pet's item shows what it gives",
				N("petsUsed", 15, "Use 15 different pets or light pets"));
			Add(AbilityId.Demolitionist, "Demolitionist", C, 3, ItemID.Dynamite, "Your explosives deal you 25% of their damage, have a 25% bigger blast and can't break blocks",
				Requirement.Flag(BossKey(NPCID.SkeletronHead), "Defeat Skeletron"), N("explosiveKills", 300, "Kill 300 enemies with explosives"));
			Add(AbilityId.Brewmaster, "Brewmaster", U, 3, ItemID.AlchemyTable, "Your buff potions last 50% longer and are 25% stronger, but you can only have 4 at once: a new one replaces the oldest. Food, flasks, healing and mana potions, songs and buffs from other players don't count",
				N("potionsCrafted", 100, "Craft 100 potions"), N("buffPotions", 300, "Drink 300 buff potions"));
			Add(AbilityId.MixedMagazine, "Mixed Magazine", C, 3, ItemID.EndlessMusketPouch, "Your shots take turns through every kind of ammo in your ammo slots that fits the weapon. Hitting an enemy with 2 different kinds within 3 seconds gives +8% ranged damage against it, and 3 kinds give +12%. Uses up your expensive ammo too",
				Requirement.Stat(StatType.Dexterity, 12), N("ammoKinds", 4, "Carry 4 kinds of arrows, bullets, rockets or darts at once"));
			Add(AbilityId.Lancer, "Lancer", C, 3, ItemID.Trident, "Running with a spear or lance in hand builds a charge over 2 seconds. Your next hit with it spends the charge for up to +40% damage and double knockback. The charge fades 3 seconds after you stop running",
				Requirement.Stat(StatType.Finesse, 15), N("spearKills", 750, "Kill 750 enemies with spears or lances"));
			Add(AbilityId.ScanPlus, "Scan+", C, 2, ItemID.Radar, "Scan also shows the enemy's defense and contact damage, and keeps showing other enemies during a boss fight", Requirement.Flag(EventKey(Systems.GameEvent.Martians), "Defeat Martian Madness"));

			// Class: one per stat, earned by investing in it.
			var K = AbilityCategory.Class;
			Add(AbilityId.HeavyBlows, "Heavy Blows", K, 2, ItemID.BerserkerGlove, "+15% melee knockback and +3% true melee damage", Requirement.Stat(StatType.Strength, 20));
			Add(AbilityId.Momentum, "Momentum", K, 2, ItemID.Rally, "+5% melee speed while moving", Requirement.Stat(StatType.Finesse, 20));
			Add(AbilityId.SteadyAim, "Steady Aim", K, 2, ItemID.RifleScope, "+4% ranged damage while standing still", Requirement.Stat(StatType.Dexterity, 20));
			Add(AbilityId.QuickHands, "Quick Hands", K, 2, ItemID.ThrowingKnife, "+6% throwing speed", Requirement.Stat(StatType.Throwing, 20));
			Add(AbilityId.ArcaneFocus, "Arcane Focus", K, 2, ItemID.CelestialEmblem, "+4% magic damage while above 50% mana", Requirement.Stat(StatType.Intelligence, 20));
			Add(AbilityId.Meditation, "Meditation", K, 2, ItemID.ManaRegenerationPotion, "+20% mana regeneration while not attacking", Requirement.Stat(StatType.Wisdom, 15));
			// Damar (26 Dec): Mana Flow used to be for everyone; now a cheap ability a mage unlocks early.
			Add(AbilityId.ManaFlow, "Mana Flow", K, 1, ItemID.NaturesGift, "Once you stop casting and your mana starts coming back, it comes back twice as fast for 2 s. Mana Sickness is 25% shorter",
				Requirement.Stat(StatType.Wisdom, 5), N("magicUses", 500, "Use magic weapons 500 times"));
			Add(AbilityId.PackLeader, "Pack Leader", K, 2, ItemID.PygmyNecklace, "+4% minion damage", Requirement.Stat(StatType.Spirit, 20));
			Add(AbilityId.DrillSergeant, "Drill Sergeant", K, 2, ItemID.FireWhip, "+10% whip range", Requirement.Stat(StatType.Command, 20));
			Add(AbilityId.GuardianAura, "Guardian Aura", K, 3, ItemID.PaladinsShield, "You and allies within 30 tiles get +2 defense", Requirement.Stat(StatType.Devotion, 20));

			// Defense
			Add(AbilityId.Guts, "Guts", D, 6, ItemID.FrozenTurtleShell, "A hit that would kill you leaves you on 1 life instead, with Cross Necklace-length invincibility (doubled if you already have it). Once every 5 minutes",
				Requirement.Level(40), Requirement.Stat(StatType.Endurance, 20), Requirement.Stat(StatType.Vitality, 15), N("hitsTaken", 500, "Take 500 hits"));
			Add(AbilityId.Lifeline, "Lifeline", D, 5, ItemID.GreaterHealingPotion, "Dropping to 15% life drinks your best healing potion automatically, even with Potion Sickness (30 second cooldown)",
				Requirement.Level(45), Requirement.Stat(StatType.Vitality, 20), Requirement.Flag(BossKey(NPCID.Plantera), "Take part in a Plantera kill"));
			Add(AbilityId.Rebound, "Rebound", D, 3, ItemID.BandofRegeneration, "Dropping below 25% life regenerates 4 life a second for 4 seconds (90 second cooldown)", N("lowHits", 300, "Take 300 hits while below 25% life"), Requirement.Stat(StatType.Vitality, 15));
			Add(AbilityId.Steadfast, "Steadfast", D, 1, ItemID.CobaltShield, "Immune to knockback while standing still", Requirement.Stat(StatType.Endurance, 10));
			Add(AbilityId.Antidote, "Antidote", D, 2, ItemID.Bezoar, "Debuffs on you wear off 20% faster", N("debuffs", 300, "Be hit by 300 debuffs"), Requirement.Stat(StatType.Devotion, 10));
			Add(AbilityId.ThickSkin, "Thick Skin", D, 2, ItemID.IronskinPotion, "+3 defense", Requirement.Stat(StatType.Vitality, 10), Requirement.Stat(StatType.Endurance, 5));
			Add(AbilityId.IronStomach, "Iron Stomach", D, 2, ItemID.HeartreachPotion, "Potion sickness lasts 5 seconds less", N("healPotions", 100, "Drink 100 healing potions"), Requirement.Stat(StatType.Vitality, 8));
			Add(AbilityId.LavaWader, "Lava Wader", D, 2, ItemID.LavaCharm, "2 seconds of lava immunity (recharges out of lava)", N("hellKills", 300, "Kill 300 enemies in the Underworld"), Requirement.Stat(StatType.Endurance, 12));
			Add(AbilityId.DeepBreath, "Deep Breath", D, 1, ItemID.GillsPotion, "+30% breath underwater", N("underwaterSeconds", 600, "Spend 10 minutes underwater"), Requirement.Stat(StatType.Vitality, 5));
			Add(AbilityId.Riptide, "Riptide", D, 3, ItemID.ReaverShark, "In water: +20% movement speed and +4% damage",
				N("sharks", 50, "Kill 50 Sharks"), Requirement.Stat(StatType.Agility, 12), Requirement.Flag(BossKey(NPCID.DukeFishron), "Take part in a Duke Fishron kill"));

			// Movement
			Add(AbilityId.Sprinter, "Sprinter", M, 2, ItemID.HermesBoots, "Reach top running speed 50% faster", Requirement.Stat(StatType.Agility, 15));
			Add(AbilityId.AirStep, "Air Step", M, 5, ItemID.CloudinaBottle, "One extra mid-air jump, or +20% flight time while wearing wings",
				Requirement.Stat(StatType.Agility, 25), N("airKills", 300, "Kill 300 enemies while airborne"));
			Add(AbilityId.SafeLanding, "Safe Landing", M, 1, ItemID.LuckyHorseshoe, "No fall damage from falls under 35 tiles", N("falls", 50, "Take fall damage 50 times"), Requirement.Stat(StatType.Agility, 8));
			Add(AbilityId.Wayfinder, "Wayfinder", M, 1, ItemID.MagicMirror, "Magic Mirrors and Recall potions work 30% faster", N("recalls", 100, "Use a mirror or Recall potion 100 times"));

			// Mining
			Add(AbilityId.OreSense, "Ore Sense", Mi, 1, ItemID.SpelunkerPotion, "Ore and gems within 8 tiles sparkle", N("ore", 500, "Mine 500 ore or gems"));
			Add(AbilityId.Prospector, "Prospector", Mi, 2, ItemID.GoldPickaxe, "6% chance for an extra ore when you mine ore", N("ore", 3000, "Mine 3,000 ore or gems"));
			Add(AbilityId.GemFinder, "Gem Finder", Mi, 2, ItemID.Diamond, "10% chance for an extra gem when you mine gems", N("gems", 200, "Mine 200 gems"));
			Add(AbilityId.Excavator, "Excavator", Mi, 2, ItemID.Toolbelt, "+10% mining speed", N("blocks", 10000, "Mine 10,000 blocks"), Requirement.Stat(StatType.Strength, 10));
			Add(AbilityId.DeepDelver, "Deep Delver", Mi, 2, ItemID.MoonStone, "+5% mining XP and Ore Sense reaches twice as far", N("hmOre", 500, "Mine 500 Hardmode ore"));

			// Fishing
			Add(AbilityId.PatientAngler, "Patient Angler", F, 1, ItemID.FishingPotion, "+6 fishing power", N("fish", 200, "Catch 200 fish"));
			Add(AbilityId.CrateHunter, "Crate Hunter", F, 2, ItemID.CratePotion, "+5% chance to fish up a crate", N("crates", 50, "Open 50 fishing crates"));
			Add(AbilityId.QuestBoard, "Quest Board", F, 1, ItemID.AnglerHat, "Tells you today's quest fish and where it's caught", N("anglerQuests", 10, "Finish 10 Angler quests"));
			Add(AbilityId.MasterAngler, "Master Angler", F, 4, ItemID.GoldenFishingRod, "8% chance to catch double", N("anglerQuests", 50, "Finish 50 Angler quests"));
			Add(AbilityId.LavaLine, "Lava Line", F, 3, ItemID.BottomlessLavaBucket, "You can fish in lava", N("lavaCatches", 10, "Catch 10 things from lava"));

			// Utility
			Add(AbilityId.MagnetHands, "Magnet Hands", U, 1, ItemID.TreasureMagnet, "+30% item pickup range", Requirement.Level(10));
			Add(AbilityId.Herbalist, "Herbalist", U, 1, ItemID.Daybloom, "20% chance for an extra herb when harvesting", N("herbs", 300, "Harvest 300 herbs"), Requirement.Stat(StatType.Devotion, 5));
			Add(AbilityId.NightOwl, "Night Owl", U, 1, ItemID.NightOwlPotion, "A soft light around you at night", N("nightKills", 500, "Kill 500 enemies at night"));
			Add(AbilityId.Builder, "Builder", U, 1, ItemID.BuilderPotion, "+2 block placement range", N("placed", 1000, "Place 1,000 blocks"));
			Add(AbilityId.SwiftBuilder, "Swift Builder", U, 1, ItemID.BrickLayer, "Place blocks 25% faster", N("placed", 5000, "Place 5,000 blocks"));
			Add(AbilityId.Plasterer, "Plasterer", U, 1, ItemID.PortableCementMixer, "Place walls 50% faster", N("walls", 2000, "Place 2,000 walls"));
			Add(AbilityId.ThriftyBuilder, "Thrifty Builder", U, 2, ItemID.ArchitectGizmoPack, "10% chance not to use up a block or wall you place", N("placed", 25000, "Place 25,000 blocks"), N("walls", 10000, "Place 10,000 walls"));
			Add(AbilityId.LongArms, "Long Arms", U, 2, ItemID.ExtendoGrip, "+2 more block placement range (stacks with Builder)", N("placed", 50000, "Place 50,000 blocks"));
			Add(AbilityId.BargainHunter, "Bargain Hunter", U, 2, ItemID.PiggyBank, "Shop prices 5% lower", N("coinsSpent", 500000, "Spend 50 gold in shops"));
			Add(AbilityId.LuckyFind, "Lucky Find", U, 2, ItemID.LuckyCoin, "+0.05 luck", N("goldChests", 25, "Open 25 Gold Chests"));
			Add(AbilityId.ThriftyBrewer, "Thrifty Brewer", U, 1, ItemID.TitanPotion, "Buff potions last 15% longer", N("buffPotions", 200, "Drink 200 buff potions"));
			Add(AbilityId.Bard, "Pitch Perfect", U, 3, ItemID.Harp, "You can wield music itself. Playing an instrument gives you and players within 50 tiles a random song buff for 30 s (12 s cooldown per instrument; Drum Set 3 min, 30 s cooldown). Harps also heal the party on use (30 / Magical Harp 45 HP, every 40 s; Magical Harp crits cut that by 5 s). Hits with damaging instruments can replay the song early (10%, 40% on crit, 8 s cooldown)", N("songs", 200, "Play instruments 200 times"), Requirement.Stat(StatType.Devotion, 14));

			// Added 18 Dec (Damar)
			string[] hmBosses = { BossKey(NPCID.QueenSlimeBoss), BossKey(NPCID.Spazmatism), BossKey(NPCID.TheDestroyer), BossKey(NPCID.SkeletronPrime),
				BossKey(NPCID.Plantera), BossKey(NPCID.Golem), BossKey(NPCID.DukeFishron), BossKey(NPCID.HallowBoss), BossKey(NPCID.CultistBoss), BossKey(NPCID.MoonLordCore) };
			Add(AbilityId.Heroics, "Heroics", D, 4, ItemID.HeroShield, "Below 30% life: +8 defense and +6% damage reduction",
				Requirement.Sum(3, "Take part in 3 mechanical boss kills", BossKey(NPCID.Spazmatism), BossKey(NPCID.TheDestroyer), BossKey(NPCID.SkeletronPrime)), Requirement.Stat(StatType.Endurance, 15));
			Add(AbilityId.LastManStanding, "Last Man Standing", C, 4, ItemID.WarriorEmblem, "When a player near you dies: +8% damage, +6 defense and +5% damage reduction for 6 s. Stacks up to 3 times. Multiplayer only",
				N("lastAliveBoss", 1, "Be the last player alive when a boss dies (multiplayer)"), Requirement.Level(30));
			Add(AbilityId.Enmity, "Enmity", D, 2, ItemID.FleshKnuckles, "Enemies are much more likely to target you", Requirement.Stat(StatType.Endurance, 12), N("hitsTaken", 1000, "Take 1,000 hits"));
			Add(AbilityId.LowProfile, "Low Profile", U, 1, ItemID.PutridScent, "Enemies are a little less likely to target you", Requirement.Stat(StatType.Agility, 10), N("kills", 500, "Kill 500 enemies"));
			Add(AbilityId.ExploitWeakness, "Exploit Weakness", C, 3, ItemID.FlaskofVenom, "+5% critical strike chance and +5% damage against enemies with a debuff", N("debuffedKills", 400, "Kill 400 enemies that have a debuff"));
			Add(AbilityId.SpareHand, "Spare Hand", U, 7, ItemID.DemonHeart, "One extra accessory slot", Requirement.Level(50), Requirement.Flag(BossKey(NPCID.Golem), "Take part in a Golem kill"));
			Add(AbilityId.Attunement, "Attunement", U, 3, ItemID.Terrarium, "One bonus from the biome you're in (see the deck for the list)",
				Requirement.Stat(StatType.Command, 15), Requirement.Stat(StatType.Spirit, 15), Requirement.Sum(3, "Take part in 3 mechanical boss kills", BossKey(NPCID.Spazmatism), BossKey(NPCID.TheDestroyer), BossKey(NPCID.SkeletronPrime)));
			Add(AbilityId.Tidecaller, "Tidecaller", F, 3, ItemID.FishronWings, "Swim faster, +30% breath and +10 fishing power", N(BossKey(NPCID.DukeFishron), 10, "Beat Duke Fishron 10 times"));
			Add(AbilityId.Ironhide, "Ironhide", D, 3, ItemID.MechanicalSkull, "+5 defense and 50% less knockback taken", N(BossKey(NPCID.SkeletronPrime), 10, "Beat Skeletron Prime 10 times"));
			Add(AbilityId.Borer, "Borer", Mi, 2, ItemID.MechanicalWorm, "+20% mining speed", N(BossKey(NPCID.TheDestroyer), 10, "Beat The Destroyer 10 times"));
			Add(AbilityId.WatchfulEye, "Watchful Eye", U, 2, ItemID.MechanicalEye, "See in the dark, and enemies and treasure glow near you", N(BossKey(NPCID.Spazmatism), 10, "Beat The Twins 10 times"));
			Add(AbilityId.Stoneskin, "Stoneskin", D, 4, ItemID.LihzahrdPowerCell, "+4% damage reduction", N(BossKey(NPCID.Golem), 10, "Beat Golem 10 times"));
			Add(AbilityId.Slayer, "Slayer", C, 4, ItemID.Zenith, "+8% damage to bosses", Requirement.Sum(13, "Beat 13 Hardmode bosses", hmBosses));
			// Added 19 Dec (Damar): damage-over-time abilities.
			Add(AbilityId.Virulence, "Virulence", C, 3, ItemID.VialofVenom, "Your damage-over-time debuffs (poison, fire, bleeding...) deal 10% more damage",
				N("debuffedKills", 1000, "Kill 1,000 enemies that have a debuff"), Requirement.Level(20));
			Add(AbilityId.LingeringVenom, "Lingering Venom", C, 2, ItemID.FlaskofPoison, "Debuffs you inflict on enemies last 20% longer",
				N("debuffedKills", 750, "Kill 750 enemies that have a debuff"));
			// Added 19 Dec (Damar): yoyo damage per counterweight owned.
			Add(AbilityId.Counterbalance, "Counterbalance", C, 2, ItemID.YoyoBag, "+1.5% yoyo damage for each kind of counterweight you have equipped (the Yoyo Bag counts as one)",
				N("yoyoKills", 400, "Kill 400 enemies with a yoyo"));
			// Added 22 Dec (Damar): trade-offs and combat abilities.
			Add(AbilityId.BloodPrice, "Blood Price", C, 3, ItemID.BloodMoonStarter, "-20% max life, +8% damage",
				Requirement.Flag(BossKey(NPCID.WallofFlesh), "Beat the Wall of Flesh"), N("lowLifeKills", 300, "Kill 300 enemies while below half life"));
			Add(AbilityId.Overchannel, "Overchannel", C, 3, ItemID.ManaFlower, "-30% max mana, +10% magic damage (works against effects that grow with max mana)",
				Requirement.Stat(StatType.Intelligence, 20), N("magicUses", 5000, "Use magic weapons 5,000 times"));
			Add(AbilityId.Adversity, "Adversity", C, 3, ItemID.Bezoar, "Each harmful debuff on you gives +4% attack speed and +3% crit chance (up to 3 debuffs)",
				Requirement.Flag(BossKey(NPCID.SkeletronHead), "Beat Skeletron"), N("debuffs", 1000, "Be hit by 1,000 debuffs"));
			Add(AbilityId.Relentless, "Relentless", C, 3, ItemID.BerserkerGlove, "Each weapon hit within 2 seconds of your last adds +1% damage, up to +8% (minions and sentries don't count). Getting hit resets it",
				Requirement.Level(20), N("streaks50", 20, "Land 50 weapon hits in a row without being hit, 20 times"));
			Add(AbilityId.Overkill, "Overkill", C, 3, ItemID.Grenade, "40% of the damage past a kill splashes onto up to 2 enemies within 10 tiles (capped at half the killed enemy's max life)",
				N("evilBossDefeats", 1, "Beat the Eater of Worlds or Brain of Cthulhu"), N("oneHitKills", 1000, "Kill 1,000 enemies in one hit"));
			Add(AbilityId.WarBand, "War Band", C, 2, ItemID.WarTable, "+2% damage for each ally within 40 tiles (up to 3)",
				Requirement.Flag(BossKey(NPCID.WallofFlesh), "Beat the Wall of Flesh"), N("allyKills", 300, "Kill 300 enemies with an ally nearby"));
			Add(AbilityId.LuckyStrike, "Lucky Strike", C, 3, ItemID.MasterNinjaGear, "4% of your critical hits crit again for double damage",
				N("boneLees", 100, "Kill 100 Bone Lees"));
			Add(AbilityId.IronWill, "Iron Will", D, 2, ItemID.PaladinsShield, "After standing still for 1 second: +8 defense and +3% damage reduction",
				Requirement.Stat(StatType.Endurance, 10), N("stillHits", 1000, "Take 1,000 hits while standing still"));
			Add(AbilityId.Stagger, "Stagger", D, 4, ItemID.FleshKnuckles, "Hits you take drain your life over 4 seconds instead of all at once, for 110% of the damage. The drain can still kill you",
				Requirement.Flag(BossKey(NPCID.WallofFlesh), "Beat the Wall of Flesh"), Requirement.Stat(StatType.Vitality, 20), N("damageTaken", 50000, "Take 50,000 damage"));
			Add(AbilityId.FieldMedic, "Field Medic", U, 3, ItemID.HeartLantern, "Healing potions you drink also heal allies within 40 tiles for 65% of the potion's healing (not you, and not Lifeline's drink)",
				Requirement.Stat(StatType.Devotion, 15), N("healPotions", 150, "Drink 150 healing potions"));
			// Damar (24 Dec): dodge chance that builds with crits and resets when you dodge. Kept small on purpose
			// ("dont make the dodge chance too high"): 0.6% per crit, 6% at the full 10 stacks.
			Add(AbilityId.Slipstream, "Slipstream", D, 3, ItemID.BlackBelt, "Each critical hit you land adds 0.6% chance to dodge the next hit you take, up to 10 times (6%). Dodging a hit resets it",
				Requirement.Level(25), N("crits", 2000, "Land 2,000 critical hits"));
			// Damar (23 Dec): People Person, "Social Butterfly" version: a little of everything per town NPC nearby.
			Add(AbilityId.PeoplePerson, "People Person", U, 3, ItemID.Confetti, $"Each town NPC within 40 tiles (up to {TradeoffAbilitiesPlayer.PeoplePersonMax}): +1% XP, +1% damage and +0.5 life regen per second",
				N("questsDone", 40, "Complete 40 quests for any NPC"));
			Add(AbilityId.HeartyMeals, "Hearty Meals", U, 1, ItemID.CookedFish, "Well Fed lasts 30% longer", N("foods", 50, "Eat 50 foods"));

			// Events
			Add(AbilityId.Plunder, "Plunder", E, 3, ItemID.CoinGun, "+8% coins from enemies",
				Requirement.Flag(EventKey(Systems.GameEvent.Pirates), "Defeat the Pirate Invasion"), Requirement.Flag(BossKey(NPCID.PirateShip), "Take part in a Flying Dutchman kill"));
			Add(AbilityId.HarvestMoon, "Harvest Moon", E, 3, ItemID.PumpkinMoonMedallion, "+5% damage at night", Requirement.Flag("pumpkin15", "Reach wave 15 of the Pumpkin Moon"));
			Add(AbilityId.Frostbite, "Frostbite", E, 3, ItemID.NaughtyPresent, "Hits have a 6% chance to inflict Frostburn", Requirement.Flag("frost15", "Reach wave 15 of the Frost Moon"));
			Add(AbilityId.EterniaWard, "Eternia Ward", E, 2, ItemID.DD2ElderCrystal, "Sentries deal 5% more damage", Requirement.Flag("ooa3", "Win the Old One's Army at tier 3"), Requirement.Stat(StatType.Command, 15));
			Add(AbilityId.Sunspot, "Sunspot", E, 3, ItemID.SolarTablet, "+3% critical strike chance during the day", N("mothrons", 3, "Kill 3 Mothrons"));
		}

		public static AbilityDef Get(AbilityId id) => All[(int)id];

		// ---------- Add-ons' abilities (called through NPCs.ModSupport) ----------

		internal static AbilityId AddFromAddon(AbilityDef def)
		{
			// Equipped abilities are sent as one byte each.
			if (All.Length > byte.MaxValue)
				throw new InvalidOperationException("Too many abilities.");
			def.Id = (AbilityId)All.Length;
			All = All.Append(def).ToArray();
			return def.Id;
		}

		internal static void RemoveAddons() => All = All.Take(OwnCount).ToArray();

		/// <summary>The name an ability has in save files.</summary>
		public static string SaveName(AbilityId id) => Get(id).AddonKey ?? id.ToString();

		public static bool TryFind(string saveName, out AbilityId id)
		{
			if (Enum.TryParse(saveName, out id) && (int)id >= 0 && (int)id < OwnCount)
				return true;
			int i = Array.FindIndex(All, d => d.AddonKey == saveName);
			id = (AbilityId)Math.Max(i, 0);
			return i >= 0;
		}
	}
}
