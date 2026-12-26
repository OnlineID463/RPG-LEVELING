using System;
using System.Linq;
using RPGLeveling.Common.Abilities;
using RPGLeveling.Common.Proficiency;
using RPGLeveling.Content.Imbues;
using Terraria;

namespace RPGLeveling.Common.Players
{
	/// <summary>
	/// A title for the build a character is going for (Damar, 17 Dec). Cosmetic only. It weighs where every point went
	/// (stats, proficiency webs, socketed gems, some abilities), finds the main and second focus, and picks a name
	/// from the focus and how much has been invested, so the same ratio with more points gets a grander name
	/// ("Tosser" early, "Ninja" late). Builds with no clear focus are "Freelancer".
	/// </summary>
	public static class BuildTitle
	{
		const int N = 12; // StatType count

		/// <summary>Rank names per stat, from little invested to a lot (4 tiers).</summary>
		static readonly string[][] Ranks =
		{
			new[] { "Survivor", "Bulwark", "Colossus", "Titan" },               // Vitality
			new[] { "Brawler", "Warrior", "Gladiator", "Warlord" },              // Strength
			new[] { "Duelist", "Swashbuckler", "Blademaster", "Sword Saint" },  // Finesse
			new[] { "Hunter", "Marksman", "Sharpshooter", "Deadeye" },          // Dexterity
			new[] { "Tosser", "Knifethrower", "Shinobi", "Ninja" },             // Deftness (throwing)
			new[] { "Apprentice", "Mage", "Sorcerer", "Archmage" },             // Intelligence
			new[] { "Acolyte", "Mystic", "Sage", "Oracle" },                    // Wisdom
			new[] { "Caller", "Summoner", "Conjurer", "Lord of Hosts" },        // Spirit
			new[] { "Recruit", "Tactician", "Commander", "Warmaster" },         // Command
			new[] { "Guard", "Defender", "Juggernaut", "Unbreakable" },         // Endurance
			new[] { "Runner", "Scout", "Windwalker", "Phantom" },               // Agility
			new[] { "Helper", "Medic", "Cleric", "Saint" },                     // Devotion
		};

		/// <summary>Adjective a second focus adds in front.</summary>
		static readonly string[] Flavour =
		{
			"Stalwart", "Mighty", "Nimble", "Keen-eyed", "Sly", "Arcane",
			"Wise", "Spirited", "Commanding", "Ironclad", "Swift", "Devoted",
		};

		/// <summary>Hand-picked names for iconic pairs at the two highest tiers: (main, second) -> name.</summary>
		static readonly (StatType A, StatType B, string Mid, string High)[] Pairs =
		{
			(StatType.Strength, StatType.Endurance, "Knight", "Juggernaut Knight"),
			(StatType.Strength, StatType.Vitality, "Berserker", "Warbringer"),
			(StatType.Strength, StatType.Agility, "Raider", "Blade Dancer"),
			(StatType.Strength, StatType.Devotion, "Templar", "Paladin"),
			(StatType.Finesse, StatType.Agility, "Fencer", "Wind Blade"),
			(StatType.Dexterity, StatType.Agility, "Ranger", "Windrunner"),
			(StatType.Dexterity, StatType.Vitality, "Gunslinger", "Iron Gunner"),
			(StatType.Dexterity, StatType.Throwing, "Skirmisher", "Trickshot"),
			(StatType.Throwing, StatType.Agility, "Rogue", "Shadow"),
			(StatType.Throwing, StatType.Strength, "Hurler", "Siegebreaker"),
			(StatType.Intelligence, StatType.Wisdom, "Scholar", "Grand Magus"),
			(StatType.Intelligence, StatType.Devotion, "Priest", "High Priest"),
			(StatType.Intelligence, StatType.Vitality, "Battlemage", "Spellblade"),
			(StatType.Intelligence, StatType.Agility, "Spellslinger", "Storm Caller"),
			(StatType.Wisdom, StatType.Devotion, "Healer", "Lightbringer"),
			(StatType.Spirit, StatType.Command, "Beastmaster", "Overlord"),
			(StatType.Spirit, StatType.Devotion, "Shaman", "Spirit Warden"),
			(StatType.Command, StatType.Endurance, "Warden", "Castellan"),
			(StatType.Command, StatType.Spirit, "Engineer", "Siege Master"),
			(StatType.Endurance, StatType.Vitality, "Tank", "Immovable"),
			(StatType.Endurance, StatType.Devotion, "Guardian", "Aegis"),
			(StatType.Agility, StatType.Throwing, "Assassin", "Nightblade"),
			(StatType.Agility, StatType.Finesse, "Acrobat", "Tempest"),
			(StatType.Devotion, StatType.Vitality, "Protector", "Martyr"),
		};

