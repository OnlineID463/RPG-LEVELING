using System;
using Microsoft.Xna.Framework;
using RPGLeveling.Common.Bosses.Arch;
using Terraria;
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
}
