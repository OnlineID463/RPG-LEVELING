using System.Collections.Generic;
using RPGLeveling.Common.Configs;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.NPCs
{
	/// <summary>
	/// Fargo's Souls support (Damar, 29 Dec: "lets have them from level 80 to 120 in progressive order", "raise the cap to
	/// 100"). Everything is looked up by name, so neither mod is needed; without Fargo's Souls nothing here applies.
	/// </summary>
	public class FargosBosses : ModSystem
	{
		private enum Role { Boss, Part, Miniboss }

		// NPC name in Fargo's Souls -> its field in the level table, and what it counts as. The Champions aren't flagged as
		// bosses in Fargo's code, so they need this to be treated as bosses at all.
		private static readonly (string Npc, string Key, Role Role)[] List =
		{
			("TrojanSquirrel", "TrojanSquirrel", Role.Boss), ("TrojanSquirrelHead", "TrojanSquirrel", Role.Part),
			("TrojanSquirrelArms", "TrojanSquirrel", Role.Part),
			("Escarghost", "Escarghost", Role.Miniboss), ("Tyrantlion", "Tyrantlion", Role.Miniboss),
			("CursedCoffin", "CursedCoffin", Role.Boss), ("CursedSpirit", "CursedCoffin", Role.Part),
			("DragonSnatcher", "DragonSnatcher", Role.Miniboss),
			("DeviBoss", "Deviantt", Role.Boss), ("BanishedBaron", "BanishedBaron", Role.Boss), ("Lifelight", "Lifelight", Role.Boss),
			("TimberChampion", "ChampionOfTimber", Role.Boss), ("TimberChampionHead", "ChampionOfTimber", Role.Boss), // its second form
			("TerraChampion", "ChampionOfTerra", Role.Boss), ("TerraChampionBody", "ChampionOfTerra", Role.Part),
			("TerraChampionTail", "ChampionOfTerra", Role.Part),
			("EarthChampion", "ChampionOfEarth", Role.Boss), ("EarthChampionHand", "ChampionOfEarth", Role.Part),
			("NatureChampion", "ChampionOfNature", Role.Boss), ("NatureChampionHead", "ChampionOfNature", Role.Part),
			("LifeChampion", "ChampionOfLife", Role.Boss), ("ShadowChampion", "ChampionOfShadow", Role.Boss),
			("SpiritChampion", "ChampionOfSpirit", Role.Boss), ("SpiritChampionHand", "ChampionOfSpirit", Role.Part),
			("WillChampion", "ChampionOfWill", Role.Boss), ("CosmosChampion", "Eridanus", Role.Boss),
			("AbomBoss", "Abominationn", Role.Boss), ("AbomSaucer", "Abominationn", Role.Part),
			("MutantBoss", "Mutant", Role.Boss), ("MutantIllusion", "Mutant", Role.Part),
		};

		private static readonly Dictionary<int, (string Key, Role Role)> found = new();
		private static int superDummy = -1;

		public static bool Loaded { get; private set; }

		private static Mod soulsMod;

		/// <summary>Whether this world is in Fargo's Eternity Mode, asked through the call Fargo's offers other mods.</summary>
		public static bool Eternity => soulsMod?.Call("EternityMode") is true;

		public override void PostSetupContent()
		{
			found.Clear();
			superDummy = -1;
			Loaded = ModLoader.TryGetMod("FargowiltasSouls", out Mod souls);
			soulsMod = Loaded ? souls : null;
			if (Loaded)
				foreach (var (npc, key, role) in List)
				{
					if (souls.TryFind(npc, out ModNPC m))
						found[m.Type] = (key, role);
					else
						Mod.Logger.Warn($"Fargo's Souls has no NPC called {npc} any more, so it uses the normal level rules.");
				}
			if (ModLoader.TryGetMod("Fargowiltas", out Mod mutant) && mutant.TryFind("SuperDummyNPC", out ModNPC d))
				superDummy = d.Type;
		}

		public override void Unload()
		{
			found.Clear();
			superDummy = -1;
			soulsMod = null;
			Loaded = false;
		}

		/// <summary>The level of one of Fargo's bosses, parts and minibosses included, or null.</summary>
		public static int? Level(int type) => found.TryGetValue(type, out var f)
			? (int)typeof(FargosBossLevels).GetField(f.Key).GetValue(LevelingConfig.Instance.FargosLevels) : null;

		/// <summary>
		/// How many times its normal health Eternity Mode has just given this NPC (1 = no more than usual). Only right inside
		/// SetDefaults, before the game's difficulty scaling; build.txt sorts this mod after Fargo's Souls so its change is in.
		/// </summary>
		public static float EternityHealth(NPC npc)
		{
			if (!Eternity || !ContentSamples.NpcsByNetId.TryGetValue(npc.type, out NPC normal) || normal.lifeMax <= 0)
				return 1f;
			float boost = (float)npc.lifeMax / normal.lifeMax;
			if (npc.type is NPCID.Retinazer or NPCID.Spazmatism)
				boost /= 2f; // Eternity's Twins share one health bar, doubled to hold both, so that isn't extra health
			return System.Math.Max(1f, boost);
		}

		public static bool IsBoss(int type) => found.TryGetValue(type, out var f) && f.Role == Role.Boss;
		public static bool IsPart(int type) => found.TryGetValue(type, out var f) && f.Role == Role.Part;

		/// <summary>The game's Target Dummy or Fargo's Super Dummy: no level, XP or proficiency from either.</summary>
		public static bool IsDummy(NPC npc) => npc.type == NPCID.TargetDummy || npc.type == superDummy;
	}
}
