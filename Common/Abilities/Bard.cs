using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>The Bard ability: playing an instrument rolls a random song buff for you and every player in range.
	/// Each instrument has its own pool of 3; the two harps use wider weighted pools and also heal the party.</summary>
	public static class Bard
	{
		public record Entry(int Buff, string Name, int Weight);
		public record Instrument(int Item, string Name, Entry[] Pool, int BuffTicks, int CooldownTicks,
			int Heal = 0, bool OnHitBonus = false, bool Quiet = false);

		public const int Sec = 60;
		public const float Range = 50 * 16f;               // 50 tiles
		public const int HealCooldownTicks = 40 * Sec;      // harp party heal, per harp
		public const int OnHitCooldownTicks = 8 * Sec;      // on-hit re-activation of damaging instruments
		public const float OnHitChance = 0.10f, OnHitCritChance = 0.40f;
		public const int CritHealCutTicks = 5 * Sec;
		public const int PotionSicknessCutTicks = 20 * Sec; // harp heal: 20% chance to take this off Potion Sickness
		public const float PotionSicknessCutChance = 0.2f;       // Magical Harp crit: harp heal comes back 5 s sooner

		static Entry E(int buff, string name, int weight = 1) => new(buff, name, weight);
		static Entry[] Pool(params Entry[] e) => e;

		public static readonly Instrument[] Instruments =
		{
			new(ItemID.Harp, "Harp", Pool(
				E(BuffID.Swiftness, "Swiftness", 18), E(BuffID.Regeneration, "Regeneration", 18), E(BuffID.Ironskin, "Ironskin", 18),
				E(BuffID.Shine, "Shine", 12), E(BuffID.Thorns, "Thorns", 10),
				E(BuffID.Endurance, "Endurance", 8), E(BuffID.Titan, "Titan", 6), E(BuffID.Battle, "Battle", 4),
				E(BuffID.Rage, "Rage", 3), E(BuffID.Wrath, "Wrath", 3)), 30 * Sec, 12 * Sec, Heal: 30),
			new(ItemID.MagicalHarp, "Magical Harp", Pool(
				E(BuffID.Swiftness, "Swiftness", 14), E(BuffID.Regeneration, "Regeneration", 15), E(BuffID.Ironskin, "Ironskin", 14),
				E(BuffID.Shine, "Shine", 8), E(BuffID.Thorns, "Thorns", 10),
				E(BuffID.Endurance, "Endurance", 11), E(BuffID.Titan, "Titan", 8), E(BuffID.Battle, "Battle", 6),
				E(BuffID.Rage, "Rage", 7), E(BuffID.Wrath, "Wrath", 7)), 30 * Sec, 12 * Sec, Heal: 45, OnHitBonus: true),
			new(ItemID.IvyGuitar, "Ivy", Pool(E(BuffID.Titan, "Titan", 1), E(BuffID.Regeneration, "Regeneration", 1), E(BuffID.WaterWalking, "Water Walking", 1)), 30 * Sec, 12 * Sec),
			new(ItemID.CarbonGuitar, "Rain Song", Pool(E(BuffID.Thorns, "Thorns", 1), E(BuffID.Wrath, "Wrath", 1), E(BuffID.Swiftness, "Swiftness", 1)), 30 * Sec, 12 * Sec),
			new(ItemID.SparkleGuitar, "Stellar Tune", Pool(E(BuffID.Rage, "Rage", 1), E(BuffID.Endurance, "Endurance", 1), E(BuffID.Battle, "Battle", 1)), 30 * Sec, 12 * Sec, OnHitBonus: true),
			new(ItemID.Bell, "Bell", Pool(E(BuffID.Shine, "Shine", 1), E(BuffID.Lifeforce, "Lifeforce", 1), E(BuffID.Ironskin, "Ironskin", 1)), 30 * Sec, 12 * Sec),
			new(ItemID.TheAxe, "The Axe", Pool(E(BuffID.Thorns, "Thorns", 1), E(BuffID.Titan, "Titan", 1), E(BuffID.Wrath, "Wrath", 1)), 30 * Sec, 12 * Sec, OnHitBonus: true),
			// The Drum Set is furniture played with Drum Sticks: stationary like a sentry, so long buffs and a slow cooldown.
			new(ItemID.DrumStick, "Drum Set", Pool(E(BuffID.Heartreach, "Heartreach", 1), E(BuffID.Gravitation, "Gravitation", 1), E(BuffID.Featherfall, "Featherfall", 1)), 3 * 60 * Sec, 30 * Sec),
		};

		/// <summary>Instruments that add-ons bring, one entry for each kind of instrument. They come after the ones above.</summary>
		private static readonly System.Collections.Generic.List<Instrument> added = new();
		private static readonly System.Collections.Generic.Dictionary<int, int> addedItems = new();

		public static int Count => Instruments.Length + added.Count;

		public static Instrument Get(int index) => index < Instruments.Length ? Instruments[index] : added[index - Instruments.Length];

		internal static void AddKind(string name, Entry[] pool, int[] items)
		{
			added.Add(new Instrument(ItemID.None, name, pool, 30 * Sec, 12 * Sec, Quiet: true));
			foreach (int item in items)
				addedItems[item] = Count - 1;
		}

		internal static void RemoveAdded()
		{
			added.Clear();
			addedItems.Clear();
		}

		public static int IndexOf(int itemType)
		{
			if (addedItems.TryGetValue(itemType, out int kind))
				return kind;
			for (int i = 0; i < Instruments.Length; i++)
				if (Instruments[i].Item == itemType)
					return i;
			return -1;
		}

		/// <summary>Picks a buff from the instrument's pool by weight; returns its index in the pool.</summary>
		public static int Roll(Instrument ins)
		{
			int total = 0;
			foreach (var e in ins.Pool) total += e.Weight;
			int r = Main.rand.Next(total);
			for (int i = 0; i < ins.Pool.Length; i++)
			{
				r -= ins.Pool[i].Weight;
				if (r < 0) return i;
			}
			return 0;
		}

		/// <summary>Applies a song to the local player if they are within range of where it was played.</summary>
		/// <param name="entry">Index into the instrument's pool, or -1 for no buff.</param>
		/// <param name="heal">True to also give the instrument's party heal.</param>
		/// <param name="ease">Damar (22 Dec): this harp heal also takes 20 s off everyone's Potion Sickness (rolled once
		/// per heal by the Bard, 20% chance).</param>
		public static void Hear(int instrument, int entry, bool heal, Vector2 from, bool own, bool ease = false)
		{
			if (instrument < 0 || instrument >= Count || Main.netMode == NetmodeID.Server)
				return;
			Player me = Main.LocalPlayer;
			if (!me.active || me.dead || (!own && Vector2.Distance(me.Center, from) > Range))
				return;
			Instrument ins = Get(instrument);
			if (heal && ins.Heal > 0)
			{
				me.Heal(ins.Heal); // shows the green number itself
				if (ease)
				{
					int b = me.FindBuffIndex(BuffID.PotionSickness);
					if (b >= 0)
					{
						me.buffTime[b] = System.Math.Max(1, me.buffTime[b] - PotionSicknessCutTicks);
						CombatText.NewText(me.getRect(), new Color(140, 255, 200), "♪ Potion Sickness -20s");
					}
				}
			}
			if (entry >= 0 && entry < ins.Pool.Length)
			{
				me.AddBuff(ins.Pool[entry].Buff, ins.BuffTicks);
				me.GetModPlayer<Secrets.SecretPlayer>().HeardSong(ins.Pool[entry].Buff);
				CombatText.NewText(me.getRect(), new Color(255, 214, 120), "♪ " + ins.Pool[entry].Name);
			}
		}
	}

	public class BardPlayer : ModPlayer
	{
		private int[] cooldown, healCooldown;
		private int onHitCooldown, countDelay, warnDelay;

		public override void Initialize()
		{
			cooldown = new int[Bard.Count];
			healCooldown = new int[Bard.Count];
		}

		public override void PostUpdate()
		{
			for (int i = 0; i < cooldown.Length; i++)
			{
				if (cooldown[i] > 0) cooldown[i]--;
				if (healCooldown[i] > 0) healCooldown[i]--;
			}
			if (onHitCooldown > 0) onHitCooldown--;
			if (countDelay > 0) countDelay--;
			if (warnDelay > 0) warnDelay--;
		}

		public override void PostItemCheck()
		{
			if (Player.whoAmI != Main.myPlayer || !Player.ItemAnimationJustStarted)
				return;
			int idx = Bard.IndexOf(Player.HeldItem.type);
			if (idx < 0 || idx >= cooldown.Length)
				return;

			var ap = Player.GetModPlayer<AbilityPlayer>();
			if (countDelay == 0)
			{
				ap.Add("songs"); // counts toward unlocking Bard, at most once a second
				countDelay = 60;
			}
			if (!ap.Has(AbilityId.Bard))
				return;

			Player.GetModPlayer<Secrets.SecretPlayer>().OnInstrument(idx);
			Bard.Instrument ins = Bard.Get(idx);
			// The harps' party heal triggers on use, on its own 40 s timer.
			bool heal = ins.Heal > 0 && healCooldown[idx] == 0;
			if (heal)
				healCooldown[idx] = Bard.HealCooldownTicks;

			int entry = -1;
			if (cooldown[idx] == 0)
			{
				cooldown[idx] = ins.CooldownTicks;
				entry = Bard.Roll(ins);
			}
			else if (!ins.OnHitBonus && !ins.Quiet && warnDelay == 0)
			{
				// Damaging instruments are swung constantly, so only non-weapons show the cooldown.
				CombatText.NewText(Player.getRect(), Color.Gray, $"{ins.Name}: {cooldown[idx] / 60 + 1}s");
				warnDelay = 60;
			}
			if (entry >= 0 || heal)
				Play(idx, entry, heal);
		}

		/// <summary>Damaging instruments: a hit can re-activate the song early (10%, 40% on a crit; 8 s cooldown).</summary>
		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Player.whoAmI != Main.myPlayer || target.immortal)
				return;
			int idx = Bard.IndexOf(Player.HeldItem.type);
			if (idx < 0 || !Bard.Get(idx).OnHitBonus || !Player.GetModPlayer<AbilityPlayer>().Has(AbilityId.Bard))
				return;
			// Every Magical Harp crit brings its party heal back 5 s sooner.
			if (hit.Crit && Player.HeldItem.type == ItemID.MagicalHarp)
				healCooldown[idx] = System.Math.Max(0, healCooldown[idx] - Bard.CritHealCutTicks);
			if (onHitCooldown > 0)
				return;
			if (Main.rand.NextFloat() >= (hit.Crit ? Bard.OnHitCritChance : Bard.OnHitChance))
				return;
			onHitCooldown = Bard.OnHitCooldownTicks;
			cooldown[idx] = Bard.Get(idx).CooldownTicks;
			Play(idx, Bard.Roll(Bard.Get(idx)), false);
		}

		private void Play(int idx, int entry, bool heal)
		{
			bool ease = heal && Main.rand.NextFloat() < Bard.PotionSicknessCutChance;
			Bard.Hear(idx, entry, heal, Player.Center, own: true, ease);
			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				ModPacket p = Mod.GetPacket();
				p.Write((byte)RPGLeveling.MessageType.BardSong);
				p.Write((byte)idx);
				p.Write((sbyte)entry);
				p.Write(heal);
				p.Write(ease);
				p.Write(Player.Center.X);
				p.Write(Player.Center.Y);
				p.Write((byte)Player.whoAmI);
				p.Send();
			}
		}
	}
}
