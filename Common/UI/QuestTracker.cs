using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Quests;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace RPGLeveling.Common.UI
{
	/// <summary>
	/// Damar (29 Dec): the quests tracked in the Journal, on a see-through card under the map. It starts right below the last
	/// line the player's info accessories show. Display only, so it never takes a click meant for an enemy behind it.
	/// </summary>
	public static class QuestTracker
	{
		private const int Width = 256, TextX = 44, Pad = 4;
		private const float GoalScale = 0.6f;
		private static readonly Color Ready = new(150, 255, 120);

		// tModLoader keeps its list of info lines (other mods' included) to itself.
		private static readonly System.Reflection.FieldInfo AllInfo = typeof(InfoDisplayLoader).GetField("InfoDisplays", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);

		/// <summary>How many lines of time, weather and so on the game draws under the map right now.</summary>
		public static int InfoLines(Player p)
		{
			int n = 0;
			if (AllInfo?.GetValue(null) is IList<InfoDisplay> all)
				foreach (InfoDisplay d in all)
					if (InfoDisplayLoader.Active(d) && !p.hideInfo[d.Type])
						n++;
			return n;
		}

		/// <summary>Where the info lines start (same numbers as the game) and end.</summary>
		public static (int start, int end) InfoArea(int lines)
		{
			int start = 90 + (Main.mapStyle == 1 && Main.mapEnabled ? 261 : 0);
			return (start, start + lines * (Main.screenHeight < 650 ? 20 : 22));
		}

		public static void Draw(SpriteBatch sb)
		{
			Player me = Main.LocalPlayer;
			if (Main.gameMenu || Main.playerInventory || me.ghost)
				return;
			var qp = me.GetModPlayer<QuestPlayer>();
			var rows = new List<(ActiveQuest quest, bool ready, List<string> goal, int height)>();
			foreach (ActiveQuest a in qp.TrackedQuests.Take(QuestPlayer.MaxTracked))
			{
				bool ready = qp.IsReady(a);
				var goal = ready ? new List<string> { $"Ready: talk to {TalkTo(a.Def)}" } : ChainCard.Wrap(a.Def.Objective, Width - TextX - 10, GoalScale);
				rows.Add((a, ready, goal, Math.Max(40, 22 + goal.Count * 14 + (ready || !HasBar(a.Def) ? 6 : 14))));
			}
			if (rows.Count == 0)
				return;

			int height = rows.Sum(r => r.height) + Pad * 2;
			var (start, end) = InfoArea(InfoLines(me));
			int x = Main.screenWidth - 48 - Width, y = end + 8;
			if (y + height > Main.screenHeight - 130) // a small screen with many info lines: go beside them instead
			{
				x = Main.screenWidth - 296 - Width;
				y = start;
			}

			UIArt.Draw9(sb, UIArt.Tex("Card"), new Rectangle(x, y, Width, height), 8, Color.White * 0.82f);
			int top = y + Pad;
			for (int i = 0; i < rows.Count; i++)
			{
				if (i > 0)
					sb.Draw(TextureAssets.MagicPixel.Value, new Rectangle(x + 10, top, Width - 20, 1), new Color(110, 82, 44) * 0.6f);
				DrawRow(sb, qp, rows[i].quest, rows[i].ready, rows[i].goal, new Rectangle(x, top, Width, rows[i].height));
				top += rows[i].height;
			}
		}

		private static bool HasBar(QuestDef d) => d.Kind != QuestKind.Explore || d.Count > 1;

		private static string TalkTo(QuestDef d) => "the " + Lang.GetNPCNameValue(NPC.AnyNPCs(QuestPlayer.RequesterType(d)) ? QuestPlayer.RequesterType(d) : Terraria.ID.NPCID.Guide);

		private static void DrawRow(SpriteBatch sb, QuestPlayer qp, ActiveQuest a, bool ready, List<string> goal, Rectangle r)
		{
			var font = FontAssets.MouseText.Value;
			var centre = new Vector2(r.X + 23, r.Center.Y);
			sb.Draw(UIArt.Tex("IconBubble"), new Rectangle((int)centre.X - 15, (int)centre.Y - 15, 30, 30), Color.White);
			int head = NPC.TypeToDefaultHeadIndex(QuestPlayer.RequesterType(a.Def));
			if (head >= 0 && head < TextureAssets.NpcHead.Length)
			{
				Texture2D tex = TextureAssets.NpcHead[head].Value;
				float s = Math.Min(1f, Math.Min(22f / tex.Width, 22f / tex.Height));
				sb.Draw(tex, centre, null, Color.White, 0f, tex.Size() / 2f, s, SpriteEffects.None, 0f);
			}

			float left = r.X + TextX, right = r.Right - 10;
			float nameScale = Math.Min(0.72f, (right - left) / Math.Max(1f, font.MeasureString(a.Def.Name).X));
			Utils.DrawBorderString(sb, a.Def.Name, new Vector2(left, r.Y + 3), UIArt.Gold, nameScale);
			for (int i = 0; i < goal.Count; i++)
				Utils.DrawBorderString(sb, goal[i], new Vector2(left, r.Y + 21 + i * 14), ready ? Ready : Color.White, GoalScale);
			if (ready || !HasBar(a.Def))
				return;
			var (have, need, detail) = qp.Progress(a);
			string count = a.Def.CoinCost > 0 ? detail : $"{have:N0} / {need:N0}";
			Vector2 size = font.MeasureString(count) * 0.56f;
			var bar = new Rectangle((int)left, r.Bottom - 10, (int)(right - left - size.X - 8), 4);
			if (bar.Width > 20)
				UIArt.Groove(sb, bar, (int)(bar.Width * MathHelper.Clamp(have / (float)Math.Max(1, need), 0f, 1f)), new Color(226, 184, 90));
			Utils.DrawBorderString(sb, count, new Vector2(right - size.X, r.Bottom - 15), UIArt.Muted, 0.56f);
		}
	}
}
