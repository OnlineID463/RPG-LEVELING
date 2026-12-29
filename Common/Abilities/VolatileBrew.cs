using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>Volatile Brew (Damar, 27 Dec): right-click with a buff potion, flask or healing potion to throw it. You and
	/// allies in the splash get its effect, enemies a matching debuff.</summary>
	public class VolatileBrewPlayer : ModPlayer
	{
		public const int Wait = 10 * 60;
		public int Cooldown { get; private set; }
		private bool rightBefore;

		public static bool IsHealing(Item item) => item.potion && item.healLife > 0;

		/// <summary>Potions you drink that give a good buff, weapon flasks and healing potions. Not food or drinks with a debuff.</summary>
		public static bool CanThrow(Item item) => !item.IsAir && item.consumable && item.damage <= 0 && item.createTile < 0
			&& (IsHealing(item) || (item.buffType > 0 && item.buffTime > 0 && !Main.debuff[item.buffType] && !BuffID.Sets.IsWellFed[item.buffType]));

		public override bool PreItemCheck()
		{
			if (Player.whoAmI != Main.myPlayer)
				return true;
			if (Cooldown > 0)
				Cooldown--;
			bool pressed = Player.controlUseTile && !rightBefore;
			rightBefore = Player.controlUseTile;
			// The same checks the game makes before a held item's right-click.
			if (pressed && Player.selectedItem != 58 && Player.itemAnimation == 0 && !Player.controlUseItem && !Player.tileInteractionHappened && !Player.mouseInterface
				&& !Player.CCed && !Player.dead && !Main.HoveringOverAnNPC && !Main.SmartInteractShowingGenuine
				&& CanThrow(Player.HeldItem) && Player.GetModPlayer<AbilityPlayer>().Has(AbilityId.VolatileBrew))
				Throw(Player.HeldItem, Main.MouseWorld);
			return true;
		}

		public void Throw(Item item, Vector2 at)
		{
			if (Cooldown > 0)
			{
				CombatText.NewText(Player.getRect(), Color.Gray, $"{(Cooldown + 59) / 60} s");
				return;
			}
			Cooldown = Wait;
			Vector2 way = at - Player.Center;
			Player.ChangeDir(way.X >= 0f ? 1 : -1);
			Projectile.NewProjectile(Player.GetSource_FromThis("VolatileBrew"), Player.Center, way.SafeNormalize(Vector2.UnitX) * 11f,
				ModContent.ProjectileType<ThrownBrew>(), 0, 0f, Player.whoAmI, item.type);
			SoundEngine.PlaySound(SoundID.Item1, Player.Center);
			if (--item.stack <= 0)
				item.TurnToAir();
		}

		public override void UpdateDead() => Cooldown = 0;
	}

	public class ThrownBrew : ModProjectile
	{
		public const float Range = 6 * 16f, TimeShare = 0.5f, SickHeal = 0.01f;
		public const int DebuffTicks = 6 * 60, SickExtra = 60;

		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.ToxicFlask;

		private Item Brew => ContentSamples.ItemsByType.TryGetValue((int)Projectile.ai[0], out Item item) ? item : null;

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 16;
			Projectile.timeLeft = 180;
			Projectile.penetrate = -1;
		}

		public override void AI()
		{
			Projectile.velocity.Y = Math.Min(Projectile.velocity.Y + 0.25f, 16f);
			Projectile.rotation += Projectile.velocity.X * 0.05f;
			if (Projectile.owner != Main.myPlayer)
				return;
			foreach (NPC n in Main.ActiveNPCs)
				if (!n.friendly && n.lifeMax > 5 && n.Hitbox.Intersects(Projectile.Hitbox))
				{
					Projectile.Kill();
					return;
				}
			foreach (Player p in Main.ActivePlayers)
				if (p.whoAmI != Projectile.owner && !p.dead && Ally(p) && p.Hitbox.Intersects(Projectile.Hitbox))
				{
					Projectile.Kill();
					return;
				}
		}

		private bool Ally(Player p)
		{
			Player thrower = Main.player[Projectile.owner];
			return p.whoAmI == thrower.whoAmI || thrower.team == 0 || p.team == thrower.team;
		}

		/// <summary>Runs for everyone: each player handles their own effect, and the thrower handles the enemies.</summary>
		public override void OnKill(int timeLeft)
		{
			Item brew = Brew;
			if (brew == null || Main.dedServ)
				return;
			SoundEngine.PlaySound(SoundID.Item107, Projectile.Center);
			for (int i = 0; i < 40; i++)
				Dust.NewDustPerfect(Projectile.Center, DustID.PurpleTorch, Main.rand.NextVector2Circular(6f, 6f), 0, default, 1.6f).noGravity = true;

			Player me = Main.LocalPlayer;
			if (!me.dead && !me.ghost && Ally(me) && me.Hitbox.Distance(Projectile.Center) <= Range)
				Splash(me, brew, AbilityPlayer.Has(Main.player[Projectile.owner], AbilityId.ThriftyBrewer), Projectile.owner == me.whoAmI);
			if (Projectile.owner == Main.myPlayer)
				SplashEnemies(Projectile.Center, brew);
		}

		public static void SplashEnemies(Vector2 center, Item brew)
		{
			int debuff = DebuffFor(brew);
			if (debuff <= 0)
				return;
			foreach (NPC n in Main.ActiveNPCs)
				if (!n.friendly && n.lifeMax > 5 && !n.dontTakeDamage && n.Hitbox.Distance(center) <= Range)
					DotAbilitiesNPC.AddOwned(n, debuff, DebuffTicks);
		}

		public static void Splash(Player me, Item brew, bool thrifty, bool own = false)
		{
			if (VolatileBrewPlayer.IsHealing(brew))
			{
				int full = me.GetHealLife(brew);
				int sick = me.FindBuffIndex(BuffID.PotionSickness);
				if (sick >= 0)
				{
					// Damar: already sick heals 1% of the potion and adds a second of sickness.
					me.Heal(Math.Max(1, (int)(full * SickHeal)));
					me.buffTime[sick] += SickExtra;
					me.potionDelay = me.buffTime[sick];
				}
				else
				{
					me.Heal(full);
					me.potionDelay = me.potionDelayTime;
					me.AddBuff(BuffID.PotionSickness, me.potionDelay);
				}
				return;
			}
			// Someone else's flask never replaces the one already on your weapon.
			if (BuffID.Sets.IsAFlaskBuff[brew.buffType] && !me.HasBuff(brew.buffType))
				for (int i = 0; i < Player.MaxBuffs; i++)
					if (me.buffTime[i] > 0 && BuffID.Sets.IsAFlaskBuff[me.buffType[i]])
						return;
			me.AddBuff(brew.buffType, (int)(brew.buffTime * TimeShare * (thrifty ? 1.15f : 1f)));
			// Your own thrown potions count toward Brewmaster's limit. A teammate's don't.
			if (own)
				me.GetModPlayer<BrewmasterPlayer>().Drank(brew);
		}

		private static readonly Dictionary<int, int> Vanilla = new()
		{
			[BuffID.WeaponImbueVenom] = BuffID.Venom,
			[BuffID.WeaponImbueCursedFlames] = BuffID.CursedInferno,
			[BuffID.WeaponImbueFire] = BuffID.OnFire,
			[BuffID.WeaponImbueGold] = BuffID.Midas,
			[BuffID.WeaponImbueIchor] = BuffID.Ichor,
			[BuffID.WeaponImbueNanites] = BuffID.Confused,
			[BuffID.WeaponImbuePoison] = BuffID.Poisoned,
			[BuffID.Inferno] = BuffID.OnFire, [BuffID.ObsidianSkin] = BuffID.OnFire,
			[BuffID.Warmth] = BuffID.Frostburn,
			[BuffID.Regeneration] = BuffID.Poisoned, [BuffID.Lifeforce] = BuffID.Poisoned, [BuffID.Heartreach] = BuffID.Poisoned,
			[BuffID.Invisibility] = BuffID.Confused,
		};

		/// <summary>The debuff enemies get, or 0 when the potion has no sensible opposite.</summary>
		public static int DebuffFor(Item brew)
		{
			if (VolatileBrewPlayer.IsHealing(brew))
				return 0;
			if (Vanilla.TryGetValue(brew.buffType, out int debuff))
				return debuff;
			return brew.buffType switch
			{
				BuffID.Ironskin or BuffID.Endurance or BuffID.Thorns => ModContent.BuffType<BrittleBrew>(),
				BuffID.Wrath or BuffID.Rage or BuffID.Archery or BuffID.MagicPower or BuffID.Summoning or BuffID.Titan => ModContent.BuffType<WeakeningBrew>(),
				BuffID.Swiftness or BuffID.Featherfall or BuffID.Gravitation => ModContent.BuffType<SluggishBrew>(),
				_ => 0,
			};
		}

		public override bool PreDraw(ref Color lightColor)
		{
			int type = (int)Projectile.ai[0];
			if (type <= 0 || type >= ItemLoader.ItemCount)
				return true;
			Main.instance.LoadItem(type);
			Texture2D texture = TextureAssets.Item[type].Value;
			Rectangle frame = Main.itemAnimations[type]?.GetFrame(texture) ?? texture.Frame();
			Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, frame, lightColor, Projectile.rotation, frame.Size() / 2f, 1f, SpriteEffects.None);
			return false;
		}
	}

	/// <summary>Enemy-only debuffs from thrown potions with no vanilla opposite.</summary>
	public abstract class BrewDebuff : ModBuff
	{
		public override string Texture => "Terraria/Images/Buff_" + BuffID.Slow;

		public override void SetStaticDefaults() => Main.debuff[Type] = true;
	}

	public class BrittleBrew : BrewDebuff { }
	public class WeakeningBrew : BrewDebuff { }
	public class SluggishBrew : BrewDebuff { }

	public class BrewDebuffNPC : GlobalNPC
	{
		public const int BrittleDefense = 8;
		public const float WeakDamage = 0.90f, Slow = 0.25f;

		public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
		{
			if (npc.HasBuff<BrittleBrew>())
				modifiers.Defense.Flat -= BrittleDefense;
		}

		public override void ModifyHitPlayer(NPC npc, Player target, ref Player.HurtModifiers modifiers)
		{
			if (npc.HasBuff<WeakeningBrew>())
				modifiers.SourceDamage *= WeakDamage;
		}

		public override void PostAI(NPC npc)
		{
			if (!NPCs.LevelGlobalNPC.IsBossLike(npc) && npc.realLife < 0 && !NPCID.Sets.ShouldBeCountedAsBoss[npc.type] && npc.knockBackResist > 0f && npc.HasBuff<SluggishBrew>())
				npc.position -= npc.velocity * Slow;
		}
	}
}
