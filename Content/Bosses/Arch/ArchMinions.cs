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
				NPC.velocity = Vector2.Normalize(p.Center - NPC.Center) * 24f;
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
			NPC.alpha = 60;
		}

		public override void AI()
		{
			if (Owner >= 0 && Owner < Main.maxNPCs && Main.npc[Owner].active && Main.npc[Owner].type == NPCID.KingSlime)
				NPC.damage = ArchUtil.MinionDamage(Main.npc[Owner], 0.5f);
			if (!ArchUtil.Server || ++age < 360)
				return;
			if (Owner >= 0 && Owner < Main.maxNPCs && Main.npc[Owner].active && Main.npc[Owner].type == NPCID.KingSlime)
			{
				NPC ks = Main.npc[Owner];
				int players = Math.Max(1, ArchUtil.Fighters(ks.Center).Count);
				int heal = (int)(ks.lifeMax * 0.05f / players);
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
						ArchUtil.Shoot(eye, NPC.Center, Vector2.Normalize(aim.Center - NPC.Center) * 5f, ModContent.ProjectileType<ArchWatcherLaser>(), 0.3f);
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
}
