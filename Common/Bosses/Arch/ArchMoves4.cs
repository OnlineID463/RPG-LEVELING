using System;
using Microsoft.Xna.Framework;
using RPGLeveling.Content.Bosses.Arch;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Bosses.Arch
{
	/// <summary>Batch 4: Plantera, Golem, Duke Fishron, Empress of Light.</summary>
	public partial class ArchMoves
	{
		public const byte PlHook = 1, PlSpore = 2;
		public const byte GoFists = 1, GoPillars = 2, GoWave = 3, GoGaze = 4;
		public const byte DuCharge = 1, DuRiptide = 2, DuPrison = 3;
		public const byte EmLance = 1, EmDance = 2, EmMirror = 3, EmDawn = 4, EmLastLight = 5;

		private bool lastLightUsed; // synced, so nobody's own hit kills her too early on their screen
		private int cd5 = -1;

		private static bool AppliesBatch4(int type) => type is NPCID.Plantera or NPCID.PlanterasHook or NPCID.Golem
			or NPCID.GolemHead or NPCID.GolemHeadFree or NPCID.GolemFistLeft or NPCID.GolemFistRight
			or NPCID.DukeFishron or NPCID.HallowBoss || AppliesBatch5(type);

		private static NPC Boss(int index, int type) =>
			index >= 0 && index < Main.maxNPCs && Main.npc[index].active && Main.npc[index].type == type ? Main.npc[index] : null;

		/// <summary>Parts pause while their boss runs one of our moves; Golem's fists and loose head take part.</summary>
		private bool PartAI4(NPC npc, out bool result)
		{
			result = true;
			switch (npc.type)
			{
				case NPCID.PlanterasHook:
				{
					NPC pl = Boss(NPC.plantBoss, NPCID.Plantera);
					if (pl == null || !ArchUtil.IsArch(pl) || pl.GetGlobalNPC<ArchMoves>().Move != PlHook)
						return true;
					result = false; // her own hooks hold still while the move's hooks fly
					return true;
				}
				case NPCID.GolemFistLeft:
				case NPCID.GolemFistRight:
				case NPCID.GolemHead:
				case NPCID.GolemHeadFree:
				{
					NPC g = Boss(NPC.golemBoss, NPCID.Golem);
					if (g == null || !ArchUtil.IsArch(g))
						return true;
					ArchMoves m = g.GetGlobalNPC<ArchMoves>();
					if (m.Move == 0)
						return true;
					if (m.Move == GoFists && npc.type is NPCID.GolemFistLeft or NPCID.GolemFistRight)
						FistPunch(npc, g, m);
					else if (m.Move == GoGaze && npc.type == NPCID.GolemHeadFree)
						GazeHead(npc, m);
					else
						npc.velocity *= 0.9f; // every part pauses while a move runs
					result = false;
					return true;
				}
			}
			return PartAI5(npc, out result);
		}

		private void DecideBatch4(NPC npc)
		{
			switch (npc.type)
			{
				case NPCID.Plantera: PlanteraDecide(npc); break;
				case NPCID.Golem: GolemDecide(npc); break;
				case NPCID.DukeFishron: DukeDecide(npc); break;
				case NPCID.HallowBoss: EmpressDecide(npc); break;
				default: DecideBatch5(npc); break;
			}
		}

		private bool MoveBatch4(NPC npc)
		{
			switch (npc.type)
			{
				case NPCID.Plantera: PlanteraMove(npc); return false;
				case NPCID.Golem: GolemMove(npc); return false;
				case NPCID.DukeFishron: DukeMove(npc); return false;
				case NPCID.HallowBoss: EmpressMove(npc); return false;
				default: return MoveBatch5(npc);
			}
		}

		private void PostAIBatch4(NPC npc) => PostAIBatch5(npc);

		private static Player RandomFighter(NPC npc)
		{
			var all = ArchUtil.Fighters(npc.Center);
			return all.Count > 0 ? all[Main.rand.Next(all.Count)] : ArchUtil.TargetOf(npc);
		}

		/// <summary>A dust-drawn beam that hurts the local player within <paramref name="half"/> px of its line.</summary>
		private static Color BeamColor(int dust) => dust == DustID.Torch ? new Color(255, 150, 40) : new Color(90, 230, 255);

		private static void Beam(NPC owner, Vector2 from, float angle, float len, float half, float share, int dust)
		{
			if (Main.dedServ)
				return;
			Vector2 dir = angle.ToRotationVector2();
			// Damar (24 Dec): a real laser, not a line of dust; a few sparks stay along it.
			ArchBeamDraw.Add(from, angle, len, half * 2f, BeamColor(dust));
			for (int i = 0; i < 3; i++)
				ArchUtil.Dust(from + dir * Main.rand.NextFloat(20f, len), dust, Vector2.Zero, 1.2f);
			Vector2 to = Main.LocalPlayer.Center - from;
			float along = Vector2.Dot(to, dir);
			if (along > 0f && along < len && Math.Abs(dir.X * to.Y - dir.Y * to.X) < half)
				ArchUtil.HurtLocal(owner, share, from);
		}

		// ───────────────────────────── Plantera ─────────────────────────────

		private const int PlHookHold = 37 + 20 + 90;

		private void PlanteraDecide(NPC npc)
		{
			if (!cdReady)
			{
				cdReady = true;
				cd1 = ArchUtil.Cd(npc, 3);
				cd2 = ArchUtil.Cd(npc, 7);
				cd3 = ArchUtil.Cd(npc, 4);
			}
			bool p2 = ArchUtil.LifeFrac(npc) <= 0.5f;
			cd1--;
			cd2--;
			if (p2)
				cd3--;
			var all = ArchUtil.Fighters(npc.Center);
			if (p2 && cd3 <= 0)
			{
				// Overgrowth (phase 2): tentacles break off, chase, then root as turrets (or follow you with no ground).
				cd3 = ArchUtil.Cd(npc, 12f);
				int have = CountMinions(ModContent.NPCType<ArchTentacle>(), npc.whoAmI, 0);
				int n = Math.Min(6 - have, Math.Max(2, all.Count));
				if (n <= 0)
					return;
				SoundEngine.PlaySound(SoundID.NPCDeath1 with { Pitch = -0.5f }, npc.Center);
				for (int i = 0; i < n; i++)
				{
					Player f = all.Count > 0 ? all[i % all.Count] : ArchUtil.TargetOf(npc);
					ArchUtil.Spawn(npc, npc.Center + Main.rand.NextVector2Circular(40f, 40f), ModContent.NPCType<ArchTentacle>(), npc.whoAmI, f.whoAmI);
				}
				return;
			}
			if (cd1 <= 0)
			{
				// Hook Lunge: 3 hooks surround you, then she zooms along the one closest to you.
				cd1 = ArchUtil.Cd(npc, p2 ? 6f : 10f);
				Player p = all.Count > 0 ? all[Main.rand.Next(all.Count)] : ArchUtil.TargetOf(npc);
				Start(npc, PlHook, p.whoAmI);
				E = 0f; // the tick she charges at once a hook has latched on to someone
				// One hook always flies through you to land straight behind, the other two 120 degrees either side.
				float back = (p.Center - npc.Center).ToRotation();
				for (int i = 0; i < 3; i++)
					Spots[i] = p.Center + (back + i * MathHelper.TwoPi / 3f).ToRotationVector2() * 8f * 16f;
				SpotCount = 3;
				return;
			}
			if (cd2 <= 0)
			{
				// Spore Bloom: 10 spore clouds (+3 per extra player) drift toward you and burst into poison seeds.
				cd2 = ArchUtil.Cd(npc, p2 ? 8f : 12f);
				Start(npc, PlSpore, ArchUtil.TargetOf(npc).whoAmI);
			}
		}

		private const int HookGrip = 36;

		/// <summary>The tick of Hook Lunge at which she charges: sooner once a hook holds someone.</summary>
		private int HookCharge => E > 0f ? (int)E : PlHookHold;

		/// <summary>Whether Plantera is still holding the players her hooks caught.</summary>
		public bool HookHolding => Move == PlHook && T < HookCharge;

		private static Player HeldPlayer(NPC npc, Player first)
		{
			if (ArchHookPlayer.Caught(first))
				return first;
			foreach (Player f in ArchUtil.Fighters(npc.Center))
				if (ArchHookPlayer.Caught(f))
					return f;
			return null;
		}

		private void PlanteraMove(NPC npc)
		{
			Player p = ArchUtil.TargetOf(npc, Tgt);
			switch (Move)
			{
				case PlHook:
					if (T == 1)
						SoundEngine.PlaySound(SoundID.Roar, npc.Center);
					if (ArchUtil.Server && E == 0f && T < PlHookHold)
						foreach (Player f in ArchUtil.Fighters(npc.Center))
							if (ArchHookPlayer.Caught(f))
							{
								// Damar (26 Dec): a hook that hits holds the player, and 0.6 s later she charges them.
								E = T + HookGrip;
								npc.netUpdate = true;
								break;
							}
					int charge = HookCharge;
					if (T < charge)
					{
						npc.velocity *= 0.85f;
						npc.rotation = (p.Center - npc.Center).ToRotation() + MathHelper.PiOver2;
					}
					if (ArchUtil.Server && T is 1 or 19 or 37)
					{
						int i = (T - 1) / 18;
						Vector2 to = Spots[i] - npc.Center;
						ArchUtil.Shoot(npc, npc.Center, Vector2.Normalize(to + new Vector2(0.1f, 0f)) * Math.Max(12f, to.Length() / 20f),
							ModContent.ProjectileType<ArchHook>(), 0.35f, Spots[i].X, Spots[i].Y, PlHookHold - T + 30);
					}
					if (T == charge && ArchUtil.Server)
					{
						// Whoever is held: her own target if she has them, otherwise another. 40% faster than a lunge that
						// caught nobody (Damar), and they can move again from this very tick.
						Player held = E > 0f ? HeldPlayer(npc, p) : null;
						// She zooms along the hook closest to the player at this moment, 2.5x her speed.
						int best = 0;
						for (int i = 1; i < 3; i++)
							if (p.Distance(Spots[i]) < p.Distance(Spots[best]))
								best = i;
						A = held?.Center ?? Spots[best];
						D = npc.Distance(A) + 15f * 16f; // carry on 15 tiles past the anchor
						npc.velocity = Vector2.Normalize(A - npc.Center + new Vector2(0.1f, 0f)) * (held != null ? 28f : 20f);
						Spots[3] = npc.Center;
						SpotCount = 4;
						npc.netUpdate = true;
					}
					if (T > charge)
					{
						npc.rotation = npc.velocity.ToRotation() + MathHelper.PiOver2;
						if ((npc.Distance(Spots[3]) >= D || T > charge + 90) && ArchUtil.Server)
						{
							npc.velocity *= 0.2f;
							End(npc);
						}
					}
					break;

				case PlSpore:
					npc.velocity *= 0.9f;
					if (T == 1)
						SoundEngine.PlaySound(SoundID.Grass, npc.Center);
					if (T < 30 && !Main.dedServ)
						ArchUtil.Dust(npc.Center + Main.rand.NextVector2Circular(60f, 60f), DustID.JungleSpore, Main.rand.NextVector2Circular(2f, 2f), 1.3f);
					if (T == 30 && ArchUtil.Server)
					{
						var all = ArchUtil.Fighters(npc.Center);
						int n = 10 + 3 * Math.Max(0, all.Count - 1);
						for (int i = 0; i < n; i++)
						{
							Player f = all.Count > 0 ? all[i % all.Count] : p;
							Vector2 at = npc.Center + (i * MathHelper.TwoPi / n).ToRotationVector2() * 60f;
							ArchUtil.Spawn(npc, at, ModContent.NPCType<ArchSpore>(), npc.whoAmI, f.whoAmI);
						}
					}
					if (T >= 40 && ArchUtil.Server)
						End(npc);
					break;
			}
		}

		// ───────────────────────────── Golem ─────────────────────────────

		private void GolemDecide(NPC npc)
		{
			if (!cdReady)
			{
				cdReady = true;
				cd1 = ArchUtil.Cd(npc, 3);
				cd2 = ArchUtil.Cd(npc, 7);
				cd3 = ArchUtil.Cd(npc, 5);
			}
			cd1--;
			cd2--;
			bool headLoose = NPC.AnyNPCs(NPCID.GolemHeadFree);
			if (headLoose)
				cd3--;
			bool half = ArchUtil.LifeFrac(npc) <= 0.5f;
			if (headLoose && cd3 <= 0)
			{
				// Sun Gaze: the loose head charges, then sweeps a beam 90 degrees across you.
				cd3 = ArchUtil.Cd(npc, ArchUtil.LifeFrac(npc) <= 0.25f ? 6f : 10f);
				Start(npc, GoGaze, RandomFighter(npc).whoAmI);
				E = Main.rand.NextBool() ? 1f : -1f;
				return;
			}
			if (cd2 <= 0)
			{
				// Sun Pillars: columns under you, or the wave outward from him, at random (Damar).
				cd2 = ArchUtil.Cd(npc, half ? 8f : 12f);
				lastWave = !lastWave && Main.rand.NextBool(); // never the wave twice in a row
				Start(npc, lastWave ? GoWave : GoPillars, ArchUtil.TargetOf(npc).whoAmI);
				return;
			}
			if (cd1 <= 0)
			{
				// Rapid Fists: 6 punches, the fists taking turns, 0.4 s apart.
				cd1 = ArchUtil.Cd(npc, 9f);
				Start(npc, GoFists, ArchUtil.TargetOf(npc).whoAmI);
			}
		}

		private bool lastWave; // server only
		private const int WaveSide = 14, WaveFirst = 45, WaveBurn = 10, WaveStep = 18;
		private const int FistStart = 30, FistGap = 24, FistOut = 20;

		private void GolemMove(NPC npc)
		{
			npc.velocity.X *= 0.8f;
			switch (Move)
			{
				case GoFists:
					if (T == 1)
						SoundEngine.PlaySound(SoundID.Item22 with { Pitch = -0.6f }, npc.Center);
					if (T >= FistStart + FistGap * 6 + FistOut && ArchUtil.Server)
						End(npc);
					break;

				case GoPillars:
					if (T == 1)
					{
						SoundEngine.PlaySound(SoundID.Item14, npc.Bottom);
						if (ArchUtil.Server)
						{
							bool half = ArchUtil.LifeFrac(npc) <= 0.5f;
							int count = half ? 5 : 3;
							float gap = (half ? 8f : 10f) * 16f;
							foreach (Player f in ArchUtil.Fighters(npc.Center))
								for (int k = 0; k < count; k++)
									ArchUtil.Shoot(npc, new Vector2(f.Center.X + (k - (count - 1) / 2f) * gap, f.Center.Y), Vector2.Zero,
										ModContent.ProjectileType<ArchSunPillar>(), 0.45f, 42f, 3f, 72f);
						}
					}
					if (T >= 42 + 72 && ArchUtil.Server)
						End(npc);
					break;

				case GoWave:
				{
					// Damar (26 Dec): pillars run outward from him, side by side, each firing just after the last one
					// is gone, so a well timed step toward him gets you through. From half life a second wave
					// follows 4 pillars behind.
					int waves = ArchUtil.LifeFrac(npc) <= 0.5f ? 2 : 1;
					if (T == 1)
					{
						D = waves;
						SoundEngine.PlaySound(SoundID.Item14, npc.Bottom);
						if (ArchUtil.Server)
							for (int w = 0; w < waves; w++)
								for (int side = -1; side <= 1; side += 2)
									for (int i = 0; i < WaveSide; i++)
										ArchUtil.Shoot(npc, new Vector2(npc.Center.X + side * (3f + i * 6f) * 16f, npc.Center.Y), Vector2.Zero,
											ModContent.ProjectileType<ArchSunPillar>(), 0.45f, WaveFirst + (i + w * 4) * WaveStep, 6f, WaveBurn);
					}
					if (T >= WaveFirst + (WaveSide + (D > 1f ? 4 : 0)) * WaveStep && ArchUtil.Server)
						End(npc);
					break;
				}

				case GoGaze:
					if (T >= 48 + 120 + 10 && ArchUtil.Server)
						End(npc);
					break;
			}
		}

		/// <summary>One fist's part of Rapid Fists: the left fist takes punches 0, 2, 4 and the right 1, 3, 5.</summary>
		private static void FistPunch(NPC fist, NPC golem, ArchMoves m)
		{
			int side = fist.type == NPCID.GolemFistLeft ? 0 : 1;
			Vector2 rest = golem.Center + new Vector2(side == 0 ? -70f : 70f, -10f);
			int t = m.T - FistStart, k = t >= 0 ? t / FistGap : -1;
			bool mine = k >= 0 && k < 6 && k % 2 == side;
			int u = t - k * FistGap;
			Player p = ArchUtil.TargetOf(golem, m.Tgt);
			if (mine && u == 0)
			{
				// 1.5x vanilla speed, with slight homing.
				fist.velocity = Vector2.Normalize(p.Center - fist.Center + new Vector2(0.1f, 0f)) * 18f;
				SoundEngine.PlaySound(SoundID.Item10, fist.Center);
				fist.netUpdate = true;
			}
			else if (mine && u < FistOut)
				fist.velocity = ArchShuriken.Turn(fist.velocity, p.Center - fist.Center, MathHelper.ToRadians(1f));
			else
				ArchUtil.Fly(fist, rest, 16f, 6f);
		}

		/// <summary>The loose head during Sun Gaze: charge 0.8 s, then sweep a beam 90 degrees across the player.</summary>
		private static void GazeHead(NPC head, ArchMoves m)
		{
			head.velocity *= 0.85f;
			Player p = ArchUtil.TargetOf(head, m.Tgt);
			if (m.T == 1)
				SoundEngine.PlaySound(SoundID.Item13, head.Center);
			// Damar (24 Dec): the sweep pans across the whole screen, 70 degrees either side of you (was 45).
			const float Arc = 70f * MathHelper.Pi / 180f;
			if (m.T < 48)
			{
				m.A = p.Center;
				if (!Main.dedServ && m.T % 3 == 0)
					ArchUtil.Dust(head.Center + Main.rand.NextVector2Circular(30f, 30f), DustID.Torch, Vector2.Zero, 1.3f);
				ArchBeamDraw.Add(head.Center, (m.A - head.Center).ToRotation() - m.E * Arc, 70f * 16f, 3f, BeamColor(DustID.Torch) * (0.25f + 0.4f * m.T / 48f));
				return;
			}
			if (m.T >= 48 + 120)
				return;
			float k = (m.T - 48) / 120f;
			float angle = (m.A - head.Center).ToRotation() + m.E * MathHelper.Lerp(-Arc, Arc, k);
			Beam(head, head.Center, angle, 70f * 16f, 22f, 0.5f, DustID.Torch);
		}

		// ───────────────────────────── Duke Fishron ─────────────────────────────

		private static int DukePhase(NPC npc) => ArchUtil.LifeFrac(npc) <= 0.15f ? 3 : ArchUtil.LifeFrac(npc) <= 0.5f ? 2 : 1;

		private void DukeDecide(NPC npc)
		{
			if (!cdReady)
			{
				cdReady = true;
				cd1 = ArchUtil.Cd(npc, 3);
				cd2 = ArchUtil.Cd(npc, 7);
				cd3 = ArchUtil.Cd(npc, 11);
			}
			cd1--;
			cd2--;
			cd3--;
			if (cd3 <= 0)
			{
				// Bubble Prison: a shrinking ring around each player with one gap.
				cd3 = ArchUtil.Cd(npc, 14f);
				rings = new();
				Start(npc, DuPrison, ArchUtil.TargetOf(npc).whoAmI);
				return;
			}
			if (cd2 <= 0)
			{
				// Riptide: sharknadoes either side of each player, drifting in and pulling.
				cd2 = ArchUtil.Cd(npc, 12f);
				Start(npc, DuRiptide, ArchUtil.TargetOf(npc).whoAmI);
				return;
			}
			if (cd1 <= 0)
			{
				// Tidal Charge: 5 dashes, each re-aimed at where you're heading.
				cd1 = ArchUtil.Cd(npc, DukePhase(npc) == 3 ? 6f : 9f);
				Start(npc, DuCharge, ArchUtil.TargetOf(npc).whoAmI);
			}
		}

		private const int DuDash = 27;

		private void DukeMove(NPC npc)
		{
			Player p = ArchUtil.TargetOf(npc, Tgt);
			int phase = DukePhase(npc);
			switch (Move)
			{
				case DuCharge:
				{
					if (T == 1)
						SoundEngine.PlaySound(SoundID.Zombie20, npc.Center); // the Duke's roar
					if (T < 30)
					{
						npc.velocity *= 0.9f;
						break;
					}
					int k = (T - 30) / DuDash, t = (T - 30) % DuDash;
					if (k >= 5)
					{
						if (ArchUtil.Server)
							End(npc);
						break;
					}
					if (t == 0 && ArchUtil.Server)
					{
						Player f = RandomFighter(npc);
						Tgt = f.whoAmI;
						if (phase == 3)
						{
							// He vanishes and comes back 20 tiles behind you.
							Vector2 behind = f.velocity.LengthSquared() > 1f ? -Vector2.Normalize(f.velocity) : new Vector2(-f.direction, 0f);
							npc.Center = f.Center + behind * 20f * 16f;
						}
						Vector2 aim = f.Center + f.velocity * 15f;
						npc.velocity = Vector2.Normalize(aim - npc.Center + new Vector2(0.1f, 0f)) * 22f;
						npc.netUpdate = true;
					}
					if (t == 0)
						ArchUtil.Poof(npc.Center, DustID.Water, 12, 4f);
					npc.spriteDirection = npc.direction = npc.velocity.X < 0 ? -1 : 1;
					npc.rotation = npc.velocity.ToRotation() + (npc.direction < 0 ? MathHelper.Pi : 0f);
					// Phase 2 on: a trail of bubbles that hang for 2 s.
					if (phase >= 2 && T % 4 == 0 && ArchUtil.Server)
						ArchUtil.Shoot(npc, npc.Center, Vector2.Zero, ModContent.ProjectileType<ArchBubble>(), 0.3f, 120f);
					break;
				}

				case DuRiptide:
					ArchUtil.Fly(npc, p.Center + new Vector2(0f, -20f * 16f), 10f, 20f);
					if (T == 1)
					{
						SoundEngine.PlaySound(SoundID.Splash, p.Center);
						if (ArchUtil.Server)
						{
							float speed = (phase == 3 ? 6f : 3f) * 16f / 60f;
							foreach (Player f in ArchUtil.Fighters(npc.Center))
							{
								for (int side = -1; side <= 1; side += 2)
									ArchUtil.Shoot(npc, f.Center + new Vector2(side * 30f * 16f, 0f), new Vector2(-side * speed, 0f),
										ModContent.ProjectileType<ArchSharknado>(), 0.4f, f.whoAmI, 0f, f.Center.X);
								if (phase >= 2)
									ArchUtil.Shoot(npc, f.Center + new Vector2(0f, -25f * 16f), new Vector2(0f, speed),
										ModContent.ProjectileType<ArchSharknado>(), 0.4f, f.whoAmI, 1f, f.Center.Y);
							}
						}
					}
					if (T >= 60 && ArchUtil.Server)
						End(npc); // he goes back to his own attacks while they rage
					break;

				case DuPrison:
					npc.velocity *= 0.9f;
					if (T == 1)
					{
						SoundEngine.PlaySound(SoundID.Item85, p.Center);
						if (ArchUtil.Server)
						{
							D = phase; // how many rings this use has doesn't change halfway
							npc.netUpdate = true;
							foreach (Player f in ArchUtil.Fighters(npc.Center))
								PrisonRing(npc, f, Main.rand.NextFloat(MathHelper.TwoPi), 1f, phase == 3);
						}
					}
					if (T == 1 + SecondRing && D >= 2f)
					{
						SoundEngine.PlaySound(SoundID.Item85, p.Center);
						// The second ring forms around where you are now, spinning the other way, gap a quarter turn round.
						if (ArchUtil.Server)
							foreach (Player f in ArchUtil.Fighters(npc.Center))
								if (!ArchBubblePlayer.Trapped(f))
									PrisonRing(npc, f, MathHelper.PiOver2 + Main.rand.NextFloat(MathHelper.TwoPi), -1f, phase == 3);
					}
					if (!ArchUtil.Server)
						break;
					RunRings(npc);
					if (T >= 1 + (D >= 2f ? SecondRing : 0) + ArchPrisonBubble.Life + 5)
						End(npc);
					break;
			}
		}

		private const int SecondRing = 60;

		private struct PrisonRingState
		{
			public Vector2 Center;
			public int Player, Start;
			public float Spin;
		}

		private System.Collections.Generic.List<PrisonRingState> rings = new(); // server only

		/// <summary>16 bubbles in a ring 12 tiles out, with a 2-bubble gap at <paramref name="gap"/>.</summary>
		private void PrisonRing(NPC npc, Player f, float gap, float spin, bool gapCloses)
		{
			Vector2 center = f.Center;
			rings.Add(new PrisonRingState { Center = center, Player = f.whoAmI, Start = T, Spin = spin });
			for (int i = 0; i < 16; i++)
			{
				bool inGap = i < 2;
				if (inGap && !gapCloses)
					continue;
				float angle = gap + i * MathHelper.TwoPi / 16f;
				// The velocity carries the angle and spin; ai[2] is when it appears (phase 3: the gap closes halfway).
				ArchUtil.Shoot(npc, center, new Vector2(angle, spin), ModContent.ProjectileType<ArchPrisonBubble>(), 0.15f, center.X, center.Y,
					inGap ? ArchPrisonBubble.Form + 60f : 0f);
			}
		}

		/// <summary>
		/// Server: what becomes of each ring (Damar, 26 Dec). Down to 5 tiles it closes around anyone still inside: a
		/// bubble that shrinks and takes their breath. If nobody is, the bubbles left merge into one that chases.
		/// </summary>
		private void RunRings(NPC npc)
		{
			for (int r = rings.Count - 1; r >= 0; r--)
			{
				PrisonRingState ring = rings[r];
				int t = T - ring.Start;
				if (t < ArchPrisonBubble.TrapAt)
					continue;
				var left = PrisonBubbles(ring);
				bool caught = false;
				if (t == ArchPrisonBubble.TrapAt && left.Count > 0)
					foreach (Player f in ArchUtil.Fighters(ring.Center, ArchBigBubble.TrapFrom / 16f + 0.5f))
					{
						if (ArchBubblePlayer.Trapped(f))
							continue;
						ArchBigBubble.Of(f.whoAmI, false)?.Pop();
						ArchUtil.Spawn(npc, f.Center, ModContent.NPCType<ArchBigBubble>(), npc.whoAmI, f.whoAmI, 100f + left.Count);
						caught = true;
					}
				if (caught)
				{
					foreach (Projectile b in left)
						b.Kill();
					rings.RemoveAt(r);
				}
				else if (t >= ArchPrisonBubble.Life - 2)
				{
					rings.RemoveAt(r);
					Player f = Main.player[ring.Player];
					if (left.Count == 0 || !f.active || f.dead || ArchBubblePlayer.Trapped(f))
						continue;
					ArchBigBubble big = ArchBigBubble.Of(ring.Player, false);
					if (big != null)
						big.Join(left.Count);
					else
						ArchUtil.Spawn(npc, ring.Center, ModContent.NPCType<ArchBigBubble>(), npc.whoAmI, ring.Player, left.Count);
				}
			}
		}

		private static System.Collections.Generic.List<Projectile> PrisonBubbles(PrisonRingState ring)
		{
			var list = new System.Collections.Generic.List<Projectile>();
			int type = ModContent.ProjectileType<ArchPrisonBubble>();
			foreach (Projectile b in Main.ActiveProjectiles)
				if (b.type == type && b.ai[0] == ring.Center.X && b.ai[1] == ring.Center.Y && b.localAI[2] == ring.Spin)
					list.Add(b);
			return list;
		}

		// ───────────────────────────── Empress of Light ─────────────────────────────

		private static bool EmpressP2(NPC npc) => npc.ai[3] != 0f || ArchUtil.LifeFrac(npc) <= 0.5f;

		private void EmpressDecide(NPC npc)
		{
			if (!cdReady)
			{
				cdReady = true;
				cd1 = ArchUtil.Cd(npc, 3);
				cd2 = ArchUtil.Cd(npc, 7);
				cd3 = ArchUtil.Cd(npc, 10);
				cd5 = ArchUtil.Cd(npc, 5);
			}
			cd1--;
			cd2--;
			cd5--;
			bool p2 = EmpressP2(npc);
			if (p2)
				cd3--;
			if (!lastLightUsed && ArchUtil.LifeFrac(npc) < 0.1f)
			{
				// Last Light, once below 10% life.
				lastLightUsed = true;
				Start(npc, EmLastLight, ArchUtil.TargetOf(npc).whoAmI);
				return;
			}
			if (p2 && cd3 <= 0)
			{
				cd3 = ArchUtil.Cd(npc, 15f);
				Start(npc, EmMirror, RandomFighter(npc).whoAmI);
				return;
			}
			if (cd2 <= 0)
			{
				cd2 = ArchUtil.Cd(npc, p2 ? 9f : 12f);
				Start(npc, EmDance, ArchUtil.TargetOf(npc).whoAmI);
				return;
			}
			if (cd5 <= 0)
			{
				cd5 = ArchUtil.Cd(npc, p2 ? 8f : 11f);
				Start(npc, EmDawn, ArchUtil.TargetOf(npc).whoAmI);
				return;
			}
			if (cd1 <= 0)
			{
				cd1 = ArchUtil.Cd(npc, p2 ? 6f : 9f);
				Start(npc, EmLance, ArchUtil.TargetOf(npc).whoAmI);
			}
		}

		/// <summary>One volley of 8 Ethereal Lances from above at where <paramref name="p"/> is heading.</summary>
		public static void LanceVolley(NPC npc, Player p, float share)
		{
			Vector2 aim = p.Center + p.velocity * 20f;
			for (int i = 0; i < 8; i++)
			{
				Vector2 at = aim + new Vector2((i - 3.5f) * 3f * 16f, 0f);
				Vector2 from = at + new Vector2(Main.rand.NextFloat(-6f, 6f) * 16f, -40f * 16f);
				ArchUtil.Shoot(npc, from, (at - from).SafeNormalize(Vector2.UnitX) * 22f, ModContent.ProjectileType<ArchLance>(), share, 0f);
			}
		}

		/// <summary>Sets of rays spinning around her, each set the other way from the last.</summary>
		private static void SunDance(NPC npc, int sets, int players, int life)
		{
			int rays = 5 + 2 * Math.Max(0, players - 1);
			for (int s = 0; s < sets; s++)
			{
				float speed = (s % 2 == 0 ? 1f : -1f) * 0.018f * (1f + 0.15f * s);
				float off = Main.rand.NextFloat(MathHelper.TwoPi);
				for (int i = 0; i < rays; i++)
					ArchUtil.Shoot(npc, npc.Center, Vector2.Zero, ModContent.ProjectileType<ArchSunRay>(), 0.4f, off + i * MathHelper.TwoPi / rays, speed, npc.whoAmI + 1000f * life);
			}
		}

		private void EmpressMove(NPC npc)
		{
			Player p = ArchUtil.TargetOf(npc, Tgt);
			bool p2 = EmpressP2(npc);
			switch (Move)
			{
				case EmLance:
					// Lance Rain: 3 volleys of 8, 0.4 s apart, with rainbow dust above you before each.
					ArchUtil.Fly(npc, p.Center + new Vector2(0f, -18f * 16f), 9f, 20f);
					for (int v = 0; v < 3; v++)
					{
						int at = 24 + 24 * v;
						if (T > at - 24 && T < at && !Main.dedServ && T % 2 == 0)
							ArchUtil.Dust(Main.LocalPlayer.Center + new Vector2(Main.rand.NextFloat(-14f, 14f) * 16f, -22f * 16f), DustID.RainbowMk2, new Vector2(0f, 2f), 1.2f, Main.hslToRgb(Main.rand.NextFloat(), 1f, 0.7f));
						if (T == at)
						{
							SoundEngine.PlaySound(SoundID.Item163, p.Center);
							if (ArchUtil.Server)
								LanceVolley(npc, RandomFighter(npc), 0.4f);
						}
					}
					if (T >= 90 && ArchUtil.Server)
						End(npc);
					break;

				case EmDance:
					// Twin Sun Dance: 2 sets of rays spinning opposite ways (3 in phase 2) for 3 s.
					npc.velocity *= 0.9f;
					if (T == 1)
					{
						SoundEngine.PlaySound(SoundID.Item159, npc.Center);
						if (ArchUtil.Server)
							SunDance(npc, p2 ? 3 : 2, ArchUtil.Fighters(npc.Center).Count, 210);
					}
					if (T >= 210 && ArchUtil.Server)
						End(npc);
					break;

				case EmMirror:
					// Mirror Image: she splits into herself and 2 images (+1 per extra player, up to 4) for 6 s.
					npc.velocity *= 0.9f;
					if (T == 1)
					{
						SoundEngine.PlaySound(SoundID.Item29, npc.Center);
						if (ArchUtil.Server)
						{
							int n = Math.Min(4, 2 + Math.Max(0, ArchUtil.Fighters(npc.Center).Count - 1));
							float baseA = (npc.Center - p.Center).ToRotation();
							for (int i = 0; i < n; i++)
								ArchUtil.Spawn(npc, p.Center + (baseA + (i + 1) * MathHelper.TwoPi / (n + 1)).ToRotationVector2() * 20f * 16f,
									ModContent.NPCType<ArchEmpressImage>(), npc.whoAmI, p.whoAmI, i);
						}
					}
					if (T >= 20 && ArchUtil.Server)
						End(npc); // she carries on with her own attacks while the images copy her lances
					break;

				case EmDawn:
				{
					// Dawn Charge: 4 dashes; 0.5 s after each, a row of lances crosses the path she took.
					int k = (T - 1) / 42, t = (T - 1) % 42;
					if (k >= 4)
					{
						if (ArchUtil.Server)
							End(npc);
						break;
					}
					if (t == 0)
					{
						SoundEngine.PlaySound(SoundID.Item160, npc.Center);
						if (ArchUtil.Server)
						{
							Player f = RandomFighter(npc);
							Spots[0] = npc.Center;
							npc.velocity = Vector2.Normalize(f.Center - npc.Center + new Vector2(0.1f, 0f)) * 32f;
							SpotCount = 2;
							npc.netUpdate = true;
						}
					}
					if (t == 18)
					{
						Spots[1] = npc.Center;
						npc.velocity *= 0.2f;
					}
					if (t > 18)
						npc.velocity *= 0.9f;
					if (t == 30)
					{
						SoundEngine.PlaySound(SoundID.Item163, npc.Center);
						if (ArchUtil.Server)
						{
							Vector2 a = Spots[0], b = Spots[1], dir = b - a;
							Vector2 n = Vector2.Normalize(new Vector2(-dir.Y, dir.X) + new Vector2(0.01f, 0f));
							int count = Math.Max(2, (int)(dir.Length() / (4f * 16f)));
							for (int i = 0; i <= count; i++)
							{
								Vector2 at = Vector2.Lerp(a, b, i / (float)count);
								float side = i % 2 == 0 ? 1f : -1f;
								ArchUtil.Shoot(npc, at + n * side * 16f * 16f, -n * side * 18f, ModContent.ProjectileType<ArchLance>(), 0.4f, 12f);
							}
						}
					}
					break;
				}

				case EmLastLight:
					// Last Light: she stops, takes half damage, runs Lance Rain, Sun Dance and a bolt spiral back to back,
					// then is stunned for 3 s and takes 25% extra damage.
					npc.velocity *= 0.85f;
					if (T == 1)
					{
						SoundEngine.PlaySound(SoundID.Item161, npc.Center);
						ArchUtil.Poof(npc.Center, DustID.RainbowMk2, 60, 10f);
					}
					if (T is 30 or 54 or 78)
					{
						SoundEngine.PlaySound(SoundID.Item163, npc.Center);
						if (ArchUtil.Server)
							foreach (Player f in ArchUtil.Fighters(npc.Center))
								LanceVolley(npc, f, 0.4f);
					}
					if (T == 100)
					{
						SoundEngine.PlaySound(SoundID.Item159, npc.Center);
						if (ArchUtil.Server)
							SunDance(npc, 3, ArchUtil.Fighters(npc.Center).Count, 200);
					}
					if (T >= 300 && T < 444 && (T - 300) % 6 == 0 && ArchUtil.Server)
					{
						Player f = ArchUtil.Nearest(npc.Center) ?? p;
						float a = (T - 300) / 6 * MathHelper.TwoPi / 8f;
						Vector2 from = npc.Center + a.ToRotationVector2() * 60f;
						ArchUtil.Shoot(npc, from, Vector2.Normalize(f.Center - from + new Vector2(0.1f, 0f)) * 12f, ModContent.ProjectileType<ArchPrismBolt>(), 0.35f);
					}
					if (T >= 444 && !Main.dedServ && T % 10 == 0)
						ArchUtil.Dust(npc.Center + Main.rand.NextVector2Circular(40f, 40f), DustID.Smoke, Vector2.Zero, 1.5f);
					if (T >= 444 + 180 && ArchUtil.Server)
						End(npc);
					break;
			}
		}

		/// <summary>
		/// Damar (26 Dec): she can't die before Last Light is over. Her life stops at 1 however much damage she takes,
		/// also when a hit would kill her before she has used it; then it is her very next move.
		/// </summary>
		public bool EmpressHolds(NPC npc) => npc.type == NPCID.HallowBoss && ArchUtil.IsArch(npc)
			&& (!lastLightUsed || Move == EmLastLight && T < 444);

		/// <summary>Last Light: half damage while she makes her stand, 25% extra while she's stunned after.</summary>
		public float EmpressDamageTaken() => Move != EmLastLight ? 1f : T < 444 ? 0.5f : 1.25f;

		/// <summary>
		/// The real Empress's tell while her images are out (Scan rule): everyone sheds pale dust, and only she puffs
		/// rainbow, constantly with Scan, 0.3 s every 1.4 s without.
		/// </summary>
		public static void EmpressTell(NPC real)
		{
			if (Main.dedServ)
				return;
			if (Main.rand.NextBool(3))
				ArchUtil.Dust(real.Center + Main.rand.NextVector2Circular(30f, 30f), DustID.TintableDustLighted, Vector2.Zero, 1f, new Color(230, 230, 255));
			if (ArchUtil.TellShowing(1.4f, 0.3f) && Main.rand.NextBool(2))
				ArchUtil.Dust(real.Center + Main.rand.NextVector2Circular(30f, 30f), DustID.RainbowMk2, Main.rand.NextVector2Circular(2f, 2f), 1.2f, Main.hslToRgb(Main.rand.NextFloat(), 1f, 0.7f));
		}
	}
}
