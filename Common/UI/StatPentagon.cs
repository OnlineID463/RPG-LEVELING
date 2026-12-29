using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Abilities;
using RPGLeveling.Common.Players;
using Terraria;
using Terraria.GameContent;
using Terraria.UI;

namespace RPGLeveling.Common.UI
{
	/// <summary>
	/// Pentagon chart of the character's build for the Overview tab (Damar, 17 Dec). Five axes built from every
	/// progression system (stat points, proficiency webs, gems and equipped abilities). The shape shows what the build
	/// leans into; its size grows with how much has been invested in total.
	/// </summary>
	public class StatPentagon : UIElement
	{
		public static readonly string[] Axes = { "Power", "Toughness", "Speed", "Magic", "Support" };
		private static readonly Color Fill = new(240, 180, 70), Edge = new(255, 228, 140), Grid = new(255, 236, 170);

		private static readonly Color[] AxisColors = { new(255, 140, 95), new(120, 185, 255), new(120, 225, 150), new(205, 150, 255), new(255, 215, 110) };

		public static float[] Values(Player p)
		{
			float[] w = BuildTitle.Weights(p);
			float S(StatType t) => w[(int)t];
			var v = new float[5];
			v[0] = S(StatType.Strength) + S(StatType.Finesse) + S(StatType.Dexterity) + S(StatType.Throwing) + S(StatType.Spirit) + 0.5f * S(StatType.Command) + 0.5f * S(StatType.Intelligence);
			v[1] = S(StatType.Vitality) + S(StatType.Endurance);
			v[2] = S(StatType.Agility) + 0.5f * S(StatType.Finesse);
			v[3] = S(StatType.Wisdom) + 0.5f * S(StatType.Intelligence);
			v[4] = S(StatType.Devotion) + 0.5f * S(StatType.Command);
			foreach (AbilityId id in p.GetModPlayer<AbilityPlayer>().Equipped)
			{
				var def = AbilityData.Get(id);
				int axis = def.Category switch
				{
					AbilityCategory.Combat or AbilityCategory.Class => 0,
					AbilityCategory.Defense => 1,
					AbilityCategory.Movement => 2,
					_ => 4,
				};
				v[axis] += def.Cost;
			}
			float total = v[0] + v[1] + v[2] + v[3] + v[4];
			float biggest = Math.Max(1f, Math.Max(Math.Max(v[0], v[1]), Math.Max(Math.Max(v[2], v[3]), v[4])));
			float size = Math.Clamp(total / 140f, 0.25f, 1f); // grows as you invest more
			for (int i = 0; i < 5; i++)
				v[i] = Math.Clamp(v[i] / biggest, 0.08f, 1f) * size;
			return v;
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			var dim = GetDimensions();
			Vector2 c = dim.Center();
			float r = Math.Min(dim.Width, dim.Height) / 2f - 22f;
			float[] v = Players.OverviewSnapshot.Current?.Shape ?? Values(Main.LocalPlayer);
			Vector2 Pt(int i, float k) { double a = -Math.PI / 2 + i * Math.PI * 2 / 5; return c + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r * k; }

			// Grid rings and spokes.
			for (int ring = 1; ring <= 4; ring++)
				for (int i = 0; i < 5; i++)
					Line(sb, Pt(i, ring / 4f), Pt((i + 1) % 5, ring / 4f), Grid * (ring == 4 ? 0.6f : 0.2f), 1f);
			for (int i = 0; i < 5; i++)
				Line(sb, c, Pt(i, 1f), Grid * 0.2f, 1f);

			// Filled shape: one even, see-through fill drawn a pixel row at a time (no overlapping strokes),
			// then a thin outline and small points at each corner.
			var poly = new Vector2[5];
			for (int i = 0; i < 5; i++)
				poly[i] = Pt(i, v[i]);
			PanelArt.Glow(sb, c, r * 2.2f, r * 2.2f, new Color(255, 170, 60), 0.22f);
			FillPolygon(sb, poly, Fill * 0.45f);
			for (int i = 0; i < 5; i++)
				Line(sb, poly[i], poly[(i + 1) % 5], Edge, 1.6f);
			for (int i = 0; i < 5; i++)
			{
				int x = (int)Math.Round(poly[i].X), y = (int)Math.Round(poly[i].Y);
				sb.Draw(TextureAssets.MagicPixel.Value, new Rectangle(x - 3, y - 3, 7, 7), new Color(20, 12, 6));
				sb.Draw(TextureAssets.MagicPixel.Value, new Rectangle(x - 2, y - 2, 5, 5), AxisColors[i]);
			}

			// Axis labels just outside the outer ring.
			var font = FontAssets.MouseText.Value;
			for (int i = 0; i < 5; i++)
			{
				Vector2 at = Pt(i, 1.18f);
				Vector2 size = font.MeasureString(Axes[i]) * 0.7f;
				Utils.DrawBorderString(sb, Axes[i], at - size / 2f, AxisColors[i], 0.7f);
			}
		}

		/// <summary>Fills a simple polygon with 1-pixel rows (scanline), so the fill has one even shade everywhere.</summary>
		private static void FillPolygon(SpriteBatch sb, Vector2[] pts, Color col)
		{
			float minY = float.MaxValue, maxY = float.MinValue;
			foreach (var p in pts) { minY = Math.Min(minY, p.Y); maxY = Math.Max(maxY, p.Y); }
			var xs = new System.Collections.Generic.List<float>(8);
			for (int y = (int)Math.Ceiling(minY); y <= (int)Math.Floor(maxY); y++)
			{
				float sy = y + 0.5f;
				xs.Clear();
				for (int i = 0; i < pts.Length; i++)
				{
					Vector2 a = pts[i], b = pts[(i + 1) % pts.Length];
					if ((a.Y <= sy && b.Y > sy) || (b.Y <= sy && a.Y > sy))
						xs.Add(a.X + (sy - a.Y) / (b.Y - a.Y) * (b.X - a.X));
				}
				xs.Sort();
				for (int k = 0; k + 1 < xs.Count; k += 2)
				{
					int x0 = (int)Math.Round(xs[k]), x1 = (int)Math.Round(xs[k + 1]);
					if (x1 > x0)
						sb.Draw(TextureAssets.MagicPixel.Value, new Rectangle(x0, y, x1 - x0, 1), col);
				}
			}
		}

		private static void Line(SpriteBatch sb, Vector2 a, Vector2 b, Color col, float width)
		{
			Vector2 d = b - a;
			float len = d.Length();
			if (len < 0.5f)
				return;
			sb.Draw(TextureAssets.MagicPixel.Value, a, new Rectangle(0, 0, 1, 1), col, (float)Math.Atan2(d.Y, d.X), new Vector2(0f, 0.5f), new Vector2(len, width), SpriteEffects.None, 0f);
		}
	}
}
