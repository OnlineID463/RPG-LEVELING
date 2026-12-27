using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>Playstyle abilities (Damar, 26 Dec): Quick Change, Ambush, Cavalier, Unburdened,
	/// Solo Act, Mixed Battery, Hookshot and Home Turf, plus their unlock counters.</summary>
	public class PlaystyleAbilitiesPlayer : ModPlayer
	{
		private AbilityPlayer AP => Player.GetModPlayer<AbilityPlayer>();
		private bool Has(AbilityId id) => AP.Has(id);

		// ---------- Quick Change ----------
		public const float QuickChangeDamage = 0.08f;
		public const int QuickChangeTicks = 3 * 60, QuickChangeWait = 6 * 60, SwitchKills = 200;
		/// <summary>Weapon kills per damage type, in the order <see cref="TypeOf"/> returns.</summary>
		public static readonly string[] TypeKeys = { "meleeWeaponKills", "rangedWeaponKills", "magicWeaponKills", "whipWeaponKills", "throwingWeaponKills" };
		private readonly int[] typeWait = new int[TypeKeys.Length];
		private int lastType = -1, quickChangeTimer;
		public bool QuickChangeActive => quickChangeTimer > 0;

		// ---------- Ambush ----------
		public const float AmbushDamage = 1.40f;
		public const int AmbushWait = 18 * 60, AmbushCalm = 4 * 60, AmbushAggro = 400;
		private int ambushWait, calmTicks;
		public bool AmbushReady => Has(AbilityId.Ambush) && ambushWait <= 0;

		// ---------- Cavalier and Unburdened ----------
		public const float CavalierDamage = 0.05f, UnburdenedDamage = 0.04f, UnburdenedSpeed = 0.07f;
		public const int CavalierDefense = 4;

		// ---------- Solo Act and Mixed Battery ----------
		public const float SoloActDamage = 1.20f, MixedBatteryDamage = 0.03f;
		public const int MixedBatteryMax = 4;
		private readonly System.Collections.Generic.HashSet<string> sentryKinds = new();

		// ---------- Hookshot ----------
		public const float HookshotSpeed = 0.20f, HookshotDamage = 1.06f;
		public const int HookshotTicks = 2 * 60;
		private bool wasHooked, hookshotHit;
		private int hookshotTimer;

		// ---------- Home Turf ----------
		public const int HomeTurfDefense = 6, HomeTurfRegen = 4, HomeTurfTiles = 60; // lifeRegen counts half-life per second

		/// <summary>0 melee, 1 ranged, 2 magic, 3 summon (whips), 4 throwing, -1 anything else.</summary>
		public static int TypeOf(DamageClass c)
		{
			if (c == null) return -1;
			if (c.CountsAsClass(DamageClass.Throwing)) return 4;
			if (c.CountsAsClass(DamageClass.Melee)) return 0;
			if (c.CountsAsClass(DamageClass.Ranged)) return 1;
			if (c.CountsAsClass(DamageClass.Magic)) return 2;
			return c.CountsAsClass(DamageClass.Summon) ? 3 : -1;
		}

		/// <summary>Unlock progress: up to 200 kills from each of your 3 best damage types.</summary>
		public static long SwitchProgress(AbilityPlayer a) => TypeKeys.Select(k => Math.Min(a.Count(k), SwitchKills)).OrderByDescending(n => n).Take(3).Sum();

		public static bool Riding(Player p) => p.mount.Active && !MountID.Sets.Cart[p.mount.Type];

		/// <summary>Mounts that hover or never run out of flight.</summary>
		public static bool FliesForever(Player p)
		{
			var data = Mount.mounts[p.mount.Type];
			return data.usesHover || data.flightTimeMax > 1000;
		}

		/// <summary>Empty head, body and leg slots. Vanity slots don't matter, and a costume worn in an armor slot fills it.</summary>
		public static int EmptyArmorSlots(Player p)
		{
			int n = 0;
			for (int i = 0; i < 3; i++)
				if (p.armor[i] == null || p.armor[i].IsAir)
					n++;
			return n;
		}

		private bool HasMinionOrSentry()
		{
			foreach (Projectile p in Main.ActiveProjectiles)
				if (p.owner == Player.whoAmI && (p.minion || p.sentry))
					return true;
			return false;
		}

		/// <summary>Different kinds of sentry you have out, up to 4. The three tiers of an Old One's Army sentry are one kind.</summary>
		public int SentryKinds()
		{
			sentryKinds.Clear();
			foreach (Projectile p in Main.ActiveProjectiles)
			{
				if (p.owner != Player.whoAmI || !p.sentry)
					continue;
				string name = ProjectileID.Search.GetName(p.type);
				if (name.StartsWith("DD2") && name.Length > 2 && name[^2] == 'T' && char.IsDigit(name[^1]))
					name = name[..^2];
				sentryKinds.Add(name);
			}
			return Math.Min(sentryKinds.Count, MixedBatteryMax);
		}

		private static bool FromSentry(Projectile proj) => proj.sentry || ProjectileID.Sets.SentryShot[proj.type];

		private static bool EventOn() => (Main.invasionType > 0 && Main.invasionSize > 0) || Terraria.GameContent.Events.DD2Event.Ongoing
			|| Main.pumpkinMoon || Main.snowMoon || Main.eclipse || Main.bloodMoon;

		/// <summary>Near your bed while an invasion or event is on, unless a boss that isn't part of it is around.</summary>
		public bool HomeTurfActive()
		{
			if (!Has(AbilityId.HomeTurf) || Player.SpawnX < 0 || Player.SpawnY < 0 || !EventOn()
				|| Player.DistanceSQ(new Vector2(Player.SpawnX * 16 + 8, Player.SpawnY * 16)) > HomeTurfTiles * 16f * HomeTurfTiles * 16f)
				return false;
			foreach (NPC n in Main.ActiveNPCs)
				if (n.boss && Systems.EventXP.EventOf(n) == Systems.GameEvent.None)
					return false;
			return true;
		}

		private void UpdateHook()
		{
			// The game clears the hook state at the end of each tick, so this has to run before that.
			bool hooked = Player.grappling[0] >= 0;
			if (hooked && !wasHooked && Player.whoAmI == Main.myPlayer)
				AP.Add("grapples");
			if (!hooked && wasHooked && Has(AbilityId.Hookshot))
			{
				hookshotTimer = HookshotTicks;
				hookshotHit = true;
			}
			wasHooked = hooked;
			if (hookshotTimer > 0)
				Player.moveSpeed += HookshotSpeed;
		}

		public override void UpdateLifeRegen()
		{
			if (HomeTurfActive())
				Player.lifeRegen += HomeTurfRegen;
		}

		private static bool OwnWeapon(Projectile proj) => !proj.minion && !proj.sentry && !ProjectileID.Sets.MinionShot[proj.type] && !ProjectileID.Sets.SentryShot[proj.type];
		private static bool Counts(NPC npc) => !npc.friendly && npc.lifeMax > 5;

		public override void PostUpdateEquips()
		{
			UpdateHook();
			if (HomeTurfActive())
				Player.statDefense += HomeTurfDefense;
			if (Has(AbilityId.QuickChange) && quickChangeTimer > 0)
				Player.GetDamage(DamageClass.Generic) += QuickChangeDamage;
			// The server picks targets, so the calm timer runs there too (attacks and hits are synced).
			if (Has(AbilityId.Ambush) && calmTicks >= AmbushCalm)
				Player.aggro -= AmbushAggro;
			if (Has(AbilityId.Cavalier) && Riding(Player))
			{
				bool half = FliesForever(Player);
				Player.GetDamage(DamageClass.Generic) += half ? CavalierDamage / 2f : CavalierDamage;
				Player.statDefense += half ? CavalierDefense / 2 : CavalierDefense;
			}
			if (Has(AbilityId.Unburdened))
			{
				int n = EmptyArmorSlots(Player);
				Player.GetDamage(DamageClass.Generic) += UnburdenedDamage * n;
				Player.moveSpeed += UnburdenedSpeed * n;
			}
		}

		public override void PostUpdate()
		{
			calmTicks = Player.itemAnimation > 0 && Player.HeldItem.damage > 0 ? 0 : Math.Min(calmTicks + 1, AmbushCalm);
			if (quickChangeTimer > 0) quickChangeTimer--;
			for (int i = 0; i < typeWait.Length; i++)
				if (typeWait[i] > 0) typeWait[i]--;
			if (ambushWait > 0) ambushWait--;
			if (hookshotTimer > 0) hookshotTimer--;
		}

		public override void OnHurt(Player.HurtInfo info)
		{
			calmTicks = 0;
			ambushWait = 0; // Damar: a hit you take makes Ambush ready again at once
		}

		private void TryAmbush(NPC target, ref NPC.HitModifiers modifiers)
		{
			if (!AmbushReady || !Counts(target))
				return;
			modifiers.SourceDamage *= AmbushDamage;
			ambushWait = AmbushWait;
			if (Player.whoAmI == Main.myPlayer)
				CombatText.NewText(target.getRect(), new Color(190, 140, 255), "Ambush!");
		}

		private void OwnWeaponModify(NPC target, ref NPC.HitModifiers modifiers)
		{
			TryAmbush(target, ref modifiers);
			if (hookshotTimer > 0 && hookshotHit && Has(AbilityId.Hookshot) && Counts(target))
			{
				modifiers.SourceDamage *= HookshotDamage;
				hookshotHit = false;
			}
		}

		public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers) => OwnWeaponModify(target, ref modifiers);

		public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (OwnWeapon(proj))
				OwnWeaponModify(target, ref modifiers);
			if (ProjectileID.Sets.IsAWhip[proj.type] && Has(AbilityId.SoloAct) && !HasMinionOrSentry())
				modifiers.SourceDamage *= SoloActDamage;
			if (Has(AbilityId.MixedBattery) && FromSentry(proj))
				modifiers.SourceDamage *= 1f + MixedBatteryDamage * SentryKinds();
		}

		public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => WeaponHit(target, item.DamageType);

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (OwnWeapon(proj))
				WeaponHit(target, proj.DamageType);
			else if (Player.whoAmI == Main.myPlayer && FromSentry(proj) && target.life <= 0 && Counts(target))
				AP.Add("sentryKills");
			else if (Player.whoAmI == Main.myPlayer && (proj.minion || ProjectileID.Sets.MinionShot[proj.type]) && target.life <= 0 && Counts(target))
				AP.Add("minionKills");
		}

		private void WeaponHit(NPC target, DamageClass damageClass)
		{
			int type = TypeOf(damageClass);
			if (Player.whoAmI != Main.myPlayer || !Counts(target))
				return;
			if (target.life <= 0)
			{
				if (type >= 0)
					AP.Add(TypeKeys[type]);
				if (target.direction != 0 && Math.Sign(target.Center.X - Player.Center.X) == target.direction)
					AP.Add("backKills");
			}
			// Only the weapon in your hand: shots still flying from the last one don't count as a swap.
			if (type < 0 || type == lastType || TypeOf(Player.HeldItem.DamageType) != type)
				return;
			bool swapped = lastType >= 0;
			lastType = type;
			if (!swapped || !Has(AbilityId.QuickChange) || typeWait[type] > 0)
				return;
			typeWait[type] = QuickChangeWait;
			quickChangeTimer = QuickChangeTicks;
		}
	}
}
