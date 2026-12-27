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
		public readonly float[] newAI = new float[4];
		public float DR;
		public VanillaAIOverride Override;

		/// <summary>The override, unless it is a Creeper whose Brain is gone (its code needs the Brain).</summary>
		private VanillaAIOverride Live => Override is CreeperAI && Brain == null ? null : Override;

		public override bool InstancePerEntity => true;

		public static bool Covers(int type) => type is NPCID.KingSlime or NPCID.EyeofCthulhu or NPCID.EaterofWorldsHead
			or NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail or NPCID.BrainofCthulhu or NPCID.Creeper;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => Covers(npc.type) || npc.type == NPCID.ServantofCthulhu;

		private static byte IdFor(int type) => type switch
		{
			NPCID.KingSlime => 1,
			NPCID.EyeofCthulhu => 2,
			NPCID.EaterofWorldsHead or NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail => 3,
			NPCID.BrainofCthulhu => 4,
			NPCID.Creeper => 5,
			_ => 0,
		};

		private static VanillaAIOverride Make(byte id) => id switch
		{
			1 => new KingSlimeAI(),
			2 => new EyeOfCthulhuAI(),
			3 => new EaterOfWorldsAI(),
			4 => new BrainOfCthulhuAI(),
			5 => new CreeperAI(),
			_ => null,
		};

		/// <summary>The NPC's override. On the server it is made here the first time, once the boss's variant is known.</summary>
		public static VanillaAIOverride Ensure(NPC npc)
		{
			if (npc == null || !npc.active || !npc.TryGetGlobalNPC(out CalamityGlobalNPC g))
				return null;
			if (g.Override != null || Main.netMode == NetmodeID.MultiplayerClient)
				return g.Override;
			if (npc.type == NPCID.Creeper ? Brain == null : LevelGlobalNPC.VariantOf(npc) == BossVariant.Normal)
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

		private static bool IsDeath(NPC npc)
		{
			if (npc.type == NPCID.Creeper && Brain is { } b)
				npc = b.NPC;
			return LevelGlobalNPC.VariantOf(npc) == BossVariant.Arch;
		}

		public override bool PreAI(NPC npc)
		{
			if (npc.type == NPCID.ServantofCthulhu)
				return true;
			DR = 0f;
			VanillaAIOverride o = Ensure(npc);
			if (o == null)
				// A client that hasn't been told yet which AI a Tempered boss uses waits, instead of running the vanilla one.
				return Main.netMode != NetmodeID.MultiplayerClient || LevelGlobalNPC.VariantOf(npc) == BossVariant.Normal;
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

		public override void HitEffect(NPC npc, NPC.HitInfo hit) => Live?.HitEffect(Mod, hit);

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
	}

	/// <summary>Calamity's fixed damage numbers, turned into shares of the boss's own damage so levels and difficulty count.</summary>
	public static class CalDamage
	{
		private static float Rel(NPC boss, NPC from) => boss == from ? 1f : ArchUtil.Scale(boss) / Math.Max(0.01f, ArchUtil.Scale(from));

		/// <summary>Projectile damage for a shot fired by <paramref name="from"/>, worth a share of the boss's contact damage.</summary>
		public static int Shot(NPC boss, NPC from, float share) => Math.Max(1, (int)(ArchUtil.ProjDamage(boss, share) * Rel(boss, from)));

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

		public static CalamityGlobalNPC Calamity(this NPC npc) => npc.GetGlobalNPC<CalamityGlobalNPC>();

		public static CalamityGlobalProjectile Calamity(this Projectile p) => p.GetGlobalProjectile<CalamityGlobalProjectile>();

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

	/// <summary>Shots already in the air when the Brain splits up don't count as picking an illusion, nor do their own shots.</summary>
	public class CalamityGlobalProjectile : GlobalProjectile
	{
		public bool IgnoreBoCIllusions;
		public override bool InstancePerEntity => true;

		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			if (source is EntitySource_Parent { Entity: Projectile from } && from.TryGetGlobalProjectile(out CalamityGlobalProjectile g))
				IgnoreBoCIllusions = g.IgnoreBoCIllusions;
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

	// ───────────────────────────── Effects, drawn with the game's own dust ─────────────────────────────

	public class Particle
	{
		public int Time, Lifetime;
		public virtual void Spawn() { }
		public virtual void CustomDraw(SpriteBatch spriteBatch) { }

		protected static void Ring(Vector2 at, Vector2 vel, Color c, float speed, int count, Vector2 squash, float rot)
		{
			for (int i = 0; i < count; i++)
				ArchUtil.Dust(at, DustID.RainbowMk2, vel + ((MathHelper.TwoPi * i / count).ToRotationVector2() * speed * squash).RotatedBy(rot), 1.1f, c);
		}
	}

	public static class GeneralParticleHandler
	{
		public static void SpawnParticle(Particle p)
		{
			if (!Main.dedServ)
				p.Spawn();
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
		public override void Spawn()
		{
			for (int i = 0; i < 12; i++)
				ArchUtil.Dust(at, DustID.RainbowMk2, (i % 4 * MathHelper.PiOver2).ToRotationVector2() * (1f + i / 2f), scale * 0.7f, c);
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
