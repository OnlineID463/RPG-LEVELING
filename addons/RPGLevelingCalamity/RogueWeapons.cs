using RPGLeveling.Common.NPCs;
using Terraria.ModLoader;

namespace RPGLevelingCalamity
{
	/// <summary>
	/// Sorts Calamity's Rogue weapons into the Throwing web's branches and calls it Rogue in the menus. Blades, stars, disks,
	/// boomerangs, axes and scythes stay in the first branch (knives and stars), so only the other two are listed.
	/// </summary>
	public class RogueWeapons : ModSystem
	{
		// Spears, javelins, darts, teeth, bones and heavy things thrown as they are.
		private static readonly string[] Javelins =
		{
			"AntlionSkewer", "CrystalPiercer", "EclipsesFall", "IchorSpear", "PalladiumJavelin", "PhantasmalRuin", "ProfanedPartisan",
			"RealityRupture", "ScarletDevil", "ScourgeoftheDesert", "ScourgeoftheSeas", "ShardofAntumbra", "SpearofDestiny",
			"SpearofPaleolith", "TheAtomSplitter", "Turbulance", "TwistingThunder", "Vega", "WaveSkipper", "Wrathwing",
			"TheSyringe", "TarragonThrowingDart", "AshenStalactite", "JawsOfOblivion", "LeviathanTeeth", "ToothBall", "Apoctolith",
			"ThrowingBrick", "DeepSeaDumbbell", "RotBall", "BouncingEyeball",
		};

		// Bombs, grenades, flasks and anything else that bursts.
		private static readonly string[] Explosives =
		{
			"BallisticPoisonBomb", "BlastBarrel", "BurningStrife", "ConsecratedWater", "ContaminatedBile", "DefectiveSphere",
			"DesecratedWater", "DoomsdayDevice", "DuststormInABottle", "HardenedHoneycomb", "LemonNade", "LeonidProgenitor",
			"MetalMonstrosity", "MeteorFist", "NastyCholla", "Penumbra", "Plaguenade", "PlasmaGrenade", "PulseGrenade", "Pumpkaboom",
			"SeafoamBomb", "SealedSingularity", "SkyfinBombers", "SludgeSplotch", "SpentFuelContainer", "StarofDestruction", "Supernova",
			"SystemBane", "TotalityBreakers", "WavePounder", "WebBall", "Whitewater",
		};

		public override void PostSetupContent()
		{
			ModSupport.RenameThrowing("Rogue");
			Sort(Javelins, 1);
			Sort(Explosives, 2);
		}

		private void Sort(string[] weapons, int branch)
		{
			Mod calamity = ModLoader.GetMod("CalamityMod");
			foreach (string name in weapons)
				if (calamity.TryFind(name, out ModItem item))
					ModSupport.SetThrownBranch(item.Type, branch);
				else
					Mod.Logger.Warn($"Calamity has no weapon called {name}, so it isn't sorted.");
		}
	}
}
