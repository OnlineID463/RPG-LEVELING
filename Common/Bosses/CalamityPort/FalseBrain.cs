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
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Bosses.CalamityPort;

[AutoloadBossHead]
public class FalseBrain : ModNPC
{
    public override string Texture => "Terraria/Images/NPC_" + NPCID.BrainofCthulhu;
    public override string BossHeadTexture => "Terraria/Images/NPC_Head_Boss_23";

    public override void SetStaticDefaults()
    {
        this.HideFromBestiary();
        Main.npcFrameCount[Type] = 8;
    }

    public override void SetDefaults()
    {
        NPC.width = 160;
        NPC.height = 110;
        NPC.damage = 0;
        NPC.lifeMax = 1;
        NPC.knockBackResist = 0f;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.immortal = true;
        NPC.dontTakeDamage = true;
        NPC.chaseable = false;
        NPC.npcSlots = 0f;
        NPC.netAlways = true;
        NPC.ShowNameOnHover = false;

        NPC.localAI[0] = Main.rand.Next(Main.getGoodWorld ? 7 : 6);

        NPC.localAI[1] = 1 + Main.rand.NextFloat(-0.25f, 0.25f);
    }
    private float Angle => NPC.ai[0];
    private ref float Time => ref NPC.ai[1];
    int AttackTime { get => (int)NPC.ai[2]; set => NPC.ai[2] = value; }
    internal bool BeenHit = false;
    int SpawnTime = 60;

    internal static float TimeDivisor => 360f;
    internal float DrawPriority => (float)Math.Cos(-Time * MathHelper.TwoPi / TimeDivisor);

    public override void AI()
    {
        if (CalamityGlobalNPC.Brain == null)
        {
            NPC.active = false;
            return;
        }

        NPC brain = Main.npc[NPC.crimsonBoss];
        NPC.GivenName = brain.GivenOrTypeName;

        if (brain.AIOverride<BrainOfCthulhuAI>().AttackFlag)
            BeenHit = true;

        if (BeenHit)
        {
            NPC.dontTakeDamage = true;

            if (AttackTime++ >= 60)
                NPC.active = false;
        }
        else
        {
            float lerp = CalamityUtils.SineInOutEasing(MathHelper.Clamp(SpawnTime / -30f, 0f, 1f), 1);
            float baseDist = 240;
            float circleDist = 480;
            if (SpawnTime != -30)
            {
                baseDist = MathHelper.Lerp(480, 240, lerp);
                circleDist = MathHelper.Lerp(240, 480, lerp);
            }
            NPC.Center = brain.AIOverride<BrainOfCthulhuAI>().AttackPosition + Vector2.UnitX.RotatedBy(Angle) * (baseDist + (circleDist * ((float)Math.Sin(-Time * MathHelper.TwoPi / TimeDivisor) / 2f + 0.5f)));
            NPC.Center += Vector2.UnitX.RotatedBy(Angle + MathHelper.PiOver2) * (90 * (float)Math.Cos(Time * MathHelper.TwoPi / TimeDivisor));
        }

        if (SpawnTime > 0)
            SpawnTime--;
        else if (SpawnTime >= -30)
        {
            Time += --SpawnTime / -30f;
            if(SpawnTime <= -30)
                NPC.dontTakeDamage = false;
        }
        else
            Time++;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(BeenHit);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        BeenHit = reader.ReadBoolean();
    }

    public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone)
    {
        if (!BeenHit)
        {
            if (Main.netMode == NetmodeID.SinglePlayer)
                Projectile.NewProjectile(NPC.GetSource_FromThis(), NPC.Center, Vector2.Zero, ModContent.ProjectileType<TelekineticBlast>(), 50, 0.5f, -1, player.whoAmI, 8, NPC.whoAmI);
            else
                SendHit(NPC.whoAmI);
            NPC.dontTakeDamage = true;
        }
    }

    public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone)
    {
        if (!BeenHit && !projectile.Calamity().IgnoreBoCIllusions && projectile.owner != -1)
        {
            if(Main.netMode == NetmodeID.SinglePlayer)
                Projectile.NewProjectile(NPC.GetSource_FromThis(), NPC.Center, Vector2.Zero, ModContent.ProjectileType<TelekineticBlast>(), 50, 0.5f, -1, projectile.owner, 8, NPC.whoAmI);
            else
                SendHit(NPC.whoAmI);
            NPC.dontTakeDamage = true;
        }
    }

    public override bool CheckActive() => false;

    /// <summary>Server: a player hit this illusion.</summary>
    public static void ReceiveHit(int index, int player)
    {
        if (Main.netMode != NetmodeID.Server || index < 0 || index >= Main.maxNPCs || !Main.npc[index].active || Main.npc[index].ModNPC is not FalseBrain { BeenHit: false })
            return;
        NPC n = Main.npc[index];
        Projectile.NewProjectile(n.GetSource_FromThis(), n.Center, Vector2.Zero, ModContent.ProjectileType<TelekineticBlast>(), 50, 0.5f, -1, player, 8, n.whoAmI);
        n.dontTakeDamage = true;
    }

    private static void SendHit(int index)
    {
        ModPacket p = ModContent.GetInstance<global::RPGLeveling.RPGLeveling>().GetPacket();
        p.Write((byte)global::RPGLeveling.RPGLeveling.MessageType.BrainIllusionHit);
        p.Write((short)index);
        p.Send();
    }

    public override void FindFrame(int frameHeight)
    {
        NPC.frameCounter += 0.2f * NPC.localAI[1];
        if ((int)NPC.frameCounter > 3)
            NPC.frameCounter = 0;
    }

    internal void DrawSelf(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Texture2D tex;
        Rectangle frame;

        Vector2 scaleDistort = new Vector2((float)Math.Cos(Main.GlobalTimeWrappedHourly * MathHelper.TwoPi * 2) / 2f, (float)Math.Sin(Main.GlobalTimeWrappedHourly * MathHelper.TwoPi * 2) / 2f);
        Vector2 scaleAddition = Vector2.Zero;
        float endLerp = AttackTime / 60f;
        float startLerp = SpawnTime / 60f;

        tex = TextureAssets.Npc[NPCID.BrainofCthulhu].Value;
        frame = tex.Frame(1, 8, 0, 4 + (int)NPC.frameCounter);

        if (SpawnTime > 0)
        {
            drawColor *= (1 - startLerp);
            scaleDistort *= startLerp;
        }
        else if (AttackTime > 0)
        {
            drawColor = Color.Lerp(drawColor, Color.Red, endLerp) * (1 - endLerp);
            scaleDistort *= endLerp;
        }
        else
            scaleDistort = Vector2.Zero;

        spriteBatch.Draw(tex, NPC.Center + (Vector2.UnitY * 16) - screenPos, frame, drawColor, NPC.rotation, frame.Size() * 0.5f, (Vector2.One + scaleAddition + scaleDistort) * NPC.scale, 0, 0);
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) => false;
}
