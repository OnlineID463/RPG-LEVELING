using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using RPGLeveling.Common.Configs;
using RPGLeveling.Common.NPCs;
using RPGLeveling.Content.Imbues;
using Terraria;
using Terraria.Audio;
using Terraria.Chat;
using Terraria.Graphics.CameraModifiers;
using Terraria.Graphics.Effects;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Bosses
{
	/// <summary>
	/// Damar (23 Dec): the Gauntlet Sigil boss rush. After Moon Lord, every boss from King Slime to Moon Lord comes in
	/// order, all Arch Tempered. Each one is announced by the build-up vanilla plays before Moon Lord (screen shake and
	/// "Impending doom approaches..."), with a 15-second break between bosses. The rush starts anywhere. Only the Wall
	/// of Flesh moves the players: they go to the safest spot furthest right in the Underworld (nothing needs building), get
	/// 5 seconds, fight, and return to where they each stood. Dying ends the rush in single player; in multiplayer it
	/// goes on while one of the players who started it is alive. A boss that despawns ends it too.
	/// The rush logic runs on the server (or in single player); clients get the phase for the screen effect.
	/// </summary>
	public class BossRushSystem : ModSystem
	{
		public enum Phase : byte
		{
			Off,
			BuildUp,
			WallCountdown,
			Fighting,
		}

		private static readonly int[] Order =
		{
			NPCID.KingSlime, NPCID.EyeofCthulhu, NPCID.EaterofWorldsHead, NPCID.BrainofCthulhu, NPCID.QueenBee,
			NPCID.SkeletronHead, NPCID.Deerclops, NPCID.WallofFlesh, NPCID.QueenSlimeBoss, NPCID.TheDestroyer,
			NPCID.Retinazer, NPCID.SkeletronPrime, NPCID.Plantera, NPCID.Golem, NPCID.DukeFishron, NPCID.HallowBoss,
			NPCID.CultistBoss, NPCID.MoonLordCore,
		};

		// Server / single player state.
		public static bool Active => phase != Phase.Off;
		private static Phase phase;
		private static int index;
		private static bool partyDress; // started in a Party Hat: bosses are announced like guests
		private static int timer;
		private static bool bossSeen;
		private static bool bossKilled;
		private static readonly HashSet<int> participants = new();
		private static readonly Dictionary<int, Vector2> returnSpots = new();

		// Client copy, for the screen effect and to block the sigil and stone.
		public static bool ClientActive => Main.netMode == NetmodeID.MultiplayerClient ? clientPhase != Phase.Off : Active;
		private static Phase clientPhase;
		private static int clientTimer;

		private static LevelingConfig Cfg => LevelingConfig.Instance;
		private static int BreakTicks => Math.Max(5, Cfg.BossRushBreakSeconds) * 60;
		private const int WallTicks = 5 * 60;

		public static void Start(int starter)
		{
			if (Active || !NPC.downedMoonlord || BossVariantSystem.AnyBossAlive())
				return;
			participants.Clear();
			returnSpots.Clear();
			Player s = Main.player[starter];
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player p = Main.player[i];
				if (p.active && !p.dead && (i == starter || p.DistanceSQ(s.Center) < 200f * 16f * 200f * 16f))
					participants.Add(i);
			}
			index = 0;
			partyDress = WearsPartyHat(s);
			BossVariantSystem.Say($"{s.name} has started the gauntlet. {Order.Length} Arch Tempered bosses approach.", new Color(200, 130, 255));
			EnterBuildUp();
		}

		public static bool WearsPartyHat(Player p) => p.armor[0].type == ItemID.PartyHat || p.armor[10].type == ItemID.PartyHat;

		private static readonly string[] GuestLines =
		{
			"Please welcome {0}, who brought nothing.", "{0} has arrived, fashionably late.", "{0} is here! Someone take their coat.",
			"{0} says they can only stay a minute.", "Make some room on the dance floor for {0}!", "{0} was not on the list, but here we are.",
		};

		private static void EnterBuildUp()
		{
			phase = Phase.BuildUp;
			timer = BreakTicks;
			BossVariantSystem.Say("Impending doom approaches...", new Color(50, 255, 130));
			Sync();
		}

		private static void Stop(string why, Color color)
		{
			if (why != null)
				BossVariantSystem.Say(why, color);
			if (returnSpots.Count > 0)
				ReturnFromUnderworld();
			phase = Phase.Off;
			participants.Clear();
			BossVariantSystem.FightVariant = BossVariant.Normal;
			Sync();
		}

		private static IEnumerable<Player> Alive()
		{
			foreach (int i in participants)
			{
				Player p = Main.player[i];
				if (p.active && !p.dead)
					yield return p;
			}
		}

		private static Player Target()
		{
			foreach (Player p in Alive())
				return p;
			return null;
		}

		public override void PostUpdateNPCs() => ArchTemperedAI.RestoreIfLeft();

		public override void PostUpdateWorld()
		{
			if (!Active)
				return;
			participants.RemoveWhere(i => !Main.player[i].active);
			Player target = Target();
			bool anyoneLeft = target != null;
			// In single player a death ends the rush at once; in multiplayer when nobody who started is still alive.
			if (!anyoneLeft)
			{
				Stop("The gauntlet is broken. Everyone has fallen.", new Color(255, 80, 80));
				return;
			}

			switch (phase)
			{
				case Phase.BuildUp:
					if (--timer > 0)
						return;
					if (Order[index] == NPCID.WallofFlesh)
					{
						SendToUnderworld();
						phase = Phase.WallCountdown;
						timer = WallTicks;
						Sync();
						return;
					}
					SpawnCurrent(target);
					return;

				case Phase.WallCountdown:
					if (timer % 60 == 0 && timer > 0)
						BossVariantSystem.Say($"The Wall of Flesh arrives in {timer / 60}...", new Color(255, 120, 90));
					if (--timer > 0)
						return;
					SpawnCurrent(target);
					return;

				case Phase.Fighting:
					timer++;
					bool alive = BossVariantSystem.AnyBossAlive();
					if (alive)
					{
						bossSeen = true;
						return;
					}
					if (!bossSeen && timer == 60 && Order[index] != NPCID.WallofFlesh)
					{
						// The normal summon can find no room to spawn (Damar, 24 Dec: nothing came after the Eater), so
						// after 1 s the boss is placed by hand above the player instead.
						SpawnByHand(target, Order[index]);
						return;
					}
					if (!bossSeen && timer < 180)
						return; // give the spawn a moment
					if (!bossKilled)
					{
						Stop("The boss escaped. The gauntlet is broken.", new Color(255, 80, 80));
						return;
					}
					if (Order[index] == NPCID.WallofFlesh)
						ReturnFromUnderworld();
					index++;
					if (index >= Order.Length)
					{
						Complete();
						return;
					}
					EnterBuildUp();
					return;
			}
		}

		private static void SpawnCurrent(Player target)
		{
			int type = Order[index];
			BossVariantSystem.FightVariant = BossVariant.Normal; // Decide() sets Arch for the new boss
			SpawnBoss(target, type);
			if (partyDress)
				BossVariantSystem.Say(string.Format(GuestLines[index % GuestLines.Length], Lang.GetNPCNameValue(type)), new Color(255, 150, 220));
			phase = Phase.Fighting;
			timer = 0;
			bossSeen = false;
			bossKilled = false;
			Sync();
		}

		/// <summary>Server or single player: spawns a boss at a player the way the rush and the Tempered summons do.
		/// The Twins are called by Retinazer's type.</summary>
		public static void SpawnBoss(Player target, int type)
		{
			int plr = target.whoAmI;
			switch (type)
			{
				case NPCID.WallofFlesh:
					NPC.SpawnWOF(target.Center);
					break;
				case NPCID.Retinazer:
					NPC.SpawnOnPlayer(plr, NPCID.Retinazer);
					NPC.SpawnOnPlayer(plr, NPCID.Spazmatism);
					break;
				case NPCID.Golem:
				case NPCID.DukeFishron:
				{
					// Golem needs its altar and Duke Fishron a bobber when summoned the normal way, so spawn them by hand.
					int n = NPC.NewNPC(NPC.GetBossSpawnSource(plr), (int)target.Center.X + (type == NPCID.Golem ? 0 : 300), (int)target.Center.Y - (type == NPCID.Golem ? 300 : 200), type);
					if (n < Main.maxNPCs)
						Announce(Main.npc[n]);
					break;
				}
				default:
					NPC.SpawnOnPlayer(plr, type);
					break;
			}
		}

		private static void SpawnByHand(Player target, int type)
		{
			var src = NPC.GetBossSpawnSource(target.whoAmI);
			int x = (int)target.Center.X, y = (int)target.Center.Y - 400;
			int n = NPC.NewNPC(src, x, y, type == NPCID.Retinazer ? NPCID.Retinazer : type, 0, 0f, 0f, 0f, 0f, target.whoAmI);
			if (type == NPCID.Retinazer)
				NPC.NewNPC(src, x + 200, y, NPCID.Spazmatism, 0, 0f, 0f, 0f, 0f, target.whoAmI);
			if (n < Main.maxNPCs)
				Announce(Main.npc[n]);
		}

		private static void Announce(NPC npc)
		{
			if (Main.netMode == NetmodeID.Server)
				ChatHelper.BroadcastChatMessage(NetworkText.FromKey("Announcement.HasAwoken", npc.GetTypeNetName()), new Color(175, 75, 255));
			else
				Main.NewText(Language.GetTextValue("Announcement.HasAwoken", npc.TypeName), 175, 75, 255);
		}

		/// <summary>An Arch Tempered boss died (not despawned).</summary>
		public static void OnArchKill() => bossKilled = true;

		private static void Complete()
		{
			BossVariantSystem.Say("The gauntlet is conquered!", new Color(255, 220, 120));
			foreach (Player p in Alive())
			{
				var src = p.GetSource_GiftOrReward();
				p.QuickSpawnItem(src, ModContent.ItemType<Content.Bosses.ChampionEmblem>());
				RushChampionPlayer.Send(p);
				for (int i = 0; i < 5; i++)
					p.QuickSpawnItem(src, ImbueItem.GetType(LevelGlobalNPC.RollGemType(), ImbueData.CursedTier));
			}
			phase = Phase.Off;
			participants.Clear();
			Sync();
		}

		// ---------- The Wall of Flesh trip ----------

		private static void SendToUnderworld()
		{
			returnSpots.Clear();
			Point land = FindLanding();
			int n = 0;
			foreach (Player p in Alive())
			{
				returnSpots[p.whoAmI] = p.position;
				Vector2 pos = new Point(land.X - n * 2, land.Y).ToWorldCoordinates(0, 0) - new Vector2(0, p.height);
				Teleport(p, pos);
				n++;
			}
		}

		private static void ReturnFromUnderworld()
		{
			foreach (var (who, spot) in returnSpots)
			{
				Player p = Main.player[who];
				if (!p.active || p.dead)
					continue; // they respawn at their spawn point as normal
				Teleport(p, SafeSpot(spot, p));
			}
			returnSpots.Clear();
		}

		private static void Teleport(Player p, Vector2 pos)
		{
			if (Main.netMode == NetmodeID.Server)
			{
				RemoteClient.CheckSection(p.whoAmI, pos);
				p.Teleport(pos, TeleportationStyleID.RodOfDiscord);
				NetMessage.SendData(MessageID.TeleportEntity, -1, -1, null, 0, p.whoAmI, pos.X, pos.Y, TeleportationStyleID.RodOfDiscord);
			}
			else
				p.Teleport(pos, TeleportationStyleID.RodOfDiscord);
		}

		/// <summary>Room for a player (2 x 3 tiles) with ground under it, no solid tiles and no lava.</summary>
		private static bool Standable(int x, int y)
		{
			if (!WorldGen.InWorld(x, y + 1, 5) || !WorldGen.InWorld(x + 1, y - 3, 5))
				return false;
			for (int dx = 0; dx < 2; dx++)
			{
				for (int dy = 0; dy < 3; dy++)
				{
					Tile t = Main.tile[x + dx, y - dy];
					if (WorldGen.SolidTile(t) || t.LiquidAmount > 0)
						return false;
				}
			}
			Tile below = Main.tile[x, y + 1];
			return below.HasTile && (Main.tileSolid[below.TileType] || TileID.Sets.Platforms[below.TileType]) && !below.IsActuated;
		}

		/// <summary>
		/// Damar (24 Dec): no bridge or other building is needed. The players land on the safest spot the mod can find
		/// as far right in the Underworld as possible. Columns are tried from 100 tiles in from the right edge (so the
		/// Wall still spawns its usual 75 tiles away), moving left. The last 300 tiles get every level of strictness
		/// first, from a floor 8 wide with 10 tiles of air down to 2 wide with 3; only then does the search go further
		/// left. Every level needs no lava on or in the 4 tiles under the floor, and open space around (not a sealed
		/// pocket). If nothing passes, the mod clears a room with an obsidian floor.
		/// </summary>
		private static Point FindLanding()
		{
			int right = Main.maxTilesX - 100;
			int near = Math.Max(Main.maxTilesX / 2, right - 300);
			int top = Main.maxTilesY - 200, bottom = Main.maxTilesY - 10;
			(int width, int air)[] levels = { (8, 10), (8, 6), (4, 6), (2, 3) };
			foreach (var (from, to) in new[] { (right, near), (near - 1, Main.maxTilesX / 2) })
				foreach (var (width, air) in levels)
					for (int x = from; x > to; x--)
						for (int y = top; y < bottom; y++)
							if (Standable(x, y) && SafeFloor(x, y, width, air) && Open(x, y))
								return new Point(x, y + 1);
			return MakePlatform(right, Main.maxTilesY - 150); // nothing safe anywhere: make a spot
		}

		/// <summary>
		/// A floor <paramref name="width"/> tiles wide running left from (x, y), with <paramref name="air"/> tiles of
		/// open air above it and no lava on it or in the 4 tiles under it.
		/// </summary>
		private static bool SafeFloor(int x, int y, int width, int air)
		{
			for (int dx = 0; dx < width; dx++)
			{
				int cx = x - dx;
				if (!Standable(cx, y))
					return false;
				for (int dy = 3; dy < air; dy++)
				{
					if (!WorldGen.InWorld(cx, y - dy, 5))
						return false;
					Tile t = Main.tile[cx, y - dy];
					if (WorldGen.SolidTile(t) || t.LiquidAmount > 0)
						return false;
				}
				for (int dy = 1; dy <= 4; dy++)
					if (WorldGen.InWorld(cx, y + dy, 5) && Main.tile[cx, y + dy].LiquidAmount > 0 && Main.tile[cx, y + dy].LiquidType == LiquidID.Lava)
						return false;
			}
			return true;
		}

		/// <summary>Not a sealed pocket: at least 400 open tiles can be reached from the spot within 40 tiles.</summary>
		private static bool Open(int x, int y)
		{
			var seen = new System.Collections.Generic.HashSet<int>();
			var queue = new System.Collections.Generic.Queue<Point>();
			queue.Enqueue(new Point(x, y));
			seen.Add(x * 10000 + y);
			while (queue.Count > 0)
			{
				Point c = queue.Dequeue();
				if (seen.Count >= 400)
					return true;
				foreach (Point d in new[] { new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1) })
				{
					int nx = c.X + d.X, ny = c.Y + d.Y;
					if (Math.Abs(nx - x) > 40 || Math.Abs(ny - y) > 40 || !WorldGen.InWorld(nx, ny, 5) || !seen.Add(nx * 10000 + ny))
						continue;
					Tile t = Main.tile[nx, ny];
					if (!WorldGen.SolidTile(t) && t.LiquidAmount == 0)
						queue.Enqueue(new Point(nx, ny));
				}
			}
			return false;
		}

		/// <summary>
		/// Last resort: clears a 14 x 10 room (blocks and liquid) and lays an obsidian floor 14 tiles wide under it.
		/// Returns the tile to stand on, like <see cref="FindLanding"/>.
		/// </summary>
		private static Point MakePlatform(int x, int floorY)
		{
			for (int dx = -13; dx <= 0; dx++)
			{
				for (int dy = 1; dy <= 10; dy++)
				{
					int cx = x + dx, cy = floorY - dy;
					if (!WorldGen.InWorld(cx, cy, 5))
						continue;
					WorldGen.KillTile(cx, cy, noItem: true);
					Main.tile[cx, cy].LiquidAmount = 0;
				}
				if (WorldGen.InWorld(x + dx, floorY, 5))
				{
					WorldGen.KillTile(x + dx, floorY, noItem: true);
					Main.tile[x + dx, floorY].LiquidAmount = 0;
					WorldGen.PlaceTile(x + dx, floorY, TileID.Obsidian, mute: true, forced: true);
				}
			}
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendTileSquare(-1, x - 13, floorY - 10, 14, 11);
			return new Point(x, floorY);
		}

		/// <summary>
		/// A floor <paramref name="width"/> tiles wide running left from (x, y), with <paramref name="air"/> tiles of
		/// open air above it, and (if <paramref name="noLavaBelow"/>) no lava in the 4 tiles under it.
		/// </summary>
		private static bool SafeFloor(int x, int y, int width, int air, bool noLavaBelow)
		{
			for (int dx = 0; dx < width; dx++)
			{
				int cx = x - dx;
				if (!Standable(cx, y))
					return false;
				for (int dy = 3; dy < air; dy++)
				{
					if (!WorldGen.InWorld(cx, y - dy, 5))
						return false;
					Tile t = Main.tile[cx, y - dy];
					if (WorldGen.SolidTile(t) || t.LiquidAmount > 0)
						return false;
				}
				if (noLavaBelow)
					for (int dy = 1; dy <= 4; dy++)
						if (WorldGen.InWorld(cx, y + dy, 5) && Main.tile[cx, y + dy].LiquidAmount > 0 && Main.tile[cx, y + dy].LiquidType == LiquidID.Lava)
							return false;
			}
			return true;
		}

		private static Vector2 SafeSpot(Vector2 spot, Player p)
		{
			int x0 = (int)(spot.X / 16f), y0 = (int)((spot.Y + p.height) / 16f) - 1;
			for (int r = 0; r <= 20; r++)
				for (int dx = -r; dx <= r; dx++)
					for (int dy = -r; dy <= r; dy++)
					{
						if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r)
							continue;
						if (Standable(x0 + dx, y0 + dy))
							return r == 0 ? spot : new Point(x0 + dx, y0 + dy + 1).ToWorldCoordinates(0, 0) - new Vector2(0, p.height);
					}
			int sx = p.SpawnX >= 0 ? p.SpawnX : Main.spawnTileX, sy = p.SpawnY >= 0 ? p.SpawnY : Main.spawnTileY;
			return new Point(sx, sy).ToWorldCoordinates(0, 0) - new Vector2(0, p.height);
		}

		// ---------- Sync and the build-up effect ----------

		private static void Sync()
		{
			if (Main.netMode == NetmodeID.Server)
			{
				ModPacket pk = ModContent.GetInstance<global::RPGLeveling.RPGLeveling>().GetPacket();
				pk.Write((byte)global::RPGLeveling.RPGLeveling.MessageType.RushState);
				pk.Write((byte)phase);
				pk.Write(timer);
				pk.Send();
			}
			clientPhase = phase;
			clientTimer = timer;
		}

		public static void ReceiveState(BinaryReader r)
		{
			clientPhase = (Phase)r.ReadByte();
			clientTimer = r.ReadInt32();
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
				return;
			if (Main.netMode == NetmodeID.SinglePlayer)
			{
				clientPhase = phase;
				clientTimer = timer;
			}
			else if (clientPhase is Phase.BuildUp or Phase.WallCountdown && clientTimer > 0)
				clientTimer--;

			bool shaking = clientPhase == Phase.BuildUp && clientTimer > 0;
			if (shaking)
			{
				// The same curve vanilla uses during the Moon Lord countdown, stretched over the break.
				float countdown = clientTimer * (float)NPC.MaxMoonLordCountdown / BreakTicks;
				float k = MathHelper.Clamp((float)Math.Sin(countdown / 60f * 0.5f) * 2f, 0f, 1f);
				k *= 0.75f - 0.5f * (countdown / NPC.MaxMoonLordCountdown);
				if (!Filters.Scene["MoonLordShake"].IsActive())
					Filters.Scene.Activate("MoonLordShake", Main.LocalPlayer.position);
				Filters.Scene["MoonLordShake"].GetShader().UseIntensity(Math.Max(k, 0.25f * (1f - clientTimer / (float)BreakTicks)));
				if (clientTimer % 90 == 0)
				{
					SoundEngine.PlaySound(SoundID.Item62 with { Volume = 0.35f + 0.5f * (1f - clientTimer / (float)BreakTicks), Pitch = -0.6f });
					Main.instance.CameraModifiers.Add(new PunchCameraModifier(Main.LocalPlayer.Center, Main.rand.NextVector2Unit(), 2f + 6f * (1f - clientTimer / (float)BreakTicks), 8f, 30, 1000f, "RPGLevelingRush"));
				}
			}
			else if (wasShaking && NPC.MoonLordCountdown <= 0 && Filters.Scene["MoonLordShake"].IsActive())
				Filters.Scene.Deactivate("MoonLordShake");
			wasShaking = shaking;
		}

		private static bool wasShaking;

		public override void OnWorldUnload()
		{
			phase = clientPhase = Phase.Off;
			participants.Clear();
			returnSpots.Clear();
		}
	}

	/// <summary>
	/// Arch Tempered bosses only appear in the rush, which can be anywhere, so their time and biome rules are turned off:
	/// night bosses fight as at night, the Empress of Light uses her enraged moveset with her normal-form damage (Damar), and Plantera, Golem, Duke
	/// Fishron and the evil bosses don't enrage or leave for being outside their biome. Done by setting what their AI
	/// reads just before it runs and putting it back right after.
	/// </summary>
	public class ArchTemperedAI : GlobalNPC
	{
		private static bool savedDay;
		private static double savedSurface;
		private static int savedMaxX;
		private static bool swapped;
		private static readonly bool[] savedZones = new bool[Main.maxPlayers * 5];

		/// <summary>
		/// Puts the world back if a boss's turn ended without its PostAI (Damar, 24 Dec: after the Eater the background
		/// stayed underground on the surface, because the world's surface line was left at 0). Run after every NPC update.
		/// </summary>
		public static void RestoreIfLeft()
		{
			if (!swapped)
				return;
			swapped = false;
			Main.dayTime = savedDay;
			Main.worldSurface = savedSurface;
			Main.maxTilesX = savedMaxX;
			RestoreZones();
		}

		private static void RestoreZones()
		{
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player p = Main.player[i];
				if (!p.active)
					continue;
				p.ZoneJungle = savedZones[i * 5];
				p.ZoneLihzhardTemple = savedZones[i * 5 + 1];
				p.ZoneCorrupt = savedZones[i * 5 + 2];
				p.ZoneCrimson = savedZones[i * 5 + 3];
			}
		}

		public override bool InstancePerEntity => true;

		private static bool NeedsBiomeFix(int type) => type is NPCID.Plantera or NPCID.PlanterasHook or NPCID.PlanterasTentacle
			or NPCID.Golem or NPCID.GolemHead or NPCID.GolemHeadFree or NPCID.GolemFistLeft or NPCID.GolemFistRight
			or NPCID.DukeFishron or NPCID.EaterofWorldsHead or NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail
			or NPCID.BrainofCthulhu or NPCID.Creeper;

		public override bool PreAI(NPC npc)
		{
			RestoreIfLeft();
			if (LevelGlobalNPC.VariantOf(npc) != BossVariant.Arch)
				return true;
			swapped = true;
			savedDay = Main.dayTime;
			// Damar (24 Dec): the Empress fights with her enraged (daytime) moveset; everyone else as at night.
			Main.dayTime = npc.type == NPCID.HallowBoss;
			SurfaceGuard.Check();
			savedSurface = SurfaceGuard.TrueSurface > 0 ? SurfaceGuard.TrueSurface : Main.worldSurface;
			savedMaxX = Main.maxTilesX;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player p = Main.player[i];
				if (!p.active)
					continue;
				savedZones[i * 5] = p.ZoneJungle;
				savedZones[i * 5 + 1] = p.ZoneLihzhardTemple;
				savedZones[i * 5 + 2] = p.ZoneCorrupt;
				savedZones[i * 5 + 3] = p.ZoneCrimson;
			}
			if (NeedsBiomeFix(npc.type))
			{
				for (int i = 0; i < Main.maxPlayers; i++)
				{
					Player p = Main.player[i];
					if (!p.active)
						continue;
					savedZones[i * 5] = p.ZoneJungle;
					savedZones[i * 5 + 1] = p.ZoneLihzhardTemple;
					savedZones[i * 5 + 2] = p.ZoneCorrupt;
					savedZones[i * 5 + 3] = p.ZoneCrimson;
					p.ZoneJungle = p.ZoneLihzhardTemple = p.ZoneCorrupt = p.ZoneCrimson = true;
				}
				Player t = npc.HasPlayerTarget ? Main.player[npc.target] : null;
				if (npc.type == NPCID.DukeFishron)
				{
					// Duke enrages away from the ocean (more than 400 tiles from either edge) or below the surface.
					if (t != null)
					{
						Main.worldSurface = Math.Max(savedSurface, t.position.Y / 16f + 10f);
						Main.maxTilesX = Math.Min(savedMaxX, (int)((t.position.X + 6400f) / 16f));
					}
				}
				else
					Main.worldSurface = 0; // Plantera and Golem enrage above the surface
			}
			return true;
		}

		public override void PostAI(NPC npc)
		{
			if (!swapped)
				return;
			swapped = false;
			Main.dayTime = savedDay;
			if (npc.type == NPCID.HallowBoss && npc.damage >= 9000)
				npc.damage = npc.defDamage; // her enraged contact damage is 9,999: use her normal-form number
			Main.worldSurface = savedSurface;
			Main.maxTilesX = savedMaxX;
			if (NeedsBiomeFix(npc.type))
			{
				for (int i = 0; i < Main.maxPlayers; i++)
				{
					Player p = Main.player[i];
					if (!p.active)
						continue;
					p.ZoneJungle = savedZones[i * 5];
					p.ZoneLihzhardTemple = savedZones[i * 5 + 1];
					p.ZoneCorrupt = savedZones[i * 5 + 2];
					p.ZoneCrimson = savedZones[i * 5 + 3];
				}
			}
		}

		public override void OnKill(NPC npc)
		{
			if (BossRushSystem.Active && (npc.boss || BossVariantSystem.IsEater(npc.type)) && LevelGlobalNPC.VariantOf(npc) == BossVariant.Arch)
				BossRushSystem.OnArchKill();
		}
	}

	/// <summary>
	/// Damar (24 Dec): the Arch Empress fights with her enraged moveset but her normal-form numbers. Her AI sets every
	/// attack to 9,999 damage when enraged, so her projectiles get the damage the mod gives other Arch boss shots.
	/// </summary>
	public class ArchEmpressShots : GlobalProjectile
	{
		public override void OnSpawn(Projectile projectile, Terraria.DataStructures.IEntitySource source)
		{
			if (projectile.damage < 9000 || source is not Terraria.DataStructures.EntitySource_Parent { Entity: NPC npc }
				|| npc.type != NPCID.HallowBoss || LevelGlobalNPC.VariantOf(npc) != BossVariant.Arch)
				return;
			projectile.damage = Arch.ArchUtil.ProjDamage(npc, 0.4f);
		}
	}
}
