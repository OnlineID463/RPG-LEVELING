using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Abilities;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Secrets
{
	/// <summary>Looks a player can carry for a while. Each player's own game decides them; everyone else is told.</summary>
	[Flags]
	public enum SecretAura
	{
		None = 0, Statue = 1, Coffee = 2, Enlightened = 4, Rainbow = 8, Weights = 16, Dozing = 32,
	}

	/// <summary>Dust, gore and sounds for the secrets. Client only.</summary>
	public class SecretVisuals : ModSystem
	{
		private record struct Running(SecretShow Kind, Vector2 At, int Left);
		private static readonly List<Running> running = new();

		public static int Pack(Color c) => (int)c.PackedValue;
		public static Color Unpack(int v) => new() { PackedValue = (uint)v };

		public override void OnModLoad() => SecretData.Load();
		public override void Unload()
		{
			SecretData.Unload();
			running.Clear();
		}

		public override void OnWorldUnload()
		{
			running.Clear();
			SecretNPC.ResetWorld();
		}

		/// <summary>Effects are skipped when they happen far off screen.</summary>
		private static bool Near(Vector2 at) => Main.LocalPlayer.DistanceSQ(at) < 2400f * 2400f;

		public static void Start(SecretShow kind, Vector2 at, int ticks)
		{
			if (Near(at) && running.Count < 20)
				running.Add(new Running(kind, at, ticks));
		}

		public override void PostUpdateDusts()
		{
			for (int i = running.Count - 1; i >= 0; i--)
			{
				Running r = running[i];
				if (r.Kind == SecretShow.Notes && r.Left % 6 == 0)
					Note(r.At + Main.rand.NextVector2Circular(60f, 30f));
				else if (r.Kind == SecretShow.ShootingStars && r.Left % 15 == 0)
					ShootingStar(r.At + new Vector2(Main.rand.NextFloat(-700f, 900f), Main.rand.NextFloat(-420f, -150f)));
				if (r.Left <= 1)
					running.RemoveAt(i);
				else
					running[i] = r with { Left = r.Left - 1 };
			}
		}

		private static void Note(Vector2 at)
		{
			// 570 to 572 are the game's music box notes.
			int g = Gore.NewGore(new EntitySource_Misc("RPGLeveling"), at, new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), -1.2f), Main.rand.Next(570, 573), Main.rand.NextFloat(0.8f, 1.1f));
			if (g < Main.maxGore)
				Main.gore[g].timeLeft = 90;
		}

		private static void ShootingStar(Vector2 at)
		{
			Vector2 v = new(-14f, 7f);
			for (int k = 0; k < 8; k++)
			{
				Dust d = Dust.NewDustPerfect(at - v * k * 0.35f, DustID.GemDiamond, v, 60 + k * 20, default, 1.5f - k * 0.13f);
				d.noGravity = true;
			}
		}

		public static void Burst(SecretShow kind, Vector2 at)
		{
			if (!Near(at))
				return;
			switch (kind)
			{
				case SecretShow.Confetti:
					for (int i = 0; i < 60; i++)
						Dust.NewDustPerfect(at + new Vector2(Main.rand.NextFloat(-40f, 40f), -20f), DustID.Confetti + Main.rand.Next(4), new Vector2(Main.rand.NextFloat(-4f, 4f), Main.rand.NextFloat(-7f, -2f)), 0, default, 1.2f);
					SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.4f, Pitch = 0.8f }, at);
					break;
				case SecretShow.GelSplat:
					for (int i = 0; i < 160; i++)
						Dust.NewDustPerfect(at, DustID.t_Slime, Main.rand.NextVector2Circular(14f, 11f), 120, new Color(0, 100, 255, 100), Main.rand.NextFloat(1.2f, 2.4f));
					SoundEngine.PlaySound(SoundID.NPCDeath1 with { Pitch = -0.6f }, at);
					break;
				case SecretShow.Shockwave:
					for (int i = -40; i <= 40; i++)
					{
						Dust d = Dust.NewDustPerfect(at + new Vector2(i * 2f, 0f), DustID.Smoke, new Vector2(i * 0.22f, Main.rand.NextFloat(-1.5f, 0f)), 80, default, 1.6f);
						d.noGravity = true;
					}
					SoundEngine.PlaySound(SoundID.Item70, at);
					break;
				case SecretShow.Hearts:
					for (int i = 0; i < 8; i++)
						Gore.NewGore(new EntitySource_Misc("RPGLeveling"), at + Main.rand.NextVector2Circular(24f, 16f), new Vector2(Main.rand.NextFloat(-1f, 1f), -1.5f), 331, Main.rand.NextFloat(0.6f, 1.1f));
					break;
				case SecretShow.EclipseRing:
					for (int i = 0; i < 72; i++)
					{
						Vector2 dir = (MathHelper.TwoPi * i / 72f).ToRotationVector2();
						Dust d = Dust.NewDustPerfect(at + dir * 48f, i % 2 == 0 ? DustID.GoldFlame : DustID.Shadowflame, dir * 0.6f, 0, default, 1.5f);
						d.noGravity = true;
					}
					SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.6f }, at);
					break;
				case SecretShow.Rainbow:
					for (int i = 0; i < 90; i++)
					{
						Dust d = Dust.NewDustPerfect(at, DustID.RainbowMk2, Main.rand.NextVector2Circular(7f, 7f), 0, Main.hslToRgb(i / 90f, 1f, 0.6f), 1.3f);
						d.noGravity = true;
					}
					SoundEngine.PlaySound(SoundID.Item29, at);
					break;
			}
		}
	}

	/// <summary>Small things circling a player: counterweights, stars, or a sleepy Zzz.</summary>
	public class SecretAuraLayer : PlayerDrawLayer
	{
		private static readonly int[] Weights =
		{
			ItemID.BlackCounterweight, ItemID.BlueCounterweight, ItemID.GreenCounterweight, ItemID.PurpleCounterweight, ItemID.RedCounterweight, ItemID.YellowCounterweight,
		};

		public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.ArmOverItem);

		public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) => drawInfo.shadow == 0f && !drawInfo.drawPlayer.dead
			&& (drawInfo.drawPlayer.GetModPlayer<SecretPlayer>().Auras & (SecretAura.Weights | SecretAura.Enlightened | SecretAura.Dozing)) != 0;

		protected override void Draw(ref PlayerDrawSet drawInfo)
		{
			Player p = drawInfo.drawPlayer;
			SecretAura aura = p.GetModPlayer<SecretPlayer>().Auras;
			Vector2 center = drawInfo.Position + p.Size / 2f - Main.screenPosition;
			float t = (float)Main.timeForVisualEffects;
			if ((aura & SecretAura.Weights) != 0)
				Circle(ref drawInfo, center, t * 0.05f, 30f, 12f, Weights, 0.7f);
			if ((aura & SecretAura.Enlightened) != 0)
				Circle(ref drawInfo, center, t * 0.03f, 36f, 14f, Stars, 0.6f);
			if ((aura & SecretAura.Dozing) != 0)
			{
				float k = t % 90f / 90f;
				Vector2 at = center + new Vector2(12f + k * 10f, -30f - k * 18f);
				Utils.DrawBorderString(Main.spriteBatch, "Zzz", at, Color.White * (1f - k), 0.7f + k * 0.3f);
			}
		}

		private static readonly int[] Stars = { ItemID.FallenStar, ItemID.FallenStar, ItemID.FallenStar, ItemID.FallenStar, ItemID.FallenStar };

		private static void Circle(ref PlayerDrawSet drawInfo, Vector2 center, float angle, float rx, float ry, int[] items, float scale)
		{
			for (int i = 0; i < items.Length; i++)
			{
				float a = angle + MathHelper.TwoPi * i / items.Length;
				Main.instance.LoadItem(items[i]);
				Texture2D tex = TextureAssets.Item[items[i]].Value;
				Rectangle frame = Main.itemAnimations[items[i]]?.GetFrame(tex) ?? tex.Frame();
				Vector2 at = center + new Vector2(MathF.Cos(a) * rx, MathF.Sin(a) * ry);
				drawInfo.DrawDataCache.Add(new DrawData(tex, at.Floor(), frame, Color.White, 0f, frame.Size() / 2f, scale, SpriteEffects.None));
			}
		}
	}
}
