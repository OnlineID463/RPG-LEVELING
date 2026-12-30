using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>Abilities added 22 Dec (Damar): Blood Price, Overchannel, Adversity, Relentless, Overkill, War Band,
	/// Lucky Strike and Iron Will, plus their unlock counters.</summary>
	public class TradeoffAbilitiesPlayer : ModPlayer
	{
		private AbilityPlayer AP => Player.GetModPlayer<AbilityPlayer>();
		private bool Has(AbilityId id) => AP.Has(id);

		// Relentless
		private int relentlessStacks;
		private uint lastHitTick;
		private int streakHits;
		// Iron Will
		private int stillTicks;
		// Overkill: the target's life just before our hit
		private int overkillTarget = -1, overkillLifeBefore;

		// Stagger: each hit becomes a drain over 4 seconds
		private readonly System.Collections.Generic.List<float[]> drains = new();
		private float drainCarry;
		public const int StaggerTicks = 4 * 60;
		public const float StaggerSurcharge = 1.10f;
		public float StaggerLeft { get { float t = 0; foreach (var d in drains) t += d[0]; return t; } }

		public const int RelentlessMax = 8, AdversityMax = 3, WarBandMax = 3;

		public int RelentlessStacks => relentlessStacks;
		public bool IronWillActive => Has(AbilityId.IronWill) && stillTicks >= 60;

		/// <summary>Debuffs that don't count for Adversity: ones you give yourself or get from the world.</summary>
		private bool CountsForAdversity(int type, int time)
		{
			if (type <= 0 || time <= 0 || !Main.debuff[type])
				return false;
			switch (type)
			{
				case BuffID.PotionSickness: case BuffID.ManaSickness: case BuffID.Tipsy: case BuffID.ChaosState:
				case BuffID.Shimmer: case BuffID.Burning: case BuffID.Werewolf: case BuffID.Merfolk:
				case BuffID.WaterCandle: case BuffID.NoBuilding: case BuffID.Suffocation: case BuffID.ShadowCandle:
					return false;
				case BuffID.OnFire:
					return !Player.lavaWet; // lava sets you on fire
			}
			return true;
		}

		public int AdversityStacks()
		{
			int n = 0;
			for (int i = 0; i < Player.MaxBuffs && n < AdversityMax; i++)
				if (CountsForAdversity(Player.buffType[i], Player.buffTime[i]))
					n++;
			return n;
		}

		public int AlliesNear()
		{
			if (Main.netMode == NetmodeID.SinglePlayer)
				return 0;
			int n = 0;
			for (int i = 0; i < Main.maxPlayers && n < WarBandMax; i++)
			{
				Player other = Main.player[i];
				if (i == Player.whoAmI || !other.active || other.dead || (Player.team != 0 && other.team != Player.team) || other.DistanceSQ(Player.Center) > 640f * 640f)
					continue;
				n++;
			}
			return n;
		}

		/// <summary>Field Medic: allies within 40 tiles get 65% of a healing potion you drink (never you, and not
		/// Lifeline's emergency drink). Multiplayer only.</summary>
		public const float FieldMedicShare = 0.65f, FieldMedicRange = 640f;

		public static void SendPotionShare(Player drinker, int healLife)
		{
			int amount = (int)(healLife * FieldMedicShare);
			if (Main.netMode != NetmodeID.MultiplayerClient || amount <= 0)
				return;
			ModPacket p = ModContent.GetInstance<RPGLeveling>().GetPacket();
			p.Write((byte)RPGLeveling.MessageType.PotionShare);
			p.Write((byte)drinker.whoAmI);
			p.Write(amount);
			p.Send();
		}

		public static void ReceivePotionShare(int from, int amount)
		{
			Player me = Main.LocalPlayer;
			if (from < 0 || from >= Main.maxPlayers || from == me.whoAmI)
				return;
			Player drinker = Main.player[from];
			if (!drinker.active || me.dead || (drinker.team != 0 && me.team != drinker.team) || me.DistanceSQ(drinker.Center) > FieldMedicRange * FieldMedicRange)
				return;
			me.Heal(amount);
		}

		// ---------- People Person (Damar, 23 Dec) ----------
		public const int PeoplePersonMax = 5;
		public const float PeoplePersonRange = 640f; // 40 tiles
		private int townNear, townScanTick;

		/// <summary>Town NPCs (pets and town slimes included) within 40 tiles, up to 5. Counted twice a second.</summary>
		public int TownNPCsNear()
		{
			if (!Has(AbilityId.PeoplePerson))
				return 0;
			if (Main.GameUpdateCount - (uint)townScanTick >= 30 || townScanTick == 0)
			{
				townScanTick = (int)Main.GameUpdateCount;
				int n = 0;
				for (int i = 0; i < Main.maxNPCs && n < PeoplePersonMax; i++)
				{
					NPC npc = Main.npc[i];
					if (npc.active && npc.townNPC && npc.DistanceSQ(Player.Center) <= PeoplePersonRange * PeoplePersonRange)
						n++;
				}
				townNear = n;
			}
			return townNear;
		}

		public override void UpdateLifeRegen()
		{
			int n = TownNPCsNear();
			if (n > 0)
				Player.lifeRegen += n; // lifeRegen is half-HP per second
		}

		public override void PostUpdateMiscEffects()
		{
			int town = TownNPCsNear();
			if (town > 0)
				Player.GetDamage(DamageClass.Generic) += 0.01f * town;
			if (Has(AbilityId.BloodPrice))
			{
				Player.statLifeMax2 = Math.Max(20, (int)(Player.statLifeMax2 * 0.8f));
				Player.GetDamage(DamageClass.Generic) += 0.08f;
			}
			if (Has(AbilityId.Overchannel))
			{
				Player.statManaMax2 = Math.Max(20, (int)(Player.statManaMax2 * 0.7f));
				Player.GetDamage(DamageClass.Magic) += 0.10f;
			}
			if (Has(AbilityId.Adversity))
			{
				int n = AdversityStacks();
				Player.GetAttackSpeed(DamageClass.Generic) += 0.04f * n;
				Player.GetCritChance(DamageClass.Generic) += 3f * n;
			}
			if (Has(AbilityId.Relentless))
			{
				if (Main.GameUpdateCount - lastHitTick > 120)
					relentlessStacks = 0;
				Player.GetDamage(DamageClass.Generic) += 0.01f * relentlessStacks;
			}
			else
				relentlessStacks = 0;
			if (Has(AbilityId.WarBand))
				Player.GetDamage(DamageClass.Generic) += 0.02f * AlliesNear();

			bool still = Math.Abs(Player.velocity.X) < 0.05f && Player.velocity.Y == 0f;
			stillTicks = still ? Math.Min(stillTicks + 1, 600) : 0;
			if (IronWillActive)
			{
				Player.statDefense += 8;
				Player.endurance += 0.03f;
			}
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			overkillTarget = target.whoAmI;
			overkillLifeBefore = target.life;
			if (Has(AbilityId.LuckyStrike))
				modifiers.ModifyHitInfo += (ref NPC.HitInfo info) =>
				{
					if (info.Crit && Main.rand.NextFloat() < 0.04f)
					{
						info.Damage *= 2;
						Player.GetModPlayer<Secrets.SecretPlayer>().DoubleCritTick = Main.GameUpdateCount;
					}
				};
		}

		/// <summary>Relentless counts only your own weapon hits, not minions or sentries (Damar).</summary>
		private void WeaponHit()
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			uint now = Main.GameUpdateCount;
			if (now - lastHitTick <= 120)
				relentlessStacks = Math.Min(RelentlessMax, relentlessStacks + 1);
			else
				relentlessStacks = 0;
			lastHitTick = now;
			if (++streakHits >= 50)
			{
				AP.Add("streaks50");
				streakHits = 0;
			}
		}

		public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => WeaponHit();

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (proj.minion || proj.sentry || ProjectileID.Sets.MinionShot[proj.type] || ProjectileID.Sets.SentryShot[proj.type])
				return;
			WeaponHit();
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			if (target.life > 0 || target.immortal || target.friendly || target.lifeMax <= 5)
				return;
			int before = overkillTarget == target.whoAmI ? overkillLifeBefore : 0;
			overkillTarget = -1;
			if (before >= target.lifeMax)
				AP.Add("oneHitKills");
			if (Has(AbilityId.Overkill) && before > 0)
				Overkill(target, hit.Damage - before);
		}

		/// <summary>40% of the damage past the kill (counted up to half the enemy's max life) hits up to 2 enemies within
		/// 10 tiles. A plain strike: no crit, no lifesteal or on-hit effects, and it can't splash again.</summary>
		private void Overkill(NPC killed, int overflow)
		{
			overflow = Math.Min(overflow, killed.lifeMax / 2);
			int damage = (int)(overflow * 0.4f);
			if (damage < 1)
				return;
			int hits = 0;
			for (int pass = 0; pass < 2 && hits < 2; pass++)
			{
				NPC best = null;
				float bestDist = 160f * 160f;
				foreach (NPC n in Main.ActiveNPCs)
				{
					if (n.whoAmI == killed.whoAmI || n.friendly || n.townNPC || n.dontTakeDamage || n.immortal || n.lifeMax <= 5 || n.life <= 0
						|| (killed.realLife >= 0 && n.realLife == killed.realLife) || n.GetGlobalNPC<OverkillMark>().HitTick == Main.GameUpdateCount)
						continue;
					float d = n.DistanceSQ(killed.Center);
					if (d < bestDist) { bestDist = d; best = n; }
				}
				if (best == null)
					break;
				best.GetGlobalNPC<OverkillMark>().HitTick = Main.GameUpdateCount;
				best.SimpleStrikeNPC(damage, best.Center.X >= killed.Center.X ? 1 : -1, false, 0f, DamageClass.Default, false, 0f, true);
				hits++;
			}
		}

		/// <summary>The hit Stagger is about to spread out. Payback still counts all of it.</summary>
		public int Staggered;

		/// <summary>Stagger: the hit deals 1 now, and 110% of its damage drains over the next 4 seconds instead.
		/// Knockback, invincibility and the damage reduction cap all happen as normal first.</summary>
		public override void ModifyHurt(ref Player.HurtModifiers modifiers)
		{
			Staggered = 0;
			if (Player.whoAmI != Main.myPlayer || !Has(AbilityId.Stagger))
				return;
			modifiers.ModifyHurtInfo += (ref Player.HurtInfo info) =>
			{
				Staggered = 0;
				if (info.Damage <= 1)
					return;
				Staggered = info.Damage; // the drain starts in OnHurt, as a hit can still be dodged after this
				info.Damage = 1;
			};
		}

		public override void PostUpdate()
		{
			UpdateStagger();
			if (Player.whoAmI != Main.myPlayer)
				return;
			Item held = Player.HeldItem;
			if (Player.ItemAnimationJustStarted && held != null && held.damage > 0 && held.DamageType.CountsAsClass(DamageClass.Magic))
				AP.Add("magicUses");
		}

		private void UpdateStagger()
		{
			if (Player.whoAmI != Main.myPlayer || drains.Count == 0)
				return;
			if (Player.dead) { drains.Clear(); drainCarry = 0; return; }
			for (int i = drains.Count - 1; i >= 0; i--)
			{
				float take = Math.Min(drains[i][0], drains[i][1]);
				drains[i][0] -= take;
				drainCarry += take;
				if (drains[i][0] <= 0.001f)
					drains.RemoveAt(i);
			}
			int whole = (int)drainCarry;
			if (whole <= 0)
				return;
			drainCarry -= whole;
			Player.statLife -= whole;
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.PlayerLifeMana, -1, -1, null, Player.whoAmI);
			if (Player.statLife <= 0)
			{
				Player.statLife = 0;
				Player.KillMe(PlayerDeathReason.ByCustomReason(Terraria.Localization.NetworkText.FromLiteral(Player.name + " bled out.")), whole, 0);
				if (Player.statLife > 0 || !Player.dead)
					drains.Clear(); // Guts or similar saved you: the rest of the drain is gone
			}
		}

		public override void OnHurt(Player.HurtInfo info)
		{
			if (Staggered > 0)
			{
				float total = Staggered * StaggerSurcharge - 1f;
				drains.Add(new[] { total, total / StaggerTicks });
				Staggered = 0;
			}
			if (Player.whoAmI == Main.myPlayer)
				AP.Add("damageTaken", info.Damage);
			relentlessStacks = 0;
			streakHits = 0;
			if (Player.whoAmI == Main.myPlayer && stillTicks > 0)
				AP.Add("stillHits");
		}
	}

	/// <summary>Stops one Overkill splash hitting the same enemy twice in a tick.</summary>
	public class OverkillMark : GlobalNPC
	{
		public override bool InstancePerEntity => true;
		public uint HitTick;
	}
}
