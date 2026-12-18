using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.UI;
using Terraria;
using Terraria.GameContent;
using Terraria.UI;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>"Ability unlocked" banner at the bottom centre of the screen, shown the same way as vanilla achievement popups.</summary>
	public class AbilityUnlockedPopup : IInGameNotification
	{
		private const int Duration = 5 * 60;
		private readonly AbilityDef def;
		private int timeLeft = Duration;

		public AbilityUnlockedPopup(AbilityDef def) => this.def = def;

		public bool ShouldBeRemoved => timeLeft <= 0;

		public void Update() => timeLeft--;

		// Grows in over the first 0.3s and shrinks away over the last 0.3s, like achievements.
		private float Scale
		{
			get
			{
				int shown = Duration - timeLeft;
				if (shown < 18) return MathHelper.SmoothStep(0f, 1f, shown / 18f);
				if (timeLeft < 18) return MathHelper.SmoothStep(0f, 1f, timeLeft / 18f);
				return 1f;
			}
		}

		public void PushAnchor(ref Vector2 positionAnchorBottom) => positionAnchorBottom.Y -= 80f * Scale;

		public void DrawInGame(SpriteBatch sb, Vector2 bottomAnchorPosition)
		{
			float scale = Scale;
			if (scale <= 0.05f)
				return;
			const int w = 360, h = 70;
			var box = new Rectangle((int)(bottomAnchorPosition.X - w * scale / 2f), (int)(bottomAnchorPosition.Y - h * scale), (int)(w * scale), (int)(h * scale));
			UIArt.Draw9(sb, UIArt.Tex("Card"), box, 8, Color.White * scale);
			if (scale < 0.9f)
				return;

			var bubble = new Rectangle(box.X + 10, box.Y + 11, 48, 48);
			sb.Draw(UIArt.Tex("IconBubble"), bubble, Color.White);
			Main.instance.LoadItem(def.Icon);
			Texture2D tex = TextureAssets.Item[def.Icon].Value;
			Rectangle frame = Main.itemAnimations[def.Icon] != null ? Main.itemAnimations[def.Icon].GetFrame(tex) : tex.Frame();
			float iconScale = Math.Min(30f / Math.Max(frame.Width, frame.Height), 1.25f);
			sb.Draw(tex, bubble.Center.ToVector2(), frame, Color.White, 0f, frame.Size() / 2f, iconScale, SpriteEffects.None, 0f);

			Utils.DrawBorderString(sb, "Ability unlocked!", new Vector2(box.X + 68, box.Y + 8), new Color(180, 255, 140), 0.75f);
			Utils.DrawBorderString(sb, def.Name, new Vector2(box.X + 68, box.Y + 26), UIArt.Gold, 0.95f);
			string effect = def.Effect.Length > 44 ? def.Effect.Substring(0, 43) + "…" : def.Effect;
			Utils.DrawBorderString(sb, effect, new Vector2(box.X + 68, box.Y + 49), new Color(200, 220, 200), 0.62f);
		}
	}
}
