using System;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.Xna.Framework;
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
			RescuesKey = "thoriumRescues",
			SoundCheckKey = "thoriumSoundCheck", TopUpsKey = "thoriumTopUps", RadiantCritsKey = "thoriumRadiantCrits", ExhaustedKey = "thoriumExhausted";

		private const int RescuesForTitle = 25;

		private static readonly string[] Primordials = { "Aquaius", "Omnicide", "SlagFury", "DreamEater" };

		public static AbilityId? Encore, FullHouse, Triage, BedsideManner, SoundCheck, DoubleAct, Overflow, SelfCare, GoodArm;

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
				if (ThoriumLink.EmpowermentsFound)
					SoundCheck = ModSupport.AddAbility(Mod, "SoundCheck", "Sound Check", AbilityCategory.Class, AbilityTag.Support | AbilityTag.Class, 2, ItemID.Megaphone,
						"Your first note after 5 seconds without playing gives empowerments that last 50% longer", false,
						Requirement.Count(SoundCheckKey, 100, "Start playing after 5 seconds of silence 100 times"));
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
				DoubleAct = ModSupport.AddAbility(Mod, "DoubleAct", "Double Act", AbilityCategory.Class, AbilityTag.Offense | AbilityTag.Support | AbilityTag.Class, 3, ItemID.Harp,
					"Playing a note makes your next heal on an ally 20% stronger. Healing an ally makes your next note deal 20% more damage", false,
					Requirement.Count(NotesKey, 500, "Play 500 notes on Thorium's instruments"), Requirement.Count(HealsKey, 250, "Heal allies 250 times"));
				Overflow = ModSupport.AddAbility(Mod, "Overflow", "Overflow", AbilityCategory.Class, AbilityTag.Support | AbilityTag.Class, 3, ItemID.LifeforcePotion,
					"Healing an ally to full life gives them +6 defense for 5 seconds", false,
					Requirement.Count(TopUpsKey, 100, "Heal allies to full life 100 times"));
			}

			SelfCare = ModSupport.AddAbility(Mod, "SelfCare", "Self Care", AbilityCategory.Class, AbilityTag.Support | AbilityTag.Class, 2, ItemID.HandWarmer,
				"With no allies nearby, your radiant critical hits heal you for 2 life, at most once a second", false,
				Requirement.Count(RadiantCritsKey, 300, "Land 300 radiant critical hits"));
			if (ThrowerState.Find(thorium))
				GoodArm = ModSupport.AddAbility(Mod, "GoodArm", "Good Arm", AbilityCategory.Class, AbilityTag.Offense | AbilityTag.Class, 2, ItemID.PowerGlove,
					"Thorium's throwing exhaustion wears off 30% faster", false,
					Requirement.Count(ExhaustedKey, 25, "Become exhausted from throwing 25 times"));
			else
				Mod.Logger.Warn("Thorium's throwing exhaustion wasn't found, so Good Arm is left out.");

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
		internal static int Boost(Player healer, Player target, int amount)
		{
			float times = 1f;
			if (target.statLife * 10 < target.statLifeMax2 * 3 && Has(healer, Triage))
				times += 0.25f;
			if (healer.GetModPlayer<ThoriumAbilitiesPlayer>().HealAfterNote)
				times += 0.2f;
			return times > 1f ? (int)MathF.Ceiling(amount * times - 0.001f) : amount;
		}

		/// <summary>On the healer's own client, after a teammate really got life back.</summary>
		internal static void Healed(Player healer, int healed, bool rescue, bool toFull)
		{
			var ap = healer.GetModPlayer<AbilityPlayer>();
			ap.Add(HealedLifeKey, healed);
			ap.Add(HealsKey);
			healer.GetModPlayer<ThoriumAbilitiesPlayer>().HealedAlly();
			if (toFull)
				ap.Add(TopUpsKey);
			if (!rescue)
				return;
			ap.Add(RescuesKey);
			if (ap.Count(RescuesKey) >= RescuesForTitle)
				healer.GetModPlayer<TitlePlayer>().Earn("Miracle Worker");
		}

		public override void Unload() => Encore = FullHouse = Triage = BedsideManner = SoundCheck = DoubleAct = Overflow = SelfCare = GoodArm = null;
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

	/// <summary>A Thrower's exhaustion, by name from Thorium's player.</summary>
	public static class ThrowerState
	{
		private static ModPlayer template;
		private static Action<ModPlayer, float> recover;
		private static Func<ModPlayer, bool> exhausted;

		public static bool Find(Mod thorium)
		{
			template = thorium.GetContent<ModPlayer>().FirstOrDefault(p => p.Name == "ThoriumPlayer");
			if (template == null)
				return false;
			try
			{
				ParameterExpression p = Expression.Parameter(typeof(ModPlayer)), amount = Expression.Parameter(typeof(float));
				var player = Expression.Convert(p, template.GetType());
				recover = Expression.Lambda<Action<ModPlayer, float>>(Expression.AddAssign(Expression.Field(player, "throwerExhaustionRegenBonus"), amount), p, amount).Compile();
				exhausted = Expression.Lambda<Func<ModPlayer, bool>>(Expression.Field(player, "throwerExhaustionPenalty"), p).Compile();
				return true;
			}
			catch (Exception e) when (e is ArgumentException or InvalidOperationException)
			{
				return false;
			}
		}

		/// <summary>Until the next tick.</summary>
		public static void RecoverFaster(Player p, float amount) => recover(p.GetModPlayer(template), amount);
		public static bool Exhausted(Player p) => exhausted(p.GetModPlayer(template));
	}

	public class ThoriumAbilitiesPlayer : ModPlayer
	{
		private const int EncoreRest = 20 * 60;
		private const int Silence = 5 * 60, SoundCheckWindow = 2 * 60, OverflowTicks = 5 * 60;
		private const int AllKinds = 0b11111;

		private int inspiration, encoreRest, kindsPlayed, noBossTicks;
		private int silentFor, soundCheckTimer, overflowTimer, selfCareRest;
		private bool noteBeforeHeal, healBeforeNote, strongNote, wasExhausted;
		private uint boostedHealTick;

		/// <summary>This player hit something in the current boss fight with every kind of instrument.</summary>
		public bool PlayedEveryKind => kindsPlayed == AllKinds;

		public float FullHouseBonus => ThoriumAbilities.Has(Player, ThoriumAbilities.FullHouse) ? Math.Min(BardState.Empowerments(Player), 5) * 0.02f : 0f;

		/// <summary>Sound Check. Runs on every client, as each one times the empowerments it gets by itself.</summary>
		public bool LongEmpowerments => soundCheckTimer > 0;

		/// <summary>Double Act: a note was played since the last heal. One heal can reach several allies, so it lasts for that whole tick.</summary>
		public bool HealAfterNote => (noteBeforeHeal || boostedHealTick == Main.GameUpdateCount) && ThoriumAbilities.Has(Player, ThoriumAbilities.DoubleAct);

		/// <summary>Double Act: the note being played now follows a heal.</summary>
		public bool StrongNote => strongNote;

		public void HealedAlly()
		{
			if (noteBeforeHeal)
				boostedHealTick = Main.GameUpdateCount;
			noteBeforeHeal = false;
			healBeforeNote = true;
		}

		public void OnNote()
		{
			bool afterSilence = silentFor >= Silence;
			silentFor = 0;
			soundCheckTimer = afterSilence && ThoriumAbilities.Has(Player, ThoriumAbilities.SoundCheck) ? SoundCheckWindow : 0;
			strongNote = healBeforeNote && ThoriumAbilities.Has(Player, ThoriumAbilities.DoubleAct);
			healBeforeNote = false;
			noteBeforeHeal = true;
			if (afterSilence && Player.whoAmI == Main.myPlayer)
				Player.GetModPlayer<AbilityPlayer>().Add(ThoriumAbilities.SoundCheckKey);
		}

		/// <summary>Overflow, on the healed player's own client.</summary>
		public void Overflow()
		{
			overflowTimer = OverflowTicks;
			Player.AddBuff(ModContent.BuffType<OverflowBuff>(), OverflowTicks);
		}

		/// <summary>On this player's own client, for a radiant critical hit.</summary>
		public void RadiantCrit(int teammates)
		{
			Player.GetModPlayer<AbilityPlayer>().Add(ThoriumAbilities.RadiantCritsKey);
			if (teammates > 0 || selfCareRest > 0 || Player.statLife >= Player.statLifeMax2 || !ThoriumAbilities.Has(Player, ThoriumAbilities.SelfCare))
				return;
			selfCareRest = 60;
			Player.Heal(2);
		}

		public override void PostUpdateEquips()
		{
			if (overflowTimer > 0)
			{
				overflowTimer--;
				Player.statDefense += 6;
			}
		}

		// Thorium takes exhaustion away in its own PostUpdateEquips, so the bonus has to be there before that.
		public override void UpdateEquips()
		{
			if (ThoriumAbilities.Has(Player, ThoriumAbilities.GoodArm))
				ThrowerState.RecoverFaster(Player, 0.3f);
		}

		public override void UpdateDead()
		{
			overflowTimer = soundCheckTimer = 0;
			noteBeforeHeal = healBeforeNote = strongNote = false;
		}

		public override void PostUpdate()
		{
			silentFor = Math.Min(silentFor + 1, Silence);
			if (soundCheckTimer > 0)
				soundCheckTimer--;
			if (Player.whoAmI != Main.myPlayer)
				return;
			if (selfCareRest > 0)
				selfCareRest--;
			if (ThoriumAbilities.GoodArm != null)
			{
				bool exhausted = ThrowerState.Exhausted(Player);
				if (exhausted && !wasExhausted)
					Player.GetModPlayer<AbilityPlayer>().Add(ThoriumAbilities.ExhaustedKey);
				wasExhausted = exhausted;
			}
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
			if ((buckets & 1 << SupportWeb.Bard) == 0)
				return;
			player.GetModPlayer<ThoriumAbilitiesPlayer>().OnNote();
			if (player.whoAmI != Main.myPlayer)
				return;
			player.GetModPlayer<AbilityPlayer>().Add(ThoriumAbilities.NotesKey);
			player.GetModPlayer<ThoriumSecretsPlayer>().OnNote(buckets);
		}

		// The game works out a weapon's damage before the note counts as played, so this waits until the note is shot.
		public override void ModifyShootStats(Item item, Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
		{
			if ((ModSupport.AddedWeaponMask(item.type) & 1 << SupportWeb.Bard) != 0 && player.GetModPlayer<ThoriumAbilitiesPlayer>().StrongNote)
				damage = (int)MathF.Round(damage * 1.2f);
		}
	}

	/// <summary>Only shows that Overflow is active; ThoriumAbilitiesPlayer applies it.</summary>
	public class OverflowBuff : ModBuff
	{
		public override string Texture => "Terraria/Images/Buff_" + BuffID.Ironskin;

		public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;
	}
}
