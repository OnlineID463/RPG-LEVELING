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

namespace RPGLevelingThorium
{
	/// <summary>Abilities and titles for Bards and Healers (Damar, 30 Dec: "the abilities sound good"). Titles stay out of
	/// every description, like the main mod's.</summary>
	public class ThoriumAbilities : ModSystem
	{
		public const string RanOutKey = "thoriumRanOut", NotesKey = "thoriumNotes", HealedLifeKey = "thoriumHealedLife", HealsKey = "thoriumHeals",
			RescuesKey = "thoriumRescues";

		private const int RescuesForTitle = 25;

		private static readonly string[] Primordials = { "Aquaius", "Omnicide", "SlagFury", "DreamEater" };

		public static AbilityId? Encore, FullHouse, Triage, BedsideManner;

		public override void PostSetupContent()
		{
			Mod thorium = ModLoader.GetMod("ThoriumMod");
			if (BardState.Find(thorium))
			{
				Encore = ModSupport.AddAbility(Mod, "Encore", "Encore", AbilityCategory.Class, AbilityTag.Support | AbilityTag.Class, 3, ItemID.MagicalHarp,
					"Running out of Inspiration for your instrument gives a quarter of it back (20 second cooldown)", false,
					Requirement.Count(RanOutKey, 100, "Run out of Inspiration 100 times"));
				FullHouse = ModSupport.AddAbility(Mod, "FullHouse", "Full House", AbilityCategory.Class, AbilityTag.Offense | AbilityTag.Class, 3, ItemID.DiscoBall,
					"+2% symphonic damage for each different empowerment on you, up to +10%", false,
					Requirement.Count(NotesKey, 1000, "Play 1,000 notes on Thorium's instruments"));
			}
			else
				Mod.Logger.Warn("Thorium's Inspiration or empowerments weren't found, so Encore and Full House are left out.");

			if (ThoriumLink.HealingFound)
			{
				Triage = ModSupport.AddAbility(Mod, "Triage", "Triage", AbilityCategory.Class, AbilityTag.Support | AbilityTag.Class, 3, ItemID.AdhesiveBandage,
					"Your heals are 25% stronger on allies below 30% life", false,
					Requirement.Count(HealedLifeKey, 10000, "Heal allies for 10,000 life"));
				BedsideManner = ModSupport.AddAbility(Mod, "BedsideManner", "Bedside Manner", AbilityCategory.Class, AbilityTag.Support | AbilityTag.Class, 2, ItemID.NurseHat,
					"Healing an ally also takes 1 second off their debuffs, at most once a second for each ally. Potion Sickness and other debuffs the Nurse can't remove stay", false,
					Requirement.Count(HealsKey, 500, "Heal allies 500 times"));
			}

			string[] keys = Primordials.Where(n => thorium.TryFind(n, out ModNPC _)).Select(n => AbilityData.BossKey(thorium.Find<ModNPC>(n).Type)).ToArray();
			ModSupport.BossBeaten += (player, type) =>
			{
				var ap = player.GetModPlayer<AbilityPlayer>();
				if (keys.Length == Primordials.Length && keys.All(k => ap.Count(k) > 0))
					player.GetModPlayer<TitlePlayer>().Earn("Ragnarok Breaker");
				if (player.GetModPlayer<ThoriumAbilitiesPlayer>().PlayedEveryKind)
					player.GetModPlayer<TitlePlayer>().Earn("One-Man Band");
			};
		}

		public static bool Has(Player p, AbilityId? ability) => ability is AbilityId id && p.GetModPlayer<AbilityPlayer>().Has(id);

		/// <summary>On the healer's own client, before a heal reaches a teammate.</summary>
		internal static int Boost(Player healer, Player target, int amount) =>
			target.statLife * 10 < target.statLifeMax2 * 3 && Has(healer, Triage) ? (int)MathF.Ceiling(amount * 1.25f) : amount;

		/// <summary>On the healer's own client, after a teammate really got life back.</summary>
		internal static void Healed(Player healer, int healed, bool rescue)
		{
			var ap = healer.GetModPlayer<AbilityPlayer>();
			ap.Add(HealedLifeKey, healed);
			ap.Add(HealsKey);
			if (!rescue)
				return;
			ap.Add(RescuesKey);
			if (ap.Count(RescuesKey) >= RescuesForTitle)
				healer.GetModPlayer<TitlePlayer>().Earn("Miracle Worker");
		}

		public override void Unload() => Encore = FullHouse = Triage = BedsideManner = null;
	}

	/// <summary>A Bard's Inspiration and empowerments, read by name from Thorium's player.</summary>
	public static class BardState
	{
		private static ModPlayer template;
		private static Type bardItem;
		private static Func<ModPlayer, int> resource, resourceMax, empowerments;
		private static Func<ModItem, int> cost;

