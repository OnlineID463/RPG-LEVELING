using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RPGLeveling.Common.NPCs;
using RPGLeveling.Content.Bosses.Arch;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;

namespace RPGLeveling.Common.Bosses.Arch
{
	/// <summary>Shared helpers for the Arch Tempered movesets (boss rush).</summary>
	public static class ArchUtil
	{
		/// <summary>
		/// Whether a boss uses the new moves: Arch Tempered, and also Tempered (Damar, 24 Dec), which is the practice
		/// version with more time between attacks and less health.
		/// </summary>
		public static bool IsArch(NPC npc) => npc != null && npc.active && LevelGlobalNPC.VariantOf(npc) != BossVariant.Normal;

		public static bool IsTempered(NPC npc) => LevelGlobalNPC.VariantOf(npc) == BossVariant.Tempered;

		/// <summary>A wait between attacks in ticks: longer for Tempered bosses.</summary>
		// Damar (24 Dec): every boss chains its attacks faster as its life falls: the gaps shrink evenly from full life
		// to 60% of their length at 25% life and below, on top of each attack's own speed-up.
		public static int Cd(NPC npc, float seconds) =>
			Secs(seconds * (IsTempered(npc) ? Configs.LevelingConfig.Instance.TemperedAttackGapPercent / 100f : 1f)
				* MathHelper.Lerp(1f, 0.6f, Low(npc, 100f, 25f))
				* (npc.type == NPCID.EaterofWorldsHead ? 1f : MathHelper.Lerp(1f, 0.8f, Low(npc, 45f, 10f))) / 1.1f); // below 45% another 20% shorter (Damar, 25 Dec); // Damar (24 Dec): attacks 10% faster

		/// <summary>The server, or single player: the side that decides moves and spawns things.</summary>
		public static bool Server => Main.netMode != NetmodeID.MultiplayerClient;

		public static int Secs(float s) => (int)(s * 60f);

		public static float LifeFrac(NPC npc) => npc.type == NPCID.MoonLordCore ? ArchMoves.MoonLife(npc) : npc.lifeMax > 0 ? (float)npc.life / npc.lifeMax : 1f;

		/// <summary>0 at <paramref name="from"/>% life, 1 at <paramref name="to"/>% life or less.</summary>
		public static float Low(NPC npc, float from, float to) => MathHelper.Clamp((from - LifeFrac(npc) * 100f) / (from - to), 0f, 1f);

		/// <summary>Living players near a point, sorted by slot so every side builds the same list.</summary>
		public static List<Player> Fighters(Vector2 at, float rangeTiles = 250f)
		{
			var list = new List<Player>();
			float range = rangeTiles * 16f;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player p = Main.player[i];
				if (p.active && !p.dead && Vector2.Distance(p.Center, at) < range)
					list.Add(p);
			}
			return list;
		}

		public static Player TargetOf(NPC npc, int index = -1)
		{
			if (index >= 0 && index < Main.maxPlayers && Main.player[index].active && !Main.player[index].dead)
				return Main.player[index];
			if (npc.target < 0 || npc.target >= Main.maxPlayers || !Main.player[npc.target].active || Main.player[npc.target].dead)
				npc.TargetClosest(false);
			return Main.player[Math.Clamp(npc.target, 0, Main.maxPlayers - 1)];
		}

		public static Player Nearest(Vector2 at)
		{
			Player best = null;
			float bd = float.MaxValue;
			foreach (Player p in Fighters(at))
			{
				float d = Vector2.DistanceSquared(p.Center, at);
				if (d < bd)
				{
					bd = d;
					best = p;
				}
			}
			return best;
		}

		/// <summary>The boss's damage scaling (level and Arch), for hits the mod deals itself.</summary>
		public static float Scale(NPC npc) => MobLevels.DamageFor(npc, LevelGlobalNPC.LevelOf(npc)) * LevelGlobalNPC.VariantDamage(npc);

		/// <summary>
		/// Projectile damage worth <paramref name="share"/> of the boss's contact damage. The game doubles hostile projectile
		/// damage and multiplies it again by difficulty, and the mod's projectile scaling adds level and Arch on spawn.
		/// </summary>
		public static int ProjDamage(NPC npc, float share) =>
			Math.Max(1, (int)(npc.defDamage * share / (2f * Main.GameModeInfo.EnemyDamageMultiplier)));

		public static int Shoot(NPC npc, Vector2 pos, Vector2 vel, int type, float share, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f)
		{
			if (!Server)
				return -1;
			return Projectile.NewProjectile(npc.GetSource_FromAI(), pos, vel, type, ProjDamage(npc, share), 0f, Main.myPlayer, ai0, ai1, ai2);
		}

