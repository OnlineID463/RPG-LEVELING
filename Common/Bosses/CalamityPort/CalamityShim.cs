// Support code for the boss movesets ported from the Calamity Mod (see CREDITS.md). The movesets themselves are in the
// other files of this folder; this file stands in for the parts of Calamity they lean on, using only the game's own
// sounds and pictures.
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Bosses.Arch;
using RPGLeveling.Common.NPCs;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Bosses.CalamityPort
{
	/// <summary>A boss's own replacement AI. One instance per NPC, made on the server and mirrored on clients.</summary>
	public abstract class VanillaAIOverride
	{
		public NPC NPC;
		public bool DisableMultiplayerSmoothing;
		public virtual bool EnableMultiplayerSmoothingAheadOfAI => false;
		public abstract bool AI(Mod mod);
		public virtual void SetDefaults(Mod mod) { }
		public virtual void OnSpawn(Mod mod) { }
		public virtual void SendExtraAI(BitWriter bitWriter, BinaryWriter binaryWriter) { }
		public virtual void ReceiveExtraAI(BitReader bitReader, BinaryReader binaryReader) { }
		public virtual bool? CanBeHitByProjectile(Mod mod, Projectile projectile) => null;
		public virtual void ModifyHitByItem(Mod mod, Player player, Item item, ref NPC.HitModifiers modifiers) { }
		public virtual void ModifyHitByProjectile(Mod mod, Projectile projectile, ref NPC.HitModifiers modifiers) { }
		public virtual void HitEffect(Mod mod, NPC.HitInfo hit) { }
		public virtual void FindFrame(Mod mod, int frameHeight) { }
		public virtual void PostAI(Mod mod) { }
		public virtual void PostDraw(Mod mod, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) { }
		public virtual bool PreDraw(Mod mod, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) => true;

		/// <summary>Projectile damage worth this share of the boss's contact damage.</summary>
		protected int Dmg(float share) => CalDamage.Shot(NPC, NPC, share);
	}

	/// <summary>
	/// Runs the ported AIs on Tempered and Arch Tempered bosses only. Tempered fights as in Calamity's Revengeance Mode,
	/// Arch Tempered as in its Death Mode. Normal bosses never get an override, so they stay fully vanilla.
	/// </summary>
	public class CalamityGlobalNPC : GlobalNPC
	{
		public const float CatchUpDistance200Tiles = 3200f;
		public const float CatchUpDistance350Tiles = 5600f;
		public static int laserEye = -1, fireEye = -1, primeLaser = -1, primeCannon = -1, primeVice = -1, primeSaw = -1;

		public readonly float[] newAI = new float[4];
		public bool CurrentlyEnraged, CurrentlyIncreasingDefenseOrDR, unbreakableDR, ShouldCloseHPBar;
		/// <summary>Set when this boss's own timers must reach the clients too.</summary>
		public bool SyncLocal;
		public float DR;
		public VanillaAIOverride Override;

		/// <summary>The override, unless it is a Creeper whose Brain is gone (its code needs the Brain).</summary>
		private VanillaAIOverride Live => Override is CreeperAI && Brain == null ? null : Override;

		public override bool InstancePerEntity => true;

		/// <summary>One line per NPC type that gets a ported AI. Boss: the main boss it belongs to (itself, for the boss).</summary>
		private static readonly (int Type, int Boss, Func<VanillaAIOverride> New)[] Table =
		{
			(NPCID.KingSlime, NPCID.KingSlime, () => new KingSlimeAI()),
			(NPCID.EyeofCthulhu, NPCID.EyeofCthulhu, () => new EyeOfCthulhuAI()),
			(NPCID.EaterofWorldsHead, NPCID.EaterofWorldsHead, () => new EaterOfWorldsAI()),
			(NPCID.EaterofWorldsBody, NPCID.EaterofWorldsBody, () => new EaterOfWorldsAI()),
			(NPCID.EaterofWorldsTail, NPCID.EaterofWorldsTail, () => new EaterOfWorldsAI()),
			(NPCID.BrainofCthulhu, NPCID.BrainofCthulhu, () => new BrainOfCthulhuAI()),
			(NPCID.Creeper, NPCID.BrainofCthulhu, () => new CreeperAI()),
			(NPCID.QueenBee, NPCID.QueenBee, () => new QueenBeeAI()),
			(NPCID.SkeletronHead, NPCID.SkeletronHead, () => new SkeletronAI()),
			(NPCID.SkeletronHand, NPCID.SkeletronHead, () => new SkeletronAI.SkeletronHandAI()),
			(NPCID.Deerclops, NPCID.Deerclops, () => new DeerclopsAI()),
			(NPCID.WallofFlesh, NPCID.WallofFlesh, () => new WallOfFleshAI()),
			(NPCID.WallofFleshEye, NPCID.WallofFlesh, () => new WallOfFleshAI.EyeAI()),
			(NPCID.QueenSlimeBoss, NPCID.QueenSlimeBoss, () => new QueenSlimeAI()),
			(NPCID.QueenSlimeMinionBlue, NPCID.QueenSlimeBoss, () => new QueenSlimeAI.CrystalSlimeAI()),
			(NPCID.QueenSlimeMinionPink, NPCID.QueenSlimeBoss, () => new QueenSlimeAI.BouncySlimeAI()),
			(NPCID.TheDestroyer, NPCID.TheDestroyer, () => new DestroyerAI()),
			(NPCID.TheDestroyerBody, NPCID.TheDestroyer, () => new DestroyerAI()),
			(NPCID.TheDestroyerTail, NPCID.TheDestroyer, () => new DestroyerAI()),
			(NPCID.Probe, NPCID.TheDestroyer, () => new DestroyerAI.ProbeAI()),
			(NPCID.Retinazer, NPCID.Retinazer, () => new TwinsAI.RetinazerAI()),
			(NPCID.Spazmatism, NPCID.Spazmatism, () => new TwinsAI.SpazmatismAI()),
			(NPCID.SkeletronPrime, NPCID.SkeletronPrime, () => new SkeletronPrimeAI()),
			(NPCID.PrimeLaser, NPCID.SkeletronPrime, () => new SkeletronPrimeAI.PrimeLaserAI()),
			(NPCID.PrimeCannon, NPCID.SkeletronPrime, () => new SkeletronPrimeAI.PrimeCannonAI()),
			(NPCID.PrimeVice, NPCID.SkeletronPrime, () => new SkeletronPrimeAI.PrimeViceAI()),
			(NPCID.PrimeSaw, NPCID.SkeletronPrime, () => new SkeletronPrimeAI.PrimeSawAI()),
			(NPCID.Plantera, NPCID.Plantera, () => new PlanteraAI()),
			(NPCID.PlanterasHook, NPCID.Plantera, () => new PlanteraAI.HookAI()),
			(NPCID.PlanterasTentacle, NPCID.Plantera, () => new PlanteraAI.TentacleAI()),
			(NPCID.Golem, NPCID.Golem, () => new GolemAI()),
			(NPCID.GolemFistLeft, NPCID.Golem, () => new GolemAI.FistAI()),
			(NPCID.GolemFistRight, NPCID.Golem, () => new GolemAI.FistAI()),
			(NPCID.GolemHead, NPCID.Golem, () => new GolemAI.HeadAI()),
			(NPCID.GolemHeadFree, NPCID.Golem, () => new GolemAI.HeadFreeAI()),
			(NPCID.DukeFishron, NPCID.DukeFishron, () => new DukeFishronAI()),
			(NPCID.DetonatingBubble, NPCID.DukeFishron, () => new DukeFishronAI.DetonatingBubbleAI()),
			(NPCID.HallowBoss, NPCID.HallowBoss, () => new EmpressofLightAI()),
			(NPCID.CultistBoss, NPCID.CultistBoss, () => new CultistAI()),
			(NPCID.CultistBossClone, NPCID.CultistBoss, () => new CultistAI()),
			(NPCID.AncientLight, NPCID.CultistBoss, () => new CultistAI.AncientLightAI()),
			(NPCID.AncientDoom, NPCID.CultistBoss, () => new CultistAI.AncientDoomAI()),
			(NPCID.MoonLordCore, NPCID.MoonLordCore, () => new MoonLordAI()),
			(NPCID.MoonLordHand, NPCID.MoonLordCore, () => new MoonLordAI()),
			(NPCID.MoonLordHead, NPCID.MoonLordCore, () => new MoonLordAI()),
			(NPCID.MoonLordFreeEye, NPCID.MoonLordCore, () => new MoonLordAI()),
			(NPCID.MoonLordLeechBlob, NPCID.MoonLordCore, () => new MoonLordAI()),
		};

		/// <summary>NPC type to its line in the table, plus one (0 = no ported AI).</summary>
		private static readonly Dictionary<int, byte> Ids = MakeIds();

		private static Dictionary<int, byte> MakeIds()
		{
			var d = new Dictionary<int, byte>();
			for (int i = 0; i < Table.Length; i++)
				d[Table[i].Type] = (byte)(i + 1);
			return d;
		}

		public static bool Covers(int type) => Ids.ContainsKey(type);

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => Covers(npc.type) || npc.type == NPCID.ServantofCthulhu;

		private static byte IdFor(int type) => Ids.TryGetValue(type, out byte id) ? id : (byte)0;

		private static VanillaAIOverride Make(byte id) => id > 0 && id <= Table.Length ? Table[id - 1].New() : null;

		/// <summary>The variant an NPC fights as. A boss has its own; a helper (hook, slime, bubble) goes by the boss it serves.</summary>
		public static BossVariant VariantFor(NPC npc)
		{
			BossVariant v = LevelGlobalNPC.VariantOf(npc);
			if (v != BossVariant.Normal || !Ids.TryGetValue(npc.type, out byte id))
				return v;
			int boss = Table[id - 1].Boss;
			if (boss == npc.type || npc.boss)
				return v;
			foreach (NPC n in Main.ActiveNPCs)
				if (n.type == boss && LevelGlobalNPC.VariantOf(n) != BossVariant.Normal)
					return LevelGlobalNPC.VariantOf(n);
			return v;
		}

		/// <summary>Body changes Calamity makes, on every side, once an NPC is known to use a ported AI.</summary>
		private static void Setup(NPC npc)
		{
			switch (npc.type)
			{
				case NPCID.QueenBee:
					npc.defense = npc.defDefense = 14;
					break;
				case NPCID.WallofFleshEye:
					npc.netAlways = true;
					break;
				case NPCID.Golem:
					npc.noGravity = true;
					break;
				case NPCID.Probe:
					Vector2 c = npc.Center;
					npc.scale *= 1.2f;
					npc.width = (int)(npc.width * 1.2f);
					npc.height = (int)(npc.height * 1.2f);
					npc.Center = c;
					break;
			}
		}

		/// <summary>The NPC's override. On the server it is made here the first time, once the boss's variant is known.</summary>
		public static VanillaAIOverride Ensure(NPC npc)
		{
			if (npc == null || !npc.active || !npc.TryGetGlobalNPC(out CalamityGlobalNPC g))
				return null;
			if (g.Override != null || Main.netMode == NetmodeID.MultiplayerClient)
				return g.Override;
			if ((npc.type == NPCID.Creeper ? Brain == null : VariantFor(npc) == BossVariant.Normal)
				|| (npc.type == NPCID.DetonatingBubble && !IsDeath(npc)))
				return null;
			g.Override = Make(IdFor(npc.type));
			if (g.Override == null)
				return null;
			g.Override.NPC = npc;
			bool? was = CalamityWorld.Current;
			CalamityWorld.Current = IsDeath(npc);
			g.Override.SetDefaults(RPGMod);
			g.Override.OnSpawn(RPGMod);
			CalamityWorld.Current = was;
			if (npc.type == NPCID.Creeper)
			{
				// Calamity: a Creeper has 4.5% of the Brain's life. (There are up to 27 of them, in two rounds.)
				npc.lifeMax = Math.Max(1, (int)(Brain.NPC.lifeMax * 0.045f));
				npc.life = npc.lifeMax;
			}
			if (npc.type == NPCID.DetonatingBubble)
				npc.lifeMax = npc.life = Math.Max(1, (int)(300 * MobLevels.HealthFor(npc, LevelGlobalNPC.LevelOf(npc))));
			if (npc.type == NPCID.Deerclops)
				DeerclopsAI.hasTargetBeenInRange = false;
			Setup(npc);
			npc.netUpdate = true;
			return g.Override;
		}

		private static Mod RPGMod => ModContent.GetInstance<global::RPGLeveling.RPGLeveling>();

		/// <summary>The Brain's override while a Tempered or Arch Tempered Brain is alive, else null.</summary>
		public static BrainOfCthulhuAI Brain
		{
			get
			{
				int b = NPC.crimsonBoss;
				if (b < 0 || b >= Main.maxNPCs || !Main.npc[b].active || Main.npc[b].type != NPCID.BrainofCthulhu)
					return null;
				return Main.npc[b].TryGetGlobalNPC(out CalamityGlobalNPC g) ? g.Override as BrainOfCthulhuAI : null;
			}
		}

		public static bool IsDeath(NPC npc)
		{
			if (npc.type == NPCID.Creeper && Brain is { } b)
				npc = b.NPC;
			return VariantFor(npc) == BossVariant.Arch;
		}

		public override bool PreAI(NPC npc)
		{
			if (npc.type == NPCID.ServantofCthulhu)
				return true;
			DR = 0f;
			CurrentlyEnraged = CurrentlyIncreasingDefenseOrDR = unbreakableDR = false;
			VanillaAIOverride o = Ensure(npc);
			if (o == null)
				// A client that hasn't been told yet which AI a Tempered boss uses waits, instead of running the vanilla one.
				return Main.netMode != NetmodeID.MultiplayerClient || VariantFor(npc) == BossVariant.Normal;
			if (o is CreeperAI && Brain == null)
			{
				if (Main.netMode != NetmodeID.MultiplayerClient)
					ArchUtil.Remove(npc);
				return false;
			}
			o.NPC = npc;
			if (o.EnableMultiplayerSmoothingAheadOfAI)
				o.DisableMultiplayerSmoothing = false;
			CalamityWorld.Current = IsDeath(npc);
			bool run = o.AI(Mod);
			CalamityWorld.Current = null;
			if (o.DisableMultiplayerSmoothing)
				npc.netOffset = Vector2.Zero;
			return run;
		}

		public override void OnSpawn(NPC npc, IEntitySource source)
		{
			// Revengeance: the Eye's servants have 4 times the life.
			if (npc.type == NPCID.ServantofCthulhu && source is EntitySource_Parent { Entity: NPC { type: NPCID.EyeofCthulhu } eye }
				&& LevelGlobalNPC.VariantOf(eye) != BossVariant.Normal)
			{
				npc.lifeMax *= 4;
				npc.life = npc.lifeMax;
			}
		}

		public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter w)
		{
			w.Write(Override == null ? (byte)0 : IdFor(npc.type));
			if (Override == null)
				return;
			for (int i = 0; i < 4; i++)
				w.Write(newAI[i]);
			bitWriter.WriteBit(SyncLocal);
			if (SyncLocal)
				for (int i = 0; i < 4; i++)
					w.Write(npc.localAI[i]);
			Override.SendExtraAI(bitWriter, w);
		}

		public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader r)
		{
			byte id = r.ReadByte();
			if (id == 0)
			{
				Override = null;
				return;
			}
			for (int i = 0; i < 4; i++)
				newAI[i] = r.ReadSingle();
			if (bitReader.ReadBit())
				for (int i = 0; i < 4; i++)
					npc.localAI[i] = r.ReadSingle();
			if (Override == null)
			{
				Override = Make(id);
				Override.NPC = npc;
				if (Override is BrainOfCthulhuAI)
					NPC.crimsonBoss = npc.whoAmI;
				bool? was = CalamityWorld.Current;
				CalamityWorld.Current = IsDeath(npc);
				Override.SetDefaults(Mod);
				CalamityWorld.Current = was;
				Setup(npc);
			}
			Override.NPC = npc;
			Override.ReceiveExtraAI(bitReader, r);
		}

		public override bool? CanBeHitByProjectile(NPC npc, Projectile projectile) => Live?.CanBeHitByProjectile(Mod, projectile);

		public override void ModifyHitByItem(NPC npc, Player player, Item item, ref NPC.HitModifiers modifiers)
		{
			if (Live == null)
				return;
			// Calamity: the Eater and the Creepers take 25% less from a blade itself.
			if (Override is EaterOfWorldsAI or CreeperAI && item.CountsAsClass(DamageClass.Melee))
				modifiers.SourceDamage *= 0.75f;
			Override.ModifyHitByItem(Mod, player, item, ref modifiers);
		}

		public override void ModifyHitByProjectile(NPC npc, Projectile projectile, ref NPC.HitModifiers modifiers) =>
			Live?.ModifyHitByProjectile(Mod, projectile, ref modifiers);

		public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
		{
			if (Override == null)
				return;
			if (DR > 0f)
				modifiers.FinalDamage *= 1f - DR;
			// The Eater can't be cut down the moment it appears: its resistance fades over 10 s.
			if (Override is EaterOfWorldsAI && newAI[1] < EaterOfWorldsAI.DRIncreaseTime)
				modifiers.FinalDamage *= 1f - (float)Math.Sqrt(MathHelper.Lerp(0f, 0.99f, MathHelper.Clamp(1f - newAI[1] / EaterOfWorldsAI.DRIncreaseTime, 0f, 1f)));
		}

		/// <summary>Calamity: damage over time does a quarter to the Eater and the Creepers.</summary>
		public override void UpdateLifeRegen(NPC npc, ref int damage)
		{
			if (Override is not (EaterOfWorldsAI or CreeperAI) || npc.lifeRegen >= 0)
				return;
			npc.lifeRegen = Math.Min(-1, npc.lifeRegen / 4);
			if (IsDeath(npc) && (npc.type == NPCID.EaterofWorldsHead || (npc.type == NPCID.EaterofWorldsBody && npc.ai[2] % 2f == 0f)))
				npc.lifeRegen = 0;
		}

		public override void HitEffect(NPC npc, NPC.HitInfo hit)
		{
			if (Live == null)
				return;
			if (Main.netMode != NetmodeID.MultiplayerClient)
			{
				if (npc.type == NPCID.CultistBoss)
				{
					newAI[1] = 35f; // his shield flickers
					npc.netUpdate = true;
				}
				// A cut tentacle comes loose and chases on its own.
				else if (npc.type == NPCID.PlanterasTentacle && npc.life <= 0)
					NPC.NewNPC(npc.GetSource_FromAI(), (int)npc.Center.X, (int)npc.Bottom.Y, ModContent.NPCType<PlanterasFreeTentacle>());
			}
			Override.HitEffect(Mod, hit);
		}

		public override bool? CanFallThroughPlatforms(NPC npc) => Override is GolemAI.HeadFreeAI ? true : null;

		public override void PostAI(NPC npc)
		{
			if (Live == null)
				return;
			// Plantera's dash leaves a trail; the game itself keeps none for her.
			if (npc.type == NPCID.Plantera && !Main.dedServ)
			{
				for (int i = npc.oldPos.Length - 1; i > 0; i--)
					npc.oldPos[i] = npc.oldPos[i - 1];
				npc.oldPos[0] = npc.position;
			}
			CalamityWorld.Current = IsDeath(npc);
			Override.PostAI(Mod);
			CalamityWorld.Current = null;
		}

		public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (npc.IsABestiaryIconDummy || Live == null)
				return;
			CalamityWorld.Current = IsDeath(npc);
			Override.PostDraw(Mod, spriteBatch, screenPos, drawColor);
			CalamityWorld.Current = null;
		}

		public override void FindFrame(NPC npc, int frameHeight)
		{
			if (!npc.IsABestiaryIconDummy)
				Live?.FindFrame(Mod, frameHeight);
		}

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (npc.IsABestiaryIconDummy || Live == null)
				return true;
			CalamityWorld.Current = IsDeath(npc);
			bool draw = Override.PreDraw(Mod, spriteBatch, screenPos, drawColor);
			CalamityWorld.Current = null;
			return draw;
		}

		public override void Load()
		{
			// The game's own boss bars use these to work out how much of the boss is left.
			On_NPC.GetEaterOfWorldsSegmentsCount += orig => VariantAlive(NPCID.EaterofWorldsHead) ? EaterOfWorldsAI.GetEaterOfWorldsSegmentsCountRevDeath() : orig();
			On_NPC.GetBrainOfCthuluCreepersCount += orig => Brain != null ? BrainOfCthulhuAI.GetBrainOfCthuluCreepersCountRevDeath() : orig();
		}

		private static bool VariantAlive(int type)
		{
			foreach (NPC n in Main.ActiveNPCs)
				if (n.type == type && LevelGlobalNPC.VariantOf(n) != BossVariant.Normal)
					return true;
			return false;
		}
	}

	/// <summary>Which of Calamity's two difficulties the ported code should act as.</summary>
	public static class CalamityWorld
	{
		/// <summary>Set while a boss's own code runs. Otherwise the bosses alive decide.</summary>
		public static bool? Current;
		/// <summary>The ported code only ever runs in Revengeance or Death.</summary>
		public static bool revenge => true;
		private static ulong tick = ulong.MaxValue;
		private static bool cached;

		public static bool death
		{
			get
			{
				if (Current.HasValue)
					return Current.Value;
				if (tick != Main.GameUpdateCount)
				{
					tick = Main.GameUpdateCount;
					cached = false;
					foreach (NPC n in Main.ActiveNPCs)
						if (CalamityGlobalNPC.Covers(n.type) && LevelGlobalNPC.VariantOf(n) == BossVariant.Arch)
						{
							cached = true;
							break;
						}
				}
				return cached;
			}
		}
	}

	public static class BossRushEvent
	{
		public static bool BossRushActive => BossRushSystem.Active;

		/// <summary>Damar (24 Dec): Arch Tempered bosses never enrage outside their biome, in the rush or not.</summary>
		public static bool Calm(NPC npc) => BossRushSystem.Active || CalamityGlobalNPC.VariantFor(npc) == BossVariant.Arch;
	}

	/// <summary>Calamity's fixed damage numbers, turned into shares of the boss's own damage so levels and difficulty count.</summary>
	public static class CalDamage
	{
		private static float Rel(NPC boss, NPC from) => boss == from ? 1f : ArchUtil.Scale(boss) / Math.Max(0.01f, ArchUtil.Scale(from));

		/// <summary>Projectile damage for a shot fired by <paramref name="from"/>, worth a share of the boss's contact damage.</summary>
		public static int Shot(NPC boss, NPC from, float share) => Math.Max(1, (int)(ArchUtil.ProjDamage(boss, share) * Rel(boss, from)));

		/// <summary>Damage for a shot another shot splits into: only the first one gets the boss's scaling by itself.</summary>
		public static int Child(Projectile from, int damage) => Math.Max(1, (int)(damage * from.Calamity().Scale));

		/// <summary>Contact damage for a boss's helper, worth a share of the boss's own.</summary>
		public static int Contact(NPC boss, NPC helper, float share) => Math.Max(1, (int)(boss.defDamage * share * Rel(boss, helper)));
	}

	public enum NPCTargetType { Anyone, PreferSame, ForceSwitch }

	public struct CalamityTargetingParameters
	{
		public bool faceTarget = true;
		public float maxSearchRange = 9600f;
		public NPCTargetType targetType = NPCTargetType.Anyone;
		public float aggroRatio = 1f;
		public bool finishThemOff = false;
		public HashSet<int> excludedPlayers = null;

		public CalamityTargetingParameters() { }

		public static CalamityTargetingParameters Defaults => new();
		public static CalamityTargetingParameters BossDefaults => new();
	}

	public static class CalamityUtils
	{
		public static T AIOverride<T>(this NPC npc) where T : VanillaAIOverride => CalamityGlobalNPC.Ensure(npc) as T;

		public static bool TryGetAIOverride<T>(this NPC npc, out T ai) where T : VanillaAIOverride => (ai = npc.AIOverride<T>()) != null;

		/// <summary>The extra timers of a boss. Any other NPC (a townsperson, an empty slot) gets a blank set, so asking is always safe.</summary>
		public static CalamityGlobalNPC Calamity(this NPC npc) => npc.TryGetGlobalNPC(out CalamityGlobalNPC g) ? g : new CalamityGlobalNPC();

		public static CalamityGlobalProjectile Calamity(this Projectile p) => p.TryGetGlobalProjectile(out CalamityGlobalProjectile g) ? g : new CalamityGlobalProjectile();

		public static bool IsCreeper(NPC n) => n.active && n.type == NPCID.Creeper && n.AIOverride<CreeperAI>() != null;

		public static void SyncExtraAI(this NPC npc) => npc.netUpdate = true;

		public static void ForceNetUpdate(this NPC npc, bool _ = true)
		{
			npc.netUpdate = true;
			npc.netSpam = 0;
		}

		public static Vector2 SafeDirectionTo(this Entity e, Vector2 to, Vector2? fallback = null) => (to - e.Center).SafeNormalize(fallback ?? Vector2.Zero);

		public static float AngleBetween(this Vector2 a, Vector2 b) =>
			MathF.Acos(MathHelper.Clamp(Vector2.Dot(a.SafeNormalize(Vector2.Zero), b.SafeNormalize(Vector2.Zero)), -1f, 1f));

		public static Vector2 ClampMagnitude(this Vector2 v, float min, float max) => v.SafeNormalize(Vector2.UnitY) * MathHelper.Clamp(v.Length(), min, max);

		public static bool IsTileSolid(this Tile t) => t.HasUnactuatedTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType];

		public static T ModNPC<T>(this NPC npc) where T : ModNPC => npc.ModNPC as T;

		public static void HideFromBestiary(this ModNPC n) =>
			NPCID.Sets.NPCBestiaryDrawOffset.Add(n.Type, new NPCID.Sets.NPCBestiaryDrawModifiers { Hide = true });

		/// <summary>Picks a target: the nearest player, weighed by aggro and, if asked, by how hurt they are.</summary>
		public static void CalamityTargeting(this NPC npc, CalamityTargetingParameters o)
		{
			float range = o.maxSearchRange <= 0f ? 9600f : o.maxSearchRange;
			int best = -1;
			float bestScore = float.MaxValue;
			for (int pass = 0; pass < 2 && best < 0; pass++)
				foreach (Player p in Main.ActivePlayers)
				{
					if (p.dead || p.ghost)
						continue;
					float d = Math.Abs(p.Center.X - npc.Center.X) + Math.Abs(p.Center.Y - npc.Center.Y);
					if (d > range)
						continue;
					// First pass: skip the players it was told to leave out. If that leaves nobody, anyone will do.
					if (pass == 0 && (o.excludedPlayers?.Contains(p.whoAmI) == true || (o.targetType == NPCTargetType.ForceSwitch && p.whoAmI == npc.target)))
						continue;
					float score = d - p.aggro * o.aggroRatio;
					if (o.finishThemOff)
						score -= 4000f * (1f - p.statLife / (float)Math.Max(1, p.statLifeMax2));
					if (score < bestScore)
					{
						bestScore = score;
						best = p.whoAmI;
					}
				}
			if (best < 0)
			{
				npc.TargetClosest(false);
				return;
			}
			if (npc.target != best)
				npc.netUpdate = true;
			npc.target = best;
			Player t = Main.player[best];
			npc.targetRect = t.Hitbox;
			npc.direction = t.Center.X < npc.Center.X ? -1 : 1;
			npc.directionY = t.Center.Y < npc.Center.Y ? -1 : 1;
		}

		/// <summary>Sends the boss's local timers to the clients along with its next update.</summary>
		public static void SyncVanillaLocalAI(this NPC npc)
		{
			npc.Calamity().SyncLocal = true;
			npc.netUpdate = true;
		}

		public static bool WithinBounds(this int i, int cap) => i >= 0 && i < cap;

		public static bool CircularHitboxCollision(Vector2 center, float radius, Rectangle box) =>
			Vector2.Distance(center, Vector2.Clamp(center, box.TopLeft(), box.BottomRight())) <= radius;

		public static void SmoothMovement(NPC npc, float gate, Vector2 to, float baseVelocity, float acceleration, bool simpleFly)
		{
			float dist = to.Length();
			Vector2 dir = to.SafeNormalize(Vector2.Zero);
			Vector2 max = to / 24f;
			if (max.Length() > baseVelocity * 3f)
				max = dir * baseVelocity * 3f;
			Vector2 want = Vector2.Lerp(dir * Math.Min(dist, baseVelocity), max, Utils.GetLerpValue(gate, 2400f, dist, true));
			if (simpleFly)
				npc.SimpleFlyMovement(want, acceleration);
			else
				npc.velocity = want;
		}

		public static void DrawAfterimagesCentered(Projectile p, int mode, Color light, int step = 1, Texture2D texture = null)
		{
			texture ??= TextureAssets.Projectile[p.type].Value;
			Rectangle frame = texture.Frame(1, Math.Max(1, Main.projFrames[p.type]), 0, p.frame);
			Color c = p.GetAlpha(light);
			SpriteEffects fx = p.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
			for (int i = p.oldPos.Length - 1; i >= 0; i -= step)
				if (p.oldPos[i] != Vector2.Zero)
					Main.EntitySpriteDraw(texture, p.oldPos[i] + p.Size / 2f - Main.screenPosition + Vector2.UnitY * p.gfxOffY, frame,
						c * ((p.oldPos.Length - i) / (float)(p.oldPos.Length + 1)), p.rotation, frame.Size() / 2f, p.scale, fx);
			Main.EntitySpriteDraw(texture, p.Center - Main.screenPosition + Vector2.UnitY * p.gfxOffY, frame, c, p.rotation, frame.Size() / 2f, p.scale, fx);
		}

		public static Vector2 RotateDirectionTowards(this Vector2 v, float angle, float max) => v.ToRotation().AngleTowards(angle, max).ToRotationVector2();

		public static void WritePackedWorldPosition(this BinaryWriter w, Vector2 at) => w.WriteVector2(at);

		public static Vector2 ReadPackedWorldPosition(this BinaryReader r) => r.ReadVector2();

		public static float SineInEasing(float x, int _) => 1f - MathF.Cos(x * MathHelper.PiOver2);
		public static float SineOutEasing(float x, int _) => MathF.Sin(x * MathHelper.PiOver2);
		public static float SineInOutEasing(float x, int _) => -(MathF.Cos(x * MathHelper.Pi) - 1f) / 2f;
		public static float ExpInEasing(float x, int _) => x <= 0f ? 0f : MathF.Pow(2f, 10f * x - 10f);
		public static float CircInEasing(float x, int _) => 1f - MathF.Sqrt(Math.Max(0f, 1f - x * x));
		public static float CircOutEasing(float x, int _) => MathF.Sqrt(Math.Max(0f, 1f - (x - 1f) * (x - 1f)));

		/// <summary>How far a line runs from a point before it meets a solid block (or its full length).</summary>
		public static float PreciseDistanceToTileCollisionHit(Vector2 start, float rotation, float length, float step = 1)
		{
			Vector2 unit = rotation.ToRotationVector2();
			for (float i = step; i < length; i += step)
			{
				Vector2 at = start + unit * i;
				Point t = at.ToTileCoordinates();
				if (WorldGen.InWorld(t.X, t.Y) && Main.tile[t.X, t.Y].IsTileSolid() && Collision.SolidCollision(at, 1, 1))
					return i;
			}
			return length;
		}
	}

	/// <summary>Bees are a quarter bigger with half as much life again while a Tempered or Arch Tempered Queen Bee is alive, as in Calamity.</summary>
	public class QueensBees : GlobalNPC
	{
		private bool looked;

		public override bool InstancePerEntity => true;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type is NPCID.Bee or NPCID.BeeSmall;

		public override bool PreAI(NPC npc)
		{
			if (looked)
				return true;
			looked = true;
			foreach (NPC n in Main.ActiveNPCs)
			{
				if (n.type != NPCID.QueenBee || LevelGlobalNPC.VariantOf(n) == BossVariant.Normal)
					continue;
				Vector2 c = npc.Center;
				npc.scale *= 1.25f;
				npc.width = (int)(npc.width * 1.25f);
				npc.height = (int)(npc.height * 1.25f);
				npc.Center = c;
				if (Main.netMode != NetmodeID.MultiplayerClient)
				{
					npc.lifeMax = (int)(npc.lifeMax * 1.5f);
					npc.life = (int)(npc.life * 1.5f);
					npc.netUpdate = true;
				}
				break;
			}
			return true;
		}
	}

	/// <summary>Forgets the Twins' and Prime's places once they are gone, and keeps the warnings moving.</summary>
	public class CalamityPortSystem : ModSystem
	{
		public override void PreUpdateNPCs()
		{
			static void Check(ref int slot, int type)
			{
				if (slot >= 0 && (!Main.npc[slot].active || Main.npc[slot].type != type))
					slot = -1;
			}
			Check(ref CalamityGlobalNPC.laserEye, NPCID.Retinazer);
			Check(ref CalamityGlobalNPC.fireEye, NPCID.Spazmatism);
			Check(ref CalamityGlobalNPC.primeLaser, NPCID.PrimeLaser);
			Check(ref CalamityGlobalNPC.primeCannon, NPCID.PrimeCannon);
			Check(ref CalamityGlobalNPC.primeVice, NPCID.PrimeVice);
			Check(ref CalamityGlobalNPC.primeSaw, NPCID.PrimeSaw);
		}

		public override void Load() => On_Main.DrawDust += DrawEffects;

		private static void DrawEffects(On_Main.orig_DrawDust orig, Main self)
		{
			orig(self);
			GeneralParticleHandler.DrawAll();
		}

		public override void PostUpdateDusts() => GeneralParticleHandler.Update();

		public override void OnWorldUnload()
		{
			CalamityGlobalNPC.laserEye = CalamityGlobalNPC.fireEye = CalamityGlobalNPC.primeLaser = -1;
			CalamityGlobalNPC.primeCannon = CalamityGlobalNPC.primeVice = CalamityGlobalNPC.primeSaw = -1;
			GeneralParticleHandler.Clear();
		}
	}

	public class BezierCurve
	{
		private readonly Vector2[] pts;
		public BezierCurve(params Vector2[] controls) => pts = controls;

		public Vector2 Evaluate(float t)
		{
			t = MathHelper.Clamp(t, 0f, 1f);
			Vector2[] p = (Vector2[])pts.Clone();
			for (int n = p.Length - 1; n > 0; n--)
				for (int k = 0; k < n; k++)
					p[k] = Vector2.Lerp(p[k], p[k + 1], t);
			return p[0];
		}

		public List<Vector2> GetPoints(int total)
		{
			var list = new List<Vector2>(total + 1);
			for (int i = 0; i <= total; i++)
				list.Add(Evaluate(i / (float)total));
			return list;
		}
	}

	/// <summary>One joint of a hanging rope (the Brain's tendrils).</summary>
	public class VerletSimulatedSegment
	{
		public Vector2 position, oldPosition;
		public bool locked;

		public VerletSimulatedSegment(Vector2 at) => position = oldPosition = at;

		public static void SimpleSimulation(List<VerletSimulatedSegment> s, float gap, int loops, float gravity)
		{
			foreach (var a in s)
				if (!a.locked)
				{
					Vector2 before = a.position;
					a.position += a.position - a.oldPosition + Vector2.UnitY * gravity;
					a.oldPosition = before;
				}
			for (int k = 0; k < loops; k++)
				for (int j = 0; j < s.Count - 1; j++)
				{
					Vector2 mid = (s[j].position + s[j + 1].position) / 2f;
					Vector2 dir = (s[j].position - s[j + 1].position).SafeNormalize(Vector2.UnitY) * gap / 2f;
					if (!s[j].locked)
						s[j].position = mid + dir;
					if (!s[j + 1].locked)
						s[j + 1].position = mid - dir;
				}
		}
	}

	// ───────────────────────────── Effects, drawn with our own images (BossArt) and the game's dust ─────────────────────────────

	public class Particle
	{
		public int Time, Lifetime;
		/// <summary>Whether it has to be updated every tick until its time is up.</summary>
		public virtual bool Lasts => false;
		public virtual bool Tick() => true;
		public virtual void Spawn() { }
		/// <summary>Drawn over the bosses every frame while it lasts.</summary>
		public virtual void Draw() { }
		public virtual void CustomDraw(SpriteBatch spriteBatch) { }

		protected static void Ring(Vector2 at, Vector2 vel, Color c, float speed, int count, Vector2 squash, float rot)
		{
			for (int i = 0; i < count; i++)
				ArchUtil.Dust(at, DustID.RainbowMk2, vel + ((MathHelper.TwoPi * i / count).ToRotationVector2() * speed * squash).RotatedBy(rot), 1.1f, c);
		}
	}

	public static class GeneralParticleHandler
	{
		private static readonly List<Particle> live = new();

		public static void SpawnParticle(Particle p)
		{
			if (Main.dedServ)
				return;
			p.Spawn();
			if (p.Lasts)
				live.Add(p);
		}

		public static void Update() => live.RemoveAll(p => p.Time++ >= p.Lifetime || !p.Tick());

		public static void Clear() => live.Clear();

		public static void DrawAll()
		{
			if (live.Count == 0 || Main.gameMenu)
				return;
			Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			foreach (Particle p in live)
				p.Draw();
			Main.spriteBatch.End();
		}
	}

	public class PointParticle(Vector2 at, Vector2 vel, bool _, int life, float scale, Color c) : Particle
	{
		public override void Spawn() => ArchUtil.Dust(at, DustID.RainbowMk2, vel * 0.5f, scale, c);
	}

	public class BloodParticle(Vector2 at, Vector2 vel, int life, float scale, Color c) : Particle
	{
		public override void Spawn() => ArchUtil.Dust(at, c.G > 120 ? DustID.Ichor : DustID.Blood, vel, scale * 1.4f, default, false);
	}

	public class BloodParticle2(Vector2 at, Vector2 vel, int life, float scale, Color c) : Particle
	{
		public override void Spawn()
		{
			for (int i = 0; i < 6; i++)
				ArchUtil.Dust(at, DustID.Blood, vel.RotatedByRandom(0.3f) * Main.rand.NextFloat(0.4f, 1f), 1.6f);
		}
	}

	public class PulseRing(Vector2 at, Vector2 vel, Color c, float from, float to, int life) : Particle
	{
		public override void Spawn() => Ring(at, vel, c, 5f * to, 30, Vector2.One, 0f);
	}

	public class DirectionalPulseRing(Vector2 at, Vector2 vel, Color c, Vector2 squash, float rot, float from, float to, int life) : Particle
	{
		public override void Spawn() => Ring(at, vel, c, 3f * to, 16, squash, rot);
	}

	public class BossRoar(Vector2 at, Color c, float rot, float from, float to, int life) : Particle
	{
		public override void Spawn() => Ring(at, Vector2.Zero, new Color(200, 30, 40), 14f, 40, Vector2.One, rot);
	}

	public class GenericSparkle(Vector2 at, Vector2 vel, Color c, Color bloom, float scale, int life, bool needed = false) : Particle
	{
		public override bool Lasts => true;

		public override void Spawn()
		{
			Lifetime = life;
			for (int i = 0; i < 8; i++)
				ArchUtil.Dust(at, DustID.RainbowMk2, (i % 4 * MathHelper.PiOver2).ToRotationVector2() * (1f + i / 2f), scale * 0.6f, c);
		}

		public override void Draw() => BossArt.Glint(at + vel * Time, c, bloom, scale * 0.6f, Time * 0.03f, Time / (float)Lifetime);
	}

	public class MediumMistParticle(Vector2 at, Vector2 vel, Color from, Color to, float scale, float opacity, float spin = 0f) : Particle
	{
		private readonly int variant = Main.rand.Next(3);
		private readonly float rot = Main.rand.NextFloat(MathHelper.TwoPi);

		public override bool Lasts => true;
		public override void Spawn() => Lifetime = 40;

		public override void Draw()
		{
			float t = Time / (float)Lifetime;
			Vector2 pos = at + vel * 12f * (1f - MathF.Pow(1f - t, 2f));
			Color c = Lighting.GetColor(pos.ToTileCoordinates(), Color.Lerp(from, to, MathF.Min(1f, t * 2f)));
			BossArt.Draw(BossArt.SmokePuffs, pos - Main.screenPosition, c * (opacity / 255f * 0.6f * (1f - t)), rot + spin * Time, scale * MathHelper.Lerp(0.65f, 1.1f, t), 3, variant);
		}
	}

	public class HealingPlus(Vector2 at, float scale, Vector2 vel, Color c, Color bloom, int life) : Particle
	{
		public override void Spawn() => ArchUtil.Dust(at, DustID.Torch, vel - Vector2.UnitY, scale * 1.6f);
	}

	public class FlameExplosion(Vector2 at, Vector2 vel, Color c, Vector2 squash, float rot, float from, float to, int life, float opacity) : Particle
	{
		public override void Spawn()
		{
			for (int i = 0; i < 6; i++)
				ArchUtil.Dust(at + Main.rand.NextVector2Circular(160f, 160f), DustID.InfernoFork, Main.rand.NextVector2Circular(3f, 3f), 1.6f);
			for (int i = 0; i < 8; i++)
				ArchUtil.Dust(at + Main.rand.NextVector2CircularEdge(200f, 200f), DustID.Torch, Vector2.Zero, 1.6f);
		}
	}

	/// <summary>A cross of light that turns and fades (Golem's eye before his laser spread).</summary>
	public class SparkleParticle : Particle
	{
		private readonly Vector2 at;
		private readonly Color c, bloom;
		private readonly float scale, spin;

		public SparkleParticle(Vector2 at, Vector2 vel, Color c, Color bloom, float scale, int life, float spin = 0f, float bloomScale = 1f, bool needed = false)
		{
			this.at = at;
			this.c = c;
			this.bloom = bloom;
			this.scale = scale;
			this.spin = spin;
			Lifetime = life;
		}

		public override bool Lasts => true;

		public override bool Tick()
		{
			if (Time % 4 == 0)
				ArchUtil.Dust(at + Main.rand.NextVector2Circular(20f, 20f) * scale, DustID.RainbowMk2, Vector2.Zero, 0.8f, c);
			return true;
		}

		public override void Draw() => BossArt.Glint(at, c, bloom, scale * 0.6f, spin * Time, Time / (float)Lifetime);
	}

	/// <summary>The Brain's telekinetic blast: a swirl that flies out along the way to its target.</summary>
	public class PsychicPulse(Vector2 at, Vector2 reach, float scale, int life) : Particle
	{
		public override bool Lasts => true;
		public override void Spawn() => Lifetime = life;

		public override void Draw()
		{
			float t = Time / (float)Lifetime;
			Vector2 pos = at + reach * (1f - MathF.Pow(1f - t, 3f)) - Main.screenPosition;
			BossArt.Draw(BossArt.PsychicOrb, pos, Color.White with { A = 0 } * MathF.Sin(t * MathHelper.Pi), Time * 0.2f, scale);
		}
	}

	/// <summary>
	/// The warning before a Destroyer segment fires: a faint copy of the very laser it is loading slides out toward its target,
	/// growing and brightening until the shot. The laser's shape tells the three kinds apart even when the sky tints everything.
	/// </summary>
	public class DestroyerReticleTelegraph : Particle
	{
		private readonly NPC npc;
		private readonly Color c;
		private bool clear = true;

		public DestroyerReticleTelegraph(NPC npc, Color c, float from, float to, int life)
		{
			this.npc = npc;
			this.c = c;
			Lifetime = life;
		}

		public override bool Lasts => true;

		public override bool Tick()
		{
			// It stops if the segment is gone, buried, or has let go of its Probe.
			if (!npc.active || npc.type != NPCID.TheDestroyerBody || npc.ai[2] == 1f || Collision.SolidCollision(npc.Center, 1, 1))
				return false;
			// A segment without a clear shot doesn't fire, so it doesn't point either.
			if (Time % 8 == 0 && npc.HasValidTarget)
			{
				Player p = Main.player[npc.target];
				clear = Collision.CanHit(npc.position, npc.width, npc.height, p.position, p.width, p.height);
			}
			return true;
		}

		public override void Draw()
		{
			float t = MathHelper.Clamp(Time / (float)Lifetime, 0f, 1f);
			if (!npc.HasValidTarget || !clear)
				return;
			BossArt.Draw(BossArt.SoftGlow, npc.Center - Main.screenPosition, BossArt.Bright(c) with { A = 0 } * (0.55f * t), 0f, 0.2f + 0.16f * t);
			Vector2 to = npc.DirectionTo(Main.player[npc.target].Center);
			var art = c == Color.Green ? BossArt.LaserCursed : c == Color.Cyan ? BossArt.LaserElectric : BossArt.LaserRed;
			BossArt.Laser(npc.Center + to * MathHelper.Lerp(38f, 74f, t), to.ToRotation(), art, 0.6f + 0.4f * t, 0.2f + 0.6f * t);
		}
	}

	/// <summary>The last moment before a Destroyer segment fires: a star of light and an arrow along the shot's path.</summary>
	public class DestroyerSparkTelegraph : Particle
	{
		private readonly NPC npc;
		private readonly Color c;
		private readonly float spin;

		public DestroyerSparkTelegraph(NPC npc, Color c, Color bloom, float scale, int life, float spin)
		{
			this.npc = npc;
			this.c = c;
			this.spin = spin;
			Lifetime = life;
		}

		public override bool Lasts => true;

		public override bool Tick() => npc.active && npc.ai[2] != 1f;

		public override void Draw()
		{
			float t = MathHelper.Clamp(Time / (float)Lifetime, 0f, 1f);
			if (npc.HasValidTarget && Collision.CanHit(npc.position, npc.width, npc.height, Main.player[npc.target].position, Main.player[npc.target].width, Main.player[npc.target].height))
				BossArt.PointAtTarget(npc, c, t, 80f, 110f);
			BossArt.Glint(npc.Center, BossArt.Bright(c), Color.White, 0.4f, spin * Time, t);
		}
	}

	/// <summary>
	/// Golem's sweeping beams, shown the way the Empress of Light shows her lances: every beam gets its own line where it will fly.
	/// The lines appear along the arc in firing order, and each one goes out as its beam fires.
	/// </summary>
	public class SweepTelegraph(NPC npc, Vector2 offset, Func<float, float> angle) : Particle
	{
		/// <summary>The first beam fires 60 ticks in, then one every 2 ticks. Each line shows for the last 24 ticks (0.4 s) before its beam.</summary>
		private const int Beams = 30, Gap = 2, FirstShot = 60, Warning = 24;

		public override bool Lasts => true;
		public override void Spawn() => Lifetime = FirstShot + Beams * Gap;
		public override bool Tick() => npc.active && (npc.ai[0] is 2f or 3f);
		public override void Draw() => DrawSweep(npc.Center + offset, angle, Time);

		/// <summary>angle: the direction of the beam fired this many ticks into the sweep. time: ticks since the attack began.</summary>
		public static void DrawSweep(Vector2 at, Func<float, float> angle, float time)
		{
			const float From = 40f, Length = 1100f;
			for (int i = 0; i < Beams; i++)
			{
				float age = time - (FirstShot - Warning) - i * Gap;
				if (age < 0f || age >= Warning)
					continue;
				float a = angle(i * Gap);
				BossArt.DrawStretched(BossArt.AimLine, at + a.ToRotationVector2() * (From + Length / 2f) - Main.screenPosition,
					Color.Gold with { A = 0 } * (0.45f * MathF.Min(1f, age / 5f)), a, new Vector2(Length / 256f, 0.6f));
			}
		}
	}

	/// <summary>The Brain's streaks when it teleports: a faint copy of it racing along a curve.</summary>
	public class BrainOfCthulhuAfterImage : Particle
	{
		private readonly BezierCurve path;
		private readonly float rot;
		private readonly Vector2 scale;
		private readonly Rectangle frame;
		private readonly ulong born = Main.GameUpdateCount;

		public BrainOfCthulhuAfterImage(BezierCurve path, float rot, Vector2 scale, int life, Rectangle frame)
		{
			this.path = path;
			this.rot = rot;
			this.scale = scale;
			this.frame = frame;
			Lifetime = Math.Max(1, life);
		}

		public override void CustomDraw(SpriteBatch spriteBatch)
		{
			Time = (int)(Main.GameUpdateCount - born);
			float t = MathHelper.Clamp(Time / (float)Lifetime, 0f, 1f);
			Vector2 at = path.Evaluate(CalamityUtils.SineInOutEasing(t, 1)) + new Vector2(0, 16);
			spriteBatch.Draw(TextureAssets.Npc[NPCID.BrainofCthulhu].Value, at - Main.screenPosition, frame,
				Lighting.GetColor(at.ToTileCoordinates()) * (0.35f * (1f - t)), rot, frame.Size() / 2f, scale, SpriteEffects.None, 0f);
		}
	}
}
