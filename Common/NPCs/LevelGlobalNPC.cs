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
		private bool eliteScaled, variantScaled;

		/// <summary>
		/// Damar (24 Dec): Tempered bosses weren't fast enough. A boss's own body (not its parts, which follow it)
		/// travels further along its own path each tick, without touching its velocity, so it never compounds.
		/// Left out: the Wall of Flesh (own speed rule), Golem, Moon Lord, and the bosses that fight with Calamity's moves
		/// (King Slime, the Eye, the Eater and the Brain), which already have their own speeds.
		/// </summary>
		public override void PostAI(NPC npc)
		{
			KeepSize(npc);
			if (Variant == global::RPGLeveling.Common.Bosses.BossVariant.Normal || !npc.boss || npc.velocity == Vector2.Zero
				|| npc.type is NPCID.WallofFlesh or NPCID.KingSlime or NPCID.EyeofCthulhu or NPCID.EaterofWorldsHead or NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail
				or NPCID.Golem or NPCID.BrainofCthulhu or NPCID.MoonLordCore)
				return;
			// Not during one of our own attacks: those steer to exact spots and would overshoot.
			if (npc.TryGetGlobalNPC(out global::RPGLeveling.Common.Bosses.Arch.ArchMoves m) && m.Move != 0)
				return;
			float pct = Variant == global::RPGLeveling.Common.Bosses.BossVariant.Arch ? Cfg.ArchBossSpeedPercent : Cfg.TemperedBossSpeedPercent;
			if (pct <= 100)
				return;
			Vector2 extra = npc.velocity * ((pct - 100) / 100f);
			// Bosses that walk or hop stop at the ground like any other step. Without this a falling King Slime was pushed
			// into it, and the game never stops something that is already inside a block (Damar, 26 Dec: he kept sinking).
			if (!npc.noTileCollide)
			{
				bool drop = npc.HasValidTarget && Main.player[npc.target].Top.Y > npc.Bottom.Y;
				extra = Collision.TileCollision(npc.position, extra, npc.width, npc.height, drop, drop);
			}
			npc.position += extra;
		}

		private float keptScale;

		/// <summary>
		/// Queen Slime sets her own size every tick, which wiped out the bigger Tempered size. This puts it back after
		/// her AI, growing up from the ground. (King Slime's own code does it for him.)
		/// </summary>
		private void KeepSize(NPC npc)
		{
			if (!variantScaled || npc.type != NPCID.QueenSlimeBoss || npc.scale == keptScale)
				return;
			Grow(npc, Cfg.TemperedBossSizePercent / 100f, true);
			keptScale = npc.scale;
		}

		private static void Grow(NPC npc, float f, bool fromFeet)
		{
			if (f <= 1f)
				return;
			Vector2 c = npc.Center, feet = npc.Bottom;
			npc.scale *= f;
			npc.width = (int)(npc.width * f);
			npc.height = (int)(npc.height * f);
			if (!fromFeet)
				npc.Center = c;
			else
				npc.Bottom = feet; // from the feet up, or it starts out stuck in the ground
		}

		/// <summary>Damar (23 Dec): Tempered or Arch Tempered boss (and its parts). Set on the server.</summary>
		public global::RPGLeveling.Common.Bosses.BossVariant Variant;

		private static float RushExtra => 1f + Cfg.BossRushExtraPercent / 100f;

		/// <summary>Damar (24 Dec): every Tempered boss is this level, and as strong as Moon Lord before its own buffs.</summary>
		public const int TemperedLevel = 75;

		/// <summary>Extra health for a Tempered or Arch Tempered boss, on top of its normal scaling.</summary>
		public static float VariantHealth(NPC npc, global::RPGLeveling.Common.Bosses.BossVariant v) =>
			VariantHealthBase(npc, v) * (v == global::RPGLeveling.Common.Bosses.BossVariant.Normal ? 1f
				: global::RPGLeveling.Common.Bosses.BossVariantSystem.IsEater(npc.type) ? EaterSegmentExtra
				: Cfg.TemperedBossHealthPercent / 100f); // Damar (24 Dec): mechs died too fast for test 3; the Eater has its own

		/// <summary>Damar (24 Dec): Tempered and Arch Tempered Eater segments get extra health, so a maxed
		/// character can't cut through one per hit.</summary>
		private const float EaterSegmentExtra = 5.6f; // Damar wanted 140 segments at x2.5; Calamity's worm has 62 or 57, so the same total health

		private static float VariantHealthBase(NPC npc, global::RPGLeveling.Common.Bosses.BossVariant v) => v switch
		{
			global::RPGLeveling.Common.Bosses.BossVariant.Tempered => MobLevels.Lift(npc, true, true) * Cfg.TemperedHealthPercent / 100f,
			global::RPGLeveling.Common.Bosses.BossVariant.Arch => MobLevels.Lift(npc, true, true) * Cfg.ArchHealthPercent / 100f * RushExtra,
			_ => 1f,
		};

		/// <summary>Extra damage (contact and projectiles) for a Tempered or Arch Tempered boss.</summary>
		public static float VariantDamage(NPC npc)
		{
			if (!npc.TryGetGlobalNPC(out LevelGlobalNPC g))
				return 1f;
			return g.Variant switch
			{
				global::RPGLeveling.Common.Bosses.BossVariant.Tempered => MobLevels.Lift(npc, true, false) * Cfg.TemperedDamagePercent / 100f,
				global::RPGLeveling.Common.Bosses.BossVariant.Arch => MobLevels.Lift(npc, true, false) * Cfg.ArchDamagePercent / 100f * RushExtra,
				_ => 1f,
			};
		}

		public static global::RPGLeveling.Common.Bosses.BossVariant VariantOf(NPC npc) =>
			npc.TryGetGlobalNPC(out LevelGlobalNPC g) ? g.Variant : global::RPGLeveling.Common.Bosses.BossVariant.Normal;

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

		public static bool IsBossMinion(NPC npc) => !npc.boss && (MinionTypes.Contains(npc.type) || IsBossPart(npc)
			|| (npc.TryGetGlobalNPC(out LevelGlobalNPC g) && g.BossMinion));

		private static bool AnyBossAlive()
		{
			foreach (NPC n in Main.ActiveNPCs)
				if (n.boss)
					return true;
			return false;
		}

		public override bool InstancePerEntity => true;

		private static LevelingConfig Cfg => LevelingConfig.Instance;

		public static int LevelOf(NPC npc) => npc.TryGetGlobalNPC(out LevelGlobalNPC g) ? g.Level : 0;

		public static bool IsBossPart(NPC npc) => MobLevels.BossPartTypes.Contains(npc.type);

		/// <summary>
		/// Damar 23 Dec: a boss has less health for each level the players fighting it are under the current level cap
		/// (average of players within 250 tiles, or of everyone if none are near). Players at the cap change nothing.
		/// </summary>
		private float UnderCapHealth(NPC npc)
		{
			if (!(IsBossLike(npc) || global::RPGLeveling.Common.Bosses.BossVariantSystem.IsEater(npc.type))
				|| Variant != global::RPGLeveling.Common.Bosses.BossVariant.Normal || Cfg.BossHealthOffPerLevelUnderCap <= 0f)
				return 1f;
			int cap = Progression.LevelCap(Progression.CurrentTier);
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

		public static bool IsBossLike(NPC npc) => npc.boss || IsBossPart(npc);

		private static bool CanHaveLevel(NPC npc) =>
			!npc.friendly && !npc.townNPC && !npc.CountsAsACritter && npc.lifeMax > 5 && npc.type != NPCID.TargetDummy;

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
			if (IsBossLike(npc) && Variant == global::RPGLeveling.Common.Bosses.BossVariant.Normal)
			{
				Variant = global::RPGLeveling.Common.Bosses.BossVariantSystem.Decide(npc, source);
				if (Variant == global::RPGLeveling.Common.Bosses.BossVariant.Tempered)
					Level = TemperedLevel; // Damar (24 Dec): level 75 is the level a Tempered boss is meant to be beaten at
				else if (Variant == global::RPGLeveling.Common.Bosses.BossVariant.Arch)
					Level = Math.Max(Level, MobLevels.TableLevel("MoonLord"));
				ApplyVariantScale(npc);
			}
			// Taken before any health changes, so an Elite still spawns at full health.
			float lifeFraction = npc.lifeMax > 0 ? Math.Clamp((float)npc.life / npc.lifeMax, 0.01f, 1f) : 1f;
			if (!IsBossLike(npc) && npc.realLife < 0 && !(source is EntitySource_Parent { Entity: NPC })
				&& Main.rand.NextFloat() * 100f < Cfg.EliteChancePercent)
			{
				Elite = true;
				Level += Cfg.EliteExtraLevels;
				npc.lifeMax = (int)(npc.lifeMax * Cfg.EliteHealthMultiplier);
				npc.value *= 3f;
				ApplyEliteScale(npc);
			}
			npc.lifeMax = Math.Max(1, (int)(npc.lifeMax * MobLevels.HealthFor(npc, Level) * VariantHealth(npc, Variant) * UnderCapHealth(npc)
				* global::RPGLeveling.Common.Bosses.Arch.ArchProbe.ExtraLife(npc)));
			npc.life = Math.Max(1, (int)(npc.lifeMax * lifeFraction));
			npc.netUpdate = true;
		}

		public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter binaryWriter)
		{
			binaryWriter.Write((short)Level);
			binaryWriter.Write(Elite);
			binaryWriter.Write((byte)Variant);
			// The game's own sync sends an enemy's life but not its max life, which each client works out itself
			// without the level scaling. Without this, clients saw scaled life over unscaled max (150/100) and the
			// bar didn't move until the enemy fell below its unscaled max.
			binaryWriter.Write(npc.lifeMax);
		}

		public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader binaryReader)
		{
			Level = binaryReader.ReadInt16();
			Elite = binaryReader.ReadBoolean();
			Variant = (global::RPGLeveling.Common.Bosses.BossVariant)binaryReader.ReadByte();
			ApplyVariantScale(npc);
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
			if (Variant != global::RPGLeveling.Common.Bosses.BossVariant.Normal)
				modifiers.SourceDamage *= VariantDamage(npc);
		}

		// Boss defense scales with the boss tables. Done per hit so bosses that change their own defense mid-fight
		// (Eye of Cthulhu's second phase, Golem) keep the scaling.
		public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
		{
			if (Level > 0)
				modifiers.Defense *= MobLevels.DefenseFor(npc, Level);
			if (Variant == global::RPGLeveling.Common.Bosses.BossVariant.Tempered)
				modifiers.Defense.Flat += Cfg.TemperedExtraDefense;
			else if (Variant == global::RPGLeveling.Common.Bosses.BossVariant.Arch)
				modifiers.Defense.Flat += Cfg.ArchExtraDefense;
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
			if (Variant != global::RPGLeveling.Common.Bosses.BossVariant.Normal && FightOver(npc))
				VariantRewards(npc);
			// Ability unlock credit for everyone who took part, whether or not they landed the last hit.
			// Flag 4: this kill ended an Eater of Worlds or Brain of Cthulhu fight (EoW: its last segment).
			bool evilBossDown = npc.type == NPCID.BrainofCthulhu
				|| (npc.type is NPCID.EaterofWorldsHead or NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail
					&& NPC.CountNPCS(NPCID.EaterofWorldsHead) + NPC.CountNPCS(NPCID.EaterofWorldsBody) + NPC.CountNPCS(NPCID.EaterofWorldsTail) <= 1);
			int flags = (npc.boss ? 1 : 0) | (Elite ? 2 : 0) | (evilBossDown ? 4 : 0);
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
			if (npc.boss)
			{
				// A boss at its own level gives a set share of a level. Split bosses share it.
				xp = LevelPlayer.XPToNext(Level) * Cfg.BossXPPercentOfLevel / 100.0 * Cfg.BossXPMultiplier;
				if (npc.type is NPCID.Retinazer or NPCID.Spazmatism)
					xp /= 2;
			}
			else
			{
				double lifeScale = Main.GameModeInfo.EnemyMaxLifeMultiplier > 0 ? Main.GameModeInfo.EnemyMaxLifeMultiplier : 1;
				double toughness = Math.Clamp(Math.Sqrt(npc.lifeMax / lifeScale / MobLevels.ExpectedLife(Level)), 0.5, IsBossLike(npc) ? 6.0 : 3.0);
				xp = MobLevels.KillXP(Level) * toughness;
			}
			if (Elite)
				xp *= Cfg.EliteXPMultiplier;
			// Damar (24 Dec): Tempered bosses give 120% of a level at level 75, Arch Tempered 300% of a level at 80
			// (a normal boss gives 60% of a level at its own level).
			if (Variant == global::RPGLeveling.Common.Bosses.BossVariant.Tempered)
				xp *= 2.0;
			else if (Variant == global::RPGLeveling.Common.Bosses.BossVariant.Arch)
				xp *= 5.0;
			xp *= Cfg.XPMultiplier;
			if (npc.boss && BossMinionXPPool > 0)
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
					if (npc.boss) share = share * 115 / 100; // +15% from bosses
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
			if (!npc.boss)
			{
				// Damar (24 Dec): enemies drop no gems until a boss has been beaten (bosses always drop theirs).
				if (!AnyBossBeaten)
					return;
				// Damar (24 Dec, "my inventory keeps getting full of them"): nothing a boss brings drops gems: its
				// parts and segments, its minions, or anything killed while a boss is alive.
				if (IsBossLike(npc) || npc.ModNPC is global::RPGLeveling.Content.Bosses.Arch.ArchMinion
					|| global::RPGLeveling.Common.Bosses.BossVariantSystem.AnyBossAlive(npc.whoAmI))
					return;
			}
			int maxTier = Progression.MaxImbueTier;
			// Drops stop one tier below what can be crafted, so the top tier always needs the boss materials.
			int dropCap = Math.Max(1, maxTier - 1);
			int tier = Math.Clamp(1 + Level / 10 - Main.rand.Next(2) + (Elite ? 1 : 0), 1, dropCap);
			// Tempered and Arch Tempered bosses drop gems two tiers better (up to the best tier the world allows).
			if (Variant != global::RPGLeveling.Common.Bosses.BossVariant.Normal)
				tier = Math.Min(tier + 2, maxTier);

			int count = 0;
			float normalChance = (Cfg.EnemyGemChancePercent + Level * Cfg.EnemyGemChancePerLevelPercent) / 100f;
			ImbueType[] theme = npc.boss ? null : GemThemes.For(npc);
			if (Elite)
				count = 1; // elites always drop a gem, one tier better than usual
			else if (npc.boss && Cfg.BossesAlwaysDropImbues)
				count = Main.hardMode ? Cfg.HardmodeBossGemDrops : 1;
			else if (Main.rand.NextFloat() < normalChance)
				count = 1;

			// Damar (19 Dec): Cursed gems drop only after Plantera, from enemies of a fitting level, at half the
			// normal gem chance (a separate roll, gem type by the same drop weights).
			if (NPC.downedPlantBoss && Level >= Cfg.CursedGemMinEnemyLevel)
			{
				float baseChance = Elite || npc.boss && Cfg.BossesAlwaysDropImbues ? 1f : normalChance;
				if (Main.rand.NextFloat() < baseChance * Cfg.CursedGemDropPercentOfNormal / 100f)
					Item.NewItem(npc.GetSource_Loot(), npc.getRect(), ImbueItem.GetType(RollGemType(null, theme), ImbueData.CursedTier));
			}

			for (int i = 0; i < count; i++)
			{
				var type = RollGemType(null, theme);
				Item.NewItem(npc.GetSource_Loot(), npc.getRect(), ImbueItem.GetType(type, tier));
			}
		}

		/// <summary>True when this kill ends the boss fight (the last Twin, the last Eater of Worlds segment).</summary>
		private static bool FightOver(NPC npc)
		{
			if (global::RPGLeveling.Common.Bosses.BossVariantSystem.IsEater(npc.type))
				return NPC.CountNPCS(NPCID.EaterofWorldsHead) + NPC.CountNPCS(NPCID.EaterofWorldsBody) + NPC.CountNPCS(NPCID.EaterofWorldsTail) <= 1;
			return npc.boss && !global::RPGLeveling.Common.Bosses.BossVariantSystem.AnyBossAlive(npc.whoAmI);
		}

		/// <summary>
		/// Damar (23 Dec). Tempered: a Tempered Trophy, and 1 in 5 an extra Treasure Bag (Expert and Master) or an extra
		/// gem (Classic). Arch Tempered: a tier X gem and a 25% chance of a Cursed gem, on top of the normal loot.
		/// </summary>
		private void VariantRewards(NPC npc)
		{
			var src = npc.GetSource_Loot();
			if (Variant == global::RPGLeveling.Common.Bosses.BossVariant.Tempered)
			{
				Item.NewItem(src, npc.getRect(), ModContent.ItemType<global::RPGLeveling.Content.Bosses.TemperedTrophy>());
				if (Main.rand.NextBool(5))
				{
					int bag = BagOf(npc.type);
					if (Main.expertMode && bag > 0)
						npc.DropItemInstanced(npc.position, npc.Size, bag);
					else
						Item.NewItem(src, npc.getRect(), ImbueItem.GetType(RollGemType(), Math.Max(1, Progression.MaxImbueTier)));
				}
			}
			else if (Variant == global::RPGLeveling.Common.Bosses.BossVariant.Arch)
			{
				Item.NewItem(src, npc.getRect(), ImbueItem.GetType(RollGemType(), ImbueData.MaxTier));
				if (Main.rand.NextBool(4))
					Item.NewItem(src, npc.getRect(), ImbueItem.GetType(RollGemType(), ImbueData.CursedTier));
			}
		}

		private static int BagOf(int type) => MobLevels.BossKey(type) switch
		{
			"KingSlime" => ItemID.KingSlimeBossBag,
			"EyeOfCthulhu" => ItemID.EyeOfCthulhuBossBag,
			"EaterOfWorlds" => ItemID.EaterOfWorldsBossBag,
			"BrainOfCthulhu" => ItemID.BrainOfCthulhuBossBag,
			"QueenBee" => ItemID.QueenBeeBossBag,
			"Deerclops" => ItemID.DeerclopsBossBag,
			"Skeletron" => ItemID.SkeletronBossBag,
			"WallOfFlesh" => ItemID.WallOfFleshBossBag,
			"QueenSlime" => ItemID.QueenSlimeBossBag,
			"TheDestroyer" => ItemID.DestroyerBossBag,
			"TheTwins" => ItemID.TwinsBossBag,
			"SkeletronPrime" => ItemID.SkeletronPrimeBossBag,
			"Plantera" => ItemID.PlanteraBossBag,
			"Golem" => ItemID.GolemBossBag,
			"DukeFishron" => ItemID.FishronBossBag,
			"EmpressOfLight" => ItemID.FairyQueenBossBag,
			"MoonLord" => ItemID.MoonLordBossBag,
			_ => 0,
		};

		/// <summary>
		/// Damar (24 Dec): Tempered and Arch Tempered bosses are bigger, picture and hitbox, grown around their middle.
		/// Done once on every side from the synced variant. The Wall of Flesh and Moon Lord are left alone: their
		/// parts sit at fixed places that a bigger hitbox would not match.
		/// </summary>
		private void ApplyVariantScale(NPC npc)
		{
			if (variantScaled || Variant == global::RPGLeveling.Common.Bosses.BossVariant.Normal)
				return;
			variantScaled = true;
			if (npc.type is NPCID.WallofFlesh or NPCID.WallofFleshEye or NPCID.MoonLordCore or NPCID.MoonLordHand
				or NPCID.MoonLordHead or NPCID.MoonLordFreeEye or NPCID.MoonLordLeechBlob)
				return;
			Grow(npc, Cfg.TemperedBossSizePercent / 100f, !npc.noTileCollide);
			keptScale = npc.scale;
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
			if (Variant == global::RPGLeveling.Common.Bosses.BossVariant.Tempered)
				typeName = "Tempered " + typeName;
			else if (Variant == global::RPGLeveling.Common.Bosses.BossVariant.Arch)
				typeName = "Arch Tempered " + typeName;
		}

		// Elites glow gold and shed sparkles so they stand out.
		public override void DrawEffects(NPC npc, ref Color drawColor)
		{
			// Tempered bosses are tinted ember orange, Arch Tempered ones violet.
			if (Variant != global::RPGLeveling.Common.Bosses.BossVariant.Normal)
			{
				bool arch = Variant == global::RPGLeveling.Common.Bosses.BossVariant.Arch;
				drawColor = Color.Lerp(drawColor, arch ? new Color(190, 110, 255) : new Color(255, 130, 60), 0.4f);
				if (Main.rand.NextBool(arch ? 3 : 5))
				{
					Dust d = Dust.NewDustDirect(npc.position, npc.width, npc.height, arch ? DustID.PurpleTorch : DustID.Torch, 0f, -1.5f, 100, default, 1.4f);
					d.noGravity = true;
				}
			}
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
				if (n.boss)
					return;
			LevelGlobalNPC.BossMinionXPPool = 0;
		}

		public override void OnWorldUnload() => LevelGlobalNPC.BossMinionXPPool = 0;
	}
}
