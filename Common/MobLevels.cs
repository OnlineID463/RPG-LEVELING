using System;
using System.Collections.Generic;
using RPGLeveling.Common.Configs;
using Terraria;
using Terraria.ID;

namespace RPGLeveling.Common
{
	/// <summary>Works out what level an enemy should be, from the biome it spawned in or its boss table entry.</summary>
	public static class MobLevels
	{
		public enum Biome
		{
			Forest, Desert, Snow, Ocean, Sky, Underground, Caverns, Mushroom,
			Corruption, Crimson, Hallow, Jungle, UndergroundJungle, Dungeon, Underworld, Temple, LunarPillars,
		}

		public static Biome DetectBiome(Player p)
		{
			if (p.ZoneTowerSolar || p.ZoneTowerVortex || p.ZoneTowerNebula || p.ZoneTowerStardust) return Biome.LunarPillars;
			if (p.ZoneLihzhardTemple) return Biome.Temple;
			if (p.ZoneDungeon) return Biome.Dungeon;
			if (p.ZoneUnderworldHeight) return Biome.Underworld;
			if (p.ZoneCorrupt) return Biome.Corruption;
			if (p.ZoneCrimson) return Biome.Crimson;
			if (p.ZoneHallow) return Biome.Hallow;
			if (p.ZoneJungle) return p.ZoneRockLayerHeight || p.ZoneDirtLayerHeight ? Biome.UndergroundJungle : Biome.Jungle;
			if (p.ZoneGlowshroom) return Biome.Mushroom;
			if (p.ZoneSkyHeight) return Biome.Sky;
			if (p.ZoneSnow) return Biome.Snow;
			if (p.ZoneDesert || p.ZoneUndergroundDesert) return Biome.Desert;
			if (p.ZoneBeach) return Biome.Ocean;
			if (p.ZoneRockLayerHeight) return Biome.Caverns;
			if (p.ZoneDirtLayerHeight) return Biome.Underground;
			return Biome.Forest;
		}

		/// <summary>Level range for enemies in this biome. Before Hardmode, Hallow uses Corruption, the Temple uses
		/// the Underground Jungle and the Pillars use the Underworld.</summary>
		public static (int Min, int Max) BiomeRange(Biome biome)
		{
			var cfg = LevelingConfig.Instance;
			if (Main.hardMode)
				return Fix(cfg.HardmodeBiomes.Range(biome));
			Biome b = biome switch
			{
				Biome.Hallow => Biome.Corruption,
				Biome.Temple => Biome.UndergroundJungle,
				Biome.LunarPillars => Biome.Underworld,
				_ => biome,
			};
			return Fix(cfg.PreHardmodeBiomes.Range(b));
		}

		private static (int, int) Fix((int Min, int Max) r) => (Math.Min(r.Min, r.Max), Math.Max(r.Min, r.Max));

		/// <summary>Night on the surface or in the sky: enemies there are tougher than by day (config: Night extra levels).</summary>
		public static bool IsNight(Player p) => !Main.dayTime && (p.ZoneOverworldHeight || p.ZoneSkyHeight);

		/// <summary>The biome's range where this player stands, with the night bonus when it applies.</summary>
		public static (int Min, int Max) RangeFor(Player p, Biome biome)
		{
			var (min, max) = BiomeRange(biome);
			if (IsNight(p))
			{
				int extra = LevelingConfig.Instance.NightExtraLevels;
				min += extra;
				max += extra;
				// Damar (18 Dec): a Blood Moon raises the top of the night range further (config: Blood Moon extra max levels).
				if (Main.bloodMoon)
					max += LevelingConfig.Instance.BloodMoonExtraMaxLevels;
			}
			return (min, max);
		}

		/// <summary>Lowest level of the biome's range (used where one number is needed).</summary>
		public static int BiomeLevel(Biome biome) => BiomeRange(biome).Min;

		/// <summary>Level for a regular enemy that spawned at this spot: the biome level of the nearest player plus a little spread.</summary>
		public static int LevelForPosition(NPC npc)
		{
			Player nearest = null;
			float best = 4000f * 4000f;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player p = Main.player[i];
				if (!p.active || p.dead)
					continue;
				float d = p.DistanceSQ(npc.Center);
				if (d < best)
				{
					best = d;
					nearest = p;
				}
			}

			Biome biome = nearest != null ? DetectBiome(nearest) : Biome.Forest;
			var (min, max) = nearest != null ? RangeFor(nearest, biome) : BiomeRange(biome);
			return Main.rand.Next(min, max + 1); // any level in the biome's range
		}