		public static bool Find(Mod thorium)
		{
			template = thorium.GetContent<ModPlayer>().FirstOrDefault(p => p.Name == "ThoriumPlayer");
			bardItem = thorium.Code.GetType("ThoriumMod.Items.BardItem");
			PropertyInfo price = bardItem?.GetProperty("InspirationCost");
			const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
			FieldInfo data = template?.GetType().GetField("Empowerments", any), active = data?.FieldType.GetField("ActiveEmpowerments", any);
			if (price == null || active == null)
				return false;
			try
			{
				var p = Expression.Parameter(typeof(ModPlayer));
				var player = Expression.Convert(p, template.GetType());
				Func<ModPlayer, int> Read(Expression value) => Expression.Lambda<Func<ModPlayer, int>>(value, p).Compile();
				resource = Read(Expression.Field(player, "bardResource"));
				resourceMax = Read(Expression.Field(player, "bardResourceMax2"));
				empowerments = Read(Expression.Property(Expression.Field(Expression.Field(player, data), active), "Count"));
				var i = Expression.Parameter(typeof(ModItem));
				cost = Expression.Lambda<Func<ModItem, int>>(Expression.Property(Expression.Convert(i, bardItem), price), i).Compile();
				return true;
			}
			catch (Exception e) when (e is ArgumentException or InvalidOperationException)
			{
				return false; // a Thorium version with other names
			}
		}

		public static int Inspiration(Player p) => resource(p.GetModPlayer(template));
		public static int InspirationMax(Player p) => resourceMax(p.GetModPlayer(template));
		public static int Empowerments(Player p) => empowerments(p.GetModPlayer(template));

		/// <summary>What one note costs, or 0 for anything that isn't an instrument. Some say 0, so those count as 1.</summary>
		public static int Cost(Item item) => item.ModItem is ModItem m && bardItem.IsInstanceOfType(m) && item.damage > 0 ? Math.Max(1, cost(m)) : 0;
	}

	public class ThoriumAbilitiesPlayer : ModPlayer
	{
		private const int EncoreRest = 20 * 60;
		private const int AllKinds = 0b11111;

		private int inspiration, encoreRest, kindsPlayed, noBossTicks;

		/// <summary>This player hit something in the current boss fight with every kind of instrument.</summary>
		public bool PlayedEveryKind => kindsPlayed == AllKinds;

		public float FullHouseBonus => ThoriumAbilities.Has(Player, ThoriumAbilities.FullHouse) ? Math.Min(BardState.Empowerments(Player), 5) * 0.02f : 0f;

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			if (kindsPlayed != 0 && (noBossTicks = BossUtil.AnyBossAlive() ? 0 : noBossTicks + 1) > 300)
				kindsPlayed = 0;
			if (encoreRest > 0)
				encoreRest--;
			if (ThoriumAbilities.Encore == null)
				return;
			int now = BardState.Inspiration(Player), cost = BardState.Cost(Player.HeldItem);
			// Only a note spends Inspiration, so changing to a more expensive instrument doesn't count.
			if (cost > 0 && now < cost && now < inspiration && inspiration >= cost && !Player.dead)
			{
				Player.GetModPlayer<AbilityPlayer>().Add(ThoriumAbilities.RanOutKey);
				if (encoreRest == 0 && ThoriumAbilities.Has(Player, ThoriumAbilities.Encore))
				{
					encoreRest = EncoreRest;
					ThoriumLink.GiveInspiration(Player, Math.Max(1, BardState.InspirationMax(Player) / 4));
					now = BardState.Inspiration(Player);
				}
			}
			inspiration = now;
		}

		/// <summary>A hit with an instrument, on this player's own client.</summary>
		public void HitWithInstrument(int buckets, NPC target)
		{
			if (BossUtil.IsBoss(target))
			{
				kindsPlayed |= buckets & AllKinds;
				noBossTicks = 0;
			}
		}

		/// <summary>Bedside Manner, on the healed player's own client.</summary>
		public void Soothe()
		{
			for (int i = 0; i < Player.MaxBuffs; i++)
			{
				int type = Player.buffType[i];
				if (type > 0 && Main.debuff[type] && !Main.buffNoTimeDisplay[type] && !BuffID.Sets.NurseCannotRemoveDebuff[type] && Player.buffTime[i] > 1)
					Player.buffTime[i] = Math.Max(1, Player.buffTime[i] - 60);
			}
		}
	}

	public class NoteCounter : GlobalItem
	{
		public override bool AppliesToEntity(Item item, bool lateInstantiation) => lateInstantiation && item.ModItem?.Mod.Name == "ThoriumMod";

		public override void UseAnimation(Item item, Player player)
		{
			int buckets = ModSupport.AddedWeaponMask(item.type);
			if (player.whoAmI != Main.myPlayer || (buckets & 1 << SupportWeb.Bard) == 0)
				return;
			player.GetModPlayer<AbilityPlayer>().Add(ThoriumAbilities.NotesKey);
			player.GetModPlayer<ThoriumSecretsPlayer>().OnNote(buckets);
		}
	}
}
