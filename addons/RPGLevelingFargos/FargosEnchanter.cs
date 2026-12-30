using System;
using System.Collections.Generic;
using System.Reflection;
using RPGLeveling.Common.Abilities;
using Terraria;
using Terraria.ModLoader;

namespace RPGLevelingFargos
{
	/// <summary>
	/// Which Enchantments an accessory holds: itself, everything in a Force, and every Force in the Soul of Terraria, which the
	/// Soul of Eternity holds in turn. The other Souls are made from other things.
	/// </summary>
	public static class FargosEnchantments
	{
		private const string Accessories = "FargowiltasSouls.Content.Items.Accessories.";

		private static readonly Dictionary<int, int[]> inside = new();

		public static bool Find(Mod souls)
		{
			const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
			inside.Clear();
			Type enchant = souls.Code.GetType(Accessories + "Enchantments.BaseEnchant");
			if (enchant == null || souls.Code.GetType(Accessories + "Forces.BaseForce")?.GetField("Enchants", any)?.GetValue(null) is not Dictionary<int, int[]> forces)
				return false;
			foreach (ModItem item in souls.GetContent<ModItem>())
				if (enchant.IsInstanceOfType(item))
					inside[item.Type] = new[] { item.Type };
			if (inside.Count == 0)
				return false;
			foreach ((int force, int[] enchantments) in forces)
				inside[force] = enchantments;

			if (souls.Code.GetType(Accessories + "Souls.TerrariaSoul")?.GetField("Forces", any)?.GetValue(null) is IEnumerable<int> all)
			{
				var everything = new HashSet<int>();
				foreach (int force in all)
					if (forces.TryGetValue(force, out int[] enchantments))
						everything.UnionWith(enchantments);
				foreach (string soul in new[] { "TerrariaSoul", "EternitySoul" })
					if (souls.TryFind(soul, out ModItem item))
						inside[item.Type] = new List<int>(everything).ToArray();
			}
			return true;
		}

		public static bool In(int accessory, out int[] enchantments) => inside.TryGetValue(accessory, out enchantments);

		public static void Clear() => inside.Clear();
	}

	/// <summary>Enchanter (Damar, 30 Dec: "have enchantments and forces count", "if souls have the same concept include them too").</summary>
	public class EnchanterPlayer : ModPlayer
	{
		public const float PerEnchantment = 0.015f;
		public const int MostEnchantments = 8;

		private readonly HashSet<int> worn = new(); // an Enchantment worn next to a Force that holds it counts once

		public override void ResetEffects() => worn.Clear();

		public void Wear(int[] enchantments) => worn.UnionWith(enchantments);

		public override void PostUpdateEquips()
		{
			if (worn.Count > 0 && FargosExtras.Enchanter is AbilityId id && AbilityPlayer.Has(Player, id))
				Player.GetDamage(DamageClass.Generic) += PerEnchantment * Math.Min(worn.Count, MostEnchantments);
		}
	}

	/// <summary>Sees every working accessory, whichever slot it's in.</summary>
	public class EnchanterItem : GlobalItem
	{
		public override void UpdateAccessory(Item item, Player player, bool hideVisual)
		{
			if (FargosEnchantments.In(item.type, out int[] enchantments))
				player.GetModPlayer<EnchanterPlayer>().Wear(enchantments);
		}
	}
}
