using RPGLeveling.Common.Players;
using Terraria;
using Terraria.ModLoader;

namespace RPGLeveling.Content.Imbues
{
	/// <summary>Effects of the utility gems (Impact, Delving, Reach, Lure, Fortune). Gem totals come from LevelPlayer.</summary>
	public class UtilityGemPlayer : ModPlayer
	{
		private LevelPlayer LP => Player.GetModPlayer<LevelPlayer>();

		public override void PostUpdateMiscEffects()
		{
			var lp = LP;
			Player.GetKnockback(DamageClass.Generic) += lp.Imbue(ImbueType.Knockback);
			Player.pickSpeed *= 1f - lp.Imbue(ImbueType.MiningSpeed); // lower = faster
			int reach = (int)lp.Imbue(ImbueType.Reach);
			Player.tileRangeX += reach;
			Player.tileRangeY += reach;
			Player.fishingSkill += (int)lp.Imbue(ImbueType.FishingPower);
		}

		public override void ModifyLuck(ref float luck) => luck += LP.Imbue(ImbueType.Luck);
	}
}
