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

		/// <summary>Boss level from the config table, or null if this NPC isn't a known boss.</summary>
		public static int? BossLevel(NPC npc)
		{
			var b = LevelingConfig.Instance.Bosses;
			switch (npc.type)
			{
				case NPCID.KingSlime: return b.KingSlime;
				case NPCID.EyeofCthulhu: return b.EyeOfCthulhu;
				case NPCID.EaterofWorldsHead:
				case NPCID.EaterofWorldsBody:
				case NPCID.EaterofWorldsTail: return b.EaterOfWorlds;
				case NPCID.BrainofCthulhu:
				case NPCID.Creeper: return b.BrainOfCthulhu;
				case NPCID.QueenBee: return b.QueenBee;
				case NPCID.Deerclops: return b.Deerclops;
				case NPCID.SkeletronHead:
				case NPCID.SkeletronHand: return b.Skeletron;
				case NPCID.WallofFlesh:
				case NPCID.WallofFleshEye: return b.WallOfFlesh;
				case NPCID.QueenSlimeBoss: return b.QueenSlime;
				case NPCID.TheDestroyer:
				case NPCID.TheDestroyerBody:
				case NPCID.TheDestroyerTail:
				case NPCID.Probe: return b.TheDestroyer;
				case NPCID.Retinazer:
				case NPCID.Spazmatism: return b.TheTwins;
				case NPCID.SkeletronPrime:
				case NPCID.PrimeCannon:
				case NPCID.PrimeSaw:
				case NPCID.PrimeVice:
				case NPCID.PrimeLaser: return b.SkeletronPrime;
				case NPCID.Plantera:
				case NPCID.PlanterasTentacle: return b.Plantera;
				case NPCID.Golem:
				case NPCID.GolemHead:
				case NPCID.GolemHeadFree:
				case NPCID.GolemFistLeft:
				case NPCID.GolemFistRight: return b.Golem;
				case NPCID.DukeFishron: return b.DukeFishron;
				case NPCID.HallowBoss: return b.EmpressOfLight;
				case NPCID.CultistBoss:
				case NPCID.CultistBossClone: return b.LunaticCultist;
				case NPCID.MoonLordCore:
				case NPCID.MoonLordHand:
				case NPCID.MoonLordHead:
				case NPCID.MoonLordFreeEye: return b.MoonLord;
			}

			if (npc.boss)
			{
				// Modded or unlisted boss: as strong as the current level cap allows.
				return Progression.LevelCap(Progression.CurrentTier) + b.OtherBossLevelBonus;
			}
			return null;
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
