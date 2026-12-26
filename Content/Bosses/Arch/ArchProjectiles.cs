using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Bosses.Arch;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Content.Bosses.Arch
{
	/// <summary>King Slime's ninja: shuriken that bend toward their player for 0.5 s. They pass through blocks.</summary>
	public class ArchShuriken : ModProjectile
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Shuriken;

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 22;
			Projectile.hostile = true;
			Projectile.friendly = false;
			Projectile.tileCollide = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 180;
		}

		public override void AI()
		{
			Projectile.rotation += 0.4f * Math.Sign(Projectile.velocity.X == 0 ? 1 : Projectile.velocity.X);
			Projectile.ai[1]++;
			int who = (int)Projectile.ai[0];
			if (Projectile.ai[1] <= 30 && who >= 0 && who < Main.maxPlayers && Main.player[who].active)
				Projectile.velocity = Turn(Projectile.velocity, Main.player[who].Center - Projectile.Center, MathHelper.ToRadians(1f));
		}

		public static Vector2 Turn(Vector2 vel, Vector2 toward, float maxStep)
		{
			if (vel == Vector2.Zero || toward == Vector2.Zero)
				return vel;
			float a = vel.ToRotation();
			float want = toward.ToRotation();
			float diff = MathHelper.WrapAngle(want - a);
			a += MathHelper.Clamp(diff, -maxStep, maxStep);
			return a.ToRotationVector2() * vel.Length();
		}
	}

	/// <summary>
	/// Dust-drawn shots. ai[0] = kind: 0 blood tear (Eye, falls straight), 1 vile spit glob (Eater, bends toward
	/// player ai[1] for 1 s, Weak 2 s). Both pass through blocks.
	/// </summary>
	public class ArchDustShot : ModProjectile
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.WoodenArrowFriendly;

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 18;
			Projectile.hostile = true;
			Projectile.friendly = false;
			Projectile.tileCollide = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 240;
		}

		public override bool PreDraw(ref Color lightColor) => false;

		public override void AI()
		{
			int kind = (int)Projectile.ai[0];
			Projectile.ai[2]++;
			if (kind == 1)
			{
				int who = (int)Projectile.ai[1];
				if (Projectile.ai[2] <= 60 && who >= 0 && who < Main.maxPlayers && Main.player[who].active)
					Projectile.velocity = ArchShuriken.Turn(Projectile.velocity, Main.player[who].Center - Projectile.Center, MathHelper.ToRadians(1f));
				Lighting.AddLight(Projectile.Center, 0.45f, 0.15f, 0.6f);
				for (int i = 0; i < 2; i++)
					ArchUtil.Dust(Projectile.Center + Main.rand.NextVector2Circular(6, 6), DustID.Demonite, Projectile.velocity * 0.1f, 1.5f);
			}
			else if (kind == 2)
			{
				Lighting.AddLight(Projectile.Center, 0.3f, 0.5f, 0.7f);
				for (int i = 0; i < 2; i++)
					ArchUtil.Dust(Projectile.Center + Main.rand.NextVector2Circular(10, 10), DustID.Ice, Projectile.velocity * 0.1f, 1.6f);
				if (Main.rand.NextBool(3))
					ArchUtil.Dust(Projectile.Center + Main.rand.NextVector2Circular(80, 80), DustID.Snow, Projectile.velocity * 0.3f, 1.1f);
			}
			else
			{
				Lighting.AddLight(Projectile.Center, 0.6f, 0.05f, 0.05f);
				for (int i = 0; i < 2; i++)
					ArchUtil.Dust(Projectile.Center + Main.rand.NextVector2Circular(5, 8), DustID.Blood, Projectile.velocity * 0.2f, 1.6f);
			}
		}

		public override void OnHitPlayer(Player target, Player.HurtInfo info)
		{
			if ((int)Projectile.ai[0] == 1)
				target.AddBuff(BuffID.Weak, 120);
			if ((int)Projectile.ai[0] == 2)
				target.velocity.X += Math.Sign(Projectile.velocity.X) * 8f; // the wind shoves you along
		}
	}

	/// <summary>Damar (24 Dec): the Eye's falling barrage is red lasers (the game's eye laser, drawn long), not blood dust.</summary>
	public class ArchEyeBolt : ModProjectile
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.EyeLaser;

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 12;
			Projectile.hostile = true;
			Projectile.friendly = false;
			Projectile.tileCollide = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 240;
		}

		public override void AI()
		{
			Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
			Lighting.AddLight(Projectile.Center, 0.8f, 0.1f, 0.1f);
		}

		public override Color? GetAlpha(Color lightColor) => new Color(255, 255, 255, 0);

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D tex = TextureAssets.Projectile[Type].Value;
			Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, new Color(255, 255, 255, 0), Projectile.rotation,
				tex.Size() / 2f, new Vector2(1.6f, 3f), SpriteEffects.None, 0);
			return false;
		}
	}

	/// <summary>The Eye's Watchers: slow lasers that give Slow for 1 s.</summary>
	public class ArchWatcherLaser : ModProjectile
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.EyeLaser;

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 8;
			Projectile.hostile = true;
			Projectile.friendly = false;
			Projectile.tileCollide = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 300;
			Projectile.alpha = 0;
		}

		public override void AI()
		{
			Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
			Lighting.AddLight(Projectile.Center, 0.6f, 0.1f, 0.1f);
		}

		public override Color? GetAlpha(Color lightColor) => new Color(255, 255, 255, 0);

		public override void OnHitPlayer(Player target, Player.HurtInfo info) => target.AddBuff(BuffID.Slow, 60);
	}

	/// <summary>
	/// Corrupt Bloom: a cloud left where an Eater segment died. It swells for 0.3 s (no damage), then hurts and gives
	/// Weak for ai[0] ticks.
	/// </summary>
	public class ArchCorruptCloud : ModProjectile
	{
		public const int Swell = 18;

		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.WoodenArrowFriendly;

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 88;
			Projectile.hostile = true;
			Projectile.friendly = false;
			Projectile.tileCollide = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 600;
		}

		public override bool PreDraw(ref Color lightColor) => false;

		public override bool CanHitPlayer(Player target) => Projectile.ai[1] >= Swell;

		public override void AI()
		{
			if (Projectile.ai[1] == 0 && Projectile.ai[0] > 0)
				Projectile.timeLeft = (int)Projectile.ai[0] + Swell;
			Projectile.ai[1]++;
			Projectile.velocity = Vector2.Zero;
			if (Main.dedServ)
				return;
			bool swelling = Projectile.ai[1] < Swell;
			float r = swelling ? 44f * Projectile.ai[1] / Swell : 44f;
			int n = swelling ? 3 : 4;
			for (int i = 0; i < n; i++)
			{
				Vector2 off = Main.rand.NextVector2Circular(r, r);
				ArchUtil.Dust(Projectile.Center + off, swelling ? DustID.Demonite : DustID.CorruptGibs,
					Main.rand.NextVector2Circular(0.6f, 0.6f), swelling ? 1.4f : 1.7f);
			}
			Lighting.AddLight(Projectile.Center, 0.35f, 0.1f, 0.45f);
		}

		public override void OnHitPlayer(Player target, Player.HurtInfo info) => target.AddBuff(BuffID.Weak, 120);
	}

	/// <summary>Queen Bee's Beehive Barrage: a bee that turns slightly toward player ai[0] for 1 s.</summary>
	public class ArchBee : ModProjectile
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Bee;

		public override void SetStaticDefaults() => Main.projFrames[Type] = Main.projFrames[ProjectileID.Bee];

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 12;
			Projectile.hostile = true;
			Projectile.friendly = false;
			Projectile.tileCollide = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 300;
		}

		public override void AI()
		{
			int who = (int)Projectile.ai[0];
			if (++Projectile.ai[1] <= 60 && who >= 0 && who < Main.maxPlayers && Main.player[who].active)
				Projectile.velocity = ArchShuriken.Turn(Projectile.velocity, Main.player[who].Center - Projectile.Center, MathHelper.ToRadians(0.5f));
			Projectile.spriteDirection = Projectile.velocity.X < 0 ? -1 : 1;
			if (++Projectile.frameCounter >= 3)
			{
				Projectile.frameCounter = 0;
				Projectile.frame = (Projectile.frame + 1) % Main.projFrames[Type];
			}
		}
	}

	/// <summary>
	/// Deerclops' Ice Line: ice that runs along a line toward a player. ai[0] = delay in ticks, ai[1] = player,
	/// ai[2] = 0 on the ground, 1 at the player's height (taken when it starts).
	/// </summary>
	public class ArchIceLine : ModProjectile
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.WoodenArrowFriendly;

		public override void SetDefaults()
		{
			Projectile.width = 24;
			Projectile.height = 44;
			Projectile.hostile = true;
			Projectile.friendly = false;
			Projectile.tileCollide = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 400;
		}

		public override bool PreDraw(ref Color lightColor) => false;

		private bool Waiting => Projectile.localAI[1] <= Projectile.ai[0];

		public override bool CanHitPlayer(Player target) => !Waiting;

		public override void AI()
		{
			if (Projectile.localAI[1] == 0)
			{
				Projectile.localAI[0] = Projectile.velocity.X;
				Projectile.position.Y -= Projectile.height; // the spawn point is the line's floor
				Projectile.timeLeft = (int)Projectile.ai[0] + 110;
			}
			Projectile.localAI[1]++;
			if (Waiting)
			{
				Projectile.velocity = Vector2.Zero;
				return;
			}
			if (Projectile.localAI[1] == Projectile.ai[0] + 1)
			{
				int who = (int)Projectile.ai[1];
				if (Projectile.ai[2] == 1f && who >= 0 && who < Main.maxPlayers && Main.player[who].active)
					Projectile.position.Y = Main.player[who].Bottom.Y - Projectile.height;
				SoundEngine.PlaySound(SoundID.DeerclopsIceAttack with { Volume = 0.6f }, Projectile.Center);
			}
			Projectile.velocity = new Vector2(Projectile.localAI[0], 0f);
			Lighting.AddLight(Projectile.Center, 0.3f, 0.5f, 0.8f);
			for (int i = 0; i < 3; i++)
				ArchUtil.Dust(Projectile.Bottom + new Vector2(Main.rand.NextFloat(-12f, 12f), -Main.rand.NextFloat(44f)), DustID.Ice,
					new Vector2(0, -2.5f), 1.5f);
		}
	}

	/// <summary>Queen Slime's crystal shard. ai[0] = how many ticks it lasts. Passes through blocks.</summary>
	public class ArchShard : ModProjectile
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.QueenSlimeMinionBlueSpike;

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 12;
			Projectile.hostile = true;
			Projectile.friendly = false;
			Projectile.tileCollide = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 300;
		}

		public override void AI()
		{
			if (Projectile.localAI[0] == 0f && Projectile.ai[0] > 0f)
			{
				Projectile.localAI[0] = 1f;
				Projectile.timeLeft = (int)Projectile.ai[0];
			}
			Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
			if (Main.rand.NextBool(6))
				Dust.NewDustPerfect(Projectile.Center, DustID.BlueCrystalShard, Vector2.Zero, 0, default, 0.8f).noGravity = true;
		}

		// ai[1] = 1: from the Cultist's Ice Mist.
		public override void OnHitPlayer(Player target, Player.HurtInfo info)
		{
			if (Projectile.ai[1] == 1f)
				ArchCultistShot.Afflict(target, BuffID.Chilled);
		}
	}

	/// <summary>A red laser bolt (Destroyer, Twins, Prime). Passes through blocks.</summary>
	public class ArchBolt : ModProjectile
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.DeathLaser;

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 8;
			Projectile.hostile = true;
			Projectile.friendly = false;
			Projectile.tileCollide = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 180;
			Projectile.extraUpdates = 1;
		}

		public override void AI() => Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

		// ai[0] = 1: from the Cultist's lightning orb.
		public override void OnHitPlayer(Player target, Player.HurtInfo info)
		{
			if (Projectile.ai[0] == 1f)
				ArchCultistShot.Afflict(target, ModContent.BuffType<ArchParalysis>());
		}

		public override Color? GetAlpha(Color lightColor) => Color.White;
	}

	/// <summary>
	/// Prime's cannon bomb: lobbed, falls under <see cref="Gravity"/>, and bursts after ai[0] ticks in a 4-tile blast.
	/// Passes through blocks, so building over it doesn't help.
	/// </summary>
	public class ArchBomb : ModProjectile
	{
		public const float Gravity = 0.3f;
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.BombSkeletronPrime;

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 22;
			Projectile.hostile = true;
			Projectile.friendly = false;
			Projectile.tileCollide = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 300;
		}

		public override void AI()
		{
			Projectile.ai[1]++;
			if (Projectile.ai[1] < Math.Max(1f, Projectile.ai[0]))
			{
				Projectile.velocity.Y += Gravity;
				Projectile.rotation += 0.15f;
				if (Main.rand.NextBool(3))
					Dust.NewDustPerfect(Projectile.Center, DustID.Smoke, Vector2.Zero, 100, default, 1f);
				return;
			}
			if (Projectile.ai[1] == Math.Max(1f, Projectile.ai[0]))
			{
				// Blow up: grow to the blast size for a few ticks.
				Projectile.velocity = Vector2.Zero;
				Projectile.Resize(128, 128);
				Projectile.alpha = 255;
				Projectile.timeLeft = 4;
				SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
				for (int i = 0; i < 25; i++)
					Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(50f, 50f), DustID.Torch, Main.rand.NextVector2Circular(5f, 5f), 0, default, 2f).noGravity = true;
			}
		}
	}

	/// <summary>Shared setup: a hostile shot that passes through blocks.</summary>
	public abstract class ArchShot : ModProjectile
	{
		protected void Base(int size, int life)
		{
			Projectile.width = Projectile.height = size;
			Projectile.hostile = true;
			Projectile.friendly = false;
			Projectile.tileCollide = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = life;
		}
	}

	/// <summary>
	/// One drone of the Destroyer's Drone Ring (Damar, 25 Dec): 12 drones close in to a circle 15 tiles around one player,
	/// stay on them, and fire in waves until the attack is over. They can't be shot down and don't hurt to touch.
	/// Before each wave the drones about to fire show a faint line for a third of a second. Half aim at where you are,
	/// half at where you're heading. ai[0] = the player, ai[1] = its place in the circle, ai[2] = <see cref="Pack"/>.
	/// </summary>
	public class ArchDrone : ArchShot
	{
		public const int Count = 12, FormTime = 70;
		private const int Tell = 20;

		public override string Texture => "Terraria/Images/NPC_" + NPCID.Probe;

		public static int Pack(int gap, int waves, int perWave, int seed) => gap + waves * 100 + perWave * 1000 + seed * 10000;

		/// <summary>Where a drone sits around the player, t ticks in.</summary>
		public static Vector2 Offset(int slot, int t)
		{
			float form = MathHelper.SmoothStep(0f, 1f, Math.Min(1f, t / (float)(FormTime - Tell)));
			float angle = slot * MathHelper.TwoPi / Count + MathHelper.ToRadians(0.35f) * t;
			return angle.ToRotationVector2() * (MathHelper.Lerp(30f, 15f, form) * 16f + 5f * (float)Math.Sin(t * 0.08f + slot * 2f));
		}

		public override void SetDefaults()
		{
			Base(26, 1200);
			Projectile.alpha = 255;
		}

		public override bool CanHitPlayer(Player target) => false;

		public override void AI()
		{
			int t = (int)Projectile.localAI[0]++;
			int info = (int)Projectile.ai[2], gap = info % 100, waves = info / 100 % 10, perWave = info / 1000 % 10, seed = info / 10000;
			int slot = (int)Projectile.ai[1];
			Player p = Main.player[(int)Projectile.ai[0]];
			if (!p.active || p.dead || t >= FormTime + waves * gap + 10 || !NPC.AnyNPCs(NPCID.TheDestroyer))
			{
				Projectile.Kill();
				return;
			}
			Projectile.velocity = Vector2.Zero;
			Projectile.Center = p.Center + Offset(slot, t);
			Projectile.alpha = Math.Max(0, 255 - t * 8);
			Projectile.rotation = (p.Center - Projectile.Center).ToRotation();

			int beat = t - (FormTime - Tell);
			int wave = beat / gap, at = beat % gap;
			if (beat < 0 || wave >= waves)
				return;
			// Evenly spread round the circle, one place further on each wave.
			int step = Count / perWave, turn = (slot - seed - wave + Count * 4) % Count;
			if (turn % step != 0 || at > Tell)
				return;
			if (at == 0)
			{
				Vector2 lead = turn / step % 2 == 0 ? Vector2.Zero : p.velocity * 36f;
				if (lead.Length() > 12f * 16f)
					lead = Vector2.Normalize(lead) * 12f * 16f;
				Projectile.localAI[1] = p.Center.X + lead.X;
				Projectile.localAI[2] = p.Center.Y + lead.Y;
			}
			Vector2 dir = Vector2.Normalize(new Vector2(Projectile.localAI[1], Projectile.localAI[2]) - Projectile.Center + new Vector2(0.01f, 0f));
			Projectile.rotation = dir.ToRotation();
			if (at < Tell)
			{
				Common.Bosses.Arch.ArchBeamDraw.Add(Projectile.Center, dir.ToRotation(), 30f * 16f, 2f, new Color(255, 60, 50) * (0.15f + 0.25f * at / Tell));
				return;
			}
			SoundEngine.PlaySound(SoundID.Item12 with { Volume = 0.6f }, Projectile.Center);
			if (Main.netMode != NetmodeID.MultiplayerClient)
				Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, dir * 6f, ModContent.ProjectileType<ArchDroneBolt>(), Projectile.damage, 0f, Main.myPlayer);
		}

		public override void OnKill(int timeLeft)
		{
			for (int i = 0; i < 6; i++)
				Dust.NewDustPerfect(Projectile.Center, DustID.Smoke, Main.rand.NextVector2Circular(2f, 2f));
		}

		public override bool PreDraw(ref Color lightColor)
		{
			// The game's Probe art faces left.
			Texture2D tex = TextureAssets.Projectile[Type].Value;
			bool left = Math.Cos(Projectile.rotation) < 0;
			Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, Color.Lerp(lightColor, Color.White, 0.5f) * Projectile.Opacity,
				Projectile.rotation + MathHelper.Pi, tex.Size() / 2f, 1f, left ? SpriteEffects.None : SpriteEffects.FlipVertically);
			return false;
		}
	}

	/// <summary>
	/// A shot-down Probe (Damar, 25 Dec): it pops up a little, falls through platforms, bounces, beeps, and explodes 1.5 s
	/// after it was destroyed, hurting players within 5 tiles. ai[0] = the angle it was shot down at.
	/// </summary>
	public class ArchProbeBomb : ArchShot
	{
		private const float Blast = 5 * 16f;

		public override string Texture => "Terraria/Images/NPC_" + NPCID.Probe;

		public override void SetDefaults()
		{
			Base(22, 90);
			Projectile.tileCollide = true;
		}

		public override bool CanHitPlayer(Player target) => false;

		public override bool TileCollideStyle(ref int width, ref int height, ref bool fallThrough, ref Vector2 hitboxCenterFrac)
		{
			fallThrough = true;
			return true;
		}

		public override void AI()
		{
			if (Projectile.localAI[0]++ == 0f)
				Projectile.rotation = Projectile.ai[0];
			Projectile.velocity.Y = Math.Min(Projectile.velocity.Y + 0.3f, 14f);
			Projectile.rotation += Projectile.velocity.X * 0.05f;
			if (Main.rand.NextBool(2))
				Dust.NewDustPerfect(Projectile.Center, DustID.Smoke, new Vector2(0f, -1f), 100, default, 1.2f);
			if (Projectile.timeLeft <= 30 && Projectile.timeLeft % 10 == 0)
				SoundEngine.PlaySound(SoundID.MenuTick with { Pitch = 0.6f, Volume = 1.2f }, Projectile.Center);
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			if (Projectile.velocity.Y != oldVelocity.Y)
				Projectile.velocity.Y = oldVelocity.Y > 2f ? oldVelocity.Y * -0.35f : 0f;
			if (Projectile.velocity.X != oldVelocity.X)
				Projectile.velocity.X = oldVelocity.X * -0.5f;
			Projectile.velocity.X *= 0.85f;
			return false;
		}

		public override void OnKill(int timeLeft)
		{
			SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
			Common.Bosses.Arch.ArchUtil.Poof(Projectile.Center, DustID.Smoke, 24, 5f);
			Common.Bosses.Arch.ArchUtil.Poof(Projectile.Center, DustID.Torch, 30, 7f);
			NPC boss = Common.Bosses.Arch.ArchProbe.Boss();
			if (boss != null && !Main.dedServ && Vector2.Distance(Main.LocalPlayer.Center, Projectile.Center) < Blast + Main.LocalPlayer.width / 2f)
				Common.Bosses.Arch.ArchUtil.HurtLocal(boss, 0.3f, Projectile.Center, 0, 0, 8f);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Main.instance.LoadNPC(NPCID.Probe);
			Texture2D tex = TextureAssets.Npc[NPCID.Probe].Value;
			// It blinks red in the last half second.
			Color c = Projectile.timeLeft <= 30 && Projectile.timeLeft / 5 % 2 == 0 ? new Color(255, 90, 80) : lightColor;
			Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, c, Projectile.rotation, tex.Size() / 2f, 1f, SpriteEffects.None);
			return false;
		}
	}

	/// <summary>A drone's laser. It fades 30 tiles out, so it only reaches just past the circle it was fired in.</summary>
	public class ArchDroneBolt : ArchBolt
	{
		public override void SetDefaults()
		{
			base.SetDefaults();
			Projectile.timeLeft = 80;
		}
	}

	/// <summary>Plantera's Hook Lunge hook. ai[0], ai[1] = where it latches; ai[2] = how long it holds in all.</summary>
	public class ArchHook : ArchShot
	{
		public override string Texture => "Terraria/Images/NPC_" + NPCID.PlanterasHook;

		public override void SetDefaults() => Base(24, 300);

		public override void AI()
		{
			if (Projectile.localAI[0] == 0f)
			{
				Projectile.localAI[0] = 1f;
				Projectile.timeLeft = Math.Max(30, (int)Projectile.ai[2]);
			}
			// It hit someone: it stays on them, harmless, until she charges.
			if (Projectile.localAI[1] > 0f)
			{
				Player held = Main.player[(int)Projectile.localAI[1] - 1];
				if (ArchHookPlayer.Held(held))
					Projectile.Center = held.Center;
				else
					Projectile.Kill();
				return;
			}
			if (Projectile.velocity != Vector2.Zero)
				foreach (Player f in Main.ActivePlayers)
					if (ArchHookPlayer.Held(f) && f.Distance(Projectile.Center) < 160f && !Taken(f))
					{
						Projectile.localAI[1] = f.whoAmI + 1;
						Projectile.velocity = Vector2.Zero;
						Projectile.damage = 0;
						Projectile.Center = f.Center;
						SoundEngine.PlaySound(SoundID.Dig, f.Center);
						return;
					}
			Vector2 anchor = new Vector2(Projectile.ai[0], Projectile.ai[1]);
			if (Projectile.velocity != Vector2.Zero && Vector2.Dot(anchor - Projectile.Center, Projectile.velocity) <= 0f)
			{
				// Latched: it holds still and no longer hurts.
				Projectile.Center = anchor;
				Projectile.velocity = Vector2.Zero;
				Projectile.damage = 0;
				SoundEngine.PlaySound(SoundID.Dig, anchor);
				for (int i = 0; i < 8; i++)
					Dust.NewDustPerfect(anchor, DustID.JunglePlants, Main.rand.NextVector2Circular(3f, 3f)).noGravity = true;
			}
			if (Projectile.velocity != Vector2.Zero)
				Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
		}

		/// <summary>Whether another hook already holds this player.</summary>
		private bool Taken(Player f)
		{
			foreach (Projectile h in Main.ActiveProjectiles)
				if (h.type == Type && h.whoAmI != Projectile.whoAmI && h.localAI[1] == f.whoAmI + 1)
					return true;
			return false;
		}

		public override bool CanHitPlayer(Player target) => Projectile.velocity != Vector2.Zero && !ArchHookPlayer.Held(target);

		public override void OnHitPlayer(Player target, Player.HurtInfo info) => target.AddBuff(ModContent.BuffType<ArchHooked>(), 90);
	}

	/// <summary>
	/// A Lihzahrd sun-fire column, full screen height, through blocks. ai[0] = ticks before it erupts (stone dust shows
	/// where), ai[1] = width in tiles, ai[2] = how long it burns.
	/// </summary>
	public class ArchSunPillar : ArchShot
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.WoodenArrowFriendly;
		private const float Half = 60f * 16f;

		public override void SetDefaults() => Base(16, 600);

		private int Delay => (int)Projectile.ai[0];
		private float Width => Math.Max(1f, Projectile.ai[1]) * 16f;
		private bool Burning => Projectile.localAI[1] >= Delay && Projectile.localAI[1] < Delay + Projectile.ai[2];

		public override void AI()
		{
			Projectile.localAI[1]++;
			int t = (int)Projectile.localAI[1];
			if (t >= Delay + Projectile.ai[2])
			{
				Projectile.Kill();
				return;
			}
			if (Main.dedServ)
				return;
			if (Projectile.ai[2] <= 15f)
			{
				WaveLook(t);
				return;
			}
			if (t >= Delay - 30 && t < Delay && t % 3 == 0)
			{
				// The tell: stone dust along the ground where it will rise.
				Vector2 ground = new Vector2(Projectile.Center.X + Main.rand.NextFloat(-Width / 2f, Width / 2f), Main.LocalPlayer.Bottom.Y);
				Dust.NewDustPerfect(ground, DustID.Stone, new Vector2(0f, -2f), 0, default, 1.2f);
			}
			if (t == Delay)
				SoundEngine.PlaySound(SoundID.Item74 with { Volume = 0.5f }, new Vector2(Projectile.Center.X, Main.LocalPlayer.Center.Y));
			if (Burning)
				for (int i = 0; i < 6; i++)
				{
					Vector2 at = new Vector2(Projectile.Center.X + Main.rand.NextFloat(-Width / 2f, Width / 2f), Main.LocalPlayer.Center.Y + Main.rand.NextFloat(-Main.screenHeight / 2f - 40f, Main.screenHeight / 2f + 40f));
					Dust d = Dust.NewDustPerfect(at, DustID.Torch, new Vector2(0f, -6f), 0, default, 2f);
					d.noGravity = true;
				}
		}

		private const int Cracks = 43;

		/// <summary>
		/// A pillar of the outward wave: the ground under it cracks and glows, brighter and brighter, for 0.72 s, then it
		/// burns at its full width for as long as it hurts, so what you see is what hits.
		/// </summary>
		private void WaveLook(int t)
		{
			if (t < Delay - Cracks)
				return;
			if (Projectile.localAI[0] == 0f)
				Projectile.localAI[0] = FloorUnder(Projectile.Center);
			float floor = Projectile.localAI[0], left = Projectile.Center.X - Width / 2f;
			if (t < Delay)
			{
				float k = (t - Delay + Cracks) / (float)Cracks;
				for (int i = 0; i < 2; i++)
				{
					Vector2 at = new(left + Main.rand.NextFloat(Width), floor - 2f);
					if (Main.rand.NextFloat() < 0.35f + 0.65f * k)
						ArchUtil.Dust(at, DustID.Torch, new Vector2(0f, -0.5f - 1.5f * k), 0.8f + 1.2f * k);
					if (Main.rand.NextBool(5))
						ArchUtil.Dust(at, DustID.Stone, new Vector2(Main.rand.NextFloat(-1f, 1f), -2f), 1f, default, false);
				}
				for (float x = left + 16f; x < left + Width; x += 32f)
					Lighting.AddLight(new Vector2(x, floor - 8f), new Vector3(1f, 0.55f, 0.15f) * k);
				return;
			}
			if (t == Delay)
				SoundEngine.PlaySound(SoundID.Item74 with { Volume = 0.5f }, new Vector2(Projectile.Center.X, floor));
			ArchBeamDraw.Add(new Vector2(Projectile.Center.X, Projectile.Center.Y + Half), -MathHelper.PiOver2, Half * 2f, Width, new Color(255, 150, 40) * 0.8f);
			for (int i = 0; i < 6; i++)
				ArchUtil.Dust(new Vector2(left + Main.rand.NextFloat(Width), floor - Main.rand.NextFloat(500f)), DustID.Torch, new Vector2(0f, -6f), 2f);
		}

		/// <summary>The top of the ground at or below a point, up to 60 tiles down.</summary>
		private static float FloorUnder(Vector2 from)
		{
			Point c = from.ToTileCoordinates();
			for (int y = c.Y; y < c.Y + 60; y++)
				if (WorldGen.InWorld(c.X, y, 2) && WorldGen.SolidTile(c.X, y) && !WorldGen.SolidTile(c.X, y - 1))
					return y * 16f;
			return from.Y + 48f;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
			Burning && targetHitbox.Intersects(new Rectangle((int)(Projectile.Center.X - Width / 2f), (int)(Projectile.Center.Y - Half), (int)Width, (int)(Half * 2f)));
	}

	/// <summary>Duke Fishron's bubble trail: hangs still for ai[0] ticks and pops when it touches you.</summary>
	public class ArchBubble : ArchShot
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Bubble;

		public override void SetDefaults() => Base(22, 120);

		public override void AI()
		{
			if (Projectile.localAI[0] == 0f)
			{
				Projectile.localAI[0] = 1f;
				Projectile.timeLeft = Math.Max(10, (int)Projectile.ai[0]);
			}
			Projectile.velocity *= 0.9f;
		}

		public override void OnHitPlayer(Player target, Player.HurtInfo info) => Projectile.Kill();

		public override void OnKill(int timeLeft)
		{
			SoundEngine.PlaySound(SoundID.Item54, Projectile.Center);
			for (int i = 0; i < 6; i++)
				Dust.NewDustPerfect(Projectile.Center, DustID.BubbleBurst_White, Main.rand.NextVector2Circular(2f, 2f));
		}
	}

	/// <summary>
	/// Bubble Prison: one bubble of a shrinking ring. ai[0], ai[1] = the ring's centre; ai[2] = tick it appears (gap
	/// bubbles close the gap halfway through). The spawn velocity carries its angle (X) and spin direction (Y).
	/// </summary>
	public class ArchPrisonBubble : ArchShot
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Bubble;
		/// <summary>Ticks it takes to form (harmless) and to close, its life, and when it is down to 5 tiles.</summary>
		public const int Form = 30, Shrink = 120, Life = Form + Shrink, TrapAt = Form + Shrink * 7 / 12;
		private const float Places = 16f;

		private Vector2 Middle => new(Projectile.ai[0], Projectile.ai[1]);
		private float Ring => 12f * 16f * (1f - MathHelper.Clamp((Life + 1 - Projectile.timeLeft - Form) / (float)Shrink, 0f, 1f));
		private float Turn => Projectile.localAI[1] + Projectile.localAI[2] * 0.01f * (Life + 1 - Projectile.timeLeft);
		/// <summary>How wide each bubble is, so the ring reads as a wall: its share of the circle.</summary>
		private float Wide => Math.Max(22f, Ring * MathHelper.TwoPi / Places);
		private bool Solid => Projectile.localAI[0] == 1f && Projectile.alpha < 100;

		public override void SetDefaults() => Base(22, 200);

		public override void AI()
		{
			if (Projectile.localAI[0] == 0f)
			{
				Projectile.localAI[0] = 1f;
				Projectile.localAI[1] = Projectile.velocity.X; // angle
				Projectile.localAI[2] = Projectile.velocity.Y; // spin
				Projectile.timeLeft = Life + 1;
				Projectile.alpha = 255;
			}
			Projectile.velocity = Vector2.Zero;
			int t = Life + 1 - Projectile.timeLeft;
			if (t >= Projectile.ai[2] && Projectile.alpha > 0)
				Projectile.alpha = Math.Max(0, Projectile.alpha - (Projectile.ai[2] > 0f ? 40 : 7));
			Projectile.Center = Middle + Turn.ToRotationVector2() * Ring;
			if (!Main.dedServ && Touches(Main.LocalPlayer.Hitbox) && !Main.LocalPlayer.dead)
				Throw(Main.LocalPlayer); // also while you're immune, so nobody slips through the wall
		}

		/// <summary>Whether a hitbox is on this bubble's stretch of the ring.</summary>
		private bool Touches(Rectangle box)
		{
			if (!Solid || Life + 1 - Projectile.timeLeft < Form)
				return false;
			Vector2 d = box.Center.ToVector2() - Middle;
			return Math.Abs(d.Length() - Ring) < Math.Min(30f, Wide * 0.45f) + 8f
				&& Math.Abs(MathHelper.WrapAngle(d.ToRotation() - Turn)) <= MathHelper.Pi / Places;
		}

		/// <summary>From inside it throws you back to the middle, from outside away (Damar: it keeps you in).</summary>
		private void Throw(Player p)
		{
			if (ArchBubblePlayer.Trapped(p))
				return;
			Vector2 d = p.Center - Middle;
			bool inside = d.Length() < Ring + 14f;
			p.velocity = d.SafeNormalize(-Vector2.UnitY) * (inside ? -8.7f : 7.7f);
			p.RemoveAllGrapplingHooks();
			p.fallStart = (int)(p.position.Y / 16f);
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => Touches(targetHitbox);

		public override bool CanHitPlayer(Player target) => Solid && !ArchBubblePlayer.Trapped(target);

		public override void OnHitPlayer(Player target, Player.HurtInfo info)
		{
			Throw(target);
			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				// The server owns it and has to know: the bubbles left decide the big one.
				ModPacket pk = Mod.GetPacket();
				pk.Write((byte)RPGLeveling.MessageType.BubblePop);
				pk.Write((short)Projectile.identity);
				pk.Send();
			}
			Projectile.Kill();
		}

		/// <summary>Server: a player popped one of the bubbles.</summary>
		public static void PopFrom(int identity)
		{
			int type = ModContent.ProjectileType<ArchPrisonBubble>();
			foreach (Projectile b in Main.ActiveProjectiles)
				if (b.type == type && b.identity == identity && b.owner == Main.myPlayer)
				{
					b.Kill();
					return;
				}
		}

		public override void OnKill(int timeLeft)
		{
			if (timeLeft <= 0)
				return;
			SoundEngine.PlaySound(SoundID.Item54, Projectile.Center);
			ArchUtil.Poof(Projectile.Center, DustID.BubbleBurst_White, 10, 3f);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D tex = TextureAssets.Projectile[Type].Value;
			Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, Color.White * (Projectile.Opacity * 0.85f), 0f,
				tex.Size() / 2f, Wide / tex.Width, SpriteEffects.None);
			return false;
		}
	}

	/// <summary>
	/// Riptide: a sharknado, full screen height (or width, for the one above you), through blocks. It drifts in, pulls
	/// nearby players toward it at 2 tiles a second, and throws a Sharkron at its player every second, for 6 s.
	/// ai[0] = player, ai[1] = 0 standing up / 1 lying flat above, ai[2] = the player's position when it formed (it
	/// stops 8 tiles from there).
	/// </summary>
	public class ArchSharknado : ArchShot
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Sharknado;
		private const float Long = 60f * 16f, Thick = 4f * 16f;

		public override void SetDefaults() => Base(16, 390);

		private bool Flat => Projectile.ai[1] != 0f;

		public override void AI()
		{
			int t = 390 - Projectile.timeLeft;
			float pos = Flat ? Projectile.Center.Y : Projectile.Center.X;
			if (Math.Abs(pos - Projectile.ai[2]) <= 8f * 16f)
				Projectile.velocity = Vector2.Zero;
			if (t < 30)
			{
				// The tell: water dust where it forms.
				if (!Main.dedServ && t % 2 == 0)
					Dust.NewDustPerfect(Projectile.Center + Along(Main.rand.NextFloat(-1f, 1f) * 20f * 16f), DustID.Water, Main.rand.NextVector2Circular(2f, 2f), 0, default, 1.3f);
				Projectile.position -= Projectile.velocity; // it waits before drifting
				return;
			}
			if (!Main.dedServ)
			{
				for (int i = 0; i < 4; i++)
				{
					Vector2 at = Projectile.Center + Along(Main.rand.NextFloat(-1f, 1f) * Long) + Across(Main.rand.NextFloat(-0.5f, 0.5f) * Thick);
					Dust d = Dust.NewDustPerfect(at, DustID.Water, Flat ? new Vector2(Main.rand.NextFloat(-6f, 6f), 0f) : new Vector2(0f, -6f), 0, default, 1.6f);
					d.noGravity = true;
				}
				Player me = Main.LocalPlayer;
				float gap = Flat ? Projectile.Center.Y - me.Center.Y : Projectile.Center.X - me.Center.X;
				if (me.active && !me.dead && Math.Abs(gap) < 50f * 16f && me.Distance(Projectile.Center) < 80f * 16f)
				{
					// The pull: 2 tiles a second, stopped by blocks like normal movement.
					float pull = Math.Sign(gap) * 2f * 16f / 60f;
					me.position += Collision.TileCollision(me.position, Flat ? new Vector2(0f, pull) : new Vector2(pull, 0f), me.width, me.height);
				}
			}
			if (t % 60 == 0 && Main.netMode != NetmodeID.MultiplayerClient)
			{
				int who = (int)Projectile.ai[0];
				Player p = who >= 0 && who < Main.maxPlayers && Main.player[who].active ? Main.player[who] : null;
				if (p != null)
				{
					Vector2 from = Projectile.Center + Along(Main.rand.NextFloat(-0.3f, 0.3f) * Long);
					int n = NPC.NewNPC(Projectile.GetSource_FromAI(), (int)from.X, (int)from.Y, NPCID.Sharkron2);
					if (n < Main.maxNPCs)
					{
						Main.npc[n].velocity = Vector2.Normalize(p.Center - from + new Vector2(0.1f, 0f)) * 12f;
						Main.npc[n].netUpdate = true;
					}
				}
			}
		}

		private Vector2 Along(float d) => Flat ? new Vector2(d, 0f) : new Vector2(0f, d);
		private Vector2 Across(float d) => Flat ? new Vector2(0f, d) : new Vector2(d, 0f);

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			if (Projectile.timeLeft > 360)
				return false;
			Rectangle r = Flat
				? new Rectangle((int)(Projectile.Center.X - Long), (int)(Projectile.Center.Y - Thick / 2f), (int)(Long * 2f), (int)Thick)
				: new Rectangle((int)(Projectile.Center.X - Thick / 2f), (int)(Projectile.Center.Y - Long), (int)Thick, (int)(Long * 2f));
			return targetHitbox.Intersects(r);
		}

		public override bool PreDraw(ref Color lightColor) => false; // drawn in dust
	}

	/// <summary>An Ethereal Lance. ai[0] = ticks it waits (still, a faint line of rainbow dust) before it flies.</summary>
	public class ArchLance : ArchShot
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.FairyQueenLance;

		public override void SetDefaults() => Base(14, 240);

		public override void AI()
		{
			if (Projectile.localAI[0] == 0f)
			{
				Projectile.localAI[0] = 1f;
				Projectile.localAI[1] = Projectile.velocity.X;
				Projectile.localAI[2] = Projectile.velocity.Y;
			}
			Vector2 v = new Vector2(Projectile.localAI[1], Projectile.localAI[2]);
			Projectile.rotation = v.ToRotation();
			if (Projectile.ai[0] > 0f)
			{
				Projectile.ai[0]--;
				Projectile.velocity = Vector2.Zero;
				Projectile.alpha = 120;
				if (!Main.dedServ && Main.rand.NextBool(3))
					Dust.NewDustPerfect(Projectile.Center, DustID.RainbowMk2, Vector2.Zero, 0, Main.hslToRgb(Main.rand.NextFloat(), 1f, 0.7f), 0.8f).noGravity = true;
				return;
			}
			Projectile.alpha = 0;
			Projectile.velocity = v;
		}

		public override bool CanHitPlayer(Player target) => Projectile.ai[0] <= 0f;

		public override Color? GetAlpha(Color lightColor) => Main.hslToRgb((Main.GlobalTimeWrappedHourly * 0.5f + Projectile.whoAmI * 0.1f) % 1f, 1f, 0.7f) * (1f - Projectile.alpha / 255f);
	}

	/// <summary>
	/// A Sun Dance ray around the Empress. ai[0] = starting angle, ai[1] = turn per tick, ai[2] = Empress index + 1000 x
	/// how many ticks it lasts. Harmless for its first half second while it grows.
	/// </summary>
	public class ArchSunRay : ArchShot
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.FairyQueenSunDance;
		private const float Len = 70f * 16f;

		public override void SetDefaults() => Base(16, 600);

		private NPC Owner
		{
			get
			{
				int i = (int)Projectile.ai[2] % 1000;
				return i >= 0 && i < Main.maxNPCs && Main.npc[i].active && Main.npc[i].type == NPCID.HallowBoss ? Main.npc[i] : null;
			}
		}

		private int Age => (int)Projectile.localAI[1];
		private float Angle => Projectile.ai[0] + Projectile.ai[1] * Age;

		public override void AI()
		{
			if (Projectile.localAI[0] == 0f)
			{
				Projectile.localAI[0] = 1f;
				Projectile.timeLeft = Math.Max(30, (int)(Projectile.ai[2] / 1000f));
			}
			Projectile.localAI[1]++;
			NPC owner = Owner;
			if (owner == null)
			{
				Projectile.Kill();
				return;
			}
			Projectile.Center = owner.Center;
			Projectile.velocity = Vector2.Zero;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			if (Age < 30)
				return false;
			float _ = 0f;
			Vector2 end = Projectile.Center + Angle.ToRotationVector2() * Len;
			return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center, end, 24f, ref _);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D tex = TextureAssets.Projectile[Type].Value;
			float grow = Math.Min(1f, Age / 30f);
			Color c = Main.hslToRgb((Main.GlobalTimeWrappedHourly * 0.3f + Projectile.ai[0] * 0.1f) % 1f, 1f, 0.7f) * (Age < 30 ? 0.35f : 0.9f);
			c.A = 0;
			Vector2 origin = new Vector2(tex.Width / 2f, tex.Height);
			Vector2 scale = new Vector2(0.6f, Len * grow / tex.Height);
			Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, c, Angle + MathHelper.PiOver2, origin, scale, SpriteEffects.None, 0);
			return false;
		}
	}

	/// <summary>A prismatic bolt from the Empress (Last Light's spiral).</summary>
	public class ArchPrismBolt : ArchShot
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.HallowBossRainbowStreak;

		public override void SetDefaults() => Base(14, 240);

		public override void AI() => Projectile.rotation = Projectile.velocity.ToRotation();

		public override Color? GetAlpha(Color lightColor) => Main.hslToRgb((Main.GlobalTimeWrappedHourly + Projectile.whoAmI * 0.13f) % 1f, 1f, 0.7f);
	}

	/// <summary>
	/// Plantera's seeds, petals and thorns. ai[0] = kind: 0 seed (Poisoned 5 s), 1 thorn ball (Poisoned 4 s),
	/// 2 petal (Poisoned 4 s). Passes through blocks.
	/// </summary>
	public class ArchSeed : ArchShot
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.SeedPlantera;

		public override void SetDefaults() => Base(12, 240);

		public override void AI()
		{
			Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
			if (!Main.dedServ && Main.rand.NextBool(4))
				Dust.NewDustPerfect(Projectile.Center, Projectile.ai[0] == 2f ? DustID.PinkFairy : DustID.JungleSpore, Vector2.Zero, 0, default, 0.9f).noGravity = true;
		}

		public override void OnHitPlayer(Player target, Player.HurtInfo info) =>
			target.AddBuff(BuffID.Poisoned, Projectile.ai[0] == 0f ? 300 : 240);

		public override bool PreDraw(ref Color lightColor)
		{
			int type = Projectile.ai[0] switch { 1f => ProjectileID.ThornBall, 2f => ProjectileID.FlowerPetal, _ => ProjectileID.SeedPlantera };
			Main.instance.LoadProjectile(type);
			Texture2D tex = TextureAssets.Projectile[type].Value;
			int frames = Math.Max(1, Main.projFrames[type]);
			Rectangle f = new Rectangle(0, 0, tex.Width, tex.Height / frames);
			Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, f, lightColor, Projectile.rotation, f.Size() / 2f, 1f, SpriteEffects.None, 0);
			return false;
		}
	}

	/// <summary>
	/// The Cultist's Elemental Storm. ai[0] = kind: 0 fireball (homes on player ai[1] for 1.5 s), 1 Ice Mist (drifts
	/// 1 s, then bursts into 8 shards), 2 lightning orb (hangs above you and fires 3 bolts).
	/// </summary>
	public class ArchCultistShot : ArchShot
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.CultistBossFireBall;

		public override void SetDefaults() => Base(20, 240);

		private Player Target
		{
			get
			{
				int who = (int)Projectile.ai[1];
				return who >= 0 && who < Main.maxPlayers && Main.player[who].active ? Main.player[who] : null;
			}
		}

		public override void AI()
		{
			int t = (int)++Projectile.localAI[0];
			Player p = Target;
			switch ((int)Projectile.ai[0])
			{
				case 0:
					if (t <= 90 && p != null)
						Projectile.velocity = ArchShuriken.Turn(Projectile.velocity, p.Center - Projectile.Center, MathHelper.ToRadians(1.5f));
					Projectile.rotation = Projectile.velocity.ToRotation();
					if (!Main.dedServ && Main.rand.NextBool(2))
						Dust.NewDustPerfect(Projectile.Center, DustID.Torch, Vector2.Zero, 0, default, 1.4f).noGravity = true;
					break;
				case 1:
					Projectile.rotation += 0.1f;
					if (!Main.dedServ)
						Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(14f, 14f), DustID.IceTorch, Vector2.Zero, 0, default, 1.3f).noGravity = true;
					if (t >= 60)
					{
						SoundEngine.PlaySound(SoundID.Item27, Projectile.Center);
						if (Main.netMode != NetmodeID.MultiplayerClient)
							for (int i = 0; i < 8; i++)
								Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, (i * MathHelper.TwoPi / 8f).ToRotationVector2() * 8f,
									ModContent.ProjectileType<ArchShard>(), Projectile.damage, 0f, Main.myPlayer, 90f, 1f);
						Projectile.Kill();
					}
					break;
				case 2:
					Projectile.velocity = Vector2.Zero;
					if (!Main.dedServ && Main.rand.NextBool(2))
						Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(18f, 18f), DustID.Electric, Vector2.Zero, 0, default, 0.9f).noGravity = true;
					if (t is 30 or 50 or 70 && p != null)
					{
						SoundEngine.PlaySound(SoundID.Item122 with { Volume = 0.6f }, Projectile.Center);
						if (Main.netMode != NetmodeID.MultiplayerClient)
							Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, Vector2.Normalize(p.Center - Projectile.Center + new Vector2(0.1f, 0f)) * 14f,
								ModContent.ProjectileType<ArchBolt>(), Projectile.damage, 0f, Main.myPlayer, 1f);
					}
					if (t >= 90)
						Projectile.Kill();
					break;
			}
		}

		public override bool CanHitPlayer(Player target) => Projectile.ai[0] != 2f;

		// Damar (26 Dec): fire burns, ice chills, lightning paralyses (ArchBolt).
		public override void OnHitPlayer(Player target, Player.HurtInfo info) => Afflict(target, Projectile.ai[0] == 1f ? BuffID.Chilled : BuffID.OnFire);

		/// <summary>5 s whatever the difficulty (Expert and Master would stretch some of these).</summary>
		public static void Afflict(Player p, int buff)
		{
			p.AddBuff(buff, 300);
			int i = p.FindBuffIndex(buff);
			if (i >= 0)
				p.buffTime[i] = 300;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			int type = Projectile.ai[0] switch { 1f => ProjectileID.CultistBossIceMist, 2f => ProjectileID.CultistBossLightningOrb, _ => ProjectileID.CultistBossFireBall };
			Main.instance.LoadProjectile(type);
			Texture2D tex = TextureAssets.Projectile[type].Value;
			int frames = Math.Max(1, Main.projFrames[type]);
			Rectangle f = new Rectangle(0, tex.Height / frames * (int)(Main.GameUpdateCount / 5 % frames), tex.Width, tex.Height / frames);
			Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, f, Color.White, Projectile.rotation, f.Size() / 2f, 1f, SpriteEffects.None, 0);
			return false;
		}
	}

	/// <summary>
	/// A Lunar Rift's shot. ai[0] = kind: 0 Solar fireball (arcs under gravity), 1 Vortex laser (straight, fast),
	/// 2 Nebula bolt (slow, homes on player ai[1]).
	/// </summary>
	public class ArchRiftShot : ArchShot
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.CultistBossFireBall;

		public override void SetDefaults() => Base(14, 300);

		public override void AI()
		{
			switch ((int)Projectile.ai[0])
			{
				case 0:
					Projectile.velocity.Y += 0.22f;
					break;
				case 2:
					int who = (int)Projectile.ai[1];
					if (who >= 0 && who < Main.maxPlayers && Main.player[who].active)
						Projectile.velocity = ArchShuriken.Turn(Projectile.velocity, Main.player[who].Center - Projectile.Center, MathHelper.ToRadians(1f));
					break;
			}
			Projectile.rotation = Projectile.velocity.ToRotation();
			if (!Main.dedServ && Main.rand.NextBool(2))
				Dust.NewDustPerfect(Projectile.Center, Projectile.ai[0] switch { 1f => DustID.Vortex, 2f => DustID.PinkTorch, _ => DustID.Torch }, Vector2.Zero, 0, default, 1.2f).noGravity = true;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			int type = Projectile.ai[0] switch { 1f => ProjectileID.VortexLaser, 2f => ProjectileID.NebulaBolt, _ => ProjectileID.CultistBossFireBall };
			Main.instance.LoadProjectile(type);
			Texture2D tex = TextureAssets.Projectile[type].Value;
			int frames = Math.Max(1, Main.projFrames[type]);
			Rectangle f = new Rectangle(0, 0, tex.Width, tex.Height / frames);
			Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, f, Color.White, Projectile.rotation, f.Size() / 2f, 1f, SpriteEffects.None, 0);
			return false;
		}
	}

	/// <summary>Moon Lord's Phantasmal Eye. ai[0] = player it homes on a little for 0.7 s (-1: none).</summary>
	public class ArchPhantasmalEye : ArchShot
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.PhantasmalEye;

		public override void SetDefaults() => Base(16, 240);

		public override void AI()
		{
			int who = (int)Projectile.ai[0];
			if (++Projectile.localAI[0] <= 40 && who >= 0 && who < Main.maxPlayers && Main.player[who].active)
				Projectile.velocity = ArchShuriken.Turn(Projectile.velocity, Main.player[who].Center - Projectile.Center, MathHelper.ToRadians(0.5f));
			Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
		}

		public override Color? GetAlpha(Color lightColor) => Color.White;
	}

	/// <summary>
	/// Moon Lord's Gravity Well: for 4 s it pulls every player toward it, while waves of 14 Phantasmal Spheres circle
	/// outward. ai[0] = 1 for the stronger version below half life: 7 waves instead of 5, 0.55 s apart instead of 0.8,
	/// 19 tiles a second instead of 15, and a 12.5-tile pull instead of 10.
	/// </summary>
	public class ArchGravityWell : ArchShot
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.PhantasmalSphere;

		public override void SetDefaults() => Base(10, 240);

		private bool Strong => Projectile.ai[0] == 1f;

		public override void AI()
		{
			int t = (int)++Projectile.localAI[0];
			Projectile.velocity = Vector2.Zero;
			// Damar (24 Dec): the spheres fly out faster (24 / 28 tiles a second, was 15 / 19) with longer gaps
			// between waves (1.25 s / 0.92 s, was 0.8 / 0.55), and reach right across the screen.
			int waves = Strong ? 7 : 5, gap = Strong ? 55 : 75;
			if (t == 1)
				Projectile.timeLeft = waves * gap + 10;
			if (t % gap == 1 && t / gap < waves && Main.netMode != NetmodeID.MultiplayerClient)
			{
				float speed = (Strong ? 28f : 24f) * 16f / 60f;
				float off = Main.rand.NextFloat(MathHelper.TwoPi), spin = t / gap % 2 == 0 ? 1f : -1f;
				for (int i = 0; i < 14; i++)
					Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ArchSphere>(),
						Projectile.damage, 0f, Main.myPlayer, off + i * MathHelper.TwoPi / 14f, speed, spin);
			}
			if (Main.dedServ)
				return;
			for (int i = 0; i < 3; i++)
			{
				// Purple dust spiralling in.
				Vector2 at = Projectile.Center + Main.rand.NextVector2CircularEdge(300f, 300f);
				Dust d = Dust.NewDustPerfect(at, DustID.PurpleTorch, (Projectile.Center - at).RotatedBy(0.6f) * 0.03f, 0, default, 1.6f);
				d.noGravity = true;
			}
			Player me = Main.LocalPlayer;
			if (me.active && !me.dead && me.Distance(Projectile.Center) < 150f * 16f && me.Distance(Projectile.Center) > 32f)
			{
				float pull = (Strong ? 12.5f : 10f) * 16f / 60f;
				me.position += Collision.TileCollision(me.position, Vector2.Normalize(Projectile.Center - me.Center) * pull, me.width, me.height);
			}
		}

		public override bool CanHitPlayer(Player target) => false;

		public override bool PreDraw(ref Color lightColor) => false;
	}

	/// <summary>A Phantasmal Sphere circling outward. ai[0] = angle, ai[1] = speed outward, ai[2] = spin direction.</summary>
	public class ArchSphere : ArchShot
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.PhantasmalSphere;

		public override void SetDefaults() => Base(30, 240);

		public override void AI()
		{
			if (Projectile.localAI[0] == 0f)
			{
				Projectile.localAI[1] = Projectile.Center.X;
				Projectile.localAI[2] = Projectile.Center.Y;
			}
			if (Projectile.localAI[0] == 0f && Projectile.ai[1] > 0f)
				Projectile.timeLeft = (int)(100f * 16f / Projectile.ai[1]) + 1; // out to 100 tiles, past any screen edge
			float t = ++Projectile.localAI[0];
			float a = Projectile.ai[0] + Projectile.ai[2] * 0.008f * t;
			Projectile.Center = new Vector2(Projectile.localAI[1], Projectile.localAI[2]) + a.ToRotationVector2() * Projectile.ai[1] * t;
			Projectile.velocity = Vector2.Zero;
		}

		public override Color? GetAlpha(Color lightColor) => Color.White * 0.9f;
	}

	/// <summary>
	/// The Brain's Psychic Wave: a circle that grows at 10 tiles a second until it has left everyone's screen. Its 4 gaps
	/// fly straight out and stay 5.25 tiles wide, about 1.75 players (Damar, 26 Dec). ai[0] = angle of the first gap,
	/// ai[1] = the Brain. It carries on by itself while he goes on to his next move.
	/// </summary>
	public class ArchPsychicWave : ArchShot
	{
		private const int Gaps = 4;
		private const float Speed = 160f / 60f, HalfGap = 42f, Screen = 1250f;
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.WoodenArrowFriendly;

		public override void SetDefaults()
		{
			Base(16, 1500);
			Projectile.hide = true;
		}

		public override bool ShouldUpdatePosition() => false;

		public override bool CanHitPlayer(Player target) => false; // it works its hits out itself

		private float Radius => Projectile.localAI[0] * Speed;

		private bool InGap(float angle)
		{
			for (int g = 0; g < Gaps; g++)
				if (ArchUtil.AngleDiff(angle, Projectile.ai[0] + MathHelper.TwoPi * g / Gaps) < Math.Asin(Math.Min(1f, HalfGap / Math.Max(1f, Radius))))
					return true;
			return false;
		}

		/// <summary>A random angle, but one where each player's nearest gap isn't inside the ground if that can be helped.</summary>
		public static float PickAngle(Vector2 from)
		{
			var all = ArchUtil.Fighters(from);
			float best = 0f;
			int most = -1;
			for (int tries = 0; tries < 20 && most < all.Count; tries++)
			{
				float a = Main.rand.NextFloat(MathHelper.TwoPi / Gaps);
				int open = 0;
				foreach (Player p in all)
				{
					Vector2 d = p.Center - from;
					float step = MathHelper.TwoPi / Gaps, near = a + step * (float)Math.Round((d.ToRotation() - a) / step);
					if (!Collision.SolidCollision(from + near.ToRotationVector2() * d.Length() - new Vector2(10f, 21f), 20, 42))
						open++;
				}
				if (open > most)
				{
					most = open;
					best = a;
				}
			}
			return best;
		}

		public override void AI()
		{
			Projectile.localAI[0]++;
			float r = Radius;
			NPC brain = ArchUtil.BossAt((int)Projectile.ai[1], NPCID.BrainofCthulhu);
			if (ArchUtil.Server)
			{
				float far = 0f;
				foreach (Player f in ArchUtil.Fighters(Projectile.Center))
					far = Math.Max(far, f.Distance(Projectile.Center));
				if (brain == null || r > Math.Min(far, 2400f) + Screen)
				{
					Projectile.Kill();
					return;
				}
			}
			if (Main.dedServ || brain == null || r < 8f)
				return;
			if (Projectile.localAI[0] % 2f == 0f)
			{
				int n = Math.Max(16, (int)(MathHelper.TwoPi * r / 40f));
				Rectangle view = new((int)Main.screenPosition.X - 60, (int)Main.screenPosition.Y - 60, Main.screenWidth + 120, Main.screenHeight + 120);
				for (int i = 0; i < n; i++)
				{
					float a = MathHelper.TwoPi * i / n + Main.rand.NextFloat(0.02f);
					Vector2 at = Projectile.Center + a.ToRotationVector2() * r;
					if (view.Contains(at.ToPoint()) && !InGap(a))
						ArchUtil.Dust(at, DustID.Blood, a.ToRotationVector2() * 0.5f, 1.2f);
				}
			}
			Vector2 d = Main.LocalPlayer.Center - Projectile.Center;
			if (Math.Abs(d.Length() - r) < 30f && !InGap(d.ToRotation()))
				ArchUtil.HurtLocal(brain, 0.6f, Projectile.Center, BuffID.Confused, 60, 9f);
		}
	}
}
