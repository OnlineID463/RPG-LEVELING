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
			/// <summary>Add-ons' biomes are this plus their number in ModSupport.</summary>
			FirstAdded = 1000,
		}

		public static Biome DetectBiome(Player p)
		{
			if (p.ZoneTowerSolar || p.ZoneTowerVortex || p.ZoneTowerNebula || p.ZoneTowerStardust) return Biome.LunarPillars;
			if (p.ZoneLihzhardTemple) return Biome.Temple;
			if (p.ZoneDungeon) return Biome.Dungeon;
			if (NPCs.ModSupport.BiomeOf(p) is int added and >= 0) return Biome.FirstAdded + added;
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
			if (biome >= Biome.FirstAdded)
				return Fix(NPCs.ModSupport.BiomeRange(biome - Biome.FirstAdded));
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
			if (NPCs.ModSupport.Level(npc.type) is int modded)
				return modded;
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

		public static float HealthFor(NPC npc, int level)
		{
			string key = BossKey(npc.type);
			return key != null ? BossFactor(LevelingConfig.Instance.BossHealthByBoss, key, level)
				: HealthMultiplier(level, global::RPGLeveling.Common.NPCs.LevelGlobalNPC.IsBossLike(npc));
		}

		public static float DamageFor(NPC npc, int level)
		{
			string key = BossKey(npc.type);
			bool boss = global::RPGLeveling.Common.NPCs.LevelGlobalNPC.IsBossLike(npc);
			float damage = key != null ? BossFactor(LevelingConfig.Instance.BossDamage, key, level) : DamageMultiplier(level, boss);
			// An add-on can ask for less of our extra damage, for a mod that already makes bosses harder.
			if (damage > 1f && (boss || key != null))
				damage = 1f + (damage - 1f) * global::RPGLeveling.Common.NPCs.ModSupport.BossDamageShare;
			return damage;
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
