// Ported from the Calamity Mod, credit to Azafure, LLC: https://github.com/CalamityTeam/CalamityModPublic
// Changed for this mod: runs only on Tempered and Arch Tempered bosses, damage follows the boss's level, and only the game's own
// sounds, pictures and debuffs are used. See CREDITS.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Bosses.CalamityPort;

public class TelekineticBlast : ModProjectile
{
    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.RubyBolt;
    public override bool PreDraw(ref Color lightColor) => false;

    public override void SetDefaults()
    {
        Projectile.width = 1;
        Projectile.height = 1;
        Projectile.penetrate = -1;
        Projectile.Opacity = 1f;
        Projectile.tileCollide = false;
        Projectile.timeLeft = 10;
        Projectile.damage = 0;
        Projectile.scale = 1;
        Projectile.hostile = true;
        Projectile.netImportant = true;
    }

    Player target => Main.player[(int)Projectile.ai[0]];
    float debuffMultiplier => Main.npc[NPCSource].type == NPCID.BrainofCthulhu ? 2f : 1f;
    int delay { get => (int)Projectile.ai[1]; set => Projectile.ai[1] = value; }
    int NPCSource => (int)Projectile.ai[2];

    public override void OnSpawn(IEntitySource source)
    {
        Projectile.netUpdate = true;
    }

    public override void AI()
    {
        BrainOfCthulhuAI brain = CalamityGlobalNPC.Brain;
        if (brain == null || brain.AttackFlag || brain.AIState == BrainOfCthulhuAI.BrainAIState.DeathAnimation)
        {
            Projectile.active = false;
            return;
        }
        
        if (--delay > 0)
            return;

        if (Main.npc[NPCSource].ModNPC is FalseBrain illusion)
        {
            illusion.BeenHit = true;
            Main.npc[NPCSource].netUpdate = true;
        }

        for (int i = 0; i < 6; i++)
        {
            Vector2 dir = target.Center - Projectile.Center;
            int lifeTime = 24;
            dir /= lifeTime / 2f * 5f;
            dir *= i;
            DirectionalPulseRing pulse = new(Projectile.Center, dir, i % 2 == 0 ? Color.Red : Color.Orange, new Vector2(0.5f, 1), dir.ToRotation(), 0f, i / 5f, lifeTime + 8);
            GeneralParticleHandler.SpawnParticle(pulse);
        }

        SoundEngine.PlaySound(BrainOfCthulhuAI.Laugh, Projectile.Center);
        target.AddBuff(BuffID.Darkness, (int)Math.Round(900 * debuffMultiplier));
        target.AddBuff(BuffID.Bleeding, (int)Math.Round(900 * debuffMultiplier));
        target.AddBuff(BuffID.Confused, (int)Math.Round(60 * debuffMultiplier));
        target.AddBuff(BuffID.OnFire, (int)Math.Round(300 * debuffMultiplier));

        // Calamity deals a flat 100, about 1.5 times the Brain's touch. Here it follows the Brain's level, but it can't be dodged,
        // so it never takes more than 60% of a player's life.
        if (target.whoAmI == Main.myPlayer && !Main.dedServ)
        {
            NPC boss = brain.NPC;
            int dmg = Math.Min((int)(boss.defDamage * 1.55f * Arch.ArchUtil.Scale(boss)), (int)(target.statLifeMax2 * 0.6f));
            target.Hurt(PlayerDeathReason.ByNPC(boss.whoAmI), dmg, boss.Center.X > target.Center.X ? -1 : 1, cooldownCounter: 0, dodgeable: false, scalingArmorPenetration: 1f);
        }

        Projectile.active = false;
    }
}
