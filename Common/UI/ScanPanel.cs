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

		/// <summary>Scan of an enemy NPC, in the main Scan spot.</summary>
		public static void Draw(SpriteBatch sb, NPC npc, int level, int playerLevel, bool plus, float lifeNow = -1, int lifeMax = -1) =>
			DrawNPC(sb, npc, level, playerLevel, plus, null, lifeNow, lifeMax);

		/// <summary>A boss's bar, a third bigger, centred with its bottom edge at <paramref name="bottom"/>. Returns its height.</summary>
		public static float DrawBoss(SpriteBatch sb, NPC npc, int level, int playerLevel, bool plus, float bottom, float lifeNow, int lifeMax)
		{
			DrawNPC(sb, npc, level, playerLevel, plus, bottom, lifeNow, lifeMax);
			return lastHeight;
		}

		private static float lastHeight;

		private static void DrawNPC(SpriteBatch sb, NPC npc, int level, int playerLevel, bool plus, float? bossBottom, float lifeNow, int lifeMax)
		{
			float s = LevelingClientConfig.Instance.HudScale * 1.12f; // a touch larger than the raw HUD scale (Damar)
			if (bossBottom != null)
				s *= 1.35f;
			float shownLife = lifeNow >= 0 ? lifeNow : npc.life;
			var secrets = Main.LocalPlayer.GetModPlayer<Secrets.SecretPlayer>();
			// A voodoo doll's victim shows as what the doll really calls.
			int face = npc.type == Terraria.ID.NPCID.Guide && Main.LocalPlayer.killGuide ? Terraria.ID.NPCID.WallofFlesh
				: npc.type == Terraria.ID.NPCID.Clothier && Main.LocalPlayer.killClothier ? Terraria.ID.NPCID.SkeletronHead : npc.type;
			bool blush = secrets.Embarrassed(npc, shownLife, lifeMax > 0 ? lifeMax : npc.lifeMax);
			string shownName = face != npc.type ? Lang.GetNPCNameValue(face) : npc.GivenOrTypeName + (secrets.Masked(npc) ? " (the real one)" : "");
			void Portrait(Rectangle r, float sc)
			{
				Main.instance.LoadNPC(face);
				Texture2D tex = TextureAssets.Npc[face].Value;
				Rectangle frame = face == npc.type && npc.frame.Width > 0 ? npc.frame : tex.Frame(1, Math.Max(1, Main.npcFrameCount[face]));
				float pscale = Math.Min(40f * sc / Math.Max(frame.Width, frame.Height), 1.5f * sc);
				Color tint = npc.GetAlpha(Color.White);
				if (blush)
					tint = Color.Lerp(tint, new Color(255, 120, 150), 0.45f + 0.2f * MathF.Sin((float)Main.timeForVisualEffects * 0.08f));
				sb.Draw(tex, r.Center.ToVector2(), frame, tint, 0f, frame.Size() / 2f, pscale, SpriteEffects.None, 0f);
				if (blush)
					Utils.DrawBorderString(sb, "...", new Vector2(r.Right - 14f * sc, r.Y), Color.White, 0.8f * sc);
			}
			DrawCore(sb, s, null, shownName, Systems.DeathXP.ScanTag(npc), UIArt.Gold, lifeNow >= 0 ? lifeNow : npc.life, lifeMax > 0 ? lifeMax : npc.lifeMax, level, playerLevel,
				plus ? $"Defense {(int)(npc.defense * MobLevels.DefenseFor(npc, global::RPGLeveling.Common.NPCs.LevelGlobalNPC.LevelOf(npc)))}   Contact damage {npc.damage}" : null, Portrait, bossBottom == null,
				buffs: plus ? ShownBuffs(npc) : null, buffName: npc.GivenOrTypeName, buffMax: bossBottom == null ? 33 : 14, buffPerRow: bossBottom == null ? 11 : 14,
				centreBottom: bossBottom);
		}

		/// <summary>
		/// Scan of another player: a PvP enemy you hit (main spot, "Enemy" in red) or a party member you clicked
		/// (main spot, "Party" in their team colour). Shows the level they play at.
		/// </summary>
		public static void DrawPlayer(SpriteBatch sb, Player target, bool enemy, int playerLevel, bool plus, string tag = null)
		{
			float s = LevelingClientConfig.Instance.HudScale * 1.12f;
			DrawCore(sb, s, null, target.name, tag ?? (enemy ? "Enemy" : "Party"), enemy ? new Color(255, 70, 60) : Main.teamColor[target.team],
				target.statLife, target.statLifeMax2, target.GetModPlayer<LevelPlayer>().EffectiveLevel, playerLevel,
				plus ? $"Defense {target.statDefense}" : null, (r, sc) => PlayerHead(target, r, sc), true, playerBar: true,
				lifeFruit: target.GetModPlayer<LevelPlayer>().LifeFruit, buffs: plus && !enemy ? ShownBuffs(target) : null, buffName: target.name, buffMax: 44, buffPerRow: 11);
		}

		/// <summary>One smaller party entry on the left of the screen. Returns the portrait's box, for clicking.</summary>
		public static Rectangle DrawPartyMember(SpriteBatch sb, Player target, Vector2 anchor, int playerLevel, bool plus = false)
		{
			float s = LevelingClientConfig.Instance.HudScale * 0.9f; // Damar (18 Dec): a little bigger (was 0.8)
			return DrawCore(sb, s, anchor, target.name, "Party", Main.teamColor[target.team], target.statLife, target.statLifeMax2,
				target.GetModPlayer<LevelPlayer>().EffectiveLevel, playerLevel, null, (r, sc) => PlayerHead(target, r, sc), false, playerBar: true,
				lifeFruit: target.GetModPlayer<LevelPlayer>().LifeFruit, buffs: plus ? ShownBuffs(target) : null, buffName: target.name, buffMax: PartyBuffIcons, buffPerRow: PartyBuffIcons);
		}

		private static void PlayerHead(Player target, Rectangle r, float sc) =>
			Main.MapPlayerRenderer.DrawPlayerHead(Main.Camera, target, r.Center.ToVector2(), 1f, 1.1f * sc, Color.Transparent);

		/// <summary>Height of one party entry at the current HUD scale, for stacking them.</summary>
		/// <summary>
		/// Distance between party entries: one entry is 61 units tall at its scale (name above the bar down to the
		/// portrait's bottom), plus a small gap so they sit close without touching.
		/// </summary>
		public static float PartyEntryHeight => 61f * LevelingClientConfig.Instance.HudScale * 0.9f + 5f;

		/// <summary>With Scan+, each party entry also has a row of buff icons under its bar (Damar, 23 Dec).</summary>
		public static float PartyEntryHeightFor(bool plus) => (plus ? 61f + BuffRowHeight : 61f) * LevelingClientConfig.Instance.HudScale * 0.9f + 5f;

		public const int PartyBuffIcons = 8;
		private const float BuffIcon = 18f, BuffStep = 21f, BuffRowHeight = 32f;

		/// <summary>Buffs Scan+ shows for a party member: buffs first, then debuffs; pets, light pets and mounts left out.</summary>
		public static System.Collections.Generic.List<(int type, int time)> ShownBuffs(Player p)
		{
			var buffs = new System.Collections.Generic.List<(int, int)>();
			var debuffs = new System.Collections.Generic.List<(int, int)>();
			for (int i = 0; i < Player.MaxBuffs; i++)
			{
				int type = p.buffType[i];
				if (type <= 0 || p.buffTime[i] <= 0 || Main.vanityPet[type] || Main.lightPet[type] || Terraria.ID.BuffID.Sets.BasicMountData[type] != null)
					continue;
				(Main.debuff[type] ? debuffs : buffs).Add((type, p.buffTime[i]));
			}
			buffs.AddRange(debuffs);
			return buffs;
		}

		/// <summary>Buffs and debuffs on an enemy or boss (Damar, 23 Dec): buffs first, then debuffs.</summary>
		public static System.Collections.Generic.List<(int type, int time)> ShownBuffs(NPC npc)
		{
			var buffs = new System.Collections.Generic.List<(int, int)>();
			var debuffs = new System.Collections.Generic.List<(int, int)>();
			for (int i = 0; i < NPC.maxBuffs; i++)
			{
				int type = npc.buffType[i];
				if (type <= 0 || npc.buffTime[i] <= 0)
					continue;
				(Main.debuff[type] ? debuffs : buffs).Add((type, npc.buffTime[i]));
			}
			buffs.AddRange(debuffs);
			return buffs;
		}

		private static string BuffTime(int type, int ticks)
		{
			if (Main.buffNoTimeDisplay[type])
				return "";
			int sec = ticks / 60;
			return sec >= 600 ? $"{sec / 60}m" : $"{sec / 60}:{sec % 60:00}";
		}

		/// <summary>Draws the icon rows from pos (screen units) and shows the full list as a tooltip on hover.</summary>
		private static void DrawBuffRows(SpriteBatch sb, System.Collections.Generic.List<(int type, int time)> list, string name, Vector2 pos, float s, int max, int perRow)
		{
			if (list.Count == 0)
				return;
			int shown = Math.Min(list.Count, max);
			if (shown < list.Count && shown == perRow)
				shown = perRow; // one row, then "+N"
			var pixel = TextureAssets.MagicPixel.Value;
			float size = BuffIcon * s, step = BuffStep * s, rowH = BuffRowHeight * s;
			int rows = (shown + perRow - 1) / perRow;
			for (int i = 0; i < shown; i++)
			{
				var (type, time) = list[i];
				bool bad = Main.debuff[type];
				var box = new Rectangle((int)(pos.X + i % perRow * step), (int)(pos.Y + i / perRow * rowH), (int)size, (int)size);
				Color edge = bad ? new Color(224, 56, 62) : new Color(125, 143, 199);
				sb.Draw(pixel, new Rectangle(box.X - 1, box.Y - 1, box.Width + 2, box.Height + 2), edge);
				sb.Draw(pixel, box, bad ? new Color(58, 20, 22) : new Color(31, 42, 74));
				Texture2D icon = TextureAssets.Buff[type].Value;
				float sc = Math.Min(size / icon.Width, size / icon.Height);
				sb.Draw(icon, box.Center.ToVector2(), null, Color.White, 0f, icon.Size() / 2f, sc, SpriteEffects.None, 0f);
				string t = BuffTime(type, time);
				if (t.Length > 0)
				{
					float ts = 0.5f * s;
					var m = FontAssets.MouseText.Value.MeasureString(t) * ts;
					Utils.DrawBorderString(sb, t, new Vector2(box.Center.X - m.X / 2f, box.Bottom + 1), Color.White, ts);
				}
			}
			if (shown < list.Count)
				Utils.DrawBorderString(sb, "+" + (list.Count - shown), new Vector2(pos.X + Math.Min(shown, perRow) * step + 2, pos.Y + 3 * s), Color.White, 0.6f * s);

			var area = new Rectangle((int)pos.X, (int)pos.Y, (int)(Math.Min(shown, perRow) * step + 24 * s), (int)(rows * rowH));
			if (area.Contains(Main.MouseScreen.ToPoint()))
			{
				Main.LocalPlayer.mouseInterface = true;
				var text = new System.Text.StringBuilder($"{name}: {list.Count} buff{(list.Count == 1 ? "" : "s")}");
				foreach (var (type, time) in list)
				{
					string line = Lang.GetBuffName(type) + (Main.buffNoTimeDisplay[type] ? "" : "  " + BuffTime(type, time));
					text.Append('\n').Append(Main.debuff[type] ? $"[c/FF8A8A:{line}]" : line);
				}
				HoverBox.Set(text.ToString());
			}
		}

		/// <param name="fixedAnchor">Where to draw; null = the main Scan spot (beside the hotbar, or where the player dragged it).</param>
		private static Rectangle DrawCore(SpriteBatch sb, float s, Vector2? fixedAnchor, string name, string tag, Color tagColor,
			float lifeNow, int lifeMaxNow, int level, int playerLevel, string extraLine, Action<Rectangle, float> drawPortrait, bool movable,
			bool playerBar = false, int lifeFruit = 0, System.Collections.Generic.List<(int type, int time)> buffs = null, string buffName = null, int buffMax = 0, int buffPerRow = 1, float? centreBottom = null)
		{
			int buffRows = 0;
			if (buffs != null)
			{
				int n = Math.Min(buffs.Count, buffMax);
				buffRows = (n + buffPerRow - 1) / buffPerRow;
			}
			bool plus = extraLine != null;
			Texture2D left = Bar("Panel_Left"), mid = Bar("HP_Panel_Middle"), right = Bar("HP_Panel_Right"), fill = Bar("HP_Fill");

			// Life per bar segment follows the player's own bar (their max life over 20 segments), so a bar as long
			// as yours means about as much life as you have.
			float perSegment = Math.Max(20f, Main.LocalPlayer.statLifeMax2 / 20f);
			int bars = Math.Clamp((int)Math.Ceiling(lifeMaxNow / (perSegment * MaxSegments)), 1, MaxBars);
			float perBar = lifeMaxNow / (float)bars;
			int segments = Math.Clamp((int)Math.Ceiling(perBar / perSegment), MinSegments, MaxSegments);
			// Players: the bar looks like their own life bar in the game. One segment per 20 max life up to 20
			// segments (400 life), so less life is a shorter bar; each Life Fruit eaten turns one segment gold from
			// the left, like the game's golden hearts.
			int goldSegments = 0;
			if (playerBar)
			{
				bars = 1;
				perBar = lifeMaxNow;
				segments = Math.Clamp(Math.Min(lifeMaxNow, 400) / 20, 1, 20);
				// Damar (19 Dec): gold means Life Fruit only, one segment per fruit eaten. Life from stats past 400 stays red.
				goldSegments = Math.Clamp(lifeFruit, 0, segments);
			}

			float life = Math.Clamp(lifeNow, 0, lifeMaxNow);
			int remaining = Math.Max(1, (int)Math.Ceiling(life / perBar));                 // bars left, this one included
			float current = (life - (remaining - 1) * perBar) / perBar;                      // 0..1 of the bar on top
			static bool IsGold(int barsLeft) => barsLeft % 2 == 0;                           // the last bar (1) is red

			// Top of the screen, just right of the hotbar and the buff rows under it (out of the way of multiplayer chat).
			// With the inventory open it moves right, past the coin and ammo slots. Offsets in the client config nudge it.
			// The player can also unlock it with the small move icon and drag it anywhere (saved per character).
			var client = LevelingClientConfig.Instance;
			var place = Main.LocalPlayer.GetModPlayer<ScanPositionPlayer>();
			int portraitSize = (int)(58 * s);
			int nameRoom = (int)(26 * s); // the name and level sit above the bar, level with the portrait's top
			float panelW = portraitSize + 10 * s + (left.Width * 2 + segments * mid.Width) * s;
			float panelH = Math.Max(0, nameRoom - portraitSize / 2 + (int)(6 * s)) + portraitSize + (plus ? 26 * s : 8 * s) + buffRows * BuffRowHeight * s;
			if (centreBottom != null)
			{
				// Damar (26 Dec): the hearts hung below the space counted above and covered the "points to spend" line, so
				// a boss bar is measured to the bottom of what it really draws (all offsets are from the bar's top).
				float drawn = buffRows > 0 ? (plus ? 72 : 50) + buffRows * BuffRowHeight : plus ? 70 : bars > 1 ? 62 : 28;
				float barTop = Math.Max(0, nameRoom - portraitSize / 2 + (int)(6 * s)) + portraitSize / 2f - 6 * s;
				panelH = Math.Max(panelH, barTop + drawn * s);
			}
			lastHeight = panelH;
			if (centreBottom != null)
				fixedAnchor = new Vector2((Main.screenWidth - panelW) / 2f, centreBottom.Value - panelH);
			Vector2 anchor = fixedAnchor ?? (place.Custom ? new Vector2(place.X, place.Y)
				: new Vector2((Main.playerInventory ? 640 : 490) + client.ScanOffsetX, 14 + client.ScanOffsetY));
			float uiW = Main.screenWidth, uiH = Main.screenHeight; // already in UI units inside a UI-scaled layer
			anchor.X = MathHelper.Clamp(anchor.X, 0, Math.Max(0, uiW - panelW));
			anchor.Y = MathHelper.Clamp(anchor.Y, 0, Math.Max(0, uiH - panelH));
			var bounds = new Rectangle((int)anchor.X, (int)anchor.Y, (int)panelW, (int)panelH);
			int anchorX = (int)anchor.X, anchorY = (int)anchor.Y;
			var portrait = new Rectangle(anchorX, anchorY + Math.Max(0, nameRoom - portraitSize / 2 + (int)(6 * s)), portraitSize, portraitSize);
			if (movable)
				HandleMoving(sb, place, bounds, portrait, s);
			sb.Draw(UIArt.Tex("IconBubble"), portrait, Color.White);
			drawPortrait(portrait, s);

			// The bar starts a little away from the portrait (they don't touch).
			var barPos = new Vector2(portrait.Right + 10 * s, portrait.Center.Y - 6 * s);
			Vector2 P(float x, float y) => barPos + new Vector2(x, y) * s;
			float frameWidth = left.Width * 2 + segments * mid.Width;

			// Name and level just above the bar.
			var font = FontAssets.MouseText.Value;
			Utils.DrawBorderString(sb, name, P(4, -24), UIArt.Gold, 0.8f * s);
			// Far above you (config, default 20 levels): the level is hidden as a red "???". An enemy whose level hasn't
			// arrived from the server yet shows a grey "Lv ?" instead.
			string lv;
			Color lvColor;
			int hideGap = LevelingClientConfig.Instance.ScanHiddenLevelGap;
			if (level <= 0)
			{
				lv = "Lv ?";
				lvColor = new Color(150, 150, 150);
			}
			else if (hideGap > 0 && level - playerLevel >= hideGap)
			{
				lv = "Lv ???";
				lvColor = new Color(255, 40, 40);
			}
			else
			{
				lv = $"Lv {level}";
				lvColor = LevelColor(level - playerLevel);
			}
			float lvX = 10 + font.MeasureString(name).X * 0.8f;
			Utils.DrawBorderString(sb, lv, P(lvX, -24), lvColor, 0.8f * s);
			if (tag != null)
				Utils.DrawBorderString(sb, tag, P(lvX + font.MeasureString(lv).X * 0.8f + 8, -24), tagColor, 0.8f * s);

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
			if (playerBar)
			{
				DrawFill(sb, fill, P(6, 6), fullW, current, false, s);
				float goldPart = Math.Min(current, goldSegments / (float)segments);
				if (goldPart > 0f)
					DrawFill(sb, fill, P(6, 6), fullW, goldPart, true, s);
			}
			else
				DrawFill(sb, fill, P(6, 6), fullW, current, IsGold(remaining), s);

			// Hearts under the bar, one per bar, nearest the portrait first, drawn like the game's Fancy life display
			// (Damar, 18 Dec: the middle row of the life styles): gold-bordered panels with the heart inside. The heart of
			// the bar that is draining shrinks and pulses like the game's; lost bars stay as small dim hearts.
			// Placed exactly like the game's FancyClassic set (Damar, 19 Dec: the hearts sat off-centre in their frames):
			// frame pieces follow each other by their own widths, and hearts are centred at start + (15, 15), each one
			// (fill width + 2) further on. They are not placed per frame piece: the left piece is wider than the middle
			// ones, so a heart at "piece + 15" drifts off its frame. HeartGap px are added to both, so they stay locked.
			float heartsEnd = 0f;
			if (bars > 1)
			{
				const string Fancy = "Images\\UI\\PlayerResourceSets\\FancyClassic\\";
				Texture2D T(string n) => Main.Assets.Request<Texture2D>(Fancy + n, ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
				Texture2D hLeft = T("Heart_Left"), hMid = T("Heart_Middle"), hRightFancy = T("Heart_Right_Fancy"), hFill = T("Heart_Fill");
				const int HeartGap = 0; // Damar (19 Dec): exactly the game's Fancy hearts, no extra spacing
				float startX = left.Width + 8, x = startX, y = 26;
				for (int i = 0; i < bars; i++)
				{
					bool first = i == 0, last = i == bars - 1;
					// The frame piece behind this heart; the final one carries the game's gold flourish.
					Texture2D panelTex = last ? hRightFancy : first ? hLeft : hMid;
					Vector2 off = last ? new Vector2(-8f, -4f) : Vector2.Zero;
					if (first && last)
					{
						panelTex = T("Heart_Single_Fancy");
						off = new Vector2(-4f, -4f);
					}
					sb.Draw(panelTex, P(x + off.X, y + off.Y), null, Color.White, 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
					// Stretch the frame across the extra gap with a slice of the middle piece.
					if (!last && HeartGap > 0)
					{
						int pw = first ? hLeft.Width : hMid.Width;
						sb.Draw(hMid, P(x + pw, y), new Rectangle(0, 0, HeartGap, hMid.Height), Color.White, 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
					}

					int barNumber = i + 1;                       // 1 = the last bar
					float hs = s;
					Color col = Color.White;
					// Lost bars show the frame's own empty heart, like the game's life display, with no fill on top.
					// The draining one shrinks with what's left of its bar, as the game's hearts do, and pulses.
					if (barNumber == remaining)
						hs *= Math.Max(current, 0.15f) + (Main.cursorScale - 1f);
					if (barNumber <= remaining)
						sb.Draw(hFill, P(startX + 15 + i * (hFill.Width + 2 + HeartGap), y + 15), null, col, 0f, hFill.Size() / 2f, hs, SpriteEffects.None, 0f);

					heartsEnd = x + panelTex.Width + off.X;
					x += (first ? hLeft.Width : hMid.Width) + HeartGap;
				}
			}

			// Exact numbers to the right of the hearts (or under the bar), small. A boss bar leaves them out and shows them
			// when hovered instead (Damar, 26 Dec).
			string numbers = $"{(int)lifeNow:N0} / {lifeMaxNow:N0}";
			if (centreBottom == null)
				Utils.DrawBorderString(sb, numbers, P(bars > 1 ? heartsEnd + 6 : 6, 32), UIArt.Muted, 0.66f * s);
			else if (bounds.Contains(Main.MouseScreen.ToPoint()))
				HoverBox.Set($"{name}\n{numbers} life ({life / lifeMaxNow:P0})");
			if (plus)
				Utils.DrawBorderString(sb, extraLine, P(6, 52), new Color(160, 210, 255), 0.66f * s);
			if (buffs != null)
				DrawBuffRows(sb, buffs, buffName, P(6, plus ? 72 : 50), s, buffMax, buffPerRow);
			return portrait;
		}

		private static bool dragging;
		private static Vector2 grab;

		/// <summary>
		/// The small move icon in the panel's top-right corner: click to unlock or lock dragging, right-click to put the
		/// panel back beside the hotbar. While unlocked, hold the left mouse button on the panel to drag it.
		/// </summary>
		private static void HandleMoving(SpriteBatch sb, ScanPositionPlayer place, Rectangle bounds, Rectangle portrait, float s)
		{
			Vector2 mouse = Main.MouseScreen;
			int iconSize = (int)Math.Max(10, 12 * s);
			var icon = new Rectangle(portrait.X - iconSize / 4, portrait.Y - iconSize / 4, iconSize, iconSize); // top-left of the portrait (Damar)
			bool overPanel = bounds.Contains(mouse.ToPoint()) || dragging;
			bool overIcon = icon.Contains(mouse.ToPoint());

			if (overPanel)
				Main.LocalPlayer.mouseInterface = true;

			if (overIcon)
			{
				HoverBox.Set(place.Unlocked ? "Scan panel unlocked: drag it anywhere. Click to lock. Right-click: reset position"
					: "Click to move the Scan panel. Right-click: reset position");
				if (Main.mouseLeft && Main.mouseLeftRelease)
				{
					place.Unlocked = !place.Unlocked;
					Main.mouseLeftRelease = false;
					Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.MenuTick);
				}
				if (Main.mouseRight && Main.mouseRightRelease)
				{
					place.Custom = false;
					place.Unlocked = false;
					Main.mouseRightRelease = false;
					Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.MenuTick);
				}
			}
			else if (place.Unlocked && overPanel && !dragging && Main.mouseLeft && Main.mouseLeftRelease)
			{
				dragging = true;
				grab = mouse - bounds.Location.ToVector2();
				Main.mouseLeftRelease = false;
			}

			if (dragging)
			{
				if (Main.mouseLeft && place.Unlocked)
				{
					place.Custom = true;
					place.X = mouse.X - grab.X;
					place.Y = mouse.Y - grab.Y;
				}
				else
					dragging = false;
			}

			// Discreet: only shown while hovering the panel or while unlocked. A four-way move arrow, gold when unlocked.
			if (!overPanel && !place.Unlocked)
				return;
			Texture2D px = TextureAssets.MagicPixel.Value;
			Color col = place.Unlocked ? UIArt.Gold : (overIcon ? Color.White : Color.White * 0.45f);
			if (place.Unlocked)
			{
				sb.Draw(px, bounds, null, UIArt.Gold * 0.08f);
			}
			Point c = icon.Center;
			int r = iconSize / 2 - 1;
			sb.Draw(px, new Rectangle(c.X - r, c.Y, r * 2 + 1, 1), col);
			sb.Draw(px, new Rectangle(c.X, c.Y - r, 1, r * 2 + 1), col);
			// little arrow heads
			sb.Draw(px, new Rectangle(c.X - r + 1, c.Y - 1, 1, 3), col);
			sb.Draw(px, new Rectangle(c.X + r - 1, c.Y - 1, 1, 3), col);
			sb.Draw(px, new Rectangle(c.X - 1, c.Y - r + 1, 3, 1), col);
			sb.Draw(px, new Rectangle(c.X - 1, c.Y + r - 1, 3, 1), col);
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
			// Gold is the game's own Life Fruit fill (HP_Fill_Honey), segment by segment with its dividing lines.
			Texture2D honey = Bar("HP_Fill_Honey");
			for (int x = 0; x < w; x += honey.Width)
			{
				int pw = Math.Min(honey.Width, w - x);
				sb.Draw(honey, pos + new Vector2(x * s, 0), new Rectangle(0, 0, pw, honey.Height), Color.White, 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
			}
		}

		private static Color LevelColor(int gap) =>
			gap >= 10 ? new Color(255, 70, 60) : gap >= 4 ? new Color(255, 165, 60) : gap >= -4 ? UIArt.Gold : new Color(160, 160, 160);
	}
}
