using System;
using System.Reflection;
using RPGLeveling.Common.NPCs;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLevelingCalamity
{
	/// <summary>
	/// Calamity support for RPGLeveling: boss levels, a level cap that rises to 120, the Super Dummy, Revengeance and Death.
	/// NPCs are looked up by name and the rest goes through the calls Calamity offers other mods, so none of its code is
	/// needed here.
	/// </summary>
	public class CalamitySupport : ModSystem
	{
		// NPC name in Calamity -> its field in the level table, what it counts as, and its share of the boss's XP. The Exo Mechs,
		// Leviathan and Anahita, and the two halves of Astrum Deus each pay a part, so a fight gives one boss's XP.
		private static readonly (string Npc, string Key, BossRole Role, float XPShare)[] List =
		{
			// Desert Scourge
			("DesertScourgeHead", "DesertScourge", BossRole.Boss, 1f),
			("DesertScourgeBody", "DesertScourge", BossRole.Part, 1f),
			("DesertScourgeTail", "DesertScourge", BossRole.Part, 1f),
			("DesertNuisanceHead", "DesertScourge", BossRole.Part, 1f),
			("DesertNuisanceBody", "DesertScourge", BossRole.Part, 1f),
			("DesertNuisanceTail", "DesertScourge", BossRole.Part, 1f),
			("DesertNuisanceHeadYoung", "DesertScourge", BossRole.Part, 1f),
			("DesertNuisanceBodyYoung", "DesertScourge", BossRole.Part, 1f),
			("DesertNuisanceTailYoung", "DesertScourge", BossRole.Part, 1f),
			// Giant Clam
			("GiantClam", "GiantClam", BossRole.Miniboss, 1f),
			// Crabulon
			("Crabulon", "Crabulon", BossRole.Boss, 1f),
			// Hive Mind
			("HiveMind", "HiveMind", BossRole.Boss, 1f),
			// Perforators
			("PerforatorHive", "Perforators", BossRole.Boss, 1f),
			("PerforatorHeadSmall", "Perforators", BossRole.Part, 1f),
			("PerforatorBodySmall", "Perforators", BossRole.Part, 1f),
			("PerforatorTailSmall", "Perforators", BossRole.Part, 1f),
			("PerforatorHeadMedium", "Perforators", BossRole.Part, 1f),
			("PerforatorBodyMedium", "Perforators", BossRole.Part, 1f),
			("PerforatorTailMedium", "Perforators", BossRole.Part, 1f),
			("PerforatorHeadLarge", "Perforators", BossRole.Part, 1f),
			("PerforatorBodyLarge", "Perforators", BossRole.Part, 1f),
			("PerforatorTailLarge", "Perforators", BossRole.Part, 1f),
			// Slime God
			("SlimeGodCore", "SlimeGod", BossRole.Boss, 1f),
			("EbonianPaladin", "SlimeGod", BossRole.Part, 1f),
			("CrimulanPaladin", "SlimeGod", BossRole.Part, 1f),
			("SplitEbonianPaladin", "SlimeGod", BossRole.Part, 1f),
			("SplitCrimulanPaladin", "SlimeGod", BossRole.Part, 1f),
			// Cryogen
			("Cryogen", "Cryogen", BossRole.Boss, 1f),
			("CryogenShield", "Cryogen", BossRole.Part, 1f),
			// Aquatic Scourge
			("AquaticScourgeHead", "AquaticScourge", BossRole.Boss, 1f),
			("AquaticScourgeBody", "AquaticScourge", BossRole.Part, 1f),
			("AquaticScourgeBodyAlt", "AquaticScourge", BossRole.Part, 1f),
			("AquaticScourgeTail", "AquaticScourge", BossRole.Part, 1f),
			// Cragmaw Mire
			("CragmawMire", "CragmawMire", BossRole.Miniboss, 1f),
			// Brimstone Elemental
			("BrimstoneElemental", "BrimstoneElemental", BossRole.Boss, 1f),
			// Calamitas Clone
			("CalamitasClone", "CalamitasClone", BossRole.Boss, 1f),
			("Cataclysm", "CalamitasClone", BossRole.Part, 1f),
			("Catastrophe", "CalamitasClone", BossRole.Part, 1f),
			// Great Sand Shark
			("GreatSandShark", "GreatSandShark", BossRole.Miniboss, 1f),
			// Leviathan and Anahita
			("Leviathan", "Leviathan", BossRole.Boss, 1f / 2),
			("Anahita", "Leviathan", BossRole.Boss, 1f / 2),
			("AnahitasIceShield", "Leviathan", BossRole.Part, 1f),
			// Astrum Aureus
			("AstrumAureus", "AstrumAureus", BossRole.Boss, 1f),
			// Plaguebringer Goliath
			("PlaguebringerGoliath", "PlaguebringerGoliath", BossRole.Boss, 1f),
			// Ravager
			("RavagerBody", "Ravager", BossRole.Boss, 1f),
			("RavagerHead", "Ravager", BossRole.Part, 1f),
			("RavagerHead2", "Ravager", BossRole.Part, 1f),
			("RavagerClawLeft", "Ravager", BossRole.Part, 1f),
			("RavagerClawRight", "Ravager", BossRole.Part, 1f),
			("RavagerLegLeft", "Ravager", BossRole.Part, 1f),
			("RavagerLegRight", "Ravager", BossRole.Part, 1f),
			// Astrum Deus
			("AstrumDeusHead", "AstrumDeus", BossRole.Boss, 1f / 2),
			("AstrumDeusBody", "AstrumDeus", BossRole.Part, 1f),
			("AstrumDeusTail", "AstrumDeus", BossRole.Part, 1f),
			// Profaned Guardians
			("ProfanedGuardianCommander", "ProfanedGuardians", BossRole.Boss, 1f),
			("ProfanedGuardianDefender", "ProfanedGuardians", BossRole.Part, 1f),
			("ProfanedGuardianHealer", "ProfanedGuardians", BossRole.Part, 1f),
			// Dragonfolly
			("Dragonfolly", "Dragonfolly", BossRole.Boss, 1f),
			// Providence
			("Providence", "Providence", BossRole.Boss, 1f),
			// Ceaseless Void
			("CeaselessVoid", "CeaselessVoid", BossRole.Boss, 1f),
			("DarkEnergy", "CeaselessVoid", BossRole.Part, 1f),
			// Storm Weaver
			("StormWeaverHead", "StormWeaver", BossRole.Boss, 1f),
			("StormWeaverBody", "StormWeaver", BossRole.Part, 1f),
			("StormWeaverTail", "StormWeaver", BossRole.Part, 1f),
			// Signus
			("Signus", "Signus", BossRole.Boss, 1f),
			// Polterghast
			("Polterghast", "Polterghast", BossRole.Boss, 1f),
			("PolterPhantom", "Polterghast", BossRole.Part, 1f),
			("PolterghastHook", "Polterghast", BossRole.Part, 1f),
			// Mauler
			("Mauler", "Mauler", BossRole.Miniboss, 1f),
			// Nuclear Terror
			("NuclearTerror", "NuclearTerror", BossRole.Miniboss, 1f),
			// Old Duke
			("OldDuke", "OldDuke", BossRole.Boss, 1f),
			// Devourer of Gods
			("DevourerofGodsHead", "DevourerOfGods", BossRole.Boss, 1f),
			("DevourerofGodsBody", "DevourerOfGods", BossRole.Part, 1f),
			("DevourerofGodsTail", "DevourerOfGods", BossRole.Part, 1f),
			// Yharon
			("Yharon", "Yharon", BossRole.Boss, 1f),
			// Exo Mechs
			("AresBody", "ExoMechs", BossRole.Boss, 1f / 3),
			("AresLaserCannon", "ExoMechs", BossRole.Part, 1f),
			("AresPlasmaFlamethrower", "ExoMechs", BossRole.Part, 1f),
			("AresGaussNuke", "ExoMechs", BossRole.Part, 1f),
			("AresTeslaCannon", "ExoMechs", BossRole.Part, 1f),
			("ThanatosHead", "ExoMechs", BossRole.Boss, 1f / 3),
			("ThanatosBody1", "ExoMechs", BossRole.Part, 1f),
			("ThanatosBody2", "ExoMechs", BossRole.Part, 1f),
			("ThanatosTail", "ExoMechs", BossRole.Part, 1f),
			("Artemis", "ExoMechs", BossRole.Boss, 1f / 6),
			("Apollo", "ExoMechs", BossRole.Boss, 1f / 6),
			// Supreme Calamitas
			("SupremeCalamitas", "SupremeCalamitas", BossRole.Boss, 1f),
			("SupremeCataclysm", "SupremeCalamitas", BossRole.Part, 1f),
			("SupremeCatastrophe", "SupremeCalamitas", BossRole.Part, 1f),
			("SepulcherHead", "SupremeCalamitas", BossRole.Part, 1f),
			("SepulcherBody", "SupremeCalamitas", BossRole.Part, 1f),
			("SepulcherBodyEnergyBall", "SupremeCalamitas", BossRole.Part, 1f),
			("SepulcherArm", "SupremeCalamitas", BossRole.Part, 1f),
			("SepulcherTail", "SupremeCalamitas", BossRole.Part, 1f),
			("BrimstoneHeart", "SupremeCalamitas", BossRole.Part, 1f),
			// Primordial Wyrm
			("PrimordialWyrmHead", "PrimordialWyrm", BossRole.Boss, 1f),
			("PrimordialWyrmBody", "PrimordialWyrm", BossRole.Part, 1f),
			("PrimordialWyrmBodyAlt", "PrimordialWyrm", BossRole.Part, 1f),
			("PrimordialWyrmTail", "PrimordialWyrm", BossRole.Part, 1f),
		};

		private static Mod calamity;

		/// <summary>Whether this world is in Revengeance or Death (Death counts as Revengeance in Calamity too).</summary>
		public static bool Revengeance => calamity?.Call("GetDifficultyActive", "revengeance") is true;

		/// <summary>Boss Rush gives bosses its own health, so it's measured the same way.</summary>
		public static bool BossRush => calamity?.Call("GetDifficultyActive", "bossrush") is true;

		private static bool Down(string boss) => calamity?.Call("GetBossDowned", boss) is true;

		// The cap is asked for many times a tick, so Calamity is only asked once a tick.
		private static uint askedAt = uint.MaxValue;
		private static bool providence, devourer, yharon, aureus, aquaticScourge, polterghast;

		public static bool Providence { get { Ask(); return providence; } }
		public static bool Aureus { get { Ask(); return aureus; } }
		public static bool AquaticScourge { get { Ask(); return aquaticScourge; } }
		public static bool Polterghast { get { Ask(); return polterghast; } }

		private static void Ask()
		{
			if (askedAt == Main.GameUpdateCount)
				return;
			askedAt = Main.GameUpdateCount;
			providence = Down("providence");
			devourer = Down("devourerofgods");
			yharon = Down("yharon");
			aureus = Down("astrumaureus");
			aquaticScourge = Down("aquaticscourge");
			polterghast = Down("polterghast");
		}

		public override void ClearWorld() => askedAt = uint.MaxValue;

		public override void PostSetupContent()
		{
			calamity = ModLoader.GetMod("CalamityMod");
			foreach (var (npc, key, role, share) in List)
			{
				FieldInfo level = typeof(CalamityBossLevels).GetField(key);
				if (calamity.TryFind(npc, out ModNPC m))
					ModSupport.AddBoss(m.Type, role, () => (int)level.GetValue(CalamityConfig.Instance.BossLevels), share);
				else
					Mod.Logger.Warn($"Calamity has no NPC called {npc}, so it uses the normal level rules.");
			}
			if (calamity.TryFind("SuperDummyNPC", out ModNPC dummy))
				ModSupport.AddDummy(dummy.Type);

			ModSupport.AddCapStep(() => CalamityConfig.Instance.ExtraLevelsMoonLord, () => true, null);
			ModSupport.AddCapStep(() => CalamityConfig.Instance.ExtraLevelsProvidence, () => { Ask(); return providence; }, "Providence");
			ModSupport.AddCapStep(() => CalamityConfig.Instance.ExtraLevelsDevourer, () => { Ask(); return devourer; }, "the Devourer of Gods");
			ModSupport.AddCapStep(() => CalamityConfig.Instance.ExtraLevelsYharon, () => { Ask(); return yharon; }, "Yharon");
			ModSupport.AddBossBoost(npc => npc.TryGetGlobalNPC(out RevengeanceHealth r) ? r.Boost : 1f,
				() => Revengeance ? CalamityConfig.Instance.RevengeanceBossDamagePercent / 100f : 1f);
		}

		public override void Unload() => calamity = null;
	}

	/// <summary>
	/// Measures how many times its normal health Revengeance or Death gives an NPC (1 = no more than usual). It has to be read
	/// in SetDefaults, before the game's difficulty scaling; this mod loads after Calamity, so its change is already in.
	/// </summary>
	public class RevengeanceHealth : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		public float Boost = 1f;

		public override void SetDefaults(NPC npc)
		{
			Boost = 1f;
			if ((CalamitySupport.Revengeance || CalamitySupport.BossRush) && ContentSamples.NpcsByNetId.TryGetValue(npc.type, out NPC normal) && normal.lifeMax > 0)
				Boost = Math.Max(1f, (float)npc.lifeMax / normal.lifeMax);
		}
	}
}
