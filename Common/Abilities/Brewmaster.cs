using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>Brewmaster (Damar): your buff potions last 50% longer and are 25% stronger, but only 4 at once.</summary>
	public class BrewmasterPlayer : ModPlayer
	{
		public const int Limit = 4;
		public const float Longer = 0.5f;
		public const float Stronger = 0.25f;

		/// <summary>Buffs from this player's own potions, oldest first. Buffs from other players are never in here.</summary>
		public readonly List<int> Own = new();
		private static HashSet<int> potionBuffs;
		internal static bool QuickBuffing;

		private bool Active => Player.GetModPlayer<AbilityPlayer>().Has(AbilityId.Brewmaster);
		public bool Full => Active && Own.Count >= Limit;

		/// <summary>A buff potion: not food, flasks, healing or mana potions, or anything harmful.</summary>
		public static bool IsBuffPotion(Item item) =>
			item.consumable && item.buffType > 0 && item.buffTime > 0 && item.healLife <= 0 && item.healMana <= 0 && item.createTile < 0
			&& !Main.debuff[item.buffType] && !BuffID.Sets.IsAFlaskBuff[item.buffType] && !BuffID.Sets.IsFedState[item.buffType];

		public static bool IsAnyPotion(Item item) =>
			IsBuffPotion(item) || (item.consumable && (item.healLife > 0 || item.healMana > 0 || (item.buffType > 0 && BuffID.Sets.IsAFlaskBuff[item.buffType])));

		public override void Unload() => potionBuffs = null;

		/// <summary>The player drank this potion, or threw it and was hit by it.</summary>
		public void Drank(Item item)
		{
			if (!IsBuffPotion(item))
				return;
			Own.Remove(item.buffType);
			Own.Add(item.buffType);
			Trim();
		}

		private void Trim()
		{
			while (Active && Own.Count > Limit)
			{
				Player.ClearBuff(Own[0]);
				Own.RemoveAt(0);
			}
		}

		/// <summary>Who gave which buff isn't saved, so potions still running from last time all count as your own.</summary>
		public override void OnEnterWorld()
		{
			if (potionBuffs == null)
			{
				potionBuffs = new HashSet<int>();
				foreach (Item item in ContentSamples.ItemsByType.Values)
					if (IsBuffPotion(item))
						potionBuffs.Add(item.buffType);
			}
			Own.Clear();
			for (int i = 0; i < Player.MaxBuffs; i++)
				if (Player.buffTime[i] > 0 && potionBuffs.Contains(Player.buffType[i]))
					Own.Add(Player.buffType[i]);
		}

		public override void PostUpdateBuffs()
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			Own.RemoveAll(b => !Player.HasBuff(b));
			Trim();
			if (!Active)
				return;
			foreach (int buff in Own)
				switch (buff)
				{
					case BuffID.Ironskin: Player.statDefense += 2; break;
					case BuffID.Regeneration: Player.lifeRegen += 1; break;
					case BuffID.Swiftness: Player.moveSpeed += 0.25f * Stronger; break;
					case BuffID.MagicPower: Player.GetDamage(DamageClass.Magic) += 0.2f * Stronger; break;
					case BuffID.Thorns: Player.thorns += Stronger; break;
					case BuffID.Archery: Player.arrowDamage *= 1f + 0.1f * Stronger; break;
					case BuffID.Mining: Player.pickSpeed -= 0.25f * Stronger; break;
					case BuffID.Builder: Player.tileSpeed += 0.25f * Stronger; Player.wallSpeed += 0.25f * Stronger; break;
					case BuffID.Lifeforce: Player.statLifeMax2 += (int)(Player.statLifeMax * 0.2f * Stronger); break;
					case BuffID.Endurance: Player.endurance += 0.1f * Stronger; break;
					case BuffID.Rage: Player.GetCritChance(DamageClass.Generic) += 10f * Stronger; break;
					case BuffID.Wrath: Player.GetDamage(DamageClass.Generic) += 0.1f * Stronger; break;
					case BuffID.Fishing: Player.fishingSkill += 4; break;
				}
		}

		public override void ModifyLuck(ref float luck)
		{
			if (Active && Own.Contains(BuffID.Lucky))
				luck += Player.luckPotion * 0.1f * Stronger;
		}
	}

	public class BrewmasterItem : GlobalItem
	{
		/// <summary>Quick Buff stops at the limit, so it doesn't waste potions by drinking all of them over each other.</summary>
		public override bool CanUseItem(Item item, Player player) =>
			!(BrewmasterPlayer.QuickBuffing && BrewmasterPlayer.IsBuffPotion(item) && player.GetModPlayer<BrewmasterPlayer>().Full);

		public override void OnCreated(Item item, ItemCreationContext context)
		{
			if (context is RecipeItemCreationContext && !Main.dedServ && !Main.gameMenu && BrewmasterPlayer.IsAnyPotion(item))
				Main.LocalPlayer.GetModPlayer<AbilityPlayer>().Add("potionsCrafted", item.stack);
		}
	}

	public class BrewmasterSystem : ModSystem
	{
		public override void Load() => On_Player.QuickBuff += (orig, self) =>
		{
			BrewmasterPlayer.QuickBuffing = true;
			try { orig(self); }
			finally { BrewmasterPlayer.QuickBuffing = false; }
		};
	}
}
