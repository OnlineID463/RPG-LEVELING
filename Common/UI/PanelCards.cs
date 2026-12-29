using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Proficiency;
using Terraria;
using Terraria.GameContent;
using Terraria.UI;

namespace RPGLeveling.Common.UI
{
	/// <summary>Drawing shared by the Proficiency and Overview looks (Damar, 29 Dec: "prof tab and mockups are a yes").</summary>
	public static class PanelArt
	{
		public static readonly Color Soft = new(222, 204, 172), Dim = new(135, 122, 104), Good = new(165, 240, 130), Bad = new(255, 140, 120);

		/// <summary>One colour per branch of a web: Fury red, Tempo teal, Guard blue.</summary>
		public static readonly Color[] BranchText = { new(255, 150, 120), new(130, 230, 205), new(150, 180, 255) };
		public static readonly Color[] BranchGlow = { new(190, 60, 40), new(50, 165, 150), new(70, 100, 215) };

		public static float Width(string s, float scale) => FontAssets.MouseText.Value.MeasureString(s).X * scale;

		/// <summary>One line of text centred on y. align: 0 left, 0.5 middle, 1 right. Shrinks to fit maxWidth.</summary>
		public static void Text(SpriteBatch sb, string s, float x, float y, float scale, Color color, float align = 0f, float maxWidth = 0f)
		{
			if (string.IsNullOrEmpty(s))
				return;
			float w = Width(s, scale);
			if (maxWidth > 0f && w > maxWidth)
			{
				scale *= Math.Max(0.55f, maxWidth / w);
				w = Width(s, scale);
			}
			Utils.DrawBorderString(sb, s, new Vector2(x - w * align, y - 10f * scale), color, scale);
		}

		/// <summary>A vanilla item picture fitted into a square, with no bubble behind it.</summary>
		public static void Item(SpriteBatch sb, int type, Vector2 centre, float size, Color color)
		{
			if (type <= 0 || type >= TextureAssets.Item.Length)
				return;
			Main.instance.LoadItem(type);
			Texture2D tex = TextureAssets.Item[type].Value;
			Rectangle frame = Main.itemAnimations[type] != null ? Main.itemAnimations[type].GetFrame(tex) : tex.Frame();
			float scale = Math.Min(size / Math.Max(frame.Width, frame.Height), 2f);
			sb.Draw(tex, centre, frame, color, 0f, frame.Size() / 2f, scale, SpriteEffects.None, 0f);
		}

		/// <summary>A round soft light.</summary>
		public static void Glow(SpriteBatch sb, Vector2 centre, float width, float height, Color color, float opacity)
		{
			Texture2D t = UIArt.Tex("Glow");
			sb.Draw(t, centre, null, color * opacity, 0f, t.Size() / 2f, new Vector2(width / t.Width, height / t.Height), SpriteEffects.None, 0f);
		}

		/// <summary>A soft light along a line.</summary>
		public static void GlowLine(SpriteBatch sb, Vector2 a, Vector2 b, Color color, float thickness, float opacity)
		{
			Texture2D t = UIArt.Tex("GlowLine");
			Vector2 d = b - a;
			sb.Draw(t, a, null, color * opacity, (float)Math.Atan2(d.Y, d.X), new Vector2(0f, t.Height / 2f), new Vector2(d.Length() / t.Width, thickness / t.Height), SpriteEffects.None, 0f);
		}

		/// <summary>The number a value starts with ("+12%" is 12, "18% / 40%" is 18), or null if it has none.</summary>
		public static float? Number(string s)
		{
			int n = 0;
			while (n < s.Length && (char.IsDigit(s[n]) || s[n] is '.' or ',' || n == 0 && s[n] is '+' or '-'))
				n++;
			return float.TryParse(s.AsSpan(0, n).ToString().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : null;
		}
	}

	/// <summary>One weapon type in the Proficiency list: icon, name, level, a thin XP bar and a green badge for points to spend.</summary>
	public class WeaponRow : OrnateBox
	{
		private readonly WeaponType type;

		public WeaponRow(WeaponType type) : base("Button", "ButtonHover")
		{
			this.type = type;
			var icon = new ItemIcon(Icons.Weapon(type), 28f) { VAlign = 0.5f, IgnoresMouseInteraction = true };
			icon.Left.Set(3f, 0f);
			Append(icon);
		}

