using System;
using RPGLeveling.Common.Configs;
using Terraria;

namespace RPGLeveling.Common
{
	/// <summary>
	/// Boss progression milestones. The level cap, stat caps and the highest imbue tier
	/// that can drop are all driven from here so they line up with each other.
	/// </summary>
	public static class Progression
	{
		public const int MaxTier = 10;

		// Level cap at each tier when ProgressionLevelCap is on, for MaxLevel = 80.
		// Each cap is at least the level of the next boss in the default boss table (Skeletron 24 after the evil boss;
		// it was 22, a bug Damar found on 19 Dec). Bosses fought out of order keep their own level.
		private static readonly int[] LevelCapByTier = { 10, 16, 24, 30, 40, 48, 56, 64, 72, 80, 80 };

		public static readonly string[] TierNames =
		{
			"Start",
			"Eye of Cthulhu",
			"Eater of Worlds / Brain of Cthulhu",
			"Skeletron",
			"Wall of Flesh",
			"Any mechanical boss",
			"All mechanical bosses",
			"Plantera",
			"Golem",
			"Lunatic Cultist",
			"Moon Lord",
		};

		/// <summary>Highest milestone the world has reached, 0 to 10. World flags are synced in multiplayer.</summary>
		public static int CurrentTier
		{
			get
			{
				if (NPC.downedMoonlord) return 10;
				if (NPC.downedAncientCultist) return 9;
				if (NPC.downedGolemBoss) return 8;
				if (NPC.downedPlantBoss) return 7;
				if (NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3) return 6;
				if (NPC.downedMechBossAny) return 5;
				if (Main.hardMode) return 4;
				if (NPC.downedBoss3) return 3;
				if (NPC.downedBoss2) return 2;
				if (NPC.downedBoss1) return 1;
				return 0;
			}
		}

		/// <summary>Who to beat to raise the level cap at this tier, worded to follow "beat".</summary>
		public static string NextBoss(int tier) => tier switch
		{
			0 => "the Eye of Cthulhu",
			1 => WorldGen.crimson ? "the Brain of Cthulhu" : "the Eater of Worlds",
			2 => "Skeletron",
			3 => "the Wall of Flesh",
			4 => "a mechanical boss",
			5 => "all three mechanical bosses",
			6 => "Plantera",
			7 => "Golem",
			8 => "the Lunatic Cultist",
			>= MaxTier => NPCs.ModSupport.NextCapBoss ?? "the Moon Lord",
			_ => "the Moon Lord",
		};

		/// <summary>The highest level there is: the config's, plus any an add-on brings for bosses after the Moon Lord.
		/// The caps before the Moon Lord don't move.</summary>
		public static int MaxLevel => LevelingConfig.Instance.MaxLevel + NPCs.ModSupport.ExtraLevels;

		public static int LevelCap(int tier)
		{
			var cfg = LevelingConfig.Instance;
			if (!cfg.ProgressionLevelCap)
				return MaxLevel;
			if (tier >= MaxTier)
				return cfg.MaxLevel + NPCs.ModSupport.ExtraLevelsNow;
			return Math.Clamp((int)Math.Round(LevelCapByTier[tier] * cfg.MaxLevel / 80.0), 1, cfg.MaxLevel);
		}

		/// <summary>
		/// Damar (19 Dec): caps such as damage reduction and the gem totals grow with progression too. They start at
		/// ProgressiveCapStartPercent (40%) of their full value and rise evenly to 100% at Moon Lord.
		/// </summary>
		public static float CapScale(int tier)
		{
			var cfg = LevelingConfig.Instance;
			if (cfg == null || !cfg.ProgressiveCaps)
				return 1f;
			float start = Math.Clamp(cfg.ProgressiveCapStartPercent, 10, 100) / 100f;
			return start + (1f - start) * Math.Clamp(tier, 0, MaxTier) / (float)MaxTier;
		}

		public static float CurrentCapScale => CapScale(CurrentTier);

		public static int StatCap(int tier)
		{
			var cfg = LevelingConfig.Instance;
			return cfg.StatCapBase + cfg.StatCapPerBossTier * tier;
		}

		/// <summary>
		/// Highest imbue tier unlocked by world progression (also the recipe gates):
		/// 1-3 from the start, 4 EoC or evil boss, 5 Skeletron, 6 Wall of Flesh,
		/// 7 all mechs, 8 Plantera, 9 Golem, 10 Moon Lord.
		/// </summary>
		public static int MaxImbueTier
		{
			get
			{
				if (NPC.downedMoonlord) return 10;
				if (NPC.downedGolemBoss) return 9;
				if (NPC.downedPlantBoss) return 8;
				if (NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3) return 7;
				if (Main.hardMode) return 6;
				if (NPC.downedBoss3) return 5;
				if (NPC.downedBoss1 || NPC.downedBoss2) return 4;
				return 3;
			}
		}
	}
}
