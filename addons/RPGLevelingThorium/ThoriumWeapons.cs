using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RPGLeveling.Common.NPCs;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLevelingThorium
{
	/// <summary>
	/// Sorts Thorium's weapons. Throwers go into the Throwing web's branches; knives, stars, axes and the like stay in the first
	/// branch, so only the other two are listed. Instruments and healer weapons go into the Support web, read from what Thorium
	/// says about each item. Instruments also get their songs for Pitch Perfect.
	/// </summary>
	public class ThoriumWeapons : ModSystem
	{
		// Spears, javelins, spikes, teeth and heavy things thrown as they are.
		private static readonly string[] Javelins =
		{
			"AdamantiteGlaive", "Brinefang", "CactusNeedle", "CobaltThrowingSpear", "DeitysTrefork", "DraculaFang", "DragonFang",
			"DurasteelThrowingSpear", "GoblinWarSpear", "LodestoneJavelin", "PalladiumThrowingSpear", "PharaohsSlab", "SeveredHand",
			"ShadowTippedJavelin", "StoneThrowingSpear", "SwampSpike", "TheCryoFang", "TitaniumGlaive", "TitanJavelin",
		};

		// Bombs, flasks, vials and anything else that bursts.
		private static readonly string[] Explosives =
		{
			"AphrodisiacVial", "BudBomb", "ClockWorkBomb", "CombustionFlask", "CorrosionBeaker", "CorrupterBalloon", "CrystalBalloon",
			"FesteringBalloon", "FungalPopper", "GasContainer", "HotPot", "MeteoriteClusterBomb", "MorelGrenade", "NitrogenVial",
			"PlasmaVial", "ProximityMine", "RocketFist", "SeedBomb", "SoulBomb", "SpikeBomb",
		};

		private static readonly string[] Kinds = { "Wind", "String", "Percussion", "Brass", "Electronic" };

		public override void PostSetupContent()
		{
			Mod thorium = ModLoader.GetMod("ThoriumMod");
			Sort(thorium, Javelins, 1);
			Sort(thorium, Explosives, 2);

			var support = new Dictionary<int, int>();
			var instruments = Kinds.Select(_ => new List<int>()).ToArray();
			foreach (ModItem item in thorium.GetContent<ModItem>())
			{
				Item sample = ContentSamples.ItemsByType[item.Type];
				if (sample.accessory || sample.ammo != AmmoID.None || sample.useStyle <= ItemUseStyleID.None)
					continue;
				int bucket = Bucket(item, sample);
				if (bucket < 0)
					continue;
				support[item.Type] = 1 << bucket | 1 << (bucket <= SupportWeb.Electronic ? SupportWeb.Bard : SupportWeb.Healer);
				if (bucket <= SupportWeb.Electronic)
					instruments[bucket].Add(item.Type);
			}
			SupportWeb.Add(thorium, support);

			Songs("Wind instrument", instruments[SupportWeb.Wind], (BuffID.Swiftness, "Swiftness"), (BuffID.Regeneration, "Regeneration"), (BuffID.Featherfall, "Featherfall"));
			Songs("String instrument", instruments[SupportWeb.String], (BuffID.Ironskin, "Ironskin"), (BuffID.Thorns, "Thorns"), (BuffID.Lifeforce, "Lifeforce"));
			Songs("Percussion", instruments[SupportWeb.Percussion], (BuffID.Rage, "Rage"), (BuffID.Endurance, "Endurance"), (BuffID.Heartreach, "Heartreach"));
			Songs("Brass instrument", instruments[SupportWeb.Brass], (BuffID.Wrath, "Wrath"), (BuffID.Titan, "Titan"), (BuffID.Ironskin, "Ironskin"));
			Songs("Electronic instrument", instruments[SupportWeb.Electronic], (BuffID.Shine, "Shine"), (BuffID.Rage, "Rage"), (BuffID.Swiftness, "Swiftness"));
		}

		private static void Songs(string kind, List<int> items, params (int, string)[] songs) => ModSupport.AddInstruments(kind, songs, items.ToArray());

		/// <summary>The Support web bucket of an item, or -1 if it belongs to another web.</summary>
		private static int Bucket(ModItem item, Item sample)
		{
			switch (sample.DamageType.Name)
			{
				case "BardDamage":
					object kind = item.GetType().GetProperty("InstrumentType", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(sample.ModItem);
					return sample.damage > 0 ? System.Array.IndexOf(Kinds, kind?.ToString()) : -1;
				case "HealerTool" or "HealerToolDamageHybrid":
					return SupportWeb.HealingTools;
				case "HealerDamage":
					for (var t = item.GetType(); t != null; t = t.BaseType)
						if (t.Name == "ScytheItem")
							return SupportWeb.Scythes;
					return sample.damage > 0 ? SupportWeb.OtherRadiant : SupportWeb.HealingTools;
				default:
					return -1;
			}
		}

		private void Sort(Mod thorium, string[] weapons, int branch)
		{
			foreach (string name in weapons)
				if (thorium.TryFind(name, out ModItem item))
					ModSupport.SetThrownBranch(item.Type, branch);
				else
					Mod.Logger.Warn($"Thorium has no weapon called {name}, so it isn't sorted.");
		}
	}
}
