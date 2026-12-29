using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>Effects and unlock counters for the abilities added on 18 Dec (Heroics, Last Man Standing, Enmity,
	/// Low Profile, Exploit Weakness, Spare Hand, Attunement and the boss-farm abilities).</summary>
	public class MoreAbilitiesPlayer : ModPlayer
	{
		private AbilityPlayer AP => Player.GetModPlayer<AbilityPlayer>();
		private bool Has(AbilityId id) => AP.Has(id);

		// Last Man Standing
		private int lmsStacks, lmsTimer;
		private readonly bool[] wasDead = new bool[Main.maxPlayers];
		// Last-alive boss tracking (client side, multiplayer)
		private int trackedBoss = -1, trackedBossType;
		private bool lastAliveDuringBoss;

		public const int LmsTicks = 6 * 60;

		public override void PostUpdateMiscEffects()
		{
			if (Has(AbilityId.Heroics) && Player.statLife < Player.statLifeMax2 * 0.3f)
			{
				Player.statDefense += 8;
				Player.endurance += 0.06f;
			}
			if (lmsTimer > 0 && lmsStacks > 0 && Main.netMode != NetmodeID.SinglePlayer)
			{
				Player.GetDamage(DamageClass.Generic) += 0.08f * lmsStacks;
				Player.statDefense += 6 * lmsStacks;
				Player.endurance += 0.05f * lmsStacks;
			}
			if (Has(AbilityId.Enmity)) Player.aggro += 600;
			if (Has(AbilityId.LowProfile)) Player.aggro -= 250;
			if (Has(AbilityId.Tidecaller))
			{
				Player.accFlipper = true;
				Player.breathMax = (int)(Player.breathMax * 1.3f);
				Player.fishingSkill += 10;
			}
			if (Has(AbilityId.Ironhide))
				Player.statDefense += 5;
			if (Has(AbilityId.Borer))
				Player.pickSpeed *= 0.8f;
			if (Has(AbilityId.WatchfulEye))
			{
				Player.nightVision = true;
				Player.detectCreature = true;
				Player.findTreasure = true;
			}
			if (Has(AbilityId.Stoneskin))
				Player.endurance += 0.04f;
			if (Has(AbilityId.Attunement))
				Attune();

			// Damar: without Scan you learn nothing about enemies beyond their name, even from vanilla info gear
			// (Lifeform Analyzer, Radar, Tally Counter).
			if (Player.whoAmI == Main.myPlayer && !Has(AbilityId.Scan))
			{
				Player.accCritterGuide = false;
				Player.accThirdEye = false;
				Player.accJarOfSouls = false;
			}
		}

		/// <summary>Attunement: exactly one bonus for the biome you're in (most specific biome wins).</summary>
		private void Attune()
		{
			Player p = Player;
			if (p.ZoneUnderworldHeight) { p.lavaImmune = true; p.fireWalk = true; }                 // Underworld: lava and fire immunity
			else if (p.ZoneDungeon) p.statDefense += 6;                                               // Dungeon: +6 defense
			else if (p.ZoneLihzhardTemple) p.endurance += 0.05f;                                      // Temple: +5% damage reduction
			else if (p.ZoneGlowshroom) p.lifeRegen += 4;                                              // Mushroom: +2 life/s
			else if (p.ZoneSkyHeight) p.slowFall = true;                                              // Space: Featherfall
			else if (p.ZoneBeach) { p.gills = true; p.accFlipper = true; }                            // Ocean: Gills + Flipper
			else if (p.ZoneCorrupt || p.ZoneCrimson) p.GetDamage(DamageClass.Generic) += 0.06f;       // Evil: +6% damage
			else if (p.ZoneHallow) p.GetCritChance(DamageClass.Generic) += 5f;                        // Hallow: +5% crit
			else if (p.ZoneJungle) p.GetDamage(DamageClass.Summon) += 0.10f;                          // Jungle: +10% summon damage
			else if (p.ZoneSnow) { p.resistCold = true; p.buffImmune[BuffID.Frostburn] = true; p.buffImmune[BuffID.Chilled] = true; p.buffImmune[BuffID.Frozen] = true; } // Snow: Warmth
			else if (p.ZoneDesert || p.ZoneUndergroundDesert) p.moveSpeed += 0.12f;                   // Desert: +12% move speed
			else if (p.ZoneRockLayerHeight || p.ZoneDirtLayerHeight) { p.findTreasure = true; Lighting.AddLight(p.Center, 0.5f, 0.45f, 0.3f); } // Caverns: Spelunker + a little light
			else p.lifeRegen += 2;                                                                    // Forest / surface: +1 life/s
		}

		public override void ModifyHurt(ref Player.HurtModifiers modifiers)
		{
			if (Has(AbilityId.Ironhide))
				modifiers.Knockback *= 0.5f;
		}

		public override void OnHurt(Player.HurtInfo info)
		{
			if (Player.whoAmI == Main.myPlayer)
				AP.Add("hitsTaken");
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			if (Has(AbilityId.ExploitWeakness) && HasDebuff(target))
			{
				modifiers.SourceDamage *= 1.05f;
				if (!modifiers.DamageType.CountsAsClass(DamageClass.Summon) && Main.rand.NextFloat() < 0.05f)
					modifiers.SetCrit();
			}
			if (Has(AbilityId.Slayer) && (NPCs.BossUtil.IsBoss(target) || NPCID.Sets.ShouldBeCountedAsBoss[target.type]))
				modifiers.SourceDamage *= 1.08f;
		}

		/// <summary>Kinds of counterweight the player has equipped, counted once a second.</summary>
		public int Counterweights;

		private static readonly int[] CounterweightItems =
		{
			ItemID.BlackCounterweight, ItemID.BlueCounterweight, ItemID.GreenCounterweight,
			ItemID.PurpleCounterweight, ItemID.RedCounterweight, ItemID.YellowCounterweight, ItemID.YoyoBag,
		};

		public override void PostUpdateEquips()
		{
			if (Player.whoAmI != Main.myPlayer && Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (!Has(AbilityId.Counterbalance))
			{
				Counterweights = 0;
				return;
			}
			if (Main.GameUpdateCount % 60 != 0)
				return;
			int count = 0;
			foreach (int id in CounterweightItems)
			{
				bool found = false;
				// Damar (19 Dec): only equipped accessories count (slots 3-9 and any modded accessory slots), not vanity.
				for (int i = 3; i < 10 && !found; i++)
					found = Player.armor[i].type == id && Player.IsItemSlotUnlockedAndUsable(i);
				var loader = LoaderManager.Get<AccessorySlotLoader>();
				var slots = Player.GetModPlayer<Terraria.ModLoader.Default.ModAccessorySlotPlayer>();
				for (int i = 0; i < slots.SlotCount && !found; i++)
					found = loader.ModdedIsItemSlotUnlockedAndUsable(i, Player) && loader.Get(i, Player).FunctionalItem.type == id;
				if (found)
					count++;
			}
			Counterweights = count;
		}

		public static bool IsYoyo(Projectile proj) => proj.aiStyle == ProjAIStyleID.Yoyo;

		public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (IsYoyo(proj) && Counterweights > 0 && Has(AbilityId.Counterbalance))
				modifiers.SourceDamage *= 1f + 0.015f * Counterweights;
		}

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Player.whoAmI == Main.myPlayer && IsYoyo(proj) && target.life <= 0 && !target.friendly && target.lifeMax > 5)
				AP.Add("yoyoKills");
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Player.whoAmI == Main.myPlayer && target.life <= 0 && !target.friendly && target.lifeMax > 5 && HasDebuff(target))
				AP.Add("debuffedKills");
		}

		private static bool HasDebuff(NPC npc)
		{
			for (int i = 0; i < NPC.maxBuffs; i++)
				if (npc.buffType[i] > 0 && npc.buffTime[i] > 0 && Main.debuff[npc.buffType[i]])
					return true;
			return false;
		}

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			if (lmsTimer > 0 && --lmsTimer == 0)
				lmsStacks = 0;
			// Multiplayer-only abilities can't stay equipped in single player.
			if (Main.netMode == NetmodeID.SinglePlayer && AP.Equipped.Remove(AbilityId.LastManStanding))
				lmsStacks = 0;
			if (Main.netMode != NetmodeID.MultiplayerClient)
				return;

			// Last Man Standing: another player within 50 tiles just died.
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player o = Main.player[i];
				bool dead = o.active && o.dead;
				if (i != Player.whoAmI && dead && !wasDead[i] && Has(AbilityId.LastManStanding) && !Player.dead
					&& o.DistanceSQ(Player.Center) < (50 * 16) * (50 * 16))
				{
					lmsStacks = Math.Min(3, lmsStacks + 1);
					lmsTimer = LmsTicks;
					CombatText.NewText(Player.getRect(), new Color(255, 90, 60), $"Last Man Standing x{lmsStacks}", true);
				}
				wasDead[i] = dead;
			}

			TrackLastAliveBoss();
		}

		/// <summary>Unlock for Last Man Standing: you are the only one of 2+ players still alive when the boss dies.</summary>
		private void TrackLastAliveBoss()
		{
			if (trackedBoss < 0)
			{
				for (int i = 0; i < Main.maxNPCs; i++)
					if (Main.npc[i].active && NPCs.BossUtil.IsBoss(Main.npc[i])) { trackedBoss = i; trackedBossType = Main.npc[i].type; lastAliveDuringBoss = false; break; }
				return;
			}
			NPC b = Main.npc[trackedBoss];
			int others = 0, othersAlive = 0;
			for (int i = 0; i < Main.maxPlayers; i++)
				if (i != Player.whoAmI && Main.player[i].active) { others++; if (!Main.player[i].dead) othersAlive++; }
			bool lastAlive = others > 0 && othersAlive == 0 && !Player.dead;

			if (b.active && b.type == trackedBossType)
			{
				// Must still be the last one alive when it dies.
				lastAliveDuringBoss = lastAlive;
				return;
			}
			// The boss is gone. It counts as beaten if its life ran out (not despawned).
			if (lastAliveDuringBoss && b.life <= 0)
				AP.Add("lastAliveBoss");
			trackedBoss = -1;
		}
	}

	/// <summary>Spare Hand: an extra accessory slot while the ability is equipped.</summary>
	public class SpareHandSlot : ModAccessorySlot
	{
		public override bool IsEnabled() => Player.active && AbilityPlayer.Has(Player, AbilityId.SpareHand);
		public override bool IsHidden() => !IsEnabled();
	}
}
