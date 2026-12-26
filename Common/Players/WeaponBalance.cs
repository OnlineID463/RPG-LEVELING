using RPGLeveling.Common.Configs;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Players
{
	/// <summary>
	/// Brings the other endgame weapons closer to the Zenith without touching the Zenith itself:
	/// swords whose shots ignore attack speed get part of it back, and a fixed list of weapons hits harder after Moon Lord.
	/// </summary>
	public class WeaponBalance : ModPlayer
	{
		private static LevelingConfig Cfg => ModContent.GetInstance<LevelingConfig>();

		/// <summary>A sword that swings faster with attack speed but, by the game's own rule, doesn't shoot faster.</summary>
		public static bool ShotsIgnoreAttackSpeed(Item item) =>
			item.attackSpeedOnlyAffectsWeaponAnimation && item.shoot > ProjectileID.None && item.pick + item.axe + item.hammer == 0;

		/// <summary>Extra damage after Moon Lord, as a fraction. The Zenith and Star Wrath are left out on purpose.</summary>
		public static float EndgameBoost(int type)
		{
			switch (type)
			{
				case ItemID.Terrarian:
				case ItemID.Meowmere:
				case ItemID.DayBreak:
				case ItemID.SolarEruption:
				case ItemID.TerraBlade:
				case ItemID.SDMG:
				case ItemID.FairyQueenRangedItem: // Eventide
				case ItemID.Phantasm:
				case ItemID.VortexBeater:
				case ItemID.FireworksLauncher: // Celebration
				case ItemID.Celeb2:
					return 0.5f;
				case ItemID.LunarFlareBook:
				case ItemID.LastPrism:
				case ItemID.NebulaArcanum:
				case ItemID.NebulaBlaze:
					return 0.25f;
				default:
					return 0f;
			}
		}

		public override float UseTimeMultiplier(Item item)
		{
			if (Cfg.SwordShotSpeedPercent <= 0 || !ShotsIgnoreAttackSpeed(item))
				return 1f;
			float bonus = Player.GetTotalAttackSpeed(item.DamageType) - 1f;
			return bonus > 0f ? 1f / (1f + bonus * Cfg.SwordShotSpeedPercent / 100f) : 1f;
		}

		public override void ModifyWeaponDamage(Item item, ref StatModifier damage)
		{
			if (Cfg.EndgameWeaponBoost && NPC.downedMoonlord)
				damage *= 1f + EndgameBoost(item.type);
		}

		/// <summary>Last Prism's beams work out their own damage and skip the weapon's, so they get the boost on hit.</summary>
		public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (proj.type == ProjectileID.LastPrismLaser && Cfg.EndgameWeaponBoost && NPC.downedMoonlord)
				modifiers.SourceDamage *= 1f + EndgameBoost(ItemID.LastPrism);
		}
	}
}
