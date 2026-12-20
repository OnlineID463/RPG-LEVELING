namespace RPGLeveling.Common.Players
{
	/// <summary>Base stats, bought with points from leveling up.</summary>
	public enum StatType
	{
		Vitality,     // life, tank
		Strength,     // true melee (swinging the weapon itself)
		Finesse,      // melee projectiles and speed: yoyos, spears, flails, boomerangs
		Dexterity,    // bows, guns, launchers
		Throwing,     // shown as "Deftness": throwing weapons, consumable thrown weapons
		Intelligence, // magic damage and mana pool
		Wisdom,       // mana regen, mana cost, magic crit
		Spirit,       // minions
		Command,      // whips and sentries
		Endurance,    // defense, damage reduction, enemy aggro
		Agility,      // move speed, attack speed, dodge
		Devotion,     // healing received and an aura that protects nearby allies
	}

	/// <summary>Post-cap stats, bought with Resonance points earned from XP after the max level.</summary>
	public enum ResonanceType
	{
		CritDamage,
		BossSlayer,
		Lifesteal,
		ArmorPenetration,
		Dodge,
		ManaEfficiency,
		AmmoSaving,
		Luck,
		Aptitude,
	}

	public static class StatInfo
	{
		public const int Count = 12;
		public const int ResonanceCount = 9;

		/// <summary>Display name. The Throwing stat is called Deftness so it doesn't share a name with the Throwing proficiency web.</summary>
		public static string Name(StatType stat) => stat == StatType.Throwing ? "Deftness" : stat.ToString();

		public static string Description(StatType stat) => stat switch
		{
			StatType.Vitality => "+5 max life per point, +0.5 life regen per 10 points",
			StatType.Strength => "+1% melee damage, +1% knockback, +0.5% true melee damage (hits with the weapon itself)",
			StatType.Finesse => "+0.5% melee damage, +0.75% melee speed, +0.5% melee crit (yoyos, spears, flails)",
			StatType.Dexterity => "+1.5% ranged damage and +0.5% ranged crit (bows, guns, launchers)",
			StatType.Throwing => "+2% damage and +1% crit with thrown weapons (knives, shuriken, javelins, grenades)",
			StatType.Intelligence => "+1.5% magic damage and +2 max mana",
			StatType.Wisdom => "+0.5 mana regen, -0.3% mana cost, +0.5% magic crit and +0.5% magic speed",
			StatType.Spirit => "+1.5% summon damage, +1 minion slot per 20 points",
			StatType.Command => "+1% whip speed, +1% whip range, +1% summon damage, +1 sentry slot per 15 points",
			StatType.Endurance => "+0.5 defense, +0.3% damage reduction, enemies target you more",
			StatType.Agility => "+0.5% move speed, +0.5% attack speed, +0.1% dodge chance",
			StatType.Devotion => "+1.5% healing received, a little enemy attention; nearby allies get +0.2% damage reduction per point",
			_ => "",
		};

		public static string Name(ResonanceType r) => r switch
		{
			ResonanceType.CritDamage => "Crit Damage",
			ResonanceType.BossSlayer => "Boss Slayer",
			ResonanceType.ArmorPenetration => "Armor Pen.",
			ResonanceType.ManaEfficiency => "Mana Efficiency",
			ResonanceType.AmmoSaving => "Ammo Saving",
			_ => r.ToString(),
		};

		public static string Description(ResonanceType r) => r switch
		{
			ResonanceType.CritDamage => "+2% critical hit damage per point",
			ResonanceType.BossSlayer => "+1% damage against bosses per point",
			ResonanceType.Lifesteal => "Heal 0.1% of damage dealt per point",
			ResonanceType.ArmorPenetration => "+1 armor penetration per point",
			ResonanceType.Dodge => "+0.2% chance to dodge a hit per point",
			ResonanceType.ManaEfficiency => "-0.5% mana cost per point",
			ResonanceType.AmmoSaving => "+1% chance not to use ammo per point",
			ResonanceType.Luck => "+0.01 luck per point",
			ResonanceType.Aptitude => "+0.5 AP per point (2 points = 1 AP), on top of the level cap",
			_ => "",
		};
	}
}
