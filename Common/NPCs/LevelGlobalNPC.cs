using System.Linq;
using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Configs;
using RPGLeveling.Common.Players;
using RPGLeveling.Content.Imbues;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.NPCs
{
	/// <summary>Gives every enemy a level (from its biome or the boss table), scales it, and hands out XP and gems.</summary>
	public class LevelGlobalNPC : GlobalNPC
	{
		public int Level;

		/// <summary>A rare, tougher version of a normal enemy: higher level, more health, more XP, a better gem.</summary>
		public bool Elite;
		private bool eliteScaled;

		/// <summary>Spawned by a boss or part of one (Probes, The Hungry, Leeches, Creepers, Bees...). Set on the server.</summary>
		public bool BossMinion;

		/// <summary>
		/// Damar (18 Dec): boss minions give no XP when killed. Their XP is saved here and added to the boss's own
		/// reward when it dies, capped at a share of that reward (config BossMinionXPCapPercent). Server / single player only.
		/// </summary>
		public static double BossMinionXPPool;

		private static readonly System.Collections.Generic.HashSet<int> MinionTypes = new()
		{
			NPCID.ServantofCthulhu, NPCID.TheHungry, NPCID.TheHungryII, NPCID.LeechHead, NPCID.LeechBody, NPCID.LeechTail,
			NPCID.Bee, NPCID.BeeSmall, NPCID.Probe, NPCID.Creeper, NPCID.SkeletronHand, NPCID.PlanterasTentacle,
			NPCID.Sharkron, NPCID.Sharkron2, NPCID.DetonatingBubble, NPCID.CultistDragonHead, NPCID.CultistDragonBody1,
			NPCID.CultistDragonBody2, NPCID.CultistDragonBody3, NPCID.CultistDragonBody4, NPCID.CultistDragonTail,
			NPCID.AncientCultistSquidhead, NPCID.CultistBossClone, NPCID.QueenSlimeMinionBlue, NPCID.QueenSlimeMinionPink,
			NPCID.QueenSlimeMinionPurple, NPCID.MoonLordFreeEye, NPCID.WallofFleshEye,
		};

		public static bool IsBossMinion(NPC npc) => !BossUtil.IsBoss(npc) && (MinionTypes.Contains(npc.type) || IsBossPart(npc)
			|| (npc.TryGetGlobalNPC(out LevelGlobalNPC g) && g.BossMinion));

		private static bool AnyBossAlive()
		{
			foreach (NPC n in Main.ActiveNPCs)
				if (BossUtil.IsBoss(n))
					return true;
			return false;
		}

		public override bool InstancePerEntity => true;

		/// <summary>
		/// Our level health for this NPC. If another mod has already given a boss extra health, it ends up with the bigger of
		/// the two boosts instead of both multiplied (Damar, 29 Dec).
		/// </summary>
		private float LevelHealth(NPC npc)
		{
			float ours = MobLevels.HealthFor(npc, Level);
			float already = IsBossLike(npc) ? ModSupport.BossHealthAlready(npc) : 1f;
			return already > 1f ? Math.Max(1f, ours / already) : ours;
		}

		private static LevelingConfig Cfg => LevelingConfig.Instance;

		public static int LevelOf(NPC npc) => npc.TryGetGlobalNPC(out LevelGlobalNPC g) ? g.Level : 0;

		public static bool IsBossPart(NPC npc) => MobLevels.BossPartTypes.Contains(npc.type) || ModSupport.IsPart(npc.type);

		/// <summary>
		/// Damar 23 Dec: a boss has less health for each level the players fighting it are under the current level cap
		/// (average of players within 250 tiles, or of everyone if none are near). Players at the cap change nothing.
		/// </summary>
		public float UnderCapHealth(NPC npc)
		{
			if (!IsBossLike(npc) || Cfg.BossHealthOffPerLevelUnderCap <= 0f)
				return 1f;
			int cap = Progression.LevelCap(Progression.CurrentTier);
			// Extra levels from an add-on don't make a level 80 player "under the cap" for bosses made for level 80.
			if (ModSupport.ExtraLevels > 0)
				cap = Math.Min(cap, Math.Max(Cfg.MaxLevel, Level));
			float gap = 0f, near = 0f, all = 0f;
			int nNear = 0, nAll = 0;
			foreach (Player p in Main.ActivePlayers)
			{
				if (!p.TryGetModPlayer(out Common.Players.LevelPlayer lp))
					continue;
				gap = Math.Max(0, cap - Math.Min(lp.Level, cap));
				all += gap;
				nAll++;
				if (p.DistanceSQ(npc.Center) < 250f * 16f * 250f * 16f)
				{
					near += gap;
					nNear++;
				}
			}
			float avg = nNear > 0 ? near / nNear : nAll > 0 ? all / nAll : 0f;
			float off = Math.Min(Cfg.BossHealthOffMaxPercent, avg * Cfg.BossHealthOffPerLevelUnderCap);
			return 1f - off / 100f;
		}

		public static bool IsBossLike(NPC npc) => BossUtil.IsBoss(npc) || IsBossPart(npc);

		private static bool CanHaveLevel(NPC npc) =>
			!npc.friendly && !npc.townNPC && !npc.CountsAsACritter && npc.lifeMax > 5 && !ModSupport.IsDummy(npc);

		public override void OnSpawn(NPC npc, IEntitySource source) => Assign(npc, source, alive: true);

		/// <summary>
		/// Some enemies are turned into another type after they spawn (a Christmas slime becomes a Present Slime, wall
		/// crawlers switch forms), which wipes the level set in OnSpawn. Any enemy still without a level gets one here.
		/// ResetEffects runs every update even when another mod skips the enemy's AI, unlike PostAI.
		/// On a multiplayer client, an enemy that never received its level asks the server to resend it.
		/// </summary>
		public override void ResetEffects(NPC npc)
		{
			if (Level > 0 || !CanHaveLevel(npc))
				return;
			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				if (Cfg.EnableMobLevels && Main.GameUpdateCount >= nextRequest)
				{
					nextRequest = Main.GameUpdateCount + 60; // at most once a second per enemy
					ModPacket p = Mod.GetPacket();
					p.Write((byte)global::RPGLeveling.RPGLeveling.MessageType.RequestNPCLevel);
					p.Write((short)npc.whoAmI);
					p.Send();
				}
				return;
			}
			Assign(npc, null, alive: true);
		}

		private uint nextRequest;

		/// <summary>Server: makes sure the enemy has a level, then sends its data (level included) to every client.</summary>
		public static void EnsureLevel(NPC npc)
		{
			if (npc.TryGetGlobalNPC(out LevelGlobalNPC g) && g.Level <= 0)
				g.Assign(npc, null, alive: true);
			npc.netUpdate = true;
		}

		/// <param name="alive">False when called from OnKill: the enemy only needs a level for its rewards, so it is
		/// not rolled as an Elite and its health is left alone.</param>
		private void Assign(NPC npc, IEntitySource source, bool alive)
		{
			// The server (or single player) decides the level; clients get it through SendExtraAI.
			if (Main.netMode == NetmodeID.MultiplayerClient || !Cfg.EnableMobLevels || !CanHaveLevel(npc))
				return;

			int? bossLevel = MobLevels.BossLevel(npc);
			if (bossLevel.HasValue)
				Level = bossLevel.Value;
			else if (source is not EntitySource_Parent { Entity: NPC } && ModSupport.EnemyLevel(npc.type) is int own)
				Level = own; // an add-on gave this enemy its own level
			else if (Cfg.EnableEventXP && global::RPGLeveling.Common.Systems.EventXP.EventOf(npc) is var ev && ev != global::RPGLeveling.Common.Systems.GameEvent.None)
				Level = global::RPGLeveling.Common.Systems.EventXP.EventLevel(ev) + Main.rand.Next(-2, 3); // events have a level of their own
			else if (source is EntitySource_Parent { Entity: NPC parent } && LevelOf(parent) > 0)
			{
				Level = LevelOf(parent); // worm segments, spawned minions
				if (IsBossLike(parent) || (parent.TryGetGlobalNPC(out LevelGlobalNPC pg) && pg.BossMinion))
					BossMinion = true;
			}
			else
				Level = MobLevels.LevelForPosition(npc);

			Level = Math.Max(1, Level);
			if (!alive)
				return;
			// Taken before any health changes, so an Elite still spawns at full health.
			float lifeFraction = npc.lifeMax > 0 ? Math.Clamp((float)npc.life / npc.lifeMax, 0.01f, 1f) : 1f;
			if (!IsBossLike(npc) && ModSupport.Level(npc.type) == null && npc.realLife < 0 && !(source is EntitySource_Parent { Entity: NPC })
				&& Main.rand.NextFloat() * 100f < Cfg.EliteChancePercent)
			{
				Elite = true;
				Level += Cfg.EliteExtraLevels;
				npc.lifeMax = (int)(npc.lifeMax * Cfg.EliteHealthMultiplier);
				npc.value *= 3f;
				ApplyEliteScale(npc);
			}
			npc.lifeMax = Math.Max(1, (int)(npc.lifeMax * LevelHealth(npc) * UnderCapHealth(npc)));
			npc.life = Math.Max(1, (int)(npc.lifeMax * lifeFraction));
			npc.netUpdate = true;
		}

		public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter binaryWriter)
		{
			binaryWriter.Write((short)Level);
			binaryWriter.Write(Elite);
			// The game's own sync sends an enemy's life but not its max life, which each client works out itself
			// without the level scaling. Without this, clients saw scaled life over unscaled max (150/100) and the
			// bar didn't move until the enemy fell below its unscaled max.
			binaryWriter.Write(npc.lifeMax);
		}

		public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader binaryReader)
		{
			Level = binaryReader.ReadInt16();
			Elite = binaryReader.ReadBoolean();
			if (Elite)
				ApplyEliteScale(npc);
			int lifeMax = binaryReader.ReadInt32();
			if (lifeMax > 0)
				npc.lifeMax = lifeMax;
		}

		// Contact damage is worked out on the client that gets hit, so it is scaled here instead of changing npc.damage.
		public override void ModifyHitPlayer(NPC npc, Player target, ref Player.HurtModifiers modifiers)
		{
			if (Level > 0)
				modifiers.SourceDamage *= MobLevels.DamageFor(npc, Level);
			if (Elite)
				modifiers.SourceDamage *= Cfg.EliteDamageMultiplier;
		}

		// Boss defense scales with the boss tables. Done per hit so bosses that change their own defense mid-fight
		// (Eye of Cthulhu's second phase, Golem) keep the scaling.
		public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
		{
			if (Level > 0)
				modifiers.Defense *= MobLevels.DefenseFor(npc, Level);
		}

		// ---------- Rewards ----------

		public override void OnKill(NPC npc)
		{
			if (Level <= 0 && !Cfg.EnableMobLevels && CanHaveLevel(npc))
				Level = 1; // mob levels off: still give XP
			if (Level <= 0)
				Assign(npc, null, alive: false); // killed before its first update, after a type change wiped its level

			if (Level <= 0 || npc.SpawnedFromStatue || !CanHaveLevel(npc))
				return;
			// Only the head of a multi-segment enemy pays out.
			if (npc.realLife >= 0 && npc.realLife != npc.whoAmI)
				return;

			// Invasion, moon and eclipse enemies give no XP themselves: finishing the event pays out instead.
			float range = Cfg.XPShareRangeTiles * 16f;
			bool Helped(int i) => npc.playerInteraction[i] || Main.player[i].DistanceSQ(npc.Center) <= range * range;
			if (!global::RPGLeveling.Common.Systems.EventXP.RecordKill(npc, Helped))
				GiveXP(npc);
			DropGems(npc);
			// Ability unlock credit for everyone who took part, whether or not they landed the last hit.
			// Flag 4: this kill ended an Eater of Worlds or Brain of Cthulhu fight (EoW: its last segment).
			bool evilBossDown = npc.type == NPCID.BrainofCthulhu
				|| (npc.type is NPCID.EaterofWorldsHead or NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail
					&& NPC.CountNPCS(NPCID.EaterofWorldsHead) + NPC.CountNPCS(NPCID.EaterofWorldsBody) + NPC.CountNPCS(NPCID.EaterofWorldsTail) <= 1);
			int flags = (BossUtil.IsBoss(npc) ? 1 : 0) | (Elite ? 2 : 0) | (evilBossDown ? 4 : 0);
			for (int i = 0; i < Main.maxPlayers; i++)
				if (Main.player[i].active && Helped(i))
					global::RPGLeveling.Common.Abilities.AbilityPlayer.SendCredit(i, global::RPGLeveling.Common.Abilities.AbilityPlayer.CreditKind.Kill, npc.type, Level, flags);
		}

		/// <summary>Gives a player XP as if from a kill at this level (sent to them in multiplayer).</summary>
		public static void SendKillXP(int player, long amount, int level, int npcType = -1)
		{
			if (Main.netMode == NetmodeID.Server)
			{
				ModPacket packet = ModContent.GetInstance<RPGLeveling>().GetPacket();
				packet.Write((byte)RPGLeveling.MessageType.GainXP);
				packet.Write(amount);
				packet.Write(level);
				packet.Write(npcType);
				packet.Send(player);
			}
			else if (player == Main.myPlayer)
			{
				Main.player[player].GetModPlayer<LevelPlayer>().GainKillXP(amount, level, npcType);
			}
		}

		private void GiveXP(NPC npc)
		{
			// Higher-level enemies are worth more, and tougher ones (more health than usual for their level) a bit more,
			// but kill XP grows slower than the XP needed per level, so later levels take more kills.
			double xp;
			bool evilSegment = npc.type is NPCID.EaterofWorldsHead or NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail
				&& (NPC.CountNPCS(NPCID.EaterofWorldsHead) + NPC.CountNPCS(NPCID.EaterofWorldsBody) + NPC.CountNPCS(NPCID.EaterofWorldsTail)) > 1;
			if ((IsBossMinion(npc) || evilSegment) && AnyBossAlive())
			{
				// Boss minions and leftover Eater of Worlds segments pay into the boss reward instead.
				double toughnessM = Math.Clamp(Math.Sqrt(npc.lifeMax / Math.Max(1.0, Main.GameModeInfo.EnemyMaxLifeMultiplier) / MobLevels.ExpectedLife(Level)), 0.5, 3.0);
				BossMinionXPPool += MobLevels.KillXP(Level) * (evilSegment ? 1.0 : toughnessM) * Cfg.XPMultiplier;
				return;
			}
			if (BossUtil.IsBoss(npc))
			{
				// A boss at its own level gives a set share of a level. Split bosses share it.
				xp = LevelPlayer.XPToNext(Level) * Cfg.BossXPPercentOfLevel / 100.0 * Cfg.BossXPMultiplier;
				if (npc.type is NPCID.Retinazer or NPCID.Spazmatism)
					xp /= 2;
				xp *= ModSupport.XPShare(npc.type);
			}
			else
			{
				double lifeScale = Main.GameModeInfo.EnemyMaxLifeMultiplier > 0 ? Main.GameModeInfo.EnemyMaxLifeMultiplier : 1;
				double toughness = Math.Clamp(Math.Sqrt(npc.lifeMax / lifeScale / MobLevels.ExpectedLife(Level)), 0.5, IsBossLike(npc) ? 6.0 : 3.0);
				xp = MobLevels.KillXP(Level) * toughness;
			}
			if (Elite)
				xp *= Cfg.EliteXPMultiplier;
			xp *= Cfg.XPMultiplier;
			if (BossUtil.IsBoss(npc) && BossMinionXPPool > 0)
			{
				xp += Math.Min(BossMinionXPPool, xp * Cfg.BossMinionXPCapPercent / 100.0);
				BossMinionXPPool = 0;
			}
			long amount = Math.Max(1, (long)xp);

			float range = Cfg.XPShareRangeTiles * 16f;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player p = Main.player[i];
				if (!p.active || p.dead)
					continue;
				bool helped = npc.playerInteraction[i] || p.DistanceSQ(npc.Center) <= range * range;
				if (!helped)
					continue;
				long share = amount;
				if (global::RPGLeveling.Common.Abilities.AbilityPlayer.Has(p, global::RPGLeveling.Common.Abilities.AbilityId.BountyHunter))
				{
					if (Elite) share = share * 5 / 4;       // +25% from Elites
					if (BossUtil.IsBoss(npc)) share = share * 115 / 100; // +15% from bosses
				}

				if (Main.netMode == NetmodeID.Server)
				{
					ModPacket packet = Mod.GetPacket();
					packet.Write((byte)RPGLeveling.MessageType.GainXP);
					packet.Write(share);
					packet.Write(Level);
					packet.Write(npc.type);
					packet.Send(i);
				}
				else if (i == Main.myPlayer)
				{
					p.GetModPlayer<LevelPlayer>().GainKillXP(share, Level, npc.type);
				}
			}
		}

		/// <summary>Picks a gem type using the per-gem drop weights in the config.</summary>
		/// <param name="allowed">Only gem types this returns true for can be picked (null = all).</param>
		public static ImbueType RollGemType(System.Func<ImbueType, bool> allowed = null, ImbueType[] themed = null)
		{
			var weights = Cfg.GemWeights;
			int Weight(int i)
			{
				if (ImbueData.SingleTier((ImbueType)i) || allowed != null && !allowed((ImbueType)i))
					return 0;
				int w = System.Math.Max(0, weights.Get((ImbueType)i));
				return themed != null && System.Array.IndexOf(themed, (ImbueType)i) >= 0 ? w * Cfg.ThemedGemWeightPercent / 100 : w;
			}
			int total = 0;
			for (int i = 0; i < ImbueData.Count; i++)
				total += Weight(i);
			if (total <= 0)
			{
				var options = Enumerable.Range(0, ImbueData.Count).Where(i => !ImbueData.SingleTier((ImbueType)i) && (allowed == null || allowed((ImbueType)i))).ToList();
				return (ImbueType)(options.Count > 0 ? options[Main.rand.Next(options.Count)] : Main.rand.Next(ImbueData.Count));
			}
			int roll = Main.rand.Next(total);
			for (int i = 0; i < ImbueData.Count; i++)
			{
				roll -= Weight(i);
				if (roll < 0)
					return (ImbueType)i;
			}
			return ImbueType.MaxLife;
		}

		/// <summary>True once any boss has been beaten in this world.</summary>
		private static bool AnyBossBeaten => NPC.downedSlimeKing || NPC.downedBoss1 || NPC.downedBoss2 || NPC.downedBoss3
			|| NPC.downedQueenBee || NPC.downedDeerclops || Main.hardMode;

		private void DropGems(NPC npc)
		{
			if (!BossUtil.IsBoss(npc))
			{
				// Damar (24 Dec): enemies drop no gems until a boss has been beaten (bosses always drop theirs).
				if (!AnyBossBeaten)
					return;
				// Damar (24 Dec, "my inventory keeps getting full of them"): nothing a boss brings drops gems: its
				// parts and segments, its minions, or anything killed while a boss is alive.
				if (IsBossLike(npc) || BossUtil.AnyBossAlive(npc.whoAmI))
					return;
			}
			int maxTier = Progression.MaxImbueTier;
			// Drops stop one tier below what can be crafted, so the top tier always needs the boss materials.
			int dropCap = Math.Max(1, maxTier - 1);
			int tier = Math.Clamp(1 + Level / 10 - Main.rand.Next(2) + (Elite ? 1 : 0), 1, dropCap);

			int count = 0;
			float normalChance = (Cfg.EnemyGemChancePercent + Level * Cfg.EnemyGemChancePerLevelPercent) / 100f;
			ImbueType[] theme = BossUtil.IsBoss(npc) ? null : GemThemes.For(npc);
			if (Elite)
				count = 1; // elites always drop a gem, one tier better than usual
			else if (BossUtil.IsBoss(npc) && Cfg.BossesAlwaysDropImbues)
				count = Main.hardMode ? Cfg.HardmodeBossGemDrops : 1;
			else if (Main.rand.NextFloat() < normalChance)
				count = 1;

			// Damar (19 Dec): Cursed gems drop only after Plantera, from enemies of a fitting level, at half the
			// normal gem chance (a separate roll, gem type by the same drop weights).
			if (NPC.downedPlantBoss && Level >= Cfg.CursedGemMinEnemyLevel)
			{
				float baseChance = Elite || BossUtil.IsBoss(npc) && Cfg.BossesAlwaysDropImbues ? 1f : normalChance;
				if (Main.rand.NextFloat() < baseChance * Cfg.CursedGemDropPercentOfNormal / 100f)
					Item.NewItem(npc.GetSource_Loot(), npc.getRect(), ImbueItem.GetType(RollGemType(null, theme), ImbueData.CursedTier));
			}

			for (int i = 0; i < count; i++)
			{
				var type = RollGemType(null, theme);
				Item.NewItem(npc.GetSource_Loot(), npc.getRect(), ImbueItem.GetType(type, tier));
			}
		}

		private void ApplyEliteScale(NPC npc)
		{
			if (eliteScaled)
				return;
			eliteScaled = true;
			npc.scale *= 1.15f;
		}

		public override void ModifyTypeName(NPC npc, ref string typeName)
		{
			if (Elite)
				typeName = "Elite " + typeName;
		}

		// Elites glow gold and shed sparkles so they stand out.
		public override void DrawEffects(NPC npc, ref Color drawColor)
		{
			if (!Elite)
				return;
			drawColor = Color.Lerp(drawColor, new Color(255, 215, 110), 0.35f);
			if (Main.rand.NextBool(6))
			{
				Dust d = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.GoldFlame, 0f, -1f, 100, default, 1.1f);
				d.noGravity = true;
			}
		}
	}
}

namespace RPGLeveling.Common.NPCs
{
	/// <summary>Empties the boss minion XP pool once no boss is alive (the boss despawned or everyone died).</summary>
	public class BossMinionPoolSystem : Terraria.ModLoader.ModSystem
	{
		public override void PostUpdateNPCs()
		{
			if (LevelGlobalNPC.BossMinionXPPool <= 0)
				return;
			foreach (Terraria.NPC n in Terraria.Main.ActiveNPCs)
				if (BossUtil.IsBoss(n))
					return;
			LevelGlobalNPC.BossMinionXPPool = 0;
		}

		public override void OnWorldUnload() => LevelGlobalNPC.BossMinionXPPool = 0;
	}
}
