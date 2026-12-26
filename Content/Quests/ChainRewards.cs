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
		public bool Purse, Charm;

		public override void ResetEffects() => Purse = Charm = false;

		public override void UpdateLifeRegen()
		{
			if (Charm && (Player.ZoneHallow || Player.ZonePurity))
				Player.lifeRegen += 4; // 2 life per second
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

	/// <summary>The Merchant's Lost Shipment.</summary>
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
