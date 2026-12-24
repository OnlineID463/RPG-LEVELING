using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Abilities;
using RPGLeveling.Common.Secrets;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Content.Secrets
{
	/// <summary>Harmless things that only look nice. Projectiles, so the game shows them to other players by itself.</summary>
	public abstract class SecretSight : ModProjectile
	{
		public override string Texture => "Terraria/Images/Item_0";
		protected Player Owner => Main.player[Projectile.owner];

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 16;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 60;
			Projectile.netImportant = true;
		}

		public override bool? CanDamage() => false;
		public override bool? CanCutTiles() => false;

		/// <summary>Draws a critter's frame at this projectile. Frames count from the critter's own sheet.</summary>
		protected void DrawCritter(int npcType, int first, int count, int speed, Color light)
		{
			Main.instance.LoadNPC(npcType);
			Texture2D tex = TextureAssets.Npc[npcType].Value;
			int frames = Math.Max(1, Main.npcFrameCount[npcType]);
			int f = Math.Min(frames - 1, first + (count > 1 ? (int)(Main.GameUpdateCount / speed) % count : 0));
			Rectangle src = tex.Frame(1, frames, 0, f);
			Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, src, light, 0f, src.Size() / 2f, 1f,
				Projectile.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
		}
	}

	/// <summary>Night Owl's owl: follows its friend on a full moon until dawn.</summary>
	public class SecretOwl : SecretSight
	{
		public override void AI()
		{
			Player p = Owner;
			if (!p.active || p.dead || Main.dayTime || Main.moonPhase != 0 || !AbilityPlayer.Has(p, AbilityId.NightOwl))
			{
				// Fly off, then go.
				Projectile.velocity = Vector2.Lerp(Projectile.velocity, new Vector2(Projectile.spriteDirection * 4f, -5f), 0.05f);
				return;
			}
			Projectile.timeLeft = 120;
			Vector2 goal = p.Center + new Vector2(-p.direction * 46f, -54f + 6f * MathF.Sin(Main.GameUpdateCount * 0.05f));
			Vector2 to = goal - Projectile.Center;
			if (to.LengthSquared() > 1600f * 1600f)
				Projectile.Center = goal;
			Projectile.velocity = Vector2.Lerp(Projectile.velocity, to * 0.08f, 0.15f);
			if (Math.Abs(to.X) > 20f)
				Projectile.spriteDirection = Math.Sign(to.X);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			DrawCritter(NPCID.Owl, 1, 4, 6, lightColor);
			return false;
		}
	}

	/// <summary>The bird that lands on a living statue.</summary>
	public class SecretBird : SecretSight
	{
		public override void AI()
		{
			Player p = Owner;
			bool perched = p.active && !p.dead && (p.GetModPlayer<SecretPlayer>().Auras & SecretAura.Statue) != 0;
			if (perched)
				Projectile.localAI[1] = 1f;
			if (!perched && (Projectile.localAI[1] == 1f || Projectile.localAI[0] > 60f))
			{
				Projectile.localAI[1] = 1f;
				Projectile.velocity = Vector2.Lerp(Projectile.velocity, new Vector2(5f, -5f), 0.08f);
				return;
			}
			if (Projectile.localAI[0]++ == 0f)
				Projectile.Center = p.Top + new Vector2(200f, -200f);
			Projectile.timeLeft = 90;
			Vector2 to = p.Top + new Vector2(0f, -8f) - Projectile.Center;
			Projectile.velocity = to.Length() < 3f ? to : to.SafeNormalize(Vector2.Zero) * Math.Min(4f, to.Length());
			Projectile.spriteDirection = -1;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			bool sitting = Projectile.velocity.LengthSquared() < 1f;
			DrawCritter(NPCID.Bird, sitting ? 0 : 1, sitting ? 1 : 4, 5, lightColor);
			return false;
		}
	}

	/// <summary>The reflection a Magic Mirror leaves behind at midnight: it waves, then fades.</summary>
	public class SecretReflection : SecretSight
	{
		private const int Life = 240;
		private Player ghost;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Projectile.width = 20;
			Projectile.height = 42;
			Projectile.timeLeft = Life;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			// A copy, so posing it never touches the real player.
			ghost ??= (Player)Owner.Clone();
			ghost.direction = Projectile.ai[0] < 0f ? -1 : 1;
			int wave = Projectile.timeLeft / 12 % 2 == 0 ? 1 : 2;
			ghost.bodyFrame = new Rectangle(0, 56 * wave, 40, 56);
			ghost.legFrame = new Rectangle(0, 0, 40, 56);
			ghost.itemAnimation = 0;
			float fade = 1f - Math.Min(1f, Projectile.timeLeft / 90f);
			Main.PlayerRenderer.DrawPlayer(Main.Camera, ghost, Projectile.position, 0f, Vector2.Zero, 0.35f + 0.65f * fade);
			return false;
		}
	}
}
