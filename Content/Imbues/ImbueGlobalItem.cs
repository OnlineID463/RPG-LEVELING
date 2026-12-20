using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using RPGLeveling.Common.Configs;
using RPGLeveling.Common.Players;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Content.Imbues
{
	/// <summary>Gem sockets on weapons, armor and accessories ("socketing" in game).</summary>
	public class ImbueGlobalItem : GlobalItem
	{
		public const int MaxSockets = 3;

		/// <summary>Packed gems (see ImbueData.Pack), 0 = empty.</summary>
		public int[] Sockets = new int[MaxSockets];

		/// <summary>Sockets opened on this item. Every item starts with 1; Socket Chisels open more.</summary>
		public int Unlocked = 1;

		/// <summary>Most sockets any item can have (config "Max sockets per item", up to 3).</summary>
		public static int SocketLimit => Math.Clamp(LevelingConfig.Instance.MaxSocketsPerItem, 1, MaxSockets);

		public override bool InstancePerEntity => true;

		public static bool IsArmor(Item item) => item.headSlot >= 0 || item.bodySlot >= 0 || item.legSlot >= 0;

		public static bool IsWeapon(Item item) =>
			item.damage > 0 && !item.accessory && !IsArmor(item) && item.ammo == AmmoID.None && !item.consumable && item.useStyle != ItemUseStyleID.None;

		public static GearKind KindOf(Item item) =>
			IsWeapon(item) ? GearKind.Weapon : IsArmor(item) ? GearKind.Armor : item.accessory ? GearKind.Accessory : GearKind.None;

		/// <summary>Whether this gem type may go into this item under the current config.</summary>
		public static bool GemFits(ImbueType type, Item item) =>
			!Common.Configs.LevelingConfig.Instance.RestrictGemsByGearType || (ImbueData.Fits(type) & KindOf(item)) != 0;

		public static bool IsGear(Item item) => !item.vanity && (item.accessory || IsArmor(item) || IsWeapon(item));

		public override bool AppliesToEntity(Item item, bool lateInstantiation) => lateInstantiation && IsGear(item);

		/// <summary>Damar (20 Dec): most sockets this item can have, by its rarity. Rarity 0-5 (and grey) 1, 6-9 2,
		/// 10 and up 3; Expert and Master items use their own setting. Never above Max sockets per item.</summary>
		public static int SocketLimitFor(Item item)
		{
			var c = LevelingConfig.Instance;
			int byRarity = item.rare is ItemRarityID.Expert or ItemRarityID.Master ? c.ExpertMasterItemSockets
				: item.rare >= c.ThreeSocketsFromRarity ? 3 : item.rare >= c.TwoSocketsFromRarity ? 2 : 1;
			return Math.Clamp(byRarity, 1, SocketLimit);
		}

		/// <summary>Sockets this item has open right now. Sockets opened past the rarity limit (an item socketed
		/// before 0.2.39) stay closed: gems in them do nothing until removed.</summary>
		public static int SocketCount(Item item) =>
			item.TryGetGlobalItem(out ImbueGlobalItem g) ? Math.Clamp(g.Unlocked, 1, SocketLimitFor(item)) : 1;

		public bool HasType(ImbueType type, int ignoreSlot = -1)
		{
			for (int i = 0; i < Sockets.Length; i++)
				if (i != ignoreSlot && ImbueData.Unpack(Sockets[i], out ImbueType t, out _) && t == type)
					return true;
			return false;
		}

		/// <summary>Adds this item's gems. Gems left in sockets past the item's current count do nothing.</summary>
		/// <param name="summonStaff">A minion or sentry staff: its summon gems (see ImbueData.IsSummonGem) are left out,
		/// because they work on the staff's summons instead. Their curses still count.</param>
		/// <param name="cursesOnly">Only count Cursed gems (a staff whose summons are out but which isn't held).</param>
		public void AddTotals(LevelPlayer lp, Item item, bool summonStaff = false, bool cursesOnly = false)
		{
			int count = SocketCount(item);
			for (int i = 0; i < count && i < Sockets.Length; i++)
				if (ImbueData.Unpack(Sockets[i], out ImbueType type, out int tier))
				{
					if (!cursesOnly && !(summonStaff && ImbueData.IsSummonGem(type)))
						lp.ImbueTotals[(int)type] += ImbueData.Value(type, tier);
					if (ImbueData.IsCursed(tier) && (!cursesOnly || ImbueData.IsSummonGem(type)))
						lp.CursedGems[(int)type]++;
				}
		}

		/// <summary>The total of one gem type socketed in this item's open sockets.</summary>
		public static float GemTotal(Item item, ImbueType type)
		{
			if (item == null || item.IsAir || !item.TryGetGlobalItem(out ImbueGlobalItem g))
				return 0f;
			float sum = 0f;
			int count = SocketCount(item);
			for (int i = 0; i < count && i < g.Sockets.Length; i++)
				if (ImbueData.Unpack(g.Sockets[i], out ImbueType t, out int tier) && t == type)
					sum += ImbueData.Value(t, tier);
			return sum;
		}

		public override void UpdateEquip(Item item, Player player)
		{
			AddTotals(player.GetModPlayer<LevelPlayer>(), item);
		}

		public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
		{
			int count = SocketCount(item);
			int used = Sockets.Take(count).Count(s => s > 0);
			string more = count < SocketLimitFor(item) ? "  (a Socket Chisel opens another)" : "";
			tooltips.Add(new TooltipLine(Mod, "ImbueSockets", $"Gem sockets: {used}/{count}{more}") { OverrideColor = new Color(180, 160, 255) });
			for (int i = 0; i < count; i++)
			{
				if (ImbueData.Unpack(Sockets[i], out ImbueType type, out int tier))
					tooltips.Add(new TooltipLine(Mod, "ImbueSocket" + i, $"  {ImbueData.Name(type)} {ImbueData.Roman(tier)}: {ImbueData.Describe(type, tier)}") { OverrideColor = ImbueData.Color(type) });
				if (ImbueData.Unpack(Sockets[i], out type, out tier) && ImbueData.IsCursed(tier))
					tooltips.Add(new TooltipLine(Mod, "ImbueSocketCurse" + i, $"    Curse: {ImbueData.CurseText(type)}") { OverrideColor = new Color(255, 80, 80) });
			}
			if (IsWeapon(item) && used > 0)
			{
				bool staff = LevelPlayer.IsSummonStaff(item);
				tooltips.Add(new TooltipLine(Mod, "ImbueHeld", staff
					? "  Precision, Ferocity, Edge, Might, Thirst and Impact gems work on this staff's summons while they are out"
					: "  Weapon gems work while the weapon is held") { OverrideColor = Color.Gray });
			}
		}

		/// <summary>
		/// Gear that comes out of a boss Treasure Bag (Expert and Master mode) arrives with a gem already in its
		/// first socket, rolled with the normal gem drop weights from the gem types that fit that item.
		/// The gem can be taken out at a Tinkerer's Workshop and used elsewhere.
		/// </summary>
		public override void OnSpawn(Item item, Terraria.DataStructures.IEntitySource source)
		{
			if (source is not Terraria.DataStructures.EntitySource_ItemOpen open || !ItemID.Sets.BossBag[open.ItemType])
				return;
			if (!LevelingConfig.Instance.BossBagGearComesSocketed || Sockets[0] > 0)
				return;
			ImbueType type = global::RPGLeveling.Common.NPCs.LevelGlobalNPC.RollGemType(t => GemFits(t, item));
			if (!GemFits(type, item))
				return;
			int maxTier = global::RPGLeveling.Common.Progression.MaxImbueTier;
			int tier = Math.Clamp(maxTier - 1 - Main.rand.Next(2), 1, Math.Max(1, maxTier - 1));
			Sockets[0] = ImbueData.Pack(type, tier);
		}

		public override GlobalItem Clone(Item from, Item to)
		{
			var clone = (ImbueGlobalItem)base.Clone(from, to);
			clone.Sockets = (int[])Sockets.Clone();
			return clone;
		}

		public override void SaveData(Item item, TagCompound tag)
		{
			if (Sockets.Any(s => s > 0))
				tag["sockets"] = Sockets;
			if (Unlocked > 1)
				tag["unlocked"] = (byte)Unlocked;
		}

		public override void LoadData(Item item, TagCompound tag)
		{
			Sockets = new int[MaxSockets];
			if (tag.ContainsKey("sockets"))
			{
				int[] saved = tag.GetIntArray("sockets");
				Array.Copy(saved, Sockets, Math.Min(saved.Length, MaxSockets));
			}
			// Items from before socket unlocking keep every socket that already holds a gem.
			int lastUsed = Array.FindLastIndex(Sockets, s => s > 0) + 1;
			Unlocked = Math.Clamp(Math.Max(tag.ContainsKey("unlocked") ? tag.GetByte("unlocked") : 1, lastUsed), 1, MaxSockets);
		}

		public override void NetSend(Item item, BinaryWriter writer)
		{
			writer.Write((byte)Unlocked);
			for (int i = 0; i < MaxSockets; i++)
				writer.Write((short)Sockets[i]);
		}

		public override void NetReceive(Item item, BinaryReader reader)
		{
			Unlocked = reader.ReadByte();
			for (int i = 0; i < MaxSockets; i++)
				Sockets[i] = reader.ReadInt16();
		}
	}

	/// <summary>Healing-received bonus for hearts (potions are left alone on purpose).</summary>
	public class HeartPickupGlobalItem : GlobalItem
	{
		public override bool AppliesToEntity(Item item, bool lateInstantiation) =>
			item.type == ItemID.Heart || item.type == ItemID.CandyApple || item.type == ItemID.CandyCane;

		public override bool OnPickup(Item item, Player player)
		{
			if (player.whoAmI == Main.myPlayer)
			{
				float bonus = player.GetModPlayer<LevelPlayer>().HealingMultiplier - 1f;
				int extra = (int)(20 * bonus);
				if (extra > 0)
					player.Heal(extra);
			}
			return true;
		}
	}
}
