using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using RPGLeveling.Common.Configs;
using RPGLeveling.Common.Players;
using RPGLeveling.Content.Imbues;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Quests
{
	/// <summary>One quest on a player's board. Done and abandoned quests keep their slot until the next dawn.</summary>
	public class ActiveQuest
	{
		public QuestDef Def;
		public int Progress;
		public bool Done, Abandoned, Announced;
		/// <summary>Shown on the tracker under the map (Damar, 29 Dec).</summary>
		public bool Tracked;
		/// <summary>Damar (23 Dec): quests are offers until picked up at the Guide; only accepted ones count and show in the Journal.</summary>
		public bool Accepted;
		/// <summary>Damar (25 Dec): the Guide passes this offer on today. Every offer can be picked up from the NPC who made it.</summary>
		public bool AtGuide;
		public readonly int Order = Main.rand?.Next() ?? 0; // the order the Guide brings them up in
		public readonly HashSet<int> Seen = new(); // NPC types already counted (Bestiary quests)

		public bool Open => !Done && !Abandoned;
		public bool Offered => Open && !Accepted;
		public bool Active => Open && Accepted;
	}

	/// <summary>Damar (23 Dec): the Guide passes on requests from the town's NPCs, like the Angler's quests. Slots grow
	/// with the NPCs that have moved in, the board refreshes at dawn, Hard quests also give a gem. Saved per character.
	/// Damar (25 Dec): every NPC in the world offers one quest of their own a day. The Guide has his own, plus a random
	/// pick of the others' (as many as there are free slots). The board holds all of these offers; slots limit how many
	/// can be accepted.</summary>
	public class QuestPlayer : ModPlayer
	{
		private static LevelingConfig Cfg => LevelingConfig.Instance;

		public readonly List<ActiveQuest> Board = new();
		public int TotalCompleted;
		/// <summary>Goes up whenever the board changes, so the Journal knows to rebuild.</summary>
		public int Version;
		/// <summary>Which open quest the Guide shows next.</summary>
		public int GuideIndex;
		/// <summary>The offer being shown right now by the NPC in PendingNpc: Accept and Decline show while it's set.</summary>
		public ActiveQuest PendingOffer;
		public int PendingNpc = -1;

		// Damar (23 Dec): a hidden streak per NPC. Finishing one of their quests on consecutive days raises the rewards
		// from them: +10% per day after the first, up to +50%. Missing a day starts it over. Days count dawns you play through.
		public int Day;
		private readonly Dictionary<int, (int lastDay, int streak)> streaks = new();
		public const float StreakStep = 0.10f;
		public const int StreakMaxDays = 6;

		private static int StreakKey(QuestDef q) => q.Asker;

		/// <summary>The streak a hand-in today would make for this NPC.</summary>
		private int StreakIfDoneToday(QuestDef q)
		{
			if (!streaks.TryGetValue(StreakKey(q), out var s))
				return 1;
			if (s.lastDay == Day) return s.streak;
			if (s.lastDay == Day - 1) return s.streak + 1;
			return 1;
		}

		public static float StreakBonus(int streak) => StreakStep * (Math.Clamp(streak, 1, StreakMaxDays) - 1);

		private bool wasDay = true;
		private int tick;

		public static bool Enabled => Cfg.EnableQuests;

		// ---------- Quest chains ----------

		/// <summary>Finished steps per chain, saved per character.</summary>
		private readonly Dictionary<string, int> chainSteps = new();

		public int StepsDone(string chainId) => chainSteps.TryGetValue(chainId, out int n) ? n : 0;

		public int StepsDone(QuestChain c) => chainSteps.TryGetValue(c.Id, out int n) ? Math.Min(n, c.Steps.Count) : 0;

		/// <summary>The chain's next step, or null when it's finished.</summary>
		public QuestDef NextStep(QuestChain c) => StepsDone(c) < c.Steps.Count ? c.Steps[StepsDone(c)] : null;

		/// <summary>One roll per chain and day, so reloading doesn't reroll it.</summary>
		private bool OpensToday(QuestChain c)
		{
			int seed = Day * 7919 + Main.worldID;
			foreach (char ch in c.Id)
				seed = unchecked(seed * 31 + ch);
			return new Terraria.Utilities.UnifiedRandom(seed).NextFloat() < QuestChains.OpenChance;
		}

		/// <summary>What the next step is waiting for, in words. Empty when the chain is finished.</summary>
		public string Waiting(QuestChain c)
		{
			var next = NextStep(c);
			if (next == null)
				return "";
			if (!next.StageMet)
				return $"The story goes on once {QuestChains.StageText(next.Stage)}.";
			if (Player.GetModPlayer<LevelPlayer>().Level < next.LevelNeeded)
				return $"The story goes on at level {next.LevelNeeded}.";
			return $"The story goes on at dawn: ask {RequesterName(next)}.";
		}

		// ---------- Slots and requesters ----------

		public static bool MovedIn(NPC n) => n.active && n.townNPC && (n.type == NPCID.Guide || !n.homeless);

		/// <summary>Anyone in the world can ask for something, housed or not (the Travelling Merchant never has a house).</summary>
		public static bool InWorld(NPC n) => n.active && n.townNPC;

		public static int MovedInCount()
		{
			int c = 0;
			for (int i = 0; i < Main.maxNPCs; i++)
				if (MovedIn(Main.npc[i]) && Main.npc[i].type != NPCID.OldMan && Main.npc[i].type != NPCID.TravellingMerchant)
					c++;
			return c;
		}

		public static int SlotCount() => Math.Clamp(Cfg.QuestSlotsBase + MovedInCount() / Math.Max(1, Cfg.QuestNPCsPerSlot), 0, Cfg.QuestMaxSlots);

		/// <summary>NPCs needed for the next slot, or 0 at the most.</summary>
		public static int NPCsForNextSlot()
		{
			int slots = SlotCount();
			if (slots >= Cfg.QuestMaxSlots)
				return 0;
			return (slots - Cfg.QuestSlotsBase + 1) * Math.Max(1, Cfg.QuestNPCsPerSlot);
		}

		/// <summary>Accepted quests, with today's finished and abandoned ones: they hold their slot until dawn.</summary>
		public int SlotsUsed => Board.Count(a => a.Accepted);
		public int FreeSlots => Math.Max(0, SlotCount() - SlotsUsed);

		/// <summary>The NPC that stands behind a quest: the first of its requesters in the world.</summary>
		public static NPC Requester(QuestDef q)
		{
			for (int i = 0; i < Main.maxNPCs; i++)
				if (InWorld(Main.npc[i]) && q.Requesters.Contains(Main.npc[i].type))
					return Main.npc[i];
			return null;
		}

		public static int RequesterType(QuestDef q) => Requester(q)?.type ?? q.Requesters[0];

		/// <summary>"Wanda the Nurse", or just the role when nobody of that kind is here now.</summary>
		public static string RequesterName(QuestDef q)
		{
			NPC n = Requester(q);
			string role = Lang.GetNPCNameValue(n?.type ?? q.Requesters[0]);
			if (n == null)
				return "the " + role;
			string given = n.GivenName;
			return string.IsNullOrEmpty(given) || given == role ? "the " + role : $"{given} the {role}";
		}

		private bool Available(QuestDef q) => q.StageMet && Player.GetModPlayer<LevelPlayer>().Level >= q.LevelNeeded;

		/// <summary>What this NPC has for the player: their open quest or offer, or null.</summary>
		public ActiveQuest From(NPC npc) => Board.FirstOrDefault(a => a.Open && a.Def.Requesters.Contains(npc.type));

		/// <summary>The offers the Guide can bring up now, in a random order. An NPC who has left takes their offer along.</summary>
		public List<ActiveQuest> GuideOffers() => Board.Where(a => a.Offered && a.AtGuide && Requester(a.Def) != null).OrderBy(a => a.Order).ToList();

		public void Accept(ActiveQuest a)
		{
			a.Accepted = true;
			a.Progress = 0; // kills and places count from when it's picked up
			a.Seen.Clear();
			a.Announced = false;
			if (PendingOffer == a)
				PendingOffer = null;
			Version++;
			QuestParty.OnAccept(a.Def);
		}

		// ---------- Board upkeep ----------

		/// <summary>Gives every NPC in the world without a quest today a new one to offer, and the Guide his pick of them.
		/// Done and abandoned quests stay until dawn, so an NPC asks once a day.</summary>
		public void Fill()
		{
			if (!Enabled || Main.gameMenu)
				return;
			// An offer to beat a boss is void once somebody has beaten it.
			bool changed = Board.RemoveAll(a => a.Offered && !a.Def.StageMet) > 0;

			var present = new HashSet<int>();
			for (int i = 0; i < Main.maxNPCs; i++)
				if (InWorld(Main.npc[i]))
					present.Add(Main.npc[i].type);
			var busy = Board.Select(a => a.Def.Asker).ToHashSet();
			// Quest chains first: a story that has begun goes on as soon as it can, a new one begins on some days.
			foreach (var c in QuestChains.All)
			{
				var next = NextStep(c);
				if (next == null || busy.Contains(c.Asker) || !c.Requesters.Any(present.Contains) || !Available(next) || next.Step == 0 && !OpensToday(c))
					continue;
				Board.Add(new ActiveQuest { Def = next, AtGuide = c.Asker == NPCID.Guide });
				busy.Add(c.Asker);
				changed = true;
			}
			foreach (var asker in QuestData.All.Where(q => !busy.Contains(q.Asker) && q.Requesters.Any(present.Contains) && Available(q)).GroupBy(q => q.Asker))
			{
				var pool = asker.ToList();
				Board.Add(new ActiveQuest { Def = pool[Main.rand.Next(pool.Count)], AtGuide = asker.Key == NPCID.Guide });
				changed = true;
			}

			// The Guide's pick of the others' requests: one for every free slot.
			int picks = GuideOffers().Count(a => a.Def.Asker != NPCID.Guide);
			for (int free = FreeSlots; picks < free; picks++)
			{
				var pool = Board.Where(a => a.Offered && !a.AtGuide && Requester(a.Def) != null).ToList();
				if (pool.Count == 0)
					break;
				// Damar: the Guide always has at least one Easy quest, if anyone does.
				if (!Board.Any(a => a.Open && (a.Accepted || a.AtGuide) && !a.Def.Hard) && pool.Any(a => !a.Def.Hard))
					pool.RemoveAll(a => a.Def.Hard);
				pool[Main.rand.Next(pool.Count)].AtGuide = true;
				changed = true;
			}
			if (changed)
				Version++;
		}

		/// <summary>Dawn: finished and abandoned quests, and offers nobody picked up, make room for new ones; one-night quests start over.</summary>
		public void NewDay()
		{
			Day++;
			Board.RemoveAll(a => !a.Active);
			PendingOffer = null;
			foreach (var a in Board)
				if ((a.Def.Rule & KillRule.OneNight) != 0)
					a.Progress = 0;
			Version++;
			Fill();
		}

		public override void OnEnterWorld()
		{
			// Quests finished before People Person existed count toward its unlock.
			var ap = Player.GetModPlayer<Abilities.AbilityPlayer>();
			if (ap.Count("questsDone") < TotalCompleted)
				ap.Add("questsDone", TotalCompleted - ap.Count("questsDone"));
			wasDay = Main.dayTime;
			Board.RemoveAll(a => a.Def == null);
			Fill();
		}

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer || Main.netMode == NetmodeID.Server || !Enabled)
				return;
			if (Main.dayTime && !wasDay)
				NewDay();
			wasDay = Main.dayTime;
			if (PendingOffer != null && Player.talkNPC != PendingNpc)
				PendingOffer = null;

			if (++tick % 20 != 0)
				return;
			foreach (var a in Board)
			{
				if (!a.Active)
					continue;
				if (a.Def.Kind == QuestKind.Explore)
				{
					int mask = a.Def.ReachMask(Player);
					if ((a.Progress | mask) != a.Progress)
					{
						a.Progress |= mask;
						if (Progress(a).have < a.Def.Count)
							Main.NewText($"{a.Def.Name}: {a.Def.Objective} ({Progress(a).have}/{a.Def.Count})", new Color(226, 184, 90));
					}
				}
				bool ready = IsReady(a);
				if (ready && !a.Announced)
				{
					a.Announced = true;
					Main.NewText($"Quest ready: {a.Def.Name}. Hand it in to {HandInTo(a.Def)}.", new Color(150, 255, 120));
				}
				else if (!ready)
					a.Announced = false;
			}
			if (tick % 300 == 0)
				Fill(); // new slots open as NPCs move in
		}

		// ---------- Progress ----------

		/// <summary>Kill credit from the server (or the local game in single player).</summary>
		public void OnKillCredit(int npcType, int flags = 0)
		{
			if (!Enabled)
				return;
			bool changed = false;
			foreach (var a in Board)
			{
				var q = a.Def;
				if (!a.Active || q.Kind != QuestKind.Kill || a.Progress >= q.Count)
					continue;
				// The Eater of Worlds counts when its last segment dies (credit flag 4), the Brain of Cthulhu likewise.
				bool match = q.EvilBoss ? (flags & 4) != 0 || npcType == NPCID.BrainofCthulhu : q.KillMatch(npcType, Player);
				if (!match)
					continue;
				KillRule r = q.Rule;
				if ((r & KillRule.Night) != 0 && Main.dayTime) continue;
				if ((r & KillRule.OneNight) != 0 && Main.dayTime) continue;
				if ((r & KillRule.BelowHalfLife) != 0 && Player.statLife >= Player.statLifeMax2 / 2) continue;
				if ((r & KillRule.WithGun) != 0 && !QuestData.HoldsGun(Player)) continue;
				if ((r & KillRule.WithExplosive) != 0 && !QuestData.HoldsExplosive(Player)) continue;
				if ((r & KillRule.Party) != 0 && !BirthdayParty.PartyIsUp) continue;
				if ((r & KillRule.BloodMoon) != 0 && !Main.bloodMoon) continue;
				if ((r & KillRule.NoPotion) != 0 && !Main.hardMode) continue;
				if ((r & KillRule.NewBestiary) != 0)
				{
					if (a.Seen.Contains(npcType) || !FirstKill(npcType))
						continue;
					a.Seen.Add(npcType);
				}
				a.Progress++;
				changed = true;
			}
			if (changed)
				Version++;
		}

		/// <summary>True if the Bestiary had no kill of this enemy before this one.</summary>
		private static bool FirstKill(int npcType)
		{
			if (!ContentSamples.NpcBestiaryCreditIdsByNpcNetIds.TryGetValue(npcType, out string id))
				return false;
			return Main.BestiaryTracker.Kills.GetKillCount(id) <= 1;
		}

		/// <summary>Drinking a healing potion restarts the "no potions" quests.</summary>
		public void OnHealingPotion()
		{
			foreach (var a in Board)
				if (a.Active && (a.Def.Rule & KillRule.NoPotion) != 0 && a.Progress > 0)
				{
					a.Progress = 0;
					Main.NewText($"Quest progress reset: {a.Def.Name}", new Color(230, 110, 90));
					Version++;
				}
		}

		private static string HandInTo(QuestDef q) => q.Asker == NPCID.Guide || Requester(q) == null ? "the Guide" : $"{RequesterName(q)} or the Guide";

		private int CountItems(int[] types)
		{
			int n = 0;
			for (int i = 0; i < 58; i++)
			{
				Item it = Player.inventory[i];
				if (!it.IsAir && types.Contains(it.type))
					n += it.stack;
			}
			return n;
		}

		/// <summary>How far along a quest is: have / need, and a short line for fetch quests.</summary>
		public (int have, int need, string detail) Progress(ActiveQuest a)
		{
			var q = a.Def;
			if (q.Kind == QuestKind.Kill)
				return (Math.Min(a.Progress, q.Count), q.Count, null);
			if (q.Kind == QuestKind.Explore)
				return (Math.Min(System.Numerics.BitOperations.PopCount((uint)a.Progress), q.Count), q.Count, null);
			if (q.CoinCost > 0)
			{
				long coins = CoinsInInventory();
				return ((int)Math.Min(coins, q.CoinCost), q.CoinCost, $"{CoinText(Math.Min(coins, q.CoinCost))} / {CoinText(q.CoinCost)}");
			}
			// Fetch: the option closest to done.
			(int have, int need, string detail) best = (0, 1, "");
			float bestFrac = -1f;
			foreach (var option in q.Options)
			{
				if (option.Count == 0)
					continue;
				int have = 0, need = 0;
				var parts = new List<string>();
				foreach (var (items, count, name) in option)
				{
					int h = Math.Min(CountItems(items), count);
					have += h;
					need += count;
					parts.Add($"{name} {h}/{count}");
				}
				float frac = have / (float)need;
				if (frac > bestFrac)
				{
					bestFrac = frac;
					best = (have, need, string.Join(", ", parts));
				}
			}
			return best;
		}

		private long CoinsInInventory()
		{
			long total = 0;
			for (int i = 0; i < 58; i++)
			{
				Item it = Player.inventory[i];
				if (it.IsACoin)
					total += (long)it.value / 5 * it.stack;
			}
			return total;
		}

		public bool IsReady(ActiveQuest a)
		{
			if (!a.Active)
				return false;
			var (have, need, _) = Progress(a);
			return have >= need;
		}

		// ---------- Handing in ----------

		/// <summary>The line for a lucky extra in the last finished chain, or null.</summary>
		public string LuckSaid;

		/// <summary>Takes the items, pays the reward and marks the quest done. Returns the reward text.</summary>
		public string HandIn(ActiveQuest a)
		{
			var q = a.Def;
			taken.Clear();
			if (q.Kind == QuestKind.Fetch)
			{
				if (q.CoinCost > 0)
					Player.BuyItem(q.CoinCost);
				else
				{
					var option = q.Options.First(o => o.Count > 0 && o.All(r => CountItems(r.Items) >= r.Count));
					foreach (var (items, count, _) in option)
						Take(items, count);
				}
			}
			a.Done = true;
			TotalCompleted++;
			Version++;
			Player.GetModPlayer<Abilities.AbilityPlayer>().Add("questsDone");
			int streak = StreakIfDoneToday(q);
			streaks[StreakKey(q)] = (Day, streak);
			Player.GetModPlayer<Secrets.SecretPlayer>().OnQuestStreak(RequesterType(q), streak);
			string reward = PayReward(q, 1f + StreakBonus(streak));
			if (q.Chain != null && q.Step >= StepsDone(q.Chain))
			{
				chainSteps[q.Chain.Id] = q.Step + 1;
				if (q.LastStep)
				{
					if (q.Chain.Reward != null)
						Player.QuickSpawnItem(Player.GetSource_GiftOrReward(), q.Chain.Reward(), q.Chain.Count);
					// Rolled once here, so the message names what was really given.
					var given = new List<string>();
					if (q.Chain.MainReward != null)
						given.Add(q.Chain.MainReward);
					LuckSaid = null;
					foreach (var roll in new[] { q.Chain.Extra, q.Chain.Luck })
					{
						var (type, count) = roll?.Invoke() ?? (0, 0);
						if (count <= 0)
							continue;
						Player.QuickSpawnItem(Player.GetSource_GiftOrReward(), type, count);
						given.Add(QuestChain.Name(type, count));
						if (roll == q.Chain.Luck)
							LuckSaid = q.Chain.LuckLine;
					}
					foreach (var (type, count) in q.Chain.Bundle?.Invoke() ?? Array.Empty<(int, int)>())
					{
						Player.QuickSpawnItem(Player.GetSource_GiftOrReward(), type, count);
						given.Add(QuestChain.Name(type, count));
					}
					for (int i = 0; i < q.Chain.Gems; i++)
					{
						int gem = RandomGem();
						Player.QuickSpawnItem(Player.GetSource_GiftOrReward(), gem);
						given.Add(QuestChain.Name(gem, 1));
					}
					if (q.Chain.Counter != null)
						Player.GetModPlayer<Abilities.AbilityPlayer>().Add(q.Chain.Counter, q.Chain.CounterAmount);
					string all = q.Chain.Secret ?? string.Join(", ", given);
					reward = reward.Contains(q.Chain.RewardName) ? reward.Replace(q.Chain.RewardName, all) : $"{reward}, {all}";
				}
			}
			return reward;
		}

		/// <summary>What the current hand-in took from the player, by item type.</summary>
		private readonly Dictionary<int, int> taken = new();

		private void Take(int[] types, int count)
		{
			for (int i = 0; i < 58 && count > 0; i++)
			{
				Item it = Player.inventory[i];
				if (it.IsAir || !types.Contains(it.type))
					continue;
				int take = Math.Min(count, it.stack);
				taken[it.type] = taken.GetValueOrDefault(it.type) + take;
				it.stack -= take;
				count -= take;
				if (it.stack <= 0)
					it.TurnToAir();
			}
		}

		public static int XPPercent(QuestDef q) => q.Hard ? Cfg.QuestHardXP : Cfg.QuestEasyXPPercent;
		public static int Coins(QuestDef q) => QuestTaxes.Boost(q) > 0 ? 0 : QuestData.CoinReward(q.Stage) * (q.Hard ? 2 : 1) * Cfg.QuestCoinPercent / 100;
		public static bool GivesGem(QuestDef q) => q.Hard && QuestTaxes.Boost(q) == 0 && Cfg.QuestHardGivesGem;

		/// <summary>Damar (28 Dec): the Clothier's ordinary quests have a chance to pay a Golden Key as well.</summary>
		public const int ClothierKeyOneIn = 4;
		private static bool MayGiveKey(QuestDef q) => q.Chain == null && q.Asker == NPCID.Clothier
			&& !q.Options.Any(o => o.Any(r => r.Items.Contains(ItemID.GoldenKey))); // not for the quest that asks for one

		public static string RewardText(QuestDef q) => RewardText(q, MayGiveKey(q) ? "maybe a Golden Key" : q.DyeText ?? TaxText(q));

		// The last story step says it as the story's reward.
		private static string TaxText(QuestDef q) => QuestTaxes.Boost(q) > 0 && !q.LastStep ? QuestTaxes.Text(QuestTaxes.Boost(q)) : null;

		/// <summary>The experience a quest gives this player now, before the town bonus. It's a share of the current level, so it grows with you.</summary>
		private static long BaseXP(LevelPlayer lp, QuestDef q, float mult)
			=> (long)((lp.AtMaxLevel ? LevelPlayer.XPToNext(Progression.MaxLevel) : lp.XPNeeded) * XPPercent(q) / 100.0 * Cfg.XPMultiplier * mult);

		/// <summary>Damar (29 Dec): the exact experience instead of a percentage.</summary>
		internal static string XPText(LevelPlayer lp, QuestDef q, float mult = 1f)
			=> lp.XPBlocked is string why ? $"no XP ({why})" : $"{lp.WithTownBonus(BaseXP(lp, q, mult)):N0} XP";

		private static string RewardText(QuestDef q, string extra, string xp = null)
		{
			var parts = new List<string>();
			if (XPPercent(q) > 0) parts.Add(xp ?? XPText(Main.LocalPlayer.GetModPlayer<LevelPlayer>(), q));
			if (Coins(q) > 0) parts.Add(CoinText(Coins(q)));
			if (GivesGem(q)) parts.Add("a gem");
			if (q.LastStep) parts.Add(q.Chain.RewardName);
			if (extra != null) parts.Add(extra);
			return parts.Count == 0 ? "nothing" : string.Join(", ", parts);
		}

		/// <summary>A random gem of the tier that fits the player's level and the bosses beaten so far.</summary>
		private int RandomGem()
		{
			int tier = Math.Clamp(1 + Player.GetModPlayer<LevelPlayer>().Level / 10, 1, Math.Max(1, Progression.MaxImbueTier - 1));
			return ImbueItem.GetType(NPCs.LevelGlobalNPC.RollGemType(), tier);
		}

		private string PayReward(QuestDef q, float mult)
		{
			var lp = Player.GetModPlayer<LevelPlayer>();
			string xpText = XPText(lp, q, mult); // before a level-up changes it
			long xp = BaseXP(lp, q, mult);
			if (xp > 0)
				lp.GainXP(xp);
			int coins = (int)(Coins(q) * mult);
			var src = Player.GetSource_GiftOrReward();
			foreach ((int type, int value) in new[] { (ItemID.PlatinumCoin, 1000000), (ItemID.GoldCoin, 10000), (ItemID.SilverCoin, 100), (ItemID.CopperCoin, 1) })
			{
				int n = coins / value;
				coins -= n * value;
				if (n > 0)
					Player.QuickSpawnItem(src, type, n);
			}
			if (GivesGem(q))
			{
				Player.QuickSpawnItem(src, RandomGem());
			}
			Player.GetModPlayer<QuestTaxes>().OnHandIn(q);
			string extra = TaxText(q);
			if (MayGiveKey(q) && Main.rand.NextBool(ClothierKeyOneIn))
			{
				Player.QuickSpawnItem(src, ItemID.GoldenKey);
				extra = QuestChain.Name(ItemID.GoldenKey, 1);
			}
			if (q.Dyes != null)
			{
				var dyes = q.Dyes(taken);
				foreach (var (type, count) in dyes)
					Player.QuickSpawnItem(src, type, count);
				extra = string.Join(", ", dyes.Select(d => QuestChain.Name(d.Type, d.Count)));
			}
			if (mult <= 1f)
				return RewardText(q, extra, xpText);
			// Hidden streak: it isn't explained, the reward is just bigger.
			var parts = new List<string>();
			if (XPPercent(q) > 0) parts.Add(xpText);
			if (Coins(q) > 0) parts.Add(CoinText((long)(Coins(q) * mult)));
			if (GivesGem(q)) parts.Add("a gem");
			if (extra != null) parts.Add(extra);
			return string.Join(", ", parts);
		}

		public static string CoinText(long copper)
		{
			if (copper <= 0)
				return "0 copper";
			var parts = new List<string>();
			foreach ((string name, long value) in new[] { ("platinum", 1000000L), ("gold", 10000L), ("silver", 100L), ("copper", 1L) })
			{
				long n = copper / value;
				copper -= n * value;
				if (n > 0)
					parts.Add($"{n} {name}");
			}
			return string.Join(" ", parts);
		}

		// ---------- Journal actions ----------


		public void Abandon(ActiveQuest a) { a.Abandoned = true; Version++; }

		// ---------- Tracking ----------

		public const int MaxTracked = 3;

		/// <summary>The accepted quests on the tracker, in the Journal's order.</summary>
		public IEnumerable<ActiveQuest> TrackedQuests => Board.Where(a => a.Active && a.Tracked);

		/// <summary>Turns tracking on or off. False when three are tracked already.</summary>
		public bool ToggleTrack(ActiveQuest a)
		{
			if (!a.Tracked && TrackedQuests.Count() >= MaxTracked)
				return false;
			a.Tracked = !a.Tracked;
			return true;
		}

		// ---------- Saving ----------

		public override void SaveData(TagCompound tag)
		{
			tag["questTotal"] = TotalCompleted;
			tag["questDay"] = Day;
			tag["questStreakNpc"] = streaks.Keys.ToList();
			tag["questStreakDay"] = streaks.Values.Select(v => v.lastDay).ToList();
			tag["questStreakLen"] = streaks.Values.Select(v => v.streak).ToList();
			tag["questChainId"] = chainSteps.Keys.ToList();
			tag["questChainStep"] = chainSteps.Values.ToList();
			tag["questBoard"] = Board.Where(a => a.Def != null).Select(a => new TagCompound
			{
				["id"] = a.Def.Id,
				["p"] = a.Progress,
				["d"] = a.Done,
				["a"] = a.Abandoned,
				["t"] = a.Tracked,
				["seen"] = a.Seen.ToList(),
				["acc"] = a.Accepted,
				["guide"] = a.AtGuide,
			}).ToList();
		}

		public override void LoadData(TagCompound tag)
		{
			TotalCompleted = tag.GetInt("questTotal");
			Day = tag.GetInt("questDay");
			streaks.Clear();
			var sn = tag.GetList<int>("questStreakNpc").ToList();
			var sd = tag.GetList<int>("questStreakDay").ToList();
			var sl = tag.GetList<int>("questStreakLen").ToList();
			for (int i = 0; i < sn.Count && i < sd.Count && i < sl.Count; i++)
				streaks[sn[i]] = (sd[i], sl[i]);
			chainSteps.Clear();
			var ci = tag.GetList<string>("questChainId").ToList();
			var cs = tag.GetList<int>("questChainStep").ToList();
			for (int i = 0; i < ci.Count && i < cs.Count; i++)
				chainSteps[ci[i]] = cs[i];
			Board.Clear();
			foreach (var t in tag.GetList<TagCompound>("questBoard"))
			{
				if (!QuestData.ById.TryGetValue(t.GetString("id"), out var def))
					continue; // a quest that no longer exists
				var a = new ActiveQuest { Def = def, Progress = t.GetInt("p"), Done = t.GetBool("d"), Abandoned = t.GetBool("a"), Tracked = t.GetBool("t") };
				// 0.2.50 had no pick-up step: keep quests with progress, the rest become offers again.
				a.Accepted = t.ContainsKey("acc") ? t.GetBool("acc") : a.Progress > 0 || a.Done;
				a.AtGuide = t.GetBool("guide");
				if (a.Offered && !t.ContainsKey("guide"))
					continue; // an offer from before 0.2.84, when an NPC could have several: they'll make a new one
				foreach (int s in t.GetList<int>("seen"))
					a.Seen.Add(s);
				Board.Add(a);
			}
			Version++;
		}
	}

	/// <summary>Healing potions restart the "no potions" quests.</summary>
	public class QuestPotionWatch : GlobalItem
	{
		public override void OnConsumeItem(Item item, Player player)
		{
			if (item.healLife > 0 && player.whoAmI == Main.myPlayer && Main.netMode != NetmodeID.Server)
				player.GetModPlayer<QuestPlayer>().OnHealingPotion();
		}
	}

	public class QuestSystem : ModSystem
	{
		public override void OnModLoad() => QuestData.Load();

		public override void PostSetupContent() => Mod.Logger.Info($"Guide quests loaded: {QuestData.All.Count}, chains: {QuestChains.All.Count}, ids unique: {QuestData.ById.Count}");
		public override void Unload() => QuestData.Unload();
	}
}
