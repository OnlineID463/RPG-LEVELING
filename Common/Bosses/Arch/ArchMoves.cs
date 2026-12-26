using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Content.Bosses.Arch;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Bosses.Arch
{
	/// <summary>
	/// Arch Tempered movesets (boss rush), batch 1: King Slime, Eye of Cthulhu, Eater of Worlds, Brain of Cthulhu.
	/// Rule (Damar, 24 Dec): while one of these moves runs, the boss's own attacks pause (PreAI returns false), and a
	/// move that copies a vanilla one replaces it. The server picks moves; every side runs the same timeline, so
	/// clients draw the tells and check hits on their own player.
	/// </summary>
	public partial class ArchMoves : GlobalNPC
	{
		// King Slime
		public const byte KsNinja = 1, KsDecree = 2;
		// Eye of Cthulhu
		public const byte EyeStare = 1, EyeSwarm = 2, EyeFeint = 3, EyeBarrage = 4;
		// Eater of Worlds
		public const byte EaterCoil = 1, EaterLunge = 2;
		// Brain of Cthulhu
		public const byte BrainMind = 1, BrainCrush = 2, BrainWave = 3;
		public const int MindCharges = 114, MindEnd = MindCharges + 3 * 57;

		public override bool InstancePerEntity => true;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) =>
			npc.type is NPCID.KingSlime or NPCID.EyeofCthulhu or NPCID.EaterofWorldsHead or NPCID.EaterofWorldsBody
				or NPCID.EaterofWorldsTail or NPCID.BrainofCthulhu or NPCID.Creeper or NPCID.VileSpitEaterOfWorlds
				|| AppliesLater(npc.type);

		/// <summary>The running move (0 = none) and its tick.</summary>
		public byte Move;
		public int T;
		public int Tgt = -1;
		public Vector2 A;
		public float D, E;
		public readonly Vector2[] Spots = new Vector2[12];
		public byte SpotCount;

		// Server only.
		private int cd1 = -1, cd2 = -1, cd3 = -1;
		// Set once a boss's first cooldowns are dealt. (A cooldown left waiting below 0 used to reset them all, so
		// attacks that waited on a condition, like King Slime landing, rarely came.)
		private bool cdReady;
		private bool watchersMade;
		private int watcherWait;

		private void Start(NPC npc, byte move, int target)
		{
			Move = move;
			T = 0;
			Tgt = target;
			SpotCount = 0;
			npc.netUpdate = true;
		}

		private void End(NPC npc)
		{
			if (ArchUtil.Server && Move != 0 && Chains(npc))
			{
				if (npc.type == NPCID.HallowBoss && Move == EmLastLight)
					EndChain(npc); // she's stunned at the end of it, nothing follows
				else
					Linked(npc);
			}
			Move = 0;
			T = 0;
			SpotCount = 0;
			npc.netUpdate = true;
		}

		public override bool PreAI(NPC npc)
		{
			switch (npc.type)
			{
				case NPCID.VileSpitEaterOfWorlds:
					// Spit Volley replaces the game's own Expert spit.
					if (ArchEaterAlive())
					{
						if (ArchUtil.Server)
							ArchUtil.Remove(npc);
						else
							npc.active = false;
						return false;
					}
					return true;
				case NPCID.Creeper:
					return CreeperAI(npc);
				case NPCID.EaterofWorldsBody:
				case NPCID.EaterofWorldsTail:
					return true;
			}
			if (PartAI(npc, out bool partResult))
				return partResult;

			bool arch = npc.type == NPCID.EaterofWorldsHead ? IsArchEater(npc) : ArchUtil.IsArch(npc);
			if (!arch)
			{
				TwinMechPre(npc); // normal Twins turn mechanical at 75% life too (Damar, 26 Dec)
				return true;
			}

			if (npc.type == NPCID.MoonLordCore && !MoonFighting(npc))
			{
				// Appearing, teleporting to you, leaving or dying: his own AI fades a full-screen light in and out then,
				// and a move starting there paused it halfway, which flashed the screen (Damar, 25 Dec).
				Move = 0;
				T = 0;
				pairMove = 0;
				chainCount = chainWait = 0;
				return true;
			}
			if (npc.type == NPCID.EyeofCthulhu && ArchUtil.Server)
				Watchers(npc);
			if (npc.type == NPCID.TheDestroyer && ArchUtil.Server)
				ReleaseProbes(npc);
			if (Move == 0)
			{
				if (ArchUtil.Server && !TwinsChanging(npc))
					DecideOrChain(npc);
				if (Move == 0)
				{
					TwinMechPre(npc);
					return true;
				}
			}

			T++;
			switch (npc.type)
			{
				case NPCID.KingSlime: KingSlimeMove(npc); break;
				case NPCID.EyeofCthulhu: EyeMove(npc); break;
				case NPCID.EaterofWorldsHead: EaterMove(npc); break;
				case NPCID.BrainofCthulhu: BrainMove(npc); break;
				default: return MoveLater(npc);
			}
			return false;
		}

		/// <summary>Server: each boss's own choice of its next move, by its cooldowns.</summary>
		private void Decide(NPC npc)
		{
			switch (npc.type)
			{
				case NPCID.KingSlime: KingSlimeDecide(npc); break;
				case NPCID.EyeofCthulhu: EyeDecide(npc); break;
				case NPCID.EaterofWorldsHead: EaterDecide(npc); break;
				case NPCID.BrainofCthulhu: BrainDecide(npc); break;
				default: DecideLater(npc); break;
			}
		}

		public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter w)
		{
			bitWriter.WriteBit(lastLightUsed);
			bitWriter.WriteBit(mechFinal);
			w.Write(Move);
			w.Write((short)T);
			w.Write((short)Tgt);
			w.WriteVector2(A);
			w.Write(D);
			w.Write(E);
			w.Write(SpotCount);
			for (int i = 0; i < SpotCount; i++)
				w.WriteVector2(Spots[i]);
			w.Write((short)surgeLeft);
		}

		public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader r)
		{
			lastLightUsed = bitReader.ReadBit();
			mechFinal = bitReader.ReadBit();
			Move = r.ReadByte();
			T = r.ReadInt16();
			Tgt = r.ReadInt16();
			A = r.ReadVector2();
			D = r.ReadSingle();
			E = r.ReadSingle();
			SpotCount = Math.Min(r.ReadByte(), (byte)Spots.Length);
			for (int i = 0; i < SpotCount; i++)
				Spots[i] = r.ReadVector2();
			surgeLeft = r.ReadInt16();
		}

		private void AddSpot(Vector2 v)
		{
			if (SpotCount < Spots.Length)
				Spots[SpotCount++] = v;
		}

		// ───────────────────────────── King Slime ─────────────────────────────

		private void KingSlimeDecide(NPC npc)
		{
			if (!cdReady)
			{
				cdReady = true;
				cd1 = ArchUtil.Cd(npc, 8);
				cd2 = ArchUtil.Cd(npc, 6);
			}
			cd1--;
			cd2--;
			if (npc.velocity.Y != 0f)
				return;
			float life = ArchUtil.LifeFrac(npc) * 100f;
			Player p = ArchUtil.TargetOf(npc);
			if (cd2 <= 0)
			{
				// Royal Decree: every 14 s, down to 8 s at 25% life (Damar: more often, 24 Dec).
				cd2 = ArchUtil.Cd(npc, MathHelper.Lerp(14f, 8f, ArchUtil.Low(npc, 100f, 25f)));
				Start(npc, KsDecree, p.whoAmI);
				int[] offs = { -11, -4, 4, 11 };
				foreach (Player f in ArchUtil.Fighters(npc.Center))
					foreach (int o in offs)
						AddSpot(new Vector2(f.Center.X + o * 16f, f.Center.Y));
				return;
			}
			if (life <= 75f && cd1 <= 0)
			{
				// Ninja's Escape: from 75% life, every 15 s, down to 9 s at 25%.
				cd1 = ArchUtil.Cd(npc, MathHelper.Lerp(15f, 9f, ArchUtil.Low(npc, 75f, 25f)));
				Start(npc, KsNinja, p.whoAmI);
			}
		}

		private void KingSlimeMove(NPC npc)
		{
			if (Move == KsNinja)
			{
				npc.velocity.X *= 0.85f;
				if (T < 60)
				{
					if (T == 1 || T == 30)
						SoundEngine.PlaySound(SoundID.NPCHit1, npc.Center);
					if (T % 3 == 0)
						ArchUtil.Dust(npc.Center + Main.rand.NextVector2Circular(npc.width / 2f, npc.height / 2f), DustID.t_Slime,
							Main.rand.NextVector2Circular(2, 2), 1.3f, new Color(80, 120, 255, 150), false);
					return;
				}
				if (T == 60 && ArchUtil.Server)
				{
					var all = ArchUtil.Fighters(npc.Center);
					if (all.Count > 4)
						all.RemoveRange(4, all.Count - 4);
					int real = Main.rand.Next(Math.Max(1, all.Count));
					for (int i = 0; i < all.Count; i++)
					{
						int id = ArchUtil.Spawn(npc, npc.Center, ModContent.NPCType<ArchNinja>(), npc.whoAmI, all[i].whoAmI, i == real ? 1f : 0f);
						if (id >= 0 && i == real)
						{
							Main.npc[id].realLife = npc.whoAmI;
							Main.npc[id].netUpdate = true;
						}
					}
					ArchUtil.Poof(npc.Center, DustID.Smoke, 15);
				}
				bool any = false;
				int ninja = ModContent.NPCType<ArchNinja>();
				for (int i = 0; i < Main.maxNPCs; i++)
					if (Main.npc[i].active && Main.npc[i].type == ninja && (int)Main.npc[i].ai[0] == npc.whoAmI)
					{
						any = true;
						break;
					}
				if (T >= 60 + ArchNinja.End + 10 || (T > 75 && !any && ArchUtil.Server))
					End(npc);
				return;
			}

			// Royal Decree. The gold crown glow before it is the one glow Damar kept (23 Dec).
			if (T < 48)
			{
				npc.velocity.X *= 0.8f;
				if (T == 1)
					SoundEngine.PlaySound(SoundID.Item4, npc.Center);
				Lighting.AddLight(npc.Top, 1f, 0.85f, 0.2f);
				for (int i = 0; i < 2; i++)
					ArchUtil.Dust(npc.Top + new Vector2(Main.rand.NextFloat(-30f, 30f), Main.rand.NextFloat(-14f, 6f)), DustID.GoldCoin,
						new Vector2(0, -1.2f), 1.3f);
				return;
			}
			if (T == 48)
			{
				npc.velocity = new Vector2(0f, -26f);
				npc.noTileCollide = true;
				npc.noGravity = true;
				SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.6f }, npc.Center);
			}
			if (T < 108)
			{
				if (T > 58)
				{
					npc.velocity = Vector2.Zero;
					npc.alpha = 255;
					npc.dontTakeDamage = true;
				}
				// The court's landing spots darken the ground first.
				for (int i = 0; i < SpotCount; i++)
					if (Main.rand.NextBool(2))
						ArchUtil.Dust(Spots[i] + new Vector2(Main.rand.NextFloat(-18f, 18f), Main.rand.NextFloat(-8f, 20f)), DustID.Smoke,
							new Vector2(0, -0.4f), 1.6f, new Color(20, 20, 20));
				return;
			}
			if (T == 108)
			{
				Player p = ArchUtil.TargetOf(npc, Tgt);
				npc.Center = new Vector2(p.Center.X, p.Center.Y - 30 * 16f);
				npc.velocity = new Vector2(0f, 30f);
				npc.alpha = 0;
				npc.dontTakeDamage = false;
				npc.noTileCollide = false;
				npc.noGravity = false;
				if (ArchUtil.Server)
				{
					for (int i = 0; i < SpotCount; i++)
					{
						int id = ArchUtil.Spawn(npc, Spots[i] + new Vector2(0, -12 * 16f), ModContent.NPCType<ArchCourtSlime>());
						if (id >= 0 && Main.npc[id].ModNPC is ArchCourtSlime cs)
							cs.Owner = npc.whoAmI;
					}
				}
				npc.netUpdate = true;
				return;
			}
			if ((T > 112 && npc.velocity.Y == 0f) || T > 220)
			{
				SoundEngine.PlaySound(SoundID.Item14, npc.Center);
				ArchUtil.Poof(npc.Bottom, DustID.t_Slime, 30, 6f);
				npc.noTileCollide = false;
				npc.noGravity = false;
				npc.alpha = 0;
				npc.dontTakeDamage = false;
				if (ArchUtil.Server)
					End(npc);
			}
		}

		// ───────────────────────────── Eye of Cthulhu ─────────────────────────────

		private static bool EyePhase2(NPC npc) => npc.ai[0] >= 3f;

		private void EyeDecide(NPC npc)
		{
			if (!cdReady)
			{
				cdReady = true;
				cd1 = ArchUtil.Cd(npc, 4);
				cd2 = ArchUtil.Cd(npc, 8);
				cd3 = ArchUtil.Cd(npc, 6);
			}
			cd1--;
			cd2--;
			cd3--;
			if (npc.ai[0] == 1f || npc.ai[0] == 2f)
				return; // changing phase
			Player p = ArchUtil.TargetOf(npc);
			if (EyePhase2(npc))
			{
				if (cd2 <= 0 && ArchUtil.Server)
				{
					// Damar (24 Dec): servants keep coming in phase 2: 2 every 5 s, 3 every 3.5 s at 25% life, at most 8 alive.
					cd2 = ArchUtil.Cd(npc, MathHelper.Lerp(5f, 3.5f, ArchUtil.Low(npc, 50f, 25f)));
					int alive = 0;
					for (int i = 0; i < Main.maxNPCs; i++)
						if (Main.npc[i].active && Main.npc[i].type == NPCID.ServantofCthulhu)
							alive++;
					int count = Math.Min(ArchUtil.LifeFrac(npc) < 0.25f ? 3 : 2, 8 - alive);
					for (int i = 0; i < count; i++)
					{
						int id = ArchUtil.Spawn(npc, npc.Center, NPCID.ServantofCthulhu);
						if (id >= 0)
						{
							Main.npc[id].velocity = Main.rand.NextVector2CircularEdge(6f, 6f);
							Main.npc[id].netUpdate = true;
						}
					}
					if (count > 0)
						SoundEngine.PlaySound(SoundID.NPCDeath13, npc.Center);
				}
				if (cd1 <= 0)
				{
					// Bloodshot Barrage: every 7 s, down to 4 s at 25% life (was 10 to 6; Damar wanted tighter chains).
					cd1 = ArchUtil.Cd(npc, MathHelper.Lerp(7f, 4f, ArchUtil.Low(npc, 50f, 25f)));
					Start(npc, EyeBarrage, p.whoAmI);
				}
				return;
			}
			float every = MathHelper.Lerp(8f, 5f, ArchUtil.Low(npc, 100f, 50f));
			if (cd1 <= 0)
			{
				cd1 = ArchUtil.Cd(npc, every);
				// One player at a time (Damar, 26 Dec), at random.
				var near = ArchUtil.Fighters(npc.Center, 50f);
				Start(npc, EyeStare, near.Count > 0 ? near[Main.rand.Next(near.Count)].whoAmI : p.whoAmI);
			}
			else if (cd2 <= 0)
			{
				cd2 = ArchUtil.Cd(npc, every);
				Start(npc, EyeSwarm, p.whoAmI);
				D = Main.rand.NextBool() ? 1f : -1f;
			}
			else if (cd3 <= 0)
			{
				// Feint Charge: takes the place of some of its charges, more often as it weakens.
				cd3 = ArchUtil.Cd(npc, MathHelper.Lerp(7f, 4.5f, ArchUtil.Low(npc, 100f, 50f)));
				Start(npc, EyeFeint, p.whoAmI);
				D = npc.Center.X < p.Center.X ? -1f : 1f;
			}
		}

		private static void Face(NPC npc, Vector2 at) => npc.rotation = (at - npc.Center).ToRotation() - MathHelper.PiOver2;

		private void EyeMove(NPC npc)
		{
			Player p = ArchUtil.TargetOf(npc, Tgt);
			switch (Move)
			{
				case EyeStare:
				{
					// A thin red aiming line follows one player for 1.1 s, stops for just 0.15 s (Damar, 26 Dec: the line
					// that follows you is the warning) and the Eye fires a 0.25 s laser along it: Confused 2 s if it hits.
					const int aim = 36, locked = 102, fire = 111;
					if (T < locked)
					{
						ArchUtil.Fly(npc, p.Center + new Vector2(0, -14 * 16f), 10f, 10f);
						Face(npc, p.Center);
					}
					else
						npc.velocity *= 0.8f;
					if (T == aim)
						SoundEngine.PlaySound(SoundID.Roar, npc.Center);
					if (T >= aim && T <= locked && (T < locked || ArchUtil.Server))
					{
						// Every side follows the player as it sees them; the server's last look is the one that counts.
						SpotCount = 0;
						AddSpot(p.Center);
						if (T == locked)
							npc.netUpdate = true;
					}
					if (T == locked)
						SoundEngine.PlaySound(SoundID.Item15, npc.Center);
					if (T >= aim && T < fire && !Main.dedServ)
						for (int i = 0; i < SpotCount; i++)
						{
							Vector2 d = Spots[i] - npc.Center;
							float k = T < locked ? 0f : (T - locked) / (float)(fire - locked);
							ArchBeamDraw.Add(npc.Center, d.ToRotation(), d.Length() + 30 * 16f, 2f + 3f * k,
								new Color(255, 40, 40) * (T < locked ? 0.35f : 0.6f + 0.3f * k));
						}
					if (T >= fire && T < fire + 15)
						for (int i = 0; i < SpotCount; i++)
						{
							Vector2 d = Spots[i] - npc.Center;
							float a = d.ToRotation(), len = d.Length() + 30 * 16f;
							ArchBeamDraw.Add(npc.Center, a, len, 22f, new Color(255, 50, 50));
							if (T == fire)
								SoundEngine.PlaySound(SoundID.Item33, npc.Center);
							if (!Main.dedServ)
							{
								Vector2 to = Main.LocalPlayer.Center - npc.Center, dir = a.ToRotationVector2();
								float along = Vector2.Dot(to, dir);
								if (along > 0f && along < len && Math.Abs(dir.X * to.Y - dir.Y * to.X) < 22f)
									ArchUtil.HurtLocal(npc, 0.5f, npc.Center, BuffID.Confused, 120);
							}
						}
					if (T >= fire + 24 && ArchUtil.Server)
						End(npc);
					break;
				}

				case EyeSwarm:
					ArchUtil.Fly(npc, p.Center + new Vector2(0, -16 * 16f), 9f, 12f);
					if (T < 54)
						npc.rotation += 0.25f * D;
					else
						Face(npc, p.Center);
					if (T == 1)
						SoundEngine.PlaySound(SoundID.Roar with { Pitch = -0.4f }, npc.Center);
					if (T == 54 && ArchUtil.Server)
					{
						var all = ArchUtil.Fighters(npc.Center);
						int walls = Math.Min(3, all.Count);
						for (int w = 0; w < walls; w++)
						{
							Player f = all[w];
							// A wall of Servants sweeps in from the side it rolled toward. Damar (24 Dec): it spans the whole
							// screen height, about 75 tiles, so you have to go to its one gap (3 rows, never at your height).
							int gap = Main.rand.NextBool() ? Main.rand.Next(2, 11) : Main.rand.Next(-12, -3);
							for (int j = -13; j <= 13; j++)
							{
								if (j >= gap && j <= gap + 2)
									continue;
								Vector2 at = new Vector2(f.Center.X + D * 60 * 16f, f.Center.Y - j * 46f);
								ArchUtil.Spawn(npc, at, ModContent.NPCType<ArchServant>(), 0f, 180f, -D * 11.5f, 0f);
							}
						}
					}
					if (T >= 222 && ArchUtil.Server)
						End(npc);
					break;

				case EyeFeint:
					EyeFeintMove(npc, p);
					break;

				case EyeBarrage:
					EyeBarrageMove(npc, p);
					break;
			}
		}

		private void EyeFeintMove(NPC npc, Player p)
		{
			Vector2 hover = p.Center + new Vector2(D * 16 * 16f, -6 * 16f);
			if (T == 1)
			{
				SoundEngine.PlaySound(SoundID.NPCDeath13 with { Volume = 0.6f }, npc.Center);
				if (ArchUtil.Server)
				{
					float a = (p.Center - npc.Center).ToRotation();
					for (int j = -1; j <= 1; j++)
					{
						Vector2 v = (a + j * 0.42f).ToRotationVector2() * 6f;
						ArchUtil.Spawn(npc, npc.Center, ModContent.NPCType<ArchServant>(), 0f, 100f, v.X, v.Y);
					}
				}
			}
			if (T < 66)
			{
				ArchUtil.Fly(npc, hover, 12f, 8f);
				Face(npc, p.Center);
				return;
			}
			if (T == 66)
				A = (p.Center - npc.Center).SafeNormalize(Vector2.UnitX);
			if (T < 84)
			{
				npc.velocity = -A * 1.5f;
				npc.rotation = A.ToRotation() - MathHelper.PiOver2;
				return;
			}
			if (T == 84)
			{
				// Half a charge, a stop, then the real one at the nearest player.
				npc.velocity = A * 18f;
				SoundEngine.PlaySound(SoundID.Roar with { Volume = 0.6f }, npc.Center);
			}
			if (T < 108)
				return;
			if (T == 108)
			{
				Player n = ArchUtil.Nearest(npc.Center) ?? p;
				A = (n.Center - npc.Center).SafeNormalize(Vector2.UnitX);
			}
			if (T < 126)
			{
				npc.velocity *= 0.7f;
				npc.rotation = A.ToRotation() - MathHelper.PiOver2;
				return;
			}
			if (T == 126)
			{
				npc.velocity = A * 20f;
				SoundEngine.PlaySound(SoundID.Roar, npc.Center);
				npc.netUpdate = true;
			}
			if (T < 168)
				return;
			npc.velocity *= 0.92f;
			if (T >= 198 && ArchUtil.Server)
				End(npc);
		}

		private void EyeBarrageMove(NPC npc, Player p)
		{
			if (T == 1)
				SoundEngine.PlaySound(SoundID.Roar, npc.Center);
			if (T < 138)
			{
				ArchUtil.Fly(npc, p.Center + new Vector2(0, -16 * 16f), 11f, 8f);
				Face(npc, p.Center);
				if (T == 60 && ArchUtil.Server)
				{
					// 6 blood tears with gaps between them: stand in a gap.
					float shift = Main.rand.NextFloat(-3f, 3f) * 16f;
					foreach (Player f in ArchUtil.Fighters(npc.Center))
						for (int i = 0; i < 6; i++)
						{
							float x = f.Center.X + shift + (-15 + i * 6) * 16f;
							ArchUtil.Shoot(npc, new Vector2(x, f.Center.Y - 30 * 16f), new Vector2(0, 12f), ModContent.ProjectileType<ArchEyeBolt>(), 0.45f);
						}
				}
				return;
			}
			if (T < 366)
			{
				int c = (T - 138) % 57, k = (T - 138) / 57;
				var all = ArchUtil.Fighters(npc.Center);
				Player pk = all.Count > 0 ? all[k % all.Count] : p;
				if (c < 36)
				{
					ArchUtil.Fly(npc, pk.Center + Vector2.Normalize(npc.Center - pk.Center + new Vector2(0.1f, -1f)) * 12 * 16f, 14f, 6f);
					Face(npc, pk.Center);
				}
				else if (c == 36)
				{
					A = (pk.Center - npc.Center).SafeNormalize(Vector2.UnitX);
					npc.velocity = A * 22f;
					npc.rotation = A.ToRotation() - MathHelper.PiOver2;
					SoundEngine.PlaySound(SoundID.Roar with { Volume = 0.5f }, npc.Center);
					npc.netUpdate = true;
				}
				return;
			}
			// Dizzy: it drifts and takes 10% more damage for 1.2 s; Arch Tempered only 5% for 0.7 s (Damar, 26 Dec).
			npc.velocity *= 0.95f;
			npc.rotation += 0.12f;
			if (T >= 366 + (ArchUtil.IsTempered(npc) ? 72 : 42) && ArchUtil.Server)
				End(npc);
		}

		private static int WatcherCount(NPC eye)
		{
			int type = ModContent.NPCType<ArchServant>(), n = 0;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC s = Main.npc[i];
				if (s.active && s.type == type && s.ai[0] == 1f && (int)s.ai[1] == eye.whoAmI)
					n++;
			}
			return n;
		}

		/// <summary>Watchers: from phase 2, 3 Servants (+1 per extra player, up to 6) circle the Eye; each blocks 15%.</summary>
		private void Watchers(NPC npc)
		{
			if (!EyePhase2(npc))
				return;
			int alive = WatcherCount(npc);
			if (watchersMade && alive > 0)
			{
				watcherWait = 0;
				return;
			}
			if (watchersMade && ++watcherWait < ArchUtil.Secs(30))
				return;
			watchersMade = true;
			watcherWait = 0;
			int n = Math.Min(6, 2 + ArchUtil.Fighters(npc.Center).Count);
			for (int i = 0; i < n; i++)
				ArchUtil.Spawn(npc, npc.Center, ModContent.NPCType<ArchServant>(), 1f, npc.whoAmI, MathHelper.TwoPi * i / n, i * 30);
			SoundEngine.PlaySound(SoundID.NPCDeath13 with { Volume = 0.6f }, npc.Center);
		}

		public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
		{
			if (npc.type == NPCID.HallowBoss)
			{
				modifiers.FinalDamage *= EmpressDamageTaken();
				if (EmpressHolds(npc))
					modifiers.ModifyHitInfo += (ref NPC.HitInfo info) => info.Damage = Math.Min(info.Damage, Math.Max(0, npc.life - 1));
				return;
			}
			if (npc.type != NPCID.EyeofCthulhu || !ArchUtil.IsArch(npc))
				return;
			int w = WatcherCount(npc);
			if (w > 0)
				modifiers.FinalDamage *= 1f - Math.Min(0.45f, 0.15f * w);
			if (Move == EyeBarrage && T >= 366)
				modifiers.FinalDamage *= ArchUtil.IsTempered(npc) ? 1.1f : 1.05f;
		}

		// ───────────────────────────── Eater of Worlds ─────────────────────────────

		private static bool IsArchEater(NPC npc) => ArchUtil.IsArch(npc) || BossVariantSystem.FightVariant != BossVariant.Normal;

		private static ulong eaterTick = ulong.MaxValue;
		private static bool eaterArch;
		private static int segments, maxSegments, headCount, headDamage;
		private static readonly HashSet<int> spitters = new();
		/// <summary>Each hunting head's player, its place among the heads on that player, and how many share them.</summary>
		private static readonly Dictionary<int, (int player, int slot, int count)> hunt = new();
		private int dive;

		/// <summary>
		/// Damar (25 Dec): a Tempered or Arch Tempered Eater is twice as long (140 in Expert, 130 in Classic) with half the
		/// health per segment, so it splits into many more worms. The game has 200 NPC slots, so it stays shorter if the
		/// world is crowded, leaving 25 free for spit, town NPCs and other enemies.
		/// </summary>
		public override void Load()
		{
			On_NPC.GetEaterOfWorldsSegmentsCount += EaterLength;
			On_NPC.GetDestroyerSegmentsCount += DestroyerLength;
		}

		private static int EaterLength(On_NPC.orig_GetEaterOfWorldsSegmentsCount orig)
		{
			int normal = orig();
			if (BossVariantSystem.FightVariant == BossVariant.Normal)
				return normal;
			int free = 0;
			for (int i = 0; i < Main.maxNPCs; i++)
				if (!Main.npc[i].active)
					free++;
			return Math.Clamp(free - 25, normal, normal * 2);
		}

		/// <summary>Whether another head is already lunging at this player (move = EaterLunge) or diving at them (move = 0).</summary>
		private static bool HeadBusy(NPC npc, int player, byte move)
		{
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC n = Main.npc[i];
				if (i == npc.whoAmI || !n.active || n.type != NPCID.EaterofWorldsHead || !n.TryGetGlobalNPC(out ArchMoves m))
					continue;
				if (move == EaterLunge ? m.Move == EaterLunge && m.Tgt == player
					: m.Move == 0 && m.dive > 0 && hunt.TryGetValue(i, out var job) && job.player == player)
					return true;
			}
			return false;
		}

		/// <summary>With more than 2 worms (1 more per extra player), each waits longer between spits and trail clouds.</summary>
		private static float Crowd(Vector2 at) => Math.Max(1f, Worms() / (1f + Math.Max(1, ArchUtil.Fighters(at, 400f).Count)));

		private static bool ArchEaterAlive()
		{
			Refresh();
			return eaterArch;
		}

		private static void Refresh()
		{
			if (eaterTick == Main.GameUpdateCount)
				return;
			eaterTick = Main.GameUpdateCount;
			eaterArch = false;
			segments = 0;
			headCount = 0;
			headDamage = 0;
			var heads = new List<(int id, float d)>();
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC n = Main.npc[i];
				if (!n.active || n.type < NPCID.EaterofWorldsHead || n.type > NPCID.EaterofWorldsTail)
					continue;
				segments++;
				if (n.type == NPCID.EaterofWorldsHead)
				{
					headCount++;
					headDamage = Math.Max(headDamage, n.defDamage);
				}
				if (IsArchEater(n))
					eaterArch = true;
				if (n.type == NPCID.EaterofWorldsHead && n.TryGetGlobalNPC(out ArchMoves m) && m.Move != EaterCoil)
				{
					Player p = ArchUtil.Nearest(n.Center);
					heads.Add((i, p == null ? float.MaxValue : Vector2.Distance(p.Center, n.Center)));
				}
			}
			if (segments == 0)
				maxSegments = 0;
			maxSegments = Math.Max(maxSegments, segments);
			// Spit Volley cap (Damar, 23 Dec): 6 heads solo, +1 per extra player, nearest first.
			heads.Sort((a, b) => a.d.CompareTo(b.d));
			int cap = 5 + Math.Max(1, ArchUtil.Fighters(heads.Count > 0 ? Main.npc[heads[0].id].Center : Vector2.Zero, 100000f).Count);
			spitters.Clear();
			for (int i = 0; i < heads.Count && i < cap; i++)
				spitters.Add(heads[i].id);
			AssignHunt(heads);
		}

		/// <summary>
		/// Damar (24 Dec): the worms hunt like Pac-Man ghosts. Heads are shared out evenly between players; every 25 s,
		/// for the last 8 s of it, they all gang up on one player instead (taking turns). Worked out from the game clock
		/// and slot order, so every side gets the same answer.
		/// </summary>
		private static void AssignHunt(List<(int id, float d)> heads)
		{
			hunt.Clear();
			if (heads.Count == 0)
				return;
			var ids = new List<int>();
			foreach (var h in heads)
				ids.Add(h.id);
			ids.Sort();
			var fighters = ArchUtil.Fighters(Main.npc[ids[0]].Center, 400f);
			if (fighters.Count == 0)
				return;
			const int Cycle = 25 * 60, FocusFrom = 17 * 60;
			bool focus = fighters.Count > 1 && Main.GameUpdateCount % Cycle >= FocusFrom;
			int focused = fighters[(int)(Main.GameUpdateCount / Cycle % (ulong)fighters.Count)].whoAmI;
			var perPlayer = new Dictionary<int, List<int>>();
			for (int k = 0; k < ids.Count; k++)
			{
				int who = focus ? focused : fighters[k % fighters.Count].whoAmI;
				if (!perPlayer.TryGetValue(who, out var list))
					perPlayer[who] = list = new List<int>();
				list.Add(ids[k]);
			}
			foreach (var kv in perPlayer)
				for (int i = 0; i < kv.Value.Count; i++)
					hunt[kv.Value[i]] = (kv.Key, i, kv.Value.Count);
		}

		/// <summary>1 at full length, 0 at 25% of its segments or fewer.</summary>
		private static float Length()
		{
			Refresh();
			float left = maxSegments > 0 ? (float)segments / maxSegments : 1f;
			return MathHelper.Clamp((left - 0.25f) / 0.75f, 0f, 1f);
		}

		/// <summary>
		/// Damar (24 Dec, Tempered Eater too easy): it gets angrier as it loses segments. 0 at full length, 1 at 25% or
		/// fewer: up to +60% damage (contact, spit and clouds) and heads up to 40% faster.
		/// </summary>
		private static float Rage() => 1f - Length();

		/// <summary>How many separate worms there are right now (one head each).</summary>
		private static int Worms()
		{
			Refresh();
			return headCount;
		}
		private static float RageDamage() => 1f + 0.6f * Rage();

		/// <summary>
		/// Damar (24 Dec): "this is still an endgame boss, i want this to be challenging" for a maxed character. Every
		/// segment hits as hard as a head (bodies hit far softer in vanilla), times 1.5 for Tempered and 1.8 for Arch.
		/// </summary>
		private static float EaterHit(NPC npc) => Math.Max(npc.defDamage, headDamage) * (ArchUtil.IsTempered(npc) ? 1.5f : 1.8f);

		/// <summary>Run after the worm AI on every side: faster heads (bodies follow) and the damage rise.</summary>
		private void EaterRage(NPC npc)
		{
			if (npc.type < NPCID.EaterofWorldsHead || npc.type > NPCID.EaterofWorldsTail || !IsArchEater(npc))
				return;
			Refresh();
			// Damar (24 Dec, v0.2.76): body hits one-shot him; heads may. Bodies and tails hit for 35% of a head and
			// rise only +30% as it shrinks (heads +60%).
			npc.damage = npc.type == NPCID.EaterofWorldsHead ? (int)(EaterHit(npc) * RageDamage())
				: (int)(EaterHit(npc) * 0.35f * (1f + 0.3f * Rage()));
			if (npc.type != NPCID.EaterofWorldsHead || Move != 0)
				return;
			// Damar (24 Dec, v0.2.75 still too easy): every worm hunts the nearest player instead of only digging about.
			// It flies at them, through the air too, turning hard enough to keep coming back: 11 px a tick at full length,
			// 15 at 25% (Arch Tempered 15% faster), turning 2 to 3.5 degrees a tick.
			Player p = hunt.TryGetValue(npc.whoAmI, out var job) ? Main.player[job.player] : ArchUtil.Nearest(npc.Center);
			if (p == null || !p.active || p.dead)
				return;
			// Surround (Damar, 24 Dec): heads on the same player each head for their own side of them, 10 tiles out,
			// spaced evenly round them and slowly turning. Reaching its side, a head dives straight at the player for
			// 1.2 s, then circles out to its side again. So they come from different directions at different times,
			// and there is always a way out between them. A lone head just dives.
			Vector2 aim = p.Center;
			if (dive > 0)
				dive--;
			else if (job.count > 1)
			{
				// The longer Eater (25 Dec) splits into far more worms, so they circle 22 tiles out while it is long,
				// closing to 10 as it shrinks, and only one per player dives in at a time.
				float ang = Main.GameUpdateCount * 0.004f + MathHelper.TwoPi * job.slot / job.count;
				aim = p.Center + ang.ToRotationVector2() * MathHelper.Lerp(22f, 10f, Rage()) * 16f;
				if (Vector2.Distance(npc.Center, aim) < 6 * 16f && !HeadBusy(npc, job.player, 0))
					dive = 72;
			}
			float speed = MathHelper.Lerp(11f, 15f, Rage()) * (ArchUtil.IsTempered(npc) ? 1f : 1.15f);
			Vector2 to = aim - npc.Center;
			Vector2 v = npc.velocity.Length() < 1f ? to : npc.velocity;
			v = ArchShuriken.Turn(v, to, MathHelper.ToRadians(MathHelper.Lerp(2f, 3.5f, Rage())));
			npc.velocity = v.SafeNormalize(Vector2.UnitY) * speed;
			npc.rotation = npc.velocity.ToRotation() + MathHelper.PiOver2;
		}

		private void EaterDecide(NPC npc)
		{
			float k = Length();
			if (!cdReady)
			{
				cdReady = true;
				cd1 = ArchUtil.Cd(npc, Main.rand.NextFloat(3f, 6f));
				cd2 = ArchUtil.Cd(npc, Main.rand.NextFloat(2f, 5f));
				cd3 = ArchUtil.Cd(npc, Main.rand.NextFloat(2f, 4f));
				cd4 = ArchUtil.Cd(npc, Main.rand.NextFloat(3f, 5f));
			}
			// Spit Volley: each head on its own timer, 3-5 s at full length, 1.5-2.5 s at 25% or less (Damar, 24 Dec: more often).
			if (--cd2 <= 0)
			{
				cd2 = ArchUtil.Cd(npc, Main.rand.NextFloat(MathHelper.Lerp(1.5f, 3f, k), MathHelper.Lerp(2.5f, 5f, k)) * Crowd(npc.Center));
				Player p = ArchUtil.Nearest(npc.Center);
				if (p != null && spitters.Contains(npc.whoAmI) && Vector2.Distance(p.Center, npc.Center) < 60 * 16f)
				{
					float a = (p.Center - npc.Center).ToRotation();
					for (int i = -1; i <= 1; i++)
						ArchUtil.Shoot(npc, npc.Center, (a + MathHelper.ToRadians(10f) * i).ToRotationVector2() * 8f,
							ModContent.ProjectileType<ArchDustShot>(), 0.3f * RageDamage() * EaterHit(npc) / Math.Max(1, npc.defDamage), 1f, p.whoAmI);
					SoundEngine.PlaySound(SoundID.NPCDeath13, npc.Center);
				}
			}
			// Damar (24 Dec): the more it has split, the more of its moveset comes at once.
			// 2+ worms: Lunge. 4+: Bloom Trail. 6+: Sky Coil comes 40% sooner.
			int worms = Worms();
			if (worms >= 2 && --cd3 <= 0)
			{
				cd3 = ArchUtil.Cd(npc, Main.rand.NextFloat(MathHelper.Lerp(2.5f, 4f, k), MathHelper.Lerp(4f, 6f, k)));
				Player p = ArchUtil.Nearest(npc.Center);
				if (p != null && Vector2.Distance(p.Center, npc.Center) < 50 * 16f && !HeadBusy(npc, p.whoAmI, EaterLunge))
				{
					Start(npc, EaterLunge, p.whoAmI);
					A = p.Center;
					return;
				}
			}
			if (worms >= 4 && --cd4 <= 0)
			{
				// Bloom Trail: every 5 s a head leaves a Corrupt Bloom cloud behind it (still at most 8 clouds at once).
				cd4 = ArchUtil.Cd(npc, 5f * Crowd(npc.Center));
				int cloud = ModContent.ProjectileType<ArchCorruptCloud>(), n = 0;
				for (int i = 0; i < Main.maxProjectiles; i++)
					if (Main.projectile[i].active && Main.projectile[i].type == cloud)
						n++;
				if (n < 8)
					ArchUtil.Shoot(npc, npc.Center, Vector2.Zero, cloud, 0.12f * RageDamage() * EaterHit(npc) / Math.Max(1, npc.defDamage), ArchUtil.Secs(3.5f));
			}
			// Sky Coil: every 9 s at full length, down to 4.5 s at 25%. A player never has two coils at once.
			if (--cd1 > 0)
				return;
			cd1 = ArchUtil.Cd(npc, MathHelper.Lerp(4.5f, 9f, k) * (worms >= 6 ? 0.6f : 1f));
			var taken = new HashSet<int>();
			for (int i = 0; i < Main.maxNPCs; i++)
				if (Main.npc[i].active && Main.npc[i].type == NPCID.EaterofWorldsHead && Main.npc[i].TryGetGlobalNPC(out ArchMoves m) && m.Move == EaterCoil)
					taken.Add(m.Tgt);
			Player best = null;
			foreach (Player f in ArchUtil.Fighters(npc.Center, 100f))
				if (!taken.Contains(f.whoAmI) && (best == null || Math.Abs(f.Center.X - npc.Center.X) < Math.Abs(best.Center.X - npc.Center.X)))
					best = f;
			if (best == null)
				return;
			Start(npc, EaterCoil, best.whoAmI);
			E = Main.rand.NextBool() ? 1f : -1f; // which way it loops; the open quarter faces that side
			float mid = (E > 0 ? 0f : MathHelper.Pi) + Main.rand.NextFloat(-0.2f, 0.2f);
			D = mid + E * MathHelper.PiOver4;
			A = best.Center;
		}

		/// <summary>
		/// Lunge (2+ worms): the head slows and sheds corruption dust for half a second, then shoots at where you were
		/// (20 px a tick, Arch 23), bending slightly toward you for 0.6 s.
		/// </summary>
		private void EaterLungeMove(NPC npc, Player p)
		{
			if (T == 1)
				SoundEngine.PlaySound(SoundID.DD2_WyvernDiveDown, npc.Center);
			if (T < 30)
			{
				npc.velocity *= 0.9f;
				A = p.Center;
				if (Main.netMode != NetmodeID.Server)
					for (int i = 0; i < 2; i++)
						Dust.NewDust(npc.position, npc.width, npc.height, DustID.Demonite, 0f, 0f, 100, default, 1.4f);
				Vector2 face = A - npc.Center;
				if (face != Vector2.Zero)
					npc.rotation = face.ToRotation() + MathHelper.PiOver2;
				return;
			}
			if (T == 30)
				npc.velocity = (A - npc.Center).SafeNormalize(Vector2.UnitY) * (ArchUtil.IsTempered(npc) ? 20f : 23f);
			else if (T < 66)
				npc.velocity = ArchShuriken.Turn(npc.velocity, p.Center - npc.Center, MathHelper.ToRadians(1f));
			else
				npc.velocity *= 0.93f;
			npc.rotation = npc.velocity.ToRotation() + MathHelper.PiOver2;
			if (T >= 80 && ArchUtil.Server)
				End(npc);
		}

		private int coilHold;

		private void EaterMove(NPC npc)
		{
			const float R = 13 * 16f; // Damar (26 Dec): tight around the player, with room to dodge the charge
			const int Ring = 54, Cut = Ring + 54; // the loop takes 0.9 s
			Player p = ArchUtil.TargetOf(npc, Tgt);
			if (Move == EaterLunge)
			{
				EaterLungeMove(npc, p);
				return;
			}
			if (T == 1)
				SoundEngine.PlaySound(SoundID.Roar, npc.Center);
			if (T == 1)
				coilHold = 0;
			if (T < Ring)
			{
				// It starts the loop half a second ahead of where you're going, and only once it has got there.
				A = p.Center + p.velocity * 30f;
				Vector2 d = A + D.ToRotationVector2() * R - npc.Center;
				float left = Ring - T, top = 24f + p.velocity.Length();
				npc.velocity = d.Length() / left > top ? Vector2.Normalize(d) * top : d / left;
				if (T == Ring - 1)
				{
					if (d.Length() > 60f && ++coilHold < 90)
						T--;
					else
						npc.netUpdate = true;
				}
			}
			else if (T < Cut)
			{
				// The loop moves along with you while it is drawn (Damar: it has to form around the player), up to 90% of
				// your own speed, and stands still for the last tenth.
				float f = (T - Ring + 1) / (float)(Cut - Ring), ang = D + E * 0.75f * MathHelper.TwoPi * f;
				if (f <= 0.9f)
				{
					Vector2 to = p.Center + p.velocity * 30f * (1f - f) - A;
					float step = 0.9f * Math.Max(ArchUtil.RunSpeed(p), p.velocity.Length());
					A += to.Length() > step ? Vector2.Normalize(to) * step : to;
				}
				npc.velocity = A + ang.ToRotationVector2() * R - npc.Center;
			}
			else if (T < Cut + 72)
			{
				// The cut: it checks itself for a moment, facing you, picks its line, then runs dead straight along it at 1.6
				// times its top speed. The ring is tight, so that pause is what lets you dodge from inside.
				int t = T - Cut;
				if (t == 0)
					SoundEngine.PlaySound(SoundID.DD2_WyvernDiveDown, npc.Center);
				if (t < 22)
				{
					npc.velocity *= 0.75f;
					if (t < 12)
						A = p.Center;
				}
				else if (t == 22)
				{
					npc.velocity = (A - npc.Center).SafeNormalize(Vector2.UnitX) * 19f;
					npc.netUpdate = true;
				}
			}
			else
				npc.velocity *= 0.98f;
			Vector2 face = T >= Cut && T < Cut + 22 ? A - npc.Center : npc.velocity;
			if (face != Vector2.Zero)
				npc.rotation = face.ToRotation() + MathHelper.PiOver2;
			if (T >= Cut + 72 + 48 && ArchUtil.Server)
				End(npc);
		}

		public override void OnKill(NPC npc)
		{
			OnKillBatch3(npc);
			// Corrupt Bloom: a dying segment leaves a cloud (at most 8 at once).
			if (npc.type < NPCID.EaterofWorldsHead || npc.type > NPCID.EaterofWorldsTail || !IsArchEater(npc) || !ArchUtil.Server)
				return;
			int type = ModContent.ProjectileType<ArchCorruptCloud>(), n = 0;
			for (int i = 0; i < Main.maxProjectiles; i++)
				if (Main.projectile[i].active && Main.projectile[i].type == type)
					n++;
			if (n >= 8)
				return;
			ArchUtil.Shoot(npc, npc.Center, Vector2.Zero, type, 0.12f * RageDamage() * EaterHit(npc) / Math.Max(1, npc.defDamage), ArchUtil.Secs(MathHelper.Lerp(4f, 3f, Length())));
		}

		// ───────────────────────────── Brain of Cthulhu ─────────────────────────────

		private static int CreeperCount()
		{
			int n = 0;
			for (int i = 0; i < Main.maxNPCs; i++)
				if (Main.npc[i].active && Main.npc[i].type == NPCID.Creeper)
					n++;
			return n;
		}

		private void BrainDecide(NPC npc)
		{
			if (!cdReady)
			{
				cdReady = true;
				cd1 = ArchUtil.Cd(npc, 6);
				cd2 = ArchUtil.Cd(npc, 4);
				cd3 = ArchUtil.Cd(npc, 4);
			}
			cd1--;
			cd2--;
			cd3--;
			bool phase1 = CreeperCount() > 0;
			float low = ArchUtil.Low(npc, 100f, 25f);
			Player p = ArchUtil.TargetOf(npc);
			if (cd1 <= 0)
			{
				// Mind Games: every 12 s, down to 7 s at 25% life.
				cd1 = ArchUtil.Cd(npc, MathHelper.Lerp(12f, 7f, low));
				Start(npc, BrainMind, p.whoAmI);
				int count = Math.Min(6, 2 + ArchUtil.Fighters(npc.Center).Count);
				E = count;
				D = Main.rand.Next(count); // the real Brain's slot
				int type = ModContent.NPCType<ArchBrainIllusion>();
				for (int i = 0; i < count; i++)
					if (i != (int)D)
						ArchUtil.Spawn(npc, SlotPos(p, i, count, 0), type, npc.whoAmI, i);
				return;
			}
			if (phase1 && cd2 <= 0)
			{
				// Creeper Crush: every 7 s while Creepers are left.
				cd2 = ArchUtil.Cd(npc, 7);
				Start(npc, BrainCrush, p.whoAmI);
				D = Main.rand.NextFloat(MathHelper.TwoPi);
				foreach (Player f in ArchUtil.Fighters(npc.Center))
					AddSpot(f.Center);
				return;
			}
			if (!phase1 && cd3 <= 0)
			{
				// Psychic Wave: every 8 s, down to 5 s at 25% life.
				cd3 = ArchUtil.Cd(npc, MathHelper.Lerp(8f, 5f, low));
				Start(npc, BrainWave, p.whoAmI);
				ArchUtil.Poof(npc.Center, DustID.Blood, 20, 4f);
				float a = Main.rand.NextFloat(MathHelper.Pi * 1.1f, MathHelper.Pi * 1.9f); // somewhere above you
				npc.Center = p.Center + a.ToRotationVector2() * 40 * 16f;
				npc.velocity = Vector2.Zero;
				A = npc.Center;
				D = MathHelper.PiOver2; // one gap starts pointing at the ground
			}
		}

		private static Vector2 SlotPos(Player p, int slot, int count, int t)
		{
			float ang = MathHelper.Pi + MathHelper.Pi * (slot + 1) / (count + 1) + (t < 30 ? 0f : (t - 30) * 0.004f);
			return p.Center + ang.ToRotationVector2() * 384f;
		}

		/// <summary>Mind Games movement, shared by the Brain and its illusions so they move the same.</summary>
		public static void MindStep(NPC self, NPC brain, ArchMoves m, int slot)
		{
			Player p0 = ArchUtil.TargetOf(brain, m.Tgt);
			int count = Math.Max(2, (int)m.E);
			if (m.T < MindCharges)
			{
				Vector2 to = SlotPos(p0, slot, count, m.T);
				if (m.T <= 1 && self.type == NPCID.BrainofCthulhu)
				{
					ArchUtil.Poof(self.Center, DustID.Blood, 20, 4f);
					self.Center = to;
					self.velocity = Vector2.Zero;
				}
				else
					self.velocity = (to - self.Center) * 0.2f;
				return;
			}
			int c = (m.T - MindCharges) % 57, k = (m.T - MindCharges) / 57;
			var all = ArchUtil.Fighters(brain.Center);
			Player pk = all.Count > 0 ? all[k % all.Count] : p0;
			if (c < 18)
				self.velocity = (self.Center - pk.Center).SafeNormalize(Vector2.UnitY) * 2f;
			else if (c == 18)
				self.velocity = (pk.Center - self.Center).SafeNormalize(Vector2.UnitY) * 14f;
		}

		private void BrainMove(NPC npc)
		{
			Player p = ArchUtil.TargetOf(npc, Tgt);
			switch (Move)
			{
				case BrainMind:
					if (T == 1)
					{
						// The teleport sound plays at you, not at the real Brain.
						SoundEngine.PlaySound(SoundID.Item8, p.Center);
						for (int i = 0; i < (int)E; i++)
							ArchUtil.Poof(SlotPos(p, i, (int)E, 0), DustID.Blood, 16, 4f);
					}
					if ((T - MindCharges) % 57 == 18 && T >= MindCharges)
						SoundEngine.PlaySound(SoundID.Roar with { Volume = 0.6f }, p.Center);
					MindStep(npc, npc, this, (int)D);
					// The tell: the real Brain drips blood. Constant with Scan, 0.35 s every 1.1 s without it.
					if (!Main.dedServ && ArchUtil.TellShowing(1.1f, 0.35f))
						ArchUtil.Dust(npc.Bottom + new Vector2(Main.rand.NextFloat(-30f, 30f), -10f), DustID.Blood, new Vector2(0, 2f), 1.3f, default, false);
					if (T >= MindEnd && ArchUtil.Server)
						End(npc);
					break;

				case BrainCrush:
					npc.velocity *= 0.9f;
					if (T == 1)
						SoundEngine.PlaySound(SoundID.NPCHit9, p.Center);
					if (T >= 108 && ArchUtil.Server)
						End(npc);
					break;

				case BrainWave:
					npc.velocity = Vector2.Zero;
					npc.Center = A;
					if (T == 1)
						SoundEngine.PlaySound(SoundID.Roar, npc.Center);
					if (T == 48 && ArchUtil.Server)
						ArchUtil.Shoot(npc, A, Vector2.Zero, ModContent.ProjectileType<ArchPsychicWave>(), 0.6f, ArchPsychicWave.PickAngle(A), npc.whoAmI);
					if (T >= 408 && ArchUtil.Server)
						End(npc);
					break;
			}
		}

		private static bool CreeperAI(NPC creeper)
		{
			int b = NPC.crimsonBoss;
			if (b < 0 || b >= Main.maxNPCs || !Main.npc[b].active || Main.npc[b].type != NPCID.BrainofCthulhu || !ArchUtil.IsArch(Main.npc[b]))
				return true;
			ArchMoves m = Main.npc[b].GetGlobalNPC<ArchMoves>();
			if (m.Move != BrainCrush || m.SpotCount == 0)
				return true;
			// Creeper Crush: the Creepers ring each player, with a gap on one side, then fly inward.
			int index = 0, total = 0;
			for (int i = 0; i < Main.maxNPCs; i++)
				if (Main.npc[i].active && Main.npc[i].type == NPCID.Creeper)
				{
					if (i < creeper.whoAmI)
						index++;
					total++;
				}
			int pc = m.SpotCount, ring = index % pc, slot = index / pc;
			int inRing = total / pc + (ring < total % pc ? 1 : 0);
			const float gap = 1.05f;
			float gapAt = m.D + ring * 1.3f;
			float ang = gapAt + gap / 2f + (MathHelper.TwoPi - gap) * (slot + 0.5f) / Math.Max(1, inRing);
			float radius = m.T < 36 ? 192f : m.T < 72 ? MathHelper.Lerp(192f, 16f, (m.T - 36) / 36f) : MathHelper.Lerp(16f, 192f, (m.T - 72) / 36f);
			Vector2 to = m.Spots[ring] + ang.ToRotationVector2() * radius;
			creeper.velocity = m.T < 36 ? (to - creeper.Center) * 0.2f : to - creeper.Center;
			return false;
		}

		// ───────────────────────────── Drawing (Scan rule) ─────────────────────────────

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (npc.type != NPCID.BrainofCthulhu)
				return true;
			Texture2D tex = TextureAssets.Npc[npc.type].Value;
			Rectangle f = npc.frame;
			Vector2 origin = f.Size() / 2f;
			void Draw(Vector2 center, Color c) =>
				spriteBatch.Draw(tex, center - screenPos + new Vector2(0, npc.gfxOffY), f, c, npc.rotation, origin, npc.scale, SpriteEffects.None, 0f);

			// Mind Games: only the real Brain, so the game's own Expert images don't muddle the illusions.
			if (Move == BrainMind && ArchUtil.IsArch(npc))
			{
				Draw(npc.Center, npc.GetAlpha(drawColor));
				return false;
			}
			// The game's Expert images: the real Brain is drawn solid and the images faint, which gives it away.
			// Without Scan everything is drawn equally faint, and the real one only shows solid briefly.
			if (!Main.expertMode || npc.life >= npc.lifeMax || ArchUtil.LocalScan)
				return true;
			float fade = 1f - (float)npc.life / npc.lifeMax;
			fade *= 2f;
			fade = MathHelper.Clamp(fade * fade, 0f, 1f);
			fade = Math.Max(fade, 0.35f);
			Player me = Main.LocalPlayer;
			float dx = Math.Abs(npc.Center.X - me.Center.X), dy = Math.Abs(npc.Center.Y - me.Center.Y);
			for (int i = 0; i < 4; i++)
			{
				Vector2 at = new Vector2(me.Center.X + (i == 0 || i == 2 ? dx : -dx), me.Center.Y + (i < 2 ? dy : -dy));
				Draw(at, npc.GetAlpha(Lighting.GetColor(at.ToTileCoordinates())) * fade);
			}
			if (ArchUtil.TellShowing(1.1f, 0.35f))
				Draw(npc.Center, npc.GetAlpha(drawColor));
			return false;
		}
	}
}
