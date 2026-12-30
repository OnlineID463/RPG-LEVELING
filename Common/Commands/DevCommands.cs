using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using RPGLeveling.Common.Abilities;
using RPGLeveling.Common.Configs;
using RPGLeveling.Common.Players;
using RPGLeveling.Common.Proficiency;
using RPGLeveling.Content.Imbues;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Commands
{
	/// <summary>
	/// Developer commands for testing (Damar, 20 Dec): "/rpg help" lists them. Single player only, so they can't be
	/// used to cheat on a server. "/rpghelp" is a shortcut for "/rpg help" (tModLoader already owns "/help").
	/// </summary>
	public class DevCommand : ModCommand
	{
		public override CommandType Type => CommandType.Chat;
		public override string Command => "rpg";
		public override string Usage => "/rpg help";
		public override string Description => "Vanilla RPG Experience developer commands (single player). /rpg help lists them.";

		private static readonly Color Ok = Color.LightGreen, Bad = Color.Orange, Info = new(255, 220, 120);

		// command, usage, what it does. Shown by /rpg help.
		private static readonly (string Cmd, string Args, string Text)[] Help =
		{
			("help", "[command]", "this list, or one command's details"),
			("info", "", "your level, XP, cap, stat points, AP, slots and world progress"),
			("level", "<n>", "set your level (XP to the next level is cleared)"),
			("xp", "<amount>", "gain XP the normal way (level ups, Ascension past 80)"),
			("stat", "<stat> <points>", "set a stat's points (Deftness = Throwing)"),
			("resetstats", "", "refund every stat point for free"),
			("ascend", "<points>", "add Ascension points to spend"),
			("prof", "<web|all> <level>", "set a proficiency web's level (webs: melee whips guns bows throwing magic summons mining fishing)"),
			("profxp", "<web> <amount>", "give a web proficiency XP"),
			("profreset", "<web|all>", "refund a web's points for free"),
			("unlock", "<ability|all>", "unlock an ability, or all of them"),
			("lock", "all", "lock and unequip every ability"),
			("counter", "<key> <value>", "set an ability unlock counter (see /rpg counters)"),
			("counters", "", "list your ability counters"),
			("credit", "<boss|all>", "boss kill credit for ability slots and unlocks, without the fight"),
			("boss", "<boss>", "spawn a boss on you (king eye eow boc bee deer skeletron wof qs destroyer twins prime plantera golem duke eol cultist ml)"),
			("spawn", "<npc name or id> [count]", "spawn any NPC next to you"),
			("killall", "", "kill every hostile NPC"),
			("beat", "<boss|all>", "mark a boss beaten in this world (raises the level cap)"),
			("unbeat", "all", "mark every boss unbeaten and leave Hardmode"),
			("hardmode", "<on|off>", "turn Hardmode on (spreads Hallow) or off"),
			("event", "<goblin|frost|pirates|martians|bloodmoon|eclipse|pumpkin|frostmoon|stop>", "start or stop an event"),
			("time", "<day|noon|night|midnight>", "set the time"),
			("gem", "<gem|all> <tier 1-11> [count]", "give gems (tier 11 = Cursed)"),
			("chisel", "[count]", "give Socket Chisels and Runed Socket Chisels"),
			("item", "<name or id> [count]", "give any item"),
			("banners", "<all|none>", "earn every banner, or clear them"),
			("heal", "", "full life and mana, debuffs cleared"),
			("god", "", "toggle invulnerability"),
			("ammo", "", "toggle unlimited ammo"),
			("world", "", "same as /rpgtest world: every boss beaten"),
			("secret", "<number|list|reset|rumour>", "test one secret by its number in the doc, see which are found, forget them all, or hear a rumour"),
			("quests", "<new|ready|story|list|clear>", "Guide quests: new day (fresh offers), offer the next step of every quest chain now, accept every offer and make it ready, list the board, or empty it"),
		};

		private static readonly Dictionary<string, int> Bosses = new()
		{
			["king"] = NPCID.KingSlime, ["eye"] = NPCID.EyeofCthulhu, ["eow"] = NPCID.EaterofWorldsHead, ["boc"] = NPCID.BrainofCthulhu,
			["bee"] = NPCID.QueenBee, ["deer"] = NPCID.Deerclops, ["skeletron"] = NPCID.SkeletronHead, ["wof"] = NPCID.WallofFlesh,
			["qs"] = NPCID.QueenSlimeBoss, ["destroyer"] = NPCID.TheDestroyer, ["twins"] = NPCID.Retinazer, ["prime"] = NPCID.SkeletronPrime,
			["plantera"] = NPCID.Plantera, ["golem"] = NPCID.Golem, ["duke"] = NPCID.DukeFishron, ["eol"] = NPCID.HallowBoss,
			["cultist"] = NPCID.CultistBoss, ["ml"] = NPCID.MoonLordCore,
		};

		public override void Action(CommandCaller caller, string input, string[] args)
		{
			if (Main.netMode != NetmodeID.SinglePlayer)
			{
				caller.Reply("/rpg commands only work in single player.", Bad);
				return;
			}
			string sub = args.Length > 0 ? args[0].ToLowerInvariant() : "help";
			string[] a = args.Skip(1).ToArray();
			Player p = caller.Player;
			var lp = p.GetModPlayer<LevelPlayer>();
			var pp = p.GetModPlayer<ProficiencyPlayer>();
			var ap = p.GetModPlayer<AbilityPlayer>();
			try
			{
				switch (sub)
				{
					case "help": ShowHelp(caller, a); break;
					case "info": ShowInfo(caller, lp, ap); break;
					case "level":
						lp.Level = Math.Clamp(Int(a, 0), 1, Progression.MaxLevel);
						lp.XP = 0;
						caller.Reply($"Level {lp.Level}. {lp.UnspentPoints} stat points to spend.", Ok);
						break;
					case "xp":
						lp.GainXP(Math.Max(0, Long(a, 0)));
						caller.Reply($"Level {lp.Level}, {lp.XP:N0} / {lp.XPNeeded:N0} XP.", Ok);
						break;
					case "stat":
					{
						StatType? st = ParseStat(Str(a, 0));
						if (st == null) { caller.Reply("Stats: " + string.Join(", ", Enum.GetNames<StatType>()).Replace("Throwing", "Deftness"), Bad); break; }
						lp.Stats[(int)st.Value] = Math.Max(0, Int(a, 1));
						caller.Reply($"{StatInfo.Name(st.Value)} {lp.Stats[(int)st.Value]} (stat cap now {lp.CurrentStatCap}; points over the cap still count).", Ok);
						break;
					}
					case "resetstats":
						Array.Clear(lp.Stats);
						caller.Reply($"Stats reset. {lp.UnspentPoints} points to spend.", Ok);
						break;
					case "ascend":
						lp.ResonanceEarned += Math.Max(0, Int(a, 0));
						caller.Reply($"{lp.UnspentResonance} Ascension points to spend.", Ok);
						break;
					case "prof":
						foreach (WeaponType t in Webs(Str(a, 0)))
						{
							pp.Level[(int)t] = Math.Clamp(Int(a, 1), 0, ProficiencyPlayer.MaxLevelFor(t));
							pp.XP[(int)t] = 0;
						}
						pp.InvalidateValues();
						caller.Reply($"Proficiency set: {string.Join(", ", Webs(Str(a, 0)).Select(t => $"{ProficiencyData.Name(t)} {pp.Level[(int)t]}"))}.", Ok);
						break;
					case "profxp":
						foreach (WeaponType t in Webs(Str(a, 0)))
							pp.AddProficiencyXP(t, Math.Max(0, Long(a, 1)));
						caller.Reply("Proficiency XP given.", Ok);
						break;
					case "profreset":
						foreach (WeaponType t in Webs(Str(a, 0)))
							pp.ResetTree(t);
						caller.Reply("Proficiency points refunded.", Ok);
						break;
					case "unlock":
					{
						string name = string.Join(" ", a);
						var defs = name.Equals("all", StringComparison.OrdinalIgnoreCase)
							? AbilityData.All.Where(d => d != null).ToList()
							: AbilityData.All.Where(d => d != null && d.Name.StartsWith(name, StringComparison.OrdinalIgnoreCase)).Take(1).ToList();
						if (defs.Count == 0) { caller.Reply($"No ability called \"{name}\".", Bad); break; }
						foreach (var d in defs) ap.Unlocked.Add(d.Id);
						ap.Sync();
						caller.Reply(defs.Count == 1 ? $"Unlocked {defs[0].Name}." : $"Unlocked all {defs.Count} abilities.", Ok);
						break;
					}
					case "lock":
						ap.Unlocked.Clear();
						ap.Equipped.Clear();
						ap.Sync();
						caller.Reply("Every ability locked and unequipped.", Ok);
						break;
					case "counter":
						ap.Counters[Str(a, 0)] = Math.Max(0, Long(a, 1));
						caller.Reply($"{Str(a, 0)} = {ap.Count(Str(a, 0)):N0}.", Ok);
						break;
					case "counters":
						caller.Reply(ap.Counters.Count == 0 ? "No counters yet." : string.Join(", ", ap.Counters.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key} {kv.Value:N0}")), Info);
						break;
					case "credit":
						foreach (int type in BossTypes(Str(a, 0)))
							ap.Add(AbilityData.BossKey(type));
						ap.Sync();
						caller.Reply($"Boss credit given. Ability slots open: {ap.Slots} of {AbilityPlayer.MaxSlots}.", Ok);
						break;
					case "boss": SpawnBoss(caller, p, Str(a, 0)); break;
					case "spawn": SpawnNpc(caller, p, a); break;
					case "killall":
					{
						int n = 0;
						foreach (NPC npc in Main.npc)
							if (npc.active && !npc.friendly && !npc.townNPC && npc.lifeMax > 5 && !npc.dontTakeDamage)
							{
								npc.StrikeInstantKill();
								n++;
							}
						caller.Reply($"Killed {n} enemies.", Ok);
						break;
					}
					case "beat": Beat(caller, Str(a, 0), true); break;
					case "unbeat": Beat(caller, "all", false); break;
					case "hardmode":
						if (Str(a, 0) == "off") Main.hardMode = false;
						else if (!Main.hardMode) WorldGen.StartHardmode();
						caller.Reply($"Hardmode {(Main.hardMode ? "on" : "off")}.", Ok);
						break;
					case "event": StartEvent(caller, p, Str(a, 0)); break;
					case "time":
					{
						string t = Str(a, 0);
						Main.dayTime = t is "day" or "noon";
						Main.time = t == "noon" ? 27000 : t == "midnight" ? 16200 : 0;
						caller.Reply($"Time set to {(t == "" ? "day" : t)}.", Ok);
						break;
					}
					case "gem": GiveGems(caller, p, a); break;
					case "chisel":
					{
						int n = Math.Max(1, a.Length > 0 ? Int(a, 0) : 10);
						p.QuickSpawnItem(p.GetSource_Misc("rpg"), ModContent.ItemType<SocketChisel>(), n);
						p.QuickSpawnItem(p.GetSource_Misc("rpg"), ModContent.ItemType<RunedSocketChisel>(), n);
						caller.Reply($"Gave {n} of each chisel.", Ok);
						break;
					}
					case "item": GiveItem(caller, p, a); break;
					case "banners":
					{
						var bp = p.GetModPlayer<BannerPlayer>();
						if (Str(a, 0) == "none") { bp.Kills.Clear(); caller.Reply("Banners cleared.", Ok); break; }
						var done = new HashSet<int>();
						for (int t = 1; t < NPCLoader.NPCCount; t++)
						{
							int banner = Item.NPCtoBanner(t);
							if (banner > 0 && done.Add(banner))
								bp.Kills[banner] = BannerPlayer.KillsNeeded(banner);
						}
						caller.Reply($"Earned {done.Count} banners.", Ok);
						break;
					}
					case "heal":
						p.statLife = p.statLifeMax2;
						p.statMana = p.statManaMax2;
						for (int i = 0; i < Player.MaxBuffs; i++)
							if (p.buffType[i] > 0 && Main.debuff[p.buffType[i]])
								p.DelBuff(i--);
						caller.Reply("Healed.", Ok);
						break;
					case "god":
						TestTogglesPlayer.DevGod = !TestTogglesPlayer.DevGod;
						caller.Reply($"Invulnerable {(TestTogglesPlayer.DevGod ? "on" : "off")}.", Ok);
						break;
					case "ammo":
						TestTogglesPlayer.DevAmmo = !TestTogglesPlayer.DevAmmo;
						caller.Reply($"Unlimited ammo {(TestTogglesPlayer.DevAmmo ? "on" : "off")}.", Ok);
						break;
					case "world": Beat(caller, "all", true); break;
					case "secret":
					{
						var sp = p.GetModPlayer<Secrets.SecretPlayer>();
						switch (Str(a, 0))
						{
							case "list":
								caller.Reply("Found: " + (sp.Found.Count == 0 ? "none" : string.Join(", ", sp.Found.OrderBy(s => s).Select(s => $"{(int)s} {s}"))), Info);
								break;
							case "reset":
								sp.Forget();
								caller.Reply("Forgot every secret.", Ok);
								break;
							case "rumour":
								caller.Reply(Secrets.SecretNPC.PickRumour(sp, out var hint) ? $"{(int)hint.Id}: {(sp.KnowsTooMuch ? hint.Clear : hint.Rumour)}" : "Nothing left to hint at.", Info);
								break;
							default:
							{
								int n = Int(a, 0);
								if (n is < 0 or > 255 || Secrets.SecretData.Get((Secrets.SecretId)n) == null)
								{
									caller.Reply("No secret has that number.", Bad);
									break;
								}
								sp.Do((Secrets.SecretId)n, sp.NearestFor((Secrets.SecretId)n));
								caller.Reply($"Played secret {n}. Ones that depend on a place, an NPC or a boss are only marked found.", Ok);
								break;
							}
						}
						break;
					}
					case "quests":
					{
						var qp = p.GetModPlayer<Quests.QuestPlayer>();
						switch (Str(a, 0))
						{
							case "new":
								qp.Board.Clear();
								qp.NewDay();
								break;
							case "ready":
								foreach (var q in qp.Board.Where(q => q.Open))
								{
									if (!q.Accepted)
									{
										if (qp.FreeSlots == 0)
											continue;
										qp.Accept(q);
									}
									if (q.Def.Kind == Quests.QuestKind.Fetch)
									{
										if (q.Def.CoinCost > 0)
											p.QuickSpawnItem(p.GetSource_GiftOrReward(), ItemID.GoldCoin, q.Def.CoinCost / 10000 + 1);
										else
											foreach (var (items, count, _) in q.Def.Options[0])
												p.QuickSpawnItem(p.GetSource_GiftOrReward(), items[0], count);
									}
									else
										q.Progress = q.Def.Kind == Quests.QuestKind.Explore ? (1 << q.Def.Count) - 1 : q.Def.Count;
								}
								qp.Version++;
								break;
							case "story":
								qp.Board.Clear();
								foreach (var c in Quests.QuestChains.All)
									if (qp.NextStep(c) is { } step)
										qp.Board.Add(new Quests.ActiveQuest { Def = step, AtGuide = true });
								qp.Version++;
								break;
							case "clear":
								qp.Board.Clear();
								qp.Version++;
								break;
						}
						caller.Reply($"Quest slots {Quests.QuestPlayer.SlotCount()} ({Quests.QuestPlayer.MovedInCount()} town NPCs moved in):", Info);
						foreach (var q in qp.Board)
							caller.Reply($"  {(q.Done ? "[done] " : q.Abandoned ? "[abandoned] " : qp.IsReady(q) ? "[ready] " : !q.Accepted ? q.AtGuide ? "[offer, also at the Guide] " : "[offer] " : "")}{q.Def.Objective} ({(q.Def.Hard ? "Hard" : "Easy")}, {Quests.QuestPlayer.RequesterName(q.Def)})", Info);
						break;
					}
					default:
						caller.Reply($"Unknown command \"{sub}\". Type /rpg help.", Bad);
						break;
				}
			}
			catch (FormatException)
			{
				caller.Reply("That needs a number. Type /rpg help " + sub + ".", Bad);
			}
		}

		// ---------- helpers ----------

		private static string Str(string[] a, int i) => i < a.Length ? a[i].ToLowerInvariant() : "";
		private static int Int(string[] a, int i) => i < a.Length ? int.Parse(a[i].Replace(",", "")) : throw new FormatException();
		private static long Long(string[] a, int i) => i < a.Length ? long.Parse(a[i].Replace(",", "")) : throw new FormatException();

		private static void ShowHelp(CommandCaller caller, string[] a)
		{
			if (a.Length > 0)
			{
				var h = Help.FirstOrDefault(x => x.Cmd == a[0].ToLowerInvariant());
				caller.Reply(h.Cmd == null ? $"No command \"{a[0]}\"." : $"/rpg {h.Cmd} {h.Args}: {h.Text}", h.Cmd == null ? Bad : Info);
				return;
			}
			caller.Reply("Vanilla RPG Experience developer commands (single player). /rpg help <command> for details:", Info);
			foreach (var h in Help)
				caller.Reply($"/rpg {h.Cmd} {h.Args}", Color.White);
			caller.Reply("Also: /rpgtest build <name> (a level 80 deck build), /rpgtest list.", Info);
		}

		private static void ShowInfo(CommandCaller caller, LevelPlayer lp, AbilityPlayer ap)
		{
			caller.Reply($"Level {lp.Level} (cap {lp.CurrentLevelCap}, tier {Progression.CurrentTier}), {lp.XP:N0} / {lp.XPNeeded:N0} XP.", Info);
			caller.Reply($"Stat points: {lp.UnspentPoints} unspent, stat cap {lp.CurrentStatCap}. Ascension: {lp.UnspentResonance} unspent of {lp.ResonanceEarned}.", Info);
			caller.Reply($"Ability slots {ap.Slots} of {AbilityPlayer.MaxSlots}, unlocked {ap.Unlocked.Count}. Hardmode {(Main.hardMode ? "on" : "off")}.", Info);
		}

		private static StatType? ParseStat(string s)
		{
			if (s == "deftness") return StatType.Throwing;
			return Enum.TryParse(s, true, out StatType st) ? st : null;
		}

		private static IEnumerable<WeaponType> Webs(string s)
		{
			var all = Enumerable.Range(0, ProficiencyData.TypeCount).Select(i => (WeaponType)i).Where(ProficiencyData.InUse);
			if (s == "all")
				return all;
			if (s is "summons" or "summon" or "minions" or "sentries")
				return new[] { WeaponType.Minions };
			return all.Where(t => t.ToString().ToLowerInvariant() == s || ProficiencyData.Name(t).ToLowerInvariant() == s);
		}

		private static IEnumerable<int> BossTypes(string s)
		{
			if (s == "all")
				return Bosses.Values.Concat(new int[] { NPCID.Spazmatism });
			if (s == "twins")
				return new int[] { NPCID.Retinazer, NPCID.Spazmatism };
			return Bosses.TryGetValue(s, out int t) ? new[] { t } : Array.Empty<int>();
		}

		private static void SpawnBoss(CommandCaller caller, Player p, string name)
		{
			if (!Bosses.TryGetValue(name, out int type))
			{
				caller.Reply("Bosses: " + string.Join(" ", Bosses.Keys), Bad);
				return;
			}
			if (type == NPCID.WallofFlesh)
			{
				if (p.position.Y / 16 < Main.UnderworldLayer) { caller.Reply("The Wall of Flesh can only be spawned in the Underworld.", Bad); return; }
				NPC.SpawnWOF(p.position);
			}
			else if (type == NPCID.CultistBoss || type == NPCID.HallowBoss)
				NPC.NewNPC(p.GetSource_Misc("rpg"), (int)p.Center.X, (int)p.Center.Y - 300, type);
			else
			{
				NPC.SpawnOnPlayer(p.whoAmI, type);
				if (type == NPCID.Retinazer)
					NPC.SpawnOnPlayer(p.whoAmI, NPCID.Spazmatism);
			}
			caller.Reply($"Spawned {name}.", Ok);
		}

		private static void SpawnNpc(CommandCaller caller, Player p, string[] a)
		{
			if (a.Length == 0) { caller.Reply("/rpg spawn <npc name or id> [count]", Bad); return; }
			int count = 1;
			string name = string.Join("", a);
			if (a.Length > 1 && int.TryParse(a[^1], out int c)) { count = Math.Clamp(c, 1, 50); name = string.Join("", a.Take(a.Length - 1)); }
			int type = int.TryParse(name, out int id) ? id : NPCID.Search.TryGetId(name, out int found) ? found
				: Enumerable.Range(1, NPCLoader.NPCCount - 1).FirstOrDefault(t => Lang.GetNPCNameValue(t).Replace(" ", "").Equals(name, StringComparison.OrdinalIgnoreCase));
			if (type <= 0 || type >= NPCLoader.NPCCount) { caller.Reply($"No NPC called \"{name}\".", Bad); return; }
			for (int i = 0; i < count; i++)
				NPC.NewNPC(p.GetSource_Misc("rpg"), (int)p.Center.X + Main.rand.Next(-200, 201), (int)p.Center.Y - 100, type);
			caller.Reply($"Spawned {count} {Lang.GetNPCNameValue(type)}.", Ok);
		}

		private static void Beat(CommandCaller caller, string s, bool down)
		{
			var flags = new Dictionary<string, Action<bool>>
			{
				["king"] = v => NPC.downedSlimeKing = v, ["eye"] = v => NPC.downedBoss1 = v, ["eow"] = v => NPC.downedBoss2 = v,
				["boc"] = v => NPC.downedBoss2 = v, ["bee"] = v => NPC.downedQueenBee = v, ["deer"] = v => NPC.downedDeerclops = v,
				["skeletron"] = v => NPC.downedBoss3 = v, ["qs"] = v => NPC.downedQueenSlime = v,
				["destroyer"] = v => { NPC.downedMechBoss1 = v; NPC.downedMechBossAny = v || NPC.downedMechBoss2 || NPC.downedMechBoss3; },
				["twins"] = v => { NPC.downedMechBoss2 = v; NPC.downedMechBossAny = v || NPC.downedMechBoss1 || NPC.downedMechBoss3; },
				["prime"] = v => { NPC.downedMechBoss3 = v; NPC.downedMechBossAny = v || NPC.downedMechBoss1 || NPC.downedMechBoss2; },
				["plantera"] = v => NPC.downedPlantBoss = v, ["golem"] = v => NPC.downedGolemBoss = v, ["duke"] = v => NPC.downedFishron = v,
				["eol"] = v => NPC.downedEmpressOfLight = v, ["cultist"] = v => NPC.downedAncientCultist = v, ["ml"] = v => NPC.downedMoonlord = v,
			};
			if (s == "wof")
			{
				if (down && !Main.hardMode) WorldGen.StartHardmode();
				else if (!down) Main.hardMode = false;
			}
			else if (s == "all")
			{
				if (down && !Main.hardMode) WorldGen.StartHardmode();
				if (!down) Main.hardMode = false;
				foreach (var f in flags.Values) f(down);
				NPC.downedGoblins = NPC.downedPirates = NPC.downedFrost = NPC.downedMartians = down;
				NPC.downedHalloweenTree = NPC.downedHalloweenKing = NPC.downedChristmasTree = NPC.downedChristmasSantank = NPC.downedChristmasIceQueen = down;
				NPC.downedTowerSolar = NPC.downedTowerVortex = NPC.downedTowerNebula = NPC.downedTowerStardust = down;
			}
			else if (flags.TryGetValue(s, out var set))
				set(down);
			else
			{
				caller.Reply("Bosses: wof all " + string.Join(" ", flags.Keys), Bad);
				return;
			}
			caller.Reply($"{(s == "all" ? "Every boss" : s)} marked {(down ? "beaten" : "not beaten")}. Level cap now {Progression.LevelCap(Progression.CurrentTier)}. Save and quit to keep it.", Ok);
		}

		private static void StartEvent(CommandCaller caller, Player p, string e)
		{
			switch (e)
			{
				case "goblin": Main.invasionDelay = 0; Main.StartInvasion(InvasionID.GoblinArmy); break;
				case "frost": Main.invasionDelay = 0; Main.StartInvasion(InvasionID.SnowLegion); break;
				case "pirates": Main.invasionDelay = 0; Main.StartInvasion(InvasionID.PirateInvasion); break;
				case "martians": Main.invasionDelay = 0; Main.StartInvasion(InvasionID.MartianMadness); break;
				case "bloodmoon": Main.dayTime = false; Main.time = 0; Main.bloodMoon = true; break;
				case "eclipse": Main.dayTime = true; Main.time = 0; Main.eclipse = true; break;
				case "pumpkin": Main.dayTime = false; Main.time = 0; Main.startPumpkinMoon(); break;
				case "frostmoon": Main.dayTime = false; Main.time = 0; Main.startSnowMoon(); break;
				case "stop":
					Main.invasionType = 0; Main.invasionSize = 0; Main.bloodMoon = false; Main.eclipse = false;
					Main.stopMoonEvent();
					break;
				default:
					caller.Reply("Events: goblin frost pirates martians bloodmoon eclipse pumpkin frostmoon stop", Bad);
					return;
			}
			caller.Reply(e == "stop" ? "Events stopped." : $"Started {e}.", Ok);
		}

		private static void GiveGems(CommandCaller caller, Player p, string[] a)
		{
			int tier = a.Length > 1 ? Math.Clamp(Int(a, 1), 1, ImbueData.CursedTier) : 8;
			int count = a.Length > 2 ? Math.Clamp(Int(a, 2), 1, 99) : 1;
			string name = Str(a, 0);
			var kinds = Enumerable.Range(0, ImbueData.Count).Select(k => (ImbueType)k)
				.Where(k => name == "all" || ImbueData.Name(k).StartsWith(name, StringComparison.OrdinalIgnoreCase)).ToList();
			if (name == "" || kinds.Count == 0)
			{
				caller.Reply("Gems: all, " + string.Join(", ", Enumerable.Range(0, ImbueData.Count).Select(k => ImbueData.Name((ImbueType)k))), Bad);
				return;
			}
			if (name != "all") kinds = kinds.Take(1).ToList();
			int given = 0;
			foreach (var k in kinds)
			{
				int t = ImbueData.SingleTier(k) ? 1 : tier;
				int type = ImbueItem.GetType(k, t);
				if (type <= 0) continue;
				p.QuickSpawnItem(p.GetSource_Misc("rpg"), type, count);
				given++;
			}
			caller.Reply($"Gave {given} gem type(s) at tier {tier}{(tier == ImbueData.CursedTier ? " (Cursed)" : "")}.", Ok);
		}

		private static void GiveItem(CommandCaller caller, Player p, string[] a)
		{
			if (a.Length == 0) { caller.Reply("/rpg item <name or id> [count]", Bad); return; }
			int count = 1;
			string name = string.Join("", a);
			if (a.Length > 1 && int.TryParse(a[^1], out int c)) { count = Math.Max(1, c); name = string.Join("", a.Take(a.Length - 1)); }
			int type = int.TryParse(name, out int id) ? id : ItemID.Search.TryGetId(name, out int found) ? found
				: Enumerable.Range(1, ItemLoader.ItemCount - 1).FirstOrDefault(t => Lang.GetItemNameValue(t).Replace(" ", "").Equals(name, StringComparison.OrdinalIgnoreCase));
			if (type <= 0 || type >= ItemLoader.ItemCount) { caller.Reply($"No item called \"{name}\".", Bad); return; }
			p.QuickSpawnItem(p.GetSource_Misc("rpg"), type, count);
			caller.Reply($"Gave {count} {Lang.GetItemNameValue(type)}.", Ok);
		}
	}

	/// <summary>"/rpghelp": the same list as "/rpg help".</summary>
	public class DevHelpCommand : ModCommand
	{
		public override CommandType Type => CommandType.Chat;
		public override string Command => "rpghelp";
		public override string Description => "Lists the Vanilla RPG Experience developer commands";
		public override void Action(CommandCaller caller, string input, string[] args) =>
			ModContent.GetInstance<DevCommand>().Action(caller, "/rpg help", new[] { "help" }.Concat(args).ToArray());
	}
}
