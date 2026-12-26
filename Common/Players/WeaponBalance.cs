using RPGLeveling.Common.Configs;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Players
{
	/// <summary>Swords whose shots ignore attack speed get part of it back. No weapon's damage is changed here (Damar's call).</summary>
	public class WeaponBalance : ModPlayer
	{
		private static LevelingConfig Cfg => ModContent.GetInstance<LevelingConfig>();

		/// <summary>A sword that swings faster with attack speed but, by the game's own rule, doesn't shoot faster. Star Wrath keeps that rule (Damar's call).</summary>
		public static bool ShotsIgnoreAttackSpeed(Item item) =>
			item.type != ItemID.StarWrath && item.attackSpeedOnlyAffectsWeaponAnimation && item.shoot > ProjectileID.None && item.pick + item.axe + item.hammer == 0;

		public override float UseTimeMultiplier(Item item)
		{
			if (Cfg.SwordShotSpeedPercent <= 0 || !ShotsIgnoreAttackSpeed(item))
				return 1f;
			float bonus = Player.GetTotalAttackSpeed(item.DamageType) - 1f;
			return bonus > 0f ? 1f / (1f + bonus * Cfg.SwordShotSpeedPercent / 100f) : 1f;
		}
	}
}
