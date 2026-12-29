using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.UI;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>Rescuer (Damar, 26 Dec), multiplayer only: stand in the ring where a teammate died for 3 seconds and they
	/// respawn there with 30% life, once per player per boss fight. The server picks the spot and runs the timer; clients
	/// draw the ring, and the fallen player's own game does the respawn.</summary>
	public class RescuerSystem : ModSystem
	{
		public const int ReviveTicks = 3 * 60, DrainPerTick = 3, SearchTiles = 30, ImmuneTicks = 2 * 60, FightOverTicks = 5 * 60;
		public const float ReviveLife = 0.30f;
		private const byte SetSpot = 0, ClearSpot = 1, Progress = 2, Revive = 3;
		private static readonly Color Glow = new(255, 214, 120);

		public class Fallen
		{
			public Vector2 Spot; // feet, on the ground
			public int Ticks, Rescuer = -1;
		}

		public static readonly Fallen[] Down = new Fallen[Main.maxPlayers];
		private static readonly bool[] revivedThisFight = new bool[Main.maxPlayers];
		private static int quietTicks;

		public override void ClearWorld()
		{
			Array.Clear(Down);
			Array.Clear(revivedThisFight);
			quietTicks = 0;
		}

		private static bool SameTeam(Player a, Player b) => a.team == 0 || b.team == 0 || a.team == b.team;
		private static bool IsRescuer(Player p) => p.active && !p.dead && !p.ghost && p.GetModPlayer<AbilityPlayer>().Has(AbilityId.Rescuer);

		private static bool BossAlive()
		{
			foreach (NPC n in Main.ActiveNPCs)
				if (NPCs.BossUtil.IsBoss(n) || n.type is NPCID.EaterofWorldsHead)
					return true;
			return false;
		}

		// ---------- Server ----------

		public static void OnDeath(Player p)
		{
			if (Main.netMode != NetmodeID.Server)
				return;
			Down[p.whoAmI] = null;
			if (p.difficulty == PlayerDifficultyID.Hardcore || revivedThisFight[p.whoAmI] || !FindSafeSpot(p.Bottom, out Vector2 spot))
				return;
			Down[p.whoAmI] = new Fallen { Spot = spot };
			Send(SetSpot, p.whoAmI);
		}

		public override void PostUpdatePlayers()
		{
			if (Main.netMode == NetmodeID.Server)
				ServerTick();
			else if (Main.netMode == NetmodeID.MultiplayerClient)
				ClientTick();
		}

		public static void ServerTick()
		{
			quietTicks = BossAlive() ? 0 : quietTicks + 1;
			if (quietTicks == FightOverTicks)
				Array.Clear(revivedThisFight);
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Fallen f = Down[i];
				if (f == null)
					continue;
				Player p = Main.player[i];
				if (!p.active || !p.dead)
				{
					Down[i] = null;
					Send(ClearSpot, i);
					continue;
				}
				int rescuer = FindRescuer(p, f);
				bool changed = rescuer != f.Rescuer;
				f.Rescuer = rescuer;
				Step(f);
				if (changed)
					Send(Progress, i);
				if (f.Ticks < ReviveTicks)
					continue;
				revivedThisFight[i] = quietTicks < FightOverTicks;
				Send(Revive, i, i);
				Down[i] = null;
				Send(ClearSpot, i);
			}
		}

		private static void Step(Fallen f) => f.Ticks = f.Rescuer >= 0 ? Math.Min(f.Ticks + 1, ReviveTicks) : Math.Max(0, f.Ticks - DrainPerTick);

		/// <summary>The current rescuer keeps the job while they stay in the ring.</summary>
		private static int FindRescuer(Player fallen, Fallen f)
		{
			if (f.Rescuer >= 0 && CanRescue(Main.player[f.Rescuer], fallen, f))
				return f.Rescuer;
			for (int i = 0; i < Main.maxPlayers; i++)
				if (CanRescue(Main.player[i], fallen, f))
					return i;
			return -1;
		}

		private static bool CanRescue(Player p, Player fallen, Fallen f) => p.whoAmI != fallen.whoAmI && IsRescuer(p) && SameTeam(p, fallen)
			&& Math.Abs(p.Center.X - f.Spot.X) <= 32f && Math.Abs(p.Bottom.Y - f.Spot.Y) <= 48f;

		/// <summary>The nearest place within 30 tiles with ground to stand on, room for a player, and no lava, shimmer or spikes.</summary>
		public static bool FindSafeSpot(Vector2 feet, out Vector2 spot)
		{
			int cx = (int)(feet.X / 16f) - 1, cy = (int)Math.Round(feet.Y / 16f);
			float best = float.MaxValue;
			spot = default;
			for (int dx = -SearchTiles; dx <= SearchTiles; dx++)
				for (int dy = -SearchTiles; dy <= SearchTiles; dy++)
				{
					float d = dx * dx + dy * dy;
					if (d >= best || d > SearchTiles * SearchTiles || !SafeAt(cx + dx, cy + dy))
						continue;
					best = d;
					spot = new Vector2((cx + dx + 1) * 16f, (cy + dy) * 16f);
				}
			return best < float.MaxValue;
		}

		/// <summary>x is the left of two columns, y the ground row; the player fills the three rows above it.</summary>
		private static bool SafeAt(int x, int y)
		{
			if (!WorldGen.InWorld(x, y, 45) || !WorldGen.InWorld(x + 1, y, 45))
				return false;
			bool ground = false;
			for (int i = x; i <= x + 1; i++)
			{
				Tile g = Main.tile[i, y];
				if (g.HasUnactuatedTile && Main.tileSolid[g.TileType])
				{
					if (Hurts(g.TileType))
						return false;
					ground = true;
				}
				for (int j = y - 3; j <= y; j++)
				{
					Tile t = Main.tile[i, j];
					if (t.LiquidAmount > 0 && (t.LiquidType is LiquidID.Lava or LiquidID.Shimmer || j == y - 3))
						return false; // lava and shimmer anywhere, water only over the head
					if (j < y && t.HasUnactuatedTile && ((Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType]) || Hurts(t.TileType)))
						return false;
				}
			}
			return ground;
		}

		private static bool Hurts(int type) => TileID.Sets.TouchDamageImmediate[type] > 0 || TileID.Sets.TouchDamageHot[type] || TileID.Sets.TouchDamageBleeding[type];

		// ---------- Messages ----------

		private static void Send(byte kind, int who, int to = -1)
		{
			if (Main.netMode != NetmodeID.Server)
				return;
			ModPacket p = ModContent.GetInstance<RPGLeveling>().GetPacket();
			p.Write((byte)RPGLeveling.MessageType.Rescue);
			Write(p, kind, who);
			p.Send(to);
		}

		public static void Write(BinaryWriter w, byte kind, int who)
		{
			Fallen f = Down[who];
			w.Write(kind);
			w.Write((byte)who);
			w.Write((byte)(f == null || f.Rescuer < 0 ? 255 : f.Rescuer));
			w.Write((short)(f?.Ticks ?? 0));
			w.WriteVector2(f?.Spot ?? Vector2.Zero);
		}

		public static void Receive(BinaryReader r)
		{
			byte kind = r.ReadByte();
			int who = r.ReadByte(), rescuer = r.ReadByte(), ticks = r.ReadInt16();
			Vector2 spot = r.ReadVector2();
			if (Main.netMode != NetmodeID.MultiplayerClient || who >= Main.maxPlayers)
				return;
			switch (kind)
			{
				case SetSpot:
					Down[who] = new Fallen { Spot = spot };
					if (Shows(who))
					{
						Main.NewText($"{Main.player[who].name} is down. Stand in the ring to revive them.", Glow);
						SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.6f });
					}
					break;
				case ClearSpot:
					Down[who] = null;
					break;
				case Progress:
					Down[who] ??= new Fallen();
					Down[who].Spot = spot;
					Down[who].Ticks = ticks;
					Down[who].Rescuer = rescuer == 255 ? -1 : rescuer;
					break;
				case Revive:
					if (who == Main.myPlayer)
						ReviveMe(spot);
					break;
			}
		}

		// ---------- Client ----------

		private static void ClientTick()
		{
			for (int i = 0; i < Main.maxPlayers; i++)
				if (Down[i] is Fallen f)
					Step(f);
		}

		/// <summary>Runs in the fallen player's own game: a normal respawn, moved to the ring.</summary>
		public static void ReviveMe(Vector2 feet)
		{
			Player p = Main.LocalPlayer;
			if (!p.dead || p.ghost)
				return;
			p.respawnTimer = 0;
			p.Spawn(PlayerSpawnContext.ReviveFromDeath);
			Vector2 at = feet - new Vector2(p.width / 2f, p.height);
			p.Teleport(at, TeleportationStyleID.RodOfDiscord);
			p.velocity = Vector2.Zero;
			p.fallStart = p.fallStart2 = (int)(p.position.Y / 16f);
			p.statLife = Math.Max(1, (int)(p.statLifeMax2 * ReviveLife));
			p.immune = true;
			p.immuneNoBlink = false;
			p.immuneTime = ImmuneTicks;
			for (int i = 0; i < p.hurtCooldowns.Length; i++)
				p.hurtCooldowns[i] = ImmuneTicks;
			Main.BlackFadeIn = 0;
			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				NetMessage.SendData(MessageID.TeleportEntity, -1, -1, null, 0, p.whoAmI, at.X, at.Y, TeleportationStyleID.RodOfDiscord);
				NetMessage.SendData(MessageID.PlayerLifeMana, -1, -1, null, p.whoAmI);
			}
		}

		/// <summary>Only teammates with Rescuer equipped see the ring, arrow and map marker.</summary>
		public static bool Shows(int who)
		{
			Player me = Main.LocalPlayer;
			return Down[who] != null && who != Main.myPlayer && Main.player[who].active && IsRescuer(me) && SameTeam(me, Main.player[who]);
		}

		public override void PostDrawTiles()
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
				return;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				if (Down[i] == null || !Shows(i))
					continue;
				DrawRing(Down[i], Main.player[i].name);
			}
		}

		private static void DrawRing(Fallen f, string name)
		{
			Texture2D px = TextureAssets.MagicPixel.Value;
			var src = new Rectangle(0, 0, 1, 1);
			Vector2 center = f.Spot - Main.screenPosition - new Vector2(0f, 3f);
			float pulse = 0.75f + 0.25f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 4f), done = f.Ticks / (float)ReviveTicks;
			const int parts = 40;
			Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.PointClamp, DepthStencilState.None,
				RasterizerState.CullCounterClockwise, null, Main.GameViewMatrix.TransformationMatrix);
			for (int k = 0; k < parts; k++)
			{
				Vector2 a = center + OnRing(k / (float)parts), b = center + OnRing((k + 1) / (float)parts);
				bool full = k < done * parts;
				Color c = full ? new Color(140, 255, 150) : Glow * (0.6f * pulse);
				float angle = (b - a).ToRotation(), length = Vector2.Distance(a, b) + 1f;
				Main.spriteBatch.Draw(px, a, src, c * 0.35f, angle, new Vector2(0f, 0.5f), new Vector2(length, 8f), SpriteEffects.None, 0f);
				Main.spriteBatch.Draw(px, a, src, c, angle, new Vector2(0f, 0.5f), new Vector2(length, full ? 4f : 2f), SpriteEffects.None, 0f);
			}
			Main.spriteBatch.End();
			Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None,
				RasterizerState.CullCounterClockwise, null, Main.GameViewMatrix.TransformationMatrix);
			Utils.DrawBorderString(Main.spriteBatch, name, center - new Vector2(0f, 74f), Glow, 0.9f, 0.5f);
			Main.spriteBatch.End();
			Lighting.AddLight(f.Spot, 0.6f, 0.5f, 0.25f);
		}

		/// <summary>A flat ring 3 tiles wide, starting at the top and going clockwise.</summary>
		private static Vector2 OnRing(float t)
		{
			float a = t * MathHelper.TwoPi - MathHelper.PiOver2;
			return new Vector2((float)Math.Cos(a) * 24f, (float)Math.Sin(a) * 8f);
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int at = layers.FindIndex(l => l.Name == "Vanilla: Death Text");
			if (at < 0)
				return;
			layers.Insert(at + 1, new LegacyGameInterfaceLayer("RPGLeveling: Rescuer", () =>
			{
				if (Main.netMode == NetmodeID.MultiplayerClient && !Main.gameMenu)
				{
					DrawArrows();
					DrawBeingRevived();
				}
				return true;
			}, InterfaceScaleType.UI));
		}

		private static void DrawArrows()
		{
			var screen = new Vector2(Main.screenWidth, Main.screenHeight);
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				if (Down[i] == null || !Shows(i))
					continue;
				Vector2 at = Vector2.Transform(Down[i].Spot - Main.screenPosition, Main.GameViewMatrix.TransformationMatrix) / Main.UIScale;
				if (at.X > 0f && at.Y > 0f && at.X < screen.X && at.Y < screen.Y)
					continue;
				Vector2 dir = (at - screen / 2f).SafeNormalize(Vector2.UnitY);
				Vector2 half = screen / 2f - new Vector2(90f, 90f);
				float reach = Math.Min(half.X / Math.Max(Math.Abs(dir.X), 0.001f), half.Y / Math.Max(Math.Abs(dir.Y), 0.001f));
				Vector2 tip = screen / 2f + dir * reach;
				UI.UIArt.Line(Main.spriteBatch, tip, tip - dir.RotatedBy(0.6) * 22f, Glow, 4f);
				UI.UIArt.Line(Main.spriteBatch, tip, tip - dir.RotatedBy(-0.6) * 22f, Glow, 4f);
				int tiles = (int)(Main.LocalPlayer.Distance(Down[i].Spot) / 16f);
				Utils.DrawBorderString(Main.spriteBatch, $"{Main.player[i].name}, {tiles} tiles", tip - dir * 44f, Glow, 0.85f, 0.5f, 0.5f);
			}
		}

		private static void DrawBeingRevived()
		{
			Player me = Main.LocalPlayer;
			Fallen f = Down[me.whoAmI];
			if (!me.dead || f == null || f.Ticks <= 0 || f.Rescuer < 0)
				return;
			var at = new Vector2(Main.screenWidth / 2f, Main.screenHeight / 2f + 80f);
			Utils.DrawBorderString(Main.spriteBatch, $"Being revived by {Main.player[f.Rescuer].name}", at, Glow, 1.1f, 0.5f);
			Texture2D px = TextureAssets.MagicPixel.Value;
			var bar = new Rectangle((int)at.X - 100, (int)at.Y + 34, 200, 10);
			Main.spriteBatch.Draw(px, bar, new Color(20, 20, 30) * 0.8f);
			bar.Width = (int)(200f * f.Ticks / ReviveTicks);
			Main.spriteBatch.Draw(px, bar, new Color(140, 255, 150));
		}
	}

	public class RescuerPlayer : ModPlayer
	{
		public override void Kill(double damage, int hitDirection, bool pvp, PlayerDeathReason damageSource) => RescuerSystem.OnDeath(Player);
	}

	public class RescuerMapLayer : ModMapLayer
	{
		public override void Draw(ref MapOverlayDrawContext context, ref string text)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
				return;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				if (RescuerSystem.Down[i] == null || !RescuerSystem.Shows(i))
					continue;
				Main.instance.LoadItem(ItemID.Tombstone);
				if (context.Draw(TextureAssets.Item[ItemID.Tombstone].Value, RescuerSystem.Down[i].Spot / 16f, Alignment.Bottom).IsMouseOver)
					text = $"{Main.player[i].name} is down";
			}
		}
	}
}
