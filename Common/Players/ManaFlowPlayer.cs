using System;
using RPGLeveling.Common.Abilities;
using RPGLeveling.Common.Configs;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Players
{
	/// <summary>
	/// The Mana Flow ability (Damar: an ability since 26 Dec, for every player before that): after you stop casting, once your mana starts coming back, it comes back
	/// twice as fast for 2 seconds; Mana Sickness is 25% shorter. Mana regained by regen this tick is added again (times
	/// the extra %), so it follows vanilla regen exactly, mana regen gear included.
	/// </summary>
	public class ManaFlowPlayer : ModPlayer
	{
		private int manaBefore;
		private int flowTicks;
		private bool waitingForRegen;
		private int lastSickness;
		private float extraCarry;

		private static LevelingConfig Cfg => LevelingConfig.Instance;

		private bool Active => Player.GetModPlayer<AbilityPlayer>().Has(AbilityId.ManaFlow);

		public override void PreUpdate() => manaBefore = Player.statMana;

		public override void PreUpdateBuffs()
		{
			// Shorten each new or refreshed Mana Sickness.
			int i = Player.FindBuffIndex(BuffID.ManaSickness);
			int now = i >= 0 ? Player.buffTime[i] : 0;
			if (i >= 0 && now > lastSickness + 1 && Cfg.ManaSicknessShorterPercent > 0 && Player.whoAmI == Main.myPlayer && Active)
			{
				int added = now - lastSickness;
				now = lastSickness + Math.Max(1, added * (100 - Cfg.ManaSicknessShorterPercent) / 100);
				Player.buffTime[i] = now;
			}
			lastSickness = now;
		}

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			if (Cfg.ManaFlowExtraRegenPercent <= 0 || !Active)
			{
				waitingForRegen = false;
				flowTicks = 0;
				extraCarry = 0f;
				return;
			}
			bool casting = Player.itemAnimation > 0 && Player.HeldItem.mana > 0;
			if (casting)
			{
				waitingForRegen = true;
				flowTicks = 0;
				return;
			}
			int gained = Player.statMana - manaBefore;
			if (waitingForRegen && Player.manaRegenDelay <= 0 && gained > 0)
			{
				waitingForRegen = false;
				flowTicks = (int)(Cfg.ManaFlowSeconds * 60f);
			}
			if (flowTicks <= 0)
				return;
			flowTicks--;
			if (gained <= 0 || Player.statMana >= Player.statManaMax2)
				return;
			extraCarry += gained * Cfg.ManaFlowExtraRegenPercent / 100f;
			int add = (int)extraCarry;
			extraCarry -= add;
			Player.statMana = Math.Min(Player.statManaMax2, Player.statMana + add);
		}
	}
}
