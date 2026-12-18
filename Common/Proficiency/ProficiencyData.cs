using System;
using RPGLeveling.Common.Players;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Proficiency
{
	public enum WeaponType
	{
		Melee,
		Whips,
		Guns,
		Bows,
		Throwing,
		Magic,
		Minions,
		Sentries,
		Mining,   // gathering web (smaller)
		Fishing,  // gathering web (smaller)
	}

	public enum NodeEffect
	{
		FlatDamage,       // +X damage on hits with this weapon type
		ArmorPen,         // +X armor penetration on hits with this weapon type
		Crit,             // +X% crit chance with this weapon type
		UseSpeed,         // +X use speed with this weapon type
		Velocity,         // +X projectile speed with this weapon type
		AmmoSave,         // X chance not to use ammo with this weapon type
		ConsumeSave,      // X chance not to use up a thrown weapon
		HeldDR,           // damage reduction while holding this weapon type
		HeldDefense,      // defense while holding this weapon type
		ManaCostHeld,     // mana cost reduction while holding a magic weapon
		ManaRegen,        // mana regen bonus
		MaxMana,          // max mana
		WhipRange,        // whip range
		SummonKnockback,  // summon knockback
		SummonDamage,     // summon damage %
		MinionSlots,      // minion slots (fractional per rank, rounded down)
		SentrySlots,      // sentry slots (fractional per rank, rounded down)
		HitDamagePct,     // +X% damage on hits with this weapon type
		DefensePerSentry, // defense per active sentry (up to 3)
		DRPerSentry,      // damage reduction per active sentry (up to 3)
		Knockback,        // +X% knockback with this weapon type
		CritDamage,       // +X% crit damage with this weapon type
		MoveSpeedHeld,    // move speed while holding this weapon type
		LifeRegenHeld,    // life regen (HP/s) while holding this weapon type
		Defense,          // defense, always on
		LowHpDamage,      // Melee, Berserker: damage below 30% life, growing as life falls (up to 3x)
		HighHpDamage,     // Melee, Composure (Guard): damage above 75% life, growing as life rises (x1.5 at full life)
		DodgeCrit,        // Melee, Riposte (Tempo): crit chance for 4 seconds after a dodge
		DodgeDamage,      // (unused) damage for 4 seconds after a dodge
		MaxLifeHeld,      // max life while holding this weapon type
		ItemScale,        // melee weapon size
		DamageReduction,  // damage reduction, always on
		LifeRegen,        // life regen (HP/s), always on
		MaxLife,          // max life, always on
		MoveSpeed,        // move speed, always on
		LifeOnKill,       // heal this much when this weapon type kills an enemy

		// Keystones: each one belongs to a single weapon type.
		ExecuteDamage,      // Whips, Flay Alive: damage to enemies below 50% life
		MinionsOutDR,       // Whips, Ringmaster: damage reduction while a minion is out
		WhipRally,          // Whips, Rally Cry: whip hits give minions bonus damage for 3s
		CloseRangeDamage,   // Guns, Point Blank: damage to enemies within 14 tiles
		Suppress,           // Guns, Suppressing Fire: enemies you shoot deal less damage to you for 2s
		FireRateStack,      // Guns, Hair Trigger: fire rate per shot in a row, up to 5 stacks
		LongRangeDamage,    // Bows, Long Shot: damage to enemies over 30 tiles away
		NoNearbyDR,         // Bows, Keep Your Distance: damage reduction while no enemy is within 10 tiles
		FocusStack,         // Bows, Hunter's Mark: damage per hit in a row on the same enemy, up to 5
		OpenerDamage,       // Throwing, Assassinate: damage to enemies above 90% life
		HurtDamage,         // Throwing, Vengeful Toss: damage for 3s after you are hit
		MovingDamage,       // Throwing, Strike and Fade: damage while moving fast
		ManaFractionDamage, // Magic, Full Reservoir: damage scaling with how full your mana is
		HighManaDR,         // Magic, Aegis of Mind: damage reduction while above 50% mana
		CastStack,          // Magic, Chain Casting: mana cost cut per cast in a row, up to 5 stacks
		UnusedSlotDamage,   // Minions, Alpha Bond: minion damage per unused minion slot (up to 5)
		PerMinionDR,        // Minions, Protective Pack: damage reduction per active minion (up to 5)
		PerMinionDamage,    // Minions, Swarm Tactics: minion damage per active minion (up to 10)
		NearYouDamage,      // Sentries, Killzone: sentry damage to enemies within 15 tiles of you
		DecoyDR,            // Sentries, Decoy: enemies near your sentries deal less damage to you
		PlaceRush,          // Sentries, Overclock: sentry damage for 5s after placing a sentry

		// Gathering webs
		MiningSpeed,          // Mining: mining speed
		UndergroundMoveSpeed, // Mining: move speed underground
		MiningXPPct,          // Mining: more XP from mining
		UndergroundDefense,   // Mining: defense underground
		BreathMax,            // Mining: extra breath
		DoubleOre,            // Mining: chance for mined ore to drop twice
		StoneGem,             // Mining capstone: chance for mined stone to drop a gem
		SpelunkerSight,       // Mining capstone: ore and treasure glow underground, plus mining speed
		FishingPower,         // Fishing: fishing power
		BaitSave,             // Fishing: chance not to use bait
		FishingXPPct,         // Fishing: more XP from fishing and Angler quests
		RarityUp,             // Fishing: chance for a catch to roll one rarity higher
		LifeRegenRod,         // Fishing: life regen while holding a fishing rod
		DoubleCatch,          // Fishing: chance to catch double
		CrateChance,          // Fishing capstone: chance for a catch to be a crate
		SonarSight,           // Fishing capstone: see what's on the hook, plus fishing power
	}

	public readonly record struct Node(string Name, NodeEffect Effect, float PerRank, string Text);

	/// <summary>
	/// Every weapon type has a web of 16 nodes in three areas (Fury on the left, Guard in the middle, Tempo on the
	/// right), each ending in a keystone that belongs to that weapon type alone. Ordinary nodes open once any linked
	/// node above has 3 ranks. Keystones, the core and the two capstones need 3 ranks in every linked node. Only one
	/// capstone can be taken, and the point cap (ProficiencyMaxNodes) means no web can ever be filled. Every node in a
	/// web gives a different effect. Edit the numbers here, or scale them all with "Proficiency power".
	/// </summary>
	public static class ProficiencyData
	{
		public const int TypeCount = 10;
		public const int CombatTypeCount = 8;
		public const int NodesPerTree = 16;
		public const int GatheringNodes = 8;

		public static bool IsGathering(WeaponType t) => t >= WeaponType.Mining;

		public static int NodeCount(WeaponType t) => IsGathering(t) ? GatheringNodes : NodesPerTree;

		/// <summary>The smaller web used by Mining and Fishing: 8 nodes in 4 tiers, ending in two capstones (only one can be taken).</summary>
		public static readonly (int Col, int Row, int[] Parents, bool RequireAll)[] SmallLayout =
		{
			(2, 0, new int[0], false),      // 0 start
			(1, 1, new[] { 0 }, false),     // 1
			(3, 1, new[] { 0 }, false),     // 2
			(0, 2, new[] { 1 }, false),     // 3
			(2, 2, new[] { 1, 2 }, false),  // 4 reachable from either side
			(4, 2, new[] { 2 }, false),     // 5
			(1, 3, new[] { 3, 4 }, true),   // 6 capstone
			(3, 3, new[] { 4, 5 }, true),   // 7 capstone
		};

		public static (int Col, int Row, int[] Parents, bool RequireAll)[] LayoutOf(WeaponType t) => IsGathering(t) ? SmallLayout : Layout;

		public static bool IsKeystone(WeaponType t, int node) => !IsGathering(t) && IsKeystone(node);

		public static bool IsCapstone(WeaponType t, int node) => IsGathering(t) ? node is 6 or 7 : IsCapstone(node);

		/// <summary>The other capstone of the same web (only one can be taken).</summary>
		public static int OtherCapstone(WeaponType t, int node) => IsGathering(t) ? (node == 6 ? 7 : 6) : (node == 14 ? 15 : 14);

		public static int NodeUnlockRanks(WeaponType t, int node) => IsGathering(t) ? Math.Min(UnlockRanks, ProficiencyPlayer.MaxRanks) : NodeUnlockRanks(node);
		public const int Columns = 5;
		public const int Rows = 6;

		/// <summary>
		/// Where each node sits (column, row), which nodes lead to it, and whether it needs all of them (true)
		/// or any one (false). Shared by every tree.
		/// </summary>
		public static readonly (int Col, int Row, int[] Parents, bool RequireAll)[] Layout =
		{
			(2, 0, new int[0], false),        // 0  start
			(0, 1, new[] { 0 }, false),       // 1  Fury
			(2, 1, new[] { 0 }, false),       // 2  Guard
			(4, 1, new[] { 0 }, false),       // 3  Tempo
			(0, 2, new[] { 1 }, false),       // 4  Fury
			(1, 2, new[] { 1, 2 }, false),    // 5  Guard, reachable from Fury or Guard
			(3, 2, new[] { 2, 3 }, false),    // 6  Guard, reachable from Guard or Tempo
			(4, 2, new[] { 3 }, false),       // 7  Tempo
			(0, 3, new[] { 4 }, false),       // 8  Fury
			(2, 3, new[] { 5, 6 }, false),    // 9  Guard core: one link, but maxed (see NodeUnlockRanks)
			(4, 3, new[] { 7 }, false),       // 10 Tempo
			(0, 4, new[] { 8, 5 }, true),     // 11 keystone (Fury)
			(2, 4, new[] { 9 }, true),        // 12 keystone (Guard)
			(4, 4, new[] { 10, 6 }, true),    // 13 keystone (Tempo)
			(1, 5, new[] { 11, 12 }, true),   // 14 capstone
			(3, 5, new[] { 12, 13 }, true),   // 15 capstone
		};

		public static bool IsKeystone(int node) => node is 11 or 12 or 13;

		public static bool IsCapstone(int node) => node is 14 or 15;

		/// <summary>Saves from before v0.2 had 6 nodes per tree; this is where each old node now sits.</summary>
		public static readonly int[] OldNodeMap = { 1, 4, 2, 5, 3, 7 };
		public const int UnlockRanks = 3;

		/// <summary>Ranks a linked node needs before this node opens. The Guard core needs one of its two links
		/// fully ranked (Damar's rule) instead of 3 ranks in both.</summary>
		public static int NodeUnlockRanks(int node) => Math.Min(node == 9 ? 99 : UnlockRanks, ProficiencyPlayer.MaxRanks);

		// Listed in Layout order: start, then each row from left to right.
		public static readonly Node[][] Trees =
		{
			// Melee
			new Node[]
			{
				new("Melee Training", NodeEffect.HitDamagePct, 0.01f, "+{0:P0} melee damage"),
				new("Whetstone", NodeEffect.FlatDamage, 1f, "+{0} melee damage"),
				new("Parry Stance", NodeEffect.HeldDR, 0.005f, "+{0:P1} damage reduction while holding a melee weapon"),
				new("Rapid Strikes", NodeEffect.UseSpeed, 0.01f, "+{0:P0} melee speed"),
				new("Crushing Blows", NodeEffect.ArmorPen, 1f, "+{0} armor penetration with melee"),
				new("Iron Skin", NodeEffect.HeldDefense, 1f, "+{0} defense while holding a melee weapon"),
				new("Second Wind", NodeEffect.LifeRegenHeld, 0.5f, "+{0:0.#} HP/s life regen while holding a melee weapon"),
				new("Killer Instinct", NodeEffect.Crit, 1f, "+{0}% melee crit chance"),
				new("Staggering Swings", NodeEffect.Knockback, 0.04f, "+{0:P0} melee knockback"),
				new("Stout Heart", NodeEffect.MaxLifeHeld, 5f, "+{0} max life while holding a melee weapon"),
				new("Footwork", NodeEffect.MoveSpeedHeld, 0.02f, "+{0:P0} move speed while holding a melee weapon"),
				new("Berserker", NodeEffect.LowHpDamage, 0.02f, "+{0:P0} melee damage below 30% life, up to 3x near death"),
				new("Composure", NodeEffect.HighHpDamage, 0.015f, "up to +{0:P1} melee damage above 75% life, x1.5 at full life"),
				new("Riposte", NodeEffect.DodgeCrit, 4f, "+{0}% melee crit chance for 4s after a dodge"),
				new("Executioner", NodeEffect.CritDamage, 0.06f, "+{0:P0} melee crit damage"),
				new("Extended Reach", NodeEffect.ItemScale, 0.06f, "+{0:P0} melee weapon size"),
			},
			// Whips
			new Node[]
			{
				new("Whip Training", NodeEffect.HitDamagePct, 0.01f, "+{0:P0} whip damage"),
				new("Spiked Cord", NodeEffect.FlatDamage, 1f, "+{0} whip damage"),
				new("Coiled Guard", NodeEffect.HeldDR, 0.005f, "+{0:P1} damage reduction while holding a whip"),
				new("Crack", NodeEffect.UseSpeed, 0.015f, "+{0:P1} whip speed"),
				new("Flesh Ripper", NodeEffect.ArmorPen, 1f, "+{0} armor penetration with whips"),
				new("Tough Hide", NodeEffect.HeldDefense, 1f, "+{0} defense while holding a whip"),
				new("Handler", NodeEffect.SummonDamage, 0.01f, "+{0:P0} summon damage"),
				new("Cruel Tip", NodeEffect.Crit, 1f, "+{0}% whip crit chance"),
				new("Knockdown", NodeEffect.Knockback, 0.05f, "+{0:P0} whip knockback"),
				new("Taskmaster", NodeEffect.MinionSlots, 0.2f, "+{0:0.#} minion slots (whole slots only)"),
				new("Whirling Step", NodeEffect.MoveSpeedHeld, 0.02f, "+{0:P0} move speed while holding a whip"),
				new("Flay Alive", NodeEffect.ExecuteDamage, 0.03f, "+{0:P0} whip damage to enemies below 50% life"),
				new("Ringmaster", NodeEffect.MinionsOutDR, 0.01f, "+{0:P0} damage reduction while you have a minion out and hold a summon weapon or whip"),
				new("Rally Cry", NodeEffect.WhipRally, 0.03f, "whip hits give your minions +{0:P0} damage for 3s"),
				new("Barbs", NodeEffect.CritDamage, 0.06f, "+{0:P0} whip crit damage"),
				new("Far Lash", NodeEffect.WhipRange, 0.06f, "+{0:P0} whip range"),
			},
			// Guns
			new Node[]
			{
				new("Gun Training", NodeEffect.HitDamagePct, 0.01f, "+{0:P0} gun damage"),
				new("Hot Loads", NodeEffect.FlatDamage, 1f, "+{0} damage per bullet"),
				new("Ammo Discipline", NodeEffect.AmmoSave, 0.02f, "{0:P0} chance not to use ammo with guns"),
				new("Quickdraw", NodeEffect.UseSpeed, 0.01f, "+{0:P0} gun fire rate"),
				new("AP Rounds", NodeEffect.ArmorPen, 1f, "+{0} armor penetration with guns"),
				new("Ballistic Plate", NodeEffect.HeldDefense, 1f, "+{0} defense while holding a gun"),
				new("Field Dressing", NodeEffect.LifeRegenHeld, 0.5f, "+{0:0.#} HP/s life regen while holding a gun"),
				new("Marksman", NodeEffect.Crit, 1f, "+{0}% gun crit chance"),
				new("Stopping Power", NodeEffect.Knockback, 0.05f, "+{0:P0} gun knockback"),
				new("Bulletproof Vest", NodeEffect.HeldDR, 0.005f, "+{0:P1} damage reduction while holding a gun"),
				new("Run and Gun", NodeEffect.MoveSpeedHeld, 0.02f, "+{0:P0} move speed while holding a gun"),
				new("Point Blank", NodeEffect.CloseRangeDamage, 0.03f, "+{0:P0} gun damage to enemies within 14 tiles"),
				new("Suppressing Fire", NodeEffect.Suppress, 0.027f, "enemies you shoot deal {0:P1} less damage to you for 2s (max 8%)"),
				new("Hair Trigger", NodeEffect.FireRateStack, 0.006f, "each shot in a row adds +{0:P1} fire rate, up to 5 stacks (max +7%)"),
				new("Hollow Points", NodeEffect.CritDamage, 0.06f, "+{0:P0} gun crit damage"),
				new("Muzzle Velocity", NodeEffect.Velocity, 0.06f, "+{0:P0} bullet speed"),
			},
			// Bows
			new Node[]
			{
				new("Archery Training", NodeEffect.HitDamagePct, 0.01f, "+{0:P0} bow damage"),
				new("Broadheads", NodeEffect.FlatDamage, 1f, "+{0} damage per arrow"),
				new("Arrow Recovery", NodeEffect.AmmoSave, 0.02f, "{0:P0} chance not to use arrows"),
				new("Draw Speed", NodeEffect.UseSpeed, 0.01f, "+{0:P0} bow fire rate"),
				new("Bodkin Arrows", NodeEffect.ArmorPen, 1f, "+{0} armor penetration with bows"),
				new("Leather Bracer", NodeEffect.HeldDefense, 1f, "+{0} defense while holding a bow"),
				new("Campfire Calm", NodeEffect.LifeRegenHeld, 0.5f, "+{0:0.#} HP/s life regen while holding a bow"),
				new("Eagle Eye", NodeEffect.Crit, 1f, "+{0}% bow crit chance"),
				new("Bowstring Snap", NodeEffect.Knockback, 0.05f, "+{0:P0} bow knockback"),
				new("Ranger's Cloak", NodeEffect.HeldDR, 0.005f, "+{0:P1} damage reduction while holding a bow"),
				new("Skirmisher", NodeEffect.MoveSpeedHeld, 0.02f, "+{0:P0} move speed while holding a bow"),
				new("Long Shot", NodeEffect.LongRangeDamage, 0.03f, "+{0:P0} bow damage to enemies over 30 tiles away"),
				new("Keep Your Distance", NodeEffect.NoNearbyDR, 0.02f, "+{0:P0} damage reduction while no enemy is within 10 tiles"),
				new("Hunter's Mark", NodeEffect.FocusStack, 0.006f, "+{0:P1} bow damage per hit in a row on the same enemy, up to 5 (max +4%)"),
				new("Heartseeker", NodeEffect.CritDamage, 0.06f, "+{0:P0} bow crit damage"),
				new("Taut String", NodeEffect.Velocity, 0.06f, "+{0:P0} arrow speed"),
			},
			// Throwing
			new Node[]
			{
				new("Throwing Training", NodeEffect.HitDamagePct, 0.01f, "+{0:P0} throwing damage"),
				new("Weighted", NodeEffect.FlatDamage, 1f, "+{0} throwing damage"),
				new("Retrieval", NodeEffect.ConsumeSave, 0.03f, "{0:P0} chance not to use up a thrown weapon"),
				new("Flick of the Wrist", NodeEffect.UseSpeed, 0.01f, "+{0:P0} throwing speed"),
				new("Hardened Steel", NodeEffect.ArmorPen, 1f, "+{0} armor penetration with thrown weapons"),
				new("Padded Jerkin", NodeEffect.HeldDefense, 1f, "+{0} defense while holding a thrown weapon"),
				new("Catch Breath", NodeEffect.LifeRegenHeld, 0.5f, "+{0:0.#} HP/s life regen while holding a thrown weapon"),
				new("Deadeye", NodeEffect.Crit, 1f, "+{0}% throwing crit chance"),
				new("Heavy Hand", NodeEffect.Knockback, 0.05f, "+{0:P0} throwing knockback"),
				new("Braced", NodeEffect.HeldDR, 0.005f, "+{0:P1} damage reduction while holding a thrown weapon"),
				new("Light Feet", NodeEffect.MoveSpeedHeld, 0.02f, "+{0:P0} move speed while holding a thrown weapon"),
				new("Assassinate", NodeEffect.OpenerDamage, 0.05f, "+{0:P0} throwing damage to enemies above 90% life"),
				new("Vengeful Toss", NodeEffect.HurtDamage, 0.04f, "+{0:P0} throwing damage for 3s after you are hit"),
				new("Strike and Fade", NodeEffect.MovingDamage, 0.02f, "+{0:P0} throwing damage while moving fast"),
				new("Vital Spots", NodeEffect.CritDamage, 0.06f, "+{0:P0} throwing crit damage"),
				new("Momentum", NodeEffect.Velocity, 0.06f, "+{0:P0} flight speed of thrown weapons"),
			},
			// Magic
			new Node[]
			{
				new("Spell Training", NodeEffect.HitDamagePct, 0.01f, "+{0:P0} magic damage"),
				new("Potency", NodeEffect.FlatDamage, 1f, "+{0} magic damage"),
				new("Efficiency", NodeEffect.ManaCostHeld, 0.01f, "-{0:P0} mana cost while holding a magic weapon"),
				new("Quick Incantation", NodeEffect.UseSpeed, 0.01f, "+{0:P0} casting speed"),
				new("Piercing Hex", NodeEffect.ArmorPen, 1f, "+{0} armor penetration with magic"),
				new("Tranquility", NodeEffect.ManaRegen, 2f, "+{0} mana regeneration"),
				new("Mana Shield", NodeEffect.HeldDR, 0.005f, "+{0:P1} damage reduction while holding a magic weapon"),
				new("Pinpoint", NodeEffect.Crit, 1f, "+{0}% magic crit chance"),
				new("Overload", NodeEffect.CritDamage, 0.03f, "+{0:P0} magic crit damage"),
				new("Meditation", NodeEffect.LifeRegenHeld, 0.5f, "+{0:0.#} HP/s life regen while holding a magic weapon"),
				new("Fleet Caster", NodeEffect.MoveSpeedHeld, 0.02f, "+{0:P0} move speed while holding a magic weapon"),
				new("Full Reservoir", NodeEffect.ManaFractionDamage, 0.03f, "up to +{0:P0} magic damage, scaling with how full your mana is"),
				new("Aegis of Mind", NodeEffect.HighManaDR, 0.015f, "+{0:P1} damage reduction while above 50% mana"),
				new("Chain Casting", NodeEffect.CastStack, 0.006f, "each cast in a row cuts mana cost by {0:P0}, up to 5 stacks"),
				new("Wellspring", NodeEffect.MaxMana, 6f, "+{0} max mana"),
				new("Spellweave Robes", NodeEffect.HeldDefense, 2f, "+{0} defense while holding a magic weapon"),
			},
			// Minions
			new Node[]
			{
				new("Minion Training", NodeEffect.HitDamagePct, 0.01f, "+{0:P0} minion damage"),
				new("Sharp Fangs", NodeEffect.FlatDamage, 1f, "+{0} minion damage"),
				new("Guardian Familiar", NodeEffect.Defense, 1f, "+{0} defense"),
				new("Nimble Stride", NodeEffect.MoveSpeed, 0.02f, "+{0:P0} move speed"),
				new("Rending Bites", NodeEffect.ArmorPen, 1f, "+{0} armor penetration for minions"),
				new("Huddle", NodeEffect.DamageReduction, 0.005f, "+{0:P1} damage reduction"),
				new("Soothing Presence", NodeEffect.LifeRegen, 0.5f, "+{0:0.#} HP/s life regen"),
				new("Deep Reserves", NodeEffect.MaxMana, 3f, "+{0} max mana"),
				new("Pounce", NodeEffect.SummonKnockback, 0.03f, "+{0:P0} summon knockback"),
				new("Legion", NodeEffect.MinionSlots, 0.2f, "+{0:0.#} minion slots (whole slots only)"),
				new("Soul Feast", NodeEffect.LifeOnKill, 1f, "heal {0} life when a minion kills an enemy"),
				new("Alpha Bond", NodeEffect.UnusedSlotDamage, 0.02f, "+{0:P0} minion damage per unused minion slot (up to 5)"),
				new("Protective Pack", NodeEffect.PerMinionDR, 0.002f, "+{0:P1} damage reduction per active minion (up to 5) while holding a summon weapon or whip"),
				new("Swarm Tactics", NodeEffect.PerMinionDamage, 0.006f, "+{0:P1} minion damage per active minion (up to 10)"),
				new("Overseer", NodeEffect.SummonDamage, 0.02f, "+{0:P0} summon damage"),
				new("Kindred Life", NodeEffect.MaxLife, 10f, "+{0} max life"),
			},
			// Sentries
			new Node[]
			{
				new("Sentry Training", NodeEffect.HitDamagePct, 0.01f, "+{0:P0} sentry damage"),
				new("Bigger Payload", NodeEffect.FlatDamage, 1f, "+{0} sentry damage"),
				new("Bulwark", NodeEffect.DefensePerSentry, 0.4f, "+{0:0.#} defense per active sentry (up to 3) while holding a summon weapon or whip"),
				new("Mobile Engineer", NodeEffect.MoveSpeed, 0.02f, "+{0:P0} move speed"),
				new("Armor Breaker", NodeEffect.ArmorPen, 1f, "+{0} armor penetration for sentries"),
				new("Entrenched", NodeEffect.DRPerSentry, 0.004f, "+{0:P1} damage reduction per active sentry (up to 3) while holding a summon weapon or whip"),
				new("Repair Kit", NodeEffect.LifeRegen, 0.5f, "+{0:0.#} HP/s life regen"),
				new("Spare Battery", NodeEffect.MaxMana, 3f, "+{0} max mana"),
				new("Impact Charges", NodeEffect.SummonKnockback, 0.03f, "+{0:P0} summon knockback"),
				new("Architect", NodeEffect.SentrySlots, 0.2f, "+{0:0.#} sentry slots (whole slots only)"),
				new("Scrap Salvage", NodeEffect.LifeOnKill, 1f, "heal {0} life when a sentry kills an enemy"),
				new("Killzone", NodeEffect.NearYouDamage, 0.03f, "+{0:P0} sentry damage to enemies within 15 tiles of you"),
				new("Decoy", NodeEffect.DecoyDR, 0.03f, "enemies near your sentries deal {0:P0} less damage to you"),
				new("Overclock", NodeEffect.PlaceRush, 0.04f, "+{0:P0} sentry damage for 5s after you place a sentry"),
				new("Reinforced Frame", NodeEffect.MaxLife, 10f, "+{0} max life"),
				new("Armored Casing", NodeEffect.Defense, 2f, "+{0} defense"),
			},
			// Mining (smaller gathering web)
			new Node[]
			{
				new("Miner's Grip", NodeEffect.MiningSpeed, 0.02f, "+{0:P0} mining speed"),
				new("Tunnel Runner", NodeEffect.UndergroundMoveSpeed, 0.02f, "+{0:P0} move speed underground"),
				new("Rock Study", NodeEffect.MiningXPPct, 0.03f, "+{0:P0} XP from mining"),
				new("Stone Skin", NodeEffect.UndergroundDefense, 1f, "+{0} defense underground"),
				new("Hardy Lungs", NodeEffect.BreathMax, 10f, "+{0} breath"),
				new("Rich Vein", NodeEffect.DoubleOre, 0.02f, "{0:P0} chance for mined ore to drop an extra ore"),
				new("Glittering Stone", NodeEffect.StoneGem, 0.004f, "{0:P1} chance for mined stone to drop a random gem"),
				new("Deep Vision", NodeEffect.SpelunkerSight, 0.02f, "ore and treasure glow underground; +{0:P0} mining speed"),
			},
			// Fishing (smaller gathering web)
			new Node[]
			{
				new("Steady Line", NodeEffect.FishingPower, 2f, "+{0} fishing power"),
				new("Bait Saver", NodeEffect.BaitSave, 0.05f, "{0:P0} chance not to use bait"),
				new("Logbook", NodeEffect.FishingXPPct, 0.05f, "+{0:P0} XP from fishing and Angler quests"),
				new("Lucky Lure", NodeEffect.RarityUp, 0.02f, "{0:P0} chance for a catch to roll one rarity higher"),
				new("Calm Waters", NodeEffect.LifeRegenRod, 0.4f, "+{0:0.#} HP/s life regen while holding a fishing rod"),
				new("Twin Hook", NodeEffect.DoubleCatch, 0.02f, "{0:P0} chance to catch double (not quest fish)"),
				new("Treasure Diver", NodeEffect.CrateChance, 0.03f, "+{0:P0} chance to fish up a crate"),
				new("Sonar Sense", NodeEffect.SonarSight, 2f, "see what's on the hook; +{0} fishing power"),
			},
		};

		public static string Name(WeaponType t) => t.ToString();

		/// <summary>Which proficiency an item trains, or null if it isn't a weapon.</summary>
		public static WeaponType? Classify(Item item)
		{
			if (item == null || item.IsAir || item.damage <= 0 || item.accessory || item.ammo != AmmoID.None)
				return null;
			if (item.shoot > ProjectileID.None && ProjectileID.Sets.IsAWhip[item.shoot])
				return WeaponType.Whips;
			if (item.sentry)
				return WeaponType.Sentries;
			if (item.DamageType.CountsAsClass(DamageClass.Summon))
				return WeaponType.Minions;
			if (LevelPlayer.IsThrown(item))
				return WeaponType.Throwing;
			if (item.DamageType.CountsAsClass(DamageClass.Magic))
				return WeaponType.Magic;
			if (item.DamageType.CountsAsClass(DamageClass.Ranged))
				return item.useAmmo == AmmoID.Arrow || item.useAmmo == AmmoID.Stake ? WeaponType.Bows : WeaponType.Guns;
			if (item.DamageType.CountsAsClass(DamageClass.Melee))
				return WeaponType.Melee;
			return null;
		}

		/// <summary>XP to go from this proficiency level to the next.</summary>
		public static long XPToNext(int level) => (long)(100 * System.Math.Pow(level + 1, 1.5));

		/// <summary>Mining and Fishing level on a gentler curve (they earn XP per block and per catch).</summary>
		public static long XPToNext(WeaponType t, int level) => IsGathering(t) ? (long)(40 * System.Math.Pow(level + 1, 1.3)) : XPToNext(level);
	}
}