		/// <summary>Music builds (Pitch Perfect equipped): Damar's Bard subclass leans magic, Devotion and crit.</summary>
		static readonly string[] Bard = { "Busker", "Bard", "Virtuoso", "Maestro" };

		/// <summary>The title to show: the one the player picked, else a secret or rush title, else the build's.</summary>
		public static string For(Player p)
		{
			if (p.GetModPlayer<TitlePlayer>().Chosen is string chosen)
				return chosen;
			if (p.GetModPlayer<Secrets.SecretPlayer>().Title is string secret)
				return secret;
			if (p.GetModPlayer<Bosses.RushChampionPlayer>().Champion)
				return Bosses.RushChampionPlayer.TitleName;
			return FromBuild(p);
		}

		/// <summary>The title from where the points went, ignoring picked, secret and rush titles.</summary>
		public static string FromBuild(Player p)
		{
			float[] w = Weights(p);
			float total = w.Sum();
			if (total < 6f)
				return "Freelancer";
			var order = Enumerable.Range(0, N).OrderByDescending(i => w[i]).ToArray();
			int a = order[0], b = order[1];
			float shareA = w[a] / total, shareB = w[b] / total;
			// No clear focus: points spread thin across many stats.
			if (shareA < 0.22f)
				return "Freelancer";

			int tier = total < 25 ? 0 : total < 60 ? 1 : total < 110 ? 2 : 3;

			if (p.GetModPlayer<AbilityPlayer>().Has(AbilityId.Bard) && (a == (int)StatType.Intelligence || a == (int)StatType.Devotion || b == (int)StatType.Devotion))
				return Bard[tier];

			bool secondMatters = shareB >= shareA * 0.6f;
			if (secondMatters && tier >= 1)
				foreach (var pr in Pairs)
					if ((int)pr.A == a && (int)pr.B == b)
						return tier >= 3 || tier == 2 && shareB >= shareA * 0.8f ? pr.High : pr.Mid;

			string name = Ranks[a][tier];
			// A very lopsided build is a "pure" one; an even split adds the second focus as a flavour word.
			if (shareA >= 0.7f && tier >= 2)
				return "True " + name;
			return secondMatters ? $"{Flavour[b]} {name}" : name;
		}

		/// <summary>Points per stat from every progression system. Stats count 1 each; proficiency ranks and gems
		/// are mapped to the stat they play like.</summary>
		public static float[] Weights(Player p)
		{
			var w = new float[N];
			var lp = p.GetModPlayer<LevelPlayer>();
			for (int i = 0; i < N; i++)
				w[i] = lp.Stats[i];

			var pp = p.GetModPlayer<ProficiencyPlayer>();
			void Web(WeaponType t, StatType s, float per = 0.5f) => w[(int)s] += pp.Ranks[(int)t].Sum() * per;
			Web(WeaponType.Melee, StatType.Strength);
			Web(WeaponType.Whips, StatType.Command);
			Web(WeaponType.Guns, StatType.Dexterity);
			Web(WeaponType.Bows, StatType.Dexterity);
			Web(WeaponType.Throwing, StatType.Throwing);
			Web(WeaponType.Magic, StatType.Intelligence);
			Web(WeaponType.Minions, StatType.Spirit);

			// Gems: a share of a full-tier gem counts like a few stat points.
			void Gem(ImbueType g, StatType s) => w[(int)s] += Math.Min(1f, lp.Imbue(g) / Math.Max(0.0001f, ImbueData.Value(g, ImbueData.MaxTier))) * 4f;
			Gem(ImbueType.MaxLife, StatType.Vitality);
			Gem(ImbueType.LifeRegen, StatType.Vitality);
			Gem(ImbueType.Defense, StatType.Endurance);
			Gem(ImbueType.DamageReduction, StatType.Endurance);
			Gem(ImbueType.Thorns, StatType.Endurance);
			Gem(ImbueType.MaxMana, StatType.Intelligence);
			Gem(ImbueType.MoveSpeed, StatType.Agility);
			Gem(ImbueType.AttackSpeed, StatType.Agility);
			Gem(ImbueType.HealingReceived, StatType.Devotion);
			Gem(ImbueType.Crit, StatType.Finesse);
			Gem(ImbueType.CritDamage, StatType.Finesse);
			return w;
		}
	}
}
