using System;
using Microsoft.Xna.Framework;
using RPGLeveling.Common.Bosses.Arch;
using Terraria;
using Terraria.Audio;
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
}
