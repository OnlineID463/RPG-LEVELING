// Ported from the Calamity Mod, credit to Azafure, LLC: https://github.com/CalamityTeam/CalamityModPublic
// Changed for this mod: runs only on Tempered and Arch Tempered bosses, damage follows the boss's level, and only the game's own
// sounds and debuffs, and our own or the game's pictures, are used. See CREDITS.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Bosses.CalamityPort;

public class BloodBomb : ModNPC
{

    public override string Texture => BossArt.Path + "BloodBomb";

    public override void SetStaticDefaults()
    {
        NPCID.Sets.ProjectileNPC[Type] = true;
        this.HideFromBestiary();
    }

    public override void SetDefaults()
    {
        NPC.width = 30;
        NPC.height = 30;
        NPC.noGravity = true;
        NPC.damage = 10;
        NPC.defense = 5;
        NPC.lifeMax = 60;
        NPC.lavaImmune = true;
        NPC.aiStyle = -1;
        AIType = -1;
        NPC.value = 0;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCHit1 with { Pitch = 0.5f };
        NPC.knockBackResist = 0f;
        NPC.chaseable = false;
        NPC.noTileCollide = true;
        NPC.ShowNameOnHover = false;
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (source is EntitySource_Parent { Entity: NPC n })
            NPC.ai[1] = n.whoAmI;
        else
            NPC.ai[1] = -1;

        Vector2 goal = Main.player[CalamityGlobalNPC.Brain?.NPC.target ?? 0].Center - NPC.Center;

        float vyi = 6;
        float vyisq = 36;
        float g = 0.2f;

        float vyf = -MathF.Sqrt(vyisq + 2 * g * goal.Y);
        float t = Math.Abs((vyf - vyi) / g);

        float vxi = goal.X / t;

        NPC.velocity = new Vector2(float.IsNaN(vxi) ? (goal.X > 0 ? 10 : -10) : vxi, -vyi);

        for (int i = 0; i < 3; i++)
        {
            BloodParticle p = new(NPC.Center, NPC.velocity.RotatedBy(Main.rand.NextFloat(-MathHelper.Pi / 6f, MathHelper.Pi / 6f)) * Main.rand.NextFloat(2f, 3f), 32, 1f, Color.Red);
            GeneralParticleHandler.SpawnParticle(p);
        }
        BloodParticle2 p2 = new(NPC.Center, NPC.velocity * 2.5f, 16, 0.5f, Color.Red);
        GeneralParticleHandler.SpawnParticle(p2);
    }

    public override void AI()
    {
        if (NPC.ai[0] > 1200)
            NPC.active = false;

        if (CalamityGlobalNPC.Brain is { } brain)
            NPC.damage = CalDamage.Contact(brain.NPC, NPC, 0.3f);
        NPC.velocity.Y += 0.2f;

        NPC.rotation += Math.Sign(NPC.velocity.X) * (NPC.velocity.Length()) * 0.01f;

        if (NPC.ai[0] % 3 == 0)
        {
            float deathRatio = 1 - (NPC.life / NPC.lifeMax);
            float time = Main.GlobalTimeWrappedHourly * (10f + (10f * deathRatio));
            float lerp = MathF.Sin(time) / 2f + 0.5f;
            Color color = Color.Lerp(Color.Red, Color.Yellow, lerp);

            BloodParticle p = new(NPC.Center + Main.rand.NextVector2Circular(NPC.width, NPC.height), (-NPC.velocity).RotatedBy(Main.rand.NextFloat(-MathHelper.Pi / 6f, MathHelper.Pi / 6f)) * Main.rand.NextFloat(0.25f, 0.75f), Main.rand.Next(10, 17), Main.rand.NextFloat(0.5f, 1f), color);
            GeneralParticleHandler.SpawnParticle(p);
        }

        NPC.ai[0]++;
    }

    public override void ModifyHitByItem(Player player, Item item, ref NPC.HitModifiers modifiers)
    {
        if (item.CountsAsClass(DamageClass.Melee))
        {
            modifiers.FinalDamage *= 1.5f;
            return;
        }

        float dist = player.DistanceSQ(NPC.Center);
        dist = MathHelper.Clamp(dist - 10000, 0, 160000);
        if (dist > 160000)
            modifiers.FinalDamage *= 0;
        else
            modifiers.FinalDamage *= MathHelper.Lerp(1f, 0f, dist / 160000f);
    }

