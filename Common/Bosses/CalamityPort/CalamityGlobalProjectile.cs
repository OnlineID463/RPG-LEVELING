// Ported from the Calamity Mod, credit to Azafure, LLC: https://github.com/CalamityTeam/CalamityModPublic
// Changed for this mod: runs only on Tempered and Arch Tempered bosses, damage follows the boss's level, and only the game's own
// sounds and debuffs, and our own or the game's pictures, are used. See CREDITS.md.
using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.NPCs;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Bosses.CalamityPort
{
    /// <summary>
    /// How Calamity changes the game's own boss shots. Only shots fired by a boss that fights with a ported moveset are
    /// touched (Ported); the same shots from a normal boss, another enemy or a player stay vanilla.
    /// </summary>
    public class CalamityGlobalProjectile : GlobalProjectile
    {
        public const float AcceleratingBossLaserVelocityCap = 8f;
        private const float EmpressRainbowStreakSpreadOutCutoff = 140f;
        private const int EmpressLastingRainbowTotalDuration = 660;
        private const int EmpressLastingRainbowTimeBeforeDealingDamage = 60;
        private const int FishronSharknadoTotalDuration = 540;
        private const int FishronCthulhunadoTotalDuration = 840;
        private const int FishronTornadoTimeBeforeDealingDamage = 60;

        /// <summary>Shots already in the air when the Brain splits up don't count as picking an illusion, nor do their own shots.</summary>
        public bool IgnoreBoCIllusions;

        /// <summary>Fired by a boss with a ported moveset, and whether that boss is Arch Tempered (Calamity's Death Mode).</summary>
        public bool Ported, Death;

        /// <summary>The level and Tempered damage scaling this shot got, for the shots it splits into.</summary>
        public float Scale = 1f;

        public override bool InstancePerEntity => true;

        public override void OnSpawn(Projectile projectile, IEntitySource source)
        {
            if (source is EntitySource_Parent { Entity: Projectile from } && from.TryGetGlobalProjectile(out CalamityGlobalProjectile g))
            {
                IgnoreBoCIllusions = g.IgnoreBoCIllusions;
                Ported = g.Ported && projectile.hostile;
                Death = g.Death;
                Scale = g.Scale;
            }
            else if (source is EntitySource_Parent { Entity: NPC npc } && projectile.hostile && npc.TryGetGlobalNPC(out CalamityGlobalNPC n) && n.Override != null)
            {
                Ported = true;
                Death = CalamityGlobalNPC.IsDeath(npc);
                Scale = Arch.ArchUtil.Scale(npc);
            }
        }

        public override void SendExtraAI(Projectile projectile, BitWriter bitWriter, BinaryWriter binaryWriter)
        {
            bitWriter.WriteBit(Ported);
            bitWriter.WriteBit(Death);
        }

        public override void ReceiveExtraAI(Projectile projectile, BitReader bitReader, BinaryReader binaryReader)
        {
            Ported = bitReader.ReadBit();
            Death = bitReader.ReadBit();
        }

        public override bool PreAI(Projectile projectile)
        {
            if (!Ported)
                return true;
            CalamityWorld.Current = Death;
            bool run = Moves(projectile);
            // A mod shot's own AI runs next and reads the difficulty too; PostAI clears it.
            if (!run)
                CalamityWorld.Current = null;
            return run;
        }

        private static bool Moves(Projectile projectile)
        {
            if (projectile.type == ProjectileID.Skull)
            {
                bool fromRevSkeletron = projectile.ai[0] < 0f;
                bool revSkeletronHomingSkull = projectile.ai[0] == -1f;
                bool revSkeletronAcceleratingSkull = projectile.ai[0] == -2f;
                bool revSkeletronPrimeHomingSkull = projectile.ai[0] == -3f;

                if (revSkeletronHomingSkull || revSkeletronPrimeHomingSkull)
                    projectile.alpha = 0;

                if (projectile.alpha > 0)
                    projectile.alpha -= 75;

                if (projectile.alpha < 0)
                    projectile.alpha = 0;

                projectile.frame++;
                if (projectile.frame > 2)
                    projectile.frame = 0;

                // Accelerate if fired in a spread from Skeletron in Rev+
                if (revSkeletronAcceleratingSkull)
                {
                    float maxVelocity = CalamityWorld.death ? 18f : 15f;
                    if (projectile.velocity.Length() < maxVelocity)
                    {
                        float acceleration = 1.015f;
                        projectile.velocity *= acceleration;
                        if (projectile.velocity.Length() > maxVelocity)
                        {
                            projectile.velocity.Normalize();
                            projectile.velocity *= maxVelocity;
                        }
                    }
                }

                if (!revSkeletronHomingSkull && !revSkeletronPrimeHomingSkull)
                {
                    int numDust = revSkeletronAcceleratingSkull ? 1 : 2;
                    int dustType = revSkeletronAcceleratingSkull ? 91 : 6;
                    float dustScale = revSkeletronAcceleratingSkull ? 1f : 2f;
                    float dustVelocityOffset = revSkeletronAcceleratingSkull ? 1f : 2f;
                    for (int i = 0; i < numDust; i++)
                    {
                        Dust flame = Dust.NewDustDirect(new Vector2(projectile.position.X + 4f, projectile.position.Y + 4f), projectile.width - 8, projectile.height - 8, dustType, projectile.velocity.X * 0.2f, projectile.velocity.Y * 0.2f, 100, default(Color), dustScale);
                        flame.position -= projectile.velocity * dustVelocityOffset;
                        flame.noGravity = true;
                        flame.velocity *= 0.3f;
                    }
                }
                else
                {
                    for (int num173 = 0; num173 < 2; num173++)
                    {
                        int num174 = Dust.NewDust(new Vector2(projectile.position.X + 4f, projectile.position.Y + 4f), projectile.width - 8, projectile.height - 8, DustID.Blood, projectile.velocity.X * 0.2f, projectile.velocity.Y * 0.2f, 100, default(Color), 1.5f);
                        Main.dust[num174].position -= projectile.velocity;
                        Main.dust[num174].noGravity = true;
                        Main.dust[num174].velocity.X *= 0.3f;
                        Main.dust[num174].velocity.Y *= 0.3f;
                    }

                    int num133 = 0;
                    num133 = Player.FindClosest(projectile.Center, 1, 1);
                    projectile.ai[1] += 1f;
                    float homingStartTime = revSkeletronPrimeHomingSkull ? 10f : 30f;
                    float homingEndTime = CalamityWorld.death ? 105f : 90f;
                    if (revSkeletronPrimeHomingSkull)
                        homingEndTime += 60f;

                    // Stop homing when within a certain distance of the target
                    if (Vector2.Distance(projectile.Center, Main.player[num133].Center) < (revSkeletronPrimeHomingSkull ? ((CalamityWorld.death || BossRushEvent.BossRushActive) ? 192f : 120f) : 96f) && projectile.ai[1] < homingEndTime)
                        projectile.ai[1] = homingEndTime;

                    if (projectile.ai[1] < homingEndTime && projectile.ai[1] > homingStartTime)
                    {
                        float num134 = projectile.velocity.Length();
                        Vector2 vector24 = Main.player[num133].Center - projectile.Center;
                        vector24.Normalize();
                        vector24 *= num134;
                        float inertia = (CalamityWorld.death || BossRushEvent.BossRushActive) ? (revSkeletronPrimeHomingSkull ? 20f : 25f) : (revSkeletronPrimeHomingSkull ? 25f : 30f);
                        projectile.velocity = (projectile.velocity * (inertia - 1f) + vector24) / inertia;
                        projectile.velocity.Normalize();
                        projectile.velocity *= num134;
                    }

                    float maxVelocity = (CalamityWorld.death || BossRushEvent.BossRushActive) ? 18f : 15f;
                    float acceleration = (CalamityWorld.death || BossRushEvent.BossRushActive) ? 1.02f : 1.015f;
                    if (projectile.velocity.Length() < maxVelocity)
                        projectile.velocity *= acceleration;

                    if (projectile.localAI[0] == 0f)
                    {
                        projectile.localAI[0] = 1f;
                        SoundEngine.PlaySound(SoundID.Item8, projectile.Center);
                        for (int num135 = 0; num135 < 10; num135++)
                        {
                            int num136 = Dust.NewDust(projectile.position, projectile.width, projectile.height, DustID.Blood, projectile.velocity.X, projectile.velocity.Y, 0, default(Color), 2f);
                            Main.dust[num136].noGravity = true;
                            Main.dust[num136].velocity = projectile.Center - Main.dust[num136].position;
                            Main.dust[num136].velocity.Normalize();
                            Main.dust[num136].velocity *= -5f;
                            Main.dust[num136].velocity += projectile.velocity / 2f;
                        }
                    }
                }

                if (projectile.ai[0] == 0f)
                {
                    float num180 = (float)Math.Sqrt(projectile.velocity.X * projectile.velocity.X + projectile.velocity.Y * projectile.velocity.Y);
                    float num181 = projectile.localAI[0];

                    if (num181 == 0f)
                    {
                        projectile.localAI[0] = num180;
                        num181 = num180;
                    }

                    float num182 = projectile.position.X;
                    float num183 = projectile.position.Y;
                    float num184 = 300f;
                    bool flag4 = false;
                    int num185 = 0;

                    if (projectile.ai[1] == 0f)
                    {
                        for (int num186 = 0; num186 < Main.maxNPCs; num186++)
                        {
                            if (Main.npc[num186].CanBeChasedBy(projectile) && (projectile.ai[1] == 0f || projectile.ai[1] == (float)(num186 + 1)))
                            {
                                float num187 = Main.npc[num186].position.X + (float)(Main.npc[num186].width / 2);
                                float num188 = Main.npc[num186].position.Y + (float)(Main.npc[num186].height / 2);
                                float num189 = Math.Abs(projectile.position.X + (float)(projectile.width / 2) - num187) + Math.Abs(projectile.position.Y + (float)(projectile.height / 2) - num188);
                                if (num189 < num184 && Collision.CanHit(new Vector2(projectile.position.X + (float)(projectile.width / 2), projectile.position.Y + (float)(projectile.height / 2)), 1, 1, Main.npc[num186].position, Main.npc[num186].width, Main.npc[num186].height))
                                {
                                    num184 = num189;
                                    num182 = num187;
                                    num183 = num188;
                                    flag4 = true;
                                    num185 = num186;
                                }
                            }
                        }

                        if (flag4)
                            projectile.ai[1] = num185 + 1;

                        flag4 = false;
                    }

                    if (projectile.ai[1] > 0f)
                    {
                        int num190 = (int)(projectile.ai[1] - 1f);
                        if (Main.npc[num190].active && Main.npc[num190].CanBeChasedBy(projectile, ignoreDontTakeDamage: true) && !Main.npc[num190].dontTakeDamage)
                        {
                            float num191 = Main.npc[num190].position.X + (float)(Main.npc[num190].width / 2);
                            float num192 = Main.npc[num190].position.Y + (float)(Main.npc[num190].height / 2);
                            if (Math.Abs(projectile.position.X + (float)(projectile.width / 2) - num191) + Math.Abs(projectile.position.Y + (float)(projectile.height / 2) - num192) < 1000f)
                            {
                                flag4 = true;
                                num182 = Main.npc[num190].position.X + (float)(Main.npc[num190].width / 2);
                                num183 = Main.npc[num190].position.Y + (float)(Main.npc[num190].height / 2);
                            }
                        }
                        else
                            projectile.ai[1] = 0f;
                    }

                    if (!projectile.friendly)
                        flag4 = false;

                    if (flag4)
                    {
                        float num193 = num181;
                        Vector2 vector9 = new(projectile.position.X + (float)projectile.width * 0.5f, projectile.position.Y + (float)projectile.height * 0.5f);
                        float num194 = num182 - vector9.X;
                        float num195 = num183 - vector9.Y;
                        float num196 = (float)Math.Sqrt(num194 * num194 + num195 * num195);
                        num196 = num193 / num196;
                        num194 *= num196;
                        num195 *= num196;
                        int num197 = 32;
                        projectile.velocity.X = (projectile.velocity.X * (float)(num197 - 1) + num194) / (float)num197;
                        projectile.velocity.Y = (projectile.velocity.Y * (float)(num197 - 1) + num195) / (float)num197;
                    }
                }

                projectile.spriteDirection = projectile.direction;

                if (revSkeletronAcceleratingSkull)
                    projectile.rotation += MathHelper.Pi / 90f * projectile.velocity.Length() * projectile.direction;
                else
                {
                    if (projectile.direction < 0)
                        projectile.rotation = (float)Math.Atan2(0f - projectile.velocity.Y, 0f - projectile.velocity.X);
                    else
                        projectile.rotation = (float)Math.Atan2(projectile.velocity.Y, projectile.velocity.X);
                }

                return false;
            }

            if (projectile.type == ProjectileID.Shadowflames && projectile.ai[1] == 1f)
            {
                float spawnDustGateValue = 2f * projectile.MaxUpdates;
                if (projectile.localAI[0] == spawnDustGateValue)
                {
                    SoundEngine.PlaySound(SoundID.Item8, projectile.Center);
                    for (int i = 0; i < 20; i++)
                    {
                        int dust = Dust.NewDust(projectile.position, projectile.width, projectile.height, DustID.GemDiamond, 0f, 0f, 100);
                        Main.dust[dust].velocity *= 3f;
                        Main.dust[dust].velocity += projectile.velocity * 0.75f;
                        Main.dust[dust].scale *= 1.2f;
                        Main.dust[dust].noGravity = true;
                    }
                }

                projectile.localAI[0] += 1f;
                if (projectile.localAI[0] > spawnDustGateValue)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        int dust = Dust.NewDust(projectile.position, projectile.width, projectile.height, DustID.GemDiamond, projectile.velocity.X * 0.2f, projectile.velocity.Y * 0.2f, 100);
                        Main.dust[dust].velocity *= 0.6f;
                        Main.dust[dust].scale *= 1.4f;
                        Main.dust[dust].noGravity = true;
                    }
                }

                projectile.rotation = (float)Math.Atan2(projectile.velocity.Y, projectile.velocity.X) + MathHelper.PiOver2;

                return false;
            }

            if (projectile.type == ProjectileID.DD2OgreSmash || projectile.type == ProjectileID.QueenSlimeSmash)
            {
                float maxHitboxSize = 30f;
                if (projectile.type == ProjectileID.QueenSlimeSmash)
                    maxHitboxSize = 20f;

                projectile.ai[0] += 1f;
                if (projectile.ai[0] <= 0f)
                {
                    if (projectile.ai[0] == 0f)
                        SoundEngine.PlaySound(SoundID.Item167, projectile.Center);

                    return false;
                }
                if (projectile.ai[0] > 9f)
                {
                    projectile.Kill();
                    return false;
                }

                projectile.velocity = Vector2.Zero;
                projectile.position = projectile.Center;
                projectile.Size = new Vector2(16f, 8f) * MathHelper.Lerp(5f, maxHitboxSize, Utils.GetLerpValue(0f, 9f, projectile.ai[0]));
                projectile.Center = projectile.position;
                Point point = projectile.TopLeft.ToTileCoordinates();
                Point point2 = projectile.BottomRight.ToTileCoordinates();
                int num2 = point.X / 2 + point2.X / 2;
                int num3 = projectile.width / 2;
                if ((int)projectile.ai[0] % 3 != 0)
                    return false;

                int num4 = (int)projectile.ai[0] / 3;
                for (int i = point.X; i <= point2.X; i++)
                {
                    for (int j = point.Y; j <= point2.Y; j++)
                    {
                        if (Vector2.Distance(projectile.Center, new Vector2(i * 16, j * 16)) > (float)num3)
                            continue;

                        Tile tileSafely = Framing.GetTileSafely(i, j);
                        bool isPlatform = tileSafely.HasTile && (TileID.Sets.Platforms[tileSafely.TileType] || tileSafely.TileType == TileID.PlanterBox);
                        if (!isPlatform)
                        {
                            if (!tileSafely.HasTile || !Main.tileSolid[tileSafely.TileType] || Main.tileSolidTop[tileSafely.TileType] || Main.tileFrameImportant[tileSafely.TileType])
                                continue;

                            Tile tileSafely2 = Framing.GetTileSafely(i, j - 1);
                            if (tileSafely2.HasTile && Main.tileSolid[tileSafely2.TileType] && !Main.tileSolidTop[tileSafely2.TileType])
                                continue;
                        }

                        int num5 = WorldGen.KillTile_GetTileDustAmount(fail: true, tileSafely, i, j);
                        for (int k = 0; k < num5; k++)
                        {
                            Dust obj = Main.dust[WorldGen.KillTile_MakeTileDust(i, j, tileSafely)];
                            obj.velocity.Y -= 3f + (float)num4 * 1.5f;
                            obj.velocity.Y *= Main.rand.NextFloat();
                            obj.velocity.Y *= 0.75f;
                            obj.scale += (float)num4 * 0.03f;
                        }

                        if (num4 >= 2)
                        {
                            if (projectile.type == ProjectileID.QueenSlimeSmash)
                            {
                                Color newColor = NPC.AI_121_QueenSlime_GetDustColor();
                                newColor.A = 150;
                                for (int l = 0; l < num5 - 1; l++)
                                {
                                    int num6 = Dust.NewDust(projectile.position, 12, 12, DustID.TintableDust, 0f, 0f, 50, newColor, 1.5f);
                                    Main.dust[num6].velocity.Y -= 0.1f + (float)num4 * 0.5f;
                                    Main.dust[num6].velocity.Y *= Main.rand.NextFloat();
                                    Main.dust[num6].velocity.X *= Main.rand.NextFloatDirection() * 3f;
                                    Main.dust[num6].position = new Vector2(i * 16 + Main.rand.Next(16), j * 16 + Main.rand.Next(16));
                                    if (!Main.rand.NextBool(3))
                                    {
                                        Main.dust[num6].velocity *= 0.5f;
                                        Main.dust[num6].noGravity = true;
                                    }
                                }
                            }
                            else
                            {
                                for (int m = 0; m < num5 - 1; m++)
                                {
                                    Dust obj2 = Main.dust[WorldGen.KillTile_MakeTileDust(i, j, tileSafely)];
                                    obj2.velocity.Y -= 1f + (float)num4;
                                    obj2.velocity.Y *= Main.rand.NextFloat();
                                    obj2.velocity.Y *= 0.75f;
                                }
                            }
                        }

                        if (num5 <= 0 || Main.rand.NextBool(3))
                            continue;

                        float num7 = (float)Math.Abs(num2 - i) / (maxHitboxSize / 2f);
                        if (projectile.type == ProjectileID.QueenSlimeSmash)
                        {
                            Color newColor2 = NPC.AI_121_QueenSlime_GetDustColor();
                            newColor2.A = 150;
                            for (int n = 0; n < 3; n++)
                            {
                                int num8 = Dust.NewDust(projectile.position, projectile.width, projectile.height, DustID.Smoke, 0f, 0f, 50, newColor2, 2f - (float)num4 * 0.15f + num7 * 0.5f);
                                Main.dust[num8].velocity.Y -= 0.1f + (float)num4 * 0.5f + num7 * (float)num4 * 1f;
                                Main.dust[num8].velocity.Y *= Main.rand.NextFloat();
                                Main.dust[num8].velocity.X *= Main.rand.NextFloatDirection() * 3f;
                                Main.dust[num8].position = new Vector2(i * 16 + 20, j * 16 + 20);
                                if (!Main.rand.NextBool(3))
                                {
                                    Main.dust[num8].velocity *= 0.5f;
                                    Main.dust[num8].noGravity = true;
                                }
                            }
                        }
                        else
                        {
                            Gore gore = Gore.NewGoreDirect(projectile.GetSource_FromAI(), projectile.position, Vector2.Zero, 61 + Main.rand.Next(3), 1f - (float)num4 * 0.15f + num7 * 0.5f);
                            gore.velocity.Y -= 0.1f + (float)num4 * 0.5f + num7 * (float)num4 * 1f;
                            gore.velocity.Y *= Main.rand.NextFloat();
                            gore.position = new Vector2(i * 16 + 20, j * 16 + 20);
                        }
                    }
                }

                return false;
            }

            if (projectile.type == ProjectileID.SharknadoBolt)
            {
                if (projectile.ai[1] == 0f)
                {
                    float num552 = (float)Math.PI / 15f;
                    float num553 = 4f;
                    float num554 = (float)(Math.Cos(num552 * projectile.ai[0]) - 0.5) * num553;
                    projectile.velocity.Y -= num554;
                    projectile.ai[0]++;
                    num554 = (float)(Math.Cos(num552 * projectile.ai[0]) - 0.5) * num553;
                    projectile.velocity.Y += num554;
                    projectile.localAI[0]++;
                    if (projectile.localAI[0] > 10f)
                    {
                        projectile.alpha -= 5;
                        if (projectile.alpha < 100)
                            projectile.alpha = 100;

                        projectile.rotation += projectile.velocity.X * 0.1f;
                        projectile.frame = (int)(projectile.localAI[0] / 3f) % 3;
                    }

                    if (projectile.wet)
                    {
                        projectile.position.Y -= 16f;
                        projectile.Kill();
                    }

                    return false;
                }
                else if (projectile.ai[1] < 0f)
                {
                    projectile.timeLeft -= 2;

                    float num623 = (float)Math.PI / 15f;
                    float num624 = -2f;
                    float num625 = (float)(Math.Cos(num623 * projectile.ai[0]) - 0.5) * num624;

                    projectile.velocity.Y -= num625;

                    projectile.ai[0] += 1f;

                    num625 = (float)(Math.Cos(num623 * projectile.ai[0]) - 0.5) * num624;

                    projectile.velocity.Y += num625;

                    projectile.localAI[0] += 1f;
                    if (projectile.localAI[0] > 10f)
                    {
                        projectile.alpha -= 5;
                        if (projectile.alpha < 100)
                            projectile.alpha = 100;

                        projectile.rotation += projectile.velocity.X * 0.1f;
                        projectile.frame = (int)(projectile.localAI[0] / 3f) % 3;
                    }

                    if (projectile.wet)
                    {
                        projectile.position.Y -= 16f;
                        projectile.Kill();
                    }

                    return false;
                }
            }

            if (projectile.type == ProjectileID.Cthulunado)
            {
                if (CalamityWorld.revenge || BossRushEvent.BossRushActive)
                {
                    bool death = CalamityWorld.death || BossRushEvent.BossRushActive;

                    int num606 = 16;
                    int num607 = 16;
                    float segmentScale = death ? 2.5f : 2f;
                    int segmentWidth = 150;
                    int segmentHeight = 42;

                    if (projectile.velocity.X != 0f)
                        projectile.direction = projectile.spriteDirection = -Math.Sign(projectile.velocity.X);

                    int num3 = projectile.frameCounter;
                    projectile.frameCounter = num3 + 1;
                    if (projectile.frameCounter > 2)
                    {
                        num3 = projectile.frame;
                        projectile.frame = num3 + 1;
                        projectile.frameCounter = 0;
                    }
                    if (projectile.frame >= 6)
                        projectile.frame = 0;

                    if (projectile.localAI[0] == 0f && Main.myPlayer == projectile.owner)
                    {
                        projectile.localAI[0] = 1f;
                        projectile.position.X += projectile.width / 2;
                        projectile.position.Y += projectile.height / 2;
                        projectile.scale = (num606 + num607 - projectile.ai[1]) * segmentScale / (num607 + num606);
                        projectile.width = (int)(segmentWidth * projectile.scale);
                        projectile.height = (int)(segmentHeight * projectile.scale);
                        projectile.position.X -= projectile.width / 2;
                        projectile.position.Y -= projectile.height / 2;
                        projectile.netUpdate = true;
                    }

                    if (projectile.ai[1] != -1f)
                    {
                        projectile.scale = (num606 + num607 - projectile.ai[1]) * segmentScale / (num607 + num606);
                        projectile.width = (int)(segmentWidth * projectile.scale);
                        projectile.height = (int)(segmentHeight * projectile.scale);
                    }

                    int maxAlpha = 150;
                    int minAlpha = 100;
                    if (projectile.timeLeft > FishronCthulhunadoTotalDuration - FishronTornadoTimeBeforeDealingDamage)
                    {
                        maxAlpha = 220;
                        minAlpha = 200;
                    }

                    if (!Collision.SolidCollision(projectile.position, projectile.width, projectile.height))
                    {
                        projectile.alpha -= 30;
                        if (projectile.alpha < minAlpha)
                            projectile.alpha = minAlpha;
                    }
                    else
                    {
                        projectile.alpha += 30;
                        if (projectile.alpha > maxAlpha)
                            projectile.alpha = maxAlpha;
                    }

                    if (projectile.ai[0] > 0f)
                        projectile.ai[0] -= 1f;

                    if (projectile.ai[0] == 1f && projectile.ai[1] > 0f && projectile.owner == Main.myPlayer)
                    {
                        projectile.netUpdate = true;

                        Vector2 center = projectile.Center;
                        center.Y -= segmentHeight * projectile.scale / 2f;

                        float num611 = (num606 + num607 - projectile.ai[1] + 1f) * segmentScale / (num607 + num606);
                        center.Y -= segmentHeight * num611 / 2f;
                        center.Y += 2f;

                        float segmentSpawnDelay = 10f;
                        Projectile.NewProjectile(projectile.GetSource_FromThis(), center, projectile.velocity, projectile.type, projectile.damage, projectile.knockBack, projectile.owner, segmentSpawnDelay, projectile.ai[1] - 1f);

                        int sharkronSpawnGateValue = death ? 2 : 3;
                        if ((int)projectile.ai[1] % sharkronSpawnGateValue == 0 && projectile.ai[1] != 0f)
                        {
                            int sharkron = NPC.NewNPC(projectile.GetSource_FromAI(), (int)center.X, (int)center.Y, NPCID.Sharkron2);
                            Main.npc[sharkron].velocity = projectile.velocity;
                            Main.npc[sharkron].scale = 1.5f;
                            Main.npc[sharkron].netUpdate = true;
                            Main.npc[sharkron].ai[2] = projectile.width;
                            Main.npc[sharkron].ai[3] = -1.5f;
                        }
                    }

                    if (projectile.ai[0] <= 0f)
                    {
                        float swayAmount = MathHelper.Pi / 30f;
                        float widthSwayScale = projectile.width / 5f * 2.5f;
                        float sway = (float)(Math.Cos(swayAmount * -(double)projectile.ai[0]) - 0.5) * widthSwayScale;

                        projectile.position.X -= sway * -projectile.direction;

                        projectile.ai[0] -= 1f;

                        sway = (float)(Math.Cos(swayAmount * -(double)projectile.ai[0]) - 0.5) * widthSwayScale;
                        projectile.position.X += sway * -projectile.direction;
                    }

                    return false;
                }
                else
                {
                    int minAlpha = 100;
                    if (projectile.timeLeft > FishronCthulhunadoTotalDuration - FishronTornadoTimeBeforeDealingDamage)
                        minAlpha = 200;

                    int alphaChange = 30;
                    if (!Collision.SolidCollision(projectile.position, projectile.width, projectile.height))
                    {
                        projectile.alpha -= alphaChange;
                        if (projectile.alpha < minAlpha + alphaChange)
                            projectile.alpha = minAlpha + alphaChange;
                    }
                }
            }

            if (projectile.type == ProjectileID.HallowBossRainbowStreak && projectile.hostile)
            {
                bool death = CalamityWorld.death || BossRushEvent.BossRushActive;

                bool spreadOut = false;
                bool homeIn = false;
                float spreadOutCutoffTime = EmpressRainbowStreakSpreadOutCutoff;
                float homeInCutoffTime = NPC.ShouldEmpressBeEnraged() ? (death ? 55f : 65f) : (death ? 70f : 80f);
                float spreadDeceleration = 0.97f;
                float minAcceleration = death ? 0.075f : 0.05f;
                float maxAcceleration = death ? 0.15f : 0.1f;
                float homingVelocity = death ? 36f : 30f;
                float maxVelocity = homingVelocity * 1.5f;
                float accelerationToMaxVelocity = 1.01f;

                if (projectile.timeLeft > spreadOutCutoffTime)
                    spreadOut = true;
                else if (projectile.timeLeft > homeInCutoffTime)
                    homeIn = true;

                if (spreadOut)
                {
                    float spreadVelocity = (float)Math.Cos(projectile.whoAmI % 6f / 6f + projectile.position.X / 320f + projectile.position.Y / 160f);
                    projectile.velocity *= spreadDeceleration;
                    projectile.velocity = projectile.velocity.RotatedBy(spreadVelocity * MathHelper.TwoPi * 0.125f * 1f / 30f);
                }

                if (homeIn)
                {
                    int playerIndex = (int)projectile.ai[0];
                    Vector2 velocity = projectile.velocity;
                    if (Main.player.IndexInRange(playerIndex))
                    {
                        Player player = Main.player[playerIndex];
                        velocity = projectile.DirectionTo(player.Center) * homingVelocity;
                    }

                    float amount = MathHelper.Lerp(minAcceleration, maxAcceleration, Utils.GetLerpValue(spreadOutCutoffTime, 30f, projectile.timeLeft, clamped: true));
                    projectile.velocity = Vector2.SmoothStep(projectile.velocity, velocity, amount);
                }
                else
                {
                    if (projectile.velocity.Length() < maxVelocity)
                    {
                        projectile.velocity *= accelerationToMaxVelocity;
                        if (projectile.velocity.Length() > maxVelocity)
                        {
                            projectile.velocity.Normalize();
                            projectile.velocity *= maxVelocity;
                        }
                    }
                }

                projectile.Opacity = spreadOut ? 0.4f : Utils.GetLerpValue(240f, 220f, projectile.timeLeft, clamped: true);
                projectile.rotation = projectile.velocity.ToRotation() + MathHelper.PiOver2;

                return false;
            }

            if (projectile.type == ProjectileID.CultistBossLightningOrb)
            {
                if (NPC.AnyNPCs(NPCID.CultistBoss))
                {
                    if (projectile.localAI[1] == 0f)
                    {
                        SoundEngine.PlaySound(SoundID.Item121, projectile.Center);
                        projectile.localAI[1] = 1f;
                    }

                    if (projectile.ai[0] < 180f)
                    {
                        projectile.alpha -= 5;
                        if (projectile.alpha < 0)
                            projectile.alpha = 0;
                    }
                    else
                    {
                        projectile.alpha += 5;
                        if (projectile.alpha > 255)
                        {
                            projectile.alpha = 255;
                            projectile.Kill();
                            return false;
                        }
                    }

                    ref float reference = ref projectile.ai[0];
                    ref float reference46 = ref reference;
                    float num15 = reference;
                    reference46 = num15 + 1f;

                    if (projectile.ai[0] % 30f == 0f && projectile.ai[0] < 180f && Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        int maxTargets = 2;
                        int[] array6 = new int[maxTargets];
                        Vector2[] array7 = new Vector2[maxTargets];
                        int num731 = 0;
                        float num732 = 2000f;

                        for (int num733 = 0; num733 < Main.maxPlayers; num733++)
                        {
                            if (!Main.player[num733].active || Main.player[num733].dead)
                                continue;

                            Vector2 center9 = Main.player[num733].Center;
                            float num734 = Vector2.Distance(center9, projectile.Center);
                            if (num734 < num732 && Collision.CanHit(projectile.Center, 1, 1, center9, 1, 1))
                            {
                                array6[num731] = num733;
                                array7[num731] = center9;
                                int num34 = num731 + 1;
                                num731 = num34;
                                if (num34 >= array7.Length)
                                    break;
                            }
                        }

                        for (int num735 = 0; num735 < num731; num735++)
                        {
                            Vector2 vector52 = array7[num735] - projectile.Center;
                            float ai = Main.rand.Next(100);
                            Vector2 vector53 = Vector2.Normalize(vector52.RotatedByRandom(MathHelper.PiOver4)) * 7f;
                            Projectile.NewProjectile(projectile.GetSource_FromThis(), projectile.Center, vector53, ProjectileID.CultistBossLightningOrbArc, projectile.damage, 0f, Main.myPlayer, vector52.ToRotation(), ai);
                        }
                    }

                    Lighting.AddLight(projectile.Center, 0.4f, 0.85f, 0.9f);

                    if (++projectile.frameCounter >= 4)
                    {
                        projectile.frameCounter = 0;
                        if (++projectile.frame >= Main.projFrames[projectile.type])
                            projectile.frame = 0;
                    }

                    if (projectile.alpha >= 150 || !(projectile.ai[0] < 180f))
                        return false;

                    for (int num736 = 0; num736 < 1; num736++)
                    {
                        float num737 = (float)Main.rand.NextDouble() * 1f - 0.5f;
                        if (num737 < -0.5f)
                            num737 = -0.5f;
                        if (num737 > 0.5f)
                            num737 = 0.5f;

                        Vector2 value40 = new Vector2(-projectile.width * 0.2f * projectile.scale, 0f).RotatedBy(num737 * MathHelper.TwoPi).RotatedBy(projectile.velocity.ToRotation());
                        Dust zap = Dust.NewDustDirect(projectile.Center - Vector2.One * 5f, 10, 10, DustID.Electric, (0f - projectile.velocity.X) / 3f, (0f - projectile.velocity.Y) / 3f, 150, Color.Transparent, 0.7f);
                        zap.position = projectile.Center + value40;
                        zap.velocity = Vector2.Normalize(zap.position - projectile.Center) * 2f;
                        zap.noGravity = true;
                    }

                    for (int num739 = 0; num739 < 1; num739++)
                    {
                        float num740 = (float)Main.rand.NextDouble() * 1f - 0.5f;
                        if (num740 < -0.5f)
                            num740 = -0.5f;
                        if (num740 > 0.5f)
                            num740 = 0.5f;

                        Vector2 value41 = new Vector2(-projectile.width * 0.6f * projectile.scale, 0f).RotatedBy(num740 * MathHelper.TwoPi).RotatedBy(projectile.velocity.ToRotation());
                        Dust zap = Dust.NewDustDirect(projectile.Center - Vector2.One * 5f, 10, 10, DustID.Electric, (0f - projectile.velocity.X) / 3f, (0f - projectile.velocity.Y) / 3f, 150, Color.Transparent, 0.7f);
                        zap.velocity = Vector2.Zero;
                        zap.position = projectile.Center + value41;
                        zap.noGravity = true;
                    }

                    return false;
                }
            }

            if (CalamityWorld.revenge || BossRushEvent.BossRushActive)
            {
                bool death = CalamityWorld.death || BossRushEvent.BossRushActive;

                if (projectile.type == ProjectileID.DeerclopsIceSpike)
                {
                    int dustType = 16;
                    float dustVelocityMultiplier = 0.75f;
                    int numDust = 5;
                    int numDust2 = 5;
                    int fadeInTime = 25;
                    int fadeOutGateValue = death ? 90 : 65;
                    float killGateValue = death ? 100f : 75f;
                    int maxFrames = 5;

                    bool fadeIn = projectile.ai[0] < (float)fadeInTime;
                    bool fadeOut = projectile.ai[0] >= (float)fadeOutGateValue;
                    bool killProjectile = projectile.ai[0] >= killGateValue;
                    projectile.ai[0] += 1f;
                    if (projectile.localAI[0] == 0f)
                    {
                        projectile.localAI[0] = 1f;
                        projectile.rotation = projectile.velocity.ToRotation();
                        projectile.frame = Main.rand.Next(maxFrames);

                        for (int i = 0; i < numDust; i++)
                        {
                            Dust dust = Dust.NewDustPerfect(projectile.Center + Main.rand.NextVector2Circular(24f, 24f), dustType, projectile.velocity * dustVelocityMultiplier * MathHelper.Lerp(0.2f, 0.7f, Main.rand.NextFloat()));
                            dust.velocity += Main.rand.NextVector2Circular(0.5f, 0.5f);
                            dust.scale = 0.8f + Main.rand.NextFloat() * 0.5f;
                        }

                        for (int j = 0; j < numDust2; j++)
                        {
                            Dust dust2 = Dust.NewDustPerfect(projectile.Center + Main.rand.NextVector2Circular(24f, 24f), dustType, Main.rand.NextVector2Circular(2f, 2f) + projectile.velocity * dustVelocityMultiplier * MathHelper.Lerp(0.2f, 0.5f, Main.rand.NextFloat()));
                            dust2.velocity += Main.rand.NextVector2Circular(0.5f, 0.5f);
                            dust2.scale = 0.8f + Main.rand.NextFloat() * 0.5f;
                            dust2.fadeIn = 1f;
                        }

                        SoundEngine.PlaySound(SoundID.DeerclopsIceAttack, projectile.Center);
                    }

                    if (fadeIn)
                    {
                        projectile.Opacity += 0.04f;
                        if (projectile.Opacity > 1f)
                            projectile.Opacity = 1f;

                        projectile.scale = projectile.Opacity * projectile.ai[1];
                    }

                    if (fadeOut)
                        projectile.Opacity -= 0.2f;

                    if (killProjectile)
                        projectile.Kill();

                    return false;
                }

                // Override Deerclops rubble behavior to create a wave of rubble instead of it all flying up at the same time
                // Rubble doesn't deal damage if it's not moving
                else if (projectile.type == ProjectileID.DeerclopsRangedProjectile)
                {
                    projectile.ai[0] += 1f;

                    projectile.frame = (int)projectile.ai[1];

                    if (projectile.localAI[0] == 0f)
                    {
                        projectile.localAI[0] = 1f;
                        projectile.rotation = projectile.velocity.ToRotation();
                        for (int dustIndex = 0; dustIndex < 5; dustIndex++)
                        {
                            Dust dust = Dust.NewDustPerfect(projectile.Center + Main.rand.NextVector2Circular(24f, 24f), DustID.Cloud, projectile.velocity * MathHelper.Lerp(0.2f, 0.7f, Main.rand.NextFloat()));
                            dust.velocity += Main.rand.NextVector2Circular(0.5f, 0.5f);
                            dust.scale = 0.8f + Main.rand.NextFloat() * 0.5f;
                        }

                        for (int dustIndex = 0; dustIndex < 5; dustIndex++)
                        {
                            Dust dust = Dust.NewDustPerfect(projectile.Center + Main.rand.NextVector2Circular(24f, 24f), DustID.Cloud, Main.rand.NextVector2Circular(2f, 2f) + projectile.velocity * MathHelper.Lerp(0.2f, 0.5f, Main.rand.NextFloat()));
                            dust.velocity += Main.rand.NextVector2Circular(0.5f, 0.5f);
                            dust.scale = 0.8f + Main.rand.NextFloat() * 0.5f;
                            dust.fadeIn = 1f;
                        }
                    }

                    if (projectile.ai[0] >= 5f + projectile.ai[2])
                        projectile.velocity.Y += 0.3f;

                    // Create a wave of rubble
                    // Make sure the projectile doesn't despawn before it starts going up
                    if (projectile.ai[0] <= projectile.ai[2])
                    {
                        projectile.Opacity = 0.4f;

                        projectile.timeLeft += 1;

                        // Use the expected velocity when the time is right
                        if (projectile.ai[0] == projectile.ai[2])
                        {
                            projectile.velocity *= 100f;
                            projectile.velocity *= (death ? 16f : 12f) + Main.rand.NextFloat() * 2f;
                        }
                    }
                    else
                        projectile.Opacity = 1f;

                    return false;
                }

                else if (projectile.type == ProjectileID.DemonSickle)
                {
                    if (Main.wofNPCIndex < 0 || !Main.npc[Main.wofNPCIndex].active || Main.npc[Main.wofNPCIndex].life <= 0 || projectile.tileCollide)
                        return true;

                    if (projectile.ai[0] == 0f)
                        SoundEngine.PlaySound(SoundID.Item8, projectile.Center);

                    projectile.rotation += projectile.direction * 0.8f;

                    projectile.ai[0] += 1f;
                    if (projectile.velocity.Length() < projectile.ai[1])
                    {
                        if (projectile.ai[0] >= 30f)
                            projectile.velocity *= 1.06f;
                    }

                    Vector2 vector11 = Main.player[Main.npc[Main.wofNPCIndex].target].Center - projectile.Center;
                    if (vector11.Length() < 10f)
                    {
                        projectile.Kill();
                        return false;
                    }

                    if (projectile.ai[0] < 210f)
                    {
                        float scaleFactor2 = projectile.velocity.Length();
                        vector11.Normalize();
                        vector11 *= scaleFactor2;
                        projectile.velocity = (projectile.velocity * 30f + vector11) / 31f;
                        projectile.velocity.Normalize();
                        projectile.velocity *= scaleFactor2;
                    }

                    for (int i = 0; i < 2; i++)
                    {
                        Dust shflame = Dust.NewDustDirect(projectile.position, projectile.width, projectile.height, DustID.Shadowflame, 0f, 0f, 100);
                        shflame.noGravity = true;
                    }

                    return false;
                }

                else if (projectile.type == ProjectileID.QueenSlimeGelAttack)
                {
                    // Phase 1 and 2 projectiles do not bounce.
                    if (projectile.ai[1] == -2f)
                    {
                        if (projectile.alpha == 0 && Main.rand.NextBool(3))
                        {
                            Color newColor = NPC.AI_121_QueenSlime_GetDustColor();
                            newColor.A = 150;
                            int num72 = 8;
                            bool noGravity = Main.rand.NextBool();
                            Dust slime = Dust.NewDustDirect(projectile.position - new Vector2(num72, num72) + projectile.velocity, projectile.width + num72 * 2, projectile.height + num72 * 2, DustID.TintableDust, 0f, 0f, 50, newColor, 1.2f);
                            slime.velocity *= 0.3f;
                            slime.velocity += projectile.velocity * 0.3f;
                            slime.noGravity = noGravity;
                        }

                        projectile.alpha -= 50;
                        if (projectile.alpha < 0)
                            projectile.alpha = 0;

                        projectile.rotation += (Math.Abs(projectile.velocity.X) + Math.Abs(projectile.velocity.Y)) * 0.05f;

                        projectile.velocity.Y += 0.1f;
                        if (projectile.velocity.Y > 16f)
                            projectile.velocity.Y = 16f;

                        if (Main.getGoodWorld && projectile.velocity.Length() > 4f)
                            projectile.velocity *= 0.985f;

                        return false;
                    }
                }

                else if (projectile.type == ProjectileID.QueenSlimeMinionBlueSpike)
                {
                    // When Queen Slime fires these they aren't as affected by gravity.
                    if (projectile.ai[1] < 0f)
                    {
                        if (projectile.frameCounter == 0)
                        {
                            projectile.frameCounter = 1;
                            projectile.frame = Main.rand.Next(3);
                        }

                        if (projectile.alpha == 0 && Main.rand.NextBool(3))
                        {
                            Color newColor = new Color(78, 136, 255, 150);
                            Dust slime = Dust.NewDustDirect(projectile.position + projectile.velocity, projectile.width, projectile.height, DustID.TintableDust, 0f, 0f, 50, newColor, 1.2f);
                            slime.velocity *= 0.3f;
                            slime.velocity += projectile.velocity * 0.3f;
                            slime.noGravity = true;
                        }

                        projectile.alpha -= 50;
                        if (projectile.alpha < 0)
                            projectile.alpha = 0;

                        if (projectile.ai[1] == -1f)
                        {
                            if (projectile.ai[0] >= 5f)
                                projectile.velocity.Y += 0.05f;
                            else
                                projectile.ai[0] += 1f;

                            if (projectile.velocity.Y > 16f)
                                projectile.velocity.Y = 16f;
                        }

                        projectile.rotation = (float)Math.Atan2(projectile.velocity.Y, projectile.velocity.X) + MathHelper.PiOver2;

                        return false;
                    }
                }

                else if (projectile.type == ProjectileID.RocketSkeleton && projectile.ai[1] >= 1f)
                {
                    bool primeCannonProjectile = projectile.ai[1] == 2f;
                    bool homeIn = false;
                    float homingTime = 140f;
                    float spreadOutCutoffTime = 510f;
                    float homeInCutoffTime = spreadOutCutoffTime - homingTime;
                    float minAcceleration = 0.08f;
                    float maxAcceleration = 0.12f;
                    float homingVelocity = 25f;
                    float maxVelocity = 15f;

                    if (!primeCannonProjectile)
                    {
                        if (projectile.timeLeft > homeInCutoffTime && projectile.timeLeft <= spreadOutCutoffTime)
                            homeIn = true;
                        else if (projectile.velocity.Length() < maxVelocity)
                            projectile.velocity *= 1.01f;
                    }
                    else
                    {
                        if (projectile.velocity.Length() < maxVelocity)
                            projectile.velocity *= 1.01f;
                    }

                    if (homeIn)
                    {
                        int playerIndex = (int)projectile.ai[0];
                        Vector2 velocity = projectile.velocity;
                        if (Main.player.IndexInRange(playerIndex))
                        {
                            Player player = Main.player[playerIndex];
                            velocity = projectile.DirectionTo(player.Center) * homingVelocity;
                        }

                        float amount = MathHelper.Lerp(minAcceleration, maxAcceleration, Utils.GetLerpValue(spreadOutCutoffTime, 30f, projectile.timeLeft, clamped: true));
                        projectile.velocity = Vector2.SmoothStep(projectile.velocity, velocity, amount);

                        // Stop homing when within a certain distance of the target
                        if (Vector2.Distance(projectile.Center, Main.player[playerIndex].Center) < 96f && projectile.timeLeft > homeInCutoffTime)
                            projectile.timeLeft = (int)homeInCutoffTime;
                    }

                    if (projectile.timeLeft <= 3)
                    {
                        projectile.position = projectile.Center;
                        projectile.width = projectile.height = 128;
                        projectile.position.X -= projectile.width / 2;
                        projectile.position.Y -= projectile.height / 2;
                    }

                    if (projectile.owner == Main.myPlayer && projectile.timeLeft <= 3)
                    {
                        projectile.tileCollide = false;
                        projectile.alpha = 255;
                    }
                    else
                    {
                        for (int n = 0; n < 2; n++)
                        {
                            float num22 = 0f;
                            float num23 = 0f;
                            if (n == 1)
                            {
                                num22 = projectile.velocity.X * 0.5f;
                                num23 = projectile.velocity.Y * 0.5f;
                            }

                            Dust fire = Dust.NewDustDirect(new Vector2(projectile.position.X + 3f + num22, projectile.position.Y + 3f + num23) - projectile.velocity * 0.5f, projectile.width - 8, projectile.height - 8, DustID.Torch, 0f, 0f, 100);
                            fire.scale *= 2f + Main.rand.Next(10) * 0.1f;
                            fire.velocity *= 0.2f;
                            fire.noGravity = true;

                            Dust smoke = Dust.NewDustDirect(new Vector2(projectile.position.X + 3f + num22, projectile.position.Y + 3f + num23) - projectile.velocity * 0.5f, projectile.width - 8, projectile.height - 8, DustID.Smoke, 0f, 0f, 100, default(Color), 0.5f);
                            smoke.fadeIn = 1f + Main.rand.Next(5) * 0.1f;
                            smoke.velocity *= 0.05f;
                        }
                    }

                    if (projectile.velocity != Vector2.Zero)
                        projectile.rotation = (float)Math.Atan2(projectile.velocity.Y, projectile.velocity.X) + MathHelper.PiOver2;

                    return false;
                }

                else if (projectile.type == ProjectileID.SeedPlantera || projectile.type == ProjectileID.PoisonSeedPlantera)
                {
                    // For Plantera's shotgun spread.
                    // Make the seeds faster until they hit the intended velocity to avoid unfair hits after charges.
                    if (projectile.ai[2] > 0f)
                    {
                        if (projectile.velocity.Length() < projectile.ai[2])
                            projectile.velocity *= 1.012f;
                    }

                    projectile.frameCounter++;
                    if (projectile.frameCounter > 1)
                    {
                        projectile.frameCounter = 0;
                        projectile.frame++;

                        if (projectile.frame > 1)
                            projectile.frame = 0;
                    }

                    if (projectile.ai[1] == 0f)
                    {
                        projectile.ai[1] = 1f;
                        SoundEngine.PlaySound(SoundID.Item17, projectile.Center);
                    }

                    if (projectile.alpha > 0)
                        projectile.alpha -= 30;
                    if (projectile.alpha < 0)
                        projectile.alpha = 0;

                    projectile.ai[0] += 1f;
                    if (projectile.ai[0] >= 120f)
                    {
                        if (projectile.velocity.Length() < 18f)
                            projectile.velocity *= 1.01f;
                    }

                    projectile.tileCollide = projectile.ai[0] >= 300f;

                    if (projectile.timeLeft > 600)
                        projectile.timeLeft = 600;

                    projectile.rotation = (float)Math.Atan2(projectile.velocity.Y, projectile.velocity.X) + MathHelper.PiOver2;

                    return false;
                }

                else if (projectile.type == ProjectileID.ThornBall && projectile.ai[2] != 0)
                {
                    projectile.tileCollide = false;
                    if (projectile.alpha > 0)
                    {
                        projectile.alpha -= 30;
                        if (projectile.alpha < 0)
                            projectile.alpha = 0;
                    }

                    Point point = projectile.Center.ToTileCoordinates();
                    Tile tileSafely = Framing.GetTileSafely(point);
                    bool stickOnCollision = tileSafely.HasUnactuatedTile && Main.tileSolid[tileSafely.TileType];
                    if (stickOnCollision)
                    {
                        projectile.velocity = Vector2.Zero;
                        projectile.ai[1] += 1f;
                        float explodeGateValue = 600f;
                        if (projectile.ai[1] >= explodeGateValue)
                        {
                            if (projectile.owner == Main.myPlayer)
                            {
                                int totalProjectiles = death ? 12 : 8;
                                float radians = MathHelper.TwoPi / totalProjectiles;
                                int type = ModContent.ProjectileType<ThornBallSpike>();
                                float velocity = 1f;
                                Vector2 spinningPoint = new Vector2(0f, -velocity);
                                for (int k = 0; k < totalProjectiles; k++)
                                {
                                    Vector2 velocity2 = spinningPoint.RotatedBy(radians * k);
                                    Projectile.NewProjectile(projectile.GetSource_FromThis(), projectile.Center + Vector2.Normalize(velocity2) * 16f, velocity2, type, CalDamage.Child(projectile, PlanteraAI.ThornBallSpikeDamage), 0f, Main.myPlayer);
                                }
                            }

                            SoundEngine.PlaySound(SoundID.Item17, projectile.Center);

                            for (int i = 0; i < 8; i++)
                            {
                                int randomDustType = Main.rand.NextBool() ? 125 : 148;
                                Dust dust = Dust.NewDustDirect(projectile.position, projectile.width, projectile.height, randomDustType, 0f, 0f, 0, default, 2f);
                                dust.velocity *= 3f;
                                if (Main.rand.NextBool())
                                {
                                    dust.scale = 0.5f;
                                    dust.fadeIn = 1f + Main.rand.Next(10) * 0.1f;
                                }
                            }
                            for (int i = 0; i < 10; i++)
                            {
                                int randomDustType = Main.rand.NextBool() ? 125 : 148;
                                Dust dust = Dust.NewDustDirect(projectile.position, projectile.width, projectile.height, randomDustType, 0f, 0f, 0, default, 3f);
                                dust.noGravity = true;
                                dust.velocity *= 5f;
                                dust = Dust.NewDustDirect(projectile.position, projectile.width, projectile.height, randomDustType, 0f, 0f, 0, default, 2f);
                                dust.velocity *= 2f;
                            }

                            projectile.Kill();
                        }
                    }
                    else
                    {
                        int closestPlayer = Player.FindClosest(projectile.Center, 1, 1);
                        float homingSpeed = 7.5f + Vector2.Distance(Main.player[closestPlayer].Center, projectile.Center) * 0.01f;
                        Vector2 homingVelocity = Vector2.Normalize(Main.player[closestPlayer].Center - projectile.Center) * homingSpeed;
                        int inertia = 200;
                        projectile.velocity.X = (projectile.velocity.X * (inertia - 1) + homingVelocity.X) / inertia;

                        if (projectile.velocity.Length() > 16f)
                        {
                            projectile.velocity.Normalize();
                            projectile.velocity *= 16f;
                        }

                        projectile.ai[0] += 1f;
                        if (projectile.ai[0] > 15f)
                            projectile.velocity.Y += 0.1f;

                        projectile.rotation += projectile.velocity.X * 0.05f;

                        if (projectile.velocity.Y > 16f)
                            projectile.velocity.Y = 16f;
                    }

                    return false;
                }

                else if (projectile.type == ProjectileID.AncientDoomProjectile)
                {
                    if (projectile.velocity.Length() < 6f)
                        projectile.velocity *= 1.005f;
                }

                else if (projectile.type == ProjectileID.CultistBossIceMist)
                {
                    if (projectile.localAI[1] == 0f)
                    {
                        projectile.localAI[1] = 1f;
                        SoundEngine.PlaySound(SoundID.Item120, projectile.Center);
                    }

                    projectile.ai[0] += 1f;

                    // Main projectile
                    float duration = 300f;
                    if (projectile.ai[1] == 1f)
                    {
                        if (projectile.ai[0] >= duration - 20f)
                            projectile.alpha += 10;
                        else
                            projectile.alpha -= 10;

                        if (projectile.alpha < 0)
                            projectile.alpha = 0;
                        if (projectile.alpha > 255)
                            projectile.alpha = 255;

                        if (projectile.ai[0] >= duration)
                        {
                            projectile.Kill();
                            return false;
                        }

                        int num103 = Player.FindClosest(projectile.Center, 1, 1);
                        Vector2 vector11 = Main.player[num103].Center - projectile.Center;
                        float scaleFactor2 = projectile.velocity.Length();
                        vector11.Normalize();
                        if (vector11.HasNaNs())
                            vector11 = Vector2.Zero;
                        vector11 *= scaleFactor2;
                        projectile.velocity = (projectile.velocity * 20f + vector11) / 21f;
                        projectile.velocity.Normalize();
                        projectile.velocity *= scaleFactor2;
                        projectile.velocity *= 0.99f;


                        if (projectile.ai[0] % (death ? 20f : 30f) == 0f && Main.netMode != NetmodeID.MultiplayerClient)
                        {
                            Vector2 vector50 = projectile.rotation.ToRotationVector2();
                            Projectile.NewProjectile(projectile.GetSource_FromThis(), projectile.Center, vector50, projectile.type, projectile.damage, projectile.knockBack, projectile.owner);
                        }

                        projectile.rotation += MathHelper.Pi / 30f;

                        Lighting.AddLight(projectile.Center, 0.3f, 0.75f, 0.9f);

                        return false;
                    }

                    // Split projectiles
                    // MOST WACK ASS JANK FUCKING SHIT EVER
                    // WHAT THE FUCK
                    projectile.position -= projectile.velocity;

                    float splitProjectileDuration = duration - 255f;
                    if (projectile.ai[0] >= splitProjectileDuration - 5f)
                        projectile.alpha += 3;
                    else
                        projectile.alpha -= 40;

                    if (projectile.alpha < 0)
                        projectile.alpha = 0;
                    if (projectile.alpha > 255)
                        projectile.alpha = 255;

                    if (projectile.ai[0] >= splitProjectileDuration)
                    {
                        projectile.Kill();
                        return false;
                    }

                    Vector2 value39 = new Vector2(0f, -720f).RotatedBy(projectile.velocity.ToRotation());
                    float scaleFactor3 = projectile.ai[0] % splitProjectileDuration / splitProjectileDuration;
                    Vector2 spinningpoint13 = value39 * scaleFactor3;

                    for (int num724 = 0; num724 < 6; num724++)
                    {
                        Vector2 vector51 = projectile.Center + spinningpoint13.RotatedBy(num724 * MathHelper.TwoPi / 6f);

                        Lighting.AddLight(vector51, 0.3f, 0.75f, 0.9f);

                        for (int num725 = 0; num725 < 2; num725++)
                        {
                            Dust ice = Dust.NewDustDirect(vector51 + Utils.RandomVector2(Main.rand, -8f, 8f) / 2f, 8, 8, DustID.NorthPole, 0f, 0f, 100, Color.Transparent);
                            ice.noGravity = true;
                        }
                    }

                    return false;
                }

                // Change the stupid homing eyes
                else if (projectile.type == ProjectileID.PhantasmalEye)
                {
                    projectile.alpha -= 40;
                    if (projectile.alpha < 0)
                        projectile.alpha = 0;

                    if (projectile.ai[0] == 0f)
                    {
                        projectile.localAI[0] += 1f;
                        if (projectile.localAI[0] >= 45f)
                        {
                            projectile.localAI[0] = 0f;
                            projectile.ai[0] = 1f;
                            projectile.ai[1] = 0f - projectile.ai[1];
                            projectile.netUpdate = true;
                        }

                        projectile.velocity.X = projectile.velocity.RotatedBy(projectile.ai[1]).X;
                        projectile.velocity.X = MathHelper.Clamp(projectile.velocity.X, -6f, 6f);
                        projectile.velocity.Y -= 0.08f;

                        if (projectile.velocity.Y > 0f)
                            projectile.velocity.Y -= 0.2f;
                        if (projectile.velocity.Y < -7f)
                            projectile.velocity.Y = -7f;
                    }
                    else if (projectile.ai[0] == 1f)
                    {
                        projectile.localAI[0] += 1f;
                        if (projectile.localAI[0] >= 90f)
                        {
                            projectile.localAI[0] = 0f;
                            projectile.ai[0] = 2f;
                            projectile.ai[1] = Player.FindClosest(projectile.position, projectile.width, projectile.height);
                            projectile.netUpdate = true;
                        }

                        projectile.velocity.X = projectile.velocity.RotatedBy(projectile.ai[1]).X;
                        projectile.velocity.X = MathHelper.Clamp(projectile.velocity.X, -6f, 6f);
                        projectile.velocity.Y -= 0.08f;

                        if (projectile.velocity.Y > 0f)
                            projectile.velocity.Y -= 0.2f;
                        if (projectile.velocity.Y < -7f)
                            projectile.velocity.Y = -7f;
                    }
                    else if (projectile.ai[0] == 2f)
                    {
                        projectile.localAI[0] += 1f;
                        if (projectile.localAI[0] >= 45f)
                        {
                            projectile.localAI[0] = 0f;
                            projectile.ai[0] = 3f;
                            projectile.netUpdate = true;
                        }

                        Vector2 value23 = Main.player[(int)projectile.ai[1]].Center - projectile.Center;
                        value23.Normalize();
                        value23 *= 12f;
                        value23 = Vector2.Lerp(projectile.velocity, value23, 0.6f);

                        float num675 = 0.4f;
                        if (projectile.velocity.X < value23.X)
                        {
                            projectile.velocity.X += num675;
                            if (projectile.velocity.X < 0f && value23.X > 0f)
                                projectile.velocity.X += num675;
                        }
                        else if (projectile.velocity.X > value23.X)
                        {
                            projectile.velocity.X -= num675;
                            if (projectile.velocity.X > 0f && value23.X < 0f)
                                projectile.velocity.X -= num675;
                        }
                        if (projectile.velocity.Y < value23.Y)
                        {
                            projectile.velocity.Y += num675;
                            if (projectile.velocity.Y < 0f && value23.Y > 0f)
                                projectile.velocity.Y += num675;
                        }
                        else if (projectile.velocity.Y > value23.Y)
                        {
                            projectile.velocity.Y -= num675;
                            if (projectile.velocity.Y > 0f && value23.Y < 0f)
                                projectile.velocity.Y -= num675;
                        }
                    }
                    else if (projectile.ai[0] == 3f)
                    {
                        Vector2 value23 = Main.player[(int)projectile.ai[1]].Center - projectile.Center;
                        if (value23.Length() < 30f)
                        {
                            projectile.Kill();
                            return false;
                        }

                        float velocityLimit = (death ? 28f : 24f) / MathHelper.Clamp(projectile.ai[2] * 0.75f, 1f, 3f);
                        if (projectile.velocity.Length() < velocityLimit)
                            projectile.velocity *= 1.01f;
                    }

                    if (projectile.alpha < 40)
                    {
                        Dust dust = Dust.NewDustDirect(projectile.Center - Vector2.One * 5f, 10, 10, DustID.Vortex, (0f - projectile.velocity.X) / 3f, (0f - projectile.velocity.Y) / 3f, 150, Color.Transparent, 1.2f);
                        dust.noGravity = true;
                    }

                    projectile.rotation = projectile.velocity.ToRotation() + MathHelper.PiOver2;

                    return false;
                }

                // Moon Lord big eye spheres
                else if (projectile.type == ProjectileID.PhantasmalSphere && Main.npc[(int)projectile.ai[1]].type == NPCID.MoonLordHand)
                {
                    float velocityLimit = death ? 14f : 12f;
                    if (projectile.velocity.Length() < velocityLimit)
                        projectile.velocity *= 1.0075f;

                    return true;
                }

                // Moon Lord leech tongue
                else if (projectile.type == ProjectileID.MoonLeech)
                {
                    Vector2 value35 = new Vector2(0f, 216f);
                    projectile.alpha -= 15;
                    if (projectile.alpha < 0)
                        projectile.alpha = 0;

                    int num738 = (int)Math.Abs(projectile.ai[0]) - 1;
                    int num739 = (int)projectile.ai[1];
                    if (!Main.npc[num738].active || Main.npc[num738].type != NPCID.MoonLordHead)
                    {
                        projectile.Kill();
                        return false;
                    }

                    projectile.localAI[0]++;
                    if (projectile.localAI[0] >= 330f && projectile.ai[0] > 0f && Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        projectile.ai[0] *= -1f;
                        projectile.netUpdate = true;
                    }

                    if (Main.netMode != NetmodeID.MultiplayerClient && projectile.ai[0] > 0f && (!Main.player[(int)projectile.ai[1]].active || Main.player[(int)projectile.ai[1]].dead))
                    {
                        projectile.ai[0] *= -1f;
                        projectile.netUpdate = true;
                    }

                    projectile.rotation = (Main.npc[(int)Math.Abs(projectile.ai[0]) - 1].Center - Main.player[(int)projectile.ai[1]].Center + value35).ToRotation() + MathHelper.Pi / 2f;
                    if (projectile.ai[0] > 0f)
                    {
                        Vector2 value36 = Main.player[(int)projectile.ai[1]].Center - projectile.Center;
                        if (value36.X != 0f || value36.Y != 0f)
                            projectile.velocity = Vector2.Normalize(value36) * Math.Min(32f, value36.Length());
                        else
                            projectile.velocity = Vector2.Zero;

                        if (value36.Length() < 40f && projectile.localAI[1] == 0f)
                        {
                            projectile.localAI[1] = 1f;
                            int timeToAdd = 840;
                            if (Main.expertMode)
                                timeToAdd = 960;

                            if (!Main.player[num739].creativeGodMode)
                                Main.player[num739].AddBuff(BuffID.MoonLeech, timeToAdd);
                        }
                    }
                    else
                    {
                        Vector2 value37 = Main.npc[(int)Math.Abs(projectile.ai[0]) - 1].Center - projectile.Center + value35;
                        if (value37.X != 0f || value37.Y != 0f)
                            projectile.velocity = Vector2.Normalize(value37) * Math.Min(32f, value37.Length());
                        else
                            projectile.velocity = Vector2.Zero;

                        if (value37.Length() < 40f)
                            projectile.Kill();
                    }

                    return false;
                }

                // Moon Lord Deathray
                else if (projectile.type == ProjectileID.PhantasmalDeathray)
                {
                    if (Main.npc[(int)projectile.ai[1]].type == NPCID.MoonLordHead)
                    {
                        Vector2? vector78 = null;

                        if (projectile.velocity.HasNaNs() || projectile.velocity == Vector2.Zero)
                            projectile.velocity = -Vector2.UnitY;

                        if (Main.npc[(int)projectile.ai[1]].active)
                        {
                            Vector2 value21 = new(27f, 59f);
                            Vector2 value22 = Utils.Vector2FromElipse(Main.npc[(int)projectile.ai[1]].localAI[0].ToRotationVector2(), value21 * Main.npc[(int)projectile.ai[1]].localAI[1]);
                            projectile.position = Main.npc[(int)projectile.ai[1]].Center + value22 - projectile.Size / 2f;
                        }

                        if (projectile.velocity.HasNaNs() || projectile.velocity == Vector2.Zero)
                            projectile.velocity = -Vector2.UnitY;

                        if (projectile.localAI[0] == 0f)
                            SoundEngine.PlaySound(SoundID.Zombie104, projectile.Center);

                        float num801 = 1f;
                        projectile.localAI[0] += 1f;
                        if (projectile.localAI[0] >= 180f)
                        {
                            projectile.Kill();
                            return false;
                        }

                        projectile.scale = (float)Math.Sin(projectile.localAI[0] * MathHelper.Pi / 180f) * 10f * num801;
                        if (projectile.scale > num801)
                            projectile.scale = num801;

                        float num804 = projectile.velocity.ToRotation();
                        num804 += projectile.ai[0];
                        projectile.rotation = num804 - MathHelper.PiOver2;
                        projectile.velocity = num804.ToRotationVector2();

                        float num805 = 3f;
                        float num806 = projectile.width;

                        Vector2 samplingPoint = projectile.Center;
                        if (vector78.HasValue)
                        {
                            samplingPoint = vector78.Value;
                        }

                        float[] array3 = new float[(int)num805];
                        Collision.LaserScan(samplingPoint, projectile.velocity, num806 * projectile.scale, 2400f, array3);
                        float num807 = 0f;
                        int num3;
                        for (int num808 = 0; num808 < array3.Length; num808 = num3 + 1)
                        {
                            num807 += array3[num808];
                            num3 = num808;
                        }
                        num807 /= num805;

                        // Fire laser through walls at max length if target cannot be seen
                        if (!Collision.CanHitLine(Main.npc[(int)projectile.ai[1]].Center, 1, 1, Main.player[Main.npc[(int)projectile.ai[1]].target].Center, 1, 1) &&
                            Main.npc[(int)projectile.ai[1]].Calamity().newAI[0] == 1f)
                        {
                            num807 = 2400f;
                        }

                        float amount = 0.5f;
                        projectile.localAI[1] = MathHelper.Lerp(projectile.localAI[1], num807, amount);

                        Vector2 vector79 = projectile.Center + projectile.velocity * (projectile.localAI[1] - 14f);
                        for (int num809 = 0; num809 < 2; num809 = num3 + 1)
                        {
                            float num810 = projectile.velocity.ToRotation() + ((Main.rand.NextBool(2)) ? -1f : 1f) * MathHelper.PiOver2;
                            float num811 = (float)Main.rand.NextDouble() * 2f + 2f;
                            Vector2 vector80 = new((float)Math.Cos(num810) * num811, (float)Math.Sin(num810) * num811);
                            Dust dust = Dust.NewDustDirect(vector79, 0, 0, DustID.Vortex, vector80.X, vector80.Y);
                            dust.noGravity = true;
                            dust.scale = 1.7f;
                            num3 = num809;
                        }

                        if (Main.rand.NextBool(5))
                        {
                            Vector2 value29 = projectile.velocity.RotatedBy(MathHelper.PiOver2) * ((float)Main.rand.NextDouble() - 0.5f) * projectile.width;
                            Dust smoke = Dust.NewDustDirect(vector79 + value29 - Vector2.One * 4f, 8, 8, DustID.Smoke, 0f, 0f, 100, default, 1.5f);
                            smoke.velocity *= 0.5f;
                            smoke.velocity.Y = -Math.Abs(smoke.velocity.Y);
                        }

                        DelegateMethods.v3_1 = new Vector3(0.3f, 0.65f, 0.7f);
                        Utils.PlotTileLine(projectile.Center, projectile.Center + projectile.velocity * projectile.localAI[1], projectile.width * projectile.scale, DelegateMethods.CastLight);

                        return false;
                    }
                }
            }

            return true;
        }

        public override void PostAI(Projectile projectile)
        {
            if (!Ported)
                return;
            if (projectile.type == ProjectileID.QueenBeeStinger)
                projectile.ai[0]--;

            if ((projectile.type == ProjectileID.EyeLaser || projectile.type == ProjectileID.DeathLaser) && projectile.ai[0] == 1f)
            {
                if (projectile.velocity.Length() < AcceleratingBossLaserVelocityCap)
                    projectile.velocity *= 1.0025f;
            }

            if (projectile.type == ProjectileID.Sharknado)
            {
                if (projectile.timeLeft > FishronCthulhunadoTotalDuration - FishronTornadoTimeBeforeDealingDamage)
                {
                    if (projectile.alpha < 200)
                        projectile.alpha = 200;
                    if (projectile.alpha > 220)
                        projectile.alpha = 220;
                }
            }

            if (projectile.type == ProjectileID.HallowBossLastingRainbow && (CalamityWorld.revenge || BossRushEvent.BossRushActive))
            {
                int spreadOutTime = 90;
                if (projectile.timeLeft > EmpressLastingRainbowTotalDuration - spreadOutTime)
                    projectile.velocity *= 1.015525f;
            }

            CalamityWorld.Current = null;
        }

        public override bool? CanDamage(Projectile projectile)
        {
            if (!Ported)
                return null;

            bool death = Death;

            switch (projectile.type)
            {
                // Rev+ Deerclops ice spikes can only deal damage while they're not fading out
                case ProjectileID.DeerclopsIceSpike:
                    if (CalamityWorld.revenge || BossRushEvent.BossRushActive)
                    {
                        float fadeInTime = 25f;
                        float fadeOutGateValue = death ? 90f : 65f;
                        return (projectile.ai[0] >= fadeInTime && projectile.ai[0] < fadeOutGateValue);
                    }
                    break;

                // Rev+ Deerclops rubble doesn't deal damage while it's not flying upwards
                case ProjectileID.DeerclopsRangedProjectile:
                    if (CalamityWorld.revenge || BossRushEvent.BossRushActive)
                        return projectile.ai[0] > projectile.ai[2];
                    break;

                // Additional slams in the Death Mode shockwave have a delay before expanding and dealing damage
                case ProjectileID.QueenSlimeSmash:
                    if (death)
                        return projectile.ai[0] > 0f;
                    break;

                // Duke Fishron tornadoes deal no damage for 1 second after spawning
                case ProjectileID.Sharknado:
                    if (projectile.timeLeft > FishronSharknadoTotalDuration - FishronTornadoTimeBeforeDealingDamage)
                        return false;
                    break;

                case ProjectileID.Cthulunado:
                    if (projectile.timeLeft > FishronCthulhunadoTotalDuration - FishronTornadoTimeBeforeDealingDamage)
                        return false;
                    break;

                // Empress Rainbow Streaks deal no damage if they haven't started homing
                case ProjectileID.HallowBossRainbowStreak:
                    if (projectile.hostile)
                        return projectile.timeLeft <= EmpressRainbowStreakSpreadOutCutoff;
                    break;

                // Empress Lasting Rainbows deal no damage for 1 second after spawning
                case ProjectileID.HallowBossLastingRainbow:
                    if (projectile.timeLeft > EmpressLastingRainbowTotalDuration - EmpressLastingRainbowTimeBeforeDealingDamage)
                        return false;
                    break;

                default:
                    break;
            }
            return null;
        }

        public override bool CanHitPlayer(Projectile projectile, Player target) => !Ported || projectile.type != ProjectileID.CultistBossLightningOrb;

        public override bool PreKill(Projectile projectile, int timeLeft)
        {
            if (!Ported)
                return true;
            bool revQueenBeeBeeHive = projectile.type == ProjectileID.BeeHive && (CalamityWorld.revenge || BossRushEvent.BossRushActive) && (projectile.ai[2] == 1f || Death);

            if (revQueenBeeBeeHive)
            {
                SoundEngine.PlaySound(SoundID.NPCDeath1, projectile.Center);
                for (int num573 = 0; num573 < 30; num573++)
                {
                    int num574 = Dust.NewDust(projectile.position, projectile.width, projectile.height, DustID.t_Honey);
                    if (Main.rand.NextBool())
                    {
                        Dust dust2 = Main.dust[num574];
                        dust2.scale *= 1.4f;
                    }

                    projectile.velocity *= 1.9f;
                }
            }

            if (projectile.owner == Main.myPlayer)
            {
                if (revQueenBeeBeeHive)
                {
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        int beeAmt = Main.rand.Next(2, 5 + 1);
                        int totalBeesAlive = NPC.CountNPCS(NPCID.Bee) + NPC.CountNPCS(NPCID.BeeSmall);
                        int finalBeeAmtToSpawn = NPC.AnyNPCs(NPCID.QueenBee) ? Math.Min(beeAmt, (Death ? 9 : 15) - totalBeesAlive) : NPC.GetAvailableAmountOfNPCsToSpawnUpToSlot(beeAmt);
                        for (int i = 0; i < finalBeeAmtToSpawn; i++)
                        {
                            int beeType = Main.rand.NextBool() ? NPCID.Bee : NPCID.BeeSmall;
                            if (Death || BossRushEvent.BossRushActive)
                            {
                                switch (Main.rand.Next(12))
                                {
                                    default:
                                    case 0:
                                    case 1:
                                    case 2:
                                    case 3:
                                    case 4:
                                    case 5:
                                        break;

                                    case 6:
                                    case 7:
                                    case 8:
                                        beeType = NPCID.LittleHornetHoney;
                                        break;

                                    case 9:
                                    case 10:
                                        beeType = NPCID.HornetHoney;
                                        break;

                                    case 11:
                                        beeType = NPCID.BigHornetHoney;
                                        break;
                                }
                            }

                            int beeSpawn = NPC.NewNPC(projectile.GetSource_FromThis(), (int)projectile.Center.X, (int)projectile.Center.Y, beeType, 1);
                            Main.npc[beeSpawn].velocity.X = (float)Main.rand.Next(-200, 201) * 0.002f;
                            Main.npc[beeSpawn].velocity.Y = (float)Main.rand.Next(-200, 201) * 0.002f;
                            Main.npc[beeSpawn].ai[3] = 1f;
                            Main.npc[beeSpawn].timeLeft = 600;
                            Main.npc[beeSpawn].netUpdate = true;
                        }
                    }

                    if (Main.netMode != NetmodeID.SinglePlayer)
                        NetMessage.SendData(MessageID.KillProjectile, -1, -1, null, projectile.identity, projectile.owner);
                }
            }

            if (revQueenBeeBeeHive)
                projectile.active = false;
            return !revQueenBeeBeeHive;
        }

        public override Color? GetAlpha(Projectile projectile, Color lightColor)
        {
            if (!Ported)
                return null;
            if (projectile.type == ProjectileID.Skull && (projectile.ai[0] == -1f || projectile.ai[0] == -3f))
            {
                float homingTime = Death ? 105f : 90f;
                if (projectile.ai[0] == -3f)
                    homingTime += 60f;

                return projectile.ai[1] >= homingTime ? new Color(184, 140, 255, projectile.alpha) : new Color(255, 255, 255, (int)Utils.WrappedLerp(0f, 255f, (float)(projectile.timeLeft % 40) / 40f));
            }

            if (projectile.type == ProjectileID.ThornBall)
            {
                float startWarningColorGateValue = 420f;
                float timeToReachFullIntensity = 180f;
                float timeToReachThornExplosion = startWarningColorGateValue + timeToReachFullIntensity;
                Color initialColor = lightColor;
                Color finalColor = Color.Lerp(new Color(125, 75, 75), Color.Red, (float)Math.Abs(Math.Sin((projectile.ai[1] - startWarningColorGateValue) * (MathHelper.Pi / 45))));
                finalColor.A = (byte)(255 - projectile.alpha);
                if (projectile.ai[1] > startWarningColorGateValue)
                {
                    float colorTransitionRatio = (projectile.ai[1] - startWarningColorGateValue) / timeToReachFullIntensity;
                    Color dehydratedColor = Color.Lerp(initialColor, finalColor, colorTransitionRatio);
                    return dehydratedColor;
                }
                else
                    return initialColor;
            }

            return null;
        }

        public override bool PreDraw(Projectile projectile, ref Color lightColor)
        {
            if (!Ported)
                return true;
            // The red lasers of the mechanical bosses and the Probes, and the Creepers' blood shots.
            if (projectile.type is ProjectileID.DeathLaser or ProjectileID.PinkLaser)
            {
                BossArt.Laser(projectile, BossArt.LaserRed, projectile.type == ProjectileID.PinkLaser ? 0.85f : 1.15f);
                return false;
            }

            if (projectile.type == ProjectileID.BloodShot)
            {
                BossArt.Draw(BossArt.BloodShot, projectile.Center - Main.screenPosition, Color.White, projectile.velocity.ToRotation() + MathHelper.PiOver2, projectile.scale);
                return false;
            }

            if (projectile.type == ProjectileID.DeerclopsIceSpike && (CalamityWorld.revenge || BossRushEvent.BossRushActive))
            {
                bool death = Death;

                Texture2D texture = TextureAssets.Projectile[projectile.type].Value;
                Rectangle value26 = texture.Frame(1, 5, 0, projectile.frame);
                Vector2 origin12 = new Vector2(16f, value26.Height / 2);
                Color alpha5 = projectile.GetAlpha(lightColor);
                Vector2 vector39 = new Vector2(projectile.scale);
                float fadeOutGateValue = death ? 90f : 65f;
                float killGateValue = death ? 100f : 75f;
                float lerpValue5 = Utils.GetLerpValue(killGateValue, killGateValue - 50f, projectile.ai[0], clamped: true);
                vector39.Y *= lerpValue5;
                Vector4 vector40 = lightColor.ToVector4();
                Vector4 vector41 = new Color(67, 17, 17).ToVector4();
                vector41 *= vector40;

                SpriteEffects spriteEffects = SpriteEffects.None;
                if (projectile.spriteDirection == -1)
                    spriteEffects = SpriteEffects.FlipHorizontally;

                Main.EntitySpriteDraw(TextureAssets.Extra[ExtrasID.SharpTears].Value, projectile.Center - Main.screenPosition + new Vector2(0f, projectile.gfxOffY) - projectile.velocity * projectile.scale * 0.5f, null, projectile.GetAlpha(new Color(vector41.X, vector41.Y, vector41.Z, vector41.W)), projectile.rotation + MathHelper.PiOver2, TextureAssets.Extra[ExtrasID.SharpTears].Value.Size() / 2f, projectile.scale * 0.9f, spriteEffects);
                Color color49 = projectile.GetAlpha(Color.White) * Utils.Remap(projectile.ai[0], 0f, killGateValue, 0.5f, 0f);
                color49.A = 0;

                for (int i = 0; i < 4; i++)
                    Main.EntitySpriteDraw(texture, projectile.Center - Main.screenPosition + new Vector2(0f, projectile.gfxOffY) + projectile.rotation.ToRotationVector2().RotatedBy(MathHelper.PiOver2 * (float)i) * 2f * vector39, value26, color49, projectile.rotation, origin12, vector39, spriteEffects);

                Main.EntitySpriteDraw(texture, projectile.Center - Main.screenPosition + new Vector2(0f, projectile.gfxOffY), value26, alpha5, projectile.rotation, origin12, vector39, spriteEffects);

                return false;
            }

            if (projectile.type == ProjectileID.Skull && projectile.ai[0] == -2f)
            {
                Main.instance.LoadProjectile(ProjectileID.BoneGloveProj);
                Texture2D crossbone = TextureAssets.Projectile[ProjectileID.BoneGloveProj].Value;

                Main.spriteBatch.Draw(crossbone, projectile.Center - Main.screenPosition, null, projectile.GetAlpha(lightColor), projectile.rotation, crossbone.Size() / 2f, projectile.scale, projectile.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
                return false;
            }

            return true;
        }
    }
}
