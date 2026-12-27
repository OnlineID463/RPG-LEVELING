// Ported from the Calamity Mod, credit to Azafure, LLC: https://github.com/CalamityTeam/CalamityModPublic
// Changed for this mod: runs only on Tempered and Arch Tempered bosses, damage follows the boss's level, and only the game's own
// sounds and debuffs, and our own or the game's pictures, are used. See CREDITS.md.
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Bosses.CalamityPort
{
    public class GolemInfernoBlast : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.CultistBossFireBall;
        public override bool PreDraw(ref Color lightColor)
        {
            // It grows and brightens during the half second before it can hurt; the bright edge is where the burning stops.
            float t = Utils.GetLerpValue(Lifetime, Lifetime - 30, Projectile.timeLeft, true);
            float fade = MathHelper.Lerp(0.35f, 1f, t) * Utils.GetLerpValue(0, 20, Projectile.timeLeft, true);
            Vector2 at = Projectile.Center - Main.screenPosition;
            BossArt.Draw(BossArt.SoftGlow, at, Color.OrangeRed with { A = 0 } * 0.35f * fade, 0f, Radius * 2.2f / 256f);
            BossArt.Draw(BossArt.InfernoCircle, at, Color.White * 0.9f * fade, Main.GlobalTimeWrappedHourly * 0.4f, Radius / BossArt.InfernoRadius * MathHelper.Lerp(0.85f, 1f, t));
            return false;
        }

        private const int Lifetime = 900;
        private const float Radius = 200f;
        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 170; // Doesn't matter because circular hitbox
            Projectile.hostile = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = Lifetime;
        }

        public override void AI()
        {
            // Visual effects
            for (int i = 0; i < 4; i++)
            {
                Vector2 spawn = Projectile.Center + Main.rand.NextVector2Circular(Radius, Radius);
                HealingPlus test = new HealingPlus(spawn, 1f, Vector2.Zero, Color.Orange, Color.OrangeRed, 2);
                GeneralParticleHandler.SpawnParticle(test);
            }

            if (Projectile.timeLeft % 3 == 0)
            {
                FlameExplosion blast = new(Projectile.Center, Vector2.Zero, Color.Orange, Vector2.One, Main.rand.NextFloat(MathHelper.TwoPi), 0.1f, 0.25f, 15, 0.7f);
                GeneralParticleHandler.SpawnParticle(blast);
            }

            for (int i = 0; i < 3; i++)
            {
                float randomMult = Main.rand.NextFloat(0.35f, 0.9f);
                Vector2 dustSpawn = Projectile.Center + Main.rand.NextVector2CircularEdge(Radius, Radius) * randomMult;
                Vector2 dustVel = Utils.DirectionTo(Projectile.Center, dustSpawn) * Utils.Remap(randomMult, 0.35f, 0.9f, 6f, 1f);
                Dust fire = Dust.NewDustPerfect(dustSpawn, DustID.InfernoFork, dustVel, Scale: 1.25f);
                fire.noGravity = true;
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => CalamityUtils.CircularHitboxCollision(Projectile.Center, Radius, targetHitbox);
        public override bool CanHitPlayer(Player target) => Projectile.timeLeft < Lifetime - 30;
        public override void OnHitPlayer(Player target, Player.HurtInfo info) => target.AddBuff(BuffID.OnFire, 360);
    }
}
