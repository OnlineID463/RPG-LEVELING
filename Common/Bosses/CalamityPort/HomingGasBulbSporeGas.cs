// Ported from the Calamity Mod, credit to Azafure, LLC: https://github.com/CalamityTeam/CalamityModPublic
// Changed for this mod: runs only on Tempered and Arch Tempered bosses, damage follows the boss's level, and only the game's own
// sounds and debuffs, and our own or the game's pictures, are used. See CREDITS.md.
using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

using System.IO;
using Microsoft.Xna.Framework.Graphics;
namespace RPGLeveling.Common.Bosses.CalamityPort
{
    public class HomingGasBulbSporeGas : ModProjectile
    {
        public override string Texture => BossArt.Path + "SporeClouds";
        public override void SetStaticDefaults()
        {
            Main.projFrames[Type] = 3;
            ProjectileID.Sets.TrailCacheLength[Type] = 2;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults()
        {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.hostile = true;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(Projectile.localAI[0]);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            Projectile.localAI[0] = reader.ReadSingle();
        }

        public override void AI()
        {
            Projectile.ai[1] += 1f;
            if (Projectile.ai[1] > (Main.getGoodWorld ? 600f : 900f))
            {
                Projectile.localAI[0] += 10f;
            }

            if (Projectile.localAI[0] > 255f)
            {
                Projectile.Kill();
                Projectile.localAI[0] = 255f;
            }

            float lightValues = (255 - Projectile.alpha) * 0.6f / 255f;
            Lighting.AddLight(Projectile.Center, lightValues, 0f, lightValues);

            Projectile.rotation += Projectile.velocity.X * 0.02f;
            Projectile.rotation += Projectile.direction * 0.002f;

            if (Projectile.velocity.Length() > (Main.getGoodWorld ? 2f : 0.5f))
                Projectile.velocity *= 0.985f;

            if (Projectile.timeLeft <= 40)
            {
                Projectile.Opacity = Utils.GetLerpValue(0, 40, Projectile.timeLeft);
            }
        }

        public override bool CanHitPlayer(Player target) => Projectile.Opacity > 0.8f;

        public override Color? GetAlpha(Color lightColor)
        {
            return new Color(255, 190, 235, 200) * Projectile.Opacity;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Projectile.frame = Math.Clamp((int)Projectile.ai[0], 0, 2);
            CalamityUtils.DrawAfterimagesCentered(Projectile, ProjectileID.Sets.TrailingMode[Type], lightColor * Projectile.Opacity);
            return false;
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info)
        {
            if (info.Damage <= 0)
                return;

            if (Projectile.ai[1] <= (Main.getGoodWorld ? 600f : 900f) && Projectile.ai[1] > 120f)
                target.AddBuff(BuffID.Poisoned, 240);
        }
    }
}
