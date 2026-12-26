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
	/// <summary>Batch 3: Queen Slime, The Destroyer, The Twins, Skeletron Prime.</summary>
	public partial class ArchMoves
	{
		public const byte QsRain = 1, QsBounce = 2, QsCourt = 3;
		public const byte DsLattice = 1, DsRail = 2, DsSever = 3, DsRing = 4;
		public const byte TwCross = 1, TwPincer = 2, TwVenge = 3;
		public const byte PrMelt = 1, PrHunt = 1; // PrHunt is an arm's move

		// Server only.
		private bool vengeful;
		private int armWait, roundRest = -1;
		private readonly List<int> armQueue = new();

		private static bool AppliesBatch3(int type) => type is NPCID.QueenSlimeBoss or NPCID.TheDestroyer or NPCID.TheDestroyerBody
			or NPCID.TheDestroyerTail or NPCID.Retinazer or NPCID.Spazmatism or NPCID.SkeletronPrime or NPCID.PrimeCannon
			or NPCID.PrimeLaser or NPCID.PrimeSaw or NPCID.PrimeVice || AppliesBatch4(type);

		private static bool IsTwin(int type) => type is NPCID.Retinazer or NPCID.Spazmatism;
		private static bool IsPrimeArm(int type) => type is NPCID.PrimeCannon or NPCID.PrimeLaser or NPCID.PrimeSaw or NPCID.PrimeVice;

		/// <summary>Parts: the Destroyer's body, the Twin that follows the other's move, Prime's arms.</summary>
		private bool PartAI3(NPC npc, out bool result)
		{
			result = true;
			if (npc.type is NPCID.TheDestroyerBody or NPCID.TheDestroyerTail)
			{
				NPC head = DestroyerHead(npc);
				if (head != null && Holding(head))
					npc.dontTakeDamage = true;
				if (head != null && DronesOut(head))
					npc.localAI[0] = 0f; // its own lasers wait while the drones fire
				// It is 65% longer (Damar, 25 Dec), so 2 in 5 segments carry no laser and no Probe: the total stays the same.
				if (npc.type == NPCID.TheDestroyerBody && npc.whoAmI % 5 < 2 && head != null && ArchUtil.IsArch(head))
				{
					npc.localAI[0] = 0f;
					npc.ai[2] = 1f;
				}
				return true;
			}
			if (IsTwin(npc.type))
			{
				NPC ctrl = TwinController();
				if (ctrl == null || ctrl.whoAmI == npc.whoAmI)
					return false; // the controller takes the normal boss path
				ArchMoves m = ctrl.GetGlobalNPC<ArchMoves>();
				if (m.Move is not (TwCross or TwPincer))
				{
					if (ArchUtil.IsArch(npc))
						TwinMechPre(npc);
					return true;
				}
				TwinAct(npc, m);
				result = false;
				return true;
			}
			if (IsPrimeArm(npc.type))
			{
				NPC head = PrimeHead(npc);
				if (head == null || !ArchUtil.IsArch(head) || Move != PrHunt)
					return true;
				T++;
				ArmHunt(npc, head);
				result = false;
				return true;
			}
			return PartAI4(npc, out result);
		}

		private void DecideBatch3(NPC npc)
		{
			switch (npc.type)
			{
				case NPCID.QueenSlimeBoss: QueenSlimeDecide(npc); break;
				case NPCID.TheDestroyer: DestroyerDecide(npc); break;
				case NPCID.Retinazer:
				case NPCID.Spazmatism: TwinsDecide(npc); break;
				case NPCID.SkeletronPrime: PrimeDecide(npc); break;
				default: DecideBatch4(npc); break;
			}
		}

		private bool MoveBatch3(NPC npc)
		{
			switch (npc.type)
			{
				case NPCID.QueenSlimeBoss: QueenSlimeMove(npc); return false;
				case NPCID.TheDestroyer: return DestroyerMove(npc);
				case NPCID.Retinazer:
				case NPCID.Spazmatism:
					if (Move == TwVenge)
						VengeMove(npc);
					else
						TwinAct(npc, this);
					return false;
				case NPCID.SkeletronPrime: MeltMove(npc); return false;
				default: return MoveBatch4(npc);
			}
		}

		/// <summary>Server only.</summary>
		private void PostAIBatch3(NPC npc)
		{
			if (!ArchUtil.IsArch(npc))
			{
				PostAIBatch4(npc);
				return;
			}
			switch (npc.type)
			{
				case NPCID.TheDestroyer: DestroyerTick(npc); break;
				case NPCID.Retinazer:
				case NPCID.Spazmatism: TwinTick(npc); break;
				case NPCID.SkeletronPrime: BarrageTick(npc); break;
				default: PostAIBatch4(npc); break;
			}
		}

		private void OnKillBatch3(NPC npc)
		{
			// Vengeance: when one Twin dies, the other is furious.
			if (!IsTwin(npc.type) || !ArchUtil.IsArch(npc) || !ArchUtil.Server)
				return;
			NPC other = OtherTwin(npc);
			if (other == null)
				return;
			ArchMoves m = other.GetGlobalNPC<ArchMoves>();
			m.vengeful = true;
			m.cd4 = ArchUtil.Secs(3f);
			m.Start(other, TwVenge, ArchUtil.TargetOf(other).whoAmI);
		}

		public override bool CanHitPlayer(NPC npc, Player target, ref int cooldownSlot)
		{
			// Queen Slime can't hurt anyone while she's off screen for Crystal Rain.
			if (npc.type == NPCID.QueenSlimeBoss && Move == QsRain && npc.alpha > 200)
				return false;
			return true;
		}

		public override bool CheckDead(NPC npc)
		{
			// The Empress can't die before Last Light is over, whatever hurt her (damage over time included).
			if (EmpressHolds(npc))
			{
				npc.life = 1;
				npc.netUpdate = true;
				return false;
			}
			// The Destroyer can't die while a small worm is left: it holds on with 1 life and can't be hurt.
			if (npc.type is NPCID.TheDestroyer or NPCID.TheDestroyerBody or NPCID.TheDestroyerTail)
			{
				NPC head = npc.type == NPCID.TheDestroyer ? npc : DestroyerHead(npc);
				if (head != null && ArchUtil.IsArch(head) && MiniWorms(head) > 0)
				{
					head.life = 1;
					npc.life = 1;
					head.dontTakeDamage = true;
					head.netUpdate = true;
					return false;
				}
			}
			return true;
		}

		// ───────────────────────────── Queen Slime ─────────────────────────────

		private const int QsLeap = 60, QsBurst1 = 102, QsShift = 138, QsBurst2 = 180, QsMark = 222, QsEnd = 270;
		private const int QsCrouch = 30, QsLeg = 48;

		private static bool Winged(NPC npc) => ArchUtil.LifeFrac(npc) <= 0.5f;

		private void QueenSlimeDecide(NPC npc)
		{
			if (!cdReady)
			{
				cdReady = true;
				cd1 = ArchUtil.Cd(npc, 3);
				cd2 = ArchUtil.Cd(npc, 7);
				cd3 = ArchUtil.Cd(npc, 2);
			}
			cd1--;
			cd2--;
			if (Winged(npc))
				cd3--;
			float low = ArchUtil.Low(npc, 100f, 25f);
			var all = ArchUtil.Fighters(npc.Center);
			Player p = all.Count > 0 ? all[Main.rand.Next(all.Count)] : ArchUtil.TargetOf(npc);
			if (Winged(npc) && cd3 <= 0)
			{
				// Heavenly Court: 3 slimes plus 2 per player line up above you and dive one by one.
				cd3 = ArchUtil.Cd(npc, MathHelper.Lerp(11f, 7f, ArchUtil.Low(npc, 50f, 25f)));
				int n = 3 + 2 * Math.Max(1, all.Count);
				Start(npc, QsCourt, p.whoAmI);
				E = n;
				for (int j = 0; j < n; j++)
				{
					Player f = all.Count > 0 ? all[j % all.Count] : p;
					ArchUtil.Spawn(npc, npc.Center, ModContent.NPCType<ArchCourtCrystal>(), npc.whoAmI, j, n, f.whoAmI);
				}
				return;
			}
			if (cd1 <= 0)
			{
				// Crystal Rain: every 10 s, down to 6 s at 25% life.
				cd1 = ArchUtil.Cd(npc, MathHelper.Lerp(10f, 6f, low));
				Start(npc, QsRain, p.whoAmI);
				float side = Main.rand.NextBool() ? -1f : 1f;
				float c0 = p.Center.X + side * Main.rand.NextFloat(6f, 17f) * 16f;
				float c1 = c0 + (c0 < p.Center.X ? 1f : -1f) * 40f * 16f;
				Spots[0] = new Vector2(c0, p.Center.Y);
				Spots[1] = new Vector2(c1, p.Center.Y);
				SpotCount = 2;
				A = p.Center;
				return;
			}
			if (!Winged(npc) && cd2 <= 0)
			{
				// Royal Bounce (phase 1 only): 4 bounces at where you're heading.
				cd2 = ArchUtil.Cd(npc, MathHelper.Lerp(9f, 5f, low));
				Start(npc, QsBounce, p.whoAmI);
				D = Main.rand.Next(Math.Max(1, all.Count));
			}
		}

		/// <summary>Inside one of Crystal Rain's two safe columns (5 tiles wide, plus a little room for the crystal).</summary>
		private bool InRainSafe(float x)
		{
			for (int i = 0; i < 2; i++)
				if (Math.Abs(x - Spots[i].X) < 3.4f * 16f)
					return true;
			return false;
		}

		private void QueenSlimeMove(NPC npc)
		{
			Player p = ArchUtil.TargetOf(npc, Tgt);
			npc.noGravity = true;
			npc.noTileCollide = true;
			switch (Move)
			{
				case QsRain:
					if (T == 1)
						SoundEngine.PlaySound(SoundID.Item154, npc.Center);
					if (T < QsLeap)
					{
						npc.velocity = new Vector2(0f, -22f);
						npc.alpha = Math.Min(255, npc.alpha + 9);
						npc.dontTakeDamage = npc.alpha > 200;
					}
					else if (T < QsBurst2)
					{
						npc.velocity = Vector2.Zero;
						npc.Center = new Vector2(A.X, A.Y - 60f * 16f);
					}
					// Gel dust falls where the safe columns are, before each burst.
					if (!Main.dedServ && (T < QsLeap || T is >= QsBurst1 and < QsShift))
						for (int i = 0; i < 2; i++)
							ArchUtil.Dust(new Vector2(Spots[i].X + Main.rand.NextFloat(-2.2f, 2.2f) * 16f, Main.LocalPlayer.Center.Y - Main.rand.NextFloat(4f, 26f) * 16f),
								i == 0 ? DustID.PinkCrystalShard : DustID.BlueCrystalShard, new Vector2(0f, 3f), 1.1f);
					if (T == QsBurst1 && ArchUtil.Server)
					{
						// The safe columns move.
						for (int i = 0; i < 2; i++)
							Spots[i].X += (Main.rand.NextBool() ? -1f : 1f) * Main.rand.NextFloat(7f, 11f) * 16f;
						npc.netUpdate = true;
					}
					if ((T is >= QsLeap and < QsBurst1 || T is >= QsShift and < QsBurst2) && (T - QsLeap) % 8 == 0)
					{
						if (T == QsLeap || T == QsShift)
							SoundEngine.PlaySound(SoundID.Item101, p.Center);
						if (ArchUtil.Server)
						{
							int type = ModContent.ProjectileType<ArchShard>();
							float top = p.Center.Y - 34f * 16f;
							for (float x = A.X - 60f * 16f + Main.rand.NextFloat(48f); x < A.X + 60f * 16f; x += 48f)
								if (!InRainSafe(x))
									ArchUtil.Shoot(npc, new Vector2(x + Main.rand.NextFloat(-10f, 10f), top - Main.rand.NextFloat(40f)), new Vector2(0f, 14f), type, 0.35f, 150f);
						}
					}
					if (T == QsBurst2 && ArchUtil.Server)
					{
						// The slam: she'll come down where this player stands now.
						float x = p.Center.X;
						Spots[2] = new Vector2(x, GroundBelow(new Vector2(x, p.Center.Y - 8f)));
						SpotCount = 3;
						npc.netUpdate = true;
					}
					if (T is >= QsBurst2 and < QsMark)
					{
						npc.velocity = Vector2.Zero;
						npc.Center = new Vector2(Spots[2].X, Spots[2].Y - 40f * 16f);
						if (!Main.dedServ)
							for (int i = 0; i < 2; i++)
								ArchUtil.Dust(new Vector2(Spots[2].X + Main.rand.NextFloat(-3f, 3f) * 16f, Spots[2].Y - Main.rand.NextFloat(2f, 30f) * 16f),
									DustID.PinkCrystalShard, new Vector2(0f, 8f), 1.2f);
					}
					if (T >= QsMark)
					{
						npc.alpha = 0;
						npc.dontTakeDamage = false;
						npc.velocity = Vector2.Zero;
						if (npc.Bottom.Y < Spots[2].Y)
						{
							if (npc.Bottom.Y + 26f >= Spots[2].Y)
							{
								npc.Bottom = new Vector2(Spots[2].X, Spots[2].Y);
								SoundEngine.PlaySound(SoundID.Item14, npc.Bottom);
								ArchUtil.Poof(npc.Bottom, DustID.PinkCrystalShard, 30, 8f);
							}
							else
								npc.velocity = new Vector2(0f, 26f);
						}
					}
					if (T >= QsEnd && ArchUtil.Server)
					{
						npc.noGravity = false;
						npc.noTileCollide = false;
						End(npc);
					}
					break;

				case QsBounce:
				{
					if (T == 1)
						SoundEngine.PlaySound(SoundID.NPCHit1, npc.Center);
					if (T < QsCrouch)
					{
						npc.velocity *= 0.8f;
						break;
					}
					int leg = (T - QsCrouch) / QsLeg, t = (T - QsCrouch) % QsLeg;
					if (leg >= 4)
					{
						if (ArchUtil.Server)
						{
							npc.noGravity = false;
							npc.noTileCollide = false;
							End(npc);
						}
						break;
					}
					if (t == 0 && ArchUtil.Server)
					{
						var all = ArchUtil.Fighters(npc.Center);
						Player f = all.Count > 0 ? all[((int)D + leg) % all.Count] : p;
						float x = f.Center.X + f.velocity.X * QsLeg * 0.7f;
						Spots[0] = npc.Bottom;
						Spots[1] = new Vector2(x, GroundBelow(new Vector2(x, f.Center.Y - 8f)));
						SpotCount = 2;
						npc.netUpdate = true;
					}
					// A 16-tile-high arc from where she was to where you're heading.
					float k = (t + 1) / (float)QsLeg;
					npc.Bottom = Vector2.Lerp(Spots[0], Spots[1], k) - new Vector2(0f, 4f * 16f * 16f * k * (1f - k));
					npc.velocity = Vector2.Zero;
					if (t == QsLeg - 1)
					{
						// Shards along the ground and up at 45 degrees.
						SoundEngine.PlaySound(SoundID.Item154, npc.Bottom);
						ArchUtil.Poof(npc.Bottom, DustID.PinkCrystalShard, 16, 6f);
						if (ArchUtil.Server)
							foreach (float n in new[] { 0.03f, MathHelper.PiOver4, 3f * MathHelper.PiOver4, MathHelper.Pi - 0.03f })
								ArchUtil.Shoot(npc, npc.Bottom + new Vector2((float)Math.Cos(n) * 30f, -12f - (float)Math.Sin(n) * 24f),
									new Vector2((float)Math.Cos(n), -(float)Math.Sin(n)) * 8.3f, ModContent.ProjectileType<ArchShard>(), 0.35f, 108f);
					}
					break;
				}

				case QsCourt:
					if (T == 1)
						SoundEngine.PlaySound(SoundID.Item155, npc.Center);
					ArchUtil.Fly(npc, p.Center + new Vector2(0f, -15f * 16f), 7f, 20f);
					if (T >= ArchCourtCrystal.Go(0) + 24 * (int)E + 40 && ArchUtil.Server)
						End(npc);
					break;
			}
		}

		// ───────────────────────────── The Destroyer ─────────────────────────────

		private static NPC DestroyerHead(NPC seg)
		{
			int h = seg.realLife;
			return h >= 0 && h < Main.maxNPCs && Main.npc[h].active && Main.npc[h].type == NPCID.TheDestroyer ? Main.npc[h] : null;
		}

		public static int MiniWorms(NPC head) => CountMinions(ModContent.NPCType<ArchMiniWorm>(), head.whoAmI, 0);

		/// <summary>Out of life with a small worm left: it holds on and can't be hurt.</summary>
		public static bool Holding(NPC head) => head.life <= 1 && MiniWorms(head) > 0;

		private void DestroyerDecide(NPC npc)
		{
			if (Holding(npc))
				return;
			if (!cdReady)
			{
				cdReady = true;
				cd1 = ArchUtil.Cd(npc, 2.5f);
				cd2 = ArchUtil.Cd(npc, 7);
				cd3 = ArchUtil.Cd(npc, 1);
				cd4 = ArchUtil.Cd(npc, 10);
			}
			cd1--;
			cd2--;
			cd4--;
			float life = ArchUtil.LifeFrac(npc);
			if (life <= 0.35f)
				cd3--;
			float low = ArchUtil.Low(npc, 100f, 25f);
			var all = ArchUtil.Fighters(npc.Center);
			int cap = 8 + 2 * (Math.Max(1, all.Count) - 1);
			if (life <= 0.35f && cd3 <= 0 && MiniWorms(npc) < cap)
			{
				// Severed Segments: from 35% life, every 10 s (8 s under 15%). Pieces break off away from players.
				cd3 = ArchUtil.Cd(npc, life < 0.15f ? 8f : 10f);
				var segs = new List<NPC>();
				foreach (NPC s in Main.ActiveNPCs)
					if (s.type == NPCID.TheDestroyerBody && s.realLife == npc.whoAmI && all.TrueForAll(f => f.Distance(s.Center) > 9f * 16f))
						segs.Add(s);
				int n = Math.Min(4, cap - MiniWorms(npc));
				if (n <= 0 || segs.Count == 0)
					return;
				Start(npc, DsSever, ArchUtil.TargetOf(npc).whoAmI);
				for (int i = 0; i < n; i++)
					Spots[i] = new Vector2(segs[(int)((i + 0.5f) * segs.Count / n)].whoAmI, 0f);
				SpotCount = (byte)n;
				return;
			}
			if (cd4 <= 0)
			{
				// Drone Ring (Damar, 25 Dec): every 16 s, down to 11 s at 25% life.
				cd4 = ArchUtil.Cd(npc, MathHelper.Lerp(16f, 11f, low));
				Start(npc, DsRing, RandomFighter(npc).whoAmI);
				bool late = life <= 0.35f;
				int waves = late ? 8 : 6;
				int gap = ArchUtil.Secs(ArchUtil.IsTempered(npc) ? 0.85f : 0.65f);
				E = ArchDrone.FormTime + waves * gap + 20;
				int info = ArchDrone.Pack(gap, waves, late ? 6 : 4, Main.rand.Next(ArchDrone.Count));
				Player ringed = Main.player[Tgt];
				for (int i = 0; i < ArchDrone.Count; i++)
					ArchUtil.Shoot(npc, ringed.Center + ArchDrone.Offset(i, 0), Vector2.Zero, ModContent.ProjectileType<ArchDrone>(), 0.25f, Tgt, i, info);
				return;
			}
			if (cd2 <= 0)
			{
				// Rail Charge: needs room, so it waits until it's at least 24 tiles from its target.
				Player p = all.Count > 0 ? all[Main.rand.Next(all.Count)] : ArchUtil.TargetOf(npc);
				if (p.Distance(npc.Center) < 24f * 16f)
					return;
				cd2 = ArchUtil.Cd(npc, MathHelper.Lerp(12f, 7f, low));
				Start(npc, DsRail, p.whoAmI);
				return;
			}
			if (cd1 <= 0 && life <= LatticeBelow)
			{
				// Laser Lattice: from 75% life (Damar, 26 Dec), every 9 s, down to 5 s at 25% life.
				cd1 = ArchUtil.Cd(npc, MathHelper.Lerp(9f, 5f, low));
				Player aim = RandomFighter(npc);
				Start(npc, DsLattice, aim.whoAmI);
				A = aim.Center;
				D = Main.rand.Next(16); // whose turn it is first
				E = LatticeWaves(life);
				SpotCount = 0;
			}
		}

		private bool DestroyerMove(NPC npc)
		{
			Player p = ArchUtil.TargetOf(npc, Tgt);
			switch (Move)
			{
				case DsLattice:
					LatticeStep(npc, p);
					return false;

				case DsRing:
				{
					if (T == 1)
						SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.4f }, p.Center);
					CircleAway(npc, p);
					if ((T >= E || !p.active || p.dead) && ArchUtil.Server)
						End(npc);
					return false;
				}

				case DsRail:
					if (T == 1)
						SoundEngine.PlaySound(SoundID.Roar, npc.Center);
					if (T < 30)
						npc.velocity *= 0.9f;
					else if (T == 30)
						npc.velocity = Vector2.Normalize(p.Center - npc.Center + new Vector2(0.1f, 0f)) * 24f;
					else if (T < 69)
						npc.velocity = ArchShuriken.Turn(npc.velocity, p.Center - npc.Center, MathHelper.ToRadians(1.5f));
					npc.rotation = npc.velocity.ToRotation() + MathHelper.PiOver2;
					if (T >= 108 && ArchUtil.Server)
						End(npc);
					return false;

				case DsSever:
					if (T == 1)
						SoundEngine.PlaySound(SoundID.NPCHit4, npc.Center);
					for (int i = 0; i < SpotCount; i++)
					{
						int w = (int)Spots[i].X;
						if (w < 0 || w >= Main.maxNPCs || !Main.npc[w].active)
							continue;
						if (!Main.dedServ && Main.rand.NextBool(2))
							ArchUtil.Dust(Main.npc[w].Center, DustID.Torch, Main.rand.NextVector2Circular(5f, 5f), 1.4f);
						if (T == 36 && ArchUtil.Server)
						{
							var all = ArchUtil.Fighters(npc.Center);
							Player f = all.Count > 0 ? all[Main.rand.Next(all.Count)] : p;
							ArchUtil.Spawn(npc, Main.npc[w].Center, ModContent.NPCType<ArchMiniWorm>(), npc.whoAmI, f.whoAmI);
						}
					}
					if (T >= 40 && ArchUtil.Server)
						End(npc);
					return true;
			}
			return true;
		}

		private void DestroyerTick(NPC npc)
		{
			if (npc.life > 1 || !npc.dontTakeDamage)
				return;
			if (MiniWorms(npc) > 0)
			{
				npc.velocity *= 0.97f; // it slows while it waits
				return;
			}
			// The last small worm is gone: now it dies.
			npc.dontTakeDamage = false;
			npc.StrikeInstantKill();
		}

		// ───────────────────────────── The Twins ─────────────────────────────

		private static NPC OtherTwin(NPC twin)
		{
			int want = twin.type == NPCID.Retinazer ? NPCID.Spazmatism : NPCID.Retinazer;
			foreach (NPC n in Main.ActiveNPCs)
				if (n.type == want && n.life > 0)
					return n;
			return null;
		}

		/// <summary>Retinazer runs the shared moves while it's alive, Spazmatism otherwise.</summary>
		private static NPC TwinController()
		{
			NPC spaz = null;
			foreach (NPC n in Main.ActiveNPCs)
			{
				if (n.type == NPCID.Retinazer && n.life > 0 && ArchUtil.IsArch(n))
					return n;
				if (n.type == NPCID.Spazmatism && n.life > 0 && ArchUtil.IsArch(n))
					spaz = n;
			}
			return spaz;
		}

		private static bool BothUnder(NPC a, NPC b, float frac) => ArchUtil.LifeFrac(a) <= frac && ArchUtil.LifeFrac(b) <= frac;

		private void TwinsDecide(NPC npc)
		{
			NPC other = OtherTwin(npc);
			if (other == null || vengeful)
				return; // alone: its own attacks plus the borrowed one
			if (!cdReady)
			{
				cdReady = true;
				cd1 = ArchUtil.Cd(npc, 3);
				cd2 = ArchUtil.Cd(npc, 8);
			}
			cd1--;
			cd2--;
			bool late = BothUnder(npc, other, MechFinalAt), mech = BothUnder(npc, other, MechAt);
			var all = ArchUtil.Fighters(npc.Center);
			if (cd1 <= 0)
			{
				// Crossfire: every 12 s, 10 s once both are mechanical, 8 s once both are at 40% life.
				cd1 = ArchUtil.Cd(npc, late ? 8f : mech ? 10f : 12f);
				Player p = all.Count > 0 ? all[Main.rand.Next(all.Count)] : ArchUtil.TargetOf(npc);
				Start(npc, TwCross, p.whoAmI);
				NPC ret = npc.type == NPCID.Retinazer ? npc : other;
				NPC spaz = ret == npc ? other : npc;
				D = ret.Center.X < spaz.Center.X ? -1f : 1f; // Retinazer's side of the player
				E = Main.rand.NextBool() ? -1f : 1f; // which way the beam sweeps
				return;
			}
			if (cd2 <= 0)
			{
				// Pincer Dash: every 10 s, 8 s once both are mechanical, 6 s once both are at 40% life.
				cd2 = ArchUtil.Cd(npc, late ? 6f : mech ? 8f : 10f);
				int n = Main.rand.Next(Math.Max(1, all.Count));
				Player a = all.Count > 0 ? all[n % all.Count] : ArchUtil.TargetOf(npc);
				Player b = all.Count > 0 ? all[(n + 1) % all.Count] : a;
				Start(npc, TwPincer, a.whoAmI);
				Spots[0] = new Vector2(a.whoAmI, b.whoAmI); // Retinazer's player, Spazmatism's player
				SpotCount = 1;
			}
		}

		/// <summary>One Twin's part of a shared move. <paramref name="m"/> is the controller's state.</summary>
		private static void TwinAct(NPC npc, ArchMoves m)
		{
			bool ret = npc.type == NPCID.Retinazer;
			bool own = m == npc.GetGlobalNPC<ArchMoves>();
			int T = m.T;
			if (m.Move == TwCross)
			{
				Player p = ArchUtil.TargetOf(npc, m.Tgt);
				float side = ret ? m.D : -m.D;
				if (T == 1)
					SoundEngine.PlaySound(ret ? SoundID.Item13 : SoundID.Item34, npc.Center);
				// 0.9 s to take sides, 20 tiles each way; then the aim locks for 0.7 s.
				if (T < 54)
				{
					ArchUtil.Fly(npc, p.Center + new Vector2(side * 20f * 16f, 0f), 18f, 8f);
					if (own)
						m.A = p.Center;
				}
				else
					npc.velocity *= 0.8f;
				float baseAngle = (m.A - npc.Center).ToRotation();
				// Damar (24 Dec): wider sweep, 45 degrees either side (was 30); Retinazer shows a thin aiming line while locked.
				float sweep = MathHelper.Lerp(-MathHelper.ToRadians(45f), MathHelper.ToRadians(45f), MathHelper.Clamp((T - 96) / 72f, 0f, 1f));
				float angle = baseAngle + sweep * (ret ? m.E : -m.E);
				npc.rotation = angle - MathHelper.PiOver2;
				// 1.2 s of sweep; the flames last 0.3 s longer.
				if (ret && T >= 54 && T < 96)
					ArchBeamDraw.Add(npc.Center, angle, 31f * 16f, 2.5f, new Color(255, 40, 40) * (0.25f + 0.4f * (T - 54) / 42f));
				if (T >= 96 && T < 168 + (ret ? 0 : 18))
				{
					if (ret)
						CrossBeam(npc, angle);
					else
						CrossFlames(npc, angle);
				}
				if (T >= 186 && own && ArchUtil.Server)
					m.End(npc);
				return;
			}
			if (m.Move == TwPincer)
			{
				int who = (int)(ret ? m.Spots[0].X : m.Spots[0].Y);
				Player p = ArchUtil.TargetOf(npc, who);
				float side = ret ? -1f : 1f;
				if (T == 1)
					SoundEngine.PlaySound(SoundID.Roar, npc.Center);
				int k = T < 42 ? -1 : (T - 42) / 69, t = T < 42 ? T : (T - 42) % 69;
				if (k >= 3)
				{
					if (own && ArchUtil.Server)
						m.End(npc);
					return;
				}
				bool dashing = k >= 0 && t < 33;
				if (dashing)
				{
					if (t == 0)
					{
						npc.velocity = Vector2.Normalize(p.Center - npc.Center + new Vector2(0.1f, 0f)) * 16.6f;
						npc.netUpdate = true;
					}
				}
				else
					ArchUtil.Fly(npc, p.Center + new Vector2(side * 18f * 16f, -4f * 16f), 14f, 10f); // back off to its side
				npc.rotation = (dashing ? npc.velocity.ToRotation() : (p.Center - npc.Center).ToRotation()) - MathHelper.PiOver2;
			}
		}

		/// <summary>Retinazer's sweeping beam, 31 tiles long, shown in dust.</summary>
		private static void CrossBeam(NPC npc, float angle)
		{
			if (Main.dedServ)
				return;
			Vector2 dir = angle.ToRotationVector2();
			const float len = 31f * 16f;
			ArchBeamDraw.Add(npc.Center, angle, len, 30f, new Color(255, 45, 45)); // Damar (24 Dec): a real laser
			for (int i = 0; i < 2; i++)
				ArchUtil.Dust(npc.Center + dir * Main.rand.NextFloat(20f, len), DustID.RedTorch, Vector2.Zero, 1.2f);
			Vector2 to = Main.LocalPlayer.Center - npc.Center;
			float along = Vector2.Dot(to, dir);
			if (along > 0f && along < len && Math.Abs(dir.X * to.Y - dir.Y * to.X) < 22f)
				ArchUtil.HurtLocal(npc, 0.6f, npc.Center);
		}

		/// <summary>Spazmatism's cone of cursed flames: 30 degrees wide, 22 tiles long.</summary>
		private static void CrossFlames(NPC npc, float angle)
		{
			if (Main.dedServ)
				return;
			const float reach = 22f * 16f;
			for (int i = 0; i < 5; i++)
			{
				float a = angle + Main.rand.NextFloat(-0.26f, 0.26f);
				ArchUtil.Dust(npc.Center + a.ToRotationVector2() * 20f, DustID.CursedTorch, a.ToRotationVector2() * Main.rand.NextFloat(10f, 16f), 2f);
			}
			Vector2 to = Main.LocalPlayer.Center - npc.Center;
			if (to.Length() < reach && ArchUtil.AngleDiff(to.ToRotation(), angle) < MathHelper.ToRadians(15f))
				ArchUtil.HurtLocal(npc, 0.5f, npc.Center, BuffID.CursedInferno, 180);
		}

		// Damar (26 Dec): the Twins turn mechanical at 75% life. They keep their first-phase attacks, but more aggressively,
		// until 40% life, where the game's own mechanical attacks take over as before.
		public const float MechAt = 0.75f, MechFinalAt = 0.4f;
		private const float MechPace = 1.5f, MechDash = 1.25f;

		/// <summary>This Twin has reached its last stage. It stays there even if it heals.</summary>
		private bool mechFinal;
		private bool mechActive;
		private float mechHover, mechShot, mechState;

		/// <summary>One of the Twins is spinning into its mechanical form: no shared move starts meanwhile.</summary>
		private static bool TwinsChanging(NPC npc)
		{
			if (!IsTwin(npc.type))
				return false;
			NPC other = OtherTwin(npc);
			return npc.ai[0] is 1f or 2f || other != null && other.ai[0] is 1f or 2f;
		}

		/// <summary>
		/// Before the game's own AI: starts the change at 75% life, and between 75% and 40% has the mechanical Twin
		/// run its first-phase pattern. ai[0] is put back right after, so it looks and counts as mechanical everywhere else.
		/// </summary>
		private void TwinMechPre(NPC npc)
		{
			mechActive = false;
			if (!IsTwin(npc.type) || NPC.IsMechQueenUp)
				return;
			if (npc.ai[0] == 0f)
			{
				if (ArchUtil.Server && npc.life < npc.lifeMax * (double)MechAt)
				{
					npc.ai[0] = 1f;
					npc.ai[1] = npc.ai[2] = npc.ai[3] = 0f;
					npc.netUpdate = true;
				}
				return;
			}
			if (npc.ai[0] != 3f || mechFinal)
				return;
			if (npc.life < npc.lifeMax * (double)MechFinalAt)
			{
				if (ArchUtil.Server)
				{
					mechFinal = true;
					npc.ai[1] = npc.ai[2] = npc.ai[3] = 0f;
					npc.netUpdate = true;
				}
				return;
			}
			mechActive = true;
			mechState = npc.ai[1];
			mechHover = npc.ai[2];
			mechShot = npc.ai[3];
			npc.ai[0] = 0f;
		}

		/// <summary>After the game's AI: back to mechanical, with attacks 50% faster and dashes 25% faster.</summary>
		private void TwinMechPost(NPC npc)
		{
			if (!mechActive)
				return;
			mechActive = false;
			npc.ai[0] = 3f;
			npc.damage = (int)(npc.defDamage * 1.5);
			npc.defense = npc.defDefense + (npc.type == NPCID.Retinazer ? 10 : 18);
			npc.HitSound = SoundID.NPCHit4;
			if (mechState == 1f && npc.ai[1] == 2f)
				npc.velocity *= MechDash; // a dash just started
			if (npc.ai[1] != mechState)
				return;
			if (npc.ai[2] > mechHover)
				npc.ai[2] += (npc.ai[2] - mechHover) * (MechPace - 1f);
			if (npc.ai[1] == 0f && npc.ai[3] > mechShot)
				npc.ai[3] += (npc.ai[3] - mechShot) * (MechPace - 1f);
		}

		private void VengeMove(NPC npc)
		{
			// The survivor roars for 0.9 s and can't be hurt meanwhile, then heals 33%.
			if (T == 1)
				SoundEngine.PlaySound(SoundID.Roar, npc.Center);
			npc.velocity *= 0.9f;
			npc.dontTakeDamage = T < 54;
			if (T >= 54 && ArchUtil.Server)
			{
				int heal = npc.lifeMax / 3;
				npc.life = Math.Min(npc.lifeMax, npc.life + heal);
				npc.HealEffect(heal);
				End(npc);
			}
		}

		private void TwinTick(NPC npc)
		{
			NPC other = OtherTwin(npc);
			if (other != null && !vengeful)
			{
				// The leash (Damar): never more than 50 tiles apart, pulling back from 40.
				float d = npc.Distance(other.Center);
				if (d > 50f * 16f)
				{
					npc.Center = other.Center + Vector2.Normalize(npc.Center - other.Center) * 50f * 16f;
					npc.netUpdate = true;
				}
				else if (d > 40f * 16f)
					npc.velocity += (other.Center - npc.Center).SafeNormalize(Vector2.UnitX) * 0.4f;
				return;
			}
			if (!vengeful || Move != 0)
				return;
			// 25% faster, with its twin's attack added every 3 s.
			npc.position += npc.velocity * 0.25f;
			if (--cd4 > 0)
				return;
			cd4 = ArchUtil.Cd(npc, 3f);
			Player p = ArchUtil.TargetOf(npc);
			float at = (p.Center - npc.Center).ToRotation();
			if (npc.type == NPCID.Retinazer)
			{
				SoundEngine.PlaySound(SoundID.Item34, npc.Center);
				for (int i = 0; i < 5; i++)
					ArchUtil.Shoot(npc, npc.Center, (at + MathHelper.ToRadians(-14f + 7f * i)).ToRotationVector2() * 7f, ProjectileID.EyeFire, 0.3f);
			}
			else
			{
				SoundEngine.PlaySound(SoundID.Item12, npc.Center);
				for (int i = 0; i < 3; i++)
					ArchUtil.Shoot(npc, npc.Center, (at + MathHelper.ToRadians(-8f + 8f * i)).ToRotationVector2() * 10f, ModContent.ProjectileType<ArchBolt>(), 0.3f);
			}
		}

		// ───────────────────────────── Skeletron Prime ─────────────────────────────

		private static NPC PrimeHead(NPC arm)
		{
			int h = (int)arm.ai[1];
			return h >= 0 && h < Main.maxNPCs && Main.npc[h].active && Main.npc[h].type == NPCID.SkeletronPrime ? Main.npc[h] : null;
		}

		private static List<NPC> PrimeArms(NPC head)
		{
			var arms = new List<NPC>();
			foreach (NPC n in Main.ActiveNPCs)
				if (IsPrimeArm(n.type) && (int)n.ai[1] == head.whoAmI)
					arms.Add(n);
			return arms;
		}

		private void PrimeDecide(NPC npc)
		{
			if (cd3 < 0)
				cd3 = ArchUtil.Cd(npc, 1);
			bool can = ArchUtil.LifeFrac(npc) < 0.3f || PrimeArms(npc).Count == 0;
			if (can && --cd3 <= 0)
			{
				// Meltdown: below 30% life (or with no arms left); 5 s between spins.
				cd3 = ArchUtil.Cd(npc, 5f);
				Start(npc, PrMelt, ArchUtil.TargetOf(npc).whoAmI);
			}
		}

		private void MeltMove(NPC npc)
		{
			Player p = ArchUtil.TargetOf(npc, Tgt);
			ArchUtil.Fly(npc, p.Center + new Vector2(0f, -12f * 16f), 5f, 20f);
			if (T == 1)
				SoundEngine.PlaySound(SoundID.Roar, npc.Center);
			if (T < 48)
				return;
			npc.rotation += 0.3f;
			// 12 lasers a second in random directions, one in three aimed at a random player.
			if ((T - 48) % 5 == 0 && ArchUtil.Server)
			{
				var all = ArchUtil.Fighters(npc.Center);
				float a = Main.rand.NextFloat(MathHelper.TwoPi);
				if (Main.rand.NextBool(3) && all.Count > 0)
					a = (all[Main.rand.Next(all.Count)].Center - npc.Center).ToRotation();
				ArchUtil.Shoot(npc, npc.Center, a.ToRotationVector2() * 9f, ModContent.ProjectileType<ArchBolt>(), 0.3f);
			}
			if ((T - 48) % 15 == 0)
				SoundEngine.PlaySound(SoundID.Item12 with { Volume = 0.5f }, npc.Center);
			if (T >= 348 && ArchUtil.Server)
			{
				npc.rotation = 0f;
				End(npc);
			}
		}

		/// <summary>
		/// Arm Barrage (server): his arms come off one at a time and hunt a player for 3 s. In multiplayer there's one
		/// arm out per player, and a player never has two arms on them (Damar).
		/// </summary>
		private void BarrageTick(NPC npc)
		{
			var arms = PrimeArms(npc);
			var all = ArchUtil.Fighters(npc.Center);
			var busy = new HashSet<int>();
			int hunting = 0;
			foreach (NPC a in arms)
			{
				ArchMoves am = a.GetGlobalNPC<ArchMoves>();
				if (am.Move == PrHunt)
				{
					hunting++;
					busy.Add(am.Tgt);
				}
			}
			armQueue.RemoveAll(w => w < 0 || w >= Main.maxNPCs || !Main.npc[w].active || !IsPrimeArm(Main.npc[w].type));
			if (armQueue.Count == 0)
			{
				if (hunting > 0 || arms.Count == 0)
					return;
				// A round is over: rest 8 s at full life, down to 5 s at 25%.
				if (roundRest < 0)
					roundRest = ArchUtil.Cd(npc, MathHelper.Lerp(8f, 5f, ArchUtil.Low(npc, 100f, 25f)));
				if (--roundRest > 0)
					return;
				roundRest = -1;
				foreach (NPC a in arms)
					armQueue.Insert(Main.rand.Next(armQueue.Count + 1), a.whoAmI);
				armWait = 0;
			}
			if (--armWait > 0)
				return;
			int maxOut = Main.netMode == NetmodeID.SinglePlayer ? 1 : Math.Max(1, all.Count);
			if (hunting >= maxOut)
				return;
			var free = all.FindAll(f => !busy.Contains(f.whoAmI));
			if (free.Count == 0)
				return;
			NPC arm = Main.npc[armQueue[0]];
			armQueue.RemoveAt(0);
			Player target = free[Main.rand.Next(free.Count)];
			arm.GetGlobalNPC<ArchMoves>().Start(arm, PrHunt, target.whoAmI);
			arm.localAI[3] = 0f;
			armWait = ArchUtil.Secs(0.2f);
		}

		/// <summary>An arm's hunt: 0.4 s to come off, 2.6 s on its player, then back to the head.</summary>
		private void ArmHunt(NPC arm, NPC head)
		{
			Player p = ArchUtil.TargetOf(arm, Tgt);
			if (T == 1)
			{
				SoundEngine.PlaySound(SoundID.NPCHit4, arm.Center);
				arm.localAI[3] = 0f;
			}
			if (T >= 180)
			{
				ArchUtil.Fly(arm, head.Center, 16f, 8f);
				if ((T >= 210 || arm.Distance(head.Center) < 80f) && ArchUtil.Server)
				{
					End(arm);
					ArchMoves hm = head.GetGlobalNPC<ArchMoves>();
					hm.armWait = Math.Max(hm.armWait, ChainLow(head) ? ChainGap(head) / 2 : ArchUtil.Secs(0.5f)); // 0.5 s before the next arm, sooner below 45% life
				}
				return;
			}
			if (T < 24)
			{
				arm.velocity = Vector2.Normalize(arm.Center - head.Center + new Vector2(0.1f, 0f)) * 6f;
				return;
			}
			switch (arm.type)
			{
				case NPCID.PrimeCannon:
					ArchUtil.Fly(arm, p.Center + new Vector2(Math.Sign(arm.Center.X - p.Center.X + 0.1f) * 10f * 16f, -12f * 16f), 10f, 12f);
					if (T is 42 or 84 or 126)
					{
						SoundEngine.PlaySound(SoundID.Item61, arm.Center);
						if (ArchUtil.Server)
						{
							// Lobbed to land where the player will be in 0.6 s.
							Vector2 to = p.Center + p.velocity * 36f - arm.Center;
							Vector2 v = new Vector2(to.X / 36f, to.Y / 36f - 0.5f * ArchBomb.Gravity * 36f);
							ArchUtil.Shoot(head, arm.Center, v, ModContent.ProjectileType<ArchBomb>(), 0.5f, 36f);
						}
					}
					break;
				case NPCID.PrimeLaser:
				{
					// It circles 13 tiles out and fires a 5-shot fan twice, the aim locked 0.25 s before each.
					float ang = (arm.Center - p.Center).ToRotation() + 0.03f;
					ArchUtil.Fly(arm, p.Center + ang.ToRotationVector2() * 13f * 16f, 12f, 10f);
					if (T is 57 or 123 && ArchUtil.Server)
					{
						A = p.Center;
						arm.netUpdate = true;
					}
					arm.rotation = (A - arm.Center).ToRotation() - MathHelper.PiOver2;
					if (T is 72 or 138)
					{
						SoundEngine.PlaySound(SoundID.Item12, arm.Center);
						if (ArchUtil.Server)
						{
							float at = (A - arm.Center).ToRotation();
							for (int i = -2; i <= 2; i++)
								ArchUtil.Shoot(head, arm.Center, (at + MathHelper.ToRadians(12f * i)).ToRotationVector2() * 11f, ModContent.ProjectileType<ArchBolt>(), 0.3f);
						}
					}
					break;
				}
				case NPCID.PrimeSaw:
				{
					// Three times: wind up 0.46 s, then dash 0.4 s.
					int t = (T - 24) % 52;
					if ((T - 24) / 52 >= 3)
					{
						arm.velocity *= 0.9f;
						break;
					}
					if (t < 28)
					{
						ArchUtil.Fly(arm, p.Center + Vector2.Normalize(arm.Center - p.Center + new Vector2(0.1f, 0f)) * 12f * 16f, 12f, 8f);
						if (t == 21 && ArchUtil.Server)
						{
							A = p.Center;
							arm.netUpdate = true;
						}
						if (t == 1)
							SoundEngine.PlaySound(SoundID.Item22, arm.Center);
					}
					else if (t == 28)
						arm.velocity = Vector2.Normalize(A - arm.Center + new Vector2(0.1f, 0f)) * 16.6f;
					arm.rotation = arm.velocity.ToRotation() - MathHelper.PiOver2;
					break;
				}
				case NPCID.PrimeVice:
				{
					// It chases with real acceleration and grabs you for 0.8 s on contact.
					Vector2 want = Vector2.Normalize(p.Center - arm.Center + new Vector2(0.1f, 0f)) * 6.8f;
					arm.velocity += Vector2.Clamp(want - arm.velocity, new Vector2(-0.29f), new Vector2(0.29f));
					if (!Main.dedServ && arm.localAI[3] == 0f && Main.LocalPlayer.active && !Main.LocalPlayer.dead
						&& Main.LocalPlayer.whoAmI == Tgt && Main.LocalPlayer.Hitbox.Intersects(arm.Hitbox))
					{
						arm.localAI[3] = 1f;
						Main.LocalPlayer.AddBuff(BuffID.Webbed, 48);
						SoundEngine.PlaySound(SoundID.Item37, arm.Center);
					}
					break;
				}
			}
		}
	}
}
