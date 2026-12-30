using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Configs;
using RPGLeveling.Common.Players;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;

namespace RPGLeveling.Common.Systems
{
	/// <summary>A small banner at the top of the screen with the biome's name and enemy level range when you enter a new biome.</summary>
	public class BiomeBanner : ModSystem
	{
		private const int StableTicks = 45;      // must stay in the new biome this long (stops flicker at borders)
		private const int ShowTicks = 240;       // 4 s on screen, fades in and out
		private const int RepeatTicks = 20 * 60; // the same biome isn't announced again within 20 s

		private (MobLevels.Biome Biome, bool Night, bool BloodMoon)? shown, candidate;
		private int candidateTicks, timer, total;
		private readonly Dictionary<(MobLevels.Biome, bool, bool), uint> lastShown = new();
		private string title = "", range = "";
		private Color rangeColor = Color.White;

		public override void OnWorldLoad()
		{
			shown = candidate = null;
			timer = candidateTicks = 0;
			lastShown.Clear();
		}

		public override void PostUpdatePlayers()
		{
			if (Main.dedServ || Main.gameMenu)
				return;
			if (timer > 0)
				timer--;
			Player p = Main.LocalPlayer;
			if (!p.active || p.dead || !LevelingClientConfig.Instance.ShowBiomeBanner)
				return;

			var here = MobLevels.DetectBiome(p);
			var biome = (Biome: here, Night: MobLevels.IsNight(p), BloodMoon: MobLevels.IsNight(p) && Main.bloodMoon);
			if (biome == shown)
			{
				candidate = null;
				return;
			}
			if (biome != candidate)
			{
				candidate = biome;
				candidateTicks = 0;
				return;
			}
			if (++candidateTicks < StableTicks)
				return;

			bool firstOfWorld = shown == null;
			shown = biome;
			candidate = null;
			if (lastShown.TryGetValue(biome, out uint at) && Main.GameUpdateCount - at < RepeatTicks)
				return;
			lastShown[biome] = Main.GameUpdateCount;

			var (min, max) = MobLevels.RangeFor(p, here);
			int level = p.GetModPlayer<LevelPlayer>().EffectiveLevel;
			title = BiomeName(here) + (biome.BloodMoon ? " · Blood Moon" : biome.Night ? " · Night" : "");
			range = min == max ? $"Level {min}" : $"Levels {min}–{max}";
			rangeColor = Gap((min + max) / 2 - level);
			timer = total = firstOfWorld ? ShowTicks + 60 : ShowTicks;
		}

		private static string BiomeName(MobLevels.Biome b) => b switch
		{
			>= MobLevels.Biome.FirstAdded => NPCs.ModSupport.BiomeName(b - MobLevels.Biome.FirstAdded),
			MobLevels.Biome.LunarPillars => "Celestial Pillars",
			MobLevels.Biome.Temple => "Jungle Temple",
			MobLevels.Biome.Mushroom => "Glowing Mushroom",
			_ => Regex.Replace(b.ToString(), "(?<=[a-z])(?=[A-Z])", " "),
		};

		/// <summary>Same colours as Scan: red 10+ above you, orange 4+ above, gold near your level, grey well below.</summary>
		private static Color Gap(int gap) =>
			gap >= 10 ? new Color(255, 70, 60) : gap >= 4 ? new Color(255, 165, 60) : gap >= -4 ? UI.UIArt.Gold : new Color(160, 160, 160);

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int i = layers.FindIndex(l => l.Name == "Vanilla: Resource Bars");
			if (i < 0)
				return;
			layers.Insert(i + 1, new LegacyGameInterfaceLayer("RPGLeveling: Biome Banner", () =>
			{
				Draw(Main.spriteBatch);
				return true;
			}, InterfaceScaleType.UI));
		}

		private void Draw(SpriteBatch sb)
		{
			if (timer <= 0 || Main.playerInventory)
				return;
			// fade in over 20 ticks, fade out over the last 30
			float alpha = Math.Clamp(Math.Min((total - timer) / 20f, timer / 30f), 0f, 1f);

			var titleFont = FontAssets.DeathText.Value;
			const float titleScale = 0.55f;
			Vector2 tSize = titleFont.MeasureString(title) * titleScale;
			Vector2 rSize = FontAssets.MouseText.Value.MeasureString(range) * 0.85f;
			int w = (int)Math.Max(tSize.X, rSize.X) + 64;
			int h = (int)(tSize.Y + rSize.Y) + 18;
			var box = new Rectangle(Main.screenWidth / 2 - w / 2, 70, w, h);

			UI.UIArt.Draw9(sb, UI.UIArt.Tex("Card"), box, 8, Color.White * (0.92f * alpha));
			Utils.DrawBorderStringBig(sb, title, new Vector2(Main.screenWidth / 2f, box.Y + 8), UI.UIArt.Gold * alpha, titleScale, 0.5f, 0f);
			Utils.DrawBorderString(sb, range, new Vector2(Main.screenWidth / 2f, box.Y + 10 + tSize.Y), rangeColor * alpha, 0.85f, 0.5f, 0f);
		}
	}
}
