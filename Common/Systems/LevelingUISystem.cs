using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Configs;
using RPGLeveling.Common.Players;
using RPGLeveling.Common.UI;
using RPGLeveling.Content.Imbues;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace RPGLeveling.Common.Systems
{
	public class LevelingUISystem : ModSystem
	{
		public static ModKeybind OpenMenuKey { get; private set; }
		public static ModKeybind CycleLoadoutKey { get; private set; }

		public static string KeyName => OpenMenuKey?.GetAssignedKeys().FirstOrDefault() ?? "K";

		private UserInterface menuInterface, imbueInterface;
		internal LevelingMenu Menu;
		internal ImbueMenu Imbue;
		private Point imbueTile;
		private GameTime lastGameTime;
		private bool hideMouse;
		private int savedMouseX, savedMouseY, savedOrigX, savedOrigY;
		private bool savedLeft, savedLeftRelease, savedRight, savedRightRelease;
		private static readonly System.Reflection.FieldInfo OrigMouseX =
			typeof(Terraria.GameInput.PlayerInput).GetField("_originalMouseX", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
		private static readonly System.Reflection.FieldInfo OrigMouseY =
			typeof(Terraria.GameInput.PlayerInput).GetField("_originalMouseY", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

		public bool MenuOpen => menuInterface?.CurrentState != null;
		public bool ImbueOpen => imbueInterface?.CurrentState != null;

		public override void Load()
		{
			OpenMenuKey = KeybindLoader.RegisterKeybind(Mod, "OpenCharacterPanel", "K"); // renamed (20 Dec) so saved profiles that left it unbound pick up K
			CycleLoadoutKey = KeybindLoader.RegisterKeybind(Mod, "CycleAbilityLoadout", "L");
			if (!Main.dedServ)
			{
				imbueInterface = new UserInterface();
				Imbue = new ImbueMenu();
				Imbue.Activate();
			}
		}

		// Built last, so it shows what add-ons brought in.
		public override void PostSetupRecipes()
		{
			if (Main.dedServ)
				return;
			menuInterface = new UserInterface();
			Menu = new LevelingMenu();
			Menu.Activate();
		}

		public override void Unload()
		{
			OpenMenuKey = null;
			menuInterface = null;
			Menu = null;
			imbueInterface = null;
			Imbue = null;
			UIArt.ClearCache();
		}

		public override void AddRecipeGroups() => ImbueRecipes.AddRecipeGroups();

		public void ToggleMenu()
		{
			if (MenuOpen)
				CloseMenu();
			else
			{
				Main.playerInventory = true; // so gems can be picked up onto the cursor
				menuInterface.SetState(Menu);
				SoundEngine.PlaySound(SoundID.MenuOpen);
			}
		}

		public void CloseMenu()
		{
			if (!MenuOpen)
				return;
			menuInterface.SetState(null);
			Players.OverviewSnapshot.Current = null; // a party member's snapshot is only shown until the menu closes
			SoundEngine.PlaySound(SoundID.MenuClose);
		}

		public void OpenImbue(int i, int j)
		{
			if (Main.dedServ)
				return;
			imbueTile = new Point(i, j);
			Main.playerInventory = true;
			Main.npcChatText = "";
			if (!ImbueOpen)
			{
				imbueInterface.SetState(Imbue);
				SoundEngine.PlaySound(SoundID.MenuOpen);
			}
		}

		public void CloseImbue()
		{
			if (!ImbueOpen)
				return;
			Imbue.ReturnGear();
			imbueInterface.SetState(null);
			SoundEngine.PlaySound(SoundID.MenuClose);
		}

		public override void PreSaveAndQuit()
		{
			CloseMenu();
			CloseImbue();
		}

		public override void UpdateUI(GameTime gameTime)
		{
			lastGameTime = gameTime;
			if (MenuOpen && !Main.playerInventory)
				CloseMenu(); // closing the inventory closes the menu too
			if (MenuOpen)
				menuInterface.Update(gameTime);

			if (ImbueOpen)
			{
				// Close like a crafting station: inventory shut, or walked out of reach of the workshop.
				Player p = Main.LocalPlayer;
				Vector2 tile = new Vector2(imbueTile.X * 16 + 8, imbueTile.Y * 16 + 8);
				bool far = System.Math.Abs(p.Center.X - tile.X) > (Player.tileRangeX + 2) * 16 ||
					System.Math.Abs(p.Center.Y - tile.Y) > (Player.tileRangeY + 2) * 16;
				if (!Main.playerInventory || far || Main.tile[imbueTile.X, imbueTile.Y].TileType != TileID.TinkerersWorkbench)
					CloseImbue();
				else
					imbueInterface.Update(gameTime);
			}

			// While the cursor is over one of our windows, the game's own UI behind it must not react to clicks.
			hideMouse = (MenuOpen && Menu != null && (Menu.Hovering || Menu.HoveringAt(menuInterface.MousePosition)))
				|| (ImbueOpen && Imbue != null && (Imbue.Hovering || Imbue.HoveringAt(imbueInterface.MousePosition)));
			if (hideMouse)
				Main.LocalPlayer.mouseInterface = true;
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			// Vanilla UI handles clicks while it draws, so move the cursor off-screen for the layers under our window
			// and put it back just before our window draws.
			layers.Insert(0, new LegacyGameInterfaceLayer("RPGLeveling: Block Clicks", () =>
			{
				UI.HoverBox.Clear();
				if (hideMouse)
				{
					// Park the cursor off-screen (including the unscaled copy the game restores
					// between layers) and swallow clicks, so nothing behind the panel reacts.
					savedMouseX = Main.mouseX;
					savedMouseY = Main.mouseY;
					savedOrigX = (int)(OrigMouseX?.GetValue(null) ?? 0);
					savedOrigY = (int)(OrigMouseY?.GetValue(null) ?? 0);
					savedLeft = Main.mouseLeft; savedLeftRelease = Main.mouseLeftRelease;
					savedRight = Main.mouseRight; savedRightRelease = Main.mouseRightRelease;
					Main.mouseX = Main.mouseY = -1000;
					OrigMouseX?.SetValue(null, -1000);
					OrigMouseY?.SetValue(null, -1000);
					Main.mouseLeft = Main.mouseLeftRelease = Main.mouseRight = Main.mouseRightRelease = false;
					Main.LocalPlayer.mouseInterface = true;
				}
				return true;
			}, InterfaceScaleType.None));

			int resourceBars = layers.FindIndex(l => l.Name == "Vanilla: Resource Bars");
			if (resourceBars >= 0)
			{
				layers.Insert(resourceBars + 1, new LegacyGameInterfaceLayer("RPGLeveling: XP Bar", () =>
				{
					DrawXPBar();
					DrawScan();
					UI.QuestTracker.Draw(Main.spriteBatch);
					return true;
				}, InterfaceScaleType.UI));
			}

			int mouseText = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
			if (mouseText >= 0)
			{
				layers.Insert(mouseText, new LegacyGameInterfaceLayer("RPGLeveling: Menu", () =>
				{
					if (hideMouse)
					{
						OrigMouseX?.SetValue(null, savedOrigX);
						OrigMouseY?.SetValue(null, savedOrigY);
						Main.mouseX = savedMouseX;
						Main.mouseY = savedMouseY;
						Terraria.GameInput.PlayerInput.SetZoom_UI(); // this layer is UI-scaled
						Main.mouseLeft = savedLeft; Main.mouseLeftRelease = savedLeftRelease;
						Main.mouseRight = savedRight; Main.mouseRightRelease = savedRightRelease;
					}
					if (MenuOpen && lastGameTime != null)
						menuInterface.Draw(Main.spriteBatch, lastGameTime);
					if (ImbueOpen && lastGameTime != null)
						imbueInterface.Draw(Main.spriteBatch, lastGameTime);
					return true;
				}, InterfaceScaleType.UI));
			}

			// Above every window, just under the cursor.
			int cursor = layers.FindIndex(l => l.Name == "Vanilla: Cursor");
			layers.Insert(cursor >= 0 ? cursor : layers.Count, new LegacyGameInterfaceLayer("RPGLeveling: Hover Box", () =>
			{
				UI.HoverBox.Draw(Main.spriteBatch);
				return true;
			}, InterfaceScaleType.UI));
		}

		/// <summary>Scan ability: portrait, name, level and life bar of the enemy being fought, in the bottom-left corner.</summary>
		private static void DrawScan()
		{
			if (Main.gameMenu || Main.LocalPlayer.dead)
				return;
			var ap = Main.LocalPlayer.GetModPlayer<Abilities.AbilityPlayer>();
			if (!ap.Has(Abilities.AbilityId.Scan))
				return;
			bool plus = ap.Has(Abilities.AbilityId.ScanPlus);
			int myLevel = Main.LocalPlayer.GetModPlayer<LevelPlayer>().EffectiveLevel;
			bool bossUp = DrawBossScan(ap, myLevel, plus);
			DrawPartyScan(myLevel, plus);
			if (Main.LocalPlayer.GetModPlayer<Secrets.SecretPlayer>().SelfScan)
			{
				UI.ScanPanel.DrawPlayer(Main.spriteBatch, Main.LocalPlayer, true, myLevel, plus, "Enemy?");
				return;
			}
			if (ap.ScanPlayer >= 0)
			{
				Player other = Main.player[ap.ScanPlayer];
				if (other.active && !other.dead)
					UI.ScanPanel.DrawPlayer(Main.spriteBatch, other, ap.ScanPlayerEnemy, myLevel, plus);
				return;
			}
			// Damar (25 Dec): while a boss bar is up, plain Scan shows only the boss; Scan+ keeps showing other enemies.
			if (ap.ScanTarget < 0 || bossUp && !plus)
				return;
			NPC npc = Main.npc[ap.ScanTarget];
			if (!npc.active || npc.lifeMax <= 1)
				return;
			int level = npc.TryGetGlobalNPC(out NPCs.LevelGlobalNPC g) ? g.Level : 0;
			GroupLife(ref npc, out float life, out int lifeMax);
			level = npc.TryGetGlobalNPC(out NPCs.LevelGlobalNPC g2) ? g2.Level : level;
			UI.ScanPanel.Draw(Main.spriteBatch, npc, level, myLevel, plus, life, lifeMax);
		}

		/// <summary>
		/// Scan of bosses (Damar, 25 Dec): a bigger bar at the bottom middle, where the game's own boss bar would be. It
		/// stays for as long as the boss lives and is in range (the game's own 5,000 pixels) or being fought. At most 3 at
		/// once, stacked upward, the one being fought at the bottom.
		/// </summary>
		private static bool DrawBossScan(Abilities.AbilityPlayer ap, int myLevel, bool plus)
		{
			bossBars.Clear();
			Vector2 me = Main.LocalPlayer.Center;
			int fought = ap.ScanBoss >= 0 && Main.npc[ap.ScanBoss].active ? BossKey(Main.npc[ap.ScanBoss]) : int.MinValue;
			foreach (NPC n in Main.ActiveNPCs)
			{
				if (!HasBossBar(n) || n.lifeMax <= 1)
					continue;
				int key = BossKey(n);
				float d = n.Distance(me);
				if (d > 5000f && key != fought)
					continue;
				int at = bossBars.FindIndex(b => b.key == key);
				if (at < 0)
					bossBars.Add((n, key, key == fought ? -1f : d));
				else if (d < bossBars[at].distance)
					bossBars[at] = (n, key, d);
			}
			if (bossBars.Count == 0)
				return false;
			bossBars.Sort((a, b) => a.distance.CompareTo(b.distance));
			float bottom = Math.Min(Main.screenHeight - 24, XPBarTop() - 4);
			for (int i = 0; i < Math.Min(3, bossBars.Count); i++)
			{
				NPC npc = bossBars[i].npc;
				GroupLife(ref npc, out float life, out int lifeMax);
				int level = npc.TryGetGlobalNPC(out NPCs.LevelGlobalNPC g) ? g.Level : 0;
				bottom -= UI.ScanPanel.DrawBoss(Main.spriteBatch, npc, level, myLevel, plus, bottom, life, lifeMax) + 6f;
			}
			return true;
		}

		private static readonly List<(NPC npc, int key, float distance)> bossBars = new();

		/// <summary>Bosses, their parts, and the event bosses and pillars that have a boss icon on the map.</summary>
		public static bool HasBossBar(NPC npc)
		{
			if (npc.realLife >= 0 && npc.realLife < Main.maxNPCs && Main.npc[npc.realLife].active)
				npc = Main.npc[npc.realLife];
			return !npc.friendly && (npc.boss || GroupOf(npc.type) >= 0 || npc.GetBossHeadTextureIndex() >= 0);
		}

		private static int GroupOf(int type)
		{
			for (int i = 0; i < BossGroups.Length; i++)
				if (Array.IndexOf(BossGroups[i], type) >= 0)
					return i;
			return -1;
		}

		/// <summary>The same number for every part of one boss: its group, or the NPC that holds its life.</summary>
		private static int BossKey(NPC npc)
		{
			int group = GroupOf(npc.type);
			return group >= 0 ? -1 - group : npc.realLife >= 0 ? npc.realLife : npc.whoAmI;
		}

		/// <summary>Bosses made of several NPCs. The first type of each group is the one shown (portrait, name, level).</summary>
		private static readonly int[][] BossGroups =
		{
			new int[] { NPCID.EaterofWorldsHead, NPCID.EaterofWorldsBody, NPCID.EaterofWorldsTail },
			new int[] { NPCID.BrainofCthulhu, NPCID.Creeper },
			new int[] { NPCID.SkeletronHead, NPCID.SkeletronHand },
			new int[] { NPCID.Retinazer, NPCID.Spazmatism },
			new int[] { NPCID.SkeletronPrime, NPCID.PrimeCannon, NPCID.PrimeSaw, NPCID.PrimeVice, NPCID.PrimeLaser },
			new int[] { NPCID.Golem, NPCID.GolemHead, NPCID.GolemHeadFree, NPCID.GolemFistLeft, NPCID.GolemFistRight },
			new int[] { NPCID.MoonLordCore, NPCID.MoonLordHead, NPCID.MoonLordHand },
			new int[] { NPCID.MartianSaucerCore, NPCID.MartianSaucerTurret, NPCID.MartianSaucerCannon },
		};
		private static readonly int[] groupPeakMax = new int[BossGroups.Length];

		/// <summary>
		/// Damar (22 Dec): split bosses showed one part's life. Segments that share life (realLife: the Destroyer,
		/// most modded worms) use their head. Bosses made of separate NPCs (Eater of Worlds, Brain of Cthulhu and its
		/// Creepers, Skeletron and hands, the Twins, Prime and arms, Golem, Moon Lord, Martian Saucer) show one bar:
		/// every living part added up, out of the most the group has had this fight, so it empties as parts die.
		/// </summary>
		private static void GroupLife(ref NPC npc, out float life, out int lifeMax)
		{
			life = -1;
			lifeMax = -1;
			if (npc.realLife >= 0 && npc.realLife < Main.maxNPCs && Main.npc[npc.realLife].active)
			{
				npc = Main.npc[npc.realLife];
				return;
			}
			int type = npc.type;
			int gi = Array.FindIndex(BossGroups, grp => Array.IndexOf(grp, type) >= 0);
			if (gi < 0)
				return;
			int[] group = BossGroups[gi];
			long sum = 0, sumMax = 0;
			NPC main = null;
			foreach (NPC n in Main.ActiveNPCs)
			{
				if (Array.IndexOf(group, n.type) < 0 || n.realLife >= 0 && n.realLife != n.whoAmI)
					continue;
				if (n.dontTakeDamage && n.life <= 1)
					continue;
				sum += Math.Max(0, n.life);
				sumMax += n.lifeMax;
				if (n.type == group[0] && main == null)
					main = n;
			}
			groupPeakMax[gi] = (int)Math.Min(int.MaxValue, Math.Max(groupPeakMax[gi], sumMax));
			if (main != null)
				npc = main;
			life = sum;
			lifeMax = Math.Max(1, groupPeakMax[gi]);
		}

		public override void PostUpdateNPCs()
		{
			for (int gi = 0; gi < BossGroups.Length; gi++)
				if (groupPeakMax[gi] > 0 && !BossGroups[gi].Any(t => NPC.AnyNPCs(t)))
					groupPeakMax[gi] = 0;
		}

		/// <summary>
		/// Party Scan (multiplayer, client config): the 3 closest party members that would be on screen at the widest
		/// zoom, as small panels on the left. It sits under the buff rows, and moves below the inventory while that is
		/// open. Clicking a portrait asks for a snapshot of that player's Overview tab.
		/// </summary>
		private static void DrawPartyScan(int myLevel, bool plus)
		{
			Player me = Main.LocalPlayer;
			if (Main.netMode != NetmodeID.MultiplayerClient || me.team == 0 || !LevelingClientConfig.Instance.ShowPartyScan)
				return;
			// At the widest zoom (1x) the screen shows its real pixel size in world pixels around the player. (In this
			// UI-scaled layer Main.screenWidth/Height are in UI units, so scale them back.)
			float halfW = Main.screenWidth * Main.UIScale / 2f, halfH = Main.screenHeight * Main.UIScale / 2f;
			var party = new List<Player>();
			foreach (Player p in Main.ActivePlayers)
			{
				if (p.whoAmI == me.whoAmI || p.dead || p.team != me.team)
					continue;
				Vector2 d = p.Center - me.Center;
				if (Math.Abs(d.X) <= halfW && Math.Abs(d.Y) <= halfH)
					party.Add(p);
			}
			party.Sort((a, b) => a.DistanceSQ(me.Center).CompareTo(b.DistanceSQ(me.Center)));
			int count = Math.Min(party.Count, 3);
			float step = UI.ScanPanel.PartyEntryHeightFor(plus);
			float x = 20f, y = 190f; // under the hotbar and two rows of buffs
			if (Main.playerInventory)
			{
				// Below the inventory, and clear of the crafting list on the left (the game centres it at 450 plus
				// half of the screen height past 600). If the gap between them is too small, move right of the
				// crafting column instead.
				y = 268f;
				float craftTop = 450f + (Main.screenHeight - 600) / 2 - 104f;
				if (y + count * step > craftTop)
					x = 210f;
			}
			for (int i = 0; i < count; i++)
			{
				Player p = party[i];
				Rectangle portrait = UI.ScanPanel.DrawPartyMember(Main.spriteBatch, p, new Vector2(x, y), myLevel, plus);
				if (portrait.Contains(Main.MouseScreen.ToPoint()))
				{
					me.mouseInterface = true;
					UI.HoverBox.Set($"Click: see {p.name}'s character panel (a snapshot)");
					if (Main.mouseLeft && Main.mouseLeftRelease)
					{
						Main.mouseLeftRelease = false;
						Players.OverviewSnapshot.Request(p.whoAmI);
						SoundEngine.PlaySound(SoundID.MenuTick);
					}
				}
				y += step;
			}
		}

		/// <summary>Scan is the only place enemy levels show: the name is coloured by how far above or below you the enemy is.</summary>
		private static Color ScanNameColor(int gap) =>
			gap >= 10 ? new Color(255, 70, 60) : gap >= 4 ? new Color(255, 165, 60) : gap >= -4 ? UI.UIArt.Gold : new Color(160, 160, 160);

		private const string BarFolder = "Images\\UI\\PlayerResourceSets\\HorizontalBars\\";
		private const int BarSegments = 10;

		/// <summary>Draws a health bar with the game's own "Bars" life textures (the player's horizontal HP bar), scaled to fit maxWidth.</summary>
		private static float VanillaLifeBarWidth()
		{
			Texture2D left = Main.Assets.Request<Texture2D>(BarFolder + "Panel_Left", ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
			Texture2D mid = Main.Assets.Request<Texture2D>(BarFolder + "HP_Panel_Middle", ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
			Texture2D right = Main.Assets.Request<Texture2D>(BarFolder + "HP_Panel_Right", ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
			return left.Width + BarSegments * mid.Width + right.Width - 16;
		}

		private static void DrawVanillaLifeBar(SpriteBatch sb, Vector2 pos, float maxWidth, float life)
		{
			Texture2D left = Main.Assets.Request<Texture2D>(BarFolder + "Panel_Left", ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
			Texture2D mid = Main.Assets.Request<Texture2D>(BarFolder + "HP_Panel_Middle", ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
			Texture2D right = Main.Assets.Request<Texture2D>(BarFolder + "HP_Panel_Right", ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
			Texture2D fill = Main.Assets.Request<Texture2D>(BarFolder + "HP_Fill", ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;

			float natural = left.Width + BarSegments * mid.Width + right.Width - 16;
			float scale = Math.Min(1f, maxWidth / natural);
			Vector2 P(float x, float y) => pos + new Vector2(x, y) * scale;

			sb.Draw(left, P(0, 0), null, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
			for (int i = 0; i < BarSegments; i++)
				sb.Draw(mid, P(left.Width + i * mid.Width, 0), null, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);

			// Fill segments start 6px in from the frame's corner, like the vanilla bar; empties from the right.
			float filled = life * BarSegments;
			for (int i = 0; i < BarSegments; i++)
			{
				float part = MathHelper.Clamp(filled - i, 0f, 1f);
				int w = (int)(fill.Width * part);
				if (w <= 0)
					break;
				sb.Draw(fill, P(6 + i * fill.Width, 6), new Rectangle(0, 0, w, fill.Height), Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
			}

			sb.Draw(right, P(left.Width + BarSegments * mid.Width - 16, -10), null, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
		}

		/// <summary>Thin yellow XP bar centred along the bottom of the screen. Hover it for the exact numbers.</summary>
		private static float xpBarAlpha = 0.45f;

		/// <summary>Top of the XP bar area, its label above it included, so other HUD (Scan) can stay clear of it. Screen height if hidden.</summary>
		public static int XPBarTop()
		{
			var client = LevelingClientConfig.Instance;
			if (!client.ShowXPBar)
				return Main.screenHeight;
			int height = Math.Max(2, (int)Math.Round(4 * client.HudScale));
			return Main.screenHeight - client.XPBarOffsetFromBottom - height - 24; // room for the text above it
		}

		private static void DrawXPBar()
		{
			var client = LevelingClientConfig.Instance;
			if (!client.ShowXPBar || Main.gameMenu || Main.LocalPlayer.ghost)
				return;

			LevelPlayer lp = Main.LocalPlayer.GetModPlayer<LevelPlayer>();
			SpriteBatch sb = Main.spriteBatch;
			Texture2D px = TextureAssets.MagicPixel.Value;
			float hud = client.HudScale;
			int width = Math.Min((int)(900 * hud), (int)(Main.screenWidth * 0.6f)); // longer bar (Damar)
			int height = Math.Max(2, (int)Math.Round(4 * hud));
			int y = Main.screenHeight - client.XPBarOffsetFromBottom - height;
			var bar = new Rectangle(Main.screenWidth / 2 - width / 2, y, width, height);

			float progress = MathHelper.Clamp(lp.AtMaxLevel ? lp.ResonanceXP / (float)Math.Max(1, lp.ResonanceXPNeeded) : lp.XP / (float)Math.Max(1, lp.XPNeeded), 0f, 1f);
			Color fill = lp.AtMaxLevel ? new Color(150, 205, 255) : new Color(255, 214, 64);

			// See-through until the cursor is over it, then it fades back to fully solid.
			var hover = new Rectangle(bar.X - 40, bar.Y - 10, bar.Width + 48, bar.Height + 20);
			bool hovered = hover.Contains(Main.MouseScreen.ToPoint());
			xpBarAlpha = MathHelper.Lerp(xpBarAlpha, hovered ? 1f : 0.45f, 0.2f);
			float a = xpBarAlpha;

			sb.Draw(px, new Rectangle(bar.X - 1, bar.Y - 1, bar.Width + 2, bar.Height + 2), Color.Black * 0.85f * a);
			sb.Draw(px, bar, new Color(40, 32, 18) * 0.85f * a);
			int fw = (int)(bar.Width * progress);
			if (fw > 0)
			{
				int fx = Main.LocalPlayer.GetModPlayer<Secrets.SecretPlayer>().BackwardsBar ? bar.Right - fw : bar.X;
				sb.Draw(px, new Rectangle(fx, bar.Y, fw, bar.Height), fill * a);
				sb.Draw(px, new Rectangle(fx, bar.Y, fw, 1), Color.Lerp(fill, Color.White, 0.45f) * a); // highlight
			}

			string lv = lp.Synced ? $"Lv {lp.EffectiveLevel}" : lp.AtMaxLevel ? $"Lv {lp.Level}+" : $"Lv {lp.Level}";
			Vector2 lvSize = FontAssets.MouseText.Value.MeasureString(lv) * 0.75f;
			Color lvColor = lp.Synced ? new Color(120, 200, 255) : fill;
			Utils.DrawBorderString(sb, lv, new Vector2(bar.X - 8 - lvSize.X, bar.Center.Y - lvSize.Y / 2f + 2), lvColor * a, 0.75f);

			// Level sync icon (Damar): a Shackle to the right of the bar while this character is held to the world cap.
			bool syncHover = false;
			if (lp.Synced)
			{
				Main.instance.LoadItem(ItemID.Shackle);
				Texture2D icon = TextureAssets.Item[ItemID.Shackle].Value;
				float s = 18f * hud / Math.Max(icon.Width, icon.Height);
				var pos = new Vector2(bar.Right + 8, bar.Center.Y - icon.Height * s / 2f);
				sb.Draw(icon, pos, null, Color.White * Math.Max(a, 0.8f), 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
				syncHover = new Rectangle((int)pos.X - 2, (int)pos.Y - 2, (int)(icon.Width * s) + 4, (int)(icon.Height * s) + 4).Contains(Main.MouseScreen.ToPoint());
			}

			string note = lp.Level >= lp.CurrentLevelCap && !lp.AtMaxLevel ? $"Level cap: beat {Progression.NextBoss(Progression.CurrentTier)}" : "";
			int spend = lp.UnspentPoints + lp.UnspentResonance;
			if (spend > lastSpend || lp != lastSpendPlayer)
				spendTextUntil = Main.gameTimeCache.TotalGameTime.TotalSeconds + 5;
			lastSpend = spend;
			lastSpendPlayer = lp;
			if (lp.Synced)
				note = hovered || syncHover ? $"You're Lv {lp.Level}. This world's cap is {lp.EffectiveLevel}, so you play at that level and earn no XP."
					: $"Synced to Lv {lp.EffectiveLevel}";
			if (hovered && !lp.Synced)
				note = lp.AtMaxLevel ? $"Ascension {lp.ResonanceXP:N0} / {lp.ResonanceXPNeeded:N0}" : $"{lp.XP:N0} / {lp.XPNeeded:N0} XP ({progress:P0})";
			if (spend > 0 && !lp.Synced && !hovered)
			{
				if (Main.gameTimeCache.TotalGameTime.TotalSeconds < spendTextUntil)
					DrawBarText(sb, bar, $"{spend} {(lp.UnspentPoints == 0 ? "Ascension " : "")}{(spend == 1 ? "point" : "points")} to spend", KeyName);
				else
					DrawBarText(sb, bar, spend.ToString(), null);
			}
			else if (note.Length > 0)
				DrawBarText(sb, bar, note, null);
		}

		// The full "points to spend" text shows for 5 seconds after earning a point, then only the number stays.
		private static int lastSpend;
		private static LevelPlayer lastSpendPlayer;
		private static double spendTextUntil;

		/// <summary>
		/// Damar (29 Dec): the text above the XP bar should stand out but stay in theme, without being bulky or distracting.
		/// Small gold text between two little gems; "points to spend" also names the menu key.
		/// </summary>
		private static void DrawBarText(SpriteBatch sb, Rectangle bar, string text, string keyName)
		{
			const float ts = 0.65f, ks = 0.65f;
			var font = FontAssets.MouseText.Value;
			Vector2 size = font.MeasureString(text) * ts, keySize = font.MeasureString(keyName ?? "") * ks;
			int cap = keyName == null ? 0 : Math.Max(20, (int)keySize.X + 12); // the keycap Damar liked on the old sign
			float width = size.X + (keyName == null ? 0f : cap + 8f);
			float x = bar.Center.X - width / 2f, mid = bar.Y - 12f;
			Gem(new Vector2(x - 10f, mid));
			Gem(new Vector2(x + width + 10f, mid));
			Utils.DrawBorderString(sb, text, new Vector2(x, mid - size.Y / 2f + 3f), UI.UIArt.Gold, ts);
			if (keyName != null)
			{
				var r = new Rectangle((int)(x + size.X + 8f), (int)mid - 9, cap, 18);
				UI.UIArt.Draw9(sb, UI.UIArt.Tex("Inset"), r, 8, Color.White);
				Utils.DrawBorderString(sb, keyName, new Vector2(r.Center.X - keySize.X / 2f, r.Center.Y - keySize.Y / 2f + 3f), Color.White, ks);
			}

			void Gem(Vector2 at)
			{
				Texture2D px = TextureAssets.MagicPixel.Value;
				void Diamond(float side, Color c) => sb.Draw(px, at, new Rectangle(0, 0, 1, 1), c, MathHelper.PiOver4, new Vector2(0.5f), side, SpriteEffects.None, 0f);
				Diamond(7f, new Color(20, 12, 6));
				Diamond(5f, new Color(200, 140, 50));
				Diamond(3f, new Color(255, 220, 120));
			}
		}
	}
}

namespace RPGLeveling.Common.Systems
{
	internal static class LevelingUISystemAccess
	{
		public static void Close() => ModContent.GetInstance<LevelingUISystem>().CloseMenu();

		public static void OpenImbue(int i, int j) => ModContent.GetInstance<LevelingUISystem>().OpenImbue(i, j);

		/// <summary>Opens the menu on the Overview tab (used to show a party member's snapshot).</summary>
		public static void OpenOverview()
		{
			var sys = ModContent.GetInstance<LevelingUISystem>();
			if (!sys.MenuOpen)
				sys.ToggleMenu();
			sys.Menu?.ShowOverview();
		}
	}
}
