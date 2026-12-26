using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Bosses.Arch;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Content.Bosses.Arch
{
	/// <summary>Shared setup for the Arch Tempered minions: no bestiary entry, no loot, never spawn on their own.</summary>
	public abstract class ArchMinion : ModNPC
	{
		public override void SetStaticDefaults()
		{
			NPCID.Sets.NPCBestiaryDrawOffset[Type] = new NPCID.Sets.NPCBestiaryDrawModifiers { Hide = true };
		}

		protected void Base(int w, int h, int life)
		{
			NPC.width = w;
			NPC.height = h;
			NPC.lifeMax = life;
			NPC.damage = 10;
			NPC.defense = 0;
			NPC.knockBackResist = 0f;
			NPC.noGravity = true;
			NPC.noTileCollide = true;
			NPC.value = 0;
			NPC.npcSlots = 0f;
			NPC.HitSound = SoundID.NPCHit1;
			NPC.DeathSound = SoundID.NPCDeath1;
		}

		public override bool CheckActive() => false;
	}

	/// <summary>
	/// King Slime's Ninja's Escape. ai[0] = King Slime, ai[1] = its player, ai[2] = 1 for the real ninja, ai[3] = timer.
	/// The real one shares King Slime's life and takes 25% more damage; a shadow clone pops after 6 hits.
	/// </summary>
	public class ArchNinja : ArchMinion
	{
		public override string Texture => "Terraria/Images/Ninja";
		public const int Out = 30, Cycle = 72, Back = 42, End = Out + 3 * Cycle + Back;
		private int hits;
		private int side;

		public bool Real => NPC.ai[2] == 1f;

		public override void SetDefaults()
		{
			Base(28, 40, 200);
			NPC.HitSound = SoundID.NPCHit1;
		}

		public override void AI()
		{
			int k = (int)NPC.ai[0];
			NPC ks = k >= 0 && k < Main.maxNPCs ? Main.npc[k] : null;
			if (ks == null || !ks.active || ks.type != NPCID.KingSlime)
			{
				ArchUtil.Poof(NPC.Center, DustID.Smoke, 12);
				NPC.active = false;
				return;
			}
			NPC.damage = ArchUtil.MinionDamage(ks, 0.6f);
			Player p = ArchUtil.TargetOf(NPC, (int)NPC.ai[1]);
			int t = (int)++NPC.ai[3];
			NPC.rotation += NPC.velocity.X * 0.02f;

			if (t < Out)
			{
				ArchUtil.Fly(NPC, p.Center + new Vector2(Math.Sign(NPC.Center.X - p.Center.X + 0.1f) * 288f, -48f), 16f, 8f);
				return;
			}
			if (t >= Out + 3 * Cycle)
			{
				ArchUtil.Fly(NPC, ks.Center, 20f, 6f);
				if (t >= End || (t > Out + 3 * Cycle + 10 && Vector2.Distance(NPC.Center, ks.Center) < 40f))
				{
					ArchUtil.Poof(NPC.Center, DustID.Smoke, 10);
					if (ArchUtil.Server)
						ArchUtil.Remove(NPC);
				}
				return;
			}
			int c = (t - Out) % Cycle, cycle = (t - Out) / Cycle;
			if (c == 0)
				side = (cycle % 2 == 0 ? 1 : -1) * (NPC.Center.X < p.Center.X ? -1 : 1);
			if (c < 24)
				ArchUtil.Fly(NPC, p.Center + new Vector2(side * 288f, -48f), 22f, 5f);
			else if (c == 24)
			{
				NPC.velocity = (p.Center - NPC.Center).SafeNormalize(Vector2.UnitX) * 24f;
				SoundEngine.PlaySound(SoundID.Item1, NPC.Center);
				NPC.netUpdate = true;
			}
			else if (c < 45)
			{
				// keeps dashing
			}
			else if (c == 45)
			{
				NPC.velocity *= 0.3f;
				SoundEngine.PlaySound(SoundID.Item1, NPC.Center);
				if (ArchUtil.Server)
				{
					float a = (p.Center - NPC.Center).ToRotation();
					for (int i = -2; i <= 2; i++)
						Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, (a + i * 0.2f).ToRotationVector2() * 9f,
							ModContent.ProjectileType<ArchShuriken>(), ArchUtil.ProjDamage(ks, 0.45f), 0f, Main.myPlayer, p.whoAmI);
				}
			}
			else
				NPC.velocity *= 0.85f;
		}

		public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
		{
			if (Real)
			{
				modifiers.FinalDamage *= 1.25f;
				return;
			}
			if (++hits >= 6)
				modifiers.SetInstantKill();
			else
				modifiers.SetMaxDamage(1);
		}

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			Texture2D tex = TextureAssets.Ninja.Value;
			// Scan rule (Damar, 24 Dec): a shadow clone shows dark all the time with Scan, and only for 0.25 s every
			// 1.6 s without it. Scan's description never mentions this.
			bool dark = !Real && ArchUtil.TellShowing(1.6f, 0.25f, NPC.whoAmI * 0.37f);
			Color c = dark ? new Color(40, 30, 60, 255) : drawColor;
			spriteBatch.Draw(tex, NPC.Center - screenPos + new Vector2(0, NPC.gfxOffY), null, c, NPC.rotation, tex.Size() / 2f, 1f, SpriteEffects.None, 0f);
			return false;
		}
	}

	/// <summary>King Slime's Royal Decree court. Each one still alive after 6 s heals King Slime by 5% (split by players).</summary>
	public class ArchCourtSlime : ArchMinion
	{
		public override string Texture => "Terraria/Images/NPC_" + NPCID.BlueSlime;
		public int Owner = -1;
		private int age;

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.BlueSlime];
		}

		public override void SetDefaults()
		{
			NPC.CloneDefaults(NPCID.BlueSlime);
			AIType = NPCID.BlueSlime;
			AnimationType = NPCID.BlueSlime;
			NPC.lifeMax = 120;
			NPC.value = 0;
			NPC.npcSlots = 0f;
			NPC.color = new Color(255, 205, 40, 150);
			NPC.knockBackResist = 0.1f; // Damar (26 Dec): they were thrown around far too much; now 10% of a normal slime's
			NPC.alpha = 60;
			// Damar (24 Dec): bigger, so they stand out as the thing to kill first.
			NPC.scale = 1.6f;
			NPC.width = (int)(NPC.width * 1.6f);
			NPC.height = (int)(NPC.height * 1.6f);
		}

		public override void AI()
		{
			bool owned = Owner >= 0 && Owner < Main.maxNPCs && Main.npc[Owner].active && Main.npc[Owner].type == NPCID.KingSlime;
			if (owned)
				NPC.damage = ArchUtil.MinionDamage(Main.npc[Owner], 0.5f);
			// Damar (24 Dec): much tougher, each 3% of King Slime's max life, so they take a real effort to clear.
			if (owned && age == 0 && ArchUtil.Server)
			{
				NPC.lifeMax = NPC.life = Math.Max(120, (int)(Main.npc[Owner].lifeMax * 0.03f));
				NPC.netUpdate = true;
			}
			// A gold trail runs to the King while the slime lives, brighter as its heal gets close.
			if (owned && !Main.dedServ && Main.rand.NextFloat() < 0.2f + 0.6f * age / 360f)
			{
				Vector2 to = Main.npc[Owner].Center - NPC.Center;
				ArchUtil.Dust(NPC.Center + to * Main.rand.NextFloat(), DustID.GoldCoin, Vector2.Zero, 1.1f);
			}
			if (!ArchUtil.Server || ++age < 360)
				return;
			if (Owner >= 0 && Owner < Main.maxNPCs && Main.npc[Owner].active && Main.npc[Owner].type == NPCID.KingSlime)
			{
				NPC ks = Main.npc[Owner];
				int players = Math.Max(1, ArchUtil.Fighters(ks.Center).Count);
				int heal = (int)(ks.lifeMax * 0.06f / players); // 6% each (24% from a full court, solo)
				ks.life = Math.Min(ks.lifeMax, ks.life + heal);
				ks.HealEffect(heal);
				ks.netUpdate = true;
			}
			ArchUtil.Remove(NPC);
		}

		public override void OnKill() { }
	}

	/// <summary>
	/// A Servant of Cthulhu for the Eye's moves. ai[0] = 0: flies straight (ai[2], ai[3] = velocity) for ai[1] ticks.
	/// ai[0] = 1: a Watcher circling the Eye ai[1] at angle ai[2], firing a slow laser every 3 s.
	/// </summary>
	public class ArchServant : ArchMinion
	{
		public override string Texture => "Terraria/Images/NPC_" + NPCID.ServantofCthulhu;
		private int t;

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.ServantofCthulhu];
		}

		public override void SetDefaults()
		{
			Base(22, 22, 30);
			NPC.HitSound = SoundID.NPCHit1;
			NPC.DeathSound = SoundID.NPCDeath1;
		}

		public override void AI()
		{
			t++;
			if (NPC.ai[0] == 0f)
			{
				if (t == 1)
					NPC.velocity = new Vector2(NPC.ai[2], NPC.ai[3]);
				NPC.rotation = NPC.velocity.ToRotation() - MathHelper.PiOver2;
				if (t >= NPC.ai[1] && ArchUtil.Server)
					ArchUtil.Remove(NPC);
				return;
			}
			int e = (int)NPC.ai[1];
			if (e < 0 || e >= Main.maxNPCs || !Main.npc[e].active || Main.npc[e].type != NPCID.EyeofCthulhu)
			{
				if (ArchUtil.Server)
					ArchUtil.Remove(NPC);
				return;
			}
			NPC eye = Main.npc[e];
			NPC.damage = ArchUtil.MinionDamage(eye, 0.4f);
			float ang = NPC.ai[2] + (Main.GameUpdateCount % 100000) * 0.02f;
			Vector2 to = eye.Center + ang.ToRotationVector2() * 104f;
			NPC.velocity = (to - NPC.Center) * 0.3f;
			Player p = ArchUtil.Nearest(NPC.Center);
			if (p != null)
				NPC.rotation = (p.Center - NPC.Center).ToRotation() - MathHelper.PiOver2;
			if (++NPC.ai[3] >= 180)
			{
				NPC.ai[3] = 0;
				if (ArchUtil.Server)
				{
					var all = ArchUtil.Fighters(NPC.Center);
					if (all.Count > 0)
					{
						Player aim = all[Main.rand.Next(all.Count)];
						ArchUtil.Shoot(eye, NPC.Center, (aim.Center - NPC.Center).SafeNormalize(Vector2.UnitX) * 5f, ModContent.ProjectileType<ArchWatcherLaser>(), 0.3f);
					}
				}
				SoundEngine.PlaySound(SoundID.Item33 with { Volume = 0.5f }, NPC.Center);
			}
		}

		public override void FindFrame(int frameHeight)
		{
			NPC.frameCounter++;
			if (NPC.frameCounter >= 8)
			{
				NPC.frameCounter = 0;
				NPC.frame.Y = (NPC.frame.Y + frameHeight) % (frameHeight * Main.npcFrameCount[Type]);
			}
		}
	}

	/// <summary>
	/// Brain of Cthulhu's Mind Games: a copy of the Brain. ai[0] = the Brain, ai[1] = its slot. It can't be hit until
	/// the charges start, then pops in one hit. Half the Brain's damage.
	/// </summary>
	public class ArchBrainIllusion : ArchMinion
	{
		public override string Texture => "Terraria/Images/NPC_" + NPCID.BrainofCthulhu;

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.BrainofCthulhu];
		}

		public override void SetDefaults()
		{
			Base(160, 110, 100);
			NPC.HitSound = SoundID.NPCHit9;
			NPC.DeathSound = SoundID.NPCDeath11;
			NPC.dontTakeDamage = true;
		}

		public override void AI()
		{
			int b = (int)NPC.ai[0];
			NPC brain = b >= 0 && b < Main.maxNPCs ? Main.npc[b] : null;
			ArchMoves m = brain != null && brain.active && brain.type == NPCID.BrainofCthulhu ? brain.GetGlobalNPC<ArchMoves>() : null;
			if (m == null || m.Move != ArchMoves.BrainMind || m.T >= ArchMoves.MindEnd)
			{
				ArchUtil.Poof(NPC.Center, DustID.Blood, 20, 4f);
				if (ArchUtil.Server)
					ArchUtil.Remove(NPC);
				return;
			}
			NPC.damage = ArchUtil.MinionDamage(brain, 0.5f);
			NPC.dontTakeDamage = m.T < ArchMoves.MindCharges;
			NPC.frame = brain.frame;
			NPC.direction = brain.direction;
			ArchMoves.MindStep(NPC, brain, m, (int)NPC.ai[1]);
		}

		public override void FindFrame(int frameHeight) { }

		public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers) => modifiers.SetInstantKill();

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			Texture2D tex = TextureAssets.Npc[NPCID.BrainofCthulhu].Value;
			Rectangle f = NPC.frame;
			spriteBatch.Draw(tex, NPC.Center - screenPos + new Vector2(0, NPC.gfxOffY), f, NPC.GetAlpha(drawColor), NPC.rotation, f.Size() / 2f, NPC.scale, SpriteEffects.None, 0f);
			return false;
		}
	}

	/// <summary>Plays an NPC's frames in a loop.</summary>
	internal static class Frames
	{
		public static void Loop(NPC npc, int frameHeight, int ticks)
		{
			if (++npc.frameCounter >= ticks)
			{
				npc.frameCounter = 0;
				npc.frame.Y = (npc.frame.Y + frameHeight) % (frameHeight * Main.npcFrameCount[npc.type]);
			}
		}
	}

	/// <summary>
	/// Queen Bee's Royal Guard: a Moss Hornet that circles her, then dives at the nearest player, 0.4 s after the
	/// one before. ai[0] = Queen Bee, ai[1] = its place, ai[2] = guards in the group, ai[3] = timer. Dies in 3 hits.
	/// </summary>
	public class ArchHornet : ArchMinion
	{
		public override string Texture => "Terraria/Images/NPC_" + NPCID.MossHornet;
		private int hits;

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.MossHornet];
		}

		public override void SetDefaults()
		{
			Base(34, 34, 60);
			NPC.HitSound = SoundID.NPCHit1;
			NPC.DeathSound = SoundID.NPCDeath1;
		}

		public override void AI()
		{
			int q = (int)NPC.ai[0];
			if (q < 0 || q >= Main.maxNPCs || !Main.npc[q].active || Main.npc[q].type != NPCID.QueenBee)
			{
				if (ArchUtil.Server)
					ArchUtil.Remove(NPC);
				return;
			}
			NPC qb = Main.npc[q];
			NPC.damage = ArchUtil.MinionDamage(qb, 0.5f);
			int t = (int)++NPC.ai[3], n = Math.Max(1, (int)NPC.ai[2]), i = (int)NPC.ai[1];
			int cycle = 102 + n * 24 + 60, c = t % cycle, dive = 102 + i * 24;
			if (c >= dive && c < dive + 45)
			{
				if (c == dive)
				{
					Player p = ArchUtil.Nearest(NPC.Center);
					if (p != null)
						NPC.velocity = Vector2.Normalize(p.Center - NPC.Center + new Vector2(0.1f, 0)) * 15f;
					NPC.netUpdate = true;
				}
			}
			else
			{
				float a = MathHelper.TwoPi * i / n + t * 0.05f;
				Vector2 to = qb.Center + a.ToRotationVector2() * 112f;
				NPC.velocity = Vector2.Lerp(NPC.velocity, (to - NPC.Center) * 0.15f, 0.2f);
			}
			NPC.spriteDirection = NPC.direction = NPC.velocity.X < 0 ? -1 : 1;
			NPC.rotation = NPC.velocity.X * 0.05f;
		}

		public override void FindFrame(int frameHeight) => Frames.Loop(NPC, frameHeight, 4);

		public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
		{
			if (++hits >= 3)
				modifiers.SetInstantKill();
			else
				modifiers.SetMaxDamage(1);
		}
	}

	/// <summary>Queen Bee's Hive Mind: a bee cloud that joins a ring round player ai[0] (place ai[2] of ai[3]),
	/// then darts. ai[1] = Queen Bee. 3 hits pop it.</summary>
	public class ArchBeeCloud : ArchMinion
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Bee;
		private int hits, t;

		public override void SetDefaults()
		{
			Base(56, 56, 60);
			NPC.HitSound = SoundID.NPCHit1;
			NPC.DeathSound = SoundID.NPCDeath1;
		}

		public override void AI()
		{
			int q = (int)NPC.ai[1];
			NPC qb = q >= 0 && q < Main.maxNPCs && Main.npc[q].active && Main.npc[q].type == NPCID.QueenBee ? Main.npc[q] : null;
			if (qb == null)
			{
				if (ArchUtil.Server)
					ArchUtil.Remove(NPC);
				return;
			}
			NPC.damage = ArchUtil.MinionDamage(qb, 0.4f);
			Player p = ArchUtil.TargetOf(NPC, (int)NPC.ai[0]);
			t++;
			// Damar (25 Dec): the clouds spread into a slowly turning ring 16 tiles round their player for 2 s, then dart
			// in 3 at a time from three sides, 0.5 s apart. Each draws back for a quarter of a second first.
			int slot = (int)NPC.ai[2], groups = Math.Max(1, ((int)NPC.ai[3] + 2) / 3), go = 120 + slot / 3 * 30;
			Vector2 away = (NPC.Center - p.Center).SafeNormalize(Vector2.UnitY);
			if (t < go - 15)
			{
				float a = MathHelper.TwoPi * (slot % 3 + slot / 3 / (float)groups) / 3f - MathHelper.PiOver2 + t * 0.01f;
				Vector2 to = p.Center + a.ToRotationVector2() * 16 * 16f - NPC.Center;
				NPC.velocity = Vector2.Lerp(NPC.velocity, to.SafeNormalize(Vector2.Zero) * Math.Min(16f, to.Length() * 0.1f), 0.15f);
			}
			else if (t < go)
				NPC.velocity = Vector2.Lerp(NPC.velocity, away * 3f, 0.2f);
			else if (t == go)
			{
				NPC.velocity = Vector2.Normalize(p.Center - NPC.Center + new Vector2(0.1f, 0)) * 17f;
				SoundEngine.PlaySound(SoundID.Item97 with { Volume = 0.5f }, NPC.Center);
			}
			else if (t > go + 51 && ArchUtil.Server)
				ArchUtil.Remove(NPC);
		}

		public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
		{
			if (++hits >= 3)
				modifiers.SetInstantKill();
			else
				modifiers.SetMaxDamage(1);
		}

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			Main.instance.LoadProjectile(ProjectileID.Bee);
			Texture2D tex = TextureAssets.Projectile[ProjectileID.Bee].Value;
			int frames = Math.Max(1, Main.projFrames[ProjectileID.Bee]), fh = tex.Height / frames;
			for (int i = 0; i < 8; i++)
			{
				float a = i * 0.785f + (float)Main.timeForVisualEffects * (0.05f + i * 0.01f);
				Vector2 at = NPC.Center + new Vector2((float)Math.Cos(a) * 20f, (float)Math.Sin(a * 1.3f) * 16f);
				Rectangle f = new Rectangle(0, fh * ((i + (int)(Main.timeForVisualEffects / 3)) % frames), tex.Width, fh);
				spriteBatch.Draw(tex, at - screenPos, f, drawColor, 0f, f.Size() / 2f, 1f, NPC.velocity.X < 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally, 0f);
			}
			return false;
		}
	}

	/// <summary>
	/// Skeletron's skulls. ai[0] = 0: a Skull Storm skull (velocity ai[1], ai[2]) that fades after 2 s and pops in one
	/// hit. ai[0] = 1: a Grudge Skull that follows player ai[1] until it explodes. ai[3] = Skeletron.
	/// </summary>
	public class ArchSkull : ArchMinion
	{
		public override string Texture => "Terraria/Images/NPC_" + NPCID.CursedSkull;
		private int t;

		private const float Blast = 5 * 16f;

		private bool Grudge => NPC.ai[0] == 1f;

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.CursedSkull];
		}

		public override void SetDefaults()
		{
			Base(26, 28, 10);
			NPC.HitSound = SoundID.NPCHit2;
			NPC.DeathSound = SoundID.NPCDeath2;
		}

		private NPC Head()
		{
			int h = (int)NPC.ai[3];
			return h >= 0 && h < Main.maxNPCs && Main.npc[h].active && Main.npc[h].type == NPCID.SkeletronHead ? Main.npc[h] : null;
		}

		public override bool CanHitPlayer(Player target, ref int cooldownSlot) => !Grudge;

		public override void AI()
		{
			NPC head = Head();
			t++;
			if (!Grudge)
			{
				if (t == 1)
					NPC.velocity = new Vector2(NPC.ai[1], NPC.ai[2]);
				if (head != null)
					NPC.damage = ArchUtil.MinionDamage(head, 0.5f);
				NPC.rotation = NPC.velocity.ToRotation() + MathHelper.PiOver2;
				if (t > 90)
					NPC.alpha = Math.Min(255, NPC.alpha + 9);
				if (t >= 120 && ArchUtil.Server)
					ArchUtil.Remove(NPC);
				return;
			}
			if (head == null)
			{
				if (ArchUtil.Server)
					ArchUtil.Remove(NPC);
				return;
			}
			NPC.scale = 1.5f;
			if (t == 1 && ArchUtil.Server)
			{
				NPC.lifeMax = Math.Max(50, (int)(head.lifeMax * (NPC.ai[0] == 1f ? 0.06f : 0.02f)));
				NPC.life = NPC.lifeMax;
				NPC.netUpdate = true;
			}
			Player p = ArchUtil.TargetOf(NPC, (int)NPC.ai[1]);
			if (p.dead || !p.active)
				p = ArchUtil.Nearest(NPC.Center) ?? p;
			NPC.velocity = Vector2.Normalize(p.Center - NPC.Center + new Vector2(0.01f, 0)) 
				* 2.13f; // 8 tiles a second (Damar, 25 Dec: faster; it was 4)
			NPC.rotation = NPC.velocity.X * 0.1f;
			if (Main.rand.NextBool(3))
				ArchUtil.Dust(NPC.Center + Main.rand.NextVector2Circular(16, 16), DustID.Shadowflame, Vector2.Zero, 1.2f);
			if (!ArchUtil.Server)
				return;
			// It explodes when it touches anyone, not only its own player.
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player f = Main.player[i];
				if (f.active && !f.dead && f.Hitbox.Intersects(NPC.Hitbox))
				{
					NPC.StrikeInstantKill();
					break;
				}
			}
		}

		public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
		{
			if (!Grudge)
				modifiers.SetInstantKill();
		}

		public override void HitEffect(NPC.HitInfo hit)
		{
			if (!Grudge || NPC.life > 0)
				return;
			// The blast, on touch or when shot down (Damar, 25 Dec): 5 tiles, a big knockback and Broken Armor
			// for 10 s. The dust ring marks how far it reaches.
			SoundEngine.PlaySound(SoundID.Item14, NPC.Center);
			ArchUtil.Poof(NPC.Center, DustID.Shadowflame, 40, 8f);
			if (!Main.dedServ)
				for (int i = 0; i < 48; i++)
				{
					Vector2 dir = (MathHelper.TwoPi * i / 48f).ToRotationVector2();
					ArchUtil.Dust(NPC.Center + dir * Blast, DustID.Shadowflame, dir * -1.5f, 1.6f);
				}
			NPC head = Head();
			if (head != null && !Main.dedServ && Vector2.Distance(Main.LocalPlayer.Center, NPC.Center) < Blast + Main.LocalPlayer.width / 2f)
				ArchUtil.HurtLocal(head, 1f, NPC.Center, BuffID.BrokenArmor, 600, 14f);
		}

		public override void FindFrame(int frameHeight) => Frames.Loop(NPC, frameHeight, 6);
	}

	/// <summary>
	/// The Wall of Flesh's Hungry Tether. ai[0] = player, ai[1] = the wall, ai[2] = timer, ai[3] = 1 once latched.
	/// It reaches out for 0.7 s and can't be hit until it latches. Latched, it stops life regen and life steal and
	/// pulls you toward the wall. Its life is about 3 s of your damage. 8 s after latching it starts to drain.
	/// </summary>
	public class ArchHungry : ArchMinion
	{
		public const int Reach = 42, Drain = Reach + 480, Bite = 30;
		public override string Texture => "Terraria/Images/NPC_" + NPCID.TheHungry;

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.TheHungry];
		}

		public override void SetDefaults()
		{
			Base(30, 30, 100);
			NPC.HitSound = SoundID.NPCHit9;
			NPC.DeathSound = SoundID.NPCDeath12;
			NPC.dontTakeDamage = true;
		}

		public NPC Wall()
		{
			int w = (int)NPC.ai[1];
			return w >= 0 && w < Main.maxNPCs && Main.npc[w].active && Main.npc[w].type == NPCID.WallofFlesh ? Main.npc[w] : null;
		}

		public bool Latched => NPC.ai[3] == 1f;

		public override void AI()
		{
			NPC wall = Wall();
			int who = (int)NPC.ai[0];
			Player p = who >= 0 && who < Main.maxPlayers ? Main.player[who] : null;
			if (wall == null || p == null || !p.active)
			{
				if (ArchUtil.Server)
					ArchUtil.Remove(NPC);
				return;
			}
			int t = (int)++NPC.ai[2];
			NPC.damage = ArchUtil.MinionDamage(wall, 0.3f);
			if (p.dead)
			{
				if (ArchUtil.Server)
				{
					// The drain killed someone: in multiplayer the wall heals 10% of its life.
					if (t > Drain && Main.netMode == NetmodeID.Server)
					{
						int heal = wall.lifeMax / 10;
						wall.life = Math.Min(wall.lifeMax, wall.life + heal);
						wall.HealEffect(heal);
						wall.netUpdate = true;
					}
					ArchUtil.Remove(NPC);
				}
				return;
			}
			NPC.rotation = (wall.Center.X < NPC.Center.X ? 0f : MathHelper.Pi);
			if (t < Reach)
			{
				if (t == 1)
					SoundEngine.PlaySound(SoundID.NPCDeath13, wall.Center);
				NPC.Center = Vector2.Lerp(new Vector2(wall.Center.X, p.Center.Y), p.Center, t / (float)Reach);
				NPC.velocity = Vector2.Zero;
				return;
			}
			if (t == Reach)
			{
				NPC.ai[3] = 1f;
				NPC.dontTakeDamage = false;
				if (ArchUtil.Server)
				{
					Item held = p.HeldItem;
					float dps = held != null && held.damage > 0 ? p.GetWeaponDamage(held) * 60f / Math.Max(1, held.useTime) : 60f;
					NPC.lifeMax = Math.Max(60, (int)(dps * 3f));
					NPC.life = NPC.lifeMax;
					NPC.netUpdate = true;
				}
			}
			NPC.Center = p.Center + new Vector2(wall.Center.X < p.Center.X ? -10f : 10f, 0f);
			NPC.velocity = Vector2.Zero;
			if (t >= Drain && (t - Drain) % Bite == 0 && ArchUtil.Server)
			{
				int heal = Math.Max(1, NPC.lifeMax / 20);
				NPC.life = Math.Min(NPC.lifeMax, NPC.life + heal);
				NPC.HealEffect(heal);
				NPC.netUpdate = true;
			}
		}

		public override void FindFrame(int frameHeight) => Frames.Loop(NPC, frameHeight, 6);

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			NPC wall = Wall();
			if (wall != null)
			{
				// The tether, drawn with the game's own Hungry chain.
				Texture2D chain = TextureAssets.Chain12.Value;
				Vector2 from = new Vector2(wall.Center.X, NPC.Center.Y), to = NPC.Center;
				Vector2 d = to - from;
				float len = d.Length(), rot = d.ToRotation() - MathHelper.PiOver2;
				for (float s = 0; s < len; s += chain.Height)
				{
					Vector2 at = from + d * (s / Math.Max(1f, len));
					spriteBatch.Draw(chain, at - screenPos, null, Lighting.GetColor(at.ToTileCoordinates()), rot, chain.Size() / 2f, 1f, SpriteEffects.None, 0f);
				}
			}
			Texture2D tex = TextureAssets.Npc[NPCID.TheHungry].Value;
			spriteBatch.Draw(tex, NPC.Center - screenPos, NPC.frame, drawColor, NPC.rotation, NPC.frame.Size() / 2f, 1f, SpriteEffects.None, 0f);
			return false;
		}
	}

	/// <summary>What a latched Hungry does to its player: no life regen or life steal, a pull, and the drain.</summary>
	public class ArchTetherPlayer : ModPlayer
	{
		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer || Player.dead)
				return;
			int type = ModContent.NPCType<ArchHungry>();
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC n = Main.npc[i];
				if (!n.active || n.type != type || (int)n.ai[0] != Player.whoAmI || n.ModNPC is not ArchHungry h || !h.Latched)
					continue;
				NPC wall = h.Wall();
				if (wall == null)
					continue;
				Player.AddBuff(BuffID.MoonLeech, 2); // like Moon Lord's tongue: no life regen, no life steal
				Player.position.X += Math.Sign(wall.Center.X - Player.Center.X) * (32f / 60f); // 2 tiles a second
				int t = (int)n.ai[2];
				if (t >= ArchHungry.Drain && (t - ArchHungry.Drain) % ArchHungry.Bite == 0)
				{
					// The drain: 12% of your life every 0.5 s, through any defense.
					int bite = Math.Max(1, Player.statLifeMax2 * 12 / 100);
					Player.statLife -= bite;
					CombatText.NewText(Player.Hitbox, CombatText.DamagedFriendly, bite);
					if (Player.statLife <= 0)
					{
						Player.statLife = 0;
						Player.KillMe(Terraria.DataStructures.PlayerDeathReason.ByNPC(wall.whoAmI), bite, 0);
					}
					else if (Main.netMode == NetmodeID.MultiplayerClient)
						NetMessage.SendData(MessageID.PlayerLifeMana, -1, -1, null, Player.whoAmI);
				}
				break;
			}
		}
	}

	/// <summary>
	/// Queen Slime's Heavenly Court. ai[0] = Queen Slime, ai[1] = place in the line, ai[2] = how many, ai[3] = player.
	/// They line up above the players, then dive one by one and burst into 6 shards where they land. One shot early
	/// (about a second of the nearest player's weapon) means no burst.
	/// </summary>
	public class ArchCourtCrystal : ArchMinion
	{
		public override string Texture => "Terraria/Images/NPC_" + NPCID.QueenSlimeMinionBlue;
		private int t;
		private Vector2 aim;

		/// <summary>The tick slime <paramref name="j"/> dives at.</summary>
		public static int Go(int j) => 36 + 60 + 24 * j;

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.QueenSlimeMinionBlue];
		}

		public override void SetDefaults()
		{
			Base(26, 22, 300);
			NPC.alpha = 60;
		}

		public override void AI()
		{
			int q = (int)NPC.ai[0];
			NPC qs = q >= 0 && q < Main.maxNPCs && Main.npc[q].active && Main.npc[q].type == NPCID.QueenSlimeBoss ? Main.npc[q] : null;
			if (qs == null)
			{
				if (ArchUtil.Server)
					ArchUtil.Remove(NPC);
				return;
			}
			NPC.damage = ArchUtil.MinionDamage(qs, 0.4f);
			Player p = ArchUtil.TargetOf(NPC, (int)NPC.ai[3]);
			int j = (int)NPC.ai[1], n = Math.Max(1, (int)NPC.ai[2]), go = Go(j);
			t++;
			if (t == 1 && ArchUtil.Server)
			{
				// Health: about one second of the nearest player's weapon.
				Player near = ArchUtil.Nearest(NPC.Center);
				Item w = near?.HeldItem;
				int dps = w != null && w.damage > 0 ? (int)(near.GetWeaponDamage(w) * 60f / Math.Max(1, w.useTime)) : 200;
				NPC.lifeMax = NPC.life = Math.Max(100, dps);
				NPC.netUpdate = true;
			}
			if (t < go)
			{
				float x = (j - (n - 1) / 2f) * 4.75f * 16f;
				ArchUtil.Fly(NPC, p.Center + new Vector2(x, -20f * 16f), 14f, 8f);
				if (t == go - 15)
					SoundEngine.PlaySound(SoundID.NPCHit1 with { Pitch = 0.4f }, NPC.Center);
				aim = p.Center;
			}
			else if (t == go)
				NPC.velocity = Vector2.Normalize(aim - NPC.Center + new Vector2(0.1f, 0f)) * 13.3f;
			else if (Vector2.Dot(aim - NPC.Center, NPC.velocity) <= 0f || t > go + 120)
			{
				// Landed: burst into 6 shards.
				SoundEngine.PlaySound(SoundID.Item154, NPC.Center);
				ArchUtil.Poof(NPC.Center, DustID.BlueCrystalShard, 16, 5f);
				if (ArchUtil.Server)
				{
					for (int i = 0; i < 6; i++)
						ArchUtil.Shoot(qs, NPC.Center, (i * MathHelper.TwoPi / 6f).ToRotationVector2() * 8.3f, ModContent.ProjectileType<ArchShard>(), 0.35f, 23f);
					ArchUtil.Remove(NPC);
				}
			}
			NPC.rotation = t > go ? NPC.velocity.ToRotation() - MathHelper.PiOver2 : 0f;
		}

		public override void FindFrame(int frameHeight)
		{
			if (++NPC.frameCounter >= 6)
			{
				NPC.frameCounter = 0;
				NPC.frame.Y = (NPC.frame.Y + frameHeight) % Math.Max(frameHeight, frameHeight * Main.npcFrameCount[Type]);
			}
		}
	}

	/// <summary>
	/// The Destroyer's Severed Segments: a small 6-piece worm. ai[0] = the Destroyer's head, ai[1] = player. It has 3% of
	/// the boss's life, and every hit on it also comes off the boss. It chases for 8 s, beeps, then explodes (5 tiles).
	/// </summary>
	public class ArchMiniWorm : ArchMinion
	{
		public override string Texture => "Terraria/Images/NPC_" + NPCID.TheDestroyer;
		private const int Life = 480, Beep = 408, Pieces = 6;
		private readonly Vector2[] trail = new Vector2[Pieces * 4];
		private int t;

		public override void SetDefaults()
		{
			Base(26, 26, 1000);
			NPC.HitSound = SoundID.NPCHit4;
			NPC.DeathSound = SoundID.NPCDeath14;
			NPC.defense = 20;
		}

		private NPC Head()
		{
			int h = (int)NPC.ai[0];
			return h >= 0 && h < Main.maxNPCs && Main.npc[h].active && Main.npc[h].type == NPCID.TheDestroyer ? Main.npc[h] : null;
		}

		public override void AI()
		{
			NPC head = Head();
			if (head == null)
			{
				if (ArchUtil.Server)
					ArchUtil.Remove(NPC);
				return;
			}
			t++;
			if (t == 1 && ArchUtil.Server)
			{
				NPC.lifeMax = NPC.life = Math.Max(100, (int)(head.lifeMax * 0.03f));
				NPC.netUpdate = true;
			}
			NPC.damage = ArchUtil.MinionDamage(head, 0.3f);
			Player p = ArchUtil.TargetOf(NPC, (int)NPC.ai[1]);
			// 20% faster than first planned (Damar), and 30% faster again while the Destroyer holds on.
			float speed = 5.7f * 1.2f * (ArchMoves.Holding(head) ? 1.3f : 1f) * Math.Min(1f, 0.4f + t / 60f);
			Vector2 want = p.Center - NPC.Center;
			Vector2 v = NPC.velocity == Vector2.Zero ? Vector2.Normalize(want + new Vector2(0.1f, 0f)) : NPC.velocity;
			NPC.velocity = Vector2.Normalize(ArchShuriken.Turn(v, want, 0.043f)) * speed;
			NPC.rotation = NPC.velocity.ToRotation() + MathHelper.PiOver2;
			if (!Main.dedServ)
			{
				for (int i = trail.Length - 1; i > 0; i--)
					trail[i] = trail[i - 1] == Vector2.Zero ? NPC.Center : trail[i - 1];
				trail[0] = NPC.Center;
			}
			if (t == Beep)
				SoundEngine.PlaySound(SoundID.Item93, NPC.Center);
			if (t > Beep && !Main.dedServ && t % 6 == 0)
				ArchUtil.Dust(NPC.Center, DustID.Torch, Main.rand.NextVector2Circular(3f, 3f), 1.5f);
			if (t >= Life)
			{
				SoundEngine.PlaySound(SoundID.Item14, NPC.Center);
				if (!Main.dedServ)
				{
					ArchUtil.Poof(NPC.Center, DustID.Torch, 30, 7f);
					if (Main.LocalPlayer.Distance(NPC.Center) < 5f * 16f)
						ArchUtil.HurtLocal(head, 0.6f, NPC.Center);
				}
				if (ArchUtil.Server)
					ArchUtil.Remove(NPC);
			}
		}

		public override void HitEffect(NPC.HitInfo hit)
		{
			// Shared life: the hit also comes off the Destroyer (never below 1, so it can't skip its hold).
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			NPC head = Head();
			if (head == null || head.life <= 1)
				return;
			head.life = Math.Max(1, head.life - hit.Damage);
			head.netUpdate = true;
		}

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			Main.instance.LoadNPC(NPCID.TheDestroyer);
			Main.instance.LoadNPC(NPCID.TheDestroyerBody);
			Main.instance.LoadNPC(NPCID.TheDestroyerTail);
			for (int i = Pieces - 1; i >= 0; i--)
			{
				int type = i == 0 ? NPCID.TheDestroyer : i == Pieces - 1 ? NPCID.TheDestroyerTail : NPCID.TheDestroyerBody;
				Texture2D tex = TextureAssets.Npc[type].Value;
				Vector2 at = i == 0 ? NPC.Center : trail[Math.Min(trail.Length - 1, i * 4)];
				if (at == Vector2.Zero)
					at = NPC.Center;
				Vector2 ahead = i == 0 ? NPC.Center + NPC.velocity : trail[Math.Max(0, i * 4 - 4)];
				float rot = i == 0 ? NPC.rotation : (ahead - at).ToRotation() + MathHelper.PiOver2;
				Color c = Lighting.GetColor((int)(at.X / 16f), (int)(at.Y / 16f));
				spriteBatch.Draw(tex, at - screenPos, null, c, rot, tex.Size() / 2f, 0.6f, SpriteEffects.None, 0f);
			}
			return false;
		}
	}

	/// <summary>
	/// Plantera's Spore Bloom cloud. ai[0] = Plantera, ai[1] = player. Drifts toward its player through blocks and
	/// bursts into 6 poison seeds on touching them or after 5 s. Shot down more than 4 tiles from its player, it just pops.
	/// </summary>
	public class ArchSpore : ArchMinion
	{
		public override string Texture => "Terraria/Images/NPC_" + NPCID.Spore;
		private int t;

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.Spore];
		}

		public override void SetDefaults()
		{
			Base(30, 30, 60);
			NPC.scale = 1.6f;
			NPC.HitSound = SoundID.NPCHit1;
			NPC.DeathSound = SoundID.Grass;
		}

		private NPC Plantera() => ArchUtil.BossAt((int)NPC.ai[0], NPCID.Plantera);

		public override void AI()
		{
			NPC pl = Plantera();
			if (pl == null)
			{
				if (ArchUtil.Server)
					ArchUtil.Remove(NPC);
				return;
			}
			if (++t == 1 && ArchUtil.Server)
			{
				NPC.lifeMax = NPC.life = Math.Max(60, (int)(pl.lifeMax * 0.002f));
				NPC.netUpdate = true;
			}
			NPC.damage = ArchUtil.MinionDamage(pl, 0.3f);
			Player p = ArchUtil.TargetOf(NPC, (int)NPC.ai[1]);
			NPC.velocity = Vector2.Lerp(NPC.velocity, Vector2.Normalize(p.Center - NPC.Center + new Vector2(0.1f, 0f)) * 1.6f, 0.05f);
			if (!Main.dedServ && Main.rand.NextBool(5))
				ArchUtil.Dust(NPC.Center + Main.rand.NextVector2Circular(14f, 14f), DustID.JungleSpore, Vector2.Zero, 1f);
			if ((t >= 300 || p.Distance(NPC.Center) < 24f) && ArchUtil.Server)
				Burst(pl);
		}

		private void Burst(NPC pl)
		{
			SoundEngine.PlaySound(SoundID.Grass, NPC.Center);
			for (int i = 0; i < 6; i++)
				ArchUtil.Shoot(pl, NPC.Center, (i * MathHelper.TwoPi / 6f + Main.rand.NextFloat(0.3f)).ToRotationVector2() * 6f, ModContent.ProjectileType<ArchSeed>(), 0.3f, 0f);
			ArchUtil.Remove(NPC);
		}

		public override void HitEffect(NPC.HitInfo hit)
		{
			if (NPC.life > 0 || !ArchUtil.Server)
				return;
			NPC pl = Plantera();
			Player p = ArchUtil.TargetOf(NPC, (int)NPC.ai[1]);
			if (pl != null && p.Distance(NPC.Center) <= 4f * 16f)
				for (int i = 0; i < 6; i++)
					ArchUtil.Shoot(pl, NPC.Center, (i * MathHelper.TwoPi / 6f).ToRotationVector2() * 6f, ModContent.ProjectileType<ArchSeed>(), 0.3f, 0f);
		}

		public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo) => target.AddBuff(BuffID.Poisoned, 300);

		public override void FindFrame(int frameHeight)
		{
			if (++NPC.frameCounter >= 8)
			{
				NPC.frameCounter = 0;
				NPC.frame.Y = (NPC.frame.Y + frameHeight) % Math.Max(frameHeight, frameHeight * Main.npcFrameCount[Type]);
			}
		}
	}

	/// <summary>
	/// Plantera's Overgrowth tentacle. ai[0] = Plantera, ai[1] = player, ai[2] = 0 chasing / 1 rooted / 2 free,
	/// ai[3] = timer. It chases for 3 s (can't be hurt yet), then roots if there's ground within 4 tiles and fires a
	/// thorn ball every second for 5 s; with no ground it follows you about 10 tiles away and fires a seed or petal
	/// every 1.2 s for 5 s. Then it withers. 1.5% of her life; killing it doesn't hurt her.
	/// </summary>
	public class ArchTentacle : ArchMinion
	{
		public override string Texture => "Terraria/Images/NPC_" + NPCID.PlanterasTentacle;

		public override void SetDefaults()
		{
			Base(24, 24, 500);
			NPC.HitSound = SoundID.NPCHit1;
			NPC.DeathSound = SoundID.NPCDeath1;
		}

		public override void AI()
		{
			NPC pl = ArchUtil.BossAt((int)NPC.ai[0], NPCID.Plantera);
			if (pl == null)
			{
				if (ArchUtil.Server)
					ArchUtil.Remove(NPC);
				return;
			}
			int t = (int)++NPC.ai[3];
			if (t == 1 && !Latched && ArchUtil.Server)
			{
				NPC.lifeMax = NPC.life = Math.Max(100, (int)(pl.lifeMax * 0.015f));
				NPC.netUpdate = true;
			}
			if (Latched)
			{
				Player on = Main.player[(int)NPC.ai[1]];
				NPC.damage = 0;
				NPC.dontTakeDamage = false;
				if (!on.active || on.dead)
				{
					if (ArchUtil.Server)
						ArchUtil.Remove(NPC);
					return;
				}
				NPC.velocity = Vector2.Zero;
				NPC.Center = on.Center + new Vector2(on.direction * -10f, -4f);
				return;
			}
			NPC.damage = ArchUtil.MinionDamage(pl, 0.35f);
			Player p = ArchUtil.TargetOf(NPC, (int)NPC.ai[1]);
			NPC.dontTakeDamage = t < 180;
			NPC.rotation = (p.Center - NPC.Center).ToRotation() + MathHelper.PiOver2;
			if (t < 180)
			{
				ArchUtil.Fly(NPC, p.Center, 9f, 14f);
				return;
			}
			if (t == 180 && ArchUtil.Server)
			{
				NPC.ai[2] = GroundNear(NPC.Center, 4) ? 1f : 2f;
				NPC.netUpdate = true;
			}
			if (NPC.ai[2] == 1f)
				NPC.velocity = Vector2.Zero;
			else if (NPC.ai[2] == 2f)
			{
				// Damar (26 Dec): with no ground to root in it backs off, then flies at you, 70% of your running speed at
				// first and a little faster than you after 6 s, until it reaches you. One at a time: the others wait.
				bool wait = t < 270 || TakenBy(p.whoAmI);
				Vector2 want = wait ? p.Center + Vector2.Normalize(NPC.Center - p.Center + new Vector2(0.1f, 0f)) * 10f * 16f : p.Center;
				ArchUtil.Fly(NPC, want, ArchUtil.RunSpeed(p) * MathHelper.Lerp(0.7f, 1.1f, MathHelper.Clamp((t - 270) / 360f, 0f, 1f)), 12f);
				if (!wait && ArchUtil.Server && !p.dead && NPC.Hitbox.Intersects(p.Hitbox))
				{
					NPC.ai[1] = p.whoAmI;
					NPC.ai[2] = 3f;
					NPC.ai[3] = 0f;
					NPC.lifeMax = NPC.life = (int)(ArchUtil.Dps(p) * 2f); // about 2 s of the player's own damage
					NPC.netUpdate = true;
					return;
				}
			}
			int every = NPC.ai[2] == 1f ? 60 : 72;
			if ((t - 180) % every == every - 1 && ArchUtil.Server)
				ArchUtil.Shoot(pl, NPC.Center, Vector2.Normalize(p.Center - NPC.Center + new Vector2(0.1f, 0f)) * 9f, ModContent.ProjectileType<ArchSeed>(), 0.3f, NPC.ai[2] == 1f ? 1 : 2);
			if (t >= 480 && NPC.ai[2] == 1f && ArchUtil.Server)
				ArchUtil.Remove(NPC);
		}

		public const int Bite = 30;
		public bool Latched => NPC.ai[2] == 3f;

		/// <summary>Whether a tentacle is already latched on to this player.</summary>
		public static bool TakenBy(int player)
		{
			int type = ModContent.NPCType<ArchTentacle>();
			foreach (NPC n in Main.ActiveNPCs)
				if (n.type == type && n.ai[2] == 3f && (int)n.ai[1] == player)
					return true;
			return false;
		}

		private static bool GroundNear(Vector2 at, int tiles)
		{
			Point c = at.ToTileCoordinates();
			for (int x = c.X - tiles; x <= c.X + tiles; x++)
				for (int y = c.Y - tiles; y <= c.Y + tiles; y++)
					if (WorldGen.InWorld(x, y, 2) && WorldGen.SolidTile(x, y))
						return true;
			return false;
		}

		public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo) => target.AddBuff(BuffID.Poisoned, 240);
	}

	/// <summary>
	/// Empress Mirror Image. ai[0] = the Empress, ai[1] = player, ai[2] = place. For 6 s it circles the player 20 tiles
	/// out, drawn exactly like her, can't be hurt, and fires half-damage lances. Image 0 also runs the real Empress's
	/// tell (the Scan rule).
	/// </summary>
	public class ArchEmpressImage : ArchMinion
	{
		public override string Texture => "Terraria/Images/NPC_" + NPCID.HallowBoss;
		private int t;

		public override void SetDefaults()
		{
			Base(80, 80, 1000);
			NPC.dontTakeDamage = true;
		}

		public override void AI()
		{
			NPC emp = ArchUtil.BossAt((int)NPC.ai[0], NPCID.HallowBoss);
			if (emp == null)
			{
				if (ArchUtil.Server)
					ArchUtil.Remove(NPC);
				return;
			}
			t++;
			NPC.damage = ArchUtil.MinionDamage(emp, 0.5f);
			Player p = ArchUtil.TargetOf(NPC, (int)NPC.ai[1]);
			float a = (NPC.Center - p.Center).ToRotation() + 0.01f;
			ArchUtil.Fly(NPC, p.Center + a.ToRotationVector2() * 20f * 16f, 10f, 16f);
			NPC.spriteDirection = NPC.direction = p.Center.X < NPC.Center.X ? -1 : 1;
			if (!Main.dedServ && Main.rand.NextBool(3))
				ArchUtil.Dust(NPC.Center + Main.rand.NextVector2Circular(30f, 30f), DustID.TintableDustLighted, Vector2.Zero, 1f, new Color(230, 230, 255));
			if (NPC.ai[2] == 0f)
				ArchMoves.EmpressTell(emp);
			if (t % 90 == 45)
			{
				SoundEngine.PlaySound(SoundID.Item163, NPC.Center);
				if (ArchUtil.Server)
				{
					float at = (p.Center - NPC.Center).ToRotation();
					for (int i = -1; i <= 1; i++)
						ArchUtil.Shoot(emp, NPC.Center, (at + i * 0.15f).ToRotationVector2() * 16f, ModContent.ProjectileType<ArchLance>(), 0.2f, 10f);
				}
			}
			if (t >= 360 && ArchUtil.Server)
				ArchUtil.Remove(NPC);
		}

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			NPC emp = ArchUtil.BossAt((int)NPC.ai[0], NPCID.HallowBoss);
			if (emp == null)
				return false;
			// Draw the real Empress at this image's place, so they look the same.
			Vector2 saved = emp.position;
			int dir = emp.spriteDirection;
			emp.position = NPC.position + (NPC.Size - emp.Size) / 2f;
			emp.spriteDirection = NPC.spriteDirection;
			try
			{
				Main.instance.DrawNPCDirect(spriteBatch, emp, emp.behindTiles, screenPos);
			}
			finally
			{
				emp.position = saved;
				emp.spriteDirection = dir;
			}
			return false;
		}
	}

	/// <summary>
	/// The Cultist's Lunar Rift. ai[0] = the Cultist, ai[1] = player, ai[2] = kind: 0 Solar (arcing fireballs), 1 Vortex
	/// (lasers in lines), 2 Nebula (slow homing bolts). Fires for 4 s, then closes; 2% of his life, so it can be
	/// destroyed early.
	/// </summary>
	public class ArchRift : ArchMinion
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.CultistBossFireBall;
		private int t;

		public override void SetDefaults()
		{
			Base(40, 40, 500);
			NPC.HitSound = SoundID.NPCHit5;
			NPC.DeathSound = SoundID.NPCDeath6;
		}

		public override void AI()
		{
			NPC cu = ArchUtil.BossAt((int)NPC.ai[0], NPCID.CultistBoss);
			if (cu == null)
			{
				if (ArchUtil.Server)
					ArchUtil.Remove(NPC);
				return;
			}
			if (++t == 1 && ArchUtil.Server)
			{
				NPC.lifeMax = NPC.life = Math.Max(100, (int)(cu.lifeMax * 0.02f));
				NPC.netUpdate = true;
			}
			NPC.velocity = Vector2.Zero;
			NPC.damage = 0;
			int kind = (int)NPC.ai[2];
			int dust = kind switch { 1 => DustID.Vortex, 2 => DustID.PinkTorch, _ => DustID.Torch };
			if (!Main.dedServ)
				for (int i = 0; i < 2; i++)
				{
					Vector2 at = NPC.Center + Main.rand.NextVector2CircularEdge(22f, 22f);
					ArchUtil.Dust(at, dust, (NPC.Center - at) * 0.05f, 1.5f);
				}
			Player p = ArchUtil.TargetOf(NPC, (int)NPC.ai[1]);
			int type = ModContent.ProjectileType<ArchRiftShot>();
			if (t > 30 && ArchUtil.Server)
			{
				Vector2 to = Vector2.Normalize(p.Center - NPC.Center + new Vector2(0.1f, 0f));
				if (kind == 0 && t % 40 == 0)
				{
					// Lobbed to come down on you.
					Vector2 d = p.Center - NPC.Center;
					ArchUtil.Shoot(cu, NPC.Center, new Vector2(d.X / 60f, d.Y / 60f - 0.5f * 0.22f * 60f), type, 0.3f, 0f);
				}
				else if (kind == 1 && t % 50 < 9 && t % 4 == 0)
					ArchUtil.Shoot(cu, NPC.Center, to * 16f, type, 0.3f, 1f);
				else if (kind == 2 && t % 60 == 0)
					ArchUtil.Shoot(cu, NPC.Center, to * 3.5f, type, 0.35f, 2f, p.whoAmI);
			}
			if (t >= 270 && ArchUtil.Server)
				ArchUtil.Remove(NPC);
		}

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) => false; // drawn in dust
	}

	/// <summary>
	/// The Lunatic Cultist's ritual (Scan rule, every fight): without Scan the clones are drawn solid like him and only
	/// flicker for 0.25 s every 1.6 s; he never flickers; nobody shows a name or life on hover. With Scan the clones stay
	/// faint. In an Arch fight, Wrong Answer: hitting a wrong clone fires 3 bolts at you and opens 2 Lunar Rifts, and
	/// after 6 s every clone left fires.
	/// </summary>
	public class CultistRitual : GlobalNPC
	{
		public override bool InstancePerEntity => true;
		private int t;
		private bool punished;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type is NPCID.CultistBoss or NPCID.CultistBossClone;

		private static NPC Cultist()
		{
			int c = NPC.FindFirstNPC(NPCID.CultistBoss);
			return c >= 0 ? Main.npc[c] : null;
		}

		public override void PostAI(NPC npc)
		{
			bool ritual = NPC.AnyNPCs(NPCID.CultistBossClone);
			if (!Main.dedServ)
				npc.ShowNameOnHover = !ritual || ArchUtil.LocalScan;
			if (npc.type != NPCID.CultistBossClone)
				return;
			t++;
			NPC cu = Cultist();
			if (t == 360 && cu != null && ArchUtil.IsArch(cu) && ArchUtil.Server)
				Punish(npc, cu, false);
		}

		public override void HitEffect(NPC npc, NPC.HitInfo hit)
		{
			if (npc.type != NPCID.CultistBossClone || punished || !ArchUtil.Server)
				return;
			NPC cu = Cultist();
			if (cu != null && ArchUtil.IsArch(cu))
				Punish(npc, cu, true);
		}

		private void Punish(NPC clone, NPC cu, bool rifts)
		{
			punished = true;
			Player p = ArchUtil.Nearest(clone.Center) ?? ArchUtil.TargetOf(cu);
			float at = (p.Center - clone.Center).ToRotation();
			for (int i = -1; i <= 1; i++)
				ArchUtil.Shoot(cu, clone.Center, (at + i * 0.2f).ToRotationVector2() * 11f, ModContent.ProjectileType<ArchPrismBolt>(), 0.35f);
			SoundEngine.PlaySound(SoundID.Item125, clone.Center);
			if (rifts)
				ArchMoves.OpenRifts(cu, p, 2, false);
		}

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!NPC.AnyNPCs(NPCID.CultistBossClone))
				return true;
			// Everyone is drawn the same way, with his own texture, so the clones' shimmer doesn't give them away.
			Main.instance.LoadNPC(NPCID.CultistBoss);
			Texture2D tex = TextureAssets.Npc[NPCID.CultistBoss].Value;
			Rectangle f = npc.frame;
			float alpha = 1f;
			if (npc.type == NPCID.CultistBossClone && ArchUtil.TellShowing(1.6f, 0.25f, npc.whoAmI * 0.37f))
				alpha = 0.45f;
			Color c = Lighting.GetColor(npc.Center.ToTileCoordinates()) * alpha;
			spriteBatch.Draw(tex, npc.Center - screenPos + new Vector2(0f, npc.gfxOffY), f, c, npc.rotation, f.Size() / 2f, npc.scale,
				npc.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
			return false;
		}
	}
}
