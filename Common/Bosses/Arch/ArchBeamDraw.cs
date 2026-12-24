using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Bosses.Arch
{
	/// <summary>
	/// Damar (24 Dec): the beam attacks look like lasers, not dust. Attacks add their beams each update; this draws
	/// the latest update's beams on every frame (the game can draw several frames per update) as a glow, a coloured
	/// body and a white core, out of the game's own plain pixel texture.
	/// </summary>
	public class ArchBeamDraw : ModSystem
	{
		private struct Beam
		{
			public Vector2 From;
			public float Angle, Length, Width;
			public Color Color;
		}

		private static readonly List<Beam> beams = new();
		private static ulong stamp;

		/// <summary>Adds a beam for this update. A thin, faint one makes an aiming line; a wide one a laser.</summary>
		public static void Add(Vector2 from, float angle, float length, float width, Color color)
		{
			if (Main.dedServ)
				return;
			if (stamp != Main.GameUpdateCount)
			{
				beams.Clear();
				stamp = Main.GameUpdateCount;
			}
			beams.Add(new Beam { From = from, Angle = angle, Length = length, Width = width, Color = color });
		}

		public override void OnWorldUnload() => beams.Clear();

		public override void PostDrawTiles()
		{
			if (beams.Count == 0 || stamp + 1 < Main.GameUpdateCount)
				return;
			Texture2D px = TextureAssets.MagicPixel.Value;
			var src = new Rectangle(0, 0, 1, 1);
			var origin = new Vector2(0f, 0.5f);
			Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.PointClamp, DepthStencilState.None,
				RasterizerState.CullCounterClockwise, null, Main.GameViewMatrix.TransformationMatrix);
			foreach (Beam b in beams)
			{
				Vector2 at = b.From - Main.screenPosition;
				float flicker = 0.9f + 0.1f * (float)System.Math.Sin(Main.GlobalTimeWrappedHourly * 40f);
				Main.spriteBatch.Draw(px, at, src, b.Color * 0.35f, b.Angle, origin, new Vector2(b.Length, b.Width * 1.6f * flicker), SpriteEffects.None, 0f);
				Main.spriteBatch.Draw(px, at, src, b.Color * 0.8f, b.Angle, origin, new Vector2(b.Length, b.Width), SpriteEffects.None, 0f);
				if (b.Width >= 6f)
					Main.spriteBatch.Draw(px, at, src, Color.White * 0.9f, b.Angle, origin, new Vector2(b.Length, b.Width * 0.35f), SpriteEffects.None, 0f);
			}
			Main.spriteBatch.End();
		}
	}
}