		/// <summary>The boss tables' field name for this NPC type (boss and its parts), or null if it isn't a listed boss.</summary>
		public static string BossKey(int type) => type switch
		{
			NPCID.KingSlime => "KingSlime",
			NPCID.EyeofCthulhu => "EyeOfCthulhu",
			NPCID.EaterofWorldsHead or NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail => "EaterOfWorlds",
			NPCID.BrainofCthulhu or NPCID.Creeper => "BrainOfCthulhu",
			NPCID.QueenBee => "QueenBee",
			NPCID.Deerclops => "Deerclops",
			NPCID.SkeletronHead or NPCID.SkeletronHand => "Skeletron",
			NPCID.WallofFlesh or NPCID.WallofFleshEye => "WallOfFlesh",
			NPCID.QueenSlimeBoss => "QueenSlime",
			NPCID.TheDestroyer or NPCID.TheDestroyerBody or NPCID.TheDestroyerTail or NPCID.Probe => "TheDestroyer",
			NPCID.Retinazer or NPCID.Spazmatism => "TheTwins",
			NPCID.SkeletronPrime or NPCID.PrimeCannon or NPCID.PrimeSaw or NPCID.PrimeVice or NPCID.PrimeLaser => "SkeletronPrime",
			NPCID.Plantera or NPCID.PlanterasTentacle => "Plantera",
			NPCID.Golem or NPCID.GolemHead or NPCID.GolemHeadFree or NPCID.GolemFistLeft or NPCID.GolemFistRight => "Golem",
			NPCID.DukeFishron => "DukeFishron",
			NPCID.HallowBoss => "EmpressOfLight",
			NPCID.CultistBoss or NPCID.CultistBossClone => "LunaticCultist",
			NPCID.MoonLordCore or NPCID.MoonLordHand or NPCID.MoonLordHead or NPCID.MoonLordFreeEye => "MoonLord",
			_ => null,
		};

		private static int Field(object table, string key) => (int)table.GetType().GetField(key).GetValue(table);

		/// <summary>Boss level from the config table, or null if this NPC isn't a known boss.</summary>
		public static int? BossLevel(NPC npc)
		{
			var cfg = LevelingConfig.Instance;
			string key = BossKey(npc.type);
			if (key == null)
			{
				// Modded or unlisted boss: as strong as the current level cap allows.
				return npc.boss ? Progression.LevelCap(Progression.CurrentTier) + cfg.Bosses.OtherBossLevelBonus : null;
			}
			// Always the boss's own level, even when fought early: an underlevelled player gets the underlevel
			// penalties (Damar, 19 Dec).
			return Field(cfg.Bosses, key);
		}

		/// <summary>
		/// A listed boss's multiplier from one of the boss tables, which hold it at the boss's own level. A boss part
		/// given a lower level by the config (or a mismatch between tables) gets that share of the bonus.
		/// </summary>
		private static float BossFactor(object table, string key, int level)
		{
			float m = Field(table, key) / 100f;
			int own = Math.Max(1, Field(LevelingConfig.Instance.Bosses, key));
			return 1f + (m - 1f) * Math.Clamp(level / (float)own, 0f, 1f);
		}

		/// <summary>Moon Lord's value in a boss table over this boss's own (at least 1): how much an Arch Tempered
		/// boss is scaled up to match Moon Lord strength.</summary>
		public static float ArchScale(object table, int type)
		{
			string key = BossKey(type);
			if (key == null)
				return 1f;
			return Math.Max(1f, Field(table, "MoonLord") / (float)Math.Max(1, Field(table, key)));
		}

		// Damar (24 Dec): a maxed character one-shot Tempered bosses and took 1 damage from them, because the boss tables
		// only scale a boss against its own tier. Tempered and Arch Tempered bosses are now lifted to a stronger boss's
		// vanilla strength first. Rough vanilla Classic numbers: total life of every part, and how hard its attacks hit
		// (Moon Lord uses his Deathray, 150: matched to his touch, 80, a maxed player could stand still through a
		// Tempered Eye, Damar 24 Dec).
		private static readonly Dictionary<string, (int life, int hit)> Vanilla = new()
		{
			["KingSlime"] = (2000, 40), ["EyeOfCthulhu"] = (2800, 23), ["EaterOfWorlds"] = (10000, 22),
			["BrainOfCthulhu"] = (3000, 30), ["QueenBee"] = (3400, 30), ["Deerclops"] = (7000, 40),
			["Skeletron"] = (5600, 32), ["WallOfFlesh"] = (8000, 50), ["QueenSlime"] = (18000, 60),
			["TheDestroyer"] = (80000, 70), ["TheTwins"] = (43000, 50), ["SkeletronPrime"] = (58000, 50),
			["Plantera"] = (30000, 60), ["Golem"] = (73000, 72), ["DukeFishron"] = (50000, 100),
			["EmpressOfLight"] = (70000, 80), ["LunaticCultist"] = (32000, 50), ["MoonLord"] = (145000, 150),
		};

		private static readonly (Func<bool> beaten, string key)[] Beaten =
		{
			(() => NPC.downedSlimeKing, "KingSlime"), (() => NPC.downedBoss1, "EyeOfCthulhu"),
			(() => NPC.downedBoss2, "EaterOfWorlds"), (() => NPC.downedQueenBee, "QueenBee"),
			(() => NPC.downedDeerclops, "Deerclops"), (() => NPC.downedBoss3, "Skeletron"),
			(() => Main.hardMode, "WallOfFlesh"), (() => NPC.downedQueenSlime, "QueenSlime"),
			(() => NPC.downedMechBoss1, "TheDestroyer"), (() => NPC.downedMechBoss2, "TheTwins"),
			(() => NPC.downedMechBoss3, "SkeletronPrime"), (() => NPC.downedPlantBoss, "Plantera"),
			(() => NPC.downedGolemBoss, "Golem"), (() => NPC.downedFishron, "DukeFishron"),
			(() => NPC.downedEmpressOfLight, "EmpressOfLight"), (() => NPC.downedAncientCultist, "LunaticCultist"),
			(() => NPC.downedMoonlord, "MoonLord"),
		};

