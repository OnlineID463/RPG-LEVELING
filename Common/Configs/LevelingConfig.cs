using System.ComponentModel;
using Newtonsoft.Json;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace RPGLeveling.Common.Configs
{
	/// <summary>World/server rules. In multiplayer the host's values are used.</summary>
	public class LevelingConfig : ModConfig
	{
		public override ConfigScope Mode => ConfigScope.ServerSide;

		public static LevelingConfig Instance => ModContent.GetInstance<LevelingConfig>();

		/// <summary>
		/// Config files saved by older versions can miss settings that were added later to the tables (biome, boss and
		/// event levels). Those come back as 0, which made biomes show "Level 0" and their enemies spawn at level 1.
		/// Any table number at 0 that isn't allowed to be 0 is put back to its default.
		/// </summary>
		public override void OnLoaded() => FillMissing(this, 0);

		public override void OnChanged() => FillMissing(this, 0);

		private static void FillMissing(object obj, int depth)
		{
			if (obj == null || depth > 3)
				return;
			foreach (var f in obj.GetType().GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
			{
				if (f.FieldType == typeof(int))
				{
					var def = (DefaultValueAttribute)System.Attribute.GetCustomAttribute(f, typeof(DefaultValueAttribute));
					var range = (RangeAttribute)System.Attribute.GetCustomAttribute(f, typeof(RangeAttribute));
					bool zeroAllowed = range == null || System.Convert.ToDouble(range.Min) <= 0;
					if (def?.Value is int d && d > 0 && (int)f.GetValue(obj) <= 0 && !zeroAllowed)
						f.SetValue(obj, d);
				}
				else if (f.FieldType == typeof(float))
				{
					var def = (DefaultValueAttribute)System.Attribute.GetCustomAttribute(f, typeof(DefaultValueAttribute));
					var range = (RangeAttribute)System.Attribute.GetCustomAttribute(f, typeof(RangeAttribute));
					bool zeroAllowed = range == null || System.Convert.ToDouble(range.Min) <= 0;
					if (def?.Value is float d && d > 0 && (float)f.GetValue(obj) <= 0 && !zeroAllowed)
						f.SetValue(obj, d);
				}
				else if (f.FieldType.IsClass && f.FieldType != typeof(string) && f.FieldType.Namespace == typeof(LevelingConfig).Namespace)
				{
					object child = f.GetValue(obj);
					if (child == null)
					{
						child = System.Activator.CreateInstance(f.FieldType);
						f.SetValue(obj, child);
					}
					FillMissing(child, depth + 1);
				}
			}
		}

		[Header("Experience")]
		[DefaultValue(1f)]
		[Range(0.1f, 10f)]
		[Increment(0.1f)]
		public float XPMultiplier;

		/// <summary>Kill XP is best from enemies this many levels above you; higher enemies pay the same as this.</summary>
		[DefaultValue(2)]
		[Range(0, 10)]
		public int XPBestLevelsAbove;

		[DefaultValue(1f)]
		[Range(0.1f, 10f)]
		[Increment(0.1f)]
		public float BossXPMultiplier;

		[DefaultValue(40)]
		[Range(0, 200)]
		public int BossMinionXPCapPercent;

		[DefaultValue(60)]
		[Range(5, 500)]
		public int BossXPPercentOfLevel;

		[DefaultValue(25)]
		[Range(0, 200)]
		public int AnglerQuestPercentOfLevel;

		[DefaultValue(true)]
		public bool EnableMiningXP;

		[DefaultValue(true)]
		public bool BossBagGearComesSocketed;

		[DefaultValue(true)]
		public bool SocketingNeedsGoblinArmy;

		[DefaultValue(3f)]
		[Range(0f, 50f)]
		[Increment(0.5f)]
		public float MiningXPPerOreValue;

		[DefaultValue(10)]
		[Range(1, 80)]
		public int MiningFullXPLevelsBelowCap;

		[DefaultValue(10)]
		[Range(0, 100)]
		public int MiningMinPercentAtCap;

		[DefaultValue(5f)]
		[Range(1f, 100f)]
		[Increment(0.5f)]
		public float KillsPerLevelBase;

		[DefaultValue(1.9f)]
		[Range(0f, 10f)]
		[Increment(0.1f)]
		public float KillsPerLevelGrowth;

		[DefaultValue(true)]
		public bool FishingXP;

		[DefaultValue(100)]
		[Range(10, 500)]
		public int XPShareRangeTiles;

		[DefaultValue(5)]
		[Range(0, 50)]
		public int OverlevelGraceLevels;

		[DefaultValue(10)]
		[Range(0, 100)]
		public int OverlevelXPPenaltyPercentPerLevel;

		[DefaultValue(true)]
		public bool EnableEventXP;

		[DefaultValue(60)]
		[Range(0, 500)]
		public int EventRewardPercentOfLevel;

		[DefaultValue(5)]
		[Range(0, 100)]
		public int EventBossBonusPercent;

		[DefaultValue(25)]
		[Range(0, 500)]
		public int EventBossBonusCapPercent;

		[DefaultValue(10)]
		[Range(0, 1000)]
		public int EventMinKillsToQualify;

		[DefaultValue(true)]
		public bool DeathXPLoss;

		[DefaultValue(7)]
		[Range(0, 100)]
		public int DeathXPLossClassic;

		[DefaultValue(10)]
		[Range(0, 100)]
		public int DeathXPLossExpert;

		[DefaultValue(12)]
		[Range(0, 100)]
		public int DeathXPLossMaster;

		[DefaultValue(50)]
		[Range(0, 100)]
		public int DeathXPReturnPercent;

		[DefaultValue(50)]
		[Range(0, 1000)]
		public int DeathXPTeammateRangeTiles;

		[DefaultValue(2f)]
		[Range(0f, 50f)]
		[Increment(0.5f)]
		public float EliteChancePercent;

		[DefaultValue(3)]
		[Range(0, 20)]
		public int EliteExtraLevels;

		[DefaultValue(2.5f)]
		[Range(1f, 10f)]
		[Increment(0.1f)]
		public float EliteHealthMultiplier;

		[DefaultValue(1.25f)]
		[Range(1f, 5f)]
		[Increment(0.05f)]
		public float EliteDamageMultiplier;

		[DefaultValue(3f)]
		[Range(1f, 20f)]
		[Increment(0.5f)]
		public float EliteXPMultiplier;

		[DefaultValue(100)]
		[Range(0, 1000)]
		public int GemRemovalCostPercent;

		// Damar (23 Dec): Guide quests, passed on from the town's NPCs.
		[Header("Quests")]
		[DefaultValue(true)]
		public bool EnableQuests;

		[DefaultValue(1)]
		[Range(0, 10)]
		public int QuestSlotsBase;

		[DefaultValue(4)]
		[Range(1, 30)]
		public int QuestNPCsPerSlot;

		[DefaultValue(4)]
		[Range(1, 10)]
		public int QuestMaxSlots;

		[DefaultValue(10)]
		[Range(0, 200)]
		public int QuestEasyXPPercent;

		// Damar (23 Dec): 15%, was 20%. Renamed so saved configs pick up the new default.
		[DefaultValue(15)]
		[Range(0, 200)]
		public int QuestHardXP;

		[DefaultValue(100)]
		[Range(0, 1000)]
		public int QuestCoinPercent;

		[DefaultValue(true)]
		public bool QuestHardGivesGem;

		// Damar (23 Dec): Tempered bosses, and Arch Tempered bosses that only appear in the boss rush after Moon Lord.
		[Header("BossVariants")]
		[DefaultValue(true)]
		public bool EnableTemperedBosses;

		// Damar (24 Dec): really rare, after Golem only; more after Lunatic Cultist and each Celestial Pillar.
		[DefaultValue(2)]
		[Range(0, 100)]
		public int TemperedNaturalChancePercent;

		// Damar (24 Dec): Tempered and Arch Tempered bosses are 15% bigger (picture and hitbox).
		[DefaultValue(115)]
		[Range(100, 200)]
		public int TemperedBossSizePercent;

		// Damar (24 Dec): Tempered bosses had too little health and weren't fast enough for a maxed character.
		[DefaultValue(175)]
		[Range(100, 500)]
		public int TemperedBossHealthPercent;

		[DefaultValue(120)]
		[Range(100, 200)]
		public int TemperedBossSpeedPercent;

		[DefaultValue(130)]
		[Range(100, 200)]
		public int ArchBossSpeedPercent;

		[DefaultValue(130)]
		[Range(100, 500)]
		public int TemperedHealthPercent;

		[DefaultValue(115)]
		[Range(100, 500)]
		public int TemperedDamagePercent;

		/// <summary>Tempered bosses use the Arch Tempered moves, with this much longer between attacks (Damar, 24 Dec).</summary>
		[DefaultValue(135)]
		[Range(100, 300)]
		public int TemperedAttackGapPercent;

		/// <summary>From this much life, Tempered and Arch bosses chain their moves, 2 then 3 in a row (Damar, 25 Dec).</summary>
		[DefaultValue(45)]
		[Range(0, 100)]
		public int ChainAttacksBelowLifePercent;

		[DefaultValue(15f)]
		[Range(0f, 100f)]
		[Increment(0.5f)]
		public float TemperingGemDropPercent;

		[DefaultValue(10)]
		[Range(0, 200)]
		public int TemperedExtraDefense;

		[DefaultValue(3)]
		[Range(0, 20)]
		public int TemperedExtraLevels;

		[DefaultValue(300)]
		[Range(100, 2000)]
		public int ArchHealthPercent;

		[DefaultValue(160)]
		[Range(100, 1000)]
		public int ArchDamagePercent;

		[DefaultValue(30)]
		[Range(0, 500)]
		public int ArchExtraDefense;

		[DefaultValue(20)]
		[Range(0, 500)]
		public int BossRushExtraPercent;

		[DefaultValue(15)]
		[Range(5, 120)]
		public int BossRushBreakSeconds;

		[Header("Mana")]
		// The Mana Flow ability (Damar: for every player until 26 Dec).
		[DefaultValue(100)]
		[Range(0, 400)]
		public int ManaFlowExtraRegenPercent;

		[DefaultValue(2f)]
		[Range(0f, 10f)]
		[Increment(0.5f)]
		public float ManaFlowSeconds;

		[DefaultValue(25)]
		[Range(0, 90)]
		public int ManaSicknessShorterPercent;

		[DefaultValue(10)]
		[Range(0, 100)]
		public int RumourChancePercent;

		[Header("Abilities")]
		[DefaultValue(1)]
		[Range(0, 20)]
		public int AbilityBaseAP;

		// Damar (20 Dec, balancing): 30 AP by level 80 for 9 slots (was 17 by level 70). Renamed so old saved values drop.
		[DefaultValue(30)]
		[Range(1, 60)]
		public int AbilityMaxAPFromLevels;

		[DefaultValue(80)]
		[Range(1, 200)]
		public int AbilityFullAPLevel;

		[Header("Levels")]
		[DefaultValue(80)]
		[Range(10, 200)]
		public int MaxLevel;

		[DefaultValue(2)]
		[Range(1, 10)]
		public int PointsPerLevel;

		[DefaultValue(true)]
		public bool AllowRespec;

		[DefaultValue(true)]
		public bool SyncLevelToWorldCap;

		[DefaultValue(100)]
		[Range(0, 1000)]
		public int RespecCostPercent;

		[DefaultValue(1f)]
		[Range(0.25f, 5f)]
		[Increment(0.05f)]
		public float StatPowerMultiplier;

		/// <summary>Swords that shoot (Starfury to Star Wrath) turn this much of your attack speed bonus into more shots. 0 = the game's own rule.</summary>
		[DefaultValue(50)]
		[Range(0, 100)]
		public int SwordShotSpeedPercent;

		/// <summary>After Moon Lord, endgame weapons other than the Zenith and Star Wrath deal more damage: melee and ranged +50%, magic +25%.</summary>
		[DefaultValue(true)]
		public bool EndgameWeaponBoost;

		[Header("Progression")]
		[DefaultValue(true)]
		public bool ProgressionLevelCap;

		[DefaultValue(5)]
		[Range(1, 100)]
		public int StatCapBase;

		[DefaultValue(5)]
		[Range(0, 100)]
		public int StatCapPerBossTier;

		[DefaultValue(30)]
		[Range(0, 90)]
		public int MaxManaCostReductionPercent;

		[DefaultValue(75)]
		[Range(10, 100)]
		public int MaxDamageReductionPercent;

		// Damar (24 Dec): gems, stats and skill webs together, before abilities and gear.
		[DefaultValue(55)]
		[Range(5, 100)]
		public int MaxProgressionDamageReductionPercent;

		// Damar (20 Dec): optimised builds should take about 0.75x a casual build's time, not 0.5x.
		[DefaultValue(50)]
		[Range(10, 200)]
		public int GemCapPercent;

		[DefaultValue(50)]
		[Range(10, 100)]
		public int StatSoftCapPercent;

		[DefaultValue(50)]
		[Range(0, 100)]
		public int StatPastSoftCapPowerPercent;

		[Header("Resonance")]
		[DefaultValue(25)]
		[Range(1, 1000)]
		public int ResonanceMaxPerStat;

		[DefaultValue(10)]
		[Range(0, 100)]
		public int AptitudeMaxPoints;

		[DefaultValue(2f)]
		[Range(0.1f, 20f)]
		[Increment(0.1f)]
		public float ResonanceXPCost;

		// Damar (20 Dec, balancing): 5% (was 15%), renamed so old saved values drop.
		[DefaultValue(5)]
		[Range(0, 200)]
		public int AscensionCostGrowthPercent;

		[Header("Proficiency")]
		[DefaultValue(1f)]
		[Range(0.1f, 10f)]
		[Increment(0.1f)]
		public float ProficiencyXPMultiplier;

		[DefaultValue(5f)]
		[Range(0.5f, 50f)]
		[Increment(0.5f)]
		public float ProficiencyBaseXPPerHit;

		// Damar (22 Dec): weapon proficiency needs far more XP per level.
		[DefaultValue(80)]
		[Range(10, 1000)]
		public int ProficiencyWeaponXPBase;

		[DefaultValue(1.45f)]
		[Range(1f, 2.5f)]
		[Increment(0.05f)]
		public float ProficiencyWeaponXPExponent;

		// Damar (23 Dec): a flat XP cost added to every weapon proficiency level, so the early tiers fill slower.
		[DefaultValue(4000)]
		[Range(0, 50000)]
		public int ProficiencyWeaponXPFlat;

		[DefaultValue(30)]
		[Range(5, 120)]
		public int ProficiencyStandardUseTicks;

		[DefaultValue(25)]
		[Range(5, 100)]
		public int ProficiencyMinHitXPPercent;

		[DefaultValue(300)]
		[Range(100, 1000)]
		public int ProficiencyMaxHitXPPercent;

		[DefaultValue(20)]
		[Range(5, 120)]
		public int ProficiencyMinionDefaultHitTicks;

		[DefaultValue(80)]
		[Range(10, 100)]
		public int PierceXPFalloffPercent;

		[DefaultValue(25)]
		[Range(0, 100)]
		public int PierceXPFloorPercent;

		[DefaultValue(1f)]
		[Range(0.1f, 5f)]
		[Increment(0.05f)]
		public float ProficiencyPower;

		[DefaultValue(5)]
		[Range(1, 20)]
		public int ProficiencyRanksPerNode;

		[DefaultValue(15)] [Range(1, 200)] public int ProficiencyTier2Level;
		[DefaultValue(30)] [Range(1, 200)] public int ProficiencyTier3Level;
		[DefaultValue(45)] [Range(1, 200)] public int ProficiencyTier4Level;
		[DefaultValue(60)] [Range(1, 200)] public int ProficiencyTier5Level;
		[DefaultValue(75)] [Range(1, 200)] public int ProficiencyTier6Level;

		// Damar (19 Dec): one full branch to its capstone (92 points with the centre) plus at least 85% of a second
		// branch (74 of its 87), never enough to finish the second (92 + 82 = 174). Renamed so old saved 90s don't stick.
		[DefaultValue(168)]
		[Range(10, 400)]
		public int ProficiencyWeaponPointCap;

		[DefaultValue(2)]
		[Range(1, 5)]
		public int ProficiencyPointsPerLevel;

		[DefaultValue(50)]
		[Range(5, 100)]
		public int ProficiencyGatheringMaxPoints;

		[Header("Imbues")]
		// Damar (20 Dec): gems harder to get. Was 1.5% + 0.02% per level, then 1% + 0.015%.
		// Damar (24 Dec, inventory filling up): 0.6% + 0.008% per level. Renamed so old saved values reset.
		[DefaultValue(0.6f)]
		[Range(0f, 100f)]
		[Increment(0.1f)]
		public float EnemyGemChancePercent;

		[DefaultValue(0.008f)]
		[Range(0f, 1f)]
		[Increment(0.001f)]
		public float EnemyGemChancePerLevelPercent;

		// Damar (24 Dec): an enemy's own family of gems is this much more likely (500% = 5 times).
		[DefaultValue(500)]
		[Range(100, 2000)]
		public int ThemedGemWeightPercent;

		[DefaultValue(true)]
		public bool BossesAlwaysDropImbues;

		[DefaultValue(1)]
		[Range(1, 5)]
		public int HardmodeBossGemDrops;

		[DefaultValue(3)]
		[Range(2, 5)]
		[ReloadRequired]
		public int GemsToCombine;

		[DefaultValue(150)]
		[Range(50, 500)]
		[ReloadRequired]
		public int GemRecipeCostPercent;

		[DefaultValue(true)]
		public bool OneOfEachImbuePerItem;

		[DefaultValue(true)]
		public bool RestrictGemsByGearType;

		[DefaultValue(3)]
		[Range(1, 3)]
		public int MaxSocketsPerItem;

		// Damar (20 Dec): sockets limited by item rarity (0-5 one, 6-9 two, 10-11 three).
		[DefaultValue(6)]
		[Range(1, 11)]
		public int TwoSocketsFromRarity;

		[DefaultValue(10)] // Damar (20 Dec): 3 sockets on rarity 10 and 11 (renamed again so a saved 11 resets)
		[Range(1, 11)]
		public int ThreeSocketsMinRarity;

		[DefaultValue(2)]
		[Range(1, 3)]
		public int ExpertMasterItemSockets;

		[DefaultValue(6)]
		[Range(1, 10)]
		[ReloadRequired]
		public int CraftedGemTier;

		[DefaultValue(1.5f)]
		[Range(1f, 3f)]
		[Increment(0.1f)]
		public float GemTierCurve;

		// Damar (23 Dec): one top-tier gem filled its whole cap after caps were halved. A gem's tier X value is held to
		// this share of the type's full cap, and the tiers below scale with it, so a full cap needs two high-tier gems.
		// 100 turns it off. Cursed gems are not affected.
		[DefaultValue(60)]
		[Range(10, 100)]
		public int GemTopTierCapSharePercent;

		[DefaultValue(true)]
		public bool ProgressiveCaps;

		[DefaultValue(40)]
		[Range(10, 100)]
		public int ProgressiveCapStartPercent;

		[DefaultValue(20)]
		[Range(0, 60)]
		public int EdgeReferenceUseTime;

		[DefaultValue(true)]
		public bool MinionCrit;

		[DefaultValue(100)]
		[Range(0, 200)]
		public int MinionCritPercentOfYours;

		[DefaultValue(150)]
		[Range(100, 300)]
		public int CursedGemPowerPercent;

		[DefaultValue(20)]
		[Range(0, 100)]
		public int CursedGemCapRaisePercent;

		[DefaultValue(50)]
		[Range(0, 100)]
		public int CursedGemDropPercentOfNormal;

		[DefaultValue(50)]
		[Range(1, 200)]
		public int CursedGemMinEnemyLevel;

		public GemDropWeights GemWeights = new();

		[Header("MobLevels")]
		[DefaultValue(true)]
		public bool EnableMobLevels;

		[DefaultValue(3)]
		[Range(0, 50)]
		public int NightExtraLevels;

		[DefaultValue(2)]
		[Range(0, 50)]
		public int BloodMoonExtraMaxLevels;

		[DefaultValue(true)]
		public bool HideBossLifeBars;

		// Damar (18 Dec): ability loadouts open over time. Loadout 1 is always open.
		[DefaultValue(11)]
		[Range(1, 80)]
		public int Loadout2Level;

		[DefaultValue(33)]
		[Range(1, 80)]
		public int Loadout3Level;

		[DefaultValue(55)]
		[Range(1, 80)]
		public int Loadout4Level;


		[DefaultValue(0.015f)]
		[Range(0f, 0.2f)]
		[Increment(0.005f)]
		public float HealthPerMobLevel;

		[DefaultValue(0.008f)]
		[Range(0f, 0.2f)]
		[Increment(0.001f)]
		public float DamagePerMobLevel;

		// Boss balance (Damar, 18 Dec: the Eye of Cthulhu was a slog). Renamed from BossHealthScaling and
		// BossHealth/DamageBonusPercent so settings saved by older versions don't keep the old, higher values.
		[DefaultValue(0.5f)]
		[Range(0f, 5f)]
		[Increment(0.05f)]
		public float BossHealthLevelScaling;

		[DefaultValue(1f)]
		[Range(0f, 5f)]
		[Increment(0.05f)]
		public float BossDamageScaling;

		[DefaultValue(10)]
		[Range(0, 500)]
		public int BossExtraHealthPercent;

		[DefaultValue(10)]
		[Range(0, 500)]
		public int BossExtraDamagePercent;

		public PreHardmodeBiomeLevels PreHardmodeBiomes = new();

		public HardmodeBiomeLevels HardmodeBiomes = new();

		public BossLevels Bosses = new();

		// Damar (20 Dec, balancing): retuned from the balancing model; renamed from BossHealth so old saved values drop.
		public BossHealthPercents BossHealthByBoss = new(); // renamed 20 Dec (v0.2.37) so older saved values drop

		public BossDamagePercents BossDamage = new();

		public BossDefensePercents BossDefense = new();

		public EventLevels Events = new();

		[Header("Underlevel")]
		// Damar 23 Dec: bosses ease off for players below the level cap, so casual players aren't slowed and optimised ones aren't sped up.
		[DefaultValue(5f)]
		[Range(0f, 20f)]
		[Increment(0.5f)]
		public float BossHealthOffPerLevelUnderCap;

		[DefaultValue(25f)]
		[Range(0f, 75f)]
		public float BossHealthOffMaxPercent;

		[DefaultValue(5)]
		[Range(0, 50)]
		public int UnderlevelGraceLevels;

		[DefaultValue(2f)]
		[Range(0f, 50f)]
		[Increment(0.5f)]
		public float UnderlevelGraceDamageTakenPercentPerLevel;

		[DefaultValue(5f)]
		[Range(0f, 50f)]
		[Increment(0.5f)]
		public float UnderlevelDamageTakenPercentPerLevel;

		[DefaultValue(200f)]
		[Range(0f, 1000f)]
		[Increment(10f)]
		public float UnderlevelDamageTakenMaxPercent;

		[DefaultValue(3f)]
		[Range(0f, 20f)]
		[Increment(0.5f)]
		public float UnderlevelDamageDealtPenaltyPercentPerLevel;

		[DefaultValue(75f)]
		[Range(0f, 95f)]
		[Increment(5f)]
		public float UnderlevelDamageDealtMaxPenaltyPercent;
	}

	public class PreHardmodeBiomeLevels
	{
		// The config menu compares tables by value.
		public override bool Equals(object obj) => obj is PreHardmodeBiomeLevels other && JsonConvert.SerializeObject(this) == JsonConvert.SerializeObject(other);

		public override int GetHashCode() => JsonConvert.SerializeObject(this).GetHashCode();

		[DefaultValue(1)] [Range(1, 200)] public int ForestMin;
		[DefaultValue(3)] [Range(1, 200)] public int ForestMax;
		[DefaultValue(5)] [Range(1, 200)] public int DesertMin;
		[DefaultValue(8)] [Range(1, 200)] public int DesertMax;
		[DefaultValue(6)] [Range(1, 200)] public int SnowMin;
		[DefaultValue(9)] [Range(1, 200)] public int SnowMax;
		[DefaultValue(6)] [Range(1, 200)] public int OceanMin;
		[DefaultValue(9)] [Range(1, 200)] public int OceanMax;
		[DefaultValue(8)] [Range(1, 200)] public int SkyMin;
		[DefaultValue(11)] [Range(1, 200)] public int SkyMax;
		[DefaultValue(8)] [Range(1, 200)] public int UndergroundMin;
		[DefaultValue(11)] [Range(1, 200)] public int UndergroundMax;
		[DefaultValue(12)] [Range(1, 200)] public int CavernsMin;
		[DefaultValue(15)] [Range(1, 200)] public int CavernsMax;
		[DefaultValue(12)] [Range(1, 200)] public int MushroomMin;
		[DefaultValue(15)] [Range(1, 200)] public int MushroomMax;
		[DefaultValue(14)] [Range(1, 200)] public int CorruptionMin;
		[DefaultValue(18)] [Range(1, 200)] public int CorruptionMax;
		[DefaultValue(14)] [Range(1, 200)] public int CrimsonMin;
		[DefaultValue(18)] [Range(1, 200)] public int CrimsonMax;
		[DefaultValue(16)] [Range(1, 200)] public int JungleMin;
		[DefaultValue(20)] [Range(1, 200)] public int JungleMax;
		[DefaultValue(19)] [Range(1, 200)] public int UndergroundJungleMin;
		[DefaultValue(24)] [Range(1, 200)] public int UndergroundJungleMax;
		[DefaultValue(24)] [Range(1, 200)] public int DungeonMin;
		[DefaultValue(29)] [Range(1, 200)] public int DungeonMax;
		[DefaultValue(26)] [Range(1, 200)] public int UnderworldMin;
		[DefaultValue(31)] [Range(1, 200)] public int UnderworldMax;

		/// <summary>Lowest and highest level for enemies that spawn in this biome.</summary>
		public (int Min, int Max) Range(global::RPGLeveling.Common.MobLevels.Biome biome) => biome switch
		{
			global::RPGLeveling.Common.MobLevels.Biome.Desert => (DesertMin, DesertMax),
			global::RPGLeveling.Common.MobLevels.Biome.Snow => (SnowMin, SnowMax),
			global::RPGLeveling.Common.MobLevels.Biome.Ocean => (OceanMin, OceanMax),
			global::RPGLeveling.Common.MobLevels.Biome.Sky => (SkyMin, SkyMax),
			global::RPGLeveling.Common.MobLevels.Biome.Underground => (UndergroundMin, UndergroundMax),
			global::RPGLeveling.Common.MobLevels.Biome.Caverns => (CavernsMin, CavernsMax),
			global::RPGLeveling.Common.MobLevels.Biome.Mushroom => (MushroomMin, MushroomMax),
			global::RPGLeveling.Common.MobLevels.Biome.Corruption => (CorruptionMin, CorruptionMax),
			global::RPGLeveling.Common.MobLevels.Biome.Crimson => (CrimsonMin, CrimsonMax),
			global::RPGLeveling.Common.MobLevels.Biome.Jungle => (JungleMin, JungleMax),
			global::RPGLeveling.Common.MobLevels.Biome.UndergroundJungle => (UndergroundJungleMin, UndergroundJungleMax),
			global::RPGLeveling.Common.MobLevels.Biome.Dungeon => (DungeonMin, DungeonMax),
			global::RPGLeveling.Common.MobLevels.Biome.Underworld => (UnderworldMin, UnderworldMax),
			_ => (ForestMin, ForestMax),
		};
	}

	public class HardmodeBiomeLevels
	{
		// The config menu compares tables by value.
		public override bool Equals(object obj) => obj is HardmodeBiomeLevels other && JsonConvert.SerializeObject(this) == JsonConvert.SerializeObject(other);

		public override int GetHashCode() => JsonConvert.SerializeObject(this).GetHashCode();

		[DefaultValue(32)] [Range(1, 200)] public int ForestMin;
		[DefaultValue(36)] [Range(1, 200)] public int ForestMax;
		[DefaultValue(36)] [Range(1, 200)] public int DesertMin;
		[DefaultValue(40)] [Range(1, 200)] public int DesertMax;
		[DefaultValue(38)] [Range(1, 200)] public int SnowMin;
		[DefaultValue(42)] [Range(1, 200)] public int SnowMax;
		[DefaultValue(36)] [Range(1, 200)] public int OceanMin;
		[DefaultValue(40)] [Range(1, 200)] public int OceanMax;
		[DefaultValue(38)] [Range(1, 200)] public int SkyMin;
		[DefaultValue(42)] [Range(1, 200)] public int SkyMax;
		[DefaultValue(40)] [Range(1, 200)] public int UndergroundMin;
		[DefaultValue(44)] [Range(1, 200)] public int UndergroundMax;
		[DefaultValue(42)] [Range(1, 200)] public int CavernsMin;
		[DefaultValue(47)] [Range(1, 200)] public int CavernsMax;
		[DefaultValue(44)] [Range(1, 200)] public int MushroomMin;
		[DefaultValue(48)] [Range(1, 200)] public int MushroomMax;
		[DefaultValue(46)] [Range(1, 200)] public int CorruptionMin;
		[DefaultValue(51)] [Range(1, 200)] public int CorruptionMax;
		[DefaultValue(46)] [Range(1, 200)] public int CrimsonMin;
		[DefaultValue(51)] [Range(1, 200)] public int CrimsonMax;
		[DefaultValue(46)] [Range(1, 200)] public int HallowMin;
		[DefaultValue(51)] [Range(1, 200)] public int HallowMax;
		[DefaultValue(50)] [Range(1, 200)] public int JungleMin;
		[DefaultValue(55)] [Range(1, 200)] public int JungleMax;
		[DefaultValue(54)] [Range(1, 200)] public int UndergroundJungleMin;
		[DefaultValue(60)] [Range(1, 200)] public int UndergroundJungleMax;
		[DefaultValue(50)] [Range(1, 200)] public int UnderworldMin;
		[DefaultValue(55)] [Range(1, 200)] public int UnderworldMax;
		[DefaultValue(60)] [Range(1, 200)] public int DungeonMin;
		[DefaultValue(66)] [Range(1, 200)] public int DungeonMax;
		[DefaultValue(64)] [Range(1, 200)] public int TempleMin;
		[DefaultValue(70)] [Range(1, 200)] public int TempleMax;
		[DefaultValue(74)] [Range(1, 200)] public int LunarPillarsMin;
		[DefaultValue(80)] [Range(1, 200)] public int LunarPillarsMax;

		/// <summary>Lowest and highest level for enemies that spawn in this biome.</summary>
		public (int Min, int Max) Range(global::RPGLeveling.Common.MobLevels.Biome biome) => biome switch
		{
			global::RPGLeveling.Common.MobLevels.Biome.Desert => (DesertMin, DesertMax),
			global::RPGLeveling.Common.MobLevels.Biome.Snow => (SnowMin, SnowMax),
			global::RPGLeveling.Common.MobLevels.Biome.Ocean => (OceanMin, OceanMax),
			global::RPGLeveling.Common.MobLevels.Biome.Sky => (SkyMin, SkyMax),
			global::RPGLeveling.Common.MobLevels.Biome.Underground => (UndergroundMin, UndergroundMax),
			global::RPGLeveling.Common.MobLevels.Biome.Caverns => (CavernsMin, CavernsMax),
			global::RPGLeveling.Common.MobLevels.Biome.Mushroom => (MushroomMin, MushroomMax),
			global::RPGLeveling.Common.MobLevels.Biome.Corruption => (CorruptionMin, CorruptionMax),
			global::RPGLeveling.Common.MobLevels.Biome.Crimson => (CrimsonMin, CrimsonMax),
			global::RPGLeveling.Common.MobLevels.Biome.Hallow => (HallowMin, HallowMax),
			global::RPGLeveling.Common.MobLevels.Biome.Jungle => (JungleMin, JungleMax),
			global::RPGLeveling.Common.MobLevels.Biome.UndergroundJungle => (UndergroundJungleMin, UndergroundJungleMax),
			global::RPGLeveling.Common.MobLevels.Biome.Underworld => (UnderworldMin, UnderworldMax),
			global::RPGLeveling.Common.MobLevels.Biome.Dungeon => (DungeonMin, DungeonMax),
			global::RPGLeveling.Common.MobLevels.Biome.Temple => (TempleMin, TempleMax),
			global::RPGLeveling.Common.MobLevels.Biome.LunarPillars => (LunarPillarsMin, LunarPillarsMax),
			_ => (ForestMin, ForestMax),
		};
	}

	public class EventLevels
	{
		public override bool Equals(object obj) => obj is EventLevels other && JsonConvert.SerializeObject(this) == JsonConvert.SerializeObject(other);

		public override int GetHashCode() => JsonConvert.SerializeObject(this).GetHashCode();

		[DefaultValue(16)] [Range(1, 200)] public int GoblinArmy;
		[DefaultValue(34)] [Range(1, 200)] public int GoblinArmyHardmode;
		[DefaultValue(34)] [Range(1, 200)] public int FrostLegion;
		[DefaultValue(38)] [Range(1, 200)] public int Pirates;
		[DefaultValue(22)] [Range(1, 200)] public int OldOnesArmyTier1;
		[DefaultValue(46)] [Range(1, 200)] public int OldOnesArmyTier2;
		[DefaultValue(68)] [Range(1, 200)] public int OldOnesArmyTier3;
		[DefaultValue(44)] [Range(1, 200)] public int SolarEclipse;
		[DefaultValue(58)] [Range(1, 200)] public int SolarEclipsePostPlantera;
		[DefaultValue(60)] [Range(1, 200)] public int PumpkinMoon;
		[DefaultValue(68)] [Range(1, 200)] public int FrostMoon;
		[DefaultValue(66)] [Range(1, 200)] public int MartianMadness;
	}

	/// <summary>Boss health as a % of vanilla at the boss's own level (Damar, 19 Dec: midway between an optimised and a casual player's damage, never much slower than vanilla for a casual player).</summary>
	public class BossHealthPercents
	{
		// The config menu compares tables by value.
		public override bool Equals(object obj) => obj is BossHealthPercents other && JsonConvert.SerializeObject(this) == JsonConvert.SerializeObject(other);

		public override int GetHashCode() => JsonConvert.SerializeObject(this).GetHashCode();

		[DefaultValue(100)] [Range(50, 2000)] public int KingSlime;
		[DefaultValue(100)] [Range(50, 2000)] public int EyeOfCthulhu;
		[DefaultValue(120)] [Range(50, 2000)] public int EaterOfWorlds;
		[DefaultValue(120)] [Range(50, 2000)] public int BrainOfCthulhu;
		[DefaultValue(130)] [Range(50, 2000)] public int QueenBee;
		[DefaultValue(135)] [Range(50, 2000)] public int Deerclops;
		[DefaultValue(140)] [Range(50, 2000)] public int Skeletron;
		[DefaultValue(155)] [Range(50, 2000)] public int WallOfFlesh;
		[DefaultValue(170)] [Range(50, 2000)] public int QueenSlime;
		[DefaultValue(175)] [Range(50, 2000)] public int TheDestroyer;
		[DefaultValue(195)] [Range(50, 2000)] public int TheTwins;
		[DefaultValue(205)] [Range(50, 2000)] public int SkeletronPrime;
		[DefaultValue(220)] [Range(50, 2000)] public int Plantera;
		[DefaultValue(260)] [Range(50, 2000)] public int Golem;
		[DefaultValue(270)] [Range(50, 2000)] public int DukeFishron;
		[DefaultValue(275)] [Range(50, 2000)] public int EmpressOfLight;
		[DefaultValue(265)] [Range(50, 2000)] public int LunaticCultist;
		[DefaultValue(275)] [Range(50, 2000)] public int MoonLord;
	}

	/// <summary>Boss damage (contact and projectiles) as a % of vanilla at the boss's own level.</summary>
	public class BossDamagePercents
	{
		// The config menu compares tables by value.
		public override bool Equals(object obj) => obj is BossDamagePercents other && JsonConvert.SerializeObject(this) == JsonConvert.SerializeObject(other);

		public override int GetHashCode() => JsonConvert.SerializeObject(this).GetHashCode();

		[DefaultValue(115)] [Range(50, 2000)] public int KingSlime;
		[DefaultValue(120)] [Range(50, 2000)] public int EyeOfCthulhu;
		[DefaultValue(120)] [Range(50, 2000)] public int EaterOfWorlds;
		[DefaultValue(120)] [Range(50, 2000)] public int BrainOfCthulhu;
		[DefaultValue(125)] [Range(50, 2000)] public int QueenBee;
		[DefaultValue(130)] [Range(50, 2000)] public int Deerclops;
		[DefaultValue(130)] [Range(50, 2000)] public int Skeletron;
		[DefaultValue(145)] [Range(50, 2000)] public int WallOfFlesh;
		[DefaultValue(155)] [Range(50, 2000)] public int QueenSlime;
		[DefaultValue(160)] [Range(50, 2000)] public int TheDestroyer;
		[DefaultValue(160)] [Range(50, 2000)] public int TheTwins;
		[DefaultValue(165)] [Range(50, 2000)] public int SkeletronPrime;
		[DefaultValue(185)] [Range(50, 2000)] public int Plantera;
		[DefaultValue(200)] [Range(50, 2000)] public int Golem;
		[DefaultValue(205)] [Range(50, 2000)] public int DukeFishron;
		[DefaultValue(215)] [Range(50, 2000)] public int EmpressOfLight;
		[DefaultValue(220)] [Range(50, 2000)] public int LunaticCultist;
		[DefaultValue(225)] [Range(50, 2000)] public int MoonLord;
	}

	/// <summary>Boss defense as a % of vanilla at the boss's own level.</summary>
	public class BossDefensePercents
	{
		// The config menu compares tables by value.
		public override bool Equals(object obj) => obj is BossDefensePercents other && JsonConvert.SerializeObject(this) == JsonConvert.SerializeObject(other);

		public override int GetHashCode() => JsonConvert.SerializeObject(this).GetHashCode();

		[DefaultValue(110)] [Range(50, 2000)] public int KingSlime;
		[DefaultValue(110)] [Range(50, 2000)] public int EyeOfCthulhu;
		[DefaultValue(110)] [Range(50, 2000)] public int EaterOfWorlds;
		[DefaultValue(110)] [Range(50, 2000)] public int BrainOfCthulhu;
		[DefaultValue(110)] [Range(50, 2000)] public int QueenBee;
		[DefaultValue(115)] [Range(50, 2000)] public int Deerclops;
		[DefaultValue(115)] [Range(50, 2000)] public int Skeletron;
		[DefaultValue(125)] [Range(50, 2000)] public int WallOfFlesh;
		[DefaultValue(125)] [Range(50, 2000)] public int QueenSlime;
		[DefaultValue(130)] [Range(50, 2000)] public int TheDestroyer;
		[DefaultValue(130)] [Range(50, 2000)] public int TheTwins;
		[DefaultValue(130)] [Range(50, 2000)] public int SkeletronPrime;
		[DefaultValue(140)] [Range(50, 2000)] public int Plantera;
		[DefaultValue(150)] [Range(50, 2000)] public int Golem;
		[DefaultValue(150)] [Range(50, 2000)] public int DukeFishron;
		[DefaultValue(160)] [Range(50, 2000)] public int EmpressOfLight;
		[DefaultValue(160)] [Range(50, 2000)] public int LunaticCultist;
		[DefaultValue(160)] [Range(50, 2000)] public int MoonLord;
	}

	public class BossLevels
	{
		// The config menu compares tables by value.
		public override bool Equals(object obj) => obj is BossLevels other && JsonConvert.SerializeObject(this) == JsonConvert.SerializeObject(other);

		public override int GetHashCode() => JsonConvert.SerializeObject(this).GetHashCode();

		[DefaultValue(8)] [Range(1, 200)] public int KingSlime;
		[DefaultValue(10)] [Range(1, 200)] public int EyeOfCthulhu;
		[DefaultValue(15)] [Range(1, 200)] public int EaterOfWorlds;
		[DefaultValue(15)] [Range(1, 200)] public int BrainOfCthulhu;
		[DefaultValue(20)] [Range(1, 200)] public int QueenBee;
		[DefaultValue(22)] [Range(1, 200)] public int Deerclops;
		[DefaultValue(24)] [Range(1, 200)] public int Skeletron;
		[DefaultValue(30)] [Range(1, 200)] public int WallOfFlesh;
		[DefaultValue(36)] [Range(1, 200)] public int QueenSlime;
		[DefaultValue(40)] [Range(1, 200)] public int TheDestroyer;
		[DefaultValue(43)] [Range(1, 200)] public int TheTwins;
		[DefaultValue(46)] [Range(1, 200)] public int SkeletronPrime;
		[DefaultValue(54)] [Range(1, 200)] public int Plantera;
		[DefaultValue(62)] [Range(1, 200)] public int Golem;
		[DefaultValue(66)] [Range(1, 200)] public int DukeFishron;
		[DefaultValue(70)] [Range(1, 200)] public int EmpressOfLight;
		[DefaultValue(72)] [Range(1, 200)] public int LunaticCultist;
		[DefaultValue(80)] [Range(1, 200)] public int MoonLord;

		[DefaultValue(0)]
		[Range(0, 50)]
		public int OtherBossLevelBonus;
	}

	/// <summary>Per-player display settings.</summary>
	/// <summary>How likely each gem type is to be the one that drops. Higher = more common. 0 = never drops.</summary>
	public class GemDropWeights
	{
		// The config menu compares tables by value.
		public override bool Equals(object obj) => obj is GemDropWeights other && JsonConvert.SerializeObject(this) == JsonConvert.SerializeObject(other);

		public override int GetHashCode() => JsonConvert.SerializeObject(this).GetHashCode();

		[DefaultValue(4)] [Range(0, 100)] public int Crit;
		[DefaultValue(4)] [Range(0, 100)] public int CritDamage;
		[DefaultValue(8)] [Range(0, 100)] public int FlatDamage;
		[DefaultValue(4)] [Range(0, 100)] public int Damage;
		[DefaultValue(6)] [Range(0, 100)] public int DamageReduction;
		[DefaultValue(12)] [Range(0, 100)] public int Defense;
		[DefaultValue(7)] [Range(0, 100)] public int AttackSpeed;
		[DefaultValue(12)] [Range(0, 100)] public int MoveSpeed;
		[DefaultValue(14)] [Range(0, 100)] public int MaxLife;
		[DefaultValue(12)] [Range(0, 100)] public int MaxMana;
		[DefaultValue(10)] [Range(0, 100)] public int LifeRegen;
		[DefaultValue(3)] [Range(0, 100)] public int Lifesteal;
		[DefaultValue(8)] [Range(0, 100)] public int HealingReceived;
		[DefaultValue(10)] [Range(0, 100)] public int Thorns;
		[DefaultValue(2)] [Range(0, 100)] public int Experience;
		[DefaultValue(8)] [Range(0, 100)] public int Knockback;
		[DefaultValue(10)] [Range(0, 100)] public int MiningSpeed;
		[DefaultValue(6)] [Range(0, 100)] public int Reach;
		[DefaultValue(6)] [Range(0, 100)] public int FishingPower;
		[DefaultValue(3)] [Range(0, 100)] public int Luck;

		public int Get(global::RPGLeveling.Content.Imbues.ImbueType type) => type switch
		{
			global::RPGLeveling.Content.Imbues.ImbueType.Crit => Crit,
			global::RPGLeveling.Content.Imbues.ImbueType.CritDamage => CritDamage,
			global::RPGLeveling.Content.Imbues.ImbueType.FlatDamage => FlatDamage,
			global::RPGLeveling.Content.Imbues.ImbueType.Damage => Damage,
			global::RPGLeveling.Content.Imbues.ImbueType.DamageReduction => DamageReduction,
			global::RPGLeveling.Content.Imbues.ImbueType.Defense => Defense,
			global::RPGLeveling.Content.Imbues.ImbueType.AttackSpeed => AttackSpeed,
			global::RPGLeveling.Content.Imbues.ImbueType.MoveSpeed => MoveSpeed,
			global::RPGLeveling.Content.Imbues.ImbueType.MaxLife => MaxLife,
			global::RPGLeveling.Content.Imbues.ImbueType.MaxMana => MaxMana,
			global::RPGLeveling.Content.Imbues.ImbueType.LifeRegen => LifeRegen,
			global::RPGLeveling.Content.Imbues.ImbueType.Lifesteal => Lifesteal,
			global::RPGLeveling.Content.Imbues.ImbueType.HealingReceived => HealingReceived,
			global::RPGLeveling.Content.Imbues.ImbueType.Thorns => Thorns,
			global::RPGLeveling.Content.Imbues.ImbueType.Experience => Experience,
			global::RPGLeveling.Content.Imbues.ImbueType.Knockback => Knockback,
			global::RPGLeveling.Content.Imbues.ImbueType.MiningSpeed => MiningSpeed,
			global::RPGLeveling.Content.Imbues.ImbueType.Reach => Reach,
			global::RPGLeveling.Content.Imbues.ImbueType.FishingPower => FishingPower,
			global::RPGLeveling.Content.Imbues.ImbueType.Luck => Luck,
			_ => 0,
		};
	}

	public class LevelingClientConfig : ModConfig
	{
		public override ConfigScope Mode => ConfigScope.ClientSide;

		public static LevelingClientConfig Instance => ModContent.GetInstance<LevelingClientConfig>();

		[DefaultValue(true)]
		public bool ShowXPBar;

		[DefaultValue(20)]
		[Range(0, 1000)]
		public int XPBarOffsetFromBottom;

		[DefaultValue(0)]
		[Range(-1000, 2000)]
		public int ScanOffsetX;

		[DefaultValue(0)]
		[Range(-200, 1500)]
		public int ScanOffsetY;

		/// <summary>Scan hides an enemy's level as a red "???" when it is this many levels or more above you. 0 = never.</summary>
		[DefaultValue(20)]
		[Range(0, 100)]
		public int ScanHiddenLevelGap;

		/// <summary>Multiplayer: with Scan equipped, up to 3 nearby party members show as small panels on the left.</summary>
		[DefaultValue(true)]
		public bool ShowPartyScan;

		/// <summary>Testing: you can't be hurt (also no lava, fall or drowning damage). Only affects you.</summary>
		[Header("Testing")]
		[DefaultValue(false)]
		public bool TestInvulnerable;

		/// <summary>Testing: your weapons never use up ammo. Only affects you.</summary>
		[DefaultValue(false)]
		public bool TestUnlimitedAmmo;

		/// <summary>Size of the mod's on-screen elements (Scan panel, XP bar), like the game's own UI scale slider.</summary>
		[DefaultValue(0.85f)]
		[Range(0.5f, 2f)]
		[Increment(0.05f)]
		[Slider]
		public float HudScale;

		[DefaultValue(true)]
		public bool LevelUpMessages;

		[DefaultValue(true)]
		public bool ShowXPPopups;

		[DefaultValue(true)]
		public bool ShowBiomeBanner;
	}
}
