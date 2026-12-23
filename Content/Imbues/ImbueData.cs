using System;
using Microsoft.Xna.Framework;

namespace RPGLeveling.Content.Imbues
{
	[System.Flags]
	public enum GearKind
	{
		None = 0,
		Weapon = 1,
		Armor = 2,
		Accessory = 4,
	}

	public enum ImbueType
	{
		Crit,
		CritDamage,
		FlatDamage,
		Damage,
		DamageReduction,
		Defense,
		AttackSpeed,
		MoveSpeed,
		MaxLife,
		MaxMana,
		LifeRegen,
		Lifesteal,
		HealingReceived,
		Thorns,
		Experience,
		Stasis,
		Knockback,
		MiningSpeed,
		Reach,
		FishingPower,
		Luck,
	}

	/// <summary>All imbue numbers live here. Edit this table to rebalance.</summary>
	public static class ImbueData
	{
		public const int Count = 21;
		public const int MaxTier = 10;

		/// <summary>
		/// Damar (19 Dec): one tier above X. A Cursed gem gives more than tier X and raises that gem's total cap,
		/// but every Cursed gem socketed also carries a penalty (see Curse). Stasis has no Cursed version.
		/// </summary>
		public const int CursedTier = 11;

		public static bool IsCursed(int tier) => tier == CursedTier;

		public static bool HasCursed(ImbueType type) => !SingleTier(type);

		/// <summary>Penalties a Cursed gem can carry. Each Cursed gem adds its own, so two of them double it.</summary>
		public enum CurseKind { MaxLifePercent, DamageTakenPercent, AttackSpeedPercent, MoveSpeedPercent, Defense, LifeRegen, ManaCostPercent, DamagePercent }

		/// <summary>The penalty one Cursed gem of this type gives (amounts in the effect's units: 0.05 = 5%).</summary>
		public static (CurseKind Kind, float Amount) Curse(ImbueType type) => type switch
		{
			ImbueType.Crit => (CurseKind.MaxLifePercent, 0.05f),
			ImbueType.CritDamage => (CurseKind.DamageTakenPercent, 0.05f),
			ImbueType.FlatDamage => (CurseKind.AttackSpeedPercent, 0.05f),
			ImbueType.Damage => (CurseKind.MaxLifePercent, 0.05f),
			ImbueType.DamageReduction => (CurseKind.MoveSpeedPercent, 0.08f),
			ImbueType.Defense => (CurseKind.MoveSpeedPercent, 0.08f),
			ImbueType.AttackSpeed => (CurseKind.Defense, 6f),
			ImbueType.MoveSpeed => (CurseKind.Defense, 6f),
			ImbueType.MaxLife => (CurseKind.LifeRegen, 1f),
			ImbueType.MaxMana => (CurseKind.ManaCostPercent, 0.05f),
			ImbueType.LifeRegen => (CurseKind.MaxLifePercent, 0.05f),
			ImbueType.Lifesteal => (CurseKind.LifeRegen, 1f),
			ImbueType.HealingReceived => (CurseKind.DamagePercent, 0.05f),
			ImbueType.Thorns => (CurseKind.DamageTakenPercent, 0.05f),
			ImbueType.Experience => (CurseKind.DamagePercent, 0.05f),
			ImbueType.Knockback => (CurseKind.AttackSpeedPercent, 0.05f),
			ImbueType.MiningSpeed => (CurseKind.MoveSpeedPercent, 0.05f),
			ImbueType.Reach => (CurseKind.Defense, 4f),
			ImbueType.FishingPower => (CurseKind.Defense, 4f),
			ImbueType.Luck => (CurseKind.MaxLifePercent, 0.05f),
			_ => (CurseKind.MaxLifePercent, 0f),
		};

		public static string CurseText(ImbueType type, float times = 1f)
		{
			var (kind, a) = Curse(type);
			a *= times;
			string pct = $"{a * 100f:0.#}%";
			return kind switch
			{
				CurseKind.MaxLifePercent => $"-{pct} max life",
				CurseKind.DamageTakenPercent => $"+{pct} damage taken",
				CurseKind.AttackSpeedPercent => $"-{pct} attack speed",
				CurseKind.MoveSpeedPercent => $"-{pct} movement speed",
				CurseKind.Defense => $"-{a:0} defense",
				CurseKind.LifeRegen => $"-{a:0.#} life regen per second",
				CurseKind.ManaCostPercent => $"+{pct} mana cost",
				CurseKind.DamagePercent => $"-{pct} damage",
				_ => "",
			};
		}

		private readonly record struct Def(string Name, Color Color, float Tier1, float Tier10, float Cap);

