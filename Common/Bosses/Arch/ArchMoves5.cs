using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RPGLeveling.Content.Bosses.Arch;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Bosses.Arch
{
	/// <summary>Batch 5: Lunatic Cultist and Moon Lord.</summary>
	public partial class ArchMoves
	{
		public const byte CuStorm = 1, CuRift = 2;
		public const byte MlBarrage = 1, MlRays = 2, MlWell = 3, MlTriangle = 4;

		// Server only: Moon Lord's second attack running alongside the first (below half life).
		private byte pairMove;
		private int pairT, pairDelay, attacksSincePair;

		private static bool AppliesBatch5(int type) => type is NPCID.CultistBoss or NPCID.MoonLordCore or NPCID.MoonLordHand
			or NPCID.MoonLordHead or NPCID.MoonLordFreeEye;

		private static NPC MoonCore()
		{
			int c = NPC.FindFirstNPC(NPCID.MoonLordCore);
			return c >= 0 ? Main.npc[c] : null;
		}

		/// <summary>Moon Lord's parts pause while the core runs a move; True Eyes take part in the Triangle.</summary>
		private bool PartAI5(NPC npc, out bool result)
		{
			result = true;
			if (npc.type is not (NPCID.MoonLordHand or NPCID.MoonLordHead or NPCID.MoonLordFreeEye))
				return false;
			NPC core = MoonCore();
			if (core == null || !ArchUtil.IsArch(core))
				return true;
			ArchMoves m = core.GetGlobalNPC<ArchMoves>();
			if (m.Move == MlTriangle && npc.type == NPCID.MoonLordFreeEye)
			{
				TriangleEye(npc, core, m);
				result = false;
				return true;
			}
			if (m.Move == 0 || npc.type == NPCID.MoonLordFreeEye)
				return true; // True Eyes keep flying; they fire the moves' shots once the hands are gone
			result = false; // the hands and head pause while a move runs, and travel with the core
			npc.velocity = core.velocity;
			return true;
		}

		private void DecideBatch5(NPC npc)
		{
			switch (npc.type)
			{
				case NPCID.CultistBoss: CultistDecide(npc); break;
				case NPCID.MoonLordCore: MoonDecide(npc); break;
			}
		}

		private bool MoveBatch5(NPC npc)
		{
			switch (npc.type)
			{
				case NPCID.CultistBoss: CultistMove(npc); return false;
				case NPCID.MoonLordCore: MoonMove(npc); return false;
			}
			if (ArchUtil.Server)
				End(npc);
			return true;
		}

		private void PostAIBatch5(NPC npc)
		{
			if (npc.type == NPCID.MoonLordCore)
				PairTick(npc);
		}

		// ───────────────────────────── Lunatic Cultist ─────────────────────────────

		/// <summary>Room for more rifts: at most 6 open, +2 per extra player.</summary>
		public static bool RiftRoom(NPC cultist, out int room)
		{
			int cap = 6 + 2 * Math.Max(0, ArchUtil.Fighters(cultist.Center).Count - 1);
			room = cap - CountMinions(ModContent.NPCType<ArchRift>(), cultist.whoAmI, 0);
			return room > 0;
		}

		/// <summary>Server: opens <paramref name="n"/> rifts 15 tiles from <paramref name="p"/>.</summary>
		public static void OpenRifts(NPC cultist, Player p, int n, bool oneOfEach)
		{
			if (!ArchUtil.Server || !RiftRoom(cultist, out int room))
				return;
			n = Math.Min(n, room);
			float baseA = Main.rand.NextFloat(MathHelper.TwoPi);
			for (int i = 0; i < n; i++)
			{
				int kind = oneOfEach ? i % 3 : Main.rand.Next(3);
				Vector2 at = p.Center + (baseA + i * MathHelper.TwoPi / n).ToRotationVector2() * 15f * 16f;
				ArchUtil.Spawn(cultist, at, ModContent.NPCType<ArchRift>(), cultist.whoAmI, p.whoAmI, kind);
			}
		}

		private void CultistDecide(NPC npc)
		{
			if (NPC.AnyNPCs(NPCID.CultistBossClone))
				return; // never during his ritual
			if (!cdReady)
			{
				cdReady = true;
				cd1 = ArchUtil.Cd(npc, 4);
				cd2 = ArchUtil.Cd(npc, 8);
			}
			cd1--;
			bool half = ArchUtil.LifeFrac(npc) <= 0.5f;
			if (half)
				cd2--;
			if (half && cd2 <= 0)
			{
				// Lunar Rift: 3 rifts around each player, one of each pillar.
				cd2 = ArchUtil.Cd(npc, 15f);
				Start(npc, CuRift, ArchUtil.TargetOf(npc).whoAmI);
				return;
			}
			if (cd1 <= 0)
			{
				// Elemental Storm: his three spells back to back, 0.5 s apart.
				cd1 = ArchUtil.Cd(npc, ArchUtil.LifeFrac(npc) <= 0.25f ? 6f : 10f);
				Start(npc, CuStorm, ArchUtil.TargetOf(npc).whoAmI);
			}
		}

		private void CultistMove(NPC npc)
		{
			npc.velocity *= 0.9f;
			switch (Move)
			{
				case CuStorm:
				{
					int k = (T - 1) / 30, t = (T - 1) % 30;
					if (k >= 3)
					{
						if (T >= 120 && ArchUtil.Server)
							End(npc);
						break;
					}
					if (t == 0)
						SoundEngine.PlaySound(SoundID.Item117, npc.Center); // his cast
					if (t != 12 || !ArchUtil.Server)
						break;
					Player p = RandomFighter(npc);
					Vector2 to = Vector2.Normalize(p.Center - npc.Center + new Vector2(0.1f, 0f));
					int type = ModContent.ProjectileType<ArchCultistShot>();
					switch (k)
					{
						case 0: // 6 homing fireballs
							for (int i = 0; i < 6; i++)
								ArchUtil.Shoot(npc, npc.Center, to.RotatedBy(MathHelper.ToRadians(-50f + 20f * i)) * 7f, type, 0.35f, 0f, p.whoAmI);
							break;
						case 1: // an Ice Mist that bursts into shards across your path
							ArchUtil.Shoot(npc, npc.Center, to * 5f, type, 0.4f, 1f, p.whoAmI);
							break;
						case 2: // a lightning orb above you that fires 3 bolts
							ArchUtil.Shoot(npc, p.Center + new Vector2(0f, -12f * 16f), Vector2.Zero, type, 0.4f, 2f, p.whoAmI);
							break;
					}
					break;
				}

				case CuRift:
					if (T == 1)
					{
						SoundEngine.PlaySound(SoundID.NPCDeath58, npc.Center); // a pillar's shield breaking
						foreach (Player f in ArchUtil.Fighters(npc.Center))
							OpenRifts(npc, f, 3, true);
					}
					if (T >= 30 && ArchUtil.Server)
						End(npc);
					break;
			}
		}

		// ───────────────────────────── Moon Lord ─────────────────────────────

		private static bool PartDown(NPC n) => n.ai[0] == -2f;

		/// <summary>Fighting, as opposed to appearing or teleporting (-1, -2), dying (2) or leaving (3).</summary>
		private static bool MoonFighting(NPC core) => core.localAI[3] != 0f && core.ai[0] is 0f or 1f;

		/// <summary>Below half his total life (core, hands and head together): Damar wants the second half harder.</summary>
		private static bool MoonLow(NPC core) => MoonLife(core) <= 0.5f;

		/// <summary>His total life, 0 to 1: core, hands and head together.</summary>
		internal static float MoonLife(NPC core)
		{
			long life = core.life, max = core.lifeMax;
			foreach (NPC n in Main.ActiveNPCs)
				if (n.type is NPCID.MoonLordHand or NPCID.MoonLordHead)
				{
					life += PartDown(n) ? 0 : Math.Max(0, n.life);
					max += n.lifeMax;
				}
			return max > 0 ? (float)((double)life / max) : 1f;
		}

		private static bool HandDown()
		{
			foreach (NPC n in Main.ActiveNPCs)
				if (n.type == NPCID.MoonLordHand && PartDown(n))
					return true;
			return false;
		}

		private static List<NPC> TrueEyes()
		{
			var list = new List<NPC>();
			foreach (NPC n in Main.ActiveNPCs)
				if (n.type == NPCID.MoonLordFreeEye)
					list.Add(n);
			return list;
		}

		/// <summary>
		/// The eyes that fire Barrage and the Deathrays: the hands' eyes (Barrage adds the head) or, once both hands are
		/// gone, the True Eyes (Damar).
		/// </summary>
		private static List<NPC> Shooters(bool withHead)
		{
			var list = new List<NPC>();
			bool hands = false;
			foreach (NPC n in Main.ActiveNPCs)
			{
				if (n.type == NPCID.MoonLordHand && !PartDown(n))
				{
					list.Add(n);
					hands = true;
				}
				else if (withHead && n.type == NPCID.MoonLordHead && !PartDown(n))
					list.Add(n);
			}
			return hands ? list : TrueEyes();
		}

		private void MoonDecide(NPC npc)
		{
			if (!cdReady)
			{
				cdReady = true;
				cd1 = ArchUtil.Cd(npc, 4);
				cd2 = ArchUtil.Cd(npc, 10);
				cd3 = ArchUtil.Cd(npc, 7);
				cd5 = ArchUtil.Cd(npc, 3);
			}
			cd1--;
			cd2--;
			cd3--;
			bool low = MoonLow(npc);
			if (low)
				cd5--;
			int trueEyes = TrueEyes().Count;
			byte pick = 0;
			if (low && cd5 <= 0 && trueEyes > 0)
			{
				// True Eye Triangle (below half life only): 3 quick shots at one player, every 5 s.
				cd5 = ArchUtil.Cd(npc, 5f);
				pick = MlTriangle;
			}
			else if (cd2 <= 0 && Shooters(false).Count > 0)
			{
				cd2 = ArchUtil.Cd(npc, low ? 11f : 16f);
				pick = MlRays;
			}
			else if (cd3 <= 0)
			{
				cd3 = ArchUtil.Cd(npc, low ? 11f : 16f);
				pick = MlWell;
			}
			else if (cd1 <= 0 && Shooters(true).Count > 0)
			{
				cd1 = ArchUtil.Cd(npc, low || HandDown() ? 7f : 10f);
				pick = MlBarrage;
			}
			if (pick == 0)
				return;
			Player p = RandomFighter(npc);
			Start(npc, pick, p.whoAmI);
			A = p.Center;
			if (pick == MlRays)
				E = Main.rand.NextBool() ? 1f : -1f;
			// Below half life he can use 2 attacks at once (Damar): 1 in 3 attacks, never twice running, and 9 in 10
			// below 10% life. The second starts 0.7 s later (Barrage 1.2 s and the Well 1.6 s after a Triangle), and
			// is never a second one that needs the True Eyes.
			attacksSincePair++;
			if (!low || pairMove != 0 || chainCount > 0 && chainCount + 2 > ChainMax(npc))
				return; // never more than 3 in a chain, this pair included
			float chance = ArchUtil.LifeFrac(npc) < 0.1f ? 0.9f : attacksSincePair >= 2 ? 1f / 3f : 0f;
			if (Main.rand.NextFloat() >= chance)
				return;
			bool eyesBusy = pick == MlTriangle || pick == MlRays && Shooters(false).Count > 0 && Shooters(false)[0].type == NPCID.MoonLordFreeEye;
			byte second = pick != MlWell ? MlWell : MlBarrage;
			if (second == MlBarrage && eyesBusy)
				return;
			if (second == MlBarrage && pick == MlWell && Shooters(true).Count == 0)
				return;
			pairMove = second;
			pairT = 0;
			pairDelay = pick == MlTriangle ? (second == MlBarrage ? 72 : 96) : 42;
			attacksSincePair = 0;
		}

		/// <summary>Damar (24 Dec): the Crossing Deathrays pan across the whole screen, 62 degrees either side (was 45).</summary>
		private const float MoonArc = 62f * MathHelper.Pi / 180f;

		private void MoonMove(NPC npc)
		{
			// He keeps up with a player who flies off (vanilla speed, faster when far behind). Standing still for a whole
			// move left him so far back that he teleported, with a full-screen flash (Damar, 25 Dec).
			Player near = ArchUtil.TargetOf(npc);
			float behind = npc.Distance(near.Center) / 16f;
			if (behind > 45f)
				ArchUtil.Fly(npc, near.Center, MathHelper.Lerp(8f, 26f, Utils.GetLerpValue(45f, 110f, behind, true)), 15f);
			else
				npc.velocity *= 0.9f;
			bool low = MoonLow(npc);
			switch (Move)
			{
				case MlBarrage:
					if (BarrageTick(npc, T, low) && ArchUtil.Server)
						End(npc);
					break;

				case MlRays:
				{
					// Crossing Deathrays: the eyes charge 1 s, then their rays sweep toward each other in an X
					// (2 s, 1.5 s below half life; a lone eye sweeps in 1.3 s).
					var src = Shooters(false);
					if (src.Count == 0)
					{
						if (ArchUtil.Server)
							End(npc);
						break;
					}
					if (T == 1)
						SoundEngine.PlaySound(SoundID.Zombie104, npc.Center);
					const int charge = 60;
					int sweep = src.Count == 1 ? 78 : low ? 90 : 120;
					if (T < charge)
					{
						if (!Main.dedServ && T % 3 == 0)
							foreach (NPC s in src)
								ArchUtil.Dust(s.Center + Main.rand.NextVector2Circular(24f, 24f), DustID.Vortex, Vector2.Zero, 1.3f);
						// A faint aiming line shows where each ray will start its sweep.
						for (int i = 0; i < Math.Min(2, src.Count); i++)
						{
							float dir0 = (i == 0 ? 1f : -1f) * E;
							ArchBeamDraw.Add(src[i].Center, (A - src[i].Center).ToRotation() + dir0 * MoonArc, 100f * 16f, 3f,
								new Color(90, 230, 255) * (0.25f + 0.35f * T / charge));
						}
						break;
					}
					if (T >= charge + sweep)
					{
						if (ArchUtil.Server)
							End(npc);
						break;
					}
					float k = (T - charge) / (float)sweep;
					for (int i = 0; i < Math.Min(2, src.Count); i++)
					{
						float dir = (i == 0 ? 1f : -1f) * E;
						float angle = (A - src[i].Center).ToRotation() + dir * MathHelper.Lerp(MoonArc, -MoonArc, k);
						Beam(npc, src[i].Center, angle, 100f * 16f, 26f, 0.7f, DustID.Vortex);
					}
					break;
				}

				case MlWell:
					if (T == 1)
					{
						SoundEngine.PlaySound(SoundID.Zombie93, npc.Center);
						if (ArchUtil.Server)
							ArchUtil.Shoot(npc, npc.Center, Vector2.Zero, ModContent.ProjectileType<ArchGravityWell>(), 0.4f, low ? 1f : 0f);
					}
					if (T >= (low ? 7 * 55 : 5 * 75) && ArchUtil.Server)
						End(npc);
					break;

				case MlTriangle:
					if (T >= 90 + 30 * 3 + 10 && ArchUtil.Server)
						End(npc);
					break;
			}
		}

		/// <summary>
		/// Phantasmal Barrage: each shooter fires a 5-eye fan in turn, 0.3 s apart (0.24 s and 20% faster eyes below
		/// half life), 3 rounds. Returns true when it's over.
		/// </summary>
		private static bool BarrageTick(NPC core, int t, bool low)
		{
			var src = Shooters(true);
			if (src.Count == 0)
				return true;
			int gap = low ? 14 : 18;
			if (t == 1)
				SoundEngine.PlaySound(SoundID.Zombie100, core.Center);
			int shot = (t - 20) / gap;
			if (t >= 20 && (t - 20) % gap == 0 && shot < src.Count * 3 && ArchUtil.Server)
			{
				NPC s = src[shot % src.Count];
				Player p = RandomFighter(core);
				float at = (p.Center - s.Center).ToRotation() + (shot % 2 == 0 ? 0.05f : -0.05f); // the fans interleave
				for (int i = -2; i <= 2; i++)
					ArchUtil.Shoot(core, s.Center, (at + MathHelper.ToRadians(10f * i)).ToRotationVector2() * (low ? 10.8f : 9f),
						ModContent.ProjectileType<ArchPhantasmalEye>(), 0.4f, p.whoAmI);
			}
			return t >= 20 + gap * src.Count * 3 + 20;
		}

		/// <summary>Server: runs Moon Lord's second attack alongside the first.</summary>
		private void PairTick(NPC core)
		{
			if (pairMove == 0 || !ArchUtil.IsArch(core))
				return;
			if (pairDelay > 0)
			{
				pairDelay--;
				return;
			}
			pairT++;
			if (pairMove == MlBarrage)
			{
				// The pair runs only on the server, so tell the players to play the Barrage's roar themselves.
				if (pairT == 1 && Main.netMode == NetmodeID.Server)
				{
					ModPacket pk = Mod.GetPacket();
					pk.Write((byte)RPGLeveling.MessageType.MoonRoar);
					pk.Write(core.Center.X);
					pk.Write(core.Center.Y);
					pk.Send();
				}
				if (BarrageTick(core, pairT, MoonLow(core)))
					pairMove = 0;
				return;
			}
			ArchUtil.Shoot(core, core.Center, Vector2.Zero, ModContent.ProjectileType<ArchGravityWell>(), 0.4f, MoonLow(core) ? 1f : 0f);
			pairMove = 0;
		}

		/// <summary>
		/// True Eye Triangle: the eyes take places 12 tiles around one player, hover 1.5 s, then each fires 3 quick aimed
		/// shots 0.5 s apart, the aim locked 0.22 s before each (Damar slowed them from 0.42 s).
		/// </summary>
		private static void TriangleEye(NPC eye, NPC core, ArchMoves m)
		{
			var eyes = TrueEyes();
			int slot = Math.Max(0, eyes.IndexOf(eye)) % 3;
			Player p = ArchUtil.TargetOf(core, m.Tgt);
			Vector2 place = p.Center + (-MathHelper.PiOver2 + slot * MathHelper.TwoPi / 3f).ToRotationVector2() * 12f * 16f;
			if (m.T == 1)
				SoundEngine.PlaySound(SoundID.Zombie102, eye.Center);
			ArchUtil.Fly(eye, place, 20f, 8f);
			eye.rotation = (p.Center - eye.Center).ToRotation();
			int t = m.T - 90;
			if (t < 0 || t >= 90)
				return;
			if (t % 30 == 17)
			{
				// The aim locks (slightly ahead of where you're going).
				eye.localAI[1] = p.Center.X + p.velocity.X * 6f;
				eye.localAI[2] = p.Center.Y + p.velocity.Y * 6f;
			}
			// Damar (25 Dec): a light telegraph just before each shot, so players he isn't aiming at can see the line coming.
			// It follows the aim for 0.13 s, then sits brighter on the locked line for the last 0.2 s.
			int beat = t % 30;
			if (!Main.dedServ && beat is >= 9 and < 29)
			{
				bool locked = beat >= 17;
				Vector2 at = locked ? new Vector2(eye.localAI[1], eye.localAI[2]) : p.Center + p.velocity * 6f;
				ArchBeamDraw.Add(eye.Center, (at - eye.Center).ToRotation(), 70f * 16f, 2f, new Color(90, 230, 255) * (locked ? 0.4f : 0.18f));
			}
			if (t % 30 == 29)
			{
				SoundEngine.PlaySound(SoundID.Item12, eye.Center);
				if (ArchUtil.Server)
				{
					Vector2 to = new Vector2(eye.localAI[1], eye.localAI[2]) - eye.Center;
					ArchUtil.Shoot(core, eye.Center, Vector2.Normalize(to + new Vector2(0.1f, 0f)) * 18f, ModContent.ProjectileType<ArchPhantasmalEye>(), 0.4f, -1f);
				}
			}
		}
	}
}
