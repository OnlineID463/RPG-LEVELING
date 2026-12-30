using System;
using System.Reflection;
using RPGLeveling.Common.NPCs;
using Terraria;
using Terraria.ModLoader;

namespace RPGLevelingThorium
{
	/// <summary>
	/// Thorium support for RPGLeveling: boss levels, the level cap of 90 and the Aquatic Depths. NPCs are looked up by name, so
	/// none of Thorium's code is needed here.
	/// </summary>
	public class ThoriumSupport : ModSystem
	{
		// NPC name in Thorium -> its field in the level table, what it counts as, and its share of the boss's XP. The four
		// Primordials each pay a quarter, so the fight gives one boss's XP.
		private static readonly (string Npc, string Key, BossRole Role, float XPShare)[] List =
		{
			("TheGrandThunderBird", "TheGrandThunderBird", BossRole.Boss, 1f),
			("StormHatchling", "TheGrandThunderBird", BossRole.Part, 1f),
			("PatchWerk", "PatchWerk", BossRole.Miniboss, 1f),
			("BurstingMaggot", "PatchWerk", BossRole.Part, 1f),
			("FamishedMaggot", "PatchWerk", BossRole.Part, 1f),
			("QueenJellyfish", "QueenJellyfish", BossRole.Boss, 1f),
			("DistractingJellyfish", "QueenJellyfish", BossRole.Part, 1f),
			("SpittingJellyfish", "QueenJellyfish", BossRole.Part, 1f),
			("ZealousJellyfish", "QueenJellyfish", BossRole.Part, 1f),
			("CorpseBloom", "CorpseBloom", BossRole.Miniboss, 1f),
			("CorpsePetal", "CorpseBloom", BossRole.Part, 1f),
			("CorpseWeed", "CorpseBloom", BossRole.Part, 1f),
			("Viscount", "Viscount", BossRole.Boss, 1f),
			("BiteyBaby", "Viscount", BossRole.Part, 1f),
			("GraniteEnergyStorm", "GraniteEnergyStorm", BossRole.Boss, 1f),
			("CoalescedEnergy", "GraniteEnergyStorm", BossRole.Part, 1f),
			("EncroachingEnergy", "GraniteEnergyStorm", BossRole.Part, 1f),
			("EnergyBarrier", "GraniteEnergyStorm", BossRole.Part, 1f),
			("EnergyConduit", "GraniteEnergyStorm", BossRole.Part, 1f),
			("UnstableEnergyAnomaly", "GraniteEnergyStorm", BossRole.Part, 1f),
			("BuriedChampion", "BuriedChampion", BossRole.Boss, 1f),
			("BizarreRockFormation", "BuriedChampion", BossRole.Part, 1f),
			("MagicalBurst", "BuriedChampion", BossRole.Part, 1f),
			("Illusionist", "Illusionist", BossRole.Miniboss, 1f),
			("IllusionistDecoy", "Illusionist", BossRole.Part, 1f),
			("IllusionGlass", "Illusionist", BossRole.Part, 1f),
			("IllusionistMirror", "Illusionist", BossRole.Part, 1f),
			("StarScouter", "StarScouter", BossRole.Boss, 1f),
			("BioCore", "StarScouter", BossRole.Part, 1f),
			("CryoCore", "StarScouter", BossRole.Part, 1f),
			("PyroCore", "StarScouter", BossRole.Part, 1f),
			("BoreanStrider", "BoreanStrider", BossRole.Boss, 1f),
			("BoreanStriderPopped", "BoreanStrider", BossRole.Boss, 1f),
			("BoreanHopper", "BoreanStrider", BossRole.Part, 1f),
			("BoreanMyte", "BoreanStrider", BossRole.Part, 1f),
			("FallenBeholder", "FallenBeholder", BossRole.Boss, 1f),
			("FallenBeholder2", "FallenBeholder", BossRole.Boss, 1f),
			("Beholder", "FallenBeholder", BossRole.Part, 1f),
			("Lich", "Lich", BossRole.Boss, 1f),
			("LichHeadless", "Lich", BossRole.Boss, 1f),
			("PhylacteryofaThousandSouls", "Lich", BossRole.Part, 1f),
			("ForgottenOne", "ForgottenOne", BossRole.Boss, 1f),
			("ForgottenOneCracked", "ForgottenOne", BossRole.Boss, 1f),
			("ForgottenOneReleased", "ForgottenOne", BossRole.Boss, 1f),
			("AbyssalSpawn", "ForgottenOne", BossRole.Part, 1f),
			("Aquaius", "Primordials", BossRole.Boss, 1f / 4),
			("Omnicide", "Primordials", BossRole.Boss, 1f / 4),
			("SlagFury", "Primordials", BossRole.Boss, 1f / 4),
			("DreamEater", "Primordials", BossRole.Boss, 1f / 4),
			("AquaiusBubble", "Primordials", BossRole.Part, 1f),
			("LucidBubble", "Primordials", BossRole.Part, 1f),
			("ImpendingDread", "Primordials", BossRole.Part, 1f),
			("InnerDespair", "Primordials", BossRole.Part, 1f),
			("UnstableAnger", "Primordials", BossRole.Part, 1f),
		};

		public override void PostSetupContent()
		{
			Mod thorium = ModLoader.GetMod("ThoriumMod");
			foreach (var (npc, key, role, share) in List)
			{
				FieldInfo level = typeof(ThoriumBossLevels).GetField(key);
				if (thorium.TryFind(npc, out ModNPC m))
					ModSupport.AddBoss(m.Type, role, () => (int)level.GetValue(ThoriumConfig.Instance.BossLevels), share);
				else
					Mod.Logger.Warn($"Thorium has no NPC called {npc}, so it uses the normal level rules.");
			}
			if (thorium.TryFind("BossDummy", out ModNPC dummy))
				ModSupport.AddDummy(dummy.Type);

			ModSupport.AddCapStep(() => ThoriumConfig.Instance.ExtraLevelsMoonLord, () => true, null);

			if (thorium.TryFind("DepthsBiome", out ModBiome depths))
				ModSupport.AddBiome("Aquatic Depths", p => p.InModBiome(depths), () =>
				{
					var c = ThoriumConfig.Instance;
					return Main.hardMode ? (c.AquaticDepthsHardmodeMin, c.AquaticDepthsHardmodeMax) : (c.AquaticDepthsMin, c.AquaticDepthsMax);
				});
			else
				Mod.Logger.Warn("Thorium has no biome called DepthsBiome, so it uses the normal level rules.");
		}
	}
}