		// Values in the units the effect uses: percents as 0.01 = 1%, crit chance in points,
		// life regen in HP per second.
		private static readonly Def[] Defs =
		{
			new("Precision", new Color(160, 80, 255), 1f, 12f, 30f),             // crit chance %
			new("Ferocity", new Color(215, 70, 235), 0.05f, 0.50f, 0.75f),        // crit damage
			new("Edge", new Color(255, 105, 60), 1f, 20f, 40f),                  // flat damage at a 20-tick weapon (Damar 19 Dec: was 1-30, cap 60)
			new("Might", new Color(225, 45, 45), 0.01f, 0.15f, 0.30f),           // % damage
			new("Resilience", new Color(110, 175, 255), 0.01f, 0.10f, 0.25f),       // damage reduction
			new("Fortitude", new Color(55, 115, 255), 1f, 20f, 40f),            // defense
			new("Haste", new Color(210, 35, 95), 0.01f, 0.10f, 0.25f),          // attack speed
			new("Swiftness", new Color(255, 215, 50), 0.02f, 0.20f, 0.40f),      // move speed
			new("Vigor", new Color(55, 205, 85), 10f, 150f, 200f),             // max life
			new("Arcana", new Color(40, 215, 235), 5f, 60f, 100f),               // max mana
			new("Renewal", new Color(120, 240, 150), 0.5f, 4f, 8f),               // life regen HP/s (19 Dec: was 6, cap 12)
			new("Thirst", new Color(25, 140, 75), 0.003f, 0.03f, 0.05f),         // lifesteal (weak on purpose)
			new("Mending", new Color(175, 255, 120), 0.02f, 0.25f, 0.40f),       // healing received (not potions)
			new("Brambles", new Color(40, 70, 190), 0.05f, 0.50f, 1.00f),       // thorns
			new("Insight", new Color(255, 245, 200), 0.02f, 0.20f, 0.40f),       // XP gained from kills and mining
			new("Stasis", new Color(105, 105, 118), 1f, 1f, 1f),                  // stops all XP gain (one tier only)
			new("Impact", new Color(240, 140, 40), 0.05f, 0.40f, 0.60f),          // knockback
			new("Delving", new Color(200, 150, 90), 0.03f, 0.25f, 0.40f),         // mining speed (faster pickaxes, drills)
			new("Reach", new Color(230, 190, 120), 1f, 4f, 6f),                   // extra tile reach
			new("Lure", new Color(90, 190, 215), 2f, 20f, 30f),                   // fishing power
			new("Fortune", new Color(150, 230, 90), 0.01f, 0.10f, 0.20f),         // luck
		};

		public static string Name(ImbueType type) => Defs[(int)type].Name;

		public static Color Color(ImbueType type) => Defs[(int)type].Color;

		/// <summary>Effect of one gem, interpolated linearly from tier 1 to tier 10.</summary>
		public static float Value(ImbueType type, int tier)
		{
			Def d = Defs[(int)type];
			if (IsCursed(tier))
				return d.Tier10 * Common.Configs.LevelingConfig.Instance.CursedGemPowerPercent / 100f;
			// Damar (19 Dec): early tiers were too strong. Progress from tier I to X follows a curve (config, 1.5 by
			// default), so tier III gives about half of what a straight line gave, while tier I and X stay put.
			var cfg = Common.Configs.LevelingConfig.Instance;
			float curve = Math.Clamp(cfg.GemTierCurve, 1f, 3f);
			// Damar (23 Dec): tier X is held to a share of the full cap (60% by default), so filling a cap takes two
			// high-tier gems. The curve from tier I keeps its shape and scales down to the new top.
			float top = d.Tier10;
			int share = Math.Clamp(cfg.GemTopTierCapSharePercent, 10, 100);
			if (share < 100 && d.Tier10 > d.Tier1)
				top = Math.Max(d.Tier1, Math.Min(d.Tier10, d.Cap * cfg.GemCapPercent / 100f * share / 100f));
			return d.Tier1 + (top - d.Tier1) * MathF.Pow((tier - 1) / (MaxTier - 1f), curve);
		}

