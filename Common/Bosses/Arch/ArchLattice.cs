using System;
using Microsoft.Xna.Framework;
using RPGLeveling.Content.Bosses.Arch;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Bosses.Arch
{
	/// <summary>
	/// The Destroyer's Laser Lattice (Damar, 25 Dec): two squads of drones line up in a grid over every player's whole
	/// screen and take turns. While one squad fires, the other is already in place showing its lines. Only each wave's
	/// origin is synced; every client works out its own hits from the nearest line, and draws just what its screen shows,
	/// so the lines have no ends and the drones take up no NPC or projectile slots.
	/// </summary>
	public partial class ArchMoves
	{
		private const float LatticeCell = 8 * 16f, LatticeBelow = 0.75f;
		// Damar (26 Dec): a longer wait before the first beam. The drones are in place after 0.7 s, then hold for 1.5 s.
		private const int LatticeArrive = 42, LatticeForm = LatticeArrive + 90, LatticeBeam = 12;

		/// <summary>Whether the Destroyer has its drones out, so its own lasers and Probes hold fire.</summary>
		public static bool DronesOut(NPC head) => head.GetGlobalNPC<ArchMoves>().Move is DsRing or DsLattice;

		/// <summary>Damar (26 Dec): 3 waves when it starts using the lattice, up to 5 as its health drops.</summary>
		private static int LatticeWaves(float life) => life <= 0.25f ? 5 : life <= 0.5f ? 4 : 3;

		/// <summary>
		/// Ticks between waves, and how long each wave shows its lines: faster the more waves there are. A squad has to be
		/// done firing before its next turn, so lines plus beam must fit in two gaps.
		/// </summary>
		public static (int gap, int tell) LatticePace(NPC npc, int waves)
		{
			bool tempered = ArchUtil.IsTempered(npc);
			return waves switch
			{
				<= 3 => tempered ? (45, 62) : (36, 50),
				4 => tempered ? (38, 53) : (31, 43),
				_ => tempered ? (32, 45) : (26, 36),
			};
		}

		/// <summary>The way wave <paramref name="n"/>'s beams run: vertical, horizontal and, in the 5-wave version, the third diagonal.</summary>
		public static float LatticeAngle(int n, bool diagonals)
		{
			if (!diagonals)
				return n % 2 == 0 ? MathHelper.PiOver2 : 0f;
			return (n % 6) switch { 0 or 3 => MathHelper.PiOver2, 1 or 4 => 0f, 2 => MathHelper.PiOver4, _ => -MathHelper.PiOver4 };
		}

		private static float LatticeSpacing(float angle) => LatticeCell * (Math.Abs(Math.Sin(2f * angle)) > 0.5f ? 0.7071f : 1f);

		/// <summary>Whether a beam of a wave through <paramref name="origin"/> touches a player standing at <paramref name="at"/>.</summary>
		public static bool OnLattice(Vector2 origin, float angle, Vector2 at)
		{
			Vector2 normal = (angle + MathHelper.PiOver2).ToRotationVector2();
			float u = Vector2.Dot(at - origin, normal), step = LatticeSpacing(angle);
			u = Math.Abs(u - (float)Math.Round(u / step) * step);
			return u < 8f + 8f * Math.Abs(normal.X) + 18f * Math.Abs(normal.Y);
		}

		/// <summary>The worm circles 45 tiles out while its drones do the work.</summary>
		private static void CircleAway(NPC npc, Player p)
		{
			Vector2 to = p.Center + ((npc.Center - p.Center).ToRotation() + 0.5f).ToRotationVector2() * 45f * 16f;
			npc.velocity = Vector2.Lerp(npc.velocity, Vector2.Normalize(to - npc.Center + new Vector2(0.1f, 0f)) * 18f, 0.05f);
			npc.rotation = npc.velocity.ToRotation() + MathHelper.PiOver2;
		}

		private void LatticeStep(NPC npc, Player p)
		{
			CircleAway(npc, p);
			int waves = (int)E;
			bool diagonals = waves >= 5;
			(int gap, int tell) = LatticePace(npc, waves);
			if (T == 1)
				SoundEngine.PlaySound(SoundID.Item15, p.Center);

			int next = T - LatticeForm;
			if (ArchUtil.Server && next >= 0 && next % gap == 0 && next / gap < waves && SpotCount == next / gap)
			{
				// One line always runs through a player: the one whose lines would catch the most players, in turn on a tie.
				int n = next / gap;
				float angle = LatticeAngle(n, diagonals);
				var all = ArchUtil.Fighters(npc.Center);
				Vector2 best = p.Center;
				int most = -1;
				for (int i = 0; i < all.Count; i++)
				{
					Vector2 at = all[((int)D + n + i) % all.Count].Center;
					int caught = 0;
					foreach (Player f in all)
						if (OnLattice(at, angle, f.Center))
							caught++;
					if (caught > most)
					{
						most = caught;
						best = at;
					}
				}
				AddSpot(best);
				npc.netUpdate = true;
			}

			int end = LatticeForm + (waves - 1) * gap + tell + LatticeBeam;
			bool near = !Main.dedServ && Vector2.Distance(Main.LocalPlayer.Center, npc.Center) < 250f * 16f;
			for (int n = 0; n < SpotCount; n++)
			{
				int t = T - LatticeForm - n * gap;
				if (t < 0 || t >= tell + LatticeBeam)
					continue;
				float angle = LatticeAngle(n, diagonals);
				bool fire = t >= tell;
				if (!near)
					continue;
				if (t == tell)
					SoundEngine.PlaySound(SoundID.Item12, Main.LocalPlayer.Center);
				if (fire && OnLattice(Spots[n], angle, Main.LocalPlayer.Center))
					ArchUtil.HurtLocal(npc, 0.3f, Main.LocalPlayer.Center);
				DrawLattice(Spots[n], angle, fire ? 16f : 2f, new Color(255, 60, 50) * (fire ? 1f : 0.2f + 0.35f * t / tell));
			}
			if (near)
				DrawDrones(gap, tell, waves, diagonals, end);
			if ((T >= end + 20 || !p.active || p.dead) && ArchUtil.Server)
				End(npc);
		}

		/// <summary>Every line of a wave that crosses the local screen.</summary>
		private static void DrawLattice(Vector2 origin, float angle, float width, Color color)
		{
			Vector2 mid = Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) / 2f;
			float reach = new Vector2(Main.screenWidth, Main.screenHeight).Length() / 2f + 200f, step = LatticeSpacing(angle);
			Vector2 dir = angle.ToRotationVector2(), normal = (angle + MathHelper.PiOver2).ToRotationVector2();
			float at = Vector2.Dot(mid - origin, normal);
			for (int k = (int)Math.Ceiling((at - reach) / step); k * step < at + reach; k++)
				ArchBeamDraw.Add(mid + normal * (k * step - at) - dir * reach, angle, reach * 2f, width, color);
		}

		/// <summary>Both squads, on alternate squares of the grid. Each shifts onto its next wave's lines as they appear.</summary>
		private void DrawDrones(int gap, int tell, int waves, bool diagonals, int end)
		{
			const float Period = LatticeCell * 2f;
			float arrive = MathHelper.SmoothStep(0f, 1f, Math.Min(1f, T / (float)LatticeArrive));
			float alpha = arrive * MathHelper.Clamp((end + 20 - T) / 20f, 0f, 1f);
			for (int squad = 0; squad < 2; squad++)
			{
				int n = (T - LatticeForm) / gap;
				n = Math.Min(n, SpotCount - 1);
				if (n >= 0 && n % 2 != squad)
					n--;
				Vector2 from = n >= 2 ? Spots[n - 2] : A, to = n >= 0 ? Spots[n] : A;
				float turnFrom = LatticeAngle(n >= 2 ? n - 2 : squad, diagonals), turnTo = LatticeAngle(n >= 0 ? n : squad, diagonals);
				float k = n >= 0 ? MathHelper.SmoothStep(0f, 1f, Math.Min(1f, (T - LatticeForm - n * gap) / 10f)) : 1f;
				// The grid repeats, so a drone never has to travel further than one square.
				Vector2 shift = to - from;
				shift -= new Vector2((float)Math.Round(shift.X / Period), (float)Math.Round(shift.Y / Period)) * Period;
				Vector2 origin = from + shift * k + new Vector2(squad * LatticeCell, (arrive - 1f) * 400f);
				float turn = MathHelper.Lerp(turnFrom, turnTo, k);
				Vector2 min = Main.screenPosition - new Vector2(60f), max = min + new Vector2(Main.screenWidth, Main.screenHeight) + new Vector2(120f);
				for (int y = (int)Math.Ceiling((min.Y - origin.Y) / LatticeCell); origin.Y + y * LatticeCell < max.Y; y++)
					for (int x = (int)Math.Ceiling((min.X - origin.X) / LatticeCell); origin.X + x * LatticeCell < max.X; x++)
						if ((x + y) % 2 == 0)
							ArchBeamDraw.AddDrone(origin + new Vector2(x, y) * LatticeCell, turn, alpha);
			}
		}

		// ───────────────────────────── Length and Probes ─────────────────────────────

		private int probeTimer;

		/// <summary>
		/// Damar (26 Dec): all fight long, 2 Probes for every player each 4 s, 3 from 35% life. They leave the worm near
		/// the player they're meant for. It waits while 8 Probes per player are already out (12 from 35% life, 30 in all).
		/// </summary>
		private void ReleaseProbes(NPC npc)
		{
			if (++probeTimer < 240)
				return;
			probeTimer = 0;
			bool low = ArchUtil.LifeFrac(npc) <= 0.35f;
			var all = ArchUtil.Fighters(npc.Center);
			int alive = 0, free = 0, cap = Math.Min(30, all.Count * (low ? 12 : 8));
			for (int i = 0; i < Main.maxNPCs; i++)
				if (!Main.npc[i].active)
					free++;
				else if (Main.npc[i].type == NPCID.Probe)
					alive++;
			for (int k = 0; k < (low ? 3 : 2); k++)
				foreach (Player f in all)
				{
					if (alive >= cap || free <= 10)
						return;
					NPC from = ReleasePoint(npc, f);
					int id = ArchUtil.Spawn(npc, from.Center, NPCID.Probe);
					if (id < 0)
						return;
					Main.npc[id].target = f.whoAmI;
					Main.npc[id].velocity = Main.rand.NextVector2CircularEdge(5f, 5f);
					Main.npc[id].netUpdate = true;
					alive++;
					free--;
				}
		}

		/// <summary>A random part of the worm 15 to 60 tiles from this player, or its head if there is none.</summary>
		private static NPC ReleasePoint(NPC head, Player p)
		{
			NPC pick = head;
			int seen = 0;
			foreach (NPC n in Main.ActiveNPCs)
			{
				if (n.type != NPCID.TheDestroyerBody || n.realLife != head.whoAmI)
					continue;
				float d = n.Distance(p.Center) / 16f;
				if (d is > 15f and < 60f && Main.rand.NextBool(++seen))
					pick = n;
			}
			return pick;
		}


		/// <summary>
		/// Damar (25 Dec): a longer Destroyer, 132 body segments instead of 80. They share one life bar, so its health is
		/// the same. Shorter if the world is crowded, leaving 45 of the 200 NPC slots for Probes, small worms and others.
		/// </summary>
		private static int DestroyerLength(On_NPC.orig_GetDestroyerSegmentsCount orig)
		{
			int normal = orig();
			if (BossVariantSystem.FightVariant == BossVariant.Normal)
				return normal;
			int free = 0;
			for (int i = 0; i < Main.maxNPCs; i++)
				if (!Main.npc[i].active)
					free++;
			return Math.Clamp(free - 45, normal, normal * 165 / 100);
		}
	}

	/// <summary>
	/// The Probes of a Tempered or Arch Tempered Destroyer. They hold fire while its drones are out, and one that is shot
	/// down falls as a bomb instead of exploding on the spot (Damar, 25 Dec).
	/// </summary>
	public class ArchProbe : GlobalNPC
	{
		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.Probe;

		public static NPC Boss()
		{
			foreach (NPC n in Main.ActiveNPCs)
				if (n.type == NPCID.TheDestroyer && ArchUtil.IsArch(n))
					return n;
			return null;
		}

		/// <summary>Damar (26 Dec): a Tempered or Arch Tempered Destroyer's Probes have 3 times the health.</summary>
		public static float ExtraLife(NPC npc) => npc.type == NPCID.Probe && Boss() != null ? 3f : 1f;

		// The usual puff of smoke and fire waits for the bomb.
		public override void Load() => On_NPC.VanillaHitEffect += (orig, npc, dir, dmg, instant) =>
		{
			if (npc.type != NPCID.Probe || npc.life > 0 || Boss() == null)
				orig(npc, dir, dmg, instant);
		};

		public override bool PreAI(NPC npc)
		{
			NPC boss = Boss();
			npc.DeathSound = boss != null ? null : SoundID.NPCDeath14;
			if (boss != null && ArchMoves.DronesOut(boss))
				npc.localAI[0] = 0f;
			return true;
		}

		public override void OnKill(NPC npc)
		{
			NPC boss = Boss();
			if (boss != null)
				ArchUtil.Shoot(boss, npc.Center, new Vector2(MathHelper.Clamp(npc.velocity.X * 0.4f, -4f, 4f), -4f), ModContent.ProjectileType<ArchProbeBomb>(), 0.3f, npc.rotation);
		}
	}
}