		public static int Spawn(NPC npc, Vector2 at, int type, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f, float ai3 = 0f)
		{
			if (!Server)
				return -1;
			int id = NPC.NewNPC(npc.GetSource_FromAI(), (int)at.X, (int)at.Y, type, 0, ai0, ai1, ai2, ai3, npc.target);
			return id < Main.maxNPCs ? id : -1;
		}

		/// <summary>
		/// A player's rough damage per second, for things meant to last a number of seconds: the held weapon, or the
		/// best one in the hotbar if they're holding something else.
		/// </summary>
		public static float Dps(Player p)
		{
			static float Of(Player p, Item i) => i != null && !i.IsAir && i.damage > 0 && i.ammo == AmmoID.None
				? p.GetWeaponDamage(i) * 60f / Math.Max(1, i.useTime) : 0f;
			float dps = Of(p, p.HeldItem);
			if (dps <= 0f)
				for (int i = 0; i < 10; i++)
					dps = Math.Max(dps, Of(p, p.inventory[i]));
			return Math.Max(60f, dps);
		}

		/// <summary>How fast a player runs with their gear, in pixels a tick.</summary>
		public static float RunSpeed(Player p) => MathHelper.Clamp(Math.Max(p.maxRunSpeed, p.accRunSpeed), 5f, 12f);

		/// <summary>Contact damage for a minion, from its boss's damage, Arch scaling included.</summary>
		public static int MinionDamage(NPC boss, float share) => Math.Max(1, (int)(boss.defDamage * share * LevelGlobalNPC.VariantDamage(boss)));

		/// <summary>Whether the local player has Scan (always true on the server).</summary>
		public static bool LocalScan => ScanVisibility.CanSeeEnemyLife;

		/// <summary>
		/// The Scan rule for illusions (Damar, 24 Dec): with Scan the tell is always shown; without it the same tell
		/// only flashes for <paramref name="on"/> seconds every <paramref name="period"/> seconds.
		/// </summary>
		public static bool TellShowing(float period, float on, float offset = 0f) =>
			LocalScan || (Main.GlobalTimeWrappedHourly + offset) % period < on;

		/// <summary>Hurts the local player for a hit the mod works out itself (rings and waves that ignore blocks).</summary>
		public static void HurtLocal(NPC npc, float share, Vector2 from, int buff = 0, int buffTime = 0, float knock = 0f)
		{
			if (Main.dedServ)
				return;
			Player p = Main.LocalPlayer;
			if (p == null || !p.active || p.dead || p.immune)
				return;
			int dmg = Math.Max(1, (int)(npc.defDamage * share * Scale(npc)));
			int dir = p.Center.X < from.X ? -1 : 1;
			p.Hurt(PlayerDeathReason.ByNPC(npc.whoAmI), dmg, dir);
			if (buff > 0)
				p.AddBuff(buff, buffTime);
			if (knock > 0f && p.Center != from && !ArchBubblePlayer.Trapped(p))
				p.velocity = Vector2.Normalize(p.Center - from) * knock;
		}

		/// <summary>Flies toward a point, the way the game's flying bosses steer.</summary>
		public static void Fly(NPC npc, Vector2 to, float speed, float inertia)
		{
			Vector2 d = to - npc.Center;
			if (d.Length() < 8f)
			{
				npc.velocity *= 0.85f;
				return;
			}
			npc.velocity = (npc.velocity * (inertia - 1f) + Vector2.Normalize(d) * speed) / inertia;
		}

		public static void Dust(Vector2 at, int type, Vector2 vel, float scale = 1.2f, Color color = default, bool noGravity = true)
		{
			if (Main.dedServ)
				return;
			var d = Terraria.Dust.NewDustPerfect(at, type, vel, 0, color, scale);
			d.noGravity = noGravity;
		}

		public static void Poof(Vector2 at, int type, int count, float speed = 3f)
		{
			if (Main.dedServ)
				return;
			for (int i = 0; i < count; i++)
				Dust(at, type, Main.rand.NextVector2Circular(speed, speed), 1.4f);
		}

		public static void Remove(NPC npc)
		{
			npc.life = 0;
			npc.active = false;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, npc.whoAmI);
		}

		/// <summary>The NPC at <paramref name="index"/> if it is an active <paramref name="type"/>, else null.</summary>
		public static NPC BossAt(int index, int type) =>
			index >= 0 && index < Main.maxNPCs && Main.npc[index].active && Main.npc[index].type == type ? Main.npc[index] : null;

		public static float AngleDiff(float a, float b) => Math.Abs(MathHelper.WrapAngle(a - b));
	}
}
