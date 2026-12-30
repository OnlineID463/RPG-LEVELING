using System;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using RPGLeveling.Common.Abilities;
using RPGLeveling.Common.NPCs;
using RPGLeveling.Common.Players;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLevelingCalamity
{
	/// <summary>Abilities and titles for Calamity players (Damar, 30 Dec). Titles stay out of every description, like the
	/// main mod's.</summary>
	public class CalamityAbilities : ModSystem
	{
		public const string StrikesKey = "calamityStealthStrikes", RevengeanceBossesKey = "calamityRevengeanceBosses",
			AdrenalineKey = "calamityAdrenaline", DefenseHitsKey = "calamityDefenseHits";

		public static AbilityId? VanishingAct, ColdFury, KeepYourCool, ShakeItOff;

		public override void PostSetupContent()
		{
			Mod calamity = ModLoader.GetMod("CalamityMod");
			if (CalamityStealth.Find(calamity))
				VanishingAct = ModSupport.AddAbility(Mod, "VanishingAct", "Vanishing Act", AbilityCategory.Combat,
					AbilityTag.Mobility | AbilityTag.Defense | AbilityTag.Class, 2, ItemID.SmokeBomb,
					"A stealth strike gives +15% move speed for 2 s, and enemies are much less likely to target you for as long", false,
					Requirement.Count(StrikesKey, 200, "Use 200 stealth strikes"));
			else
				Mod.Logger.Warn("Calamity's stealth values weren't found, so Vanishing Act is left out.");

			if (CalamityRage.Find(calamity))
				ColdFury = ModSupport.AddAbility(Mod, "ColdFury", "Cold Fury", AbilityCategory.Defense, AbilityTag.Defense, 3, ItemID.FrostCore,
					"Using Rage or Adrenaline heals you for 8% of your max life", false,
					Requirement.Count(RevengeanceBossesKey, 5, "Beat 5 bosses in Revengeance or Death"));
			else
				Mod.Logger.Warn("Calamity's Rage and Adrenaline values weren't found, so Cold Fury is left out.");

			if (ColdFury != null && CalamityAdrenaline.Find(calamity))
				KeepYourCool = ModSupport.AddAbility(Mod, "KeepYourCool", "Keep Your Cool", AbilityCategory.Defense, AbilityTag.Defense | AbilityTag.Offense, 3, ItemID.IceCream,
					"A hit never costs you more than half of your Adrenaline", false,
					Requirement.Count(AdrenalineKey, 50, "Use Adrenaline 50 times"));
			else
				Mod.Logger.Warn("Calamity's Adrenaline meter wasn't found, so Keep Your Cool is left out.");

			if (CalamityDefenseDamage.Find(calamity))
				ShakeItOff = ModSupport.AddAbility(Mod, "ShakeItOff", "Shake It Off", AbilityCategory.Defense, AbilityTag.Defense, 2, ItemID.ArmorPolish,
					"Defense damage wears off twice as fast", false,
					Requirement.Count(DefenseHitsKey, 200, "Take 200 hits that damage your defense"));
			else
				Mod.Logger.Warn("Calamity's defense damage values weren't found, so Shake It Off is left out.");

			int devourer = TypeOf(calamity, "DevourerofGodsHead"), witch = TypeOf(calamity, "SupremeCalamitas");
			ModSupport.BossBeaten += (player, type) =>
			{
				if (CalamitySupport.Revengeance)
					player.GetModPlayer<AbilityPlayer>().Add(RevengeanceBossesKey);
				if (type == devourer)
					player.GetModPlayer<TitlePlayer>().Earn("Godslayer");
				if (type == witch)
					player.GetModPlayer<TitlePlayer>().Earn("Witch's Equal");
			};
		}

		private static int TypeOf(Mod mod, string npc) => mod.TryFind(npc, out ModNPC m) ? m.Type : -1;

		public override void Unload() => VanishingAct = ColdFury = KeepYourCool = ShakeItOff = null;
	}

	/// <summary>Reads whether Calamity's Rage and Adrenaline are running.</summary>
	public static class CalamityRage
	{
		private static ModPlayer player;
		private static Func<ModPlayer, bool> rage, adrenaline;

		public static bool Find(Mod calamity)
		{
			player = calamity.GetContent<ModPlayer>().FirstOrDefault(p => p.Name == "CalamityPlayer");
			if (player == null)
				return false;
			try
			{
				var p = Expression.Parameter(typeof(ModPlayer));
				Func<ModPlayer, bool> Read(string field) =>
					Expression.Lambda<Func<ModPlayer, bool>>(Expression.Field(Expression.Convert(p, player.GetType()), field), p).Compile();
				rage = Read("rageModeActive");
				adrenaline = Read("adrenalineModeActive");
				return true;
			}
			catch (Exception e) when (e is ArgumentException or InvalidOperationException)
			{
				return false; // a Calamity version with other names
			}
		}

		public static bool Rage(Player p) => rage(p.GetModPlayer(player));
		public static bool Adrenaline(Player p) => adrenaline(p.GetModPlayer(player));
	}

	/// <summary>Number fields of Calamity's own player class, some of them internal, read and written by name.</summary>
	public class CalamityField<T>
	{
		private readonly ModPlayer player;
		private readonly Func<ModPlayer, T> get;
		private readonly Action<ModPlayer, T> set;

		private CalamityField(ModPlayer player, FieldInfo field)
		{
			this.player = player;
			var p = Expression.Parameter(typeof(ModPlayer));
			var v = Expression.Parameter(typeof(T));
			var f = Expression.Field(Expression.Convert(p, player.GetType()), field);
			get = Expression.Lambda<Func<ModPlayer, T>>(f, p).Compile();
			set = Expression.Lambda<Action<ModPlayer, T>>(Expression.Assign(f, v), p, v).Compile();
		}

		/// <summary>Null in a Calamity version without this field.</summary>
		public static CalamityField<T> Find(Mod calamity, string name)
		{
			ModPlayer player = calamity.GetContent<ModPlayer>().FirstOrDefault(p => p.Name == "CalamityPlayer");
			FieldInfo field = player?.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			return field?.FieldType == typeof(T) ? new CalamityField<T>(player, field) : null;
		}

		public T Get(Player p) => get(p.GetModPlayer(player));
		public void Set(Player p, T value) => set(p.GetModPlayer(player), value);
	}

	/// <summary>The Adrenaline meter.</summary>
	public static class CalamityAdrenaline
	{
		public static CalamityField<float> Meter, Max;

		public static bool Find(Mod calamity) =>
			(Meter = CalamityField<float>.Find(calamity, "adrenaline")) != null && (Max = CalamityField<float>.Find(calamity, "adrenalineMax")) != null;
	}

	/// <summary>Defense damage: after a hit it waits Delay ticks, then wears off over Recovery ticks.</summary>
	public static class CalamityDefenseDamage
	{
		public static CalamityField<int> Delay, Recovery;

		public static bool Find(Mod calamity) =>
			(Delay = CalamityField<int>.Find(calamity, "defenseDamageDelayFrames")) != null
			&& (Recovery = CalamityField<int>.Find(calamity, "defenseDamageRecoveryFrames")) != null;
	}

	public class CalamityAbilitiesPlayer : ModPlayer
	{
		private const int VanishTicks = 120;
		private const float VanishSpeed = 0.15f;
		private const int VanishAggro = 400;
		private const float FuryHeal = 0.08f;

		private int vanishTimer;
		private bool struck, raging, adrenaline;
		private float meter;
		private int delay, recovery;

		public void Vanish() => vanishTimer = VanishTicks;

		private bool Has(AbilityId? ability) => ability is AbilityId id && Player.GetModPlayer<AbilityPlayer>().Has(id);

		public override void PostUpdateEquips()
		{
			if (vanishTimer <= 0)
				return;
			vanishTimer--;
			Player.moveSpeed += VanishSpeed;
			Player.aggro -= VanishAggro;
		}

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			if (CalamityAbilities.VanishingAct != null)
			{
				bool now = CalamityStealth.Struck(Player);
				if (now && !struck)
					OnStealthStrike();
				struck = now;
			}
			if (CalamityAbilities.ColdFury != null)
			{
				bool rageNow = CalamityRage.Rage(Player), adrenalineNow = CalamityRage.Adrenaline(Player);
				if ((rageNow && !raging || adrenalineNow && !adrenaline) && !Player.dead && Has(CalamityAbilities.ColdFury))
					Player.Heal((int)(Player.statLifeMax2 * FuryHeal));
				if (adrenalineNow && !adrenaline)
					Player.GetModPlayer<AbilityPlayer>().Add(CalamityAbilities.AdrenalineKey);
				if (CalamityAbilities.KeepYourCool != null)
					KeepCool(adrenalineNow || adrenaline);
				(raging, adrenaline) = (rageNow, adrenalineNow);
			}
			if (CalamityAbilities.ShakeItOff != null)
				ShakeOff();
		}

		/// <summary>Only a hit takes a big bite out of the meter in one tick, so that's what this looks for: a hit fully stopped
		/// by one of Calamity's shields costs Adrenaline too, but never reaches OnHurt.</summary>
		private void KeepCool(bool inUse)
		{
			float now = CalamityAdrenaline.Meter.Get(Player), half = meter / 2f;
			if (now < half && !inUse && !Player.dead && meter > CalamityAdrenaline.Max.Get(Player) * 0.02f && Has(CalamityAbilities.KeepYourCool))
				CalamityAdrenaline.Meter.Set(Player, now = half);
			meter = now;
		}

		/// <summary>Takes a second tick off whatever Calamity just took one off, but leaves the last one to Calamity, which then
		/// clears the rest of it.</summary>
		private void ShakeOff()
		{
			int delayNow = CalamityDefenseDamage.Delay.Get(Player), recoveryNow = CalamityDefenseDamage.Recovery.Get(Player);
			if (delayNow > delay)
				Player.GetModPlayer<AbilityPlayer>().Add(CalamityAbilities.DefenseHitsKey);
			if (Has(CalamityAbilities.ShakeItOff))
			{
				if (delayNow == delay - 1 && delayNow > 0)
					CalamityDefenseDamage.Delay.Set(Player, --delayNow);
				if (recoveryNow == recovery - 1 && recoveryNow > 1)
					CalamityDefenseDamage.Recovery.Set(Player, --recoveryNow);
			}
			(delay, recovery) = (delayNow, recoveryNow);
		}

		private void OnStealthStrike()
		{
			Player.GetModPlayer<AbilityPlayer>().Add(CalamityAbilities.StrikesKey);
			Player.GetModPlayer<CalamitySecretsPlayer>().OnStealthStrike();
			if (!Has(CalamityAbilities.VanishingAct))
				return;
			Vanish();
			((RPGLevelingCalamity)Mod).SendVanish();
		}

		public override void UpdateDead()
		{
			vanishTimer = 0;
			meter = 0f;
		}
	}
}
