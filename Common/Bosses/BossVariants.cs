using System.IO;
using Microsoft.Xna.Framework;
using RPGLeveling.Common.Configs;
using RPGLeveling.Common.NPCs;
using Terraria;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Bosses
{
	/// <summary>0 = a normal boss, 1 = Tempered, 2 = Arch Tempered (boss rush only).</summary>
	public enum BossVariant : byte
	{
		Normal,
		Tempered,
		Arch,
	}

	/// <summary>
	/// Damar (23 Dec): decides whether a boss that spawns is Tempered. A boss is Tempered when a Tempering Stone was
	/// used in the last 5 minutes (any boss, any summon), or, in Hardmode, when a boss that can arrive on its own
	/// (King Slime, Eye of Cthulhu, the mechanical bosses) does so and wins the natural roll. Boss rush bosses are
	/// Arch Tempered. Server / single player only; clients get the variant through the NPC's extra AI.
	/// </summary>
	public class BossVariantSystem : ModSystem
	{
		/// <summary>Game tick until which the next boss is Tempered (a Tempering Stone was used).</summary>
		public static ulong TemperArmedUntil;

		/// <summary>Last tick a player used a boss summon item (so a spawn right after it isn't natural).</summary>
		public static ulong LastSummonTick;

		/// <summary>The variant of the boss fight going on now. Boss parts and a second boss of the same fight
		/// (the other Twin) take it. Cleared once no boss is alive.</summary>
		public static BossVariant FightVariant;

		private static LevelingConfig Cfg => LevelingConfig.Instance;

		public const int ArmTicks = 60 * 60 * 5;

		/// <summary>Bosses that can turn up without a summon.</summary>
		public static bool CanArriveOnItsOwn(int type) => type is NPCID.KingSlime or NPCID.EyeofCthulhu or NPCID.TheDestroyer
			or NPCID.Retinazer or NPCID.Spazmatism or NPCID.SkeletronPrime;

		/// <summary>The main NPC of a listed boss (not a part).</summary>
		public static bool IsMainBoss(NPC npc) => npc.boss && MobLevels.BossKey(npc.type) != null && !LevelGlobalNPC.IsBossPart(npc);

		/// <summary>The Eater of Worlds' segments aren't flagged as a boss in vanilla, so they're counted here by type.</summary>
		public static bool IsEater(int type) => type is NPCID.EaterofWorldsHead or NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail;

		public static bool AnyBossAlive(int except = -1)
		{
			foreach (NPC n in Main.ActiveNPCs)
				if ((n.boss || IsEater(n.type)) && n.whoAmI != except)
					return true;
			return false;
		}

		/// <summary>Picks the variant for a boss that just spawned (server or single player).</summary>
		public static BossVariant Decide(NPC npc, IEntitySource source)
		{
			if (!Cfg.EnableTemperedBosses)
				return BossVariant.Normal;
			if (source is EntitySource_Parent { Entity: NPC parent } && parent.TryGetGlobalNPC(out LevelGlobalNPC pg) && pg.Variant != BossVariant.Normal
				&& LevelGlobalNPC.IsBossLike(npc))
				return pg.Variant;
			if (!IsMainBoss(npc) && npc.type != NPCID.EaterofWorldsHead)
				return LevelGlobalNPC.IsBossLike(npc) && AnyBossAlive(npc.whoAmI) ? FightVariant : BossVariant.Normal;
			// A second boss of the same fight (the other Twin) matches the first.
			if (FightVariant != BossVariant.Normal && AnyBossAlive(npc.whoAmI))
				return FightVariant;
			if (BossRushSystem.Active)
				return FightVariant = BossVariant.Arch;

			ulong now = Main.GameUpdateCount;
			if (TemperArmedUntil > now)
			{
				TemperArmedUntil = 0;
				return FightVariant = BossVariant.Tempered;
			}
			bool summoned = now - LastSummonTick < 60;
			if (!summoned && NPC.downedGolemBoss && CanArriveOnItsOwn(npc.type) && Main.rand.NextFloat() * 100f < NaturalChance())
				return FightVariant = BossVariant.Tempered;
			return FightVariant = BossVariant.Normal;
		}

		/// <summary>Damar (24 Dec): 2% after Golem, +2% after Lunatic Cultist, +1% for each Celestial Pillar destroyed (8% at most).</summary>
		public static float NaturalChance()
		{
			float c = Cfg.TemperedNaturalChancePercent;
			if (NPC.downedAncientCultist)
				c += 2f;
			c += (NPC.downedTowerSolar ? 1 : 0) + (NPC.downedTowerVortex ? 1 : 0) + (NPC.downedTowerNebula ? 1 : 0) + (NPC.downedTowerStardust ? 1 : 0);
			return c;
		}

		public override void PostUpdateNPCs()
		{
			if (FightVariant != BossVariant.Normal && !AnyBossAlive())
				FightVariant = BossVariant.Normal;
		}

		public override void OnWorldUnload()
		{
			TemperArmedUntil = 0;
			FightVariant = BossVariant.Normal;
		}

		/// <summary>Server: in multiplayer a summon item reaches the server as this message, so mark the summon.</summary>
		public override bool HijackGetData(ref byte messageType, ref BinaryReader reader, int playerNumber)
		{
			if (messageType == MessageID.SpawnBossUseLicenseStartEvent)
				LastSummonTick = Main.GameUpdateCount;
			return false;
		}

		/// <summary>Server or single player: a Tempering Stone was used.</summary>
		public static void Arm(int byPlayer)
		{
			TemperArmedUntil = Main.GameUpdateCount + ArmTicks;
			string who = byPlayer >= 0 && byPlayer < Main.maxPlayers ? Main.player[byPlayer].name : "Someone";
			bool tipsy = byPlayer >= 0 && byPlayer < Main.maxPlayers && Main.player[byPlayer].HasBuff(BuffID.Tipsy);
			Say(tipsy ? $"{who} ushed a Temperingsh Shtone. The nexsht bosh in the nexsht... five? Five minutesh. Will be Tempered. *hic*"
				: $"{who} used a Tempering Stone. The next boss summoned in the next 5 minutes will be Tempered.", new Color(255, 140, 60));
		}

		/// <summary>Server or single player: a Tempered summon was used; the boss it calls is Tempered.</summary>
		public static void Arm(int byPlayer, string bossName)
		{
			TemperArmedUntil = Main.GameUpdateCount + ArmTicks;
			string who = byPlayer >= 0 && byPlayer < Main.maxPlayers ? Main.player[byPlayer].name : "Someone";
			bool tipsy = byPlayer >= 0 && byPlayer < Main.maxPlayers && Main.player[byPlayer].HasBuff(BuffID.Tipsy);
			Say(tipsy ? $"{who} shummoned a Tempered {bossName}. Or two. *hic*"
				: $"{who} called a Tempered {bossName}.", new Color(255, 140, 60));
		}

		public static void Say(string text, Color color)
		{
			if (Main.netMode == NetmodeID.Server)
				ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(text), color);
			else if (Main.netMode == NetmodeID.SinglePlayer)
				Main.NewText(text, color);
		}

		public override void AddRecipeGroups()
		{
			var types = new System.Collections.Generic.List<int>();
			for (int k = 0; k < Content.Imbues.ImbueData.Count; k++)
			{
				var kind = (Content.Imbues.ImbueType)k;
				if (Content.Imbues.ImbueData.SingleTier(kind))
					continue;
				for (int t = 1; t <= Content.Imbues.ImbueData.MaxTier; t++)
				{
					int id = Content.Imbues.ImbueItem.GetType(kind, t);
					if (id > 0)
						types.Add(id);
				}
			}
			if (types.Count > 0)
				RecipeGroup.RegisterGroup(AnyGemGroup, new RecipeGroup(() => "Any gem", types.ToArray()));
		}

		public const string AnyGemGroup = "RPGLeveling:AnyGem";
	}

	/// <summary>Marks a boss summon item being used, so the boss it calls isn't taken for a natural spawn.</summary>
	public class BossSummonWatch : GlobalItem
	{
		public override bool AppliesToEntity(Item entity, bool lateInstantiation) =>
			entity.type > ItemID.None && entity.type < ItemID.Count && ItemID.Sets.SortingPriorityBossSpawns[entity.type] >= 0;

		public override bool? UseItem(Item item, Player player)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
				BossVariantSystem.LastSummonTick = Main.GameUpdateCount;
			return null;
		}

		public override bool CanUseItem(Item item, Player player)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient && player.whoAmI == Main.myPlayer)
				BossVariantSystem.LastSummonTick = Main.GameUpdateCount;
			return true;
		}
	}
}
