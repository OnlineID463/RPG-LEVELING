using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Bosses
{
	/// <summary>
	/// Damar (24 Dec): some Arch bosses briefly move the world's surface line during their turn (so Plantera, Golem
	/// and Duke Fishron don't enrage). A world saved at that moment kept the moved line, and the surface then read as
	/// deep underground. This keeps the true line: it is saved with the world, used to undo every swap, and a world
	/// whose line was already broken is repaired from its terrain when it loads.
	/// </summary>
	public class SurfaceGuard : ModSystem
	{
		/// <summary>The world's real surface line, or -1 before it is known.</summary>
		public static double TrueSurface = -1;
		private static bool checkedThisWorld;

		public override void OnWorldLoad()
		{
			TrueSurface = -1;
			checkedThisWorld = false;
		}

		public override void OnWorldUnload() => OnWorldLoad();

		public override void SaveWorldData(TagCompound tag)
		{
			if (TrueSurface > 0)
				tag["trueSurface"] = TrueSurface;
		}

		public override void LoadWorldData(TagCompound tag)
		{
			if (tag.ContainsKey("trueSurface"))
				TrueSurface = tag.GetDouble("trueSurface");
		}

		public override void PreUpdateWorld() => Check();

		/// <summary>Once per world, on the server or in single player: settle the true line and repair a broken one.</summary>
		public static void Check()
		{
			if (checkedThisWorld || Main.netMode == NetmodeID.MultiplayerClient)
				return;
			checkedThisWorld = true;
			if (TrueSurface <= 0)
				TrueSurface = Broken(Main.worldSurface) ? FromTerrain() : Main.worldSurface;
			if (Math.Abs(Main.worldSurface - TrueSurface) > 0.5)
			{
				ModContent.GetInstance<RPGLeveling>().Logger.Info($"RPGLeveling: surface line was {Main.worldSurface:0}, restored to {TrueSurface:0}.");
				Main.worldSurface = TrueSurface;
				if (Main.netMode == NetmodeID.Server)
					NetMessage.SendData(MessageID.WorldData);
			}
		}

		/// <summary>A surface line in the top tenth of the world is not a real one.</summary>
		private static bool Broken(double surface) => surface < Main.maxTilesY * 0.1;

		/// <summary>Estimates the surface line from the terrain: just below where the deeper ground starts.</summary>
		private static double FromTerrain()
		{
			var tops = new List<int>();
			for (int x = (int)(Main.maxTilesX * 0.1); x < Main.maxTilesX * 0.9; x += 5)
			{
				for (int y = 40; y < Main.maxTilesY / 2; y++)
				{
					Tile t = Main.tile[x, y];
					if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType])
					{
						tops.Add(y);
						break;
					}
				}
			}
			if (tops.Count == 0)
				return Main.maxTilesY * 0.3;
			tops.Sort();
			double s = tops[(int)(tops.Count * 0.9)] + 5;
			if (Main.rockLayer > s + 10)
				return s;
			return Math.Max(Main.maxTilesY * 0.2, Main.rockLayer - 20);
		}
	}
}
