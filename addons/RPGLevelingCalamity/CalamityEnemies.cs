using System;
using System.Collections.Generic;
using System.Reflection;
using RPGLeveling.Common.NPCs;
using Terraria;
using Terraria.ModLoader;

namespace RPGLevelingCalamity
{
	/// <summary>
	/// Enemy levels in Calamity's biomes and Acid Rain, and for the late enemies it adds to vanilla biomes, so there's
	/// something to fight on the way to level 120 (Damar, 30 Dec: "im happy with the biome plan"). The numbers are in the config.
	/// </summary>
	public class CalamityEnemies : ModSystem
	{
		private static readonly string[] AcidRain =
		{
			"AcidEel", "FlakCrab", "GammaSlime", "IrradiatedSlime", "NuclearToad", "Orthocera", "Radiator", "Skyfin", "SulphurousSkater", "Trilobite",
		};
		private static readonly string[] Plague =
		{
			"Melter", "PestilentSlime", "PlagueCharger", "PlagueChargerLarge", "PlaguebringerMiniboss", "Plagueshell", "Viruling",
		};
		private static readonly string[] Profaned = { "ImpiousImmolator", "ProfanedEnergyBody", "ScornEater" };
		private static readonly string[] PhantomSpirits = { "PhantomSpirit", "PhantomSpiritS", "PhantomSpiritM", "PhantomSpiritL" };

		private static readonly Dictionary<string, (FieldInfo Min, FieldInfo Max)> fields = new();

		public override void PostSetupContent()
		{
			// The Abyss comes first: Calamity counts part of it as Sulphurous Sea too.
			Biome("AbyssLayer4Biome", "The Void", () => Late("TheVoid"));
			Biome("AbyssLayer3Biome", "Thermal Vents", () => Late("ThermalVents"));
			Biome("AbyssLayer2Biome", "Murky Waters", () => Hard("MurkyWaters"));
			Biome("AbyssLayer1Biome", "Sulphuric Depths", () => Hard("SulphuricDepths"));
			Biome("BrimstoneCragsBiome", "Brimstone Crags", () => CalamitySupport.Providence ? "BrimstoneCragsPostProvidence" : Hard("BrimstoneCrags"));
			Biome("SunkenSeaBiome", "Sunken Sea", () => Hard("SunkenSea"));
			Biome("AstralInfectionBiome", "Astral Infection", () => CalamitySupport.Aureus ? "AstralInfectionPostAureus" : "AstralInfection");
			Biome("SulphurousSeaBiome", "Sulphurous Sea", () => Hard("SulphurousSea"));

			// Acid Rain's enemies get stronger at the same points in Calamity itself.
			Enemies(AcidRain, () => CalamitySupport.Polterghast ? "AcidRainPostPolterghast" : CalamitySupport.AquaticScourge ? "AcidRainPostAquaticScourge" : "AcidRain");
			Enemies(Plague, () => "Plague");
			Enemies(Profaned, () => "Profaned");
			Enemies(PhantomSpirits, () => "PhantomSpirit");
			Enemies(new[] { "WildBumblebirb" }, () => "DraconicSwarmer");
			Enemies(new[] { "BloomSlime" }, () => "BloomSlime");
			Enemies(new[] { "OverloadedSoldier" }, () => NPC.downedMoonlord ? "OverloadedSoldierPostMoonLord" : null);
		}

		private static string Hard(string key) => Main.hardMode ? key + "Hardmode" : key;

		private static string Late(string key) => NPC.downedMoonlord ? key + "PostMoonLord" : Hard(key);

		private void Biome(string calamityName, string name, Func<string> key)
		{
			if (ModLoader.GetMod("CalamityMod").TryFind(calamityName, out ModBiome biome))
				ModSupport.AddBiome(name, p => p.InModBiome(biome), () => Range(key()));
			else
				Mod.Logger.Warn($"Calamity has no biome called {calamityName}, so it uses the normal level rules.");
		}

		private void Enemies(string[] names, Func<string> key)
		{
			foreach (string name in names)
				if (ModLoader.GetMod("CalamityMod").TryFind(name, out ModNPC npc))
					ModSupport.AddEnemy(npc.Type, () => key() is string k ? Range(k) : null);
				else
					Mod.Logger.Warn($"Calamity has no NPC called {name}, so it uses the normal level rules.");
		}

		private static (int Min, int Max) Range(string key)
		{
			if (!fields.TryGetValue(key, out var f))
				fields[key] = f = (typeof(CalamityEnemyLevels).GetField(key + "Min"), typeof(CalamityEnemyLevels).GetField(key + "Max"));
			var levels = CalamityConfig.Instance.EnemyLevels;
			return ((int)f.Min.GetValue(levels), (int)f.Max.GetValue(levels));
		}
	}
}
