using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using RPGLeveling.Common.Abilities;
using RPGLeveling.Common.Configs;
using RPGLeveling.Common.NPCs;
using RPGLeveling.Common.Players;
using RPGLeveling.Common.Proficiency;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLevelingThorium
{
	/// <summary>
	/// The Support web (Damar, 30 Dec: "maybe have bard and healer share a support tree?"): Bard on the left, Healer on the
	/// right, in the shape of the Summons web.
	/// </summary>
	public static class SupportWeb
	{
		// Weapon buckets: one for each kind, and two that cover a whole side.
		public const int Wind = 0, String = 1, Percussion = 2, Brass = 3, Electronic = 4, Scythes = 5, HealingTools = 6, OtherRadiant = 7, Bard = 8, Healer = 9;

		public static NodeEffect Inspiration, EmpowermentTime, EmpowermentRange, SoloSpot, Ensemble, Ovation, HealBonus, LifeBack, SharedLight, BattlePriest, GuardianAngel;

		public static DamageClass Symphonic, Radiant;

		internal static void Add(Mod thorium, Dictionary<int, int> weapons)
		{
			Symphonic = thorium.Find<DamageClass>("BardDamage");
			Radiant = thorium.Find<DamageClass>("HealerDamage");
			ModSupport.AddDamageType("Symphonic", Symphonic, ItemID.Harp);
			ModSupport.AddDamageType("Radiant", Radiant, ItemID.CrossNecklace, thorium.Find<DamageClass>("HealerTool"), thorium.Find<DamageClass>("HealerToolDamageHybrid"));

			Inspiration = ModSupport.AddNodeEffect(ItemID.MusicBox);
			EmpowermentTime = ModSupport.AddNodeEffect(ItemID.Stopwatch);
			EmpowermentRange = ModSupport.AddNodeEffect(ItemID.Megaphone);
			SoloSpot = ModSupport.AddNodeEffect(ItemID.IvyGuitar);
			Ensemble = ModSupport.AddNodeEffect(ItemID.DrumSet);
			Ovation = ModSupport.AddNodeEffect(ItemID.Star);
			HealBonus = ModSupport.AddNodeEffect(ItemID.LifeCrystal);
			LifeBack = ModSupport.AddNodeEffect(ItemID.Heart);
			SharedLight = ModSupport.AddNodeEffect(ItemID.HeartLantern);
			BattlePriest = ModSupport.AddNodeEffect(ItemID.CrossNecklace);
			GuardianAngel = ModSupport.AddNodeEffect(ItemID.AngelWings);
			ModSupport.AddWeb("RPGLevelingThorium/Support", "Support", ItemID.Harp, StatType.Devotion, "Bard", "Healer", Nodes(), weapons);
		}

		// In the order of ProficiencyData.PairLayout: the centre, each side's nodes, keystones and capstone, then the sub nodes.
		private static Node[] Nodes() => new Node[]
		{
			new("Support Training", NodeEffect.HitDamagePct, 0.01f, "+{0:P0} symphonic and radiant damage"),

			// Bard
			new("Sharp Notes", NodeEffect.FlatDamage, 1f, "+{0} symphonic damage", Bard),
			new("Deep Breath", Inspiration, 0.4f, "+{0:0.#} max Inspiration (whole points only)"),
			new("Perfect Pitch", NodeEffect.Crit, 1f, "+{0}% symphonic crit chance", Bard),
			new("Lasting Melody", EmpowermentTime, 0.4f, "your empowerments last {0:0.#}s longer"),
			new("Quick Fingers", NodeEffect.UseSpeed, 0.01f, "+{0:P0} playing speed", Bard),
			new("Piercing Note", NodeEffect.ArmorPen, 1f, "+{0} armor penetration with instruments", Bard),
			new("Full Volume", EmpowermentRange, 2f, "your empowerments reach {0:0.#} tiles further"),
			new("Light on Your Feet", NodeEffect.MoveSpeed, 0.015f, "+{0:P1} move speed"),
			new("Show Stopper", NodeEffect.BossDamage, 0.01f, "+{0:P0} symphonic damage to bosses", Bard),
			new("Stage Presence", NodeEffect.MaxLife, 5f, "+{0} max life"),
			new("Solo Spot", SoloSpot, 0.02f, "+{0:P0} symphonic damage while no teammate is within 40 tiles"),
			new("Ensemble", Ensemble, 0.01f, "+{0:P0} symphonic damage for each teammate within 40 tiles (up to 3)"),
			new("Standing Ovation", Ovation, 0.2f, "every tenth symphonic hit has a {0:P0} chance to give back 1 Inspiration"),

			// Healer
			new("Holy Edge", NodeEffect.FlatDamage, 1f, "+{0} radiant damage", Healer),
			new("Gentle Hands", HealBonus, 0.4f, "your heals give {0:0.#} more life (whole points only)"),
			new("Guiding Light", NodeEffect.Crit, 1f, "+{0}% radiant crit chance", Healer),
			new("Shared Relief", LifeBack, 0.6f, "healing a teammate within 40 tiles gives you {0:0.#} life, once a second"),
			new("Steady Rhythm", NodeEffect.UseSpeed, 0.01f, "+{0:P0} attack and casting speed with healer weapons", Healer),
			new("Purge", NodeEffect.ArmorPen, 1f, "+{0} armor penetration with radiant weapons", Healer),
			new("Thick Robes", NodeEffect.Defense, 1f, "+{0} defense"),
			new("Inner Peace", NodeEffect.LifeRegen, 0.3f, "+{0:0.#} HP/s life regen"),
			new("Deep Faith", NodeEffect.MaxMana, 6f, "+{0} max mana"),
			new("Blessed Skin", NodeEffect.DamageReduction, 0.005f, "+{0:P1} damage reduction"),
			new("Shared Light", SharedLight, 0.06f, "healing a teammate also heals you for {0:P0} of it"),
			new("Battle Priest", BattlePriest, 0.2f, "each radiant hit adds {0:0.#} life to your next heal (up to 5 hits, whole points only)"),
			new("Guardian Angel", GuardianAngel, 0.02f, "teammates you heal take {0:P0} less damage for 4s"),

			// Bard sub nodes
			new("Wind instruments", NodeEffect.HitDamagePct, 0.005f, "+{0:P1} damage with wind instruments", Wind),
			new("Percussion", NodeEffect.Crit, 0.5f, "+{0:0.#}% crit chance with percussion", Percussion),
			new("String instruments", NodeEffect.MoveSpeedHeld, 0.005f, "+{0:P1} move speed while holding string instruments", String),
			new("Brass instruments", NodeEffect.FlatDamage, 0.5f, "+{0:0.#} damage with brass instruments", Brass),
			new("Electronic instruments", NodeEffect.UseSpeed, 0.005f, "+{0:P1} playing speed with electronic instruments", Electronic),
			new("Wind instruments", NodeEffect.LifeRegenHeld, 0.2f, "+{0:0.#} HP/s life regen while holding wind instruments", Wind),
			new("Percussion", NodeEffect.ArmorPen, 0.5f, "+{0:0.#} armor penetration with percussion", Percussion),
			new("String instruments", NodeEffect.HitDamagePct, 0.005f, "+{0:P1} damage with string instruments", String),
			new("Brass instruments", NodeEffect.HeldDefense, 1f, "+{0} defense while holding brass instruments", Brass),
			new("Electronic instruments", NodeEffect.Crit, 0.5f, "+{0:0.#}% crit chance with electronic instruments", Electronic),
			new("Wind instruments", NodeEffect.UseSpeed, 0.005f, "+{0:P1} playing speed with wind instruments", Wind),
			new("Percussion", NodeEffect.HitDamagePct, 0.005f, "+{0:P1} damage with percussion", Percussion),
			new("+1 Wisdom", NodeEffect.StatPoint, 1f, "+{0} Wisdom", (int)StatType.Wisdom),
			new("String instruments", NodeEffect.CritDamage, 0.01f, "+{0:P0} crit damage with string instruments", String),
			new("Brass instruments", NodeEffect.ArmorPen, 0.5f, "+{0:0.#} armor penetration with brass instruments", Brass),
			new("Electronic instruments", NodeEffect.HitDamagePct, 0.005f, "+{0:P1} damage with electronic instruments", Electronic),
			new("Wind instruments", NodeEffect.BossDamage, 0.005f, "+{0:P1} damage to bosses with wind instruments", Wind),
			new("Percussion", NodeEffect.HeldDR, 0.003f, "+{0:P1} damage reduction while holding percussion", Percussion),
			new("String instruments", NodeEffect.BossDamage, 0.005f, "+{0:P1} damage to bosses with string instruments", String),
			new("Brass instruments", NodeEffect.BossDamage, 0.005f, "+{0:P1} damage to bosses with brass instruments", Brass),
			new("Electronic instruments", NodeEffect.MoveSpeedHeld, 0.005f, "+{0:P1} move speed while holding electronic instruments", Electronic),

			// Healer sub nodes
			new("Scythes", NodeEffect.HitDamagePct, 0.005f, "+{0:P1} damage with scythes", Scythes),
			new("Healing tools", NodeEffect.ManaCostHeld, 0.005f, "-{0:P1} mana cost with healing tools", HealingTools),
			new("Other radiant weapons", NodeEffect.ArmorPen, 0.5f, "+{0:0.#} armor penetration with other radiant weapons", OtherRadiant),
			new("Scythes", NodeEffect.HeldDefense, 1f, "+{0} defense while holding scythes", Scythes),
			new("Healing tools", NodeEffect.UseSpeed, 0.005f, "+{0:P1} casting speed with healing tools", HealingTools),
			new("Other radiant weapons", NodeEffect.ManaCostHeld, 0.005f, "-{0:P1} mana cost with other radiant weapons", OtherRadiant),
			new("Scythes", NodeEffect.Crit, 0.5f, "+{0:0.#}% crit chance with scythes", Scythes),
			new("Healing tools", NodeEffect.HeldDefense, 1f, "+{0} defense while holding healing tools", HealingTools),
			new("Other radiant weapons", NodeEffect.HitDamagePct, 0.005f, "+{0:P1} damage with other radiant weapons", OtherRadiant),
			new("Scythes", NodeEffect.ArmorPen, 0.5f, "+{0:0.#} armor penetration with scythes", Scythes),
			new("Healing tools", NodeEffect.LifeRegenHeld, 0.2f, "+{0:0.#} HP/s life regen while holding healing tools", HealingTools),
			new("Other radiant weapons", NodeEffect.Crit, 0.5f, "+{0:0.#}% crit chance with other radiant weapons", OtherRadiant),
			new("+1 Devotion", NodeEffect.StatPoint, 1f, "+{0} Devotion", (int)StatType.Devotion),
			new("Scythes", NodeEffect.LifeRegenHeld, 0.2f, "+{0:0.#} HP/s life regen while holding scythes", Scythes),
			new("Healing tools", NodeEffect.HeldDR, 0.003f, "+{0:P1} damage reduction while holding healing tools", HealingTools),
			new("Other radiant weapons", NodeEffect.UseSpeed, 0.005f, "+{0:P1} attack speed with other radiant weapons", OtherRadiant),
			new("Scythes", NodeEffect.BossDamage, 0.005f, "+{0:P1} damage to bosses with scythes", Scythes),
			new("Healing tools", NodeEffect.MoveSpeedHeld, 0.005f, "+{0:P1} move speed while holding healing tools", HealingTools),
			new("Other radiant weapons", NodeEffect.BossDamage, 0.005f, "+{0:P1} damage to bosses with other radiant weapons", OtherRadiant),
			new("Scythes", NodeEffect.UseSpeed, 0.005f, "+{0:P1} attack speed with scythes", Scythes),
			new("Other radiant weapons", NodeEffect.HeldDR, 0.003f, "+{0:P1} damage reduction while holding other radiant weapons", OtherRadiant),
		};
	}

	/// <summary>What Thorium's players know and do, looked up by name.</summary>
	public class ThoriumLink : ModSystem
	{
		private delegate int HealLife(Player target, int amount, Player healer, bool healOverMax, bool statistics);

		private static Mod thorium;
		private static ModPlayer template;
		private static Action<ModPlayer, int> giveInspiration;

		/// <summary>Whether heals between players can be followed. Set in Load, so other systems can ask in PostSetupContent.</summary>
		public static bool HealingFound { get; private set; }

		/// <summary>Whether Sound Check can make empowerments last longer.</summary>
		public static bool EmpowermentsFound { get; private set; }

		public override void Load()
		{
			// Every heal from one player to another goes through this method, on the healer's own client. It returns the life healed.
			var heal = ModLoader.GetMod("ThoriumMod").Code.GetType("ThoriumMod.Utilities.PlayerHelper")?.GetMethod("HealLife",
				new[] { typeof(Player), typeof(int), typeof(Player), typeof(bool), typeof(bool) });
			if (heal != null && heal.ReturnType == typeof(int))
			{
				MonoModHooks.Add(heal, OnHeal);
				HealingFound = true;
			}
			else
				Mod.Logger.Warn("Thorium's healing wasn't found, so healing gives no proficiency and the nodes about healing teammates do nothing.");

			// bool ApplyEmpowerment(ThoriumPlayer bard, ThoriumPlayer target, byte type, byte level, short duration)
			var empower = ModLoader.GetMod("ThoriumMod").Code.GetType("ThoriumMod.Empowerments.EmpowermentLoader")
				?.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(m => m.Name == "ApplyEmpowerment" && !m.IsGenericMethodDefinition
					&& m.GetParameters() is { Length: 5 } p && typeof(ModPlayer).IsAssignableFrom(p[0].ParameterType) && p[4].ParameterType == typeof(short));
			if (empower == null)
				return;
			MonoModHooks.Modify(empower, il =>
			{
				var c = new ILCursor(il);
				c.Emit(OpCodes.Ldarg_0);
				c.Emit(OpCodes.Ldarg, 4);
				c.EmitDelegate(Lengthen);
				c.Emit(OpCodes.Starg, 4);
			});
			EmpowermentsFound = true;
		}

		private static short Lengthen(ModPlayer bard, short duration) =>
			bard?.Player.GetModPlayer<ThoriumAbilitiesPlayer>().LongEmpowerments == true ? (short)Math.Min(duration * 3 / 2, short.MaxValue) : duration;

		public override void PostSetupContent()
		{
			thorium = ModLoader.GetMod("ThoriumMod");
			foreach (ModPlayer p in thorium.GetContent<ModPlayer>())
				if (p.Name == "ThoriumPlayer")
					template = p;
			try
			{
				ParameterExpression player = Expression.Parameter(typeof(ModPlayer)), amount = Expression.Parameter(typeof(int));
				giveInspiration = Expression.Lambda<Action<ModPlayer, int>>(Expression.Call(Expression.Convert(player, template.GetType()), "HealInspiration", null,
					amount, Expression.Constant(false)), player, amount).Compile();
			}
			catch (Exception e) when (e is ArgumentException or InvalidOperationException or NullReferenceException)
			{
				Mod.Logger.Warn("Thorium's Inspiration wasn't found, so Standing Ovation and Encore do nothing.");
			}
		}

		private static int OnHeal(HealLife orig, Player target, int amount, Player healer, bool healOverMax, bool statistics)
		{
			bool teammate = healer != null && healer.whoAmI == Main.myPlayer && target.whoAmI != healer.whoAmI;
			bool rescue = target.statLife < target.statLifeMax2 * 0.05f;
			if (teammate)
				amount = ThoriumAbilities.Boost(healer, target, amount);
			int before = target.statLife;
			int healed = orig(target, amount, healer, healOverMax, statistics);
			if (healed > 0 && teammate)
			{
				bool toFull = before < target.statLifeMax2 && before + healed >= target.statLifeMax2;
				ThoriumAbilities.Healed(healer, healed, rescue, toFull);
				healer.GetModPlayer<SupportPlayer>().HealedTeammate(target, healed, toFull);
			}
			return healed;
		}

		public static void GiveInspiration(Player p, int amount) => giveInspiration?.Invoke(p.GetModPlayer(template), amount);

		/// <summary>Thorium's own calls for other mods, for bonuses that last until the next tick.</summary>
		public static void Bonus(string call, Player p, object value) => thorium.Call(call, p, value);

		public override void Unload()
		{
			thorium = null;
			template = null;
			giveInspiration = null;
			HealingFound = EmpowermentsFound = false;
		}
	}

	public class SupportPlayer : ModPlayer
	{
		private const float TeamRange = 40 * 16f;
		private const int GuardTicks = 4 * 60;

		private int hitsForOvation, priestHits, lifeBackTimer, healXPTimer, guardTimer, teammates;
		private float guard, healCarry;
		private readonly uint[] soothed = new uint[Main.maxPlayers + 1]; // Bedside Manner: when each player was last soothed

		private ProficiencyPlayer Web => Player.GetModPlayer<ProficiencyPlayer>();

		private float Node(NodeEffect effect) => Web.Value(WeaponType.Added, effect);

		private float Devotion => Player.GetModPlayer<LevelPlayer>().Pow(StatType.Devotion) * LevelingConfig.Instance.StatPowerMultiplier;

		// Thorium clears its values in ResetEffects and reads them later in the tick.
		public override void PostUpdateEquips()
		{
			if (lifeBackTimer > 0)
				lifeBackTimer--;
			if (healXPTimer > 0)
				healXPTimer--;
			if (guardTimer > 0)
			{
				guardTimer--;
				Player.GetModPlayer<DamageReductionCap>().ProgressionDR += guard;
			}
			teammates = CountTeammates();

			float devotion = Devotion;
			Player.GetDamage(SupportWeb.Symphonic) += devotion * 0.015f;
			Player.GetDamage(SupportWeb.Radiant) += devotion * 0.015f;
			Player.GetCritChance(SupportWeb.Symphonic) += Player.GetModPlayer<LevelPlayer>().Pow(StatType.Wisdom) * 0.5f * LevelingConfig.Instance.StatPowerMultiplier;

			Bonus("BonusBardInspirationMax", Whole(Node(SupportWeb.Inspiration)));
			Bonus("BonusBardEmpowermentRange", Whole(Node(SupportWeb.EmpowermentRange) * 16f));
			int time = Whole(Node(SupportWeb.EmpowermentTime) * 60f);
			if (time > 0)
				ThoriumLink.Bonus("BonusBardEmpowermentDuration", Player, (short)time);
			Bonus("BonusHealerHealBonus", Whole(devotion / 25f) + Whole(Node(SupportWeb.HealBonus)) + Whole(Node(SupportWeb.BattlePriest) * priestHits));
		}

		private void Bonus(string call, int value)
		{
			if (value > 0)
				ThoriumLink.Bonus(call, Player, value);
		}

		/// <summary>Rounds down, but not from 1.9999 to 1.</summary>
		private static int Whole(float value) => (int)(value + 0.001f);

		private int CountTeammates()
		{
			int count = 0;
			foreach (Player other in Main.ActivePlayers)
				if (other.whoAmI != Player.whoAmI && !other.dead && (other.team == Player.team || Player.team == 0) && other.WithinRange(Player.Center, TeamRange))
					count++;
			return count;
		}

		public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers) =>
			AddStageBonus(ModSupport.AddedWeaponMask(item.type), ref modifiers);

		public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (proj.TryGetGlobalProjectile(out ProficiencyGlobalProjectile shot) && shot.Type == WeaponType.Added)
				AddStageBonus(shot.Mask, ref modifiers);
		}

		private void AddStageBonus(int buckets, ref NPC.HitModifiers modifiers)
		{
			if (Has(buckets, SupportWeb.Bard))
				modifiers.SourceDamage += (teammates == 0 ? Node(SupportWeb.SoloSpot) : Node(SupportWeb.Ensemble) * Math.Min(teammates, 3))
					+ Player.GetModPlayer<ThoriumAbilitiesPlayer>().FullHouseBonus;
		}

		public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => AfterHit(ModSupport.AddedWeaponMask(item.type), target, hit.Crit);

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (proj.TryGetGlobalProjectile(out ProficiencyGlobalProjectile shot) && shot.Type == WeaponType.Added)
				AfterHit(shot.Mask, target, hit.Crit);
		}

		private void AfterHit(int buckets, NPC target, bool crit)
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			if (ModSupport.IsDummy(target) && target.type != NPCID.TargetDummy && Has(buckets, SupportWeb.Bard))
				Player.GetModPlayer<ThoriumSecretsPlayer>().OnDummyHit(target);
			if (target.immortal || ModSupport.IsDummy(target))
				return;
			if (Has(buckets, SupportWeb.Bard))
				Player.GetModPlayer<ThoriumAbilitiesPlayer>().HitWithInstrument(buckets, target);
			if (Has(buckets, SupportWeb.Healer))
			{
				priestHits = Math.Min(priestHits + 1, 5);
				if (crit)
					Player.GetModPlayer<ThoriumAbilitiesPlayer>().RadiantCrit(teammates);
			}
			if (Has(buckets, SupportWeb.Bard) && ++hitsForOvation >= 10)
			{
				hitsForOvation = 0;
				if (Main.rand.NextFloat() < Node(SupportWeb.Ovation))
					ThoriumLink.GiveInspiration(Player, 1);
			}
		}

		private static bool Has(int buckets, int bucket) => (buckets & 1 << bucket) != 0;

		/// <summary>On the healer's own client, after a teammate really got life back.</summary>
		internal void HealedTeammate(Player target, int healed, bool toFull)
		{
			// Healing earns what a hit with the same weapon would. A heal that reaches several teammates, or keeps ticking, counts
			// once for each use of the weapon.
			Item held = Player.HeldItem;
			int use = ProficiencyData.Classify(held) == WeaponType.Added ? Math.Max(held.useAnimation, held.useTime) : LevelingConfig.Instance.ProficiencyStandardUseTicks;
			if (healXPTimer == 0)
			{
				healXPTimer = Math.Max(use, 10);
				Web.EarnFromUse(WeaponType.Added, use);
			}
			priestHits = 0;

			healCarry += healed * Node(SupportWeb.SharedLight);
			if (lifeBackTimer == 0 && target.WithinRange(Player.Center, TeamRange) && Node(SupportWeb.LifeBack) > 0f)
			{
				lifeBackTimer = 60;
				healCarry += Node(SupportWeb.LifeBack);
			}
			int self = Whole(healCarry);
			if (self > 0)
			{
				healCarry -= self;
				if (Player.statLife < Player.statLifeMax2)
					Player.Heal(self);
			}

			float angel = Node(SupportWeb.GuardianAngel);
			if (angel > 0f)
				((RPGLevelingThorium)Mod).Send(ThoriumMessage.Guard, target.whoAmI, angel);
			if (toFull && ThoriumAbilities.Has(Player, ThoriumAbilities.Overflow))
				((RPGLevelingThorium)Mod).Send(ThoriumMessage.Overflow, target.whoAmI);
			if (ThoriumAbilities.Has(Player, ThoriumAbilities.BedsideManner) && Main.GameUpdateCount - soothed[target.whoAmI] >= 60)
			{
				soothed[target.whoAmI] = Main.GameUpdateCount;
				((RPGLevelingThorium)Mod).Send(ThoriumMessage.Soothe, target.whoAmI);
			}
		}

		/// <summary>Guardian Angel, on the healed player's own client.</summary>
		internal void Guard(float reduction)
		{
			guard = guardTimer > 0 ? Math.Max(guard, reduction) : reduction;
			guardTimer = GuardTicks;
			Player.AddBuff(ModContent.BuffType<GuardianAngelBuff>(), GuardTicks);
		}

		public override void UpdateDead() => guardTimer = priestHits = 0;
	}

	/// <summary>Only shows that Guardian Angel is active; SupportPlayer applies it.</summary>
	public class GuardianAngelBuff : ModBuff
	{
		public override string Texture => "Terraria/Images/Buff_" + BuffID.PaladinsShield;

		public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;
	}
}
