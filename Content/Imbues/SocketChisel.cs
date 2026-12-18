using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Content.Imbues
{
	/// <summary>
	/// Carves a new gem socket into one item. Used like a gem in the Socketing window at a Tinkerer's Workshop:
	/// hold it and left-click an open socket. The Socket Chisel opens the 2nd socket, the Runed Socket Chisel
	/// (after Plantera) the 3rd. Both are crafted at a Demon or Crimson Altar.
	/// </summary>
	public abstract class SocketChiselBase : ModItem
	{
		/// <summary>The socket count this chisel turns into (2 or 3).</summary>
		public abstract int OpensSocket { get; }

		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 5;

		public override void SetDefaults()
		{
			Item.width = 24;
			Item.height = 24;
			Item.maxStack = Item.CommonMaxStack;
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			tooltips.Add(new TooltipLine(Mod, "ChiselHow",
				$"Opens socket {OpensSocket} on an item that has {OpensSocket - 1}") { OverrideColor = new Color(255, 220, 120) });
			tooltips.Add(new TooltipLine(Mod, "ChiselWhere",
				"At a Tinkerer's Workshop, hold it and left-click one of the item's sockets. Gems already in it stay."));
		}
	}

	public class SocketChisel : SocketChiselBase
	{
		public override int OpensSocket => 2;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.rare = ItemRarityID.Orange;
			Item.value = Item.sellPrice(gold: 1);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddRecipeGroup(ImbueRecipes.EvilBars, 8)
				.AddRecipeGroup(ImbueRecipes.EvilScales, 6)
				.AddIngredient(ItemID.FallenStar, 3)
				.AddTile(TileID.DemonAltar)
				.Register();
		}
	}

	public class RunedSocketChisel : SocketChiselBase
	{
		public override int OpensSocket => 3;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.rare = ItemRarityID.Lime;
			Item.value = Item.sellPrice(gold: 10);
		}

		public override void AddRecipes()
		{
			// After Plantera, and costly on purpose so only your best gear gets a 3rd socket.
			CreateRecipe()
				.AddIngredient(ItemID.ChlorophyteBar, 10)
				.AddIngredient(ItemID.Ectoplasm, 10)
				.AddIngredient(ItemID.SoulofMight, 5)
				.AddIngredient(ItemID.SoulofSight, 5)
				.AddIngredient(ItemID.SoulofFright, 5)
				.AddIngredient(ItemID.LifeFruit, 1)
				.AddTile(TileID.DemonAltar)
				.AddCondition(Condition.DownedPlantera)
				.Register();
		}
	}
}