		public override void MouseOver(UIMouseEvent evt)
		{
			base.MouseOver(evt);
			Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.MenuTick);
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			base.DrawSelf(sb);
			Rectangle r = GetDimensions().ToRectangle();
			var pp = LevelingMenu.Viewed.GetModPlayer<ProficiencyPlayer>();
			bool on = Highlight?.Invoke() ?? false;
			int unspent = LevelingMenu.ReadOnly ? 0 : pp.Unspent(type);
			float right = r.Right - 34f;
			string level = pp.Level[(int)type].ToString();
			PanelArt.Text(sb, level, right, r.Y + 13f, 0.72f, on ? UIArt.Gold : UIArt.Muted, 1f);
			PanelArt.Text(sb, ProficiencyData.Name(type), r.X + 36f, r.Y + 13f, 0.72f, on ? UIArt.Gold : PanelArt.Soft, 0f, right - r.X - 42f - PanelArt.Width(level, 0.72f));
			var bar = new Rectangle(r.X + 37, r.Y + 23, (int)right - r.X - 37, 3);
			bool full = WebHeader.Progress(pp, type, out float fill, out _);
			UIArt.Groove(sb, bar, (int)(bar.Width * fill), full ? new Color(140, 116, 70) : new Color(226, 184, 90));
			if (unspent <= 0)
				return;
			var badge = new Rectangle(r.Right - 28, r.Y + r.Height / 2 - 10, 20, 20);
			sb.Draw(UIArt.Tex("Badge"), badge, Color.White);
			PanelArt.Text(sb, unspent.ToString(), badge.Center.X, badge.Center.Y, 0.65f, new Color(235, 255, 220), 0.5f, 16f);
		}
	}

	/// <summary>The card above a web: weapon icon, level, XP bar and the points left to spend.</summary>
	public class WebHeader : OrnateBox
	{
		private readonly Func<WeaponType> type;
		private readonly ItemIcon icon;

		public WebHeader(Func<WeaponType> type) : base("Card")
		{
			this.type = type;
			icon = new ItemIcon(0, 38f) { VAlign = 0.5f };
			icon.Left.Set(6f, 0f);
			Append(icon);
		}

		/// <summary>How full the XP bar is and what it says. True when no more XP can be earned for now.</summary>
		public static bool Progress(ProficiencyPlayer pp, WeaponType t, out float fill, out string text)
		{
			int level = pp.Level[(int)t];
			fill = 1f;
			if (level >= ProficiencyPlayer.MaxLevelFor(t))
			{
				text = "Highest level";
				return true;
			}
			if (level >= pp.CapFor(t))
			{
				text = $"Full until character level {pp.NextTierLevel(t)}";
				return true;
			}
			double need = Math.Max(1, ProficiencyData.XPToNext(t, level));
			fill = MathHelper.Clamp((float)(pp.XP[(int)t] / need), 0f, 1f);
			text = $"{pp.XP[(int)t]:N0} / {need:N0} XP";
			return false;
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			base.DrawSelf(sb);
			WeaponType t = type();
			icon.SetItem(Icons.Weapon(t));
			Rectangle r = GetDimensions().ToRectangle();
			var pp = LevelingMenu.Viewed.GetModPlayer<ProficiencyPlayer>();
			int unspent = LevelingMenu.ReadOnly ? 0 : pp.Unspent(t);
			string name = ProficiencyData.Name(t);
			PanelArt.Text(sb, name, r.X + 52f, r.Y + 15f, 0.95f, UIArt.Gold);
			PanelArt.Text(sb, $"Proficiency {pp.Level[(int)t]}", r.X + 60f + PanelArt.Width(name, 0.95f), r.Y + 16f, 0.7f, PanelArt.Soft);
			var plate = new Rectangle(r.Right - 134, r.Y + 9, 96, 30);
			var bar = new Rectangle(r.X + 53, r.Y + 29, plate.X - r.X - 67, 10);
			bool full = Progress(pp, t, out float fill, out string text);
			UIArt.Groove(sb, bar, (int)(bar.Width * fill), full ? new Color(140, 116, 70) : new Color(226, 184, 90));
			PanelArt.Text(sb, text, bar.Center.X, bar.Center.Y, 0.6f, new Color(255, 245, 220), 0.5f);
			if (LevelingMenu.ReadOnly)
				return;
			UIArt.Box(sb, plate, "Inset", null, false);
			PanelArt.Text(sb, unspent == 1 ? "1 point" : $"{unspent} points", plate.Center.X, plate.Center.Y, 0.75f, unspent > 0 ? new Color(180, 255, 140) : PanelArt.Dim, 0.5f, 86f);
		}
	}

