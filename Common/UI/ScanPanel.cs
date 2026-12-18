using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Configs;
using RPGLeveling.Common.Players;
using Terraria;
using Terraria.GameContent;

namespace RPGLeveling.Common.UI
{
	/// <summary>
	/// Scan enemy display, redesigned from Damar's sketch (17 Dec). No panel behind it: a round portrait, and the
	/// game's horizontal life bar reaching out to the right of it. The bar grows with the enemy's max life like the
	/// player's bar does, up to a cap. Enemies with more life than one bar holds get extra bars, shown as hearts under
	/// the bar (1 heart = 1 full bar). Bars alternate red and gold (the last bar is always red); the hearts are always red. While a bar drains,
	/// the next bar's colour shows behind it, and its heart shrinks like the classic hearts do when you lose life.
	/// </summary>
	public static class ScanPanel
	{
		private const string BarFolder = "Images\\UI\\PlayerResourceSets\\HorizontalBars\\";
		private const int MinSegments = 6, MaxSegments = 24, MaxBars = 10;

		private static Texture2D Bar(string name) =>
			Main.Assets.Request<Texture2D>(BarFolder + name, ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;

		private static readonly Color Gold = new(255, 196, 40), GoldLight = new(255, 236, 130);

		public static void Draw(SpriteBatch sb, NPC npc, int level, int playerLevel, bool plus)
		{
			float s = LevelingClientConfig.Instance.HudScale * 1.12f; // a touch larger than the raw HUD scale (Damar)
			Texture2D left = Bar("Panel_Left"), mid = Bar("HP_Panel_Middle"), right = Bar("HP_Panel_Right"), fill = Bar("HP_Fill");

			// Life per bar segment follows the player's own bar (their max life over 20 segments), so a bar as long
			// as yours means about as much life as you have.
			float perSegment = Math.Max(20f, Main.LocalPlayer.statLifeMax2 / 20f);
			int bars = Math.Clamp((int)Math.Ceiling(npc.lifeMax / (perSegment * MaxSegments)), 1, MaxBars);
			float perBar = npc.lifeMax / (float)bars;
			int segments = Math.Clamp((int)Math.Ceiling(perBar / perSegment), MinSegments, MaxSegments);

			float life = Math.Clamp(npc.life, 0, npc.lifeMax);
			int remaining = Math.Max(1, (int)Math.Ceiling(life / perBar));                 // bars left, this one included
			float current = (life - (remaining - 1) * perBar) / perBar;                      // 0..1 of the bar on top
			static bool IsGold(int barsLeft) => barsLeft % 2 == 0;                           // the last bar (1) is red

			// Never overlap the XP bar or its label: sit above them whatever the HUD scale, offset or resolution.
			int bottom = Math.Min(Main.screenHeight - LevelingClientConfig.Instance.ScanOffsetFromBottom,
				global::RPGLeveling.Common.Systems.LevelingUISystem.XPBarTop() - (int)(10 * s));
			int portraitSize = (int)(58 * s);
			var portrait = new Rectangle(16, bottom - portraitSize - (int)(20 * s), portraitSize, portraitSize);
			sb.Draw(UIArt.Tex("IconBubble"), portrait, Color.White);
			Main.instance.LoadNPC(npc.type);
			Texture2D tex = TextureAssets.Npc[npc.type].Value;
			Rectangle frame = npc.frame.Width > 0 ? npc.frame : tex.Frame(1, Math.Max(1, Main.npcFrameCount[npc.type]));
			float pscale = Math.Min(40f * s / Math.Max(frame.Width, frame.Height), 1.5f * s);
			sb.Draw(tex, portrait.Center.ToVector2(), frame, npc.GetAlpha(Color.White), 0f, frame.Size() / 2f, pscale, SpriteEffects.None, 0f);

			// The bar starts a little away from the portrait (they don't touch).
			var barPos = new Vector2(portrait.Right + 10 * s, portrait.Center.Y - 6 * s);
			Vector2 P(float x, float y) => barPos + new Vector2(x, y) * s;
			float frameWidth = left.Width * 2 + segments * mid.Width;

			// Name and level just above the bar.
			string name = npc.GivenOrTypeName;
			var font = FontAssets.MouseText.Value;
			Utils.DrawBorderString(sb, name, P(4, -24), UIArt.Gold, 0.8f * s);
			if (level > 0)
			{
				string lv = $"Lv {level}";
				Utils.DrawBorderString(sb, lv, P(10 + font.MeasureString(name).X * 0.8f, -24), LevelColor(level - playerLevel), 0.8f * s);
			}

			// Frame: left cap, one middle piece per segment, and the left cap mirrored as the right end so the bar is
			// closed on both sides (the vanilla right cap holds the heart, which goes below the bar here).
			sb.Draw(left, P(0, 0), null, Color.White, 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
			for (int i = 0; i < segments; i++)
				sb.Draw(mid, P(left.Width + i * mid.Width, 0), null, Color.White, 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
			sb.Draw(left, P(left.Width + segments * mid.Width, 0), null, Color.White, 0f, Vector2.Zero, s, SpriteEffects.FlipHorizontally, 0f);

			float fullW = segments * fill.Width;
			// Behind the top bar: the colour of the next bar, so it reads like the sketch (gold draining over red).
			if (remaining > 1)
				DrawFill(sb, fill, P(6, 6), fullW, 1f, IsGold(remaining - 1), s);
			DrawFill(sb, fill, P(6, 6), fullW, current, IsGold(remaining), s);

			// Hearts under the bar, one per bar, nearest the portrait first. The heart of the bar that is draining
			// shrinks with it; lost bars stay as dim hearts at the end.
			if (bars > 1)
			{
				for (int i = 0; i < bars; i++)
				{
					int barNumber = i + 1;                       // 1 = the last bar
					Texture2D heart = TextureAssets.Heart.Value; // hearts are always red; only the bar alternates
					var c = P(left.Width + 10 + i * 26, 30);
					float hs = 0.85f * s;
					Color col = Color.White;
					if (barNumber > remaining) { col = Color.White * 0.25f; hs *= 0.75f; }            // lost
					else if (barNumber == remaining) { float f = 0.55f + 0.45f * current; hs *= f; col *= 0.5f + 0.5f * current; } // draining
					sb.Draw(heart, c + heart.Size() * 0.85f * s / 2f, null, col, 0f, heart.Size() / 2f, hs, SpriteEffects.None, 0f);
				}
			}

			// Exact numbers to the right of the hearts (or under the bar), small.
			float textX = bars > 1 ? left.Width + 10 + bars * 26 + 6 : 6;
			Utils.DrawBorderString(sb, $"{npc.life:N0} / {npc.lifeMax:N0}", P(textX, 32), UIArt.Muted, 0.66f * s);
			if (plus)
				Utils.DrawBorderString(sb, $"Defense {npc.defense}   Contact damage {npc.damage}", P(6, 52), new Color(160, 210, 255), 0.66f * s);
		}

		/// <summary>The bar fill. Red uses the game's own fill texture; gold is drawn in the life-fruit colours.</summary>
		private static void DrawFill(SpriteBatch sb, Texture2D fill, Vector2 pos, float fullW, float part, bool gold, float s)
		{
			int w = (int)(fullW * Math.Clamp(part, 0f, 1f));
			if (w <= 0)
				return;
			if (!gold)
			{
				for (int x = 0; x < w; x += fill.Width)
				{
					int pw = Math.Min(fill.Width, w - x);
					sb.Draw(fill, pos + new Vector2(x * s, 0), new Rectangle(0, 0, pw, fill.Height), Color.White, 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
				}
				return;
			}
			Texture2D px = TextureAssets.MagicPixel.Value;
			sb.Draw(px, new Rectangle((int)pos.X, (int)pos.Y, (int)(w * s), (int)(fill.Height * s)), Gold);
			sb.Draw(px, new Rectangle((int)pos.X, (int)pos.Y, (int)(w * s), Math.Max(1, (int)(fill.Height * s / 3))), GoldLight);
		}

		private static Color LevelColor(int gap) =>
			gap >= 10 ? new Color(255, 70, 60) : gap >= 4 ? new Color(255, 165, 60) : gap >= -4 ? UIArt.Gold : new Color(160, 160, 160);
	}
}