		/// <summary>
		/// Which gear each gem fits (when "Gems only fit some gear" is on). Offense goes on weapons, defense on
		/// armor, and general bonuses on armor and accessories. Edit here to change it.
		/// </summary>
		/// Damar (17 Dec): accessories take every gem. Weapons and tools only take weapon gems, armor only
		/// armor gems, and a few gems fit accessories alone.
		public static GearKind Fits(ImbueType type) => type switch
		{
			ImbueType.Crit or ImbueType.CritDamage or ImbueType.FlatDamage or ImbueType.Lifesteal or ImbueType.Damage
				or ImbueType.AttackSpeed or ImbueType.Knockback or ImbueType.MiningSpeed or ImbueType.Reach
				=> GearKind.Weapon | GearKind.Accessory,
			ImbueType.DamageReduction or ImbueType.Defense or ImbueType.Thorns or ImbueType.MoveSpeed or ImbueType.MaxLife
				or ImbueType.MaxMana or ImbueType.LifeRegen or ImbueType.HealingReceived
				=> GearKind.Armor | GearKind.Accessory,
			ImbueType.Stasis => GearKind.Weapon | GearKind.Armor | GearKind.Accessory,
			_ => GearKind.Accessory, // Insight, Lure, Fortune
		};

		/// <summary>
		/// Gems that, socketed in a minion or sentry staff, work on that staff's summons only (Damar, 19 Dec), not on you.
		/// </summary>
		public static bool IsSummonGem(ImbueType type) => type is ImbueType.Crit or ImbueType.CritDamage or ImbueType.FlatDamage
			or ImbueType.Lifesteal or ImbueType.Damage or ImbueType.Knockback;

		public static string FitsText(GearKind kind)
		{
			var parts = new System.Collections.Generic.List<string>();
			if (kind.HasFlag(GearKind.Weapon)) parts.Add("weapons");
			if (kind.HasFlag(GearKind.Armor)) parts.Add("armor");
			if (kind.HasFlag(GearKind.Accessory)) parts.Add("accessories");
			return string.Join(" and ", parts);
		}

		/// <summary>Most a player can get from all imbues of this type together.</summary>
		public static float Cap(ImbueType type) => Defs[(int)type].Cap;

		public static string Format(ImbueType type, float v) => type switch
		{
			ImbueType.Crit => $"+{v:0.#}% critical strike chance",
			ImbueType.CritDamage => $"+{v * 100:0.#}% critical strike damage",
			ImbueType.FlatDamage => $"+{v:0.#} damage (20-tick weapon)",
			ImbueType.Damage => $"+{v * 100:0.#}% damage",
			ImbueType.DamageReduction => $"+{v * 100:0.#}% damage reduction",
			ImbueType.Defense => $"+{v:0.#} defense",
			ImbueType.AttackSpeed => $"+{v * 100:0.#}% attack speed",
			ImbueType.MoveSpeed => $"+{v * 100:0.#}% movement speed",
			ImbueType.MaxLife => $"+{v:0} max life",
			ImbueType.MaxMana => $"+{v:0} max mana",
			ImbueType.LifeRegen => $"+{v:0.#} life per second",
			ImbueType.Lifesteal => $"Heal {v * 100:0.#}% of damage dealt",
			ImbueType.HealingReceived => $"+{v * 100:0.#}% healing received (not potions)",
			ImbueType.Thorns => $"Attackers take {v * 100:0.#}% of the damage back",
			ImbueType.Experience => $"+{v * 100:0.#}% experience from kills and mining",
			ImbueType.Knockback => $"+{v * 100:0.#}% knockback",
			ImbueType.MiningSpeed => $"+{v * 100:0.#}% mining speed",
			ImbueType.Reach => $"+{v:0.#} tile reach",
			ImbueType.FishingPower => $"+{v:0} fishing power",
			ImbueType.Luck => $"+{v:0.00} luck",
			ImbueType.Stasis => "You gain no experience while it is socketed in gear you use (overrides Insight)",
			_ => "",
		};

		/// <summary>Gems that come in one tier only and never drop: they are crafted on purpose.</summary>
		public static bool SingleTier(ImbueType type) => type == ImbueType.Stasis;

		public static string Describe(ImbueType type, int tier) => Format(type, Value(type, tier));

		public static string Roman(int tier) => tier switch
		{
			1 => "I", 2 => "II", 3 => "III", 4 => "IV", 5 => "V",
			6 => "VI", 7 => "VII", 8 => "VIII", 9 => "IX", 10 => "X", CursedTier => "Cursed",
			_ => tier.ToString(),
		};

		/// <summary>Packs a socket into one int: 0 means empty.</summary>
		public static int Pack(ImbueType type, int tier) => ((int)type + 1) + tier * 100;

		public static bool Unpack(int packed, out ImbueType type, out int tier)
		{
			type = default;
			tier = packed / 100;
			int t = packed % 100 - 1;
			if (packed <= 0 || t < 0 || t >= Count || tier < 1 || tier > CursedTier || (tier == CursedTier && !HasCursed((ImbueType)t)))
				return false;
			type = (ImbueType)t;
			return true;
		}
	}
}
