using System;
using System.Reflection;
using RPGLeveling.Common.NPCs;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLevelingFargos
{
	/// <summary>
	/// Fargo's Souls support for RPGLeveling: boss levels, the level 100 cap, the Super Dummy and Eternity Mode. NPCs are
	/// looked up by name, so a Fargo's update that renames one only logs a warning.
	/// </summary>
	public class FargosSupport : ModSystem
	{
		// NPC name in Fargo's Souls -> its field in the level table, and what it counts as. The Champions aren't flagged as
		// bosses in Fargo's code, so they need this to be treated as bosses at all.
		private static readonly (string Npc, string Key, BossRole Role)[] List =
		{
			("TrojanSquirrel", "TrojanSquirrel", BossRole.Boss), ("TrojanSquirrelHead", "TrojanSquirrel", BossRole.Part),
			("TrojanSquirrelArms", "TrojanSquirrel", BossRole.Part),
			("Escarghost", "Escarghost", BossRole.Miniboss), ("Tyrantlion", "Tyrantlion", BossRole.Miniboss),
			("CursedCoffin", "CursedCoffin", BossRole.Boss), ("CursedSpirit", "CursedCoffin", BossRole.Part),
			("DragonSnatcher", "DragonSnatcher", BossRole.Miniboss),
			("DeviBoss", "Deviantt", BossRole.Boss), ("BanishedBaron", "BanishedBaron", BossRole.Boss), ("Lifelight", "Lifelight", BossRole.Boss),
			("TimberChampion", "ChampionOfTimber", BossRole.Boss), ("TimberChampionHead", "ChampionOfTimber", BossRole.Boss), // its second form
			("TerraChampion", "ChampionOfTerra", BossRole.Boss), ("TerraChampionBody", "ChampionOfTerra", BossRole.Part),
			("TerraChampionTail", "ChampionOfTerra", BossRole.Part),
			("EarthChampion", "ChampionOfEarth", BossRole.Boss), ("EarthChampionHand", "ChampionOfEarth", BossRole.Part),
			("NatureChampion", "ChampionOfNature", BossRole.Boss), ("NatureChampionHead", "ChampionOfNature", BossRole.Part),
			("LifeChampion", "ChampionOfLife", BossRole.Boss), ("ShadowChampion", "ChampionOfShadow", BossRole.Boss),
			("SpiritChampion", "ChampionOfSpirit", BossRole.Boss), ("SpiritChampionHand", "ChampionOfSpirit", BossRole.Part),
			("WillChampion", "ChampionOfWill", BossRole.Boss), ("CosmosChampion", "Eridanus", BossRole.Boss),
			("AbomBoss", "Abominationn", BossRole.Boss), ("AbomSaucer", "Abominationn", BossRole.Part),
			("MutantBoss", "Mutant", BossRole.Boss), ("MutantIllusion", "Mutant", BossRole.Part),
		};

		private static Mod souls;

		/// <summary>Whether this world is in Fargo's Eternity Mode, asked through the call Fargo's offers other mods.</summary>
		public static bool Eternity => souls?.Call("EternityMode") is true;

		public override void PostSetupContent()
		{
			souls = ModLoader.GetMod("FargowiltasSouls");
			foreach (var (npc, key, role) in List)
			{
				FieldInfo level = typeof(FargosBossLevels).GetField(key);
				if (souls.TryFind(npc, out ModNPC m))
					ModSupport.AddBoss(m.Type, role, () => (int)level.GetValue(FargosConfig.Instance.BossLevels));
				else
					Mod.Logger.Warn($"Fargo's Souls has no NPC called {npc} any more, so it uses the normal level rules.");
			}
			if (ModLoader.TryGetMod("Fargowiltas", out Mod mutant) && mutant.TryFind("SuperDummyNPC", out ModNPC dummy))
				ModSupport.AddDummy(dummy.Type);
			ModSupport.ExtraMaxLevels = () => FargosConfig.Instance.ExtraLevels;
			ModSupport.BossHealthAlready = npc => npc.TryGetGlobalNPC(out EternityHealth e) ? e.Boost : 1f;
			ModSupport.BossDamageShare = () => Eternity ? FargosConfig.Instance.EternityBossDamagePercent / 100f : 1f;
		}

		public override void Unload() => souls = null;
	}

	/// <summary>
	/// Measures how many times its normal health Eternity Mode gives an NPC (1 = no more than usual). It has to be read in
	/// SetDefaults, before the game's difficulty scaling; this mod loads after Fargo's Souls, so its change is already in.
	/// </summary>
	public class EternityHealth : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		public float Boost = 1f;

		public override void SetDefaults(NPC npc)
		{
			Boost = 1f;
			if (!FargosSupport.Eternity || !ContentSamples.NpcsByNetId.TryGetValue(npc.type, out NPC normal) || normal.lifeMax <= 0)
				return;
			float boost = (float)npc.lifeMax / normal.lifeMax;
			if (npc.type is NPCID.Retinazer or NPCID.Spazmatism)
				boost /= 2f; // Eternity's Twins share one health bar, doubled to hold both, so that isn't extra health
			Boost = Math.Max(1f, boost);
		}
	}
}
