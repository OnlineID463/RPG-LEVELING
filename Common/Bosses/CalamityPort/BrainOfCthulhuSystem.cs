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
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Bosses.CalamityPort;

public class BrainOfCthulhuSystem : ModSystem
{
    internal static Asset<Texture2D> tendril;
    private static Texture2D tendrilGlow = null;
    private static Texture2D creeperGlow = null;


    internal static (int creeper, List<VerletSimulatedSegment> tendril, int reelInTimer)[] VerletTendrils;

    public override void OnModLoad()
    {
        if (!Main.dedServ)
            tendril = ModContent.Request<Texture2D>("Terraria/Images/Chain12", AssetRequestMode.ImmediateLoad);

    }

    internal static Texture2D GetTendrilGlow()
    {
        if (tendrilGlow == null)
        {
            var tex = new Texture2D(Main.graphics.GraphicsDevice, tendril.Value.Width, tendril.Value.Height);

            var BaseArray = new Color[tex.Width * tex.Height];
            var ColorArray = new Color[tex.Width * tex.Height];
            tendril.Value.GetData(BaseArray);
            for (var i = 0; i < BaseArray.Length; i++)
            {
                ColorArray[i] = new Color(255, 255, 255) * (((float)BaseArray[i].A) / 255f);
            }
            tex.SetData(ColorArray);
            tendrilGlow = tex;
        }

        return tendrilGlow;
    }

    internal static Texture2D GetCreeperGlow()
    {
        if (creeperGlow == null)
        {
            var tex = new Texture2D(Main.graphics.GraphicsDevice, TextureAssets.Npc[NPCID.Creeper].Value.Width, TextureAssets.Npc[NPCID.Creeper].Value.Height);

            var BaseArray = new Color[tex.Width * tex.Height];
            var ColorArray = new Color[tex.Width * tex.Height];
            TextureAssets.Npc[NPCID.Creeper].Value.GetData(BaseArray);
            for (var i = 0; i < BaseArray.Length; i++)
            {
                ColorArray[i] = new Color(255, 255, 255) * (((float)BaseArray[i].A) / 255f);
            }
            tex.SetData(ColorArray);
            creeperGlow = tex;
        }
        return creeperGlow;
    }

    public override void PostUpdateNPCs()
    {
        if (VerletTendrils is null)
            return;

        if (Main.netMode != NetmodeID.Server)
        {
            if (CalamityGlobalNPC.Brain != null && Main.npc[NPC.crimsonBoss].ai[0] <= (float)BrainOfCthulhuAI.BrainAIState.Phase2TransitionOpen)
            {
                bool shouldSpawnTendrilIfNeeded = Main.npc[NPC.crimsonBoss].ai[0] == (float)BrainOfCthulhuAI.BrainAIState.Stunned;

                //Handles sim for tendrils attached to creepers
                int index = 0;
                foreach (var member in VerletTendrils)
                {
                    NPC creeper = Main.npc[member.creeper];

                    Vector2 startPoint = Main.npc[NPC.crimsonBoss].Center + Main.npc[NPC.crimsonBoss].netOffset + Vector2.UnitY * 32;

                    float creeperRatio = index / (float)BrainOfCthulhuAI.GetBrainOfCthuluCreepersCountRevDeath();
                    if (index % 2 == 0)
                        startPoint += new Vector2(MathHelper.Lerp(-24, 0, creeperRatio), 0);
                    else
                        startPoint += new Vector2(MathHelper.Lerp(24, 0, creeperRatio), 0);

                    List<VerletSimulatedSegment> vTendril = VerletTendrils[index].tendril;

                    //Tendril's creeper is dead, dangle and reel in.
                    if (!creeper.active || creeper.type != NPCID.Creeper)
                    {
                        float reelInTime = 180;
                        VerletTendrils[index].reelInTimer++;

                        float reelRatio = CalamityUtils.CircInEasing(VerletTendrils[index].reelInTimer / reelInTime, 1);
                        float reelInSegementedRatio = reelRatio * 28;
                        float segmentRatio = MathF.Truncate(reelInSegementedRatio);

                        if (reelRatio >= 1 || VerletTendrils[index].tendril.Count <= 1)
                        {
                            VerletTendrils[index].tendril.Clear();
                            index++;
                            continue;
                        }

                        for(int i = 0; i < 28; i++)
                        {
                            var seg = vTendril[i];
                            
                            if (i <= reelInSegementedRatio)
                            {
                                seg.position = startPoint;
                                seg.oldPosition = startPoint;
                                seg.locked = true;
                                continue;
                            }

                            seg.position += Main.npc[NPC.crimsonBoss].velocity;
                            seg.oldPosition += Main.npc[NPC.crimsonBoss].velocity;

                            if (i == MathF.Ceiling(reelRatio))
                            {
                                seg.position = startPoint - (Vector2.UnitY * MathHelper.Lerp(0, 16, segmentRatio));
                            }
                            seg.locked = false;
                        }

                        if (reelRatio < 0.75f && Main.rand.NextBool(3))
                        {
                            Vector2 dir = (vTendril[^1].position - vTendril[^2].position).SafeNormalize(Vector2.UnitY);
                            BloodParticle p = new(vTendril[^2].position, dir.RotatedBy(Main.rand.NextFloat(-MathHelper.Pi / 10f, MathHelper.Pi / 10f)) * Main.rand.NextFloat(4f, 8f), 16, Main.rand.NextFloat(0.5f, 0.75f), Color.Red * 0.75f);
                            GeneralParticleHandler.SpawnParticle(p);
                        }

                        VerletSimulatedSegment.SimpleSimulation(vTendril, 16, 10, 1.5f);

                        index++;
                        continue;
                    }

                    VerletTendrils[index].reelInTimer = -1;

                    //Tendril is gone/getting reeled in, attach to newly spawned creeper.
                    if (vTendril.Count < 28 && shouldSpawnTendrilIfNeeded)
                    {
                        BrainOfCthulhuSystem.VerletTendrils[index] = new(creeper.whoAmI, [], -1);
                        for (int j = 0; j < 28; j++)
                            BrainOfCthulhuSystem.VerletTendrils[index].tendril.Add(new(creeper.Center));
                    }

                    Vector2 endPoint = creeper.Center + creeper.netOffset;
                    index++;

                    if (vTendril is null || vTendril.Count == 0)
                        continue;

                    vTendril[0].position = startPoint;
                    vTendril[0].locked = true;
                    vTendril[^1].position = endPoint;
                    vTendril[^1].locked = true;

                    VerletSimulatedSegment.SimpleSimulation(vTendril, 16, 10, 3);

                }
            }
        }
    }
}
