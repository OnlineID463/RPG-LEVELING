using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Content.Quests
{
	/// <summary>What the quest chain accessories do. Worn accessories are known to the server too, which drops the coins.</summary>
	public class ChainRewardsPlayer : ModPlayer
	{
		public bool Purse, Charm, Notes, Kit, Stein, Toolbelt, Totem, Scarf, Scissors, Ledger, Medallion, Booster, Glowcap, Uplink, Blessing, Stick, Collar, Cushion;
		/// <summary>Ticks left of standing near a Missing Masterpiece.</summary>
		public int NearPainting;
		public int DealerShots;
		private int uplinkHits, cushionCooldown, glowcapCooldown;

		public const int CushionSeconds = 20, BlessingTiles = 50;

		public override void ResetEffects() => Purse = Charm = Notes = Kit = Stein = Toolbelt = Totem = Scarf = Scissors = Ledger = Medallion = Booster
			= Glowcap = Uplink = Blessing = Stick = Collar = Cushion = false;

		/// <summary>The dead lose what they wore, so nothing here lingers on them.</summary>
		public override void UpdateDead() => ResetEffects();

		public override void PostUpdateMiscEffects()
		{
			if (NearPainting > 0) NearPainting--;
			if (glowcapCooldown > 0) glowcapCooldown--;
			if (cushionCooldown > 0 && --cushionCooldown == 0 && Cushion && Player.whoAmI == Main.myPlayer)
			{
				SoundEngine.PlaySound(SoundID.Item154 with { Volume = 0.5f }, Player.Center);
				for (int i = 0; i < 12; i++)
					Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.t_Slime, 0f, -1f, 150, new Color(80, 140, 255), 1.1f).noGravity = true;
			}
		}

		public override void PostUpdateEquips()
		{
			if (Stein && Player.HasBuff(BuffID.Tipsy))
			{
				Player.statDefense += 4; // what ale takes away
				Player.GetDamage(DamageClass.Summon) += 0.06f;
			}
			if (Medallion && (Player.wet || Player.ZoneBeach))
				Player.GetDamage(DamageClass.Generic) += 0.08f;
			if (Booster && Player.wingTimeMax > 0)
				Player.wingTimeMax = (int)(Player.wingTimeMax * 1.2f);
			if (Stick)
				Player.moveSpeed += 0.08f;
			if (Blessed)
				Player.statDefense += 4;
		}

		/// <summary>Wearing the Royal Blessing, or near a teammate who does. Two of them don't add up.</summary>
		private bool Blessed
		{
			get
			{
				if (Blessing) return true;
				if (Player.team == 0) return false;
				foreach (Player p in Main.ActivePlayers)
					if (p.whoAmI != Player.whoAmI && p.team == Player.team && !p.dead && p.Distance(Player.Center) < BlessingTiles * 16f
						&& p.GetModPlayer<ChainRewardsPlayer>().Blessing)
						return true;
				return false;
			}
		}

		public override void GetHealLife(Item item, bool quickHeal, ref int healValue)
		{
			if (Kit && item.potion)
				healValue = (int)(healValue * 1.15f);
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			if (Scissors)
				modifiers.CritDamage += 0.08f;
		}

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Totem && (proj.minion || proj.sentry || ProjectileID.Sets.MinionShot[proj.type] || ProjectileID.Sets.SentryShot[proj.type]))
				target.AddBuff(BuffID.Venom, 180);
			if (Uplink && proj.DamageType.CountsAsClass(DamageClass.Ranged) && proj.type != ModContent.ProjectileType<UplinkBolt>() && ++uplinkHits >= 8)
			{
				uplinkHits = 0;
				Vector2 from = target.Center + new Vector2(Main.rand.NextFloat(-120f, 120f), -640f);
				Projectile.NewProjectile(Player.GetSource_OnHit(target), from, (target.Center - from).SafeNormalize(Vector2.UnitY) * 26f,
					ModContent.ProjectileType<UplinkBolt>(), hit.SourceDamage, 2f, Player.whoAmI);
			}
		}

		private void SoftenDungeon(ref Player.HurtModifiers modifiers)
		{
			if (Scarf && Player.ZoneDungeon)
				modifiers.FinalDamage *= 0.9f;
		}

		public override void ModifyHitByNPC(NPC npc, ref Player.HurtModifiers modifiers) => SoftenDungeon(ref modifiers);
		public override void ModifyHitByProjectile(Projectile proj, ref Player.HurtModifiers modifiers) => SoftenDungeon(ref modifiers);

		public override void ModifyHurt(ref Player.HurtModifiers modifiers)
		{
			if (Cushion && cushionCooldown <= 0)
				modifiers.FinalDamage *= 0.75f;
		}

		public override void OnHurt(Player.HurtInfo info)
		{
			if (Cushion && cushionCooldown <= 0)
				cushionCooldown = CushionSeconds * 60;
			if (Glowcap && glowcapCooldown <= 0 && Player.whoAmI == Main.myPlayer)
			{
				glowcapCooldown = 60;
				for (int i = 0; i < 6; i++)
					Projectile.NewProjectile(Player.GetSource_OnHurt(info.DamageSource), Player.Center, (MathHelper.TwoPi * i / 6f).ToRotationVector2() * 5f,
						ModContent.ProjectileType<GlowcapSpore>(), 60, 3f, Player.whoAmI);
			}
		}

		public override void Load() => On_Player.DropCoins += KeepCoins;
		public override void Unload() => On_Player.DropCoins -= KeepCoins;

		private static long KeepCoins(On_Player.orig_DropCoins orig, Player self)
		{
			if (!self.GetModPlayer<ChainRewardsPlayer>().Ledger)
				return orig(self);
			self.lostCoins = 0;
			self.lostCoinString = "";
			return 0;
		}

		public override void UpdateLifeRegen()
		{
			if (Charm && (Player.ZoneHallow || Player.ZonePurity))
				Player.lifeRegen += 4; // 2 life per second
			if (NearPainting > 0)
				Player.lifeRegen += 2;
			if (Blessed)
				Player.lifeRegen += 2;
		}
	}

	public class ChainRewardsNPC : GlobalNPC
	{
		// The game counts the coins for the player closest to the enemy, right after this.
		public override bool PreKill(NPC npc)
		{
			if (npc.value > 0f && Main.player[Player.FindClosest(npc.position, npc.width, npc.height)].GetModPlayer<ChainRewardsPlayer>().Purse)
				npc.value *= 1.1f;
			return true;
		}
	}

	public class ChainRewardsItem : GlobalItem
	{
		public override bool ReforgePrice(Item item, ref int reforgePrice, ref bool canApplyDiscount)
		{
			if (Main.LocalPlayer.GetModPlayer<ChainRewardsPlayer>().Toolbelt)
				reforgePrice = (int)(reforgePrice * 0.85f);
			return true;
		}

		public override bool OnPickup(Item item, Player player)
		{
			if (item.type is ItemID.Heart or ItemID.CandyApple or ItemID.CandyCane && player.GetModPlayer<ChainRewardsPlayer>().Collar)
				player.Heal(10);
			return true;
		}
	}

	/// <summary>The Merchant's Lost Shipment until 0.2.131. No longer given; kept so one already earned still works.</summary>
	public class MerchantsPurse : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToAccessory(28, 28);
			Item.rare = ItemRarityID.Orange;
			Item.value = Item.sellPrice(gold: 2);
		}

		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ChainRewardsPlayer>().Purse = true;
	}

	/// <summary>The Dryad's Corruption.</summary>
	public class DryadsCharm : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToAccessory(24, 34);
			Item.rare = ItemRarityID.Pink;
			Item.value = Item.sellPrice(gold: 5);
		}

		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ChainRewardsPlayer>().Charm = true;
	}

	/// <summary>The Demolitionist's Big Bang.</summary>
	[AutoloadEquip(EquipType.Head)]
	public class PowderKegHat : ModItem
	{
		public override void SetStaticDefaults() => ArmorIDs.Head.Sets.DrawHatHair[Item.headSlot] = true;

		public override void SetDefaults()
		{
			Item.width = 24;
			Item.height = 26;
			Item.vanity = true;
			Item.rare = ItemRarityID.Orange;
			Item.value = Item.sellPrice(gold: 1);
		}
	}

	/// <summary>The Wizard's Lost Tome: throws pages that hang in the air, then fold themselves at the nearest enemy, twice.</summary>
	public class LostTome : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 28;
			Item.height = 32;
			Item.damage = 48;
			Item.DamageType = DamageClass.Magic;
			Item.mana = 14;
			Item.useTime = Item.useAnimation = 24;
			Item.useStyle = ItemUseStyleID.Shoot;
			Item.noMelee = true;
			Item.autoReuse = true;
			Item.knockBack = 4f;
			Item.shoot = ModContent.ProjectileType<LostPage>();
			Item.shootSpeed = 11f;
			Item.UseSound = SoundID.Item8;
			Item.rare = ItemRarityID.Yellow;
			Item.value = Item.sellPrice(gold: 10);
		}

		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			for (int i = -1; i <= 1; i++)
				Projectile.NewProjectile(source, position, velocity.RotatedBy(i * 0.28f) * (i == 0 ? 1.1f : 1f), type, damage, knockback, player.whoAmI);
			return false;
		}
	}

	public class LostPage : ModProjectile
	{
		private const int Hang = 24;
		private const float Reach = 700f, Speed = 19f;

		public override void SetStaticDefaults() => ProjectileID.Sets.CultistIsResistantTo[Type] = true;

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 14;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 2;
			Projectile.timeLeft = 210;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 20;
		}

		private ref float Timer => ref Projectile.ai[0];

		public override void AI()
		{
			Timer++;
			NPC target = Timer > Hang ? Closest() : null;
			if (target != null)
			{
				Vector2 want = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitY) * Speed;
				Projectile.velocity = Vector2.Lerp(Projectile.velocity, want, 0.16f);
				Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
			}
			else
			{
				Projectile.velocity *= 0.93f;
				Projectile.rotation += 0.06f + Projectile.velocity.X * 0.02f;
			}
			Lighting.AddLight(Projectile.Center, 0.15f, 0.4f, 0.45f);
			if (Main.rand.NextBool(4))
			{
				Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.IceTorch, -Projectile.velocity * 0.15f, 100, default, 1.1f);
				d.noGravity = true;
			}
		}

		private NPC Closest()
		{
			NPC best = null;
			float range = Reach;
			foreach (NPC n in Main.ActiveNPCs)
			{
				float dist = n.Distance(Projectile.Center);
				if (dist < range && n.CanBeChasedBy(Projectile) && Collision.CanHitLine(Projectile.Center, 1, 1, n.position, n.width, n.height))
				{
					best = n;
					range = dist;
				}
			}
			return best;
		}

		// After its first hit a page flutters off and dives again, a little weaker.
		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			Timer = 6;
			Projectile.damage = (int)(Projectile.damage * 0.7f);
			Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitY).RotatedByRandom(0.9f) * -9f;
			Projectile.netUpdate = true;
		}

		public override void OnKill(int timeLeft)
		{
			SoundEngine.PlaySound(SoundID.Grass with { Volume = 0.5f }, Projectile.Center);
			for (int i = 0; i < 8; i++)
				Dust.NewDustPerfect(Projectile.Center, DustID.IceTorch, Main.rand.NextVector2Circular(3f, 3f), 100, default, 1.2f).noGravity = true;
		}
	}
}
