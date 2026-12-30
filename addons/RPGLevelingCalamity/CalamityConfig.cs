using System.ComponentModel;
using Newtonsoft.Json;
using RPGLeveling.Common.Configs;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace RPGLevelingCalamity
{
	public class CalamityConfig : ModConfig
	{
		public static CalamityConfig Instance => ModContent.GetInstance<CalamityConfig>();

		public override ConfigScope Mode => ConfigScope.ServerSide;

		// tModLoader leaves numbers inside a table at 0 until they're saved once; the main mod's fix puts the defaults in.
		public override void OnLoaded() => LevelingConfig.FillMissing(this, 0);

		public override void OnChanged() => LevelingConfig.FillMissing(this, 0);

		[DefaultValue(10)]
		[Range(0, 100)]
		public int ExtraLevelsMoonLord;

		[DefaultValue(20)]
		[Range(0, 100)]
		public int ExtraLevelsProvidence;

		[DefaultValue(30)]
		[Range(0, 100)]
		public int ExtraLevelsDevourer;

		[DefaultValue(40)]
		[Range(0, 100)]
		public int ExtraLevelsYharon;

		[DefaultValue(50)]
		[Range(0, 100)]
		public int RevengeanceBossDamagePercent;

		public CalamityBossLevels BossLevels = new();
	}

	/// <summary>Levels of Calamity's bosses and minibosses, in the order they're usually fought.</summary>
	public class CalamityBossLevels
	{
		// The config menu compares tables by value.
		public override bool Equals(object obj) => obj is CalamityBossLevels other && JsonConvert.SerializeObject(this) == JsonConvert.SerializeObject(other);

		public override int GetHashCode() => JsonConvert.SerializeObject(this).GetHashCode();

		[DefaultValue(9)] [Range(1, 200)] public int DesertScourge;
		[DefaultValue(9)] [Range(1, 200)] public int GiantClam;
		[DefaultValue(12)] [Range(1, 200)] public int Crabulon;
		[DefaultValue(17)] [Range(1, 200)] public int HiveMind;
		[DefaultValue(17)] [Range(1, 200)] public int Perforators;
		[DefaultValue(28)] [Range(1, 200)] public int SlimeGod;
		[DefaultValue(38)] [Range(1, 200)] public int Cryogen;
		[DefaultValue(41)] [Range(1, 200)] public int AquaticScourge;
		[DefaultValue(42)] [Range(1, 200)] public int CragmawMire;
		[DefaultValue(46)] [Range(1, 200)] public int BrimstoneElemental;
		[DefaultValue(51)] [Range(1, 200)] public int CalamitasClone;
		[DefaultValue(56)] [Range(1, 200)] public int GreatSandShark;
		[DefaultValue(57)] [Range(1, 200)] public int Leviathan;
		[DefaultValue(58)] [Range(1, 200)] public int AstrumAureus;
		[DefaultValue(66)] [Range(1, 200)] public int PlaguebringerGoliath;
		[DefaultValue(70)] [Range(1, 200)] public int Ravager;
		[DefaultValue(76)] [Range(1, 200)] public int AstrumDeus;
		[DefaultValue(83)] [Range(1, 200)] public int ProfanedGuardians;
		[DefaultValue(86)] [Range(1, 200)] public int Dragonfolly;
		[DefaultValue(90)] [Range(1, 200)] public int Providence;
		[DefaultValue(92)] [Range(1, 200)] public int CeaselessVoid;
		[DefaultValue(93)] [Range(1, 200)] public int StormWeaver;
		[DefaultValue(94)] [Range(1, 200)] public int Signus;
		[DefaultValue(96)] [Range(1, 200)] public int Polterghast;
		[DefaultValue(97)] [Range(1, 200)] public int Mauler;
		[DefaultValue(97)] [Range(1, 200)] public int NuclearTerror;
		[DefaultValue(98)] [Range(1, 200)] public int OldDuke;
		[DefaultValue(100)] [Range(1, 200)] public int DevourerOfGods;
		[DefaultValue(110)] [Range(1, 200)] public int Yharon;
		[DefaultValue(117)] [Range(1, 200)] public int ExoMechs;
		[DefaultValue(120)] [Range(1, 200)] public int SupremeCalamitas;
		[DefaultValue(120)] [Range(1, 200)] public int PrimordialWyrm;
	}
}