	/// <summary>A titled card of stat rows on the Overview: an icon, a name and one or three values per row.</summary>
	public class StatCard : OrnateBox
	{
		public record struct Row(string Label, int Icon, float? Base = null, bool LowerIsBetter = false);

		private readonly string title;
		private readonly int icon;
		private readonly Row[] rows;
		private readonly Func<string, string> value;
		/// <summary>Space above the first row, and how many of the top rows compete for "best" (the damage types).</summary>
		public float RowTop = 36f;
		public int Compete;
		/// <summary>The label of the row to highlight, asked for each frame.</summary>
		public Func<string> HotRow;
		public string[] Heads;
		/// <summary>The label of a row that also shows a bar, from "18% / 40%".</summary>
		public string BarRow;
		private static readonly float[] Rights = { 92f, 52f, 12f };

		public StatCard(string title, int icon, Row[] rows, Func<string, string> value) : base("Card")
		{
			this.title = title;
			this.icon = icon;
			this.rows = rows;
			this.value = value;
		}

		private static Color ColorOf(in Row row, string text)
		{
			if (text == "-")
				return PanelArt.Dim;
			if (row.Base is not float normal || PanelArt.Number(text) is not float v)
				return Color.White;
			if (Math.Abs(v - normal) < 0.005f)
				return PanelArt.Dim;
			return v > normal != row.LowerIsBetter ? PanelArt.Good : PanelArt.Bad;
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			base.DrawSelf(sb);
			Rectangle r = GetDimensions().ToRectangle();
			Texture2D px = TextureAssets.MagicPixel.Value;
			PanelArt.Item(sb, icon, new Vector2(r.X + 18, r.Y + 16), 17f, Color.White);
			PanelArt.Text(sb, title, r.X + 32f, r.Y + 16f, 0.8f, UIArt.Gold);
			sb.Draw(px, new Rectangle(r.X + 10, r.Y + 29, r.Width - 20, 1), new Color(190, 140, 60) * 0.7f);
			if (Heads != null)
				for (int c = 0; c < Heads.Length; c++)
					PanelArt.Text(sb, Heads[c], r.Right - Rights[c], r.Y + RowTop - 9f, 0.6f, UIArt.Muted, 1f);

			float step = (r.Height - RowTop - 6f) / rows.Length;
			int best = -1;
			float bestValue = 0.05f;
			for (int i = 0; i < Compete; i++)
				if (PanelArt.Number(value(rows[i].Label).Split('|')[0]) is float v && v > bestValue)
					(best, bestValue) = (i, v);
			string hot = HotRow?.Invoke();
			for (int i = 0; i < rows.Length; i++)
			{
				Row row = rows[i];
				float top = r.Y + RowTop + step * i, mid = top + step / 2f;
				var band = new Rectangle(r.X + 6, (int)top, r.Width - 12, (int)(top + step) - (int)top);
				bool lit = row.Label == hot;
				if (lit)
					sb.Draw(px, band, new Color(255, 190, 80) * 0.2f);
				else if (i % 2 == 0)
					sb.Draw(px, band, Color.Black * 0.24f);
				PanelArt.Item(sb, row.Icon, new Vector2(r.X + 18, mid), Math.Min(16f, step - 3f), Color.White);
				string text = value(row.Label);
				string[] cells = text.Split('|');
				float left = r.X + 31f + PanelArt.Width(row.Label, 0.7f) + 6f;
				PanelArt.Text(sb, row.Label, r.X + 31f, mid, 0.7f, lit ? UIArt.Gold : PanelArt.Soft);
				if (i == best)
				{
					// Damar (29 Dec): the highlight follows the held weapon, a star marks the best damage type.
					var star = new Vector2(left + 3f, mid);
					PanelArt.Item(sb, Terraria.ID.ItemID.FallenStar, star, 13f, Color.White);
					left += 11f;
					if (IsMouseHovering && Vector2.Distance(Main.MouseScreen, star) < 10f)
						HoverBox.Set("Your best damage type");
				}
				for (int c = 0; c < cells.Length; c++)
				{
					// One value sits in the last column. Each is kept clear of whatever is to its left.
					float right = r.Right - Rights[Rights.Length - cells.Length + c];
					Color color = lit ? UIArt.Gold : cells.Length == 1 ? ColorOf(row, cells[c])
						: cells[c] == "-" || PanelArt.Number(cells[c]) == 0f ? PanelArt.Dim : cells[c][0] == '-' ? PanelArt.Bad : Color.White;
					PanelArt.Text(sb, cells[c], right, mid, 0.7f, color, 1f, Math.Max(20f, right - left));
					left = right + 5f;
				}
				if (row.Label == BarRow && PanelArt.Number(text) is float now)
				{
					int slash = text.IndexOf('/');
					float max = slash > 0 ? PanelArt.Number(text[(slash + 1)..].Trim()) ?? now : now;
					var bar = new Rectangle(r.X + 31, (int)(top + step) - 4, r.Width - 43, 2);
					UIArt.Groove(sb, bar, (int)(bar.Width * MathHelper.Clamp(max > 0f ? now / max : 0f, 0f, 1f)), new Color(226, 184, 90));
				}
			}
		}
	}