		/// <summary>
		/// How much a Tempered (strongest boss beaten in this world) or Arch Tempered (Moon Lord) boss is lifted: up to
		/// the reference boss's vanilla life or hit, times the reference's table value over its own. Never below 1.
		/// </summary>
		public static float Lift(NPC npc, bool arch, bool health)
		{
			string own = BossKey(npc.type);
			if (own == null)
				return 1f;
			var cfg = LevelingConfig.Instance;
			object table = health ? cfg.BossHealthByBoss : cfg.BossDamage;
			float best = 1f;
			foreach (var (beaten, key) in Beaten)
			{
				if (!arch && !beaten() || arch && key != "MoonLord")
					continue;
				float vanilla = health ? Vanilla[key].life / (float)Vanilla[own].life : Vanilla[key].hit / (float)Vanilla[own].hit;
				float tables = Field(table, key) / (float)Math.Max(1, Field(table, own));
				best = Math.Max(best, Math.Max(1f, vanilla) * Math.Max(1f, tables));
			}
			return best;
		}

		/// <summary>The level of the strongest boss beaten in this world (its own table level), or 0.</summary>
		public static int StrongestBeatenLevel()
		{
			int best = 0;
			foreach (var (beaten, key) in Beaten)
				if (beaten())
					best = Math.Max(best, TableLevel(key));
			return best;
		}

		/// <summary>A listed boss's level from the boss level table.</summary>
		public static int TableLevel(string key) => Field(LevelingConfig.Instance.Bosses, key);

		public static float HealthFor(NPC npc, int level)
		{
			string key = BossKey(npc.type);
			return key != null ? BossFactor(LevelingConfig.Instance.BossHealthByBoss, key, level)
				: HealthMultiplier(level, global::RPGLeveling.Common.NPCs.LevelGlobalNPC.IsBossLike(npc));
		}

		public static float DamageFor(NPC npc, int level)
		{
			string key = BossKey(npc.type);
			return key != null ? BossFactor(LevelingConfig.Instance.BossDamage, key, level)
				: DamageMultiplier(level, global::RPGLeveling.Common.NPCs.LevelGlobalNPC.IsBossLike(npc));
		}

		/// <summary>Defense multiplier: listed bosses only, other enemies keep their own defense.</summary>
		public static float DefenseFor(NPC npc, int level)
		{
			string key = BossKey(npc.type);
			return key != null && level > 0 ? BossFactor(LevelingConfig.Instance.BossDefense, key, level) : 1f;
		}

		public static readonly HashSet<int> BossPartTypes = new()
		{
			NPCID.EaterofWorldsHead, NPCID.EaterofWorldsBody, NPCID.EaterofWorldsTail, NPCID.Creeper,
			NPCID.SkeletronHand, NPCID.WallofFleshEye, NPCID.TheDestroyerBody, NPCID.TheDestroyerTail, NPCID.Probe,
			NPCID.PrimeCannon, NPCID.PrimeSaw, NPCID.PrimeVice, NPCID.PrimeLaser, NPCID.PlanterasTentacle,
			NPCID.GolemHead, NPCID.GolemHeadFree, NPCID.GolemFistLeft, NPCID.GolemFistRight,
			NPCID.CultistBossClone, NPCID.MoonLordHand, NPCID.MoonLordHead, NPCID.MoonLordFreeEye,
		};

		/// <summary>XP for killing an ordinary enemy of this level (before its toughness bonus). Grows slower than
		/// the XP needed per level, so each level takes more kills than the one before.</summary>
		public static double KillXP(int level) => 8.0 * Math.Pow(1.0 + Math.Max(1, level) * 0.15, 1.5);

		/// <summary>Health of a typical enemy at this level, used to judge how tough an enemy is.</summary>
		public static double ExpectedLife(int level) => (25.0 + 12.0 * Math.Max(1, level)) * HealthMultiplier(level, false);

		public static float HealthMultiplier(int level, bool boss)
		{
			var cfg = LevelingConfig.Instance;
			// Bosses (and their parts) also get a flat buff so that socketed gear makes a real difference.
			return (1f + level * cfg.HealthPerMobLevel * (boss ? cfg.BossHealthLevelScaling : 1f)) * (boss ? 1f + cfg.BossExtraHealthPercent / 100f : 1f);
		}

		public static float DamageMultiplier(int level, bool boss)
		{
			var cfg = LevelingConfig.Instance;
			return (1f + level * cfg.DamagePerMobLevel * (boss ? cfg.BossDamageScaling : 1f)) * (boss ? 1f + cfg.BossExtraDamagePercent / 100f : 1f);
		}
	}
}
