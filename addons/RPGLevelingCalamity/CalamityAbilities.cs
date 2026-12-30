using System;
using System.Linq;
using System.Linq.Expressions;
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
		public const string StrikesKey = "calamityStealthStrikes", RevengeanceBossesKey = "calamityRevengeanceBosses";

		public static AbilityId? VanishingAct, ColdFury;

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

		public override void Unload() => VanishingAct = ColdFury = null;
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

	public class CalamityAbilitiesPlayer : ModPlayer
	{
		private const int VanishTicks = 120;
		private const float VanishSpeed = 0.15f;
		private const int VanishAggro = 400;
		private const float FuryHeal = 0.08f;

		private int vanishTimer;
		private bool struck, raging, adrenaline;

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
				(raging, adrenaline) = (rageNow, adrenalineNow);
			}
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

		public override void UpdateDead() => vanishTimer = 0;
	}
}
