using Microsoft.Xna.Framework;
using RPGLeveling.Content.Imbues;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace RPGLeveling.Common.UI
{
	/// <summary>
	/// Socketing window, opened by right-clicking a Tinkerer's Workshop. Plain vanilla panel style, like the
	/// Goblin Tinkerer's reforge window. It closes when the player walks away or closes the inventory.
	/// </summary>
	public class ImbueMenu : UIState
	{
		public bool Hovering => Elements.Count > 0 && Elements[0].ContainsPoint(Main.MouseScreen);
		public bool HoveringAt(Microsoft.Xna.Framework.Vector2 p) => Elements.Count > 0 && Elements[0].ContainsPoint(p);

		private GearSlot gearSlot;
		private UIText itemName;
		private UIPanel panel;
		private readonly System.Collections.Generic.List<SocketButton> sockets = new();

		public override void OnInitialize()
		{
			panel = new UIPanel();
			panel.Width.Set(440f, 0f);
			panel.Height.Set(372f, 0f);
			panel.Left.Set(72f, 0f);
			panel.Top.Set(280f, 0f);
			// Damar (19 Dec): solid, so the inventory and gems don't show through the text.
			panel.BackgroundColor = new Color(38, 48, 92);
			panel.BorderColor = new Color(18, 22, 44);
			Append(panel);

			var title = new UIText("Socketing", 0.6f, true);
			panel.Append(title);

			var info = new UIText("Place a weapon, armor piece or accessory:", 0.85f);
			info.Top.Set(36f, 0f);
			panel.Append(info);

			gearSlot = new GearSlot();
			gearSlot.Top.Set(62f, 0f);
			panel.Append(gearSlot);

			itemName = new UIText("", 0.9f);
			itemName.Left.Set(64f, 0f);
			itemName.Top.Set(78f, 0f);
			panel.Append(itemName);

			for (int i = 0; i < ImbueGlobalItem.MaxSockets; i++)
			{
				var socket = new SocketButton(this, i);
				socket.Top.Set(122f + i * 54f, 0f);
				sockets.Add(socket);
			}

			var help = new UIText(
				"Hold a gem and left-click a socket to set it.\n" +
				"Right-click a socket to take its gem out (costs coins).\n" +
				"One gem of each type per item.", 0.75f)
			{ TextColor = Color.LightGray };
			help.Top.Set(290f, 0f);
			panel.Append(help);
		}

		/// <summary>Left edge while a chest is open: past the chest's 10 columns and its button column.</summary>
		private const float ChestOpenLeft = 640f;

		internal Item GearItem => gearSlot.Item;

		public void ReturnGear()
		{
			if (gearSlot == null || gearSlot.Item.IsAir)
				return;
			Player p = Main.LocalPlayer;
			Item leftover = p.GetItem(Main.myPlayer, gearSlot.Item, GetItemSettings.InventoryUIToInventorySettings);
			if (!leftover.IsAir)
				p.QuickSpawnItem(p.GetSource_Misc("RPGLeveling"), leftover, leftover.stack);
			gearSlot.Item = new Item();
		}

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			string name = gearSlot.Item.IsAir ? "(empty)" : $"{gearSlot.Item.Name}: {ImbueGlobalItem.SocketCount(gearSlot.Item)} socket(s)";
			// Damar (19 Dec): long item names overran the panel; shrink the line to fit beside the item slot.
			SocketButton.FitText(itemName, name, 0.9f, panel.GetInnerDimensions().Width - 64f);
			foreach (SocketButton socket in sockets)
			{
				bool show = socket.ShouldShow();
				if (show && socket.Parent == null)
					panel.Append(socket);
				else if (!show && socket.Parent != null)
					socket.Remove();
			}
			// Damar (19 Dec): the chest and this window can be open together. With a chest open, the window moves to
			// the right of the chest's buttons (Loot All, Deposit All...) instead of sitting on the chest's slots.
			float left = Main.LocalPlayer.chest != -1 ? ChestOpenLeft : 72f;
			if (panel.Left.Pixels != left)
			{
				panel.Left.Set(left, 0f);
				Recalculate();
			}
			if (Elements[0].ContainsPoint(Main.MouseScreen))
				Main.LocalPlayer.mouseInterface = true;
		}
	}

	/// <summary>Right-clicking a Tinkerer's Workshop opens the socketing window.</summary>
	public class TinkererImbueTile : GlobalTile
	{
		public override void MouseOver(int i, int j, int type)
		{
			if (type != TileID.TinkerersWorkbench)
				return;
			Player p = Main.LocalPlayer;
			p.noThrow = 2;
			p.cursorItemIconEnabled = true;
			p.cursorItemIconID = ItemID.TinkerersWorkshop;
		}

		public override void RightClick(int i, int j, int type)
		{
			if (type != TileID.TinkerersWorkbench)
				return;
			// Gems drop from the start, but socketing only opens once the Goblin Army has been beaten.
			// Gear from Treasure Bags still arrives with its gem socketed, and that gem works.
			if (Common.Configs.LevelingConfig.Instance.SocketingNeedsGoblinArmy && !NPC.downedGoblins)
			{
				Main.NewText("Socketing unlocks once the Goblin Army has been defeated.", 255, 200, 100);
				return;
			}
			Systems.LevelingUISystemAccess.OpenImbue(i, j);
		}
	}
}
