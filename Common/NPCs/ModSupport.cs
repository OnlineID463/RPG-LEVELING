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

		// ---------- What add-ons call ----------

		/// <summary>Gives a modded NPC its own level, and says whether it's a boss, a boss's part or a miniboss. Bosses fought
		/// together, or that split, each give their share of one boss's XP.</summary>
		public static void AddBoss(int type, BossRole role, Func<int> level, float xpShare = 1f) => bosses[type] = (level, role, xpShare);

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

		// ---------- What this mod asks ----------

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
