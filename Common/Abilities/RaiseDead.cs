using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Players;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>Raise Dead (Damar, 27 Dec): every 10 kills, the last enemy you killed rises as a small ghost and fights for
	/// you for 10 seconds. It grows with everything that raises minion damage.</summary>
	public class RaiseDeadPlayer : ModPlayer
	{
		public const int KillsNeeded = 10;
		public int Kills { get; private set; }

		private bool Has() => Player.GetModPlayer<AbilityPlayer>().Has(AbilityId.RaiseDead);

		/// <summary>The ghost's damage before minion bonuses: the dead enemy's own contact damage, kept in a range for your level.</summary>
		public static int BaseDamage(int npcNetId, int level)
		{
			int own = ContentSamples.NpcsByNetId.TryGetValue(npcNetId, out NPC sample) ? sample.damage : 0;
			int low = 8 + level * 2 / 5, high = 12 + level;
			return Math.Clamp(own, low, high);
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Player.whoAmI != Main.myPlayer || target.life > 0 || target.friendly || target.immortal || target.lifeMax <= 5 || target.SpawnedFromStatue)
				return;
			if (!Has())
			{
				Kills = 0;
				return;
			}
			if (Kills < KillsNeeded)
				Kills++;
			// A boss can't be raised, so the ghost waits for the next normal enemy.
			if (Kills < KillsNeeded || NPCs.LevelGlobalNPC.IsBossLike(target) || NPCID.Sets.ShouldBeCountedAsBoss[target.type] || (target.realLife >= 0 && Main.npc[target.realLife].boss))
				return;
			Kills = 0;
			int ghost = ModContent.ProjectileType<RaisedGhost>();
			foreach (Projectile old in Main.ActiveProjectiles)
				if (old.owner == Player.whoAmI && old.type == ghost)
					old.Kill();
			int damage = BaseDamage(target.netID, Player.GetModPlayer<LevelPlayer>().EffectiveLevel);
			Projectile p = Projectile.NewProjectileDirect(Player.GetSource_FromThis("RaiseDead"), target.Center, new Vector2(0f, -3f), ghost,
				(int)Player.GetTotalDamage(DamageClass.Summon).ApplyTo(damage), 2f, Player.whoAmI);
			p.originalDamage = damage; // the game scales this by your minion damage every tick
			p.netUpdate = true;
		}

		public override void UpdateDead() => Kills = 0;
	}

	/// <summary>The raised enemy: a slightly small player ghost that flies at enemies. Takes no minion slot.</summary>
	public class RaisedGhost : ModProjectile
	{
		public const int LifeTicks = 600, HitWait = 30;
		public const float Range = 50 * 16f, Speed = 14f, Scale = 0.8f;

		public override string Texture => "Terraria/Images/Ghost";

		public override void SetStaticDefaults()
		{
			Main.projFrames[Type] = 4;
			ProjectileID.Sets.MinionTargettingFeature[Type] = true;
		}

		public override void SetDefaults()
		{
			Projectile.width = 24;
			Projectile.height = 32;
			Projectile.friendly = true;
			Projectile.minion = true;
			Projectile.minionSlots = 0f;
			Projectile.DamageType = DamageClass.Summon;
			Projectile.penetrate = -1;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.timeLeft = LifeTicks;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = HitWait;
		}

		public override bool MinionContactDamage() => true;
		public override bool? CanCutTiles() => false;

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];
			if (!owner.active || owner.dead)
			{
				Projectile.Kill();
				return;
			}
			if (Projectile.DistanceSQ(owner.Center) > 2000f * 2000f)
				Projectile.Center = owner.Center;

			NPC target = FindTarget(owner);
			Vector2 goal = target?.Center ?? owner.Center + new Vector2(-40f * owner.direction, -40f);
			Vector2 to = goal - Projectile.Center;
			if (target != null || to.Length() > 24f)
			{
				float speed = target != null ? Speed : Math.Min(Speed, to.Length() / 12f);
				Projectile.velocity = Vector2.Lerp(Projectile.velocity, to.SafeNormalize(Vector2.Zero) * speed, 0.12f);
			}
			else
				Projectile.velocity *= 0.9f;

			if (Math.Abs(Projectile.velocity.X) > 0.3f)
				Projectile.spriteDirection = Math.Sign(Projectile.velocity.X);
			if (++Projectile.frameCounter >= 8)
			{
				Projectile.frameCounter = 0;
				Projectile.frame = (Projectile.frame + 1) % 4;
			}
		}

		private NPC FindTarget(Player owner)
		{
			NPC marked = Projectile.OwnerMinionAttackTargetNPC;
			if (marked != null && marked.CanBeChasedBy(this) && marked.DistanceSQ(owner.Center) < Range * Range)
				return marked;
			NPC best = null;
			float nearest = float.MaxValue;
			foreach (NPC n in Main.ActiveNPCs)
			{
				float distance = n.DistanceSQ(Projectile.Center);
				if (distance < nearest && n.CanBeChasedBy(this) && n.DistanceSQ(owner.Center) < Range * Range)
				{
					nearest = distance;
					best = n;
				}
			}
			return best;
		}

		public override void OnKill(int timeLeft)
		{
			for (int i = 0; i < 12 && !Main.dedServ; i++)
				Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.SpectreStaff).noGravity = true;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D texture = TextureAssets.Projectile[Type].Value;
			Rectangle frame = texture.Frame(1, 4, 0, Projectile.frame);
			float fade = MathHelper.Clamp(Projectile.timeLeft / 60f, 0f, 1f); // fades out over its last second
			Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, frame, new Color(200, 235, 255, 180) * (0.8f * fade), 0f,
				frame.Size() / 2f, Scale, Projectile.spriteDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
			return false;
		}
	}
}