    public override void ModifyHitByProjectile(Projectile projectile, ref NPC.HitModifiers modifiers)
    {
        if (projectile.owner == -1)
        {
            modifiers.FinalDamage *= 0;
            return;
        }

        float dist = Main.player[projectile.owner].DistanceSQ(NPC.Center);
        dist = MathHelper.Clamp(dist - 10000, 0, 160000);
        if (dist > 160000f)
            modifiers.FinalDamage *= 0;
        else
            modifiers.FinalDamage *= MathHelper.Lerp(1f, 0f, dist / 160000f);
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        // Broken close up, it flies back into the Brain.
        if (NPC.life <= 0 && Main.netMode != NetmodeID.MultiplayerClient && CalamityGlobalNPC.Brain is { } brain)
            Projectile.NewProjectile(NPC.GetSource_FromThis(), NPC.Center, NPC.DirectionTo(brain.NPC.Center) * 16f, ModContent.ProjectileType<BloodBombRTS>(), 40, 1f, -1, brain.NPC.whoAmI);
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        float deathRatio = 1 - (NPC.life / NPC.lifeMax);
        float time = Main.GlobalTimeWrappedHourly * (10f + (10f * deathRatio));
        float lerp = MathF.Sin(time) / 2f + 0.5f;

        Texture2D tex = TextureAssets.Npc[Type].Value;
        Vector2 drawPos = NPC.Center - Main.screenPosition + Main.rand.NextVector2CircularEdge((2 * deathRatio), (2 * deathRatio));
        float scale = 1f + (MathF.Sin(time) * 0.15f);
        spriteBatch.Draw(tex, drawPos, null, Color.White, NPC.rotation, tex.Size() * 0.5f, scale, 0, 0);
        spriteBatch.Draw(tex, drawPos, null, (Color.Yellow * lerp) with { A = 0 }, NPC.rotation, tex.Size() * 0.5f, scale, 0, 0);
        return false;
    }
}

public class BloodBombRTS : ModProjectile
{
    public override string Texture => BossArt.Path + "BloodBomb";
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 8;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = 30;
        Projectile.height = 30;
        Projectile.penetrate = 1;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.damage = 10;
        Projectile.friendly = true;
        Projectile.hostile = false;
        Projectile.tileCollide = false;
        Projectile.timeLeft = 360;
    }

    public override void AI()
    {
        NPC npc = Main.npc[(int)Projectile.ai[0]];
        if(npc.active && !npc.dontTakeDamage)
            Projectile.velocity = Projectile.DirectionTo(npc.Center) * 16f;
    }

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        modifiers.SetCrit();
        // Calamity: 80 damage, about 1.6% of the Brain's life there.
        if (target.type == NPCID.BrainofCthulhu)
            modifiers.ModifyHitInfo += (ref NPC.HitInfo info) => info.Damage = Math.Clamp((int)(target.lifeMax * 0.016f), 1, Math.Max(1, target.life - 1));
    }

    public override void OnKill(int timeLeft)
    {
        SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode, Projectile.Center);

        GeneralParticleHandler.SpawnParticle(new PulseRing(Projectile.Center, Vector2.Zero, Color.OrangeRed, 0f, 1f, 24));
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D tex = TextureAssets.Projectile[Type].Value;


        for (int i = 0; i < (true ? Projectile.oldPos.Length : 1); ++i)
        {
            float time = (Main.GlobalTimeWrappedHourly * 30) - (i / 2f);
            float lerp = MathF.Sin(time) / 2f + 0.5f;
            Color color = Color.White;
            float afterimageRot = Projectile.oldRot[i];
            Vector2 drawPos = Projectile.oldPos[i] + (Projectile.Size / 2f) - Main.screenPosition + new Vector2(0f, Projectile.gfxOffY);
            if (i != 0)
                color *= 0.75f;

            // DO NOT REMOVE THESE "UNNECESSARY" FLOAT CASTS. THIS WILL BREAK THE AFTERIMAGES.
            float interpolant = ((float)(Projectile.oldPos.Length - i) / (float)Projectile.oldPos.Length);
            Main.spriteBatch.Draw(tex, drawPos, null, color * (1 - lerp), afterimageRot, tex.Size() * 0.5f, (Projectile.scale + MathF.Sin(time) / 2f + 0.5f) * interpolant, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(tex, drawPos, null, (Color.Yellow * lerp) with { A = 0 }, afterimageRot, tex.Size() * 0.5f, (Projectile.scale + MathF.Sin(time) / 2f + 0.5f) * interpolant, SpriteEffects.None, 0f);

        }
        return false;
    }
}
