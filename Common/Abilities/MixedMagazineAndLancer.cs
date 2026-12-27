using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>
	/// Mixed Magazine and Lancer (Damar, 27 Dec). Mixed Magazine takes turns through the ammo slots, and rewards hitting an enemy
	/// with different ammo. Lancer turns running into one strong spear hit.
	/// </summary>
	public class MixedMagazineAndLancerPlayer : ModPlayer
	{
		// ---------- Mixed Magazine ----------
		public const float PerKind = 0.04f;
		public const int MaxKinds = 3, KindTime = 180;
		private const int AmmoSlotsStart = 54, AmmoSlotsEnd = 58;
		private int turn;

		// ---------- Lancer ----------
		public const float ChargeDamage = 0.40f, ChargeKnockback = 1f, RunSpeed = 2.5f;
		public const int ChargeTicks = 120, KeepTicks = 180;
		public int Charge { get; private set; }
		private int sinceRun;

		private AbilityPlayer AP => Player.GetModPlayer<AbilityPlayer>();
		private bool Has(AbilityId id) => AP.Has(id);

		public override void Load()
		{
			// ChooseAmmo also runs just to check or show the ammo, so the turn only moves on when a shot is really fired.
			On_Player.ChooseAmmo += (orig, self, weapon) =>
				self.GetModPlayer<MixedMagazineAndLancerPlayer>().NextAmmo(weapon) ?? orig(self, weapon);
			// Counted here and not where ammo is used up, so endless pouches and ammo that was saved still take their turn.
			On_Player.PickAmmo_Item_refInt32_refSingle_refBoolean_refInt32_refSingle_refInt32_bool +=
				(On_Player.orig_PickAmmo_Item_refInt32_refSingle_refBoolean_refInt32_refSingle_refInt32_bool orig, Player self, Item item,
					ref int shot, ref float speed, ref bool canShoot, ref int damage, ref float knockback, out int ammo, bool dontConsume) =>
				{
					orig(self, item, ref shot, ref speed, ref canShoot, ref damage, ref knockback, out ammo, dontConsume);
					if (canShoot && !dontConsume)
						self.GetModPlayer<MixedMagazineAndLancerPlayer>().Fired();
				};
		}

		/// <summary>The ammo whose turn it is, or null to leave the choice to the game.</summary>
		private Item NextAmmo(Item weapon)
		{
			if (weapon.useAmmo <= AmmoID.None || weapon.useAmmo == AmmoID.Coin || !Has(AbilityId.MixedMagazine))
				return null;
			var kinds = new List<Item>(4);
			for (int i = AmmoSlotsStart; i < AmmoSlotsEnd; i++)
			{
				Item ammo = Player.inventory[i];
				if (ammo.stack > 0 && ItemLoader.CanChooseAmmo(weapon, ammo, Player) && kinds.All(k => k.type != ammo.type))
					kinds.Add(ammo);
			}
			return kinds.Count < 2 ? null : kinds[turn % kinds.Count];
		}

		public void Fired() => turn = (turn + 1) % 12; // 12 divides evenly by 2, 3 and 4 kinds

		public static bool IsShotAmmo(Item item) => item.stack > 0
			&& (item.ammo == AmmoID.Arrow || item.ammo == AmmoID.Bullet || item.ammo == AmmoID.Rocket || item.ammo == AmmoID.Dart || item.ammo == AmmoID.Stake);

		public static bool IsSpear(int itemType)
		{
			if (itemType <= 0 || !ContentSamples.ItemsByType.TryGetValue(itemType, out Item item) || !item.CountsAsClass(DamageClass.Melee) || item.shoot <= ProjectileID.None)
				return false;
			return ItemID.Sets.Spears[itemType] || ContentSamples.ProjectilesByType[item.shoot].aiStyle == ProjAIStyleID.Spear
				|| itemType is ItemID.JoustingLance or ItemID.HallowJoustingLance or ItemID.ShadowJoustingLance;
		}

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			if (Main.GameUpdateCount % 60 == 0)
			{
				int kinds = Player.inventory.Take(AmmoSlotsEnd).Where(IsShotAmmo).Select(i => i.type).Distinct().Count();
				if (kinds > AP.Count("ammoKinds"))
					AP.Add("ammoKinds", kinds - AP.Count("ammoKinds"));
			}

			if (!Has(AbilityId.Lancer) || Player.dead || !IsSpear(Player.HeldItem.type))
			{
				Charge = 0;
				return;
			}
			bool cart = Player.mount.Active && Player.mount.Cart;
			if (!cart && Player.velocity.Y == 0f && Math.Abs(Player.velocity.X) >= RunSpeed)
			{
				sinceRun = 0;
				if (Charge < ChargeTicks && ++Charge == ChargeTicks)
					SoundEngine.PlaySound(SoundID.MaxMana, Player.Center);
			}
			else if (++sinceRun >= KeepTicks)
				Charge = 0;
			if (Charge >= ChargeTicks && Main.GameUpdateCount % 6 == 0 && !Main.dedServ)
				Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.GoldFlame, -Player.velocity.X * 0.3f, 0f).noGravity = true;
		}

		public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (Has(AbilityId.MixedMagazine) && proj.TryGetGlobalProjectile(out AmmoKindProjectile a) && a.Ammo > 0
				&& proj.CountsAsClass(DamageClass.Ranged) && target.TryGetGlobalNPC(out AmmoKindNPC hits))
				modifiers.SourceDamage *= 1f + Bonus(hits.Kinds());
			if (Charge > 0 && Has(AbilityId.Lancer) && FromSpear(proj))
			{
				float share = Charge / (float)ChargeTicks;
				modifiers.SourceDamage *= 1f + ChargeDamage * share;
				modifiers.Knockback *= 1f + ChargeKnockback * share;
			}
		}

		/// <summary>One kind on its own gives nothing: 2 kinds give 8% and 3 give 12%.</summary>
		public static float Bonus(int kinds) => kinds < 2 ? 0f : PerKind * Math.Min(kinds, MaxKinds);

		private static bool FromSpear(Projectile proj) => proj.TryGetGlobalProjectile(out ComboProjectile g) && IsSpear(g.ItemType);

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			if (Has(AbilityId.MixedMagazine) && proj.TryGetGlobalProjectile(out AmmoKindProjectile a) && a.Ammo > 0 && target.TryGetGlobalNPC(out AmmoKindNPC hits))
				hits.Hit(a.Ammo, a.Shot);
			if (!FromSpear(proj))
				return;
			Charge = 0;
			if (target.life <= 0 && target.lifeMax > 5 && !target.friendly && !target.SpawnedFromStatue)
				AP.Add("spearKills");
		}
	}

	/// <summary>Which ammo a shot was fired with, and which projectile it became. Whatever it splits into keeps both.</summary>
	public class AmmoKindProjectile : GlobalProjectile
	{
		public override bool InstancePerEntity => true;
		public int Ammo, Shot;

		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			if (source is EntitySource_ItemUse_WithAmmo use && use.AmmoItemIdUsed > 0)
				(Ammo, Shot) = (use.AmmoItemIdUsed, projectile.type);
			else if (source is EntitySource_Parent { Entity: Projectile parent } && parent.TryGetGlobalProjectile(out AmmoKindProjectile g))
				(Ammo, Shot) = (g.Ammo, g.Shot);
		}
	}

	/// <summary>The kinds of ammo the local player hit this enemy with lately.</summary>
	public class AmmoKindNPC : GlobalNPC
	{
		public override bool InstancePerEntity => true;
		private Dictionary<(int Ammo, int Shot), uint> last = new();

		public override GlobalNPC Clone(NPC from, NPC to)
		{
			var clone = (AmmoKindNPC)base.Clone(from, to);
			clone.last = new();
			return clone;
		}

		public void Hit(int ammo, int shot) => last[(ammo, shot)] = Main.GameUpdateCount;

		/// <summary>Different ammo that a weapon turns into the same shot counts once, and so does one ammo that makes several kinds of shot.</summary>
		public int Kinds()
		{
			if (last.Count < 2)
				return last.Count;
			var recent = last.Where(k => Main.GameUpdateCount - k.Value <= MixedMagazineAndLancerPlayer.KindTime).Select(k => k.Key).ToList();
			return Math.Min(recent.Select(k => k.Ammo).Distinct().Count(), recent.Select(k => k.Shot).Distinct().Count());
		}
	}
}
