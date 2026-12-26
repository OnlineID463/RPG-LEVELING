using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace RPGLeveling.Content.Quests
{
	// The rewards of the other 24 quest chains (Damar, 26 Dec). What the accessories do is in ChainRewardsPlayer.

	public abstract class ChainAccessory : ModItem
	{
		protected abstract (int Width, int Height, int Rare, int Gold) Look { get; }

		public override void SetDefaults()
		{
			Item.DefaultToAccessory(Look.Width, Look.Height);
			Item.rare = Look.Rare;
			Item.value = Item.sellPrice(gold: Look.Gold);
		}
	}

	/// <summary>The Guide's Bad Dream.</summary>
	public class GuidesNotes : ChainAccessory
	{
		protected override (int, int, int, int) Look => (28, 30, ItemRarityID.Orange, 2);
		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ChainRewardsPlayer>().Notes = true;
	}

	/// <summary>The Nurse's Night Shift.</summary>
	public class NursesKit : ChainAccessory
	{
		protected override (int, int, int, int) Look => (30, 26, ItemRarityID.Green, 2);
		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ChainRewardsPlayer>().Kit = true;
	}

	/// <summary>The Last Cask of Etheria.</summary>
	public class EtherianStein : ChainAccessory
	{
		protected override (int, int, int, int) Look => (28, 30, ItemRarityID.Pink, 4);
		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ChainRewardsPlayer>().Stein = true;
	}

	/// <summary>The Tinkerer's Last Reforge.</summary>
	public class GoblinToolbelt : ChainAccessory
	{
		protected override (int, int, int, int) Look => (32, 24, ItemRarityID.LightRed, 4);
		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ChainRewardsPlayer>().Toolbelt = true;
	}

	/// <summary>The Silent Totem.</summary>
	public class SilentTotem : ChainAccessory
	{
		protected override (int, int, int, int) Look => (22, 34, ItemRarityID.Lime, 6);
		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ChainRewardsPlayer>().Totem = true;
	}

	/// <summary>The Old Man's Curse.</summary>
	public class ClothiersScarf : ChainAccessory
	{
		protected override (int, int, int, int) Look => (28, 30, ItemRarityID.Orange, 3);
		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ChainRewardsPlayer>().Scarf = true;
	}

	/// <summary>A Cut Above.</summary>
	public class StylistsScissors : ChainAccessory
	{
		protected override (int, int, int, int) Look => (28, 30, ItemRarityID.LightRed, 4);
		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ChainRewardsPlayer>().Scissors = true;
	}

	/// <summary>The Unpaid Bill.</summary>
	public class TaxLedger : ChainAccessory
	{
		protected override (int, int, int, int) Look => (28, 30, ItemRarityID.Pink, 5);
		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ChainRewardsPlayer>().Ledger = true;
	}

	/// <summary>The Captain's Lost Medal.</summary>
	public class CaptainsMedallion : ChainAccessory
	{
		protected override (int, int, int, int) Look => (26, 32, ItemRarityID.LightRed, 5);
		public override void UpdateAccessory(Player player, bool hideVisual)
		{
			player.GetModPlayer<ChainRewardsPlayer>().Medallion = true;
			player.accFlipper = true;
			player.ignoreWater = true;
		}
	}

	/// <summary>The First Clockwork Flight.</summary>
	public class ClockworkBooster : ChainAccessory
	{
		protected override (int, int, int, int) Look => (30, 30, ItemRarityID.Yellow, 8);
		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ChainRewardsPlayer>().Booster = true;
	}

	/// <summary>The Truffle's Secret Garden.</summary>
	public class GlowcapCharm : ChainAccessory
	{
		protected override (int, int, int, int) Look => (26, 30, ItemRarityID.Pink, 5);
		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ChainRewardsPlayer>().Glowcap = true;
	}

	/// <summary>Signal Lost.</summary>
	public class TargetingUplink : ChainAccessory
	{
		protected override (int, int, int, int) Look => (28, 32, ItemRarityID.Yellow, 9);
		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ChainRewardsPlayer>().Uplink = true;
	}

	/// <summary>The Royal Garden Party.</summary>
	public class RoyalBlessing : ChainAccessory
	{
		protected override (int, int, int, int) Look => (30, 26, ItemRarityID.Yellow, 9);
		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ChainRewardsPlayer>().Blessing = true;
	}

	/// <summary>The Long Road Home.</summary>
	public class TravellersStick : ChainAccessory
	{
		protected override (int, int, int, int) Look => (24, 34, ItemRarityID.Orange, 3);
		public override void UpdateAccessory(Player player, bool hideVisual)
		{
			player.GetModPlayer<ChainRewardsPlayer>().Stick = true;
			player.noFallDmg = true;
		}
	}

	/// <summary>The Buried Treasure.</summary>
	public class OldCollar : ChainAccessory
	{
		protected override (int, int, int, int) Look => (28, 26, ItemRarityID.Orange, 2);
		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ChainRewardsPlayer>().Collar = true;
	}

	/// <summary>The Slime Who Would Be King.</summary>
	public class GelCushion : ChainAccessory
	{
		protected override (int, int, int, int) Look => (30, 24, ItemRarityID.LightRed, 4);
		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ChainRewardsPlayer>().Cushion = true;
	}

	/// <summary>The Perfect Colour: teal running into gold.</summary>
	public class PerfectDye : ModItem
	{
		public override void SetStaticDefaults()
		{
			if (!Main.dedServ)
				GameShaders.Armor.BindShader(Type, new ArmorShaderData(Main.PixelShaderRef, "ArmorColoredGradient"))
					.UseColor(0.1f, 0.95f, 0.85f).UseSecondaryColor(1f, 0.75f, 0.15f);
			Item.ResearchUnlockCount = 3;
		}

		public override void SetDefaults()
		{
			int dye = Item.dye; // set from the shader above, and lost in the copy
			Item.CloneDefaults(ItemID.GelDye);
			Item.dye = dye;
			Item.rare = ItemRarityID.Pink;
		}
	}

	/// <summary>The Missing Masterpiece: a painting that heals whoever stands near it, slowly.</summary>
	public class MissingMasterpiece : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<MissingMasterpieceTile>());
			Item.width = Item.height = 32;
			Item.rare = ItemRarityID.Orange;
			Item.value = Item.sellPrice(gold: 2);
		}
	}

	public class MissingMasterpieceTile : ModTile
	{
		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileLavaDeath[Type] = true;
			TileID.Sets.FramesOnKillWall[Type] = true;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style3x3Wall);
			TileObjectData.addTile(Type);
			DustType = DustID.WoodFurniture;
			AddMapEntry(new Color(99, 50, 30), CreateMapEntryName());
		}

		public override void NearbyEffects(int i, int j, bool closer)
		{
			if (closer)
				Main.LocalPlayer.GetModPlayer<ChainRewardsPlayer>().NearPainting = 30;
		}
	}

	/// <summary>The Fallen Owlet.</summary>
	public class OwletWhistle : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToVanitypet(ModContent.ProjectileType<OwletPet>(), ModContent.BuffType<OwletBuff>());
			Item.width = 28;
			Item.height = 22;
			Item.rare = ItemRarityID.Orange;
			Item.value = Item.sellPrice(gold: 2);
		}

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI == Main.myPlayer)
				player.AddBuff(Item.buffType, 3600);
			return true;
		}
	}

	public class OwletBuff : ModBuff
	{
		public override void SetStaticDefaults()
		{
			Main.buffNoTimeDisplay[Type] = true;
			Main.vanityPet[Type] = true;
		}

		public override void Update(Player player, ref int buffIndex)
		{
			bool unused = false;
			player.BuffHandle_SpawnPetIfNeededAndSetTime(buffIndex, ref unused, ModContent.ProjectileType<OwletPet>());
		}
	}

	public class OwletPet : ModProjectile
	{
		public override void SetStaticDefaults()
		{
			Main.projFrames[Type] = 4;
			Main.projPet[Type] = true;
		}

		public override void SetDefaults()
		{
			Projectile.CloneDefaults(ProjectileID.ZephyrFish);
			AIType = ProjectileID.ZephyrFish;
			Projectile.width = 24;
			Projectile.height = 24;
		}

		public override bool PreAI()
		{
			Main.player[Projectile.owner].zephyrfish = false; // the borrowed movement checks for this
			return true;
		}

		public override void AI()
		{
			Player player = Main.player[Projectile.owner];
			if (!player.dead && player.HasBuff(ModContent.BuffType<OwletBuff>()))
				Projectile.timeLeft = 2;
		}
	}

	/// <summary>The Arms Dealer's Special: every sixth shot deals double damage and goes through two enemies.</summary>
	public class DealersSpecial : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToRangedWeapon(ProjectileID.Bullet, AmmoID.Bullet, 15, 11f, true);
			Item.width = 40;
			Item.height = 24;
			Item.damage = 27;
			Item.knockBack = 3.5f;
			Item.UseSound = SoundID.Item41;
			Item.rare = ItemRarityID.Orange;
			Item.value = Item.sellPrice(gold: 4);
		}

		public override Vector2? HoldoutOffset() => new Vector2(0f, 2f);

		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			var rewards = player.GetModPlayer<ChainRewardsPlayer>();
			bool sixth = ++rewards.DealerShots >= 6;
			if (!sixth)
				return true;
			rewards.DealerShots = 0;
			int i = Projectile.NewProjectile(source, position, velocity * 1.3f, type, damage * 2, knockback * 2f, player.whoAmI);
			if (i < Main.maxProjectiles)
			{
				Projectile shot = Main.projectile[i];
				if (shot.penetrate > 0)
					shot.penetrate += 2;
				if (!shot.usesIDStaticNPCImmunity && !shot.usesLocalNPCImmunity)
				{
					shot.usesLocalNPCImmunity = true;
					shot.localNPCHitCooldown = -1;
				}
			}
			SoundEngine.PlaySound(SoundID.Item38 with { Volume = 0.7f }, position);
			for (int k = 0; k < 10; k++)
				Dust.NewDustPerfect(position + velocity * 2f, DustID.Torch, velocity.RotatedByRandom(0.5f) * Main.rand.NextFloat(0.2f, 0.6f), 0, default, 1.4f).noGravity = true;
			return false;
		}
	}

	/// <summary>The Perfect Round: a golf club that sends enemies flying.</summary>
	public class NineIron : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = Item.height = 40;
			Item.damage = 34;
			Item.DamageType = DamageClass.Melee;
			Item.useTime = Item.useAnimation = 27;
			Item.useStyle = ItemUseStyleID.Swing;
			Item.knockBack = 14f;
			Item.autoReuse = true;
			Item.useTurn = true;
			Item.UseSound = SoundID.Item1;
			Item.rare = ItemRarityID.Orange;
			Item.value = Item.sellPrice(gold: 3);
		}

		public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone) => SoundEngine.PlaySound(SoundID.Item126, target.Center);
	}

	/// <summary>The Party of the Century: a wide burst of confetti that bounces once. Needs no ammo.</summary>
	public class ConfettiCannon : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 44;
			Item.height = 24;
			Item.damage = 16;
			Item.DamageType = DamageClass.Ranged;
			Item.useTime = Item.useAnimation = 32;
			Item.useStyle = ItemUseStyleID.Shoot;
			Item.noMelee = true;
			Item.autoReuse = true;
			Item.knockBack = 3f;
			Item.shoot = ModContent.ProjectileType<ConfettiShot>();
			Item.shootSpeed = 13f;
			Item.UseSound = SoundID.Item61;
			Item.rare = ItemRarityID.Orange;
			Item.value = Item.sellPrice(gold: 3);
		}

		public override Vector2? HoldoutOffset() => new Vector2(-6f, 0f);

		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			for (int i = 0; i < 5; i++)
				Projectile.NewProjectile(source, position, velocity.RotatedByRandom(0.3f) * Main.rand.NextFloat(0.8f, 1.15f), type, damage, knockback, player.whoAmI, Main.rand.Next(6));
			return false;
		}
	}

	public class ConfettiShot : ModProjectile
	{
		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 8;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Ranged;
			Projectile.timeLeft = 90;
			Projectile.usesLocalNPCImmunity = true; // each piece of a burst can hit
			Projectile.localNPCHitCooldown = -1;
		}

		public override void AI()
		{
			Projectile.velocity *= 0.985f;
			Projectile.velocity.Y += 0.07f;
			Projectile.rotation += Projectile.velocity.X * 0.08f;
		}

		public override Color? GetAlpha(Color lightColor) => Color.Lerp(Main.hslToRgb(Projectile.ai[0] / 6f, 0.9f, 0.62f), Color.White, 0.1f);

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			if (Projectile.localAI[0]++ > 0f)
				return true;
			if (Projectile.velocity.X != oldVelocity.X) Projectile.velocity.X = -oldVelocity.X * 0.7f;
			if (Projectile.velocity.Y != oldVelocity.Y) Projectile.velocity.Y = -oldVelocity.Y * 0.7f;
			return false;
		}

		public override void OnKill(int timeLeft)
		{
			for (int i = 0; i < 3; i++)
				Dust.NewDustPerfect(Projectile.Center, DustID.Confetti + Main.rand.Next(4), Main.rand.NextVector2Circular(2f, 2f));
		}
	}

	/// <summary>The Naughty List: lumps of coal that burst and set enemies on fire. A throwing weapon that is never used up.</summary>
	public class SackOfCoal : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 34;
			Item.damage = 105;
			Item.DamageType = DamageClass.Throwing;
			Item.useTime = Item.useAnimation = 20;
			Item.useStyle = ItemUseStyleID.Swing;
			Item.noMelee = true;
			Item.noUseGraphic = true;
			Item.autoReuse = true;
			Item.knockBack = 5f;
			Item.shoot = ModContent.ProjectileType<CoalLump>();
			Item.shootSpeed = 14f;
			Item.UseSound = SoundID.Item1;
			Item.rare = ItemRarityID.Yellow;
			Item.value = Item.sellPrice(gold: 10);
		}
	}

	public class CoalLump : ModProjectile
	{
		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 16;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Throwing;
			Projectile.timeLeft = 300;
			Projectile.penetrate = -1;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
		}

		public override void AI()
		{
			if (++Projectile.ai[0] > 18f)
				Projectile.velocity.Y = Math.Min(16f, Projectile.velocity.Y + 0.35f);
			Projectile.rotation += Projectile.velocity.X * 0.04f;
			Dust.NewDustPerfect(Projectile.Center, DustID.Torch, -Projectile.velocity * 0.2f, 0, default, 1.2f).noGravity = true;
		}

		private void Burst()
		{
			if (Projectile.timeLeft > 3)
				Projectile.timeLeft = 3;
			Projectile.velocity = Vector2.Zero;
			Projectile.tileCollide = false;
			Projectile.hide = true;
			Projectile.Resize(96, 96);
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(BuffID.OnFire3, 180);
			if (!Projectile.hide)
				Burst();
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			Burst();
			return false;
		}

		public override void OnKill(int timeLeft)
		{
			SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.6f }, Projectile.Center);
			for (int i = 0; i < 24; i++)
			{
				Dust d = Dust.NewDustPerfect(Projectile.Center, i % 3 == 0 ? DustID.Smoke : DustID.Torch, Main.rand.NextVector2Circular(6f, 6f), 60, default, i % 3 == 0 ? 1.4f : 2f);
				d.noGravity = i % 3 != 0;
			}
		}
	}

	/// <summary>The Unfinished Machine: a sentry that shoots at the closest enemy in sight.</summary>
	public class MechanicsTurret : ModItem
	{
		public override void SetStaticDefaults()
		{
			ItemID.Sets.GamepadWholeScreenUseRange[Type] = true;
			ItemID.Sets.LockOnIgnoresCollision[Type] = true;
		}

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 32;
			Item.damage = 46;
			Item.DamageType = DamageClass.Summon;
			Item.sentry = true;
			Item.mana = 20;
			Item.useTime = Item.useAnimation = 30;
			Item.useStyle = ItemUseStyleID.Swing;
			Item.noMelee = true;
			Item.knockBack = 3f;
			Item.shoot = ModContent.ProjectileType<MechanicsTurretSentry>();
			Item.UseSound = SoundID.Item46;
			Item.rare = ItemRarityID.Pink;
			Item.value = Item.sellPrice(gold: 6);
		}

		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			player.FindSentryRestingSpot(type, out int x, out int y, out int push);
			int i = Projectile.NewProjectile(source, x, y - push, 0f, 0f, type, damage, knockback, player.whoAmI);
			if (i < Main.maxProjectiles)
				Main.projectile[i].originalDamage = Item.damage;
			player.UpdateMaxTurrets();
			return false;
		}
	}

	public class MechanicsTurretSentry : ModProjectile
	{
		private const float Reach = 800f;

		public override void SetStaticDefaults() => ProjectileID.Sets.MinionTargettingFeature[Type] = true;

		public override void SetDefaults()
		{
			Projectile.width = 32;
			Projectile.height = 32;
			Projectile.DamageType = DamageClass.Summon;
			Projectile.sentry = true;
			Projectile.timeLeft = Projectile.SentryLifeTime;
			Projectile.penetrate = -1;
			Projectile.ignoreWater = true;
			Projectile.netImportant = true;
		}

		public override bool? CanDamage() => false;

		public override bool TileCollideStyle(ref int width, ref int height, ref bool fallThrough, ref Vector2 hitboxCenterFrac)
		{
			fallThrough = false;
			return true;
		}

		public override bool OnTileCollide(Vector2 oldVelocity) => false;

		private Vector2 Muzzle => Projectile.Center + new Vector2(Projectile.spriteDirection * 14f, -8f);

		public override void AI()
		{
			Projectile.velocity.X = 0f;
			Projectile.velocity.Y = Math.Min(10f, Projectile.velocity.Y + 0.4f);
			NPC target = Target();
			if (target != null)
				Projectile.spriteDirection = target.Center.X >= Projectile.Center.X ? 1 : -1;
			if (++Projectile.ai[0] < 32f || target == null)
				return;
			Projectile.ai[0] = 0f;
			SoundEngine.PlaySound(SoundID.Item33 with { Volume = 0.4f }, Projectile.Center);
			if (Projectile.owner == Main.myPlayer)
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), Muzzle, (target.Center - Muzzle).SafeNormalize(Vector2.UnitX) * 16f,
					ModContent.ProjectileType<TurretBolt>(), Projectile.damage, Projectile.knockBack, Projectile.owner);
		}

		private bool Sees(NPC n) => n.CanBeChasedBy(Projectile) && n.Distance(Projectile.Center) < Reach && Collision.CanHitLine(Muzzle, 1, 1, n.position, n.width, n.height);

		private NPC Target()
		{
			NPC marked = Projectile.OwnerMinionAttackTargetNPC;
			if (marked != null && Sees(marked))
				return marked;
			NPC best = null;
			foreach (NPC n in Main.ActiveNPCs)
				if (Sees(n) && (best == null || n.Distance(Projectile.Center) < best.Distance(Projectile.Center)))
					best = n;
			return best;
		}
	}

	public class TurretBolt : ModProjectile
	{
		protected virtual Color Tint => new(255, 120, 90);

		public override void SetStaticDefaults() => ProjectileID.Sets.SentryShot[Type] = true;

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 10;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Summon;
			Projectile.timeLeft = 120;
			Projectile.extraUpdates = 1;
		}

		public override Color? GetAlpha(Color lightColor) => Tint;

		public override void AI()
		{
			Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
			Lighting.AddLight(Projectile.Center, Tint.ToVector3() * 0.4f);
		}

		public override void OnKill(int timeLeft)
		{
			for (int i = 0; i < 6; i++)
				Dust.NewDustPerfect(Projectile.Center, DustID.RainbowMk2, Main.rand.NextVector2Circular(3f, 3f), 0, Tint, 0.9f).noGravity = true;
		}
	}

	/// <summary>The Targeting Uplink's strike from above.</summary>
	public class UplinkBolt : TurretBolt
	{
		public override string Texture => "RPGLeveling/Content/Quests/TurretBolt";
		protected override Color Tint => new(90, 230, 255);

		public override void SetStaticDefaults() { }

		public override void SetDefaults()
		{
			base.SetDefaults();
			Projectile.DamageType = DamageClass.Ranged;
			Projectile.tileCollide = false;
			Projectile.timeLeft = 40;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
		}
	}

	/// <summary>The Glowcap Charm's answer to a hit.</summary>
	public class GlowcapSpore : ModProjectile
	{
		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 14;
			Projectile.friendly = true;
			Projectile.timeLeft = 100;
			Projectile.tileCollide = false;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
		}

		public override Color? GetAlpha(Color lightColor) => new Color(255, 255, 255, 160) * Math.Min(1f, Projectile.timeLeft / 30f);

		public override void AI()
		{
			Projectile.velocity *= 0.965f;
			Projectile.velocity = Projectile.velocity.RotatedBy(0.02f);
			Projectile.rotation += 0.05f;
			Lighting.AddLight(Projectile.Center, 0.1f, 0.3f, 0.6f);
		}
	}
}
