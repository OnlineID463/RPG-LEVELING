using System.ComponentModel;
using Newtonsoft.Json;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace RPGLevelingFargos
{
	public class FargosConfig : ModConfig
	{
		public static FargosConfig Instance => ModContent.GetInstance<FargosConfig>();

		public override ConfigScope Mode => ConfigScope.ServerSide;

		// tModLoader leaves numbers inside a table at 0 until they're saved once; the main mod's fix puts the defaults in.
		public override void OnLoaded() => RPGLeveling.Common.Configs.LevelingConfig.FillMissing(this, 0);

		public override void OnChanged() => RPGLeveling.Common.Configs.LevelingConfig.FillMissing(this, 0);

		[DefaultValue(20)]
		[Range(0, 100)]
		public int ExtraLevels;

		[DefaultValue(50)]
		[Range(0, 100)]
		public int EternityBossDamagePercent;

		public FargosBossLevels BossLevels = new();
	}

	/// <summary>Levels of the bosses of Fargo's Souls, in the order that mod lists them.</summary>
	public class FargosBossLevels
	{
		// The config menu compares tables by value.
		public override bool Equals(object obj) => obj is FargosBossLevels other && JsonConvert.SerializeObject(this) == JsonConvert.SerializeObject(other);

		public override int GetHashCode() => JsonConvert.SerializeObject(this).GetHashCode();

		[DefaultValue(6)] [Range(1, 200)] public int TrojanSquirrel;
		[DefaultValue(12)] [Range(1, 200)] public int Escarghost;
		[DefaultValue(13)] [Range(1, 200)] public int Tyrantlion;
		[DefaultValue(14)] [Range(1, 200)] public int CursedCoffin;
		[DefaultValue(17)] [Range(1, 200)] public int DragonSnatcher;
		[DefaultValue(29)] [Range(1, 200)] public int Deviantt;
		[DefaultValue(38)] [Range(1, 200)] public int BanishedBaron;
		[DefaultValue(50)] [Range(1, 200)] public int Lifelight;
		[DefaultValue(80)] [Range(1, 200)] public int ChampionOfTimber;
		[DefaultValue(84)] [Range(1, 200)] public int ChampionOfTerra;
		[DefaultValue(88)] [Range(1, 200)] public int ChampionOfEarth;
		[DefaultValue(92)] [Range(1, 200)] public int ChampionOfNature;
		[DefaultValue(96)] [Range(1, 200)] public int ChampionOfLife;
		[DefaultValue(100)] [Range(1, 200)] public int ChampionOfShadow;
		[DefaultValue(103)] [Range(1, 200)] public int ChampionOfSpirit;
		[DefaultValue(106)] [Range(1, 200)] public int ChampionOfWill;
		[DefaultValue(109)] [Range(1, 200)] public int Eridanus;
		[DefaultValue(112)] [Range(1, 200)] public int Abominationn;
		[DefaultValue(115)] [Range(1, 200)] public int Mutant;
	}
}
