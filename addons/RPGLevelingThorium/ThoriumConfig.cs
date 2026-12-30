using System.ComponentModel;
using RPGLeveling.Common.Configs;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace RPGLevelingThorium
{
	public class ThoriumConfig : ModConfig
	{
		public static ThoriumConfig Instance => ModContent.GetInstance<ThoriumConfig>();

		public override ConfigScope Mode => ConfigScope.ServerSide;

		// tModLoader leaves numbers inside a table at 0 until they're saved once; the main mod's fix puts the defaults in.
		public override void OnLoaded() => LevelingConfig.FillMissing(this, 0);

		public override void OnChanged() => LevelingConfig.FillMissing(this, 0);

		[DefaultValue(10)]
		[Range(0, 100)]
		public int ExtraLevelsMoonLord;

		[DefaultValue(16)]
		[Range(1, 200)]
		public int AquaticDepthsMin;

		[DefaultValue(20)]
		[Range(1, 200)]
		public int AquaticDepthsMax;

		[DefaultValue(42)]
		[Range(1, 200)]
		public int AquaticDepthsHardmodeMin;

		[DefaultValue(50)]
		[Range(1, 200)]
		public int AquaticDepthsHardmodeMax;

		public ThoriumBossLevels BossLevels = new();
	}

	/// <summary>Levels of Thorium's bosses and minibosses, in the order they're usually fought.</summary>
	public class ThoriumBossLevels
	{
		[DefaultValue(6)]
		[Range(1, 200)]
		public int TheGrandThunderBird;

		[DefaultValue(9)]
		[Range(1, 200)]
		public int PatchWerk;

		[DefaultValue(17)]
		[Range(1, 200)]
		public int QueenJellyfish;

		[DefaultValue(18)]
		[Range(1, 200)]
		public int CorpseBloom;

		[DefaultValue(21)]
		[Range(1, 200)]
		public int Viscount;

		[DefaultValue(26)]
		[Range(1, 200)]
		public int GraniteEnergyStorm;

		[DefaultValue(27)]
		[Range(1, 200)]
		public int BuriedChampion;

		[DefaultValue(27)]
		[Range(1, 200)]
		public int Illusionist;

		[DefaultValue(28)]
		[Range(1, 200)]
		public int StarScouter;

		[DefaultValue(33)]
		[Range(1, 200)]
		public int BoreanStrider;

		[DefaultValue(35)]
		[Range(1, 200)]
		public int FallenBeholder;

		[DefaultValue(50)]
		[Range(1, 200)]
		public int Lich;

		[DefaultValue(64)]
		[Range(1, 200)]
		public int ForgottenOne;

		[DefaultValue(90)]
		[Range(1, 200)]
		public int Primordials;
	}
}
