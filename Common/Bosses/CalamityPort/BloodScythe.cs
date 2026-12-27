// Ported from the Calamity Mod, credit to Azafure, LLC: https://github.com/CalamityTeam/CalamityModPublic
// Changed for this mod: runs only on Tempered and Arch Tempered bosses, damage follows the boss's level, and only the game's own
// sounds and debuffs, and our own or the game's pictures, are used. See CREDITS.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Bosses.CalamityPort;

public class BloodScythe : ModProjectile
{
    public override string Texture => BossArt.Path + "BloodScythe";

    private Vector2 InitialVelocity = Vector2.Zero;
    private Vector2 AcceleratingVelocity = Vector2.Zero;
    private static float RotationSpeed => MathHelper.Pi / 8f;
    private static float Acceleration => 0.175f;
    private static int Lifetime => 240;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 16;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = 30;
        Projectile.height = 30;
        Projectile.penetrate = -1;
        Projectile.Opacity = 1f;
        Projectile.tileCollide = false;
        Projectile.timeLeft = Lifetime;
        Projectile.damage = 10;
        Projectile.scale = 1f;
        Projectile.hostile = true;
    }

    public override void OnSpawn(IEntitySource source)
    {
        InitialVelocity = Projectile.velocity;
        Projectile.rotation = Projectile.velocity.ToRotation();
        for (int i = 0; i < 3; i++)
        {
            BloodParticle p = new(Projectile.Center, Projectile.velocity.RotatedBy(Main.rand.NextFloat(-MathHelper.Pi / 6f, MathHelper.Pi / 6f)) * Main.rand.NextFloat(0.5f, 1f), 32, 1f, Color.Red);
            GeneralParticleHandler.SpawnParticle(p);
        }
        BloodParticle2 p2 = new(Projectile.Center, Projectile.velocity * 0.75f, 16, 0.5f, Color.Red);
        GeneralParticleHandler.SpawnParticle(p2);
    }

    public override void AI()
    {
        int UpTime = Lifetime - Projectile.timeLeft;
        InitialVelocity *= 0.925f;
        if (UpTime > 15)
        {
            AcceleratingVelocity += Projectile.velocity.SafeNormalize(InitialVelocity.SafeNormalize(Vector2.UnitX)) * Acceleration;
            if (Main.rand.NextBool(1 + Projectile.timeLeft / 32))
            {
                BloodParticle p = new(Projectile.Center + Main.rand.NextVector2CircularEdge(32, 32), (-Projectile.velocity).RotatedBy(Main.rand.NextFloat(-MathHelper.Pi / 6f, MathHelper.Pi / 6f)) * Main.rand.NextFloat(0.25f, 0.75f), Main.rand.Next(10, 17), 1f, Color.Red);
                GeneralParticleHandler.SpawnParticle(p);
            }
        }
        Projectile.velocity = InitialVelocity + AcceleratingVelocity;
        Projectile.rotation += RotationSpeed;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.WritePackedVector2(InitialVelocity);
        writer.WritePackedVector2(AcceleratingVelocity);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        InitialVelocity = reader.ReadPackedVector2();
        AcceleratingVelocity = reader.ReadPackedVector2();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D tex = TextureAssets.Projectile[Type].Value;
        Vector2 drawPos = Projectile.Center - Main.screenPosition;
        Color drawColor = (ChildSafety.Disabled ? Color.Red : Main.DiscoColor) with { A = 0 };

        for (int i = 0; i < (true ? Projectile.oldPos.Length : 1); ++i)
        {
            float afterimageRot = Projectile.oldRot[i];
            drawPos = Projectile.oldPos[i] + (Projectile.Size / 2f) - Main.screenPosition + new Vector2(0f, Projectile.gfxOffY);
            if (i != 0)
                drawColor *= 0.9f;

            // DO NOT REMOVE THESE "UNNECESSARY" FLOAT CASTS. THIS WILL BREAK THE AFTERIMAGES.
            float interpolant = ((float)(Projectile.oldPos.Length - i) / (float)Projectile.oldPos.Length);
            if (i > 0)
                Main.EntitySpriteDraw(tex, drawPos, null, drawColor * 0.5f, afterimageRot, tex.Size() * 0.5f, Projectile.scale * interpolant * 0.85f, SpriteEffects.None);
        }
        Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition + new Vector2(0f, Projectile.gfxOffY), null, Color.White, Projectile.rotation, tex.Size() * 0.5f, Projectile.scale * 0.85f, SpriteEffects.None);

        return false;
    }
}
