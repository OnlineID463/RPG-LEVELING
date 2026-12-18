using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Players
{
	/// <summary>
	/// Banners as character progression (Damar, 17 Dec): each character counts its own kills per banner. Reaching the
	/// banner's kill count earns that banner for good: you always have its normal banner buff (no banner needs to be
	/// placed) and get +1.5% XP from those enemies.
	/// </summary>
	public class BannerPlayer : ModPlayer
	{
		public const float XPBonus = 0.015f;

		/// <summary>Kills per banner id (vanilla banner ids, as Item.NPCtoBanner gives them).</summary>
		public Dictionary<int, int> Kills = new();

		public static int KillsNeeded(int banner)
		{
			int item = Item.BannerToItem(banner);
			return item > 0 ? ItemID.Sets.KillsToBanner[item] : 50;
		}

		public int KillsFor(int banner) => Kills.TryGetValue(banner, out int k) ? k : 0;
		public bool Earned(int banner) => banner > 0 && KillsFor(banner) >= KillsNeeded(banner);
		public int EarnedCount => Kills.Count(kv => kv.Value >= KillsNeeded(kv.Key));

		/// <summary>Earned banners the player switched off in the Banners tab (Damar, 18 Dec). Off = no banner buff, no XP bonus.</summary>
		public HashSet<int> Disabled = new();
		/// <summary>Earned and switched on: the banner's effects apply.</summary>
		public bool Active(int banner) => Earned(banner) && !Disabled.Contains(banner);
		public void Toggle(int banner)
		{
			if (!Earned(banner))
				return;
			if (!Disabled.Remove(banner))
				Disabled.Add(banner);
		}

		/// <summary>Called for every kill this player gets credit for (client side).</summary>
		public void CountKill(int npcType)
		{
			int banner = Item.NPCtoBanner(npcType);
			if (banner <= 0)
				return;
			bool had = Earned(banner);
			Kills[banner] = KillsFor(banner) + 1;
			if (!had && Earned(banner) && Player.whoAmI == Main.myPlayer)
			{
				string name = Lang.GetNPCNameValue(Item.BannerToNPC(banner));
				Main.NewText($"Banner earned: {name}. You now always have its banner bonus, plus {XPBonus * 100:0.#}% XP from them.", 255, 214, 64);
			}
		}

		/// <summary>XP multiplier for killing this NPC type.</summary>
		public float XPMultiplier(int npcType) => Active(Item.NPCtoBanner(npcType)) ? 1f + XPBonus : 1f;

		// The banner buff is read from the local scene, which vanilla rescans now and then. Filling it right before the
		// buffs update and again after the player's update, and granting the buff ourselves, keeps the icon steady
		// instead of flashing whenever a rescan cleared it (Damar, 18 Dec).
		public override void PreUpdateBuffs()
		{
			if (ApplyScene())
				Player.AddBuff(BuffID.MonsterBanner, 2, quiet: true);
		}

		public override void PostUpdate() => ApplyScene();

		internal bool ApplyScene()
		{
			if (Player.whoAmI != Main.myPlayer || Main.dedServ || Main.SceneMetrics?.NPCBannerBuff == null)
				return false;
			// Damar (18 Dec): only banners this character earned count, so placed vanilla banners do nothing.
			System.Array.Clear(Main.SceneMetrics.NPCBannerBuff);
			Main.SceneMetrics.hasBanner = false;
			bool any = false;
			foreach (var kv in Kills)
				if (kv.Key > 0 && kv.Key < Main.SceneMetrics.NPCBannerBuff.Length && kv.Value >= KillsNeeded(kv.Key) && !Disabled.Contains(kv.Key))
				{
					Main.SceneMetrics.NPCBannerBuff[kv.Key] = true;
					any = true;
				}
			if (any)
				Main.SceneMetrics.hasBanner = true;
			return any;
		}

		public override void SaveData(TagCompound tag)
		{
			tag["bannerIds"] = Kills.Keys.ToList();
			tag["bannerKills"] = Kills.Values.ToList();
			tag["bannerOff"] = Disabled.ToList();
		}

		public override void LoadData(TagCompound tag)
		{
			Kills = new();
			var ids = tag.GetList<int>("bannerIds");
			var kills = tag.GetList<int>("bannerKills");
			for (int i = 0; i < ids.Count && i < kills.Count; i++)
				Kills[ids[i]] = kills[i];
			Disabled = new HashSet<int>(tag.GetList<int>("bannerOff"));
		}
	}
}

namespace RPGLeveling.Common.Players
{
	/// <summary>Damar (18 Dec): banner items never drop. Banners are earned per character instead (BannerPlayer).</summary>
	public class NoBannerDrops : GlobalItem
	{
		public override void OnSpawn(Item item, Terraria.DataStructures.IEntitySource source)
		{
			if (source is Terraria.DataStructures.EntitySource_Loot { Entity: NPC npc } && npc.BannerID() > 0
				&& item.type == Item.BannerToItem(npc.BannerID()))
				item.TurnToAir();
		}
	}
}

namespace RPGLeveling.Common.Players
{
	/// <summary>Damar (18 Dec): the mob list in the banner buff's tooltip flickered. The game rescans placed banners
	/// between updates and clears the list; the tooltip reads it while drawing. Refill it right before it is drawn.</summary>
	public class BannerBuffTooltip : Terraria.ModLoader.GlobalBuff
	{
		public override void ModifyBuffText(int type, ref string buffName, ref string tip, ref int rare)
		{
			if (type == Terraria.ID.BuffID.MonsterBanner && !Terraria.Main.gameMenu)
				Terraria.Main.LocalPlayer.GetModPlayer<BannerPlayer>().ApplyScene();
		}
	}
}
