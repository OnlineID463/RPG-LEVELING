using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Bosses.CalamityPort
{
	/// <summary>
	/// The mod's own images for the bosses' warnings, lasers and shots (Assets/Boss), all drawn for this mod.
	/// Looks only: hitboxes, timing and damage live with the shots. Never touched on a server.
	/// </summary>
	public static class BossArt
	{
		public const string Path = "RPGLeveling/Assets/Boss/";

		/// <summary>How far the bright line of TargetRing and the outer edge of InfernoCircle are from the image's centre, in pixels.</summary>
		public const float RingRadius = 104f, InfernoRadius = 200f;

		private static Asset<Texture2D> Get(ref Asset<Texture2D> slot, string name) => slot ??= ModContent.Request<Texture2D>(Path + name);

		private static Asset<Texture2D> ring, glint, line, glow, red, cursed, electric, orb, smoke, circle, arrow, shadow, bolt, jewel, jewelPurple, bloodShot;
		public static Asset<Texture2D> TargetRing => Get(ref ring, "TargetRing");
		public static Asset<Texture2D> StarGlint => Get(ref glint, "StarGlint");
		public static Asset<Texture2D> WarnArrow => Get(ref arrow, "WarnArrow");
		public static Asset<Texture2D> AimLine => Get(ref line, "AimLine");
		public static Asset<Texture2D> SoftGlow => Get(ref glow, "SoftGlow");
		public static Asset<Texture2D> LaserRed => Get(ref red, "LaserRed");
		public static Asset<Texture2D> LaserCursed => Get(ref cursed, "LaserCursed");
		public static Asset<Texture2D> LaserElectric => Get(ref electric, "LaserElectric");
		public static Asset<Texture2D> PsychicOrb => Get(ref orb, "PsychicOrb");
		public static Asset<Texture2D> SmokePuffs => Get(ref smoke, "SmokePuffs");
		public static Asset<Texture2D> InfernoCircle => Get(ref circle, "InfernoCircle");
		public static Asset<Texture2D> ShadowflameBall => Get(ref shadow, "ShadowflameBall");
		public static Asset<Texture2D> InfernoBolt => Get(ref bolt, "InfernoBolt");
		public static Asset<Texture2D> CrownJewel => Get(ref jewel, "CrownJewel");
		public static Asset<Texture2D> CrownJewelPurple => Get(ref jewelPurple, "CrownJewelPurple");
		public static Asset<Texture2D> BloodShot => Get(ref bloodShot, "BloodShot");

		/// <summary>Draws an image centred on a screen position. A color with A = 0 adds light instead of covering.</summary>
		public static void Draw(Asset<Texture2D> art, Vector2 at, Color c, float rot, float scale, int frames = 1, int frame = 0)
		{
			Rectangle src = art.Value.Frame(1, frames, 0, frame);
			Main.EntitySpriteDraw(art.Value, at, src, c, rot, src.Size() / 2f, scale, SpriteEffects.None);
		}

		public static void DrawStretched(Asset<Texture2D> art, Vector2 at, Color c, float rot, Vector2 scale) =>
			Main.EntitySpriteDraw(art.Value, at, null, c, rot, art.Size() / 2f, scale, SpriteEffects.None);

		/// <summary>Lifts a pure colour a little toward white, so green and red warnings are as easy to see as cyan ones.</summary>
		public static Color Bright(Color c) => Color.Lerp(c == Color.Green ? Color.Lime : c, Color.White, 0.25f);

		/// <summary>A star of light with a soft glow behind it that swells and fades over its life (t from 0 to 1).</summary>
		public static void Glint(Vector2 world, Color c, Color core, float scale, float rot, float t)
		{
			float k = MathF.Sin(MathHelper.Clamp(t, 0f, 1f) * MathHelper.Pi);
			Vector2 at = world - Main.screenPosition;
			Draw(SoftGlow, at, c with { A = 0 } * (0.45f * k), 0f, scale * 0.6f * k);
			Draw(StarGlint, at, c with { A = 0 } * k, rot, scale * (0.6f + 0.6f * k));
			Draw(StarGlint, at, core with { A = 0 } * (0.8f * k), rot, scale * 0.55f * k);
		}

		/// <summary>A laser whose bright tip sits on the shot's small hitbox, with the rest trailing behind.</summary>
		public static void Laser(Projectile p, Asset<Texture2D> art, float scale) =>
			Laser(p.Center, p.velocity.ToRotation(), art, scale, p.Opacity);

		public static void Laser(Vector2 world, float rot, Asset<Texture2D> art, float scale, float opacity) =>
			Main.EntitySpriteDraw(art.Value, world - Main.screenPosition, null, Color.White with { A = 110 } * opacity,
				rot + MathHelper.PiOver2, new Vector2(art.Width() / 2f, 10f), scale, SpriteEffects.None);

		/// <summary>A thin line with an arrowhead that says "this is coming, this way". It grows and brightens as t goes from 0 to 1.</summary>
		public static void Pointer(Vector2 world, float rot, Color c, float t, float from, float length = 70f)
		{
			t = MathHelper.Clamp(t, 0f, 1f);
			Vector2 dir = rot.ToRotationVector2(), at = world - Main.screenPosition;
			Color light = Bright(c) with { A = 60 } * (0.25f + 0.65f * t);
			float len = length * (0.35f + 0.65f * t);
			DrawStretched(AimLine, at + dir * (from + len / 2f), light * 0.7f, rot, new Vector2(len / 210f, 0.6f));
			Draw(WarnArrow, at + dir * (from + len), light, rot, 0.75f + 0.2f * t);
		}

		/// <summary>The same arrow from a boss to the player it is after.</summary>
		public static void PointAtTarget(NPC npc, Color c, float t, float from, float length = 70f)
		{
			if (npc.HasValidTarget)
				Pointer(npc.Center, npc.DirectionTo(Main.player[npc.target].Center).ToRotation(), c, t, from, length);
		}

		/// <summary>
		/// A thin line from a boss to the player it is after. It never changes while it is up: it says an attack is coming and
		/// for whom, never when. The timing is for the player to learn.
		/// </summary>
		public static void TrackingLine(NPC npc, Color c, float from)
		{
			if (!npc.HasValidTarget)
				return;
			Vector2 to = Main.player[npc.target].Center - npc.Center;
			float len = to.Length() - from - 26f;
			if (len < 24f)
				return;
			Vector2 dir = to.SafeNormalize(Vector2.UnitY);
			DrawStretched(AimLine, npc.Center + dir * (from + len / 2f) - Main.screenPosition, Bright(c) with { A = 60 } * 0.6f, dir.ToRotation(), new Vector2(len / 256f, 0.7f));
		}

		/// <summary>A four-frame fireball flying head first.</summary>
		public static void Fireball(Projectile p, Asset<Texture2D> art, float scale)
		{
			Vector2 at = p.Center - Main.screenPosition;
			Rectangle src = art.Value.Frame(1, 4, 0, (int)(Main.GameUpdateCount / 5 + (uint)p.whoAmI) % 4);
			Main.EntitySpriteDraw(art.Value, at, src, Color.White, p.velocity.ToRotation() + MathHelper.PiOver2, new Vector2(src.Width / 2f, 13f), scale, SpriteEffects.None);
		}
	}
}
