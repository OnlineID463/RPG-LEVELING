using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using RPGLeveling.Common.Abilities;
using RPGLeveling.Common.Players;
using RPGLeveling.Common.Proficiency;
using RPGLeveling.Content.Imbues;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Commands
{
	/// <summary>
	/// Test helper (Damar, 18 Dec): "/rpgtest world" marks every boss up to Moon Lord as beaten, and
	/// "/rpgtest build Juggernaut knight" turns the current character into a level 80 copy of a deck build.
	/// Single player only, so it can't be used to cheat on a server.
	/// </summary>
	public class TestBuildCommand : ModCommand
	{
		public override CommandType Type => CommandType.Chat;
		public override string Command => "rpgtest";
		public override string Usage => "/rpgtest world | /rpgtest build <name> | /rpgtest list | /rpgtest give eye";
		public override string Description => "Test helper: beat every boss in this world, or make this character a level 80 deck build";

		// Name | stats (most invested first) | abilities | gems. Taken from the deck's example builds.
		private static readonly string[] Presets =
		{
			"Juggernaut knight|Vitality, Endurance, Strength|Guts, Enmity, Heroics|Fortitude, Resilience, Brambles",
			"Berserker|Strength, Vitality, Finesse|Last Stand, Bloodrush, Heroics|Thirst, Ferocity, Mending",
			"Duelist|Finesse, Agility, Strength|Battle Trance, Sprinter, Exploit Weakness|Precision, Haste, Swiftness",
			"Skald|Endurance, Devotion, Vitality|Pitch Perfect, Enmity, Steadfast|Fortitude, Resilience, Mending",
			"Executioner|Strength, Finesse, Vitality|Heavy Blows, Coup de Grace, Slayer|Ferocity, Edge, Impact",
			"Skylancer|Finesse, Agility, Strength|Aerial Ace, Air Step, Safe Landing|Haste, Precision, Swiftness",
			"Gunslinger|Dexterity, Agility, Finesse|Steady Aim, Opening Strike, Sprinter|Haste, Edge, Precision",
			"Deadeye|Dexterity, Agility, Vitality|Steady Aim, Giant Slayer, Watchful Eye|Ferocity, Precision, Swiftness",
			"Suppressor|Dexterity, Endurance, Vitality|Thick Skin, Steadfast, Stoneskin|Might, Resilience, Vigor",
			"Hunter|Dexterity, Finesse, Agility|Scan+, Bounty Hunter, Exploit Weakness|Precision, Ferocity, Haste",
			"Ranger|Dexterity, Agility, Vitality|Sprinter, Air Step, Low Profile|Swiftness, Fortitude, Impact",
			"Shotgunner|Dexterity, Vitality, Endurance|Bloodrush, Rebound, Heroics|Thirst, Edge, Resilience",
			"Ninja|Deftness, Agility, Dexterity|Quick Hands, Sprinter, Aerial Ace|Swiftness, Precision, Haste",
			"Assassin|Deftness, Finesse, Agility|Opening Strike, Coup de Grace, Exploit Weakness|Ferocity, Edge, Might",
			"Avenger|Deftness, Vitality, Endurance|Rebound, Thick Skin, Last Stand|Fortitude, Thirst, Brambles",
			"Treasure thief|Deftness, Agility, Vitality|Plunder, Bounty Hunter, Lucky Find|Swiftness, Fortune, Insight",
			"Demolitionist|Deftness, Endurance, Vitality|Quick Hands, Steadfast, Heavy Blows|Might, Edge, Impact",
			"Troubadour|Deftness, Devotion, Agility|Pitch Perfect, Antidote, Aerial Ace|Swiftness, Haste, Mending",
			"Glass cannon|Intelligence, Wisdom, Agility|Arcane Focus, Meditation, Scan|Precision, Ferocity, Arcana",
			"Battlemage|Intelligence, Endurance, Vitality|Arcane Focus, Thick Skin, Guts|Arcana, Resilience, Renewal",
			"Chain caster|Intelligence, Wisdom, Agility|Meditation, Battle Trance, Sprinter|Haste, Might, Renewal",
			"Bard|Intelligence, Devotion, Wisdom|Pitch Perfect, Guardian Aura, Meditation|Precision, Ferocity, Mending",
			"Spellsniper|Intelligence, Wisdom, Dexterity|Opening Strike, Giant Slayer, Slayer|Ferocity, Precision, Arcana",
			"Stormcaller|Intelligence, Wisdom, Agility|Frostbite, Sunspot, Harvest Moon|Arcana, Renewal, Haste",
			"Beastmaster|Spirit, Vitality, Endurance|Pack Leader, Thick Skin, Guts|Might, Vigor, Fortitude",
			"Warlord|Command, Spirit, Agility|Drill Sergeant, Pack Leader, Sprinter|Haste, Thirst, Swiftness",
			"Conductor|Devotion, Spirit, Command|Pitch Perfect, Guardian Aura, Pack Leader|Mending, Renewal, Vigor",
			"Lone wolf|Spirit, Vitality, Agility|Pack Leader, Giant Slayer, Sprinter|Might, Precision, Vigor",
			"Swarm lord|Spirit, Command, Vitality|Pack Leader, Drill Sergeant, Thick Skin|Might, Vigor, Fortitude",
			"Engineer|Command, Endurance, Vitality|Drill Sergeant, Steadfast, Eternia Ward|Might, Fortitude, Resilience",
			"Battle medic|Devotion, Vitality, Endurance|Guardian Aura, Antidote, Lifeline|Mending, Renewal, Vigor",
			"Spellblade|Finesse, Intelligence, Agility|Momentum, Arcane Focus, Sprinter|Might, Haste, Arcana",
			"Explorer|Agility, Vitality, Strength|Borer, Attunement, Builder|Delving, Reach, Lure",
			"Whip knight|Command, Strength, Vitality|Drill Sergeant, Coup de Grace, Thick Skin|Might, Haste, Fortitude",
			"Gunmage|Dexterity, Intelligence, Wisdom|Steady Aim, Arcane Focus, Sprinter|Precision, Arcana, Haste",
			"Angler bard|Devotion, Agility, Vitality|Pitch Perfect, Master Angler, Tidecaller|Lure, Fortune, Insight",
		};

		public override void Action(CommandCaller caller, string input, string[] args)
		{
			if (Main.netMode != NetmodeID.SinglePlayer)
			{
				caller.Reply("/rpgtest only works in single player.", Color.Orange);
				return;
			}
			string sub = args.Length > 0 ? args[0].ToLowerInvariant() : "";
			if (sub == "world")
				BeatEverything(caller);
			else if (sub == "list")
				caller.Reply("Builds: " + string.Join(", ", Presets.Select(p => p.Split('|')[0])), Color.LightGreen);
			else if (sub == "give" && args.Length > 1 && args[1].ToLowerInvariant() == "eye")
			{
				// Damar (18 Dec): a full stack of Suspicious Looking Eyes for boss testing.
				int stack = Terraria.ID.ContentSamples.ItemsByType[ItemID.SuspiciousLookingEye].maxStack;
				caller.Player.QuickSpawnItem(caller.Player.GetSource_GiftOrReward(), ItemID.SuspiciousLookingEye, stack);
				caller.Reply($"Gave {stack} Suspicious Looking Eyes.", Color.LightGreen);
			}
			else if (sub == "build" && args.Length > 1)
				MakeBuild(caller, string.Join(" ", args.Skip(1)));
			else
				caller.Reply(Usage, Color.Orange);
		}

		private static void BeatEverything(CommandCaller caller)
		{
			NPC.downedSlimeKing = NPC.downedBoss1 = NPC.downedBoss2 = NPC.downedQueenBee = NPC.downedBoss3 = NPC.downedDeerclops = true;
			NPC.downedGoblins = NPC.downedPirates = NPC.downedFrost = NPC.downedMartians = true;
			if (!Main.hardMode)
				WorldGen.StartHardmode(); // spreads the Hallow and evil like a real Wall of Flesh kill
			NPC.downedQueenSlime = NPC.downedMechBoss1 = NPC.downedMechBoss2 = NPC.downedMechBoss3 = NPC.downedMechBossAny = true;
			NPC.downedPlantBoss = NPC.downedGolemBoss = NPC.downedFishron = NPC.downedEmpressOfLight = true;
			NPC.downedHalloweenTree = NPC.downedHalloweenKing = NPC.downedChristmasTree = NPC.downedChristmasSantank = NPC.downedChristmasIceQueen = true;
			NPC.downedAncientCultist = NPC.downedTowerSolar = NPC.downedTowerVortex = NPC.downedTowerNebula = NPC.downedTowerStardust = true;
			NPC.downedMoonlord = true;
			caller.Reply("Every boss up to Moon Lord now counts as beaten in this world. Save and quit to keep it.", Color.LightGreen);
		}

		private static void MakeBuild(CommandCaller caller, string name)
		{
			string preset = Presets.FirstOrDefault(p => p.Split('|')[0].Equals(name, StringComparison.OrdinalIgnoreCase))
				?? Presets.FirstOrDefault(p => p.Split('|')[0].StartsWith(name, StringComparison.OrdinalIgnoreCase));
			if (preset == null)
			{
				caller.Reply($"No build called \"{name}\". Try /rpgtest list.", Color.Orange);
				return;
			}
			string[] parts = preset.Split('|');
			Player player = caller.Player;
			var lp = player.GetModPlayer<LevelPlayer>();
			var ap = player.GetModPlayer<AbilityPlayer>();

			// Level 80 with no XP towards Ascension yet.
			lp.Level = Math.Min(80, LevelingConfigMax());
			lp.XP = 0;
			Array.Clear(lp.Stats);
			Array.Clear(lp.Resonance);

			// Stats: 45% / 33% / 22% of the points, each kept under the stat cap; leftovers go to the next stat.
			var stats = parts[1].Split(',').Select(s => ParseStat(s.Trim())).Where(s => s.HasValue).Select(s => s.Value).ToList();
			foreach (var extra in new[] { StatType.Vitality, StatType.Endurance, StatType.Agility })
				if (!stats.Contains(extra)) stats.Add(extra);
			int total = lp.TotalPoints, cap = lp.CurrentStatCap, left = total;
			float[] share = { 0.45f, 0.33f, 0.22f };
			for (int i = 0; i < stats.Count && left > 0; i++)
			{
				int want = i < share.Length ? (int)Math.Round(total * share[i]) : left;
				int put = Math.Min(Math.Min(want, cap), left);
				lp.Stats[(int)stats[i]] = put;
				left -= put;
			}
			for (int i = 0; i < stats.Count && left > 0; i++)
			{
				int room = cap - lp.Stats[(int)stats[i]];
				int put = Math.Min(room, left);
				lp.Stats[(int)stats[i]] += put;
				left -= put;
			}

			// Weapon proficiency: every web at its max level, so the points are there to spend on the build's keystone.
			var pp = player.GetModPlayer<ProficiencyPlayer>();
			for (int t = 0; t < ProficiencyData.TypeCount; t++)
				if (ProficiencyData.InUse((WeaponType)t))
					pp.Level[t] = ProficiencyPlayer.MaxLevelFor((WeaponType)t);

			// Abilities: unlocked and equipped. Boss credit for the slot unlocks too.
			foreach (int boss in new[] { NPCID.KingSlime, NPCID.WallofFlesh, NPCID.TheDestroyer, NPCID.Spazmatism, NPCID.SkeletronPrime,
				NPCID.Plantera, NPCID.Golem, NPCID.MoonLordCore })
				ap.Add(AbilityData.BossKey(boss));
			ap.Equipped.Clear();
			var missing = new List<string>();
			foreach (string a in parts[2].Split(',').Select(x => x.Trim()))
			{
				string lookup = a == "Bard" ? "Pitch Perfect" : a;
				var def = AbilityData.All.FirstOrDefault(d => d != null && d.Name.Equals(lookup, StringComparison.OrdinalIgnoreCase));
				if (def == null) { missing.Add(a); continue; }
				ap.Unlocked.Add(def.Id);
				ap.Equipped.Add(def.Id);
			}
			ap.Sync();

			// Gems: one tier VIII of each, in the inventory, ready to socket.
			foreach (string g in parts[3].Split(',').Select(x => x.Trim()))
			{
				int kind = Enumerable.Range(0, ImbueData.Count).FirstOrDefault(k => ImbueData.Name((ImbueType)k).Equals(g, StringComparison.OrdinalIgnoreCase), -1);
				if (kind < 0) { missing.Add(g); continue; }
				int tier = ImbueData.SingleTier((ImbueType)kind) ? 1 : 8;
				player.QuickSpawnItem(player.GetSource_Misc("rpgtest"), ImbueItem.GetType((ImbueType)kind, tier));
			}

			caller.Reply($"{parts[0]}: level {lp.Level}, stats {string.Join(", ", stats.Where(s => lp.Stats[(int)s] > 0).Select(s => $"{s} {lp.Stats[(int)s]}"))}.", Color.LightGreen);
			caller.Reply("Proficiency webs are at max level: spend the points on the build's keystone in the menu.", Color.LightGreen);
			if (missing.Count > 0)
				caller.Reply("Not found (skipped): " + string.Join(", ", missing), Color.Orange);
		}

		private static int LevelingConfigMax() => Configs.LevelingConfig.Instance.MaxLevel;

		private static StatType? ParseStat(string s)
		{
			if (s.Equals("Deftness", StringComparison.OrdinalIgnoreCase)) return StatType.Throwing;
			return Enum.TryParse(s, true, out StatType st) ? st : null;
		}
	}
}
