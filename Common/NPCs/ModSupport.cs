using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.NPCs
{
	public enum BossRole { Boss, Part, Miniboss }

	/// <summary>
	/// Where add-on mods plug in support for another mod, so this mod needs no code for any of them (Damar, 29 Dec: "the
	/// base verson of our mod can be used with any mod ... just requiring an addon"). An add-on lists this mod in its
	/// modReferences and calls these from PostSetupContent. With no add-on, everything here answers "nothing extra".
	/// </summary>
	public class ModSupport : ModSystem
	{
		private static readonly Dictionary<int, (Func<int> Level, BossRole Role, float XPShare)> bosses = new();
		private static readonly HashSet<int> dummies = new();
		private static readonly Dictionary<int, int> thrownBranches = new();
		private static readonly List<(Func<int> Extra, Func<bool> Beaten, string Boss)> capSteps = new();
		private static readonly List<Func<NPC, float>> healthBoosts = new();
		private static readonly List<Func<float>> damageShares = new();
		private static readonly List<int> effectIcons = new();
		private static readonly List<Func<Player, int, int>> hitChanges = new();
		private static readonly List<(string Name, Func<Player, bool> IsIn, Func<(int Min, int Max)> Range)> biomes = new();
		private static readonly Dictionary<int, Func<(int Min, int Max)?>> enemies = new();

		// ---------- What add-ons call ----------

		/// <summary>Gives a modded NPC its own level, and says whether it's a boss, a boss's part or a miniboss. Bosses fought
		/// together, or that split, each give their share of one boss's XP.</summary>
		public static void AddBoss(int type, BossRole role, Func<int> level, float xpShare = 1f) => bosses[type] = (level, role, xpShare);

		/// <summary>
		/// Adds a modded biome with its own enemy levels, also shown on the biome banner. Biomes are asked in the order they were
		/// added, after the Dungeon, the Temple and the Pillars and before every other vanilla biome.
		/// </summary>
		public static void AddBiome(string name, Func<Player, bool> isIn, Func<(int Min, int Max)> range) => biomes.Add((name, isIn, range));

		/// <summary>Gives an ordinary enemy its own level range wherever it spawns, or null for the normal rules. One spawned by
		/// another NPC still takes that NPC's level.</summary>
		public static void AddEnemy(int type, Func<(int Min, int Max)?> range) => enemies[type] = range;

		/// <summary>Marks an NPC as a training dummy: no level, XP or proficiency.</summary>
		public static void AddDummy(int type) => dummies.Add(type);

		/// <summary>
		/// Raises the level cap after the Moon Lord: once beaten() is true, the cap is the max level plus extra(). With several
		/// steps, or several add-ons, the highest one reached counts. The boss is named to follow "beat", or null for a step
		/// that comes with the Moon Lord.
		/// </summary>
		public static void AddCapStep(Func<int> extra, Func<bool> beaten, string boss) => capSteps.Add((extra, beaten, boss));

		/// <summary>
		/// For a mod with a mode that makes bosses harder. healthAlready: how many times its normal health the mod has already
		/// given this boss (1 = none). damageShare: the share of our extra boss damage that still applies (1 = all of it).
		/// </summary>
		public static void AddBossBoost(Func<NPC, float> healthAlready, Func<float> damageShare)
		{
			healthBoosts.Add(healthAlready);
			damageShares.Add(damageShare);
		}

		/// <summary>Which branch of the Throwing web a modded thrown weapon belongs to: 0 knives and stars, 1 javelins and
		/// bones, 2 explosives. Weapons that aren't listed count as 0.</summary>
		public static void SetThrownBranch(int itemType, int branch) => thrownBranches[itemType] = branch;

		/// <summary>Shows another word for Throwing in the menus, for a mod with its own name for it ("Rogue").</summary>
		public static void RenameThrowing(string name)
		{
			ThrowingName = name;
			string Swap(string text) => text.Replace("Throwing", name).Replace("throwing", name.ToLowerInvariant());
			var web = Proficiency.ProficiencyData.Trees[(int)Proficiency.WeaponType.Throwing];
			for (int i = 0; i < web.Length; i++)
				web[i] = web[i] with { Name = Swap(web[i].Name), Text = Swap(web[i].Text) };
			var quickHands = Abilities.AbilityData.Get(Abilities.AbilityId.QuickHands);
			quickHands.Effect = Swap(quickHands.Effect);
		}

		/// <summary>Makes a node bonus of the add-on's own, drawn with this item's icon. The add-on reads it with
		/// ProficiencyPlayer.SubValue and applies it itself. Call it before SwapSubNode.</summary>
		public static Proficiency.NodeEffect AddNodeEffect(int iconItem)
		{
			effectIcons.Add(iconItem);
			return (Proficiency.NodeEffect)(FirstAddedEffect + effectIcons.Count - 1);
		}

		/// <summary>
		/// Gives a sub node another bonus: the outermost one in this web and weapon bucket that still gives the old effect.
		/// It keeps its place, cost and points spent. False if there is none left.
		/// </summary>
		public static bool SwapSubNode(Proficiency.WeaponType web, int bucket, Proficiency.NodeEffect old, Proficiency.NodeEffect effect, float value, string text)
		{
			var tree = Proficiency.ProficiencyData.Trees[(int)web];
			for (int i = tree.Length - 1; i >= 0; i--)
				if (Proficiency.ProficiencyData.IsSub(web, i) && tree[i].Bucket == bucket && tree[i].Effect == old)
				{
					tree[i] = tree[i] with { Effect = effect, PerRank = value, Text = text };
					return true;
				}
			return false;
		}

		/// <summary>
		/// Adds an ability to the Abilities tab. The key names it in save files, so never change it. The add-on applies the
		/// effect itself, asking AbilityPlayer.Has with the id this returns. Needs can count the add-on's own keys
		/// (AbilityPlayer.Add), or AbilityData.BossKey for a boss.
		/// </summary>
		public static Abilities.AbilityId AddAbility(Mod mod, string key, string name, Abilities.AbilityCategory category, Abilities.AbilityTag tags,
			int cost, int iconItem, string effect, bool hardmode, params Abilities.Requirement[] needs) =>
			Abilities.AbilityData.AddFromAddon(new Abilities.AbilityDef
			{
				AddonKey = $"{mod.Name}/{key}", Name = name, Category = category, AddonTags = tags, Cost = cost, Icon = iconItem, Effect = effect,
				AddonHardmode = hardmode, Needs = needs,
			});

		/// <summary>Runs on a player's own client when they get credit for a beaten boss (its NPC type). Titles are given with
		/// TitlePlayer.Earn.</summary>
		public static event Action<Player, int> BossBeaten;

		/// <summary>Changes a hit a player is about to take, after defense and before Stagger and Soul Link see it. Gets the
		/// player and the damage, and returns the new damage. Runs on that player's own client, never for PvP.</summary>
		public static void AddHitChange(Func<Player, int, int> change) => hitChanges.Add(change);

		// ---------- What this mod asks ----------

		internal static int ChangeHit(Player player, int damage)
		{
			foreach (var change in hitChanges)
				damage = Math.Max(1, change(player, damage));
			return damage;
		}

		internal static void TellBossBeaten(Player player, int npcType) => BossBeaten?.Invoke(player, npcType);

		private static readonly int FirstAddedEffect = Enum.GetValues<Proficiency.NodeEffect>().Length;

		/// <summary>How many node effects there are, add-ons' own included.</summary>
		public static int EffectCount => FirstAddedEffect + effectIcons.Count;

		/// <summary>The icon of an add-on's node effect, or 0 if it isn't one.</summary>
		public static int EffectIcon(Proficiency.NodeEffect effect) =>
			(int)effect >= FirstAddedEffect && (int)effect < EffectCount ? effectIcons[(int)effect - FirstAddedEffect] : 0;

		/// <summary>The word the menus show for thrown weapons.</summary>
		public static string ThrowingName { get; private set; } = "Throwing";

		public static int ThrownBranch(int itemType) => thrownBranches.TryGetValue(itemType, out int branch) ? branch : 0;

		/// <summary>The most levels any add-on adds to the max level.</summary>
		public static int ExtraLevels
		{
			get
			{
				int most = 0;
				foreach (var step in capSteps)
					most = Math.Max(most, step.Extra());
				return most;
			}
		}

		/// <summary>The extra levels open in this world now. Only counts once the Moon Lord is beaten.</summary>
		public static int ExtraLevelsNow
		{
			get
			{
				int most = 0;
				foreach (var step in capSteps)
					if (step.Extra() > most && step.Beaten())
						most = step.Extra();
				return most;
			}
		}

		/// <summary>The boss that raises the cap next after the Moon Lord, or null.</summary>
		public static string NextCapBoss
		{
			get
			{
				int now = ExtraLevelsNow, best = int.MaxValue;
				string boss = null;
				foreach (var step in capSteps)
					if (step.Extra() > now && step.Extra() < best)
						(best, boss) = (step.Extra(), step.Boss);
				return boss;
			}
		}

		public static float BossHealthAlready(NPC npc)
		{
			float most = 1f;
			foreach (var boost in healthBoosts)
				most = Math.Max(most, boost(npc));
			return most;
		}

		public static float BossDamageShare
		{
			get
			{
				float least = 1f;
				foreach (var share in damageShares)
					least = Math.Min(least, share());
				return least;
			}
		}

		/// <summary>The added biome this player is in, or -1.</summary>
		public static int BiomeOf(Player p)
		{
			for (int i = 0; i < biomes.Count; i++)
				if (biomes[i].IsIn(p))
					return i;
			return -1;
		}

		public static string BiomeName(int biome) => biomes[biome].Name;
		public static (int Min, int Max) BiomeRange(int biome) => biomes[biome].Range();

		/// <summary>A level from an enemy's own range, or null if it follows the normal rules.</summary>
		public static int? EnemyLevel(int type)
		{
			if (!enemies.TryGetValue(type, out var range) || range() is not (int min, int max))
				return null;
			return Main.rand.Next(Math.Min(min, max), Math.Max(min, max) + 1);
		}

		public static int? Level(int type) => bosses.TryGetValue(type, out var b) ? b.Level() : null;
		public static float XPShare(int type) => bosses.TryGetValue(type, out var b) ? b.XPShare : 1f;
		public static bool IsBoss(int type) => bosses.TryGetValue(type, out var b) && b.Role == BossRole.Boss;
		public static bool IsPart(int type) => bosses.TryGetValue(type, out var b) && b.Role == BossRole.Part;
		public static bool IsDummy(NPC npc) => npc.type == NPCID.TargetDummy || dummies.Contains(npc.type);

		public override void Unload()
		{
			bosses.Clear();
			dummies.Clear();
			thrownBranches.Clear();
			ThrowingName = "Throwing";
			capSteps.Clear();
			healthBoosts.Clear();
			damageShares.Clear();
			effectIcons.Clear();
			biomes.Clear();
			enemies.Clear();
			BossBeaten = null;
			hitChanges.Clear();
			Abilities.AbilityData.RemoveAddons();
		}
	}

	/// <summary>Tells a player running a mod we have an add-on for that the add-on is missing.</summary>
	public class MissingAddonNotice : ModPlayer
	{
		private static readonly (string Mod, string Addon)[] Addons = { ("FargowiltasSouls", "RPGLevelingFargos"), ("CalamityMod", "RPGLevelingCalamity") };

		public override void OnEnterWorld()
		{
			foreach (var (mod, addon) in Addons)
				if (ModLoader.TryGetMod(mod, out Mod other) && !ModLoader.HasMod(addon))
					Main.NewText($"{Mod.DisplayName}: get the {addon} add-on for full support of {other.DisplayName}.", 255, 214, 120);
		}
	}
}