	/// <summary>The held weapon's picture, name and proficiency at the top of its card.</summary>
	public class HeldWeaponPlate : UIElement
	{
		private readonly Func<string, string> value;

		public HeldWeaponPlate(Func<string, string> value)
		{
			this.value = value;
			IgnoresMouseInteraction = true;
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			Rectangle r = GetDimensions().ToRectangle();
			var frame = new Rectangle(r.X, r.Y, 40, 40);
			UIArt.Box(sb, frame, "Inset", null, false);
			int type = int.TryParse(value("Item"), out int t) && t < Terraria.ModLoader.ItemLoader.ItemCount ? t : 0;
			PanelArt.Item(sb, type, frame.Center.ToVector2(), 32f, Color.White);
			string proficiency = value("Proficiency");
			bool two = proficiency.Length > 0 && proficiency != "-";
			int rare = type > 0 ? Terraria.ID.ContentSamples.ItemsByType[type].rare : 0;
			Color color = type <= 0 ? PanelArt.Dim : Terraria.GameContent.UI.ItemRarity.GetColor(rare);
			PanelArt.Text(sb, type > 0 || value("Weapon") != "none" ? value("Weapon") : "No weapon held", r.X + 48f, r.Y + (two ? 13f : 20f), 0.8f, color, 0f, r.Width - 50f);
			if (two)
				PanelArt.Text(sb, proficiency, r.X + 48f, r.Y + 30f, 0.62f, UIArt.Muted, 0f, r.Width - 50f);
		}
	}

	/// <summary>The card at the top of the Overview: the character's head and four key numbers. Name and title are added by the tab.</summary>
	public class OverviewHeader : OrnateBox
	{
		private readonly Func<string, string> value;
		private static readonly (string Name, string Key, int Icon, Color Color)[] Plates =
		{
			("Life", "Survival/Max life", Terraria.ID.ItemID.LifeCrystal, new Color(255, 150, 130)),
			("Defense", "Survival/Defense", Terraria.ID.ItemID.CobaltShield, new Color(160, 205, 255)),
			("Damage", "Held weapon/Damage", Terraria.ID.ItemID.AvengerEmblem, new Color(255, 225, 140)),
			("Crit", "Held weapon/Crit chance", Terraria.ID.ItemID.EyeoftheGolem, new Color(220, 175, 255)),
		};

		public OverviewHeader(Func<string, string> value) : base("Card") => this.value = value;

		protected override void DrawSelf(SpriteBatch sb)
		{
			base.DrawSelf(sb);
			Rectangle r = GetDimensions().ToRectangle();
			var bubble = new Rectangle(r.X + 6, r.Y + 5, 38, 38);
			sb.Draw(UIArt.Tex("IconBubble"), bubble, Color.White);
			Main.MapPlayerRenderer.DrawPlayerHead(Main.Camera, LevelingMenu.Viewed, bubble.Center.ToVector2() + new Vector2(-1f, 0f), 1f, 0.95f, Color.Transparent);
			for (int i = 0; i < Plates.Length; i++)
			{
				var (name, key, icon, color) = Plates[i];
				var plate = new Rectangle(r.Right - 384 + i * 95, r.Y + 6, 89, 36);
				UIArt.Box(sb, plate, "Inset", null, false);
				PanelArt.Item(sb, icon, new Vector2(plate.X + 18, plate.Center.Y), 20f, Color.White);
				PanelArt.Text(sb, name, plate.X + 34f, plate.Y + 11f, 0.58f, UIArt.Muted);
				PanelArt.Text(sb, value(key), plate.X + 34f, plate.Y + 24f, 0.82f, color, 0f, 50f);
			}
			if (IsMouseHovering && Main.mouseX > r.Right - 390 && !LevelingMenu.ReadOnly)
				HoverBox.Set("These numbers count your current gear, weapon and buffs.");
		}
	}
}
