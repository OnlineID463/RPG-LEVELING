using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.UI.Chat;

namespace RPGLeveling.Common.UI
{
	/// <summary>
	/// The mod's hover text, on a dark gold-trimmed box so it reads over anything (Damar, 26 Dec). Anything drawn in the
	/// interface sets the text each frame it's hovered; the last one set wins, and the box is drawn once, just under the cursor.
	/// </summary>
	public static class HoverBox
	{
		private const int PadX = 12, PadY = 9;
		private const float MaxTextWidth = 460f;
		private static string text;

		public static void Set(string value) => text = value;

		/// <summary>Called at the start of each interface draw.</summary>
		public static void Clear() => text = null;

		public static void Draw(SpriteBatch sb)
		{
			if (string.IsNullOrEmpty(text))
				return;
			var font = FontAssets.MouseText.Value;
			// Long lines wrap. Lines with colour codes are always short ones, and wrapping could split a code.
			string shown = string.Join("\n", text.Split('\n').Select(l => l.Contains('[') ? l : font.CreateWrappedText(l, MaxTextWidth)));
			Vector2 size = ChatManager.GetStringSize(font, shown, Vector2.One);
			// The font leaves a few empty pixels under the last line.
			int w = (int)Math.Ceiling(size.X) + PadX * 2, h = (int)Math.Ceiling(size.Y) - 6 + PadY * 2;

			int x = Main.mouseX + 18 + (Main.mouseItem.IsAir ? 0 : 34), y = Main.mouseY + 18;
			x = Math.Max(4, Math.Min(x, Main.screenWidth - w - 4));
			if (y + h > Main.screenHeight - 4)
				y = Math.Max(4, Main.mouseY - h - 6); // no room below: go above the cursor instead of covering what's hovered

			UIArt.Shadow(sb, new Rectangle(x, y, w, h), 6, 0.6f);
			UIArt.Draw9(sb, UIArt.Tex("Card"), new Rectangle(x, y, w, h), 8, Color.White);
			ChatManager.DrawColorCodedStringWithShadow(sb, font, shown, new Vector2(x + PadX, y + PadY), Color.White, 0f, Vector2.Zero, Vector2.One);

			// Keeps the name of an enemy or item in the world behind it from being drawn over the box.
			Main.instance.MouseTextNoOverride("");
		}
	}
}
