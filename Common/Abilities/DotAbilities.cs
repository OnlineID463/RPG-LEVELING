using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>
	/// Virulence (+10% damage-over-time damage) and Lingering Venom (+20% debuff duration), Damar 19 Dec.
	/// The game doesn't record who put a debuff on an enemy, so both use the last player who hit it
	/// (NPC.lastInteraction). Runs where enemy life is decided: single player or the server.
	/// </summary>
	public class DotAbilitiesNPC : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		private readonly int[] lastTime = new int[NPC.maxBuffs];
		private readonly int[] lastType = new int[NPC.maxBuffs];
		private float carry;

		private static AbilityPlayer Owner(NPC npc)
		{
			int p = npc.lastInteraction;
			if (p < 0 || p >= Main.maxPlayers || !Main.player[p].active)
				return null;
			return Main.player[p].GetModPlayer<AbilityPlayer>();
		}

		public override void UpdateLifeRegen(NPC npc, ref int damage)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || npc.lifeRegen >= 0 || npc.friendly)
				return;
			if (Owner(npc)?.Has(AbilityId.Virulence) != true)
				return;
			// lifeRegen counts half-life per second; keep the fraction so small DoTs get the full 10% too.
			float extra = npc.lifeRegen * 0.1f + carry;
			int add = (int)extra;
			carry = extra - add;
			npc.lifeRegen += add;
			if (damage > 0)
				damage = Math.Max(damage, (int)Math.Ceiling(damage * 1.1f));
		}

		public override void PostAI(NPC npc)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || npc.friendly)
				return;
			bool has = Owner(npc)?.Has(AbilityId.LingeringVenom) == true;
			bool changed = false;
			for (int i = 0; i < NPC.maxBuffs; i++)
			{
				int type = npc.buffType[i], time = npc.buffTime[i];
				if (!has)
					break;
				// A debuff that was just put on (new, or refreshed to a longer time) gets 20% more of what was added.
				if (has && type > 0 && Main.debuff[type] && time > 0)
				{
					// Look the debuff up by type: the game packs buff slots together when one runs out.
					int before = 0;
					for (int j = 0; j < NPC.maxBuffs; j++)
						if (lastType[j] == type)
						{
							before = lastTime[j];
							break;
						}
					if (time > before + 1)
					{
						time += (int)((time - before) * 0.2f);
						npc.buffTime[i] = time;
						changed = true;
					}
				}
			}
			for (int i = 0; i < NPC.maxBuffs; i++)
			{
				lastType[i] = npc.buffType[i];
				lastTime[i] = npc.buffTime[i];
			}
			if (changed && Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.NPCBuffs, number: npc.whoAmI);
		}
	}
}
