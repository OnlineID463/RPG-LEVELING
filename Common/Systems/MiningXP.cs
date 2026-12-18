using System;
using System.Collections.Generic;
using RPGLeveling.Common.Configs;
using RPGLeveling.Common.Players;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Systems
{
	/// <summary>
	/// XP for mining ores and gems. Much smaller than combat XP: each ore gives a fixed amount by rarity, and the
	/// closer you are to your current level cap the less it gives, so mining can't carry you up to a boss gate.
	/// </summary>
	public class MiningXPTile : GlobalTile
	{
		/// <summary>Ore and gem rarity: XP per block before the config multiplier and the level-cap falloff.</summary>
		public static float OreValue(int type) => type switch
		{
			TileID.Copper or TileID.Tin => 1f,
			TileID.Iron or TileID.Lead => 1.5f,
			TileID.Silver or TileID.Tungsten => 2f,
			TileID.Gold or TileID.Platinum => 3f,
			TileID.Amethyst => 2f,
			TileID.Topaz => 2.5f,
			TileID.Sapphire => 3f,
			TileID.Emerald => 3.5f,
			TileID.Ruby => 4f,
			TileID.Diamond => 5f,
			TileID.Meteorite => 4f,
			TileID.Demonite or TileID.Crimtane => 5f,
			TileID.Hellstone => 7f,
			TileID.Cobalt or TileID.Palladium => 9f,
			TileID.Mythril or TileID.Orichalcum => 11f,
			TileID.Adamantite or TileID.Titanium => 14f,
			TileID.Chlorophyte => 18f,
			TileID.LunarOre => 25f,
			_ => 0f,
		};

		/// <summary>Ore blocks the player placed this session: mining them again gives nothing.</summary>
		internal static readonly HashSet<(int, int)> Placed = new();

		public override void KillTile(int i, int j, int type, ref bool fail, ref bool effectOnly, ref bool noItem)
		{
			if (fail || effectOnly || Main.netMode == NetmodeID.Server || !LevelingConfig.Instance.EnableMiningXP)
				return;
			float value = OreValue(type);
			if (value <= 0f)
				return;
			if (Placed.Remove((i, j)))
				return;

			// Only the local player's own mining counts: they must be swinging a pickaxe or drill at this tile.
			Player p = Main.LocalPlayer;
			if (p.dead || p.HeldItem.pick <= 0 || p.itemAnimation <= 0 || Player.tileTargetX != i || Player.tileTargetY != j)
				return;

			p.GetModPlayer<LevelPlayer>().GainMiningXP(value * LevelingConfig.Instance.MiningXPPerOreValue);
		}
	}

	/// <summary>Remembers ore the local player places, so placing and re-mining ore can't farm XP.</summary>
	public class MiningPlacementTracker : ModPlayer
	{
		public override void PostItemCheck()
		{
			if (Player.whoAmI != Main.myPlayer || Player.itemAnimation <= 0)
				return;
			int create = Player.HeldItem.createTile;
			if (create < 0 || MiningXPTile.OreValue(create) <= 0f)
				return;
			int x = Player.tileTargetX, y = Player.tileTargetY;
			if (WorldGen.InWorld(x, y) && Main.tile[x, y].HasTile && Main.tile[x, y].TileType == create)
				MiningXPTile.Placed.Add((x, y));
		}

		public override void OnEnterWorld() => MiningXPTile.Placed.Clear();
	}
}
