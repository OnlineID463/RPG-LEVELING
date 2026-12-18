using System;
using System.Collections.Generic;
using RPGLeveling.Common.Configs;
using RPGLeveling.Common.NPCs;
using RPGLeveling.Common.Players;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Systems
{
	public enum GameEvent
	{
		None,
		GoblinArmy,
		FrostLegion,
		Pirates,
		Martians,
		OldOnesArmy,
		PumpkinMoon,
		FrostMoon,
		SolarEclipse,
	}

	/// <summary>
	/// Invasions, Pumpkin/Frost Moons and Solar Eclipses spawn enemies far faster than normal, so their kills give
	/// no XP. Instead each event has a level, and finishing it pays out like a boss of that level to everyone who
	/// took part. Event bosses (Pumpking, Ice Queen, Flying Dutchman, Mothron...) killed during it add a small bonus.
	/// Runs on the server (or in single player); clients get their XP through the normal XP packet.
	/// </summary>
	public class EventXP : ModSystem
	{
		private static LevelingConfig Cfg => LevelingConfig.Instance;

		private class Tracker
		{
			public readonly Dictionary<int, int> Kills = new();
			public int BossKills;
			public int MaxWave;
		}

		private static readonly Dictionary<GameEvent, Tracker> trackers = new();
		private static int prevInvasion;
		private static bool prevDD2, prevPumpkin, prevFrost, prevEclipse;
		private static int prevDD2Difficulty;

		/// <summary>Event mini-bosses: each one killed during its event adds to the completion reward.</summary>
		private static readonly HashSet<int> EventBosses = new()
		{
			NPCID.PirateShip, NPCID.MartianSaucerCore, NPCID.MourningWood, NPCID.Pumpking, NPCID.Everscream,
			NPCID.SantaNK1, NPCID.IceQueen, NPCID.Mothron, NPCID.DD2DarkMageT1, NPCID.DD2DarkMageT3,
			NPCID.DD2OgreT2, NPCID.DD2OgreT3, NPCID.DD2Betsy, NPCID.GoblinSummoner,
		};

		public override void OnWorldLoad() => Reset();

		public override void OnWorldUnload() => Reset();

		private static void Reset()
		{
			trackers.Clear();
			prevInvasion = 0;
			prevDD2 = prevPumpkin = prevFrost = prevEclipse = false;
			prevDD2Difficulty = 0;
		}

		/// <summary>Which running event this enemy belongs to, or None.</summary>
		public static GameEvent EventOf(NPC npc)
		{
			if (DD2Event.Ongoing && NPCID.Sets.BelongsToInvasionOldOnesArmy[npc.type]) return GameEvent.OldOnesArmy;
			if (Main.invasionType == InvasionID.GoblinArmy && NPCID.Sets.BelongsToInvasionGoblinArmy[npc.type]) return GameEvent.GoblinArmy;
			if (Main.invasionType == InvasionID.SnowLegion && NPCID.Sets.BelongsToInvasionFrostLegion[npc.type]) return GameEvent.FrostLegion;
			if (Main.invasionType == InvasionID.PirateInvasion && (NPCID.Sets.BelongsToInvasionPirate[npc.type] || npc.type == NPCID.PirateShip)) return GameEvent.Pirates;
			if (Main.invasionType == InvasionID.MartianMadness && NPCID.Sets.BelongsToInvasionMartianMadness[npc.type]) return GameEvent.Martians;
			bool surface = npc.position.Y < Main.worldSurface * 16.0;
			if (!surface)
				return GameEvent.None;
			if (Main.pumpkinMoon && !Main.dayTime) return GameEvent.PumpkinMoon;
			if (Main.snowMoon && !Main.dayTime) return GameEvent.FrostMoon;
			if (Main.eclipse && Main.dayTime) return GameEvent.SolarEclipse;
			return GameEvent.None;
		}

		public static int EventLevel(GameEvent e, int dd2Difficulty = 0)
		{
			var l = Cfg.Events;
			return e switch
			{
				GameEvent.GoblinArmy => Main.hardMode ? l.GoblinArmyHardmode : l.GoblinArmy,
				GameEvent.FrostLegion => l.FrostLegion,
				GameEvent.Pirates => l.Pirates,
				GameEvent.Martians => l.MartianMadness,
				GameEvent.OldOnesArmy => (dd2Difficulty > 0 ? dd2Difficulty : DD2Event.OngoingDifficulty) switch
				{
					>= 3 => l.OldOnesArmyTier3,
					2 => l.OldOnesArmyTier2,
					_ => l.OldOnesArmyTier1,
				},
				GameEvent.PumpkinMoon => l.PumpkinMoon,
				GameEvent.FrostMoon => l.FrostMoon,
				GameEvent.SolarEclipse => NPC.downedPlantBoss ? l.SolarEclipsePostPlantera : l.SolarEclipse,
				_ => 0,
			};
		}

		/// <summary>Called for every kill. Returns true if the kill belongs to an event (and so gives no XP itself).</summary>
		public static bool RecordKill(NPC npc, Func<int, bool> helped)
		{
			if (!Cfg.EnableEventXP)
				return false;
			GameEvent e = EventOf(npc);
			if (e == GameEvent.None)
				return false;
			if (!trackers.TryGetValue(e, out Tracker t))
				trackers[e] = t = new Tracker();
			for (int i = 0; i < Main.maxPlayers; i++)
				if (Main.player[i].active && helped(i))
					t.Kills[i] = t.Kills.GetValueOrDefault(i) + 1;
			if (EventBosses.Contains(npc.type))
				t.BossKills++;
			return true;
		}

		public override void PostUpdateWorld()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;

			// Invasions end (invasionType back to 0) only once their progress bar is full.
			if (prevInvasion > 0 && Main.invasionType == 0)
				Finish(prevInvasion switch
				{
					InvasionID.GoblinArmy => GameEvent.GoblinArmy,
					InvasionID.SnowLegion => GameEvent.FrostLegion,
					InvasionID.PirateInvasion => GameEvent.Pirates,
					InvasionID.MartianMadness => GameEvent.Martians,
					_ => GameEvent.None,
				}, 1f);
			prevInvasion = Main.invasionType;

			// Old One's Army: only a win counts (the crystal survived to the last wave).
			if (prevDD2 && !DD2Event.Ongoing)
			{
				if (!DD2Event.LostThisRun)
					Finish(GameEvent.OldOnesArmy, 1f, prevDD2Difficulty);
				else
					trackers.Remove(GameEvent.OldOnesArmy);
			}
			prevDD2 = DD2Event.Ongoing;
			if (DD2Event.Ongoing)
				prevDD2Difficulty = DD2Event.OngoingDifficulty;

			// Moons end at dawn: the reward scales with the wave reached (wave 15 Pumpkin, wave 20 Frost = full).
			if (Main.pumpkinMoon || Main.snowMoon)
			{
				GameEvent moon = Main.pumpkinMoon ? GameEvent.PumpkinMoon : GameEvent.FrostMoon;
				if (trackers.TryGetValue(moon, out Tracker mt))
					mt.MaxWave = Math.Max(mt.MaxWave, NPC.waveNumber);
			}
			if (prevPumpkin && !Main.pumpkinMoon)
				Finish(GameEvent.PumpkinMoon, Math.Clamp((trackers.GetValueOrDefault(GameEvent.PumpkinMoon)?.MaxWave ?? 0) / 15f, 0f, 1f));
			if (prevFrost && !Main.snowMoon)
				Finish(GameEvent.FrostMoon, Math.Clamp((trackers.GetValueOrDefault(GameEvent.FrostMoon)?.MaxWave ?? 0) / 20f, 0f, 1f));
			prevPumpkin = Main.pumpkinMoon;
			prevFrost = Main.snowMoon;

			if (prevEclipse && !Main.eclipse)
				Finish(GameEvent.SolarEclipse, 1f);
			prevEclipse = Main.eclipse;
		}

		private static void Finish(GameEvent e, float completion, int dd2Difficulty = 0)
		{
			if (e == GameEvent.None || !trackers.Remove(e, out Tracker t) || completion <= 0f)
				return;

			int level = EventLevel(e, dd2Difficulty);
			float bossBonus = Math.Min(t.BossKills * Cfg.EventBossBonusPercent, Cfg.EventBossBonusCapPercent) / 100f;
			double xp = LevelPlayer.XPToNext(level) * Cfg.EventRewardPercentOfLevel / 100.0 * completion * (1f + bossBonus) * Cfg.XPMultiplier;
			long amount = Math.Max(1, (long)xp);

			foreach (var (player, kills) in t.Kills)
			{
				if (kills < Cfg.EventMinKillsToQualify || !Main.player[player].active)
					continue;
				LevelGlobalNPC.SendKillXP(player, amount, level);
				global::RPGLeveling.Common.Abilities.AbilityPlayer.SendCredit(player, global::RPGLeveling.Common.Abilities.AbilityPlayer.CreditKind.Event, (int)e, (int)(completion * 100f), dd2Difficulty);
			}
		}
	}
}
