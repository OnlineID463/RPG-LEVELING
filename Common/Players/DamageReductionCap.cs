using RPGLeveling.Common.Configs;
using Terraria;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Players
{
	/// <summary>
	/// Damar (19 Dec): one cap on total damage reduction, mod and vanilla together, so stacked tank builds
	/// can't reach 100% and take 1 damage per hit. Clamped after every hook that adds endurance
	/// (equips, buffs, armour sets, misc effects) and once more just before a hit lands.
	/// </summary>
	public class DamageReductionCap : ModPlayer
	{
		public static float Cap => (LevelingConfig.Instance?.MaxDamageReductionPercent ?? 75) / 100f * global::RPGLeveling.Common.Progression.CurrentCapScale;

		/// <summary>Damar (24 Dec): damage reduction from gems, stats and skill webs together stops at 55% (grown with
		/// progression like the overall cap); abilities, gear, potions and buffs can add more, up to the overall cap.</summary>
		public static float ProgressionCap => (LevelingConfig.Instance?.MaxProgressionDamageReductionPercent ?? 55) / 100f * global::RPGLeveling.Common.Progression.CurrentCapScale;

		/// <summary>Gem, stat and skill web damage reduction gathered this tick, added once (capped) after equips.</summary>
		public float ProgressionDR;
		private bool added;

		public override void ResetEffects()
		{
			ProgressionDR = 0f;
			added = false;
		}

		private void AddProgression()
		{
			if (added)
				return;
			added = true;
			Player.endurance += System.Math.Min(ProgressionDR, ProgressionCap);
		}

		private void Clamp()
		{
			AddProgression();
			float cap = Cap;
			if (cap < 1f && Player.endurance > cap)
				Player.endurance = cap;
		}

		public override void PostUpdateMiscEffects() => Clamp();
		public override void PostUpdateRunSpeeds() => Clamp();
		public override void PostUpdate() => Clamp();
		public override void ModifyHurt(ref Player.HurtModifiers modifiers) => Clamp();
	}
}
