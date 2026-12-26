using System;
using Microsoft.Xna.Framework;
using RPGLeveling.Common.Configs;
using Terraria;
using Terraria.ID;

namespace RPGLeveling.Common.Bosses.Arch
{
	/// <summary>
	/// Chained attacks (Damar, 25 Dec): from 45% life a Tempered or Arch Tempered boss follows one move straight with
	/// another, 2 in a row, then 3 in a row from 20% life, with a shorter breath in between the lower it gets. The next
	/// move is always a different one if the boss has one ready. Server only; the moves themselves sync as usual.
	/// Left out: the Eater of Worlds (it already does more at once the more it splits) and Prime (its arms already come
	/// one after another; below 45% they come sooner instead).
	/// </summary>
	public partial class ArchMoves
	{
		private const float TripleBelow = 0.2f;
		private const int LinkTimeout = 90, TryTicks = 3;

		private int chainCount, chainWait, chainRest, linkTicks, chainLast = -1;
		private int chainUsed; // bit per cooldown slot already used in this chain

		private static bool Chains(NPC npc) => npc.type is not (NPCID.EaterofWorldsHead or NPCID.SkeletronPrime or NPCID.PrimeCannon
			or NPCID.PrimeLaser or NPCID.PrimeSaw or NPCID.PrimeVice) && ArchUtil.IsArch(npc);

		private static bool ChainLow(NPC npc) => ArchUtil.LifeFrac(npc) * 100f <= LevelingConfig.Instance.ChainAttacksBelowLifePercent;

		private static int ChainMax(NPC npc) => !ChainLow(npc) ? 1 : ArchUtil.LifeFrac(npc) <= TripleBelow ? 3 : 2;

		/// <summary>Breath between chained moves: 0.6 s at 45% life down to 0.3 s at 10% (Tempered a third longer).</summary>
		private static int ChainGap(NPC npc) => ArchUtil.Secs(MathHelper.Lerp(0.6f, 0.3f, ArchUtil.Low(npc, 45f, 10f))
			* (ArchUtil.IsTempered(npc) ? LevelingConfig.Instance.TemperedAttackGapPercent / 100f : 1f));

		private ref int Slot(int i)
		{
			switch (i)
			{
				case 0: return ref cd1;
				case 1: return ref cd2;
				case 2: return ref cd3;
				case 3: return ref cd4;
				default: return ref cd5;
			}
		}

		/// <summary>Runs the boss's own chooser and returns the cooldown slot of the attack it made (-1 = none).</summary>
		private int DecideOnce(NPC npc)
		{
			bool ready = cdReady;
			Span<int> before = stackalloc int[5];
			for (int i = 0; i < 5; i++)
				before[i] = Slot(i);
			byte pair = pairMove;
			Decide(npc);
			if (!ready)
				return -1; // the first cooldowns were just dealt
			int fired = -1;
			for (int i = 0; i < 5; i++)
				if (Slot(i) > before[i])
				{
					chainUsed |= 1 << i;
					fired = i;
				}
			if (pairMove != 0 && pair == 0)
			{
				// Moon Lord's second attack, running alongside, counts as one of the chain.
				chainCount++;
				chainUsed |= 1 << (pairMove == MlWell ? 2 : 0);
			}
			return fired;
		}

		/// <summary>Server, while no move runs: the next move of a chain, the rest after one, or the usual choice.</summary>
		private void DecideOrChain(NPC npc)
		{
			if (!Chains(npc))
			{
				Decide(npc);
				return;
			}
			if (npc.life <= 1 && EmpressHolds(npc))
				chainRest = chainWait = chainCount = 0; // Last Light comes next, straight away
			if (chainRest > 0)
			{
				chainRest--;
				return;
			}
			if (chainCount == 0)
			{
				chainUsed = 0;
				chainLast = DecideOnce(npc);
				if (Move == 0)
					chainCount = 0;
				return;
			}
			if (pairMove != 0)
				return; // Moon Lord: let the second attack finish first
			if (chainWait > 0)
			{
				chainWait--;
				return;
			}

			// Look for a move that can start now: first the ones not used in this chain, then any but the last one.
			if (++linkTicks > LinkTimeout)
			{
				EndChain(npc);
				return;
			}
			bool fresh = linkTicks <= 5 * TryTicks;
			int slot = linkTicks / TryTicks % 5;
			if (slot == chainLast || fresh && (chainUsed & 1 << slot) != 0 || Conflicts(npc, slot))
				return;
			int saved = Slot(slot);
			Slot(slot) = 0;
			int fired = DecideOnce(npc);
			if (fired != slot)
				Slot(slot) = saved;
			if (fired < 0)
				return;
			chainLast = fired;
			if (Move == 0)
				Linked(npc); // an attack that isn't a move, like the Eye's servants or the Wall's Hungry Tether
		}

		/// <summary>Called as each move ends.</summary>
		private void Linked(NPC npc)
		{
			chainCount++;
			linkTicks = 0;
			if (chainCount >= ChainMax(npc))
				EndChain(npc);
			else
				chainWait = ChainGap(npc);
		}

		private void EndChain(NPC npc)
		{
			// A breather after a chain, 1.5 s down to 1 s, in which he only uses his ordinary attacks.
			chainRest = chainCount > 1 ? ArchUtil.Secs(MathHelper.Lerp(1.5f, 1f, ArchUtil.Low(npc, 45f, 10f))) : 0;
			chainCount = 0;
			chainWait = 0;
			linkTicks = 0;
			chainLast = -1;
		}

		/// <summary>Moves that would leave no way out together: Duke's Riptide walls and his Bubble Prison ring.</summary>
		private bool Conflicts(NPC npc, int slot) =>
			npc.type == NPCID.DukeFishron && (slot == 2 && (chainUsed & 2) != 0 || slot == 1 && (chainUsed & 4) != 0);
	}
}
