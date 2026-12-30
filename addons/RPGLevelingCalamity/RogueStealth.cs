using System;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using RPGLeveling.Common.NPCs;
using RPGLeveling.Common.Proficiency;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLevelingCalamity
{
	/// <summary>
	/// Stealth bonuses in the Rogue web (Damar, 30 Dec: "change some of the sub nodes ... to have rogue buffs"). Twelve sub
	/// nodes that mostly repeat others give a stealth bonus instead, four in each branch. Each works only with its branch's
	/// weapons. Calamity's stealth values are looked up by name, so none of its code is needed here.
	/// </summary>
	public class RogueStealth : ModSystem
	{
		public static NodeEffect GainMoving, GainStanding, MaxStealth, StrikeDamage, StrikeCrit, KeepStealth, StrikeDefense;

		public static bool Ready { get; private set; }

		public override void PostSetupContent()
		{
			Ready = CalamityStealth.Find(ModLoader.GetMod("CalamityMod"));
			if (!Ready)
			{
				Mod.Logger.Warn("Calamity's stealth values weren't found, so the Rogue web keeps its normal nodes.");
				return;
			}
			GainMoving = ModSupport.AddNodeEffect(ItemID.Tabi);
			GainStanding = ModSupport.AddNodeEffect(ItemID.ShinyStone);
			MaxStealth = ModSupport.AddNodeEffect(ItemID.InvisibilityPotion);
			StrikeDamage = ModSupport.AddNodeEffect(ItemID.PsychoKnife);
			StrikeCrit = ModSupport.AddNodeEffect(ItemID.EyeoftheGolem);
			KeepStealth = ModSupport.AddNodeEffect(ItemID.NinjaHood);
			StrikeDefense = ModSupport.AddNodeEffect(ItemID.CobaltShield);

			const int Knives = 0, Javelins = 1, Explosives = 2;
			for (int i = 0; i < 2; i++)
			{
				Swap(Knives, NodeEffect.UseSpeed, GainMoving, 0.04f, "+{0:P0} stealth gain while moving with knives and stars");
				Swap(Javelins, NodeEffect.ConsumeSave, StrikeDamage, 0.03f, "+{0:P0} stealth strike damage with javelins and bones");
				Swap(Explosives, NodeEffect.MoveSpeedHeld, KeepStealth, 2f, "keep {0:0.#} stealth after a stealth strike with explosives");
			}
			Swap(Knives, NodeEffect.MoveSpeedHeld, GainStanding, 0.04f, "+{0:P0} stealth gain while standing still with knives and stars");
			Swap(Knives, NodeEffect.ConsumeSave, MaxStealth, 2f, "+{0:0.#} max stealth while holding knives and stars");
			Swap(Javelins, NodeEffect.LifeRegenHeld, StrikeCrit, 2f, "+{0:0.#}% stealth strike crit chance with javelins and bones");
			Swap(Javelins, NodeEffect.MoveSpeedHeld, MaxStealth, 2f, "+{0:0.#} max stealth while holding javelins and bones");
			Swap(Explosives, NodeEffect.LifeRegenHeld, StrikeDefense, 4f, "+{0:0.#} defense for 3s after a stealth strike with explosives");
			Swap(Explosives, NodeEffect.Velocity, StrikeDamage, 0.03f, "+{0:P0} stealth strike damage with explosives");
		}

		private void Swap(int branch, NodeEffect old, NodeEffect effect, float value, string text)
		{
			if (!ModSupport.SwapSubNode(WeaponType.Throwing, branch, old, effect, value, text))
				Mod.Logger.Warn($"No {old} node left to swap in branch {branch}.");
		}

		public override void Unload() => Ready = false;
	}

	/// <summary>Reads and changes the stealth values on Calamity's player and projectiles.</summary>
	public static class CalamityStealth
	{
		private static ModPlayer player;
		private static GlobalProjectile projectile;
		private static Action<ModPlayer, float, float, float, int> add;
		private static Func<ModPlayer, bool> struck;
		private static Func<GlobalProjectile, bool> strike;

		public static bool Find(Mod calamity)
		{
			player = calamity.GetContent<ModPlayer>().FirstOrDefault(p => p.Name == "CalamityPlayer");
			projectile = calamity.GetContent<GlobalProjectile>().FirstOrDefault(p => p.Name == "CalamityGlobalProjectile");
			if (player == null || projectile == null)
				return false;
			try
			{
				var p = Expression.Parameter(typeof(ModPlayer));
				var typed = Expression.Convert(p, player.GetType());
				ParameterExpression moving = Expression.Parameter(typeof(float)), standing = Expression.Parameter(typeof(float)),
					max = Expression.Parameter(typeof(float)), keep = Expression.Parameter(typeof(int));
				Expression maxField = Expression.Field(typed, "rogueStealthMax");
				add = Expression.Lambda<Action<ModPlayer, float, float, float, int>>(Expression.Block(
					Expression.AddAssign(Expression.Field(typed, "stealthGenMoving"), moving),
					Expression.AddAssign(Expression.Field(typed, "stealthGenStandstill"), standing),
					// No max stealth means no Rogue armour, so there's nothing to add to.
					Expression.IfThen(Expression.GreaterThan(maxField, Expression.Constant(0f)), Expression.AddAssign(maxField, max)),
					Expression.AddAssign(Expression.Field(typed, "flatStealthLossReduction"), keep)), p, moving, standing, max, keep).Compile();
				struck = Expression.Lambda<Func<ModPlayer, bool>>(Expression.Field(typed, "stealthStrikeThisFrame"), p).Compile();
				var g = Expression.Parameter(typeof(GlobalProjectile));
				strike = Expression.Lambda<Func<GlobalProjectile, bool>>(Expression.Field(Expression.Convert(g, projectile.GetType()), "stealthStrike"), g).Compile();
				return true;
			}
			catch (Exception e) when (e is ArgumentException or InvalidOperationException)
			{
				return false; // a Calamity version with other names
			}
		}

		public static void Add(Player p, float moving, float standing, float max, int keep) => add(p.GetModPlayer(player), moving, standing, max, keep);

		/// <summary>True in the tick a stealth strike uses up stealth.</summary>
		public static bool Struck(Player p) => struck(p.GetModPlayer(player));

		public static bool IsStrike(Projectile proj) => proj.TryGetGlobalProjectile(projectile, out GlobalProjectile g) && strike(g);
	}

	public class RogueStealthPlayer : ModPlayer
	{
		private const int DefenseTicks = 180;

		private int defenseTimer;
		private int defense;

		// Calamity clears its stealth values in ResetEffects and uses them in PostUpdateMiscEffects, so they're changed between.
		public override void PostUpdateEquips()
		{
			if (!RogueStealth.Ready)
				return;
			if (defenseTimer > 0)
			{
				defenseTimer--;
				Player.statDefense += defense;
			}
			if (!HoldingRogue)
				return;
			CalamityStealth.Add(Player, Held(RogueStealth.GainMoving), Held(RogueStealth.GainStanding),
				Held(RogueStealth.MaxStealth) / 100f, (int)MathF.Round(Held(RogueStealth.KeepStealth)));
		}

		public override void PostUpdate()
		{
			if (!RogueStealth.Ready || !HoldingRogue || !CalamityStealth.Struck(Player))
				return;
			int bonus = (int)MathF.Round(Held(RogueStealth.StrikeDefense));
			if (bonus > 0)
				(defense, defenseTimer) = (bonus, DefenseTicks);
		}

		public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (!RogueStealth.Ready || !proj.TryGetGlobalProjectile(out ProficiencyGlobalProjectile shot) || shot.Type != WeaponType.Throwing
				|| !CalamityStealth.IsStrike(proj))
				return;
			var web = Player.GetModPlayer<ProficiencyPlayer>();
			modifiers.SourceDamage *= 1f + web.SubValue(WeaponType.Throwing, shot.Mask, RogueStealth.StrikeDamage);
			// The normal crit roll still happens. This one only makes up the difference, so the total goes up by exactly this much.
			float crit = web.SubValue(WeaponType.Throwing, shot.Mask, RogueStealth.StrikeCrit);
			if (crit > 0f && proj.CritChance < 100 && Main.rand.NextFloat() < crit / (100f - proj.CritChance))
				modifiers.SetCrit();
		}

		public override void UpdateDead() => defenseTimer = 0;

		private bool HoldingRogue => ProficiencyData.Classify(Player.HeldItem) == WeaponType.Throwing;

		private float Held(NodeEffect effect)
		{
			var web = Player.GetModPlayer<ProficiencyPlayer>();
			return web.SubValue(WeaponType.Throwing, web.HeldMask, effect);
		}
	}
}
