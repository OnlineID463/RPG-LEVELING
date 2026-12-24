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
		public bool Tracked, Done, Abandoned, Announced;
		/// <summary>Damar (23 Dec): quests are offers until picked up at the Guide; only accepted ones count and show in the Journal.</summary>
		public bool Accepted;
		public readonly HashSet<int> Seen = new(); // NPC types already counted (Bestiary quests)

		public bool Open => !Done && !Abandoned;
		public bool Offered => Open && !Accepted;
		public bool Active => Open && Accepted;
	}

	/// <summary>Damar (23 Dec): the Guide passes on requests from the town's NPCs, like the Angler's quests. Slots grow
	/// with the NPCs that have moved in, the board refreshes at dawn, Hard quests also give a gem. Saved per character.</summary>
	public class QuestPlayer : ModPlayer
	{
		private static LevelingConfig Cfg => LevelingConfig.Instance;

		public readonly List<ActiveQuest> Board = new();
		public int TotalCompleted;
		/// <summary>Goes up whenever the board changes, so the Journal knows to rebuild.</summary>
		public int Version;
		/// <summary>Which open quest the Guide shows next.</summary>
		public int GuideIndex;
		/// <summary>The offer the Guide is showing right now: his second button reads Accept while it's set.</summary>
		public ActiveQuest PendingOffer;

		// Damar (23 Dec): a hidden streak per NPC. Finishing one of their quests on consecutive days raises the rewards
		// from them: +10% per day after the first, up to +50%. Missing a day starts it over. Days count dawns you play through.
		public int Day;
		private readonly Dictionary<int, (int lastDay, int streak)> streaks = new();
		public const float StreakStep = 0.10f;
		public const int StreakMaxDays = 6;

		private static int StreakKey(QuestDef q) => q.Requesters[0];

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

		/// <summary>True if this NPC's streak is still alive (done yesterday or today).</summary>
		private bool StreakAlive(QuestDef q) => streaks.TryGetValue(StreakKey(q), out var s) && s.lastDay >= Day - 1 && s.streak >= 1;

		private bool wasDay = true;
		private int tick;

		public static bool Enabled => Cfg.EnableQuests;

		// ---------- Slots and requesters ----------

		public static bool MovedIn(NPC n) => n.active && n.townNPC && (n.type == NPCID.Guide || !n.homeless);

		public static int MovedInCount()
		{
			int c = 0;
			for (int i = 0; i < Main.maxNPCs; i++)
				if (MovedIn(Main.npc[i]) && Main.npc[i].type != NPCID.OldMan)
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

		/// <summary>The NPC that stands behind a quest: the first of its requesters living in town.</summary>
		public static NPC Requester(QuestDef q)
		{
			for (int i = 0; i < Main.maxNPCs; i++)
				if (MovedIn(Main.npc[i]) && q.Requesters.Contains(Main.npc[i].type))
					return Main.npc[i];
			return null;
		}

		public static int RequesterType(QuestDef q) => Requester(q)?.type ?? q.Requesters[0];

		/// <summary>"Wanda the Nurse", or just the role when nobody of that kind lives here now.</summary>
		public static string RequesterName(QuestDef q)
		{
			NPC n = Requester(q);
			string role = Lang.GetNPCNameValue(n?.type ?? q.Requesters[0]);
			if (n == null)
				return "the " + role;
			string given = n.GivenName;
			return string.IsNullOrEmpty(given) || given == role ? "the " + role : $"{given} the {role}";
		}

		private bool Available(QuestDef q) => q.StageMet && Player.GetModPlayer<LevelPlayer>().Level >= q.LevelNeeded && Requester(q) != null && !Board.Any(a => a.Def == q);

		public void Accept(ActiveQuest a)
		{
			a.Accepted = true;
			a.Progress = 0; // kills and places count from when it's picked up
			a.Seen.Clear();
			a.Announced = false;
			if (PendingOffer == a)
				PendingOffer = null;
			Version++;
		}

		// ---------- Board upkeep ----------

		/// <summary>Fills empty slots. Done and abandoned quests hold their slot until dawn.</summary>
		public void Fill()
		{
			if (!Enabled || Main.gameMenu)
				return;
			int slots = SlotCount();
			bool added = false;
			while (Board.Count < slots)
			{
				var pool = QuestData.All.Where(Available).ToList();
				// NPCs on a streak ask a little more often, so a streak can actually be kept going.
				pool.AddRange(pool.Where(StreakAlive).SelectMany(q => new[] { q, q }).ToList());
				if (pool.Count == 0)
					break;
				// Damar: the board always offers at least one Easy quest.
				bool needEasy = !Board.Any(a => a.Open && !a.Def.Hard) && pool.Any(q => !q.Hard);
				if (needEasy)
					pool = pool.Where(q => !q.Hard).ToList();
				Board.Add(new ActiveQuest { Def = pool[Main.rand.Next(pool.Count)] });
				added = true;
			}
			if (added)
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
			if (PendingOffer != null && (Player.talkNPC < 0 || Main.npc[Player.talkNPC].type != NPCID.Guide))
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
							Main.NewText($"Quest progress: {a.Def.Objective} ({Progress(a).have}/{a.Def.Count})", new Color(226, 184, 90));
					}
				}
				bool ready = IsReady(a);
				if (ready && !a.Announced)
				{
					a.Announced = true;
					if (a.Tracked || a.Def.Kind != QuestKind.Fetch)
						Main.NewText($"Quest ready: {a.Def.Objective}. Hand it in to the Guide.", new Color(150, 255, 120));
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
					Main.NewText($"Quest progress reset: {a.Def.Objective}", new Color(230, 110, 90));
					Version++;
				}
		}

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

		/// <summary>Takes the items, pays the reward and marks the quest done. Returns the reward text.</summary>
		public string HandIn(ActiveQuest a)
		{
			var q = a.Def;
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
			a.Tracked = false;
			TotalCompleted++;
			Version++;
			Player.GetModPlayer<Abilities.AbilityPlayer>().Add("questsDone");
			int streak = StreakIfDoneToday(q);
			streaks[StreakKey(q)] = (Day, streak);
			Player.GetModPlayer<Secrets.SecretPlayer>().OnQuestStreak(RequesterType(q), streak);
			return PayReward(q, 1f + StreakBonus(streak));
		}

		private void Take(int[] types, int count)
		{
			for (int i = 0; i < 58 && count > 0; i++)
			{
				Item it = Player.inventory[i];
				if (it.IsAir || !types.Contains(it.type))
					continue;
				int take = Math.Min(count, it.stack);
				it.stack -= take;
				count -= take;
				if (it.stack <= 0)
					it.TurnToAir();
			}
		}

		public static int XPPercent(QuestDef q) => q.Hard ? Cfg.QuestHardXP : Cfg.QuestEasyXPPercent;
		public static int Coins(QuestDef q) => QuestData.CoinReward(q.Stage) * (q.Hard ? 2 : 1) * Cfg.QuestCoinPercent / 100;
		public static bool GivesGem(QuestDef q) => q.Hard && Cfg.QuestHardGivesGem;

		public static string RewardText(QuestDef q)
		{
			var parts = new List<string>();
			if (XPPercent(q) > 0) parts.Add($"{XPPercent(q)}% of a level");
			if (Coins(q) > 0) parts.Add(CoinText(Coins(q)));
			if (GivesGem(q)) parts.Add("a gem");
			return parts.Count == 0 ? "nothing" : string.Join(", ", parts);
		}

		private string PayReward(QuestDef q, float mult)
		{
			var lp = Player.GetModPlayer<LevelPlayer>();
			long level = lp.AtMaxLevel ? LevelPlayer.XPToNext(Cfg.MaxLevel) : lp.XPNeeded;
			long xp = (long)(level * XPPercent(q) / 100.0 * Cfg.XPMultiplier * mult);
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
				int tier = Math.Clamp(1 + lp.Level / 10, 1, Math.Max(1, Progression.MaxImbueTier - 1));
				Player.QuickSpawnItem(src, ImbueItem.GetType(NPCs.LevelGlobalNPC.RollGemType(), tier));
			}
			if (mult <= 1f)
				return RewardText(q);
			// Hidden streak: the numbers aren't shown, only the bigger reward.
			var parts = new List<string>();
			if (XPPercent(q) > 0) parts.Add($"{XPPercent(q) * mult:0.#}% of a level");
			if (Coins(q) > 0) parts.Add(CoinText((long)(Coins(q) * mult)));
			if (GivesGem(q)) parts.Add("a gem");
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

		public void ToggleTrack(ActiveQuest a) { a.Tracked = !a.Tracked; a.Announced = false; Version++; }

		public void Abandon(ActiveQuest a) { a.Abandoned = true; a.Tracked = false; Version++; }

		// ---------- Saving ----------

		public override void SaveData(TagCompound tag)
		{
			tag["questTotal"] = TotalCompleted;
			tag["questDay"] = Day;
			tag["questStreakNpc"] = streaks.Keys.ToList();
			tag["questStreakDay"] = streaks.Values.Select(v => v.lastDay).ToList();
			tag["questStreakLen"] = streaks.Values.Select(v => v.streak).ToList();
			tag["questBoard"] = Board.Where(a => a.Def != null).Select(a => new TagCompound
			{
				["id"] = a.Def.Id,
				["p"] = a.Progress,
				["t"] = a.Tracked,
				["d"] = a.Done,
				["a"] = a.Abandoned,
				["seen"] = a.Seen.ToList(),
				["acc"] = a.Accepted,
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
			Board.Clear();
			foreach (var t in tag.GetList<TagCompound>("questBoard"))
			{
				if (!QuestData.ById.TryGetValue(t.GetString("id"), out var def))
					continue; // a quest that no longer exists
				var a = new ActiveQuest { Def = def, Progress = t.GetInt("p"), Tracked = t.GetBool("t"), Done = t.GetBool("d"), Abandoned = t.GetBool("a") };
				// 0.2.50 had no pick-up step: keep quests with progress, the rest become offers again.
				a.Accepted = t.ContainsKey("acc") ? t.GetBool("acc") : a.Progress > 0 || a.Done;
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

		public override void PostSetupContent() => Mod.Logger.Info($"Guide quests loaded: {QuestData.All.Count}, ids unique: {QuestData.ById.Count}");
		public override void Unload() => QuestData.Unload();
	}
}
