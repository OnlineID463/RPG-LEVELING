using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RPGLeveling.Content.Bosses.Arch;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Bosses.Arch
{
	/// <summary>Batch 2: Queen Bee, Skeletron, Deerclops, Wall of Flesh.</summary>
	public partial class ArchMoves
	{
		public const byte QbGuard = 1, QbHive = 2, QbBarrage = 3;
		public const byte SkClap = 1, SkStorm = 2;
		public const byte DeLine = 1, DeHands = 2, DeBlizzard = 3;
		public const byte WofSweep = 1;

		// Server only.
		private int lastClap = -1, aggroPlayer = -1, aggroLeft;
		private int grudgeWait;
		private bool grudgeOut;
		private int surgeLeft, blizzardLeft, cd4 = -1;
		private float stormTurn;

		private static bool AppliesLater(int type) => type is NPCID.QueenBee or NPCID.SkeletronHead or NPCID.SkeletronHand
			or NPCID.Deerclops or NPCID.WallofFlesh or NPCID.WallofFleshEye || AppliesBatch3(type);

		/// <summary>Parts that follow their boss's move: Skeletron's hands during Hand Clap.</summary>
		private bool PartAI(NPC npc, out bool result)
		{
			result = true;
			if (npc.type == NPCID.SkeletronHand)
			{
				int h = (int)npc.ai[1];
				if (h < 0 || h >= Main.maxNPCs || !Main.npc[h].active || Main.npc[h].type != NPCID.SkeletronHead || !ArchUtil.IsArch(Main.npc[h]))
					return true;
				ArchMoves m = Main.npc[h].GetGlobalNPC<ArchMoves>();
				if (m.Move != SkClap)
					return true;
				ClapHand(npc, Main.npc[h], m);
				result = false;
				return true;
			}
			if (npc.type == NPCID.WallofFleshEye)
				return true; // the eyes keep their own AI; Eye Sweep draws from them
			return PartAI3(npc, out result);
		}

		private void DecideLater(NPC npc)
		{
			switch (npc.type)
			{
				case NPCID.QueenBee: QueenBeeDecide(npc); break;
				case NPCID.SkeletronHead: SkeletronDecide(npc); break;
				case NPCID.Deerclops: DeerclopsDecide(npc); break;
				case NPCID.WallofFlesh: WallDecide(npc); break;
				default: DecideBatch3(npc); break;
			}
		}

		/// <summary>Runs a move's tick. Returns whether the boss's own AI also runs (false = it pauses).</summary>
		private bool MoveLater(NPC npc)
		{
			switch (npc.type)
			{
				case NPCID.QueenBee: QueenBeeMove(npc); return false;
				case NPCID.SkeletronHead: SkeletronMove(npc); return false;
				case NPCID.Deerclops: DeerclopsMove(npc); return false;
				case NPCID.WallofFlesh: WallMove(npc); return true; // the wall keeps moving
				default: return MoveBatch3(npc);
			}
		}

		public override void PostAI(NPC npc)
		{
			if (npc.type == NPCID.WallofFlesh && ArchUtil.IsArch(npc))
				WallSpeed(npc);
			EaterRage(npc);
			TwinMechPost(npc);
			if (!ArchUtil.Server)
				return;
			if (npc.type == NPCID.SkeletronHead && ArchUtil.IsArch(npc))
				SkeletronTick(npc);
			if (npc.type == NPCID.Deerclops && ArchUtil.IsArch(npc))
				BlizzardTick(npc);
			PostAIBatch3(npc);
		}

		private static int CountMinions(int type, int owner, int ownerSlot = 1)
		{
			int n = 0;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC s = Main.npc[i];
				if (s.active && s.type == type && (int)s.ai[ownerSlot] == owner)
					n++;
			}
			return n;
		}

		// ───────────────────────────── Queen Bee ─────────────────────────────

		public static bool GuardsAlive(NPC qb) => CountMinions(ModContent.NPCType<ArchHornet>(), qb.whoAmI, 0) > 0;

		private void QueenBeeDecide(NPC npc)
		{
			if (!cdReady)
			{
				cdReady = true;
				cd1 = ArchUtil.Cd(npc, 5);
				cd2 = ArchUtil.Cd(npc, 10);
				cd3 = ArchUtil.Cd(npc, 3);
			}
			cd1--;
			cd2--;
			cd3--;
			float low = ArchUtil.Low(npc, 100f, 25f);
			Player p = ArchUtil.TargetOf(npc);
			var all = ArchUtil.Fighters(npc.Center);
			if (cd1 <= 0)
			{
				// Royal Guard: every 14 s, down to 8 s at 25% life.
				cd1 = ArchUtil.Cd(npc, MathHelper.Lerp(14f, 8f, low));
				Start(npc, QbGuard, p.whoAmI);
				int type = ModContent.NPCType<ArchHornet>();
				int n = Math.Min(10, 4 + 2 * (all.Count - 1)) - CountMinions(type, npc.whoAmI, 0);
				for (int i = 0; i < n; i++)
					ArchUtil.Spawn(npc, npc.Center + Main.rand.NextVector2Circular(60, 60), type, npc.whoAmI, i, Math.Max(1, n));
				return;
			}
			if (cd2 <= 0)
			{
				// Hive Mind: every 14 s, down to 8 s at 25% life. Damar (25 Dec): too weak, so 6 clouds
				// (was 3) and 3 more per extra player, at most 18. Each player's clouds form a ring round them.
				cd2 = ArchUtil.Cd(npc, MathHelper.Lerp(14f, 8f, low));
				Start(npc, QbHive, p.whoAmI);
				int players = Math.Max(1, all.Count), n = Math.Min(18, 6 + 3 * (players - 1));
				for (int i = 0; i < n; i++)
				{
					Player f = all.Count > 0 ? all[i % all.Count] : p;
					ArchUtil.Spawn(npc, npc.Center + Main.rand.NextVector2Circular(120, 80), ModContent.NPCType<ArchBeeCloud>(), f.whoAmI, npc.whoAmI,
						i / players, n / players + (i % players < n % players ? 1 : 0));
				}
				return;
			}
			if (ArchUtil.LifeFrac(npc) < 0.5f && cd3 <= 0)
			{
				// Beehive Barrage: below 50% life, every 6 s, then every 4 s under 25%.
				cd3 = ArchUtil.Cd(npc, ArchUtil.LifeFrac(npc) < 0.25f ? 4f : 6f);
				Start(npc, QbBarrage, p.whoAmI);
				D = Main.rand.NextFloat(MathHelper.TwoPi);
			}
		}

		private void QueenBeeMove(NPC npc)
		{
			Player p = ArchUtil.TargetOf(npc, Tgt);
			npc.direction = npc.spriteDirection = p.Center.X < npc.Center.X ? -1 : 1;
			switch (Move)
			{
				case QbGuard:
				case QbHive:
					ArchUtil.Fly(npc, p.Center + new Vector2(0, -10 * 16f), 6f, 20f);
					if (T == 1)
						SoundEngine.PlaySound(SoundID.Item97 with { Volume = Move == QbHive ? 1f : 0.7f }, npc.Center);
					if (T >= 30 && ArchUtil.Server)
						End(npc);
					break;
				case QbBarrage:
					ArchUtil.Fly(npc, p.Center, 5f, 25f);
					if (T == 1 || T == 49 || T == 97)
					{
						SoundEngine.PlaySound(SoundID.Item97, npc.Center);
						if (ArchUtil.Server)
						{
							var all = ArchUtil.Fighters(npc.Center);
							int count = Math.Min(18, 12 + 2 * (all.Count - 1));
							const float gap = 0.95f;
							// The gap moves to a new side every wave.
							D += MathHelper.PiOver2 + Main.rand.NextFloat(MathHelper.Pi);
							for (int i = 0; i < count; i++)
							{
								float a = D + gap / 2f + (MathHelper.TwoPi - gap) * (i + 0.5f) / count;
								Player near = ArchUtil.Nearest(npc.Center) ?? p;
								ArchUtil.Shoot(npc, npc.Center, a.ToRotationVector2() * 4.5f, ModContent.ProjectileType<ArchBee>(), 0.35f, near.whoAmI);
							}
							npc.netUpdate = true;
						}
					}
					if (T >= 130 && ArchUtil.Server)
						End(npc);
					break;
			}
		}

		// ───────────────────────────── Skeletron ─────────────────────────────

		private static int Hands(NPC head) => CountMinions(NPCID.SkeletronHand, head.whoAmI);

		private void SkeletronDecide(NPC npc)
		{
			if (!cdReady)
			{
				cdReady = true;
				cd1 = ArchUtil.Cd(npc, 4);
				cd2 = ArchUtil.Cd(npc, 8);
			}
			cd1--;
			cd2--;
			float low = ArchUtil.Low(npc, 100f, 25f);
			var all = ArchUtil.Fighters(npc.Center);
			if (all.Count == 0)
				return;
			if (cd1 <= 0 && Hands(npc) > 0)
			{
				// Hand Clap: every 9 s, down to 5 s. A random player, never the same twice in a row; he then goes
				// for that player for 4 s before going back to his usual target.
				cd1 = ArchUtil.Cd(npc, MathHelper.Lerp(9f, 5f, low));
				var pick = all.FindAll(f => f.whoAmI != lastClap);
				Player p = (pick.Count > 0 ? pick : all)[Main.rand.Next(pick.Count > 0 ? pick.Count : all.Count)];
				lastClap = p.whoAmI;
				aggroPlayer = p.whoAmI;
				aggroLeft = ArchUtil.Secs(4);
				Start(npc, SkClap, p.whoAmI);
				return;
			}
			if (cd2 <= 0)
			{
				// Skull Storm: every 12 s, down to 8 s.
				cd2 = ArchUtil.Cd(npc, MathHelper.Lerp(12f, 8f, low));
				Start(npc, SkStorm, ArchUtil.TargetOf(npc).whoAmI);
				stormTurn = 0f;
			}
		}

		private void SkeletronMove(NPC npc)
		{
			Player p = ArchUtil.TargetOf(npc, Tgt);
			if (Move == SkClap)
			{
				ArchUtil.Fly(npc, p.Center + new Vector2(0, -14 * 16f), 7f, 15f);
				npc.rotation *= 0.9f;
				if (T == 1)
					SoundEngine.PlaySound(SoundID.NPCHit2, p.Center);
				if (T == 30)
				{
					A = p.Center; // they slam at your height as it was when they started to move
					if (ArchUtil.Server)
						npc.netUpdate = true;
				}
				if (T >= 93 && ArchUtil.Server)
					End(npc);
				return;
			}
			// Skull Storm: he spins toward you and fires 5 waves.
			npc.rotation += 0.3f;
			ArchUtil.Fly(npc, p.Center, 4.5f, 20f);
			if (T == 1)
				SoundEngine.PlaySound(SoundID.Roar, npc.Center);
			int w = (T - 30) / 36;
			if (T >= 30 && (T - 30) % 36 == 0 && w < 5)
			{
				SoundEngine.PlaySound(SoundID.Item8, npc.Center);
				if (ArchUtil.Server)
				{
					var all = ArchUtil.Fighters(npc.Center);
					Player f = all.Count > 0 ? all[w % all.Count] : p;
					int count = Math.Min(13, 7 + 2 * (all.Count - 1));
					stormTurn += (w % 2 == 0 ? 1 : -1) * MathHelper.ToRadians(Main.rand.NextFloat(20f, 40f));
					float aim = (f.Center - npc.Center).ToRotation() + stormTurn, spread = MathHelper.ToRadians(60f);
					for (int i = 0; i < count; i++)
					{
						float a = aim - spread / 2f + spread * i / (count - 1);
						Vector2 v = a.ToRotationVector2() * 10f;
						ArchUtil.Spawn(npc, npc.Center, ModContent.NPCType<ArchSkull>(), 0f, v.X, v.Y, npc.whoAmI);
					}
				}
			}
			if (T >= 30 + 4 * 36 + 30 && ArchUtil.Server)
				End(npc);
		}

		private static void ClapHand(NPC hand, NPC head, ArchMoves m)
		{
			Player p = ArchUtil.TargetOf(head, m.Tgt);
			float side = hand.ai[0] < 0 ? -1f : 1f;
			const float reach = 13 * 16f;
			Vector2 to;
			if (m.T < 30)
			{
				to = p.Center + new Vector2(side * reach, 0f); // they follow your height until they move
				hand.velocity = (to - hand.Center) * 0.25f;
			}
			else if (m.T < 42)
			{
				float f = (m.T - 30) / 12f;
				to = m.A + new Vector2(side * MathHelper.Lerp(reach, 22f, f), 0f);
				hand.velocity = to - hand.Center;
			}
			else if (m.T < 57)
			{
				to = m.A + new Vector2(side * 22f, 0f);
				hand.velocity = to - hand.Center;
				if (m.T == 42)
					SoundEngine.PlaySound(SoundID.NPCHit2 with { Pitch = -0.3f }, hand.Center);
			}
			else
				hand.velocity *= 0.85f;
		}

		private void SkeletronTick(NPC npc)
		{
			if (aggroLeft > 0)
			{
				aggroLeft--;
				if (aggroPlayer >= 0 && Main.player[aggroPlayer].active && !Main.player[aggroPlayer].dead)
					npc.target = aggroPlayer;
			}
			if (Hands(npc) > 0)
				return;
			// Grudge Skull: once both hands are gone, one homing skull per player. The next batch's timer only
			// starts once every skull is gone.
			int type = ModContent.NPCType<ArchSkull>();
			if (grudgeOut)
			{
				for (int i = 0; i < Main.maxNPCs; i++)
					if (Main.npc[i].active && Main.npc[i].type == type && Main.npc[i].ai[0] == 1f && (int)Main.npc[i].ai[3] == npc.whoAmI)
						return;
				grudgeOut = false;
				grudgeWait = 0;
			}
			if (++grudgeWait < ArchUtil.Cd(npc, MathHelper.Lerp(10f, 5f, ArchUtil.Low(npc, 100f, 25f))))
				return;
			foreach (Player f in ArchUtil.Fighters(npc.Center))
				ArchUtil.Spawn(npc, npc.Center, type, 1f, f.whoAmI, 0f, npc.whoAmI);
			SoundEngine.PlaySound(SoundID.Item8, npc.Center);
			grudgeOut = true;
		}

		// ───────────────────────────── Deerclops ─────────────────────────────

		private void DeerclopsDecide(NPC npc)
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
			cd3--;
			float low = ArchUtil.Low(npc, 100f, 25f);
			Player p = ArchUtil.TargetOf(npc);
			if (npc.velocity.Y != 0f)
				return;
			if (cd1 <= 0)
			{
				// Ice Line: every 9 s, down to 5 s.
				cd1 = ArchUtil.Cd(npc, MathHelper.Lerp(9f, 5f, low));
				Start(npc, DeLine, p.whoAmI);
				return;
			}
			if (cd2 <= 0)
			{
				// Shadow Hands: every 12 s, down to 7 s.
				cd2 = ArchUtil.Cd(npc, MathHelper.Lerp(12f, 7f, low));
				Start(npc, DeHands, p.whoAmI);
				return;
			}
			if (ArchUtil.LifeFrac(npc) <= 0.5f && cd3 <= 0)
			{
				// Blizzard Roar: from 50% life, every 14 s, down to 9 s at 25%.
				cd3 = ArchUtil.Cd(npc, MathHelper.Lerp(14f, 9f, ArchUtil.Low(npc, 50f, 25f)));
				Start(npc, DeBlizzard, p.whoAmI);
				D = Main.rand.NextBool() ? 1f : -1f;
			}
		}

		/// <summary>The top of the first solid ground at or below a point (up to 40 tiles down).</summary>
		public static float GroundBelow(Vector2 at)
		{
			int x = (int)(at.X / 16f), y = (int)(at.Y / 16f);
			for (int j = y; j < y + 40; j++)
			{
				if (!WorldGen.InWorld(x, j, 5))
					break;
				Tile t = Main.tile[x, j];
				if (t.HasTile && !t.IsActuated && (Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType]))
					return j * 16f;
			}
			return at.Y + 24f;
		}

		private static bool NearCampfire(Player p, int tiles)
		{
			int cx = (int)(p.Center.X / 16f), cy = (int)(p.Center.Y / 16f);
			for (int i = cx - tiles; i <= cx + tiles; i++)
				for (int j = cy - tiles; j <= cy + tiles; j++)
					if (WorldGen.InWorld(i, j, 1) && Main.tile[i, j].HasTile && Main.tile[i, j].TileType == TileID.Campfire)
						return true;
			return false;
		}

		private void DeerclopsMove(NPC npc)
		{
			Player p = ArchUtil.TargetOf(npc, Tgt);
			npc.velocity.X *= 0.8f;
			switch (Move)
			{
				case DeLine:
					if (T == 1)
						SoundEngine.PlaySound(SoundID.DeerclopsStep, npc.Center);
					if (T < 30 && T % 2 == 0)
						ArchUtil.Dust(npc.Bottom + new Vector2(Main.rand.NextFloat(-40f, 40f), -4f), DustID.Ice, new Vector2(Main.rand.NextFloat(-3f, 3f), -1f), 1.3f);
					if (T == 30 && ArchUtil.Server)
					{
						// One pair of lines toward each player: on the ground, then 0.4 s later at the player's height.
						// Pairs going the same way come 0.8 s apart.
						int left = 0, right = 0;
						foreach (Player f in ArchUtil.Fighters(npc.Center))
						{
							float dir = f.Center.X < npc.Center.X ? -1f : 1f;
							int delay = 48 * (dir < 0 ? left++ : right++);
							float ground = GroundBelow(new Vector2(npc.Center.X, npc.Bottom.Y - 8f));
							int type = ModContent.ProjectileType<ArchIceLine>();
							ArchUtil.Shoot(npc, new Vector2(npc.Center.X, ground), new Vector2(dir * 9f, 0f), type, 0.5f, delay, f.whoAmI, 0f);
							ArchUtil.Shoot(npc, new Vector2(npc.Center.X, ground), new Vector2(dir * 9f, 0f), type, 0.5f, delay + 24, f.whoAmI, 1f);
						}
					}
					if (T >= 50 && ArchUtil.Server)
						End(npc);
					break;

				case DeHands:
					if (T == 1)
						SoundEngine.PlaySound(SoundID.Item104, p.Center);
					if (!Main.dedServ && T < 60)
					{
						Player me = Main.LocalPlayer;
						// Darkness creeping in from the edges, and the hands rising around you.
						Vector2 edge = me.Center + new Vector2(Main.rand.NextBool() ? -1 : 1, Main.rand.NextFloat(-1f, 1f)) * new Vector2(Main.screenWidth / 2f, Main.screenHeight / 2f);
						ArchUtil.Dust(edge, DustID.Shadowflame, (me.Center - edge) * 0.01f, 2f, new Color(10, 10, 10));
						ArchUtil.Dust(me.Bottom + new Vector2(Main.rand.NextFloat(-40f, 40f), 0f), DustID.Shadowflame, new Vector2(0, -2f), 1.4f, new Color(10, 10, 10));
					}
					if (T == 60 && !Main.dedServ && !Main.LocalPlayer.dead && Vector2.Distance(Main.LocalPlayer.Center, npc.Center) < 200 * 16f
						&& !NearCampfire(Main.LocalPlayer, 4))
					{
						ArchUtil.HurtLocal(npc, 0.45f, Main.LocalPlayer.Center + new Vector2(0, 8));
						Main.LocalPlayer.AddBuff(BuffID.Webbed, 60);
					}
					if (T >= 70 && ArchUtil.Server)
						End(npc);
					break;

				case DeBlizzard:
					if (T == 1)
						SoundEngine.PlaySound(SoundID.DeerclopsScream, npc.Center);
					if (T >= 36 && ArchUtil.Server)
					{
						blizzardLeft = ArchUtil.Secs(4);
						E = D;
						End(npc);
					}
					break;
			}
		}

		/// <summary>Blizzard Roar: for 4 s, 8 ice chunks a second cross each player at random heights.</summary>
		private void BlizzardTick(NPC npc)
		{
			if (blizzardLeft <= 0)
				return;
			blizzardLeft--;
			if (blizzardLeft % 7 != 0)
				return;
			float wind = E == 0 ? 1f : E;
			foreach (Player f in ArchUtil.Fighters(npc.Center))
			{
				Vector2 at = f.Center + new Vector2(-wind * 60 * 16f, Main.rand.NextFloat(-22f, 12f) * 16f);
				ArchUtil.Shoot(npc, at, new Vector2(wind * Main.rand.NextFloat(9f, 11f), Main.rand.NextFloat(-0.5f, 0.5f)),
					ModContent.ProjectileType<ArchDustShot>(), 0.4f, 2f);
			}
		}

		// ───────────────────────────── Wall of Flesh ─────────────────────────────

		private void WallDecide(NPC npc)
		{
			if (!cdReady)
			{
				cdReady = true;
				cd1 = ArchUtil.Cd(npc, 5);
				cd2 = ArchUtil.Cd(npc, 3);
				cd3 = ArchUtil.Cd(npc, 4);
			}
			cd1--;
			cd2--;
			cd3--;
			float low = ArchUtil.Low(npc, 100f, 25f);
			var all = ArchUtil.Fighters(npc.Center);
			if (all.Count == 0)
				return;
			if (cd2 <= 0)
			{
				// Hungry Tether: every 12 s, down to 7 s. One per player at once, never two on the same player.
				cd2 = ArchUtil.Cd(npc, MathHelper.Lerp(12f, 7f, low));
				int type = ModContent.NPCType<ArchHungry>();
				var taken = new HashSet<int>();
				for (int i = 0; i < Main.maxNPCs; i++)
					if (Main.npc[i].active && Main.npc[i].type == type)
						taken.Add((int)Main.npc[i].ai[0]);
				foreach (Player f in all)
					if (!taken.Contains(f.whoAmI))
						ArchUtil.Spawn(npc, npc.Center, type, f.whoAmI, npc.whoAmI);
				SoundEngine.PlaySound(SoundID.NPCDeath13, npc.Center);
			}
			if (ArchUtil.LifeFrac(npc) <= 0.5f && cd3 <= 0)
			{
				// Flesh Surge: from 50% life, every 14 s, down to 9 s at 25%. 1.5 times faster for 3 s and 6 leeches.
				cd3 = ArchUtil.Cd(npc, MathHelper.Lerp(14f, 9f, ArchUtil.Low(npc, 50f, 25f)));
				surgeLeft = ArchUtil.Secs(3);
				npc.netUpdate = true;
				SoundEngine.PlaySound(SoundID.Roar, npc.Center);
				for (int i = 0; i < 6; i++)
				{
					Player f = all[i % all.Count];
					int id = ArchUtil.Spawn(npc, npc.Center, NPCID.LeechHead);
					if (id >= 0)
					{
						Main.npc[id].velocity = Vector2.Normalize(f.Center - npc.Center + new Vector2(0.1f, 0)) * 8f + Main.rand.NextVector2Circular(2, 2);
						Main.npc[id].netUpdate = true;
					}
				}
			}
			if (cd1 <= 0)
			{
				// Eye Sweep: every 10 s, down to 6 s. Two beams from 50% life.
				cd1 = ArchUtil.Cd(npc, MathHelper.Lerp(10f, 6f, low));
				SetUpSweep(npc, all);
			}
		}

		private static void Eyes(NPC wall, out NPC upper, out NPC lower)
		{
			upper = lower = null;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC e = Main.npc[i];
				if (!e.active || e.type != NPCID.WallofFleshEye)
					continue;
				if (upper == null || e.Center.Y < upper.Center.Y)
					upper = e;
				if (lower == null || e.Center.Y > lower.Center.Y)
					lower = e;
			}
		}

		/// <summary>
		/// Eye Sweep layout. Spots hold, per beam: (start side: -1 starts at the top, 1 at the bottom; eye: 0 upper,
		/// 1 lower), then (furthest player's distance, the height the beam stops at, measured there).
		/// </summary>
		private void SetUpSweep(NPC npc, List<Player> all)
		{
			Eyes(npc, out NPC upper, out NPC lower);
			if (upper == null)
				return;
			Player far = all[0];
			foreach (Player f in all)
				if (Math.Abs(f.Center.X - npc.Center.X) > Math.Abs(far.Center.X - npc.Center.X))
					far = f;
			float facing = far.Center.X < npc.Center.X ? -1f : 1f;
			float xFar = Math.Max(160f, Math.Abs(far.Center.X - npc.Center.X));
			float floor = GroundBelow(far.Bottom - new Vector2(0, 8)), top = floor - 42 * 16f;
			Start(npc, WofSweep, far.whoAmI);
			A = new Vector2(facing, 0f);
			if (ArchUtil.LifeFrac(npc) <= 0.5f && lower != null && lower != upper)
			{
				// Both eyes close in from above and below and stop with a 9-tile strip between them.
				float mid = MathHelper.Clamp(far.Center.Y + Main.rand.NextFloat(-6f, 6f) * 16f, top + 10 * 16f, floor - 6 * 16f);
				AddSpot(new Vector2(-1f, 0f));
				AddSpot(new Vector2(xFar, mid - 4.5f * 16f));
				AddSpot(new Vector2(1f, 1f));
				AddSpot(new Vector2(xFar, mid + 4.5f * 16f));
				return;
			}
			// One random eye. Three times out of four it starts on the side you are on, so you have to move.
			bool high = far.Center.Y < (upper.Center.Y + (lower ?? upper).Center.Y) / 2f;
			float start = (Main.rand.NextFloat() < 0.75f) == high ? -1f : 1f;
			float stop = start < 0 ? floor - 8 * 16f : top + 8 * 16f;
			AddSpot(new Vector2(start, Main.rand.NextBool() ? 0f : 1f));
			AddSpot(new Vector2(xFar, stop));
		}

		private void WallMove(NPC npc)
		{
			Eyes(npc, out NPC upper, out NPC lower);
			if (upper == null)
			{
				if (ArchUtil.Server)
					End(npc);
				return;
			}
			const int charge = 48, hold = 24, sweep = 90;
			const float arc = 50f * MathHelper.Pi / 180f, len = 110 * 16f;
			float facing = A.X == 0 ? 1f : A.X;
			for (int b = 0; b + 1 < SpotCount; b += 2)
			{
				NPC eye = Spots[b].Y < 0.5f ? upper : lower ?? upper;
				float startSign = Spots[b].X;
				float a0 = startSign * arc;
				float a1 = (float)Math.Atan2(Spots[b + 1].Y - eye.Center.Y, Spots[b + 1].X);
				if (T == 1)
					SoundEngine.PlaySound(SoundID.Item13, eye.Center);
				if (T < charge)
				{
					Vector2 look = new Vector2(facing * (float)Math.Cos(a0), (float)Math.Sin(a0));
					ArchUtil.Dust(eye.Center + look * 30f + Main.rand.NextVector2Circular(20, 20), DustID.RedTorch, -look * 1.5f, 1.4f);
					ArchBeamDraw.Add(eye.Center, look.ToRotation(), len, 3f, new Color(255, 40, 40) * (0.25f + 0.4f * T / charge));
					continue;
				}
				float u = Math.Clamp((T - charge - hold) / (float)sweep, 0f, 1f);
				float a = MathHelper.Lerp(a0, a1, (float)Math.Pow(u, 1.25));
				Vector2 dir = new Vector2(facing * (float)Math.Cos(a), (float)Math.Sin(a));
				Vector2 from = eye.Center;
				Lighting.AddLight(from + dir * 200f, 1f, 0.3f, 0.3f);
				if (!Main.dedServ)
				{
					// Damar (24 Dec): a real laser instead of a line of dust.
					ArchBeamDraw.Add(from, dir.ToRotation(), len, 32f, new Color(255, 45, 45));
					if (T % 3 == 0)
						ArchUtil.Dust(from + dir * Main.rand.NextFloat(20f, len), DustID.RedTorch, Vector2.Zero, 1.4f);
					Player me = Main.LocalPlayer;
					Vector2 rel = me.Center - from;
					float along = Vector2.Dot(rel, dir);
					if (along > 0 && along < len && Math.Abs(rel.X * dir.Y - rel.Y * dir.X) < 16f + me.width / 2f)
						ArchUtil.HurtLocal(npc, 0.9f, from);
				}
			}
			if (T >= charge + hold + sweep && ArchUtil.Server)
				End(npc);
		}

		/// <summary>
		/// He walks 1.2 times as fast (Flesh Surge: 1.5 times on top), up to 25 tiles a second; never slower than the
		/// normal Wall of Flesh would be.
		/// </summary>
		private void WallSpeed(NPC npc)
		{
			if (surgeLeft > 0)
				surgeLeft--;
			float v = Math.Abs(npc.velocity.X);
			if (v <= 0f)
				return;
			float mult = 1.2f * (surgeLeft > 0 ? 1.5f : 1f);
			float boosted = Math.Max(v, Math.Min(v * mult, 25f * 16f / 60f));
			npc.velocity.X = Math.Sign(npc.velocity.X) * boosted;
		}
	}

	/// <summary>Hooks on the bosses' own projectiles for the Arch moves.</summary>
	public class ArchProjectileHooks : GlobalProjectile
	{
		public override bool InstancePerEntity => true;

		public override bool AppliesToEntity(Projectile entity, bool lateInstantiation) => entity.type == ProjectileID.Stinger || entity.type == ProjectileID.EyeLaser;

		private bool triple;

		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			if (source is not EntitySource_Parent { Entity: NPC npc } || !ArchUtil.Server)
				return;
			// Royal Guard: while a guard lives, Queen Bee's stinger shots fire 3 at once (added on its first tick, once
			// its damage has been scaled).
			if (projectile.type == ProjectileID.Stinger && npc.type == NPCID.QueenBee && ArchUtil.IsArch(npc) && ArchMoves.GuardsAlive(npc))
				triple = true;
			// Eye Sweep replaces the eyes' own lasers while it runs.
			if (npc.type == NPCID.WallofFleshEye && Main.wofNPCIndex >= 0 && Main.npc[Main.wofNPCIndex].active
				&& ArchUtil.IsArch(Main.npc[Main.wofNPCIndex]) && Main.npc[Main.wofNPCIndex].GetGlobalNPC<ArchMoves>().Move == ArchMoves.WofSweep)
				projectile.Kill();
		}

		public override void PostAI(Projectile projectile)
		{
			if (!triple)
				return;
			triple = false;
			for (int s = -1; s <= 1; s += 2)
				Projectile.NewProjectile(projectile.GetSource_FromThis(), projectile.Center, projectile.velocity.RotatedBy(0.25f * s),
					projectile.type, projectile.damage, projectile.knockBack, projectile.owner);
		}
	}
}
