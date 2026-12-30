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
		Added,    // an add-on's own web, empty without one (Sentries before they joined Summons)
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
		OpenerDamage,       // Throwing, Assassinate: damage to enemies above 75% life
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

		// Radial webs (19 Dec 2026): more general effects, so every node in a web can differ.
		BossDamage, FinisherDamage, KillRushDamage, CrowdDamage, ArmoredDamage, LifeOnCrit, NightDamage, DayDamage,
		KillRushSpeed, HitStreakSpeed, HeldDodge, JumpHeld, AccelHeld, LowHpDR, ThornsHeld, HurtDefense, BastionDR,
		// New keystones, each in one web only.
		KillFrenzy, FlowStack, Unbreakable, WhipHeal, WhipHaste, WhipWard, SustainedFire, ShootMoveSpeed, KillDR,
		AirborneDamage, StillCrit, LowAggroHeld, AirborneCrit, MovingSpeed, KillDodge, CritChain, StillManaRegen, ManaOnKill,
		PerMinionMove, HurtMinionDamage, PerMinionRegen, FarSentryDamage, SentryMoveSpeed, NearSentryDR,
		// Gathering webs
		TileReach, NightVisionUnder, DangerSense, UndergroundDR, FishingLineSafe, LavaFishing, RodDefense, RodMoveSpeed, FishFinder,
		// Sub node: +1 to a stat (Node.Bucket holds the StatType)
		StatPoint,
	}

	/// <summary>A web node. Bucket is -1 for main nodes; for sub nodes it is the weapon bucket the bonus works with
	/// (or the StatType for a "+1 stat" sub node). In an add-on's web a main node can have a bucket too.</summary>
	public readonly record struct Node(string Name, NodeEffect Effect, float PerRank, string Text, int Bucket = -1);

	/// <summary>
	/// Every web is radial (Damar, 19 Dec 2026): a centre node and three themed branches (Fury, Tempo, Guard; Mining and
	/// Fishing name theirs differently). A weapon branch has 10 nodes, 2 keystones that belong to that weapon type alone and
	/// a capstone; only one capstone per web. Every link carries a 1-rank sub node with a tiny bonus that only works with
	/// one weapon bucket (spears, shotguns...), and two sub nodes per web give +1 to a stat. Ordinary nodes open from any
	/// linked node, keystones need both. The point cap means no web can ever be filled. Layouts and node data are in
	/// ProficiencyWebs.cs, generated by tools/webgen.py.
	/// </summary>
	public static partial class ProficiencyData
	{
		public const int TypeCount = 10;
		public const int CombatTypeCount = 8;
		public const int UnlockRanks = 3;

		public static bool IsGathering(WeaponType t) => t >= WeaponType.Mining;

		/// <summary>Weapon webs share the big radial layout (40 nodes, 72 sub nodes); Mining and Fishing the small one.</summary>
		/// Summons (the Minions slot) has the two-sided layout (Damar, 20 Dec).
		/// An add-on's web uses the two-sided layout too.
		public static WebNode[] LayoutOf(WeaponType t) => IsGathering(t) ? SmallLayout : t == WeaponType.Minions ? PairLayout
			: t == WeaponType.Added ? (InUse(t) ? PairLayout : NoLayout) : BigLayout;

		private static readonly WebNode[] NoLayout = System.Array.Empty<WebNode>();

		public static int NodeCount(WeaponType t) => LayoutOf(t).Length;

		/// <summary>Most nodes any web has (for the menu, which keeps one element per node).</summary>
		public static int MaxNodes => Math.Max(BigLayout.Length, PairLayout.Length);

		public static bool IsKeystone(WeaponType t, int node) => LayoutOf(t)[node].Kind == 1;

		public static bool IsCapstone(WeaponType t, int node) => LayoutOf(t)[node].Kind == 2;

		/// <summary>Sub nodes: 1 rank, a tiny bonus with one weapon bucket (or +1 to a stat).</summary>
		public static bool IsSub(WeaponType t, int node) => LayoutOf(t)[node].Kind == 3;

		/// <summary>A junction: the node where two links cross, reached from two main nodes and leading to two. It costs and
		/// gives what a sub node does, but is drawn as a main node so links never cross without one (Damar, 26 Dec).</summary>
		/// The dot on the link across the outer part of a weapon branch works both ways, so it has two parents that it also
		/// opens; that is a plain sub node, not a junction.
		public static bool IsJunction(WeaponType t, int node)
		{
			WebNode[] layout = LayoutOf(t);
			int[] parents = layout[node].Parents;
			return layout[node].Kind == 3 && parents.Length > 1 && System.Array.IndexOf(layout[parents[0]].Parents, node) < 0;
		}

		/// <summary>Ranks a linked node needs before it opens the next: 1 for a sub node, 3 for a main node.</summary>
		public static int ParentNeed(WeaponType t, int parent) => IsSub(t, parent) ? 1 : Math.Min(UnlockRanks, ProficiencyPlayer.MaxRanks);

		/// <summary>The main node a sub node leads from (its only parent).</summary>
		public static int SubSource(WeaponType t, int node) => LayoutOf(t)[node].Parents[0];

		public static int BucketCount(WeaponType t) => BucketNames[(int)t].Length;
		public const int MaxBuckets = 12;

		// ---------- Buckets ----------

		private static readonly System.Collections.Generic.Dictionary<int, int> bucketCache = new();

		internal static void ForgetBuckets() => bucketCache.Clear();

		/// <summary>
		/// The buckets an item belongs to, as bits (Optic Staff, Cool Whip and Dark Harvest are in two). Read from the
		/// item's own data (use style, tool power, ammo, projectile AI) plus a few named exceptions. 0 if none.
		/// </summary>
		public static int BucketMask(Item item)
		{
			if (item == null || item.IsAir)
				return 0;
			if (item.fishingPole > 0)
				return 1;
			if (bucketCache.TryGetValue(item.type, out int cached))
				return cached;
			int added = global::RPGLeveling.Common.NPCs.ModSupport.AddedWeaponMask(item.type);
			int mask = added != 0 ? added : Classify(item) is WeaponType t ? 1 << BucketOf(item, t) : 0;
			if (item.type is ItemID.OpticStaff)
				mask = 0b11; // brawler and shooter
			else if (item.type is ItemID.CoolWhip or ItemID.ScytheWhip)
				mask = 0b11; // tag and effect whip
			bucketCache[item.type] = mask; // game logic runs on one thread
			return mask;
		}

		private static int ShotAI(Item item) => item.shoot > ProjectileID.None && item.shoot < ProjectileLoader.ProjectileCount
			? ContentSamples.ProjectilesByType[item.shoot].aiStyle : -1;

		/// <summary>Bucket index inside the item's web (see BucketNames).</summary>
		public static int BucketOf(Item item, WeaponType t)
		{
			int id = item.type, ai = ShotAI(item);
			switch (t)
			{
				case WeaponType.Melee:
					// shortswords 0, broadswords 1, projectile swords 2, claws 3, spears 4, lances 5, yoyos 6, flails 7,
					// boomerangs 8, axes 9, hammers 10, special weapons 11
					if (id is ItemID.BladedGlove or ItemID.FetidBaghnakhs or ItemID.PsychoKnife) return 3;
					if (id is ItemID.JoustingLance or ItemID.HallowJoustingLance or ItemID.ShadowJoustingLance) return 5;
					if (id is ItemID.Terragrim or ItemID.FlyingKnife or ItemID.VampireKnives or ItemID.ScourgeoftheCorruptor
						or ItemID.MonkStaffT1 or ItemID.MonkStaffT3 or ItemID.DayBreak or ItemID.Zenith or ItemID.ShadowFlameKnife) return 11;
					if (id is ItemID.Arkhalis or ItemID.Umbrella or ItemID.TragicUmbrella or ItemID.ChlorophyteSaber) return 0;
					if (id is ItemID.SolarEruption or ItemID.Flairon) return 7;
					// These swing a slash effect but fire nothing of their own: broadswords.
					if (id is ItemID.LightsBane or ItemID.NightsEdge or ItemID.BladeofGrass or ItemID.Excalibur or ItemID.WaffleIron) return 1;
					if (ItemID.Sets.Yoyo[id]) return 6;
					if (ai == ProjAIStyleID.Spear || id is ItemID.MonkStaffT2) return 4;
					if (ai == ProjAIStyleID.Flail || ai == 13 /* chain knife, KO Cannon, Golem Fist */) return 7;
					if (ai == ProjAIStyleID.Boomerang) return 8;
					if (item.hammer > 0) return 10; // hammers and hamaxes
					if (item.axe > 0) return 9;
					if (item.useStyle == ItemUseStyleID.Rapier) return 0;
					if (item.useStyle == ItemUseStyleID.Swing)
						return item.shoot > ProjectileID.None && id != ItemID.DD2SquireBetsySword ? 2 : 1;
					return 11;
				case WeaponType.Whips:
					return id is ItemID.ThornWhip or ItemID.FireWhip ? 1 : 0;
				case WeaponType.Guns:
					// precision 0, shotguns 1, automatics 2, launchers 3, specialty 4
					if (item.useAmmo == AmmoID.Rocket || item.useAmmo == AmmoID.StyngerBolt || item.useAmmo == AmmoID.JackOLantern) return 3;
					if (item.useAmmo != AmmoID.Bullet || id is ItemID.PewMaticHorn) return 4;
					if (id is ItemID.Boomstick or ItemID.QuadBarrelShotgun or ItemID.Shotgun or ItemID.OnyxBlaster
						or ItemID.TacticalShotgun or ItemID.Xenopopper) return 1;
					if (id is ItemID.Minishark or ItemID.ClockworkAssaultRifle or ItemID.Gatligator or ItemID.Uzi or ItemID.Megashark
						or ItemID.ChainGun or ItemID.VortexBeater or ItemID.SDMG) return 2;
					return 0;
				case WeaponType.Bows:
					// shortbows 0, trick 1, volley 2, repeaters 3
					if (id is ItemID.CobaltRepeater or ItemID.PalladiumRepeater or ItemID.MythrilRepeater or ItemID.OrichalcumRepeater
						or ItemID.AdamantiteRepeater or ItemID.TitaniumRepeater or ItemID.HallowedRepeater or ItemID.ChlorophyteShotbow
						or ItemID.StakeLauncher) return 3;
					if (id is ItemID.BloodRainBow or ItemID.DaedalusStormbow or ItemID.Tsunami or ItemID.FairyQueenRangedItem
						or ItemID.Phantasm) return 2;
					if (id is ItemID.MoltenFury or ItemID.BeesKnees or ItemID.HellwingBow or ItemID.IceBow or ItemID.ShadowFlameBow
						or ItemID.Marrow or ItemID.PulseBow or ItemID.DD2PhoenixBow or ItemID.DD2BetsyBow) return 1;
					return 0;
				case WeaponType.Throwing:
					if (id is ItemID.Grenade or ItemID.StickyGrenade or ItemID.BouncyGrenade or ItemID.PartyGirlGrenade
						or ItemID.Beenade or ItemID.MolotovCocktail) return 2;
					if (id is ItemID.Javelin or ItemID.BoneJavelin or ItemID.Bone) return 1;
					return global::RPGLeveling.Common.NPCs.ModSupport.ThrownBranch(id); // 0 unless an add-on sorted it
				case WeaponType.Magic:
					// staves 0, tomes 1, magic guns 2, relics 3
					if (id is ItemID.SpaceGun or ItemID.BeeGun or ItemID.ZapinatorGray or ItemID.LaserRifle or ItemID.ZapinatorOrange
						or ItemID.WaspGun or ItemID.LeafBlower or ItemID.RainbowGun or ItemID.HeatRay or ItemID.BubbleGun
						or ItemID.LaserMachinegun or ItemID.ChargedBlasterCannon) return 2;
					if (id is ItemID.MagicDagger or ItemID.MedusaHead or ItemID.SpiritFlame or ItemID.ShadowFlameHexDoll
						or ItemID.ToxicFlask or ItemID.MagicalHarp or ItemID.SparkleGuitar or ItemID.FairyQueenMagicItem
						or ItemID.NebulaBlaze or ItemID.LastPrism) return 3;
					if (id is ItemID.WaterBolt or ItemID.DemonScythe or ItemID.BookofSkulls or ItemID.CursedFlames or ItemID.GoldenShower
						or ItemID.CrystalStorm or ItemID.MagnetSphere or ItemID.RazorbladeTyphoon or ItemID.BookStaff
						or ItemID.LunarFlareBook or ItemID.NebulaArcanum) return 1;
					return 0;
				case WeaponType.Minions:
					// Summons web: minion buckets 0-2, sentry buckets 3 (turrets) and 4 (traps and auras)
					if (item.sentry)
						return id is ItemID.DD2ExplosiveTrapT1Popper or ItemID.DD2ExplosiveTrapT2Popper or ItemID.DD2ExplosiveTrapT3Popper
							or ItemID.DD2LightningAuraT1Popper or ItemID.DD2LightningAuraT2Popper or ItemID.DD2LightningAuraT3Popper ? 4 : 3;
					if (id is ItemID.HornetStaff or ItemID.ImpStaff or ItemID.PygmyStaff or ItemID.XenoStaff or ItemID.TempestStaff
						or ItemID.StardustCellStaff) return 1;
					if (id is ItemID.AbigailsFlower or ItemID.StormTigerStaff or ItemID.StardustDragonStaff) return 2;
					return 0;
				case WeaponType.Mining:
					return ItemID.Sets.IsDrill[id] || id is ItemID.LaserDrill ? 1 : 0;
				default:
					return 0;
			}
		}

		/// <summary>Player-facing web name. The Minions slot holds the merged Summons web.</summary>
		public static string Name(WeaponType t) => t == WeaponType.Minions ? "Summons"
			: t == WeaponType.Throwing ? global::RPGLeveling.Common.NPCs.ModSupport.ThrowingName
			: t == WeaponType.Added ? global::RPGLeveling.Common.NPCs.ModSupport.AddedWebName : t.ToString();

		/// <summary>Webs shown and trained: all of them, except the add-on slot while no add-on has filled it.</summary>
		public static bool InUse(WeaponType t) => t != WeaponType.Added || Trees[(int)t].Length > 0;

		/// <summary>Which proficiency an item trains, or null if it isn't a weapon.</summary>
		public static WeaponType? Classify(Item item)
		{
			if (item == null || item.IsAir)
				return null;
			if (global::RPGLeveling.Common.NPCs.ModSupport.AddedWeaponMask(item.type) != 0)
				return WeaponType.Added; // first, as an add-on's tools may deal no damage
			if (item.damage <= 0 || item.accessory || item.ammo != AmmoID.None)
				return null;
			if (item.pick > 0)
				return WeaponType.Mining; // pickaxes and drills, also when they hit enemies
			if (item.shoot > ProjectileID.None && ProjectileID.Sets.IsAWhip[item.shoot])
				return WeaponType.Whips;
			if (item.sentry)
				return WeaponType.Minions; // sentries train the Summons web too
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
		// Damar (20 Dec, balancing): weapons use the gentler gathering curve, so a main weapon keeps up with the tier caps.
		public static long XPToNext(int level) => (long)(40 * System.Math.Pow(level + 1, 1.3));

		/// <summary>Damar (22 Dec): weapon webs level much slower, base x (level+1)^exponent from the config
		/// (default 160 and 1.5 since 0.2.160, plus the flat 5,000 below: about 2.3x the XP of 0.2.159). Mining and Fishing keep the gentler 40 x (level+1)^1.3.</summary>
		public static long XPToNext(WeaponType t, int level)
		{
			if (t is WeaponType.Mining or WeaponType.Fishing)
				return XPToNext(level);
			var c = Configs.LevelingConfig.Instance;
			// Damar (23 Dec): early levels were still too quick (tier 1 filled before King Slime), so every level also
			// costs a flat amount on top, which mostly slows the first tiers.
			return (long)(c.ProficiencyWeaponCostBase * System.Math.Pow(level + 1, c.ProficiencyWeaponCostExponent)) + c.ProficiencyWeaponCostFlat;
		}
	}
}
