// Ported from the Calamity Mod, credit to Azafure, LLC: https://github.com/CalamityTeam/CalamityModPublic
// Changed for this mod: runs only on Tempered and Arch Tempered bosses, damage follows the boss's level, and only the game's own
// sounds and debuffs, and our own or the game's pictures, are used. See CREDITS.md.
using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Bosses.CalamityPort
{
    public class DestroyerCursedLaser : ModProjectile
    {
        public override string Texture => BossArt.Path + "LaserCursed";

        public override void SetDefaults()
        {
            Projectile.width = 4;
            Projectile.height = 4;
            Projectile.hostile = true;
            Projectile.ignoreWater = true;
            Projectile.alpha = 255;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 600;
            Projectile.scale = 1.8f;
            Projectile.extraUpdates = 2;
        }

        public override void AI()
        {
            Projectile.rotation = (float)Math.Atan2(Projectile.velocity.Y, Projectile.velocity.X) + MathHelper.PiOver2;

            Lighting.AddLight(Projectile.Center, 0f, (255 - Projectile.alpha) * 0.75f / 255f, 0f);

            if (Projectile.alpha > 0)
                Projectile.alpha -= 125;
            if (Projectile.alpha < 0)
                Projectile.alpha = 0;

            if (Projectile.localAI[1] == 0f)
            {
                SoundEngine.PlaySound(SoundID.Item33, Projectile.Center);
                Projectile.localAI[1] = 1f;
            }

            if (Projectile.velocity.Length() < CalamityGlobalProjectile.AcceleratingBossLaserVelocityCap)
                Projectile.velocity *= 1.0025f;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            BossArt.Laser(Projectile, BossArt.LaserCursed, 1.15f);
            return false;
        }

        public override Color? GetAlpha(Color lightColor)
        {
            if (Projectile.alpha < 200)
                return new Color(255 - Projectile.alpha, 255 - Projectile.alpha, 255 - Projectile.alpha, 0);

            return Color.Transparent;
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info)
        {
            if (info.Damage <= 0)
                return;

            target.AddBuff(BuffID.CursedInferno, 120);
        }
    }
}
