using System;
using Terraria;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>
	/// Slipstream (Damar, 24 Dec): each crit you land adds 0.6% chance to dodge the next hit, up to 10 stacks (6%).
	/// A dodge from it clears the stacks. Also counts crits for its unlock.
	/// </summary>
	public class SlipstreamPlayer : ModPlayer
	{
		public const int MaxStacks = 10;
		public const float PerStack = 0.006f;
		public int Stacks { get; private set; }

		private AbilityPlayer AP => Player.GetModPlayer<AbilityPlayer>();

		private void Crit()
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			AP.Add("crits");
			if (AP.Has(AbilityId.Slipstream))
				Stacks = Math.Min(MaxStacks, Stacks + 1);
		}

		public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (hit.Crit)
				Crit();
		}

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (hit.Crit)
				Crit();
		}

		public override void PostUpdateEquips()
		{
			if (!AP.Has(AbilityId.Slipstream))
				Stacks = 0;
		}

		public override bool FreeDodge(Player.HurtInfo info)
		{
			if (Stacks <= 0 || Player.whoAmI != Main.myPlayer || Main.rand.NextFloat() >= Stacks * PerStack)
				return false;
			Stacks = 0;
			Player.SetImmuneTimeForAllTypes(Player.longInvince ? 120 : 80);
			Player.NinjaDodge();
			return true;
		}
	}
}
