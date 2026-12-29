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
		private static readonly Dictionary<int, (Func<int> Level, BossRole Role)> bosses = new();
		private static readonly HashSet<int> dummies = new();

		/// <summary>Levels added to the max level, for bosses that come after the Moon Lord.</summary>
		public static Func<int> ExtraMaxLevels;

		/// <summary>How many times its normal health another mod has already given this boss (1 = none).</summary>
		public static Func<NPC, float> BossHealthAlready;

		/// <summary>The share of a boss's extra level damage that still applies (1 = all of it).</summary>
		public static Func<float> BossDamageShare;

		public static int ExtraLevels => ExtraMaxLevels?.Invoke() ?? 0;

		/// <summary>Gives a modded NPC its own level, and says whether it's a boss, a boss's part or a miniboss.</summary>
		public static void AddBoss(int type, BossRole role, Func<int> level) => bosses[type] = (level, role);

		/// <summary>Marks an NPC as a training dummy: no level, XP or proficiency.</summary>
		public static void AddDummy(int type) => dummies.Add(type);

		public static int? Level(int type) => bosses.TryGetValue(type, out var b) ? b.Level() : null;
		public static bool IsBoss(int type) => bosses.TryGetValue(type, out var b) && b.Role == BossRole.Boss;
		public static bool IsPart(int type) => bosses.TryGetValue(type, out var b) && b.Role == BossRole.Part;
		public static bool IsDummy(NPC npc) => npc.type == NPCID.TargetDummy || dummies.Contains(npc.type);

		public override void Unload()
		{
			bosses.Clear();
			dummies.Clear();
			ExtraMaxLevels = null;
			BossHealthAlready = null;
			BossDamageShare = null;
		}
	}

	/// <summary>Tells a player running a mod we have an add-on for that the add-on is missing.</summary>
	public class MissingAddonNotice : ModPlayer
	{
		private static readonly (string Mod, string Addon)[] Addons = { ("FargowiltasSouls", "RPGLevelingFargos") };

		public override void OnEnterWorld()
		{
			foreach (var (mod, addon) in Addons)
				if (ModLoader.TryGetMod(mod, out Mod other) && !ModLoader.HasMod(addon))
					Main.NewText($"{Mod.DisplayName}: get the {addon} add-on for full support of {other.DisplayName}.", 255, 214, 120);
		}
	}
}
