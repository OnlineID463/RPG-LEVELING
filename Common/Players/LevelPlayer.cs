using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using RPGLeveling.Common.Configs;
using RPGLeveling.Common.NPCs;
using RPGLeveling.Common.Projectiles;
using RPGLeveling.Common.Systems;
using RPGLeveling.Content.Imbues;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Players
{
	public class LevelPlayer : ModPlayer
	{
		public int Level = 1;
		public long XP;
		public int[] Stats = new int[StatInfo.Count];

		// Post-max-level progression, shown to players as "Ascension".
		public long ResonanceXP;
		public int ResonanceEarned;
		public int[] Resonance = new int[StatInfo.ResonanceCount];

		/// <summary>Raw imbue totals from gear this tick, before caps. Filled by ImbueGlobalItem.</summary>
		public float[] ImbueTotals = new float[ImbueData.Count];

		/// <summary>Cursed gems socketed this tick, per gem type (each one adds its penalty).</summary>
		public int[] CursedGems = new int[ImbueData.Count];

		private int levelCheckTimer;
		private float lifestealPool;
		private int lifestealHealedThisSecond;
		private int lifestealTimer;

		private static LevelingConfig Cfg => LevelingConfig.Instance;

		// ---------- Derived values ----------

		/// <summary>XP for the next level: about (4 + 1.8 x level) kills of same-level enemies (both numbers in config).</summary>
		public static long XPToNext(int level) =>
			(long)Math.Round(MobLevels.KillXP(level) * (Cfg.KillsPerLevelBase + Cfg.KillsPerLevelGrowth * Math.Max(1, level)));

		public long XPNeeded => XPToNext(Level);
		public bool AtMaxLevel => Level >= Progression.MaxLevel;
		public int CurrentLevelCap => Progression.LevelCap(Progression.CurrentTier);
		public int CurrentStatCap => Progression.StatCap(Progression.CurrentTier);
		public int TotalPoints => (Level - 1) * Cfg.PointsPerLevel;
		public int UnspentPoints => TotalPoints - Stats.Sum();
		public int UnspentResonance => ResonanceEarned - Resonance.Sum();
		/// <summary>Each Resonance point costs a few max-level level-ups, and every point costs more than the last.</summary>
		public long ResonanceXPNeeded => (long)(XPToNext(Progression.MaxLevel) * Cfg.ResonanceXPCost * (1 + ResonanceEarned * Cfg.AscensionCostGrowthPercent / 100.0));

		/// <summary>
		/// Damar (18 Dec): with "Sync levels to the world cap" on, a character above this world's level cap plays at the cap.
		/// Stats shrink in proportion, Ascension is off, and no XP is earned until the cap rises past the real level.
		/// </summary>
		public bool Synced => Cfg.SyncLevelToWorldCap && !Main.gameMenu && Level > CurrentLevelCap;
		public int EffectiveLevel => Synced ? Math.Max(1, CurrentLevelCap) : Level;

		public int Stat(StatType stat)
		{
			// "+1 stat" sub nodes in the proficiency webs count like spent points.
			int v = Stats[(int)stat] + Player.GetModPlayer<global::RPGLeveling.Common.Proficiency.ProficiencyPlayer>().StatBonus(stat);
			if (!Synced || Level <= 1)
				return v;
			return (int)Math.Floor(v * (EffectiveLevel - 1) / (double)(Level - 1));
		}
		/// <summary>
		/// What a stat's points are worth for its effects (Damar, 20 Dec): points past half of the current stat cap count
		/// half (config). Requirements and the menu still use the plain points from Stat().
		/// </summary>
		public float Pow(StatType stat)
		{
			int v = Stat(stat);
			float soft = CurrentStatCap * Cfg.StatSoftCapPercent / 100f;
			return v <= soft ? v : soft + (v - soft) * Cfg.StatPastSoftCapPowerPercent / 100f;
		}

		public int Res(ResonanceType r) => Synced ? 0 : Resonance[(int)r];
		public float Imbue(ImbueType t) => Math.Min(ImbueTotals[(int)t], ImbueCap(t));

		/// <summary>A gem type's cap, raised while at least one Cursed gem of that type is socketed.</summary>
		public float ImbueCap(ImbueType t) => ImbueData.Cap(t) * Cfg.GemCapPercent / 100f * Progression.CurrentCapScale * (CursedGems[(int)t] > 0 ? 1f + Cfg.CursedGemCapRaisePercent / 100f : 1f);

		// ---------- XP and levels ----------

		/// <summary>Adds XP from a kill, after the over-level penalty for weak mobs.</summary>
		public void GainKillXP(long amount, int mobLevel, int npcType = -1)
		{
			if (Cfg.EnableMobLevels)
			{
				// Damar (18 Dec): the best XP comes from enemies 2 levels above you (config XPBestLevelsAbove). Anything
				// higher pays the same as +2. Lower enemies pay less, sliding down to 30% at 10 levels below you.
				int above = Cfg.XPBestLevelsAbove;
				int best = EffectiveLevel + above;
				if (mobLevel > best)
					amount = Math.Max(1, (long)(amount * MobLevels.KillXP(best) / Math.Max(1.0, MobLevels.KillXP(mobLevel))));
				int below = best - mobLevel;
				if (below > 0)
					amount = Math.Max(1, (long)(amount * (1f - 0.7f * Math.Min(1f, below / (float)(above + 10)))));
			}
			if (npcType > 0)
				amount = (long)Math.Ceiling(amount * Player.GetModPlayer<BannerPlayer>().XPMultiplier(npcType));
			float insight = Imbue(ImbueType.Experience);
			if (insight > 0f)
				amount = (long)Math.Ceiling(amount * (1f + insight));
			GainXP(amount);
		}

		private float miningXPPool;

		/// <summary>
		/// Adds XP from mining. Full amount while 10+ levels below the current level cap, falling to 10% at the cap
		/// (both in config), so mining helps but can't carry you up to a boss gate. Insight gems apply.
		/// </summary>
		public void GainMiningXP(float amount)
		{
			int gap = Math.Max(0, CurrentLevelCap - Level);
			float full = Math.Max(1, Cfg.MiningFullXPLevelsBelowCap);
			float minPart = Cfg.MiningMinPercentAtCap / 100f;
			float falloff = AtMaxLevel ? minPart : minPart + (1f - minPart) * Math.Min(1f, gap / full);
			if (Player.GetModPlayer<global::RPGLeveling.Common.Abilities.AbilityPlayer>().Has(global::RPGLeveling.Common.Abilities.AbilityId.DeepDelver))
				amount *= 1.05f;
			amount *= 1f + Player.GetModPlayer<global::RPGLeveling.Common.Proficiency.ProficiencyPlayer>().Value(global::RPGLeveling.Common.Proficiency.WeaponType.Mining, global::RPGLeveling.Common.Proficiency.NodeEffect.MiningXPPct);
			miningXPPool += amount * falloff * (1f + Imbue(ImbueType.Experience)) * Cfg.XPMultiplier;
			if (miningXPPool >= 1f)
			{
				long whole = (long)miningXPPool;
				miningXPPool -= whole;
				GainXP(whole);
			}
		}

		/// <summary>Finishing an Angler quest gives a share of a level (config, 25% by default), like a small boss.</summary>
		public override void AnglerQuestReward(float rareMultiplier, System.Collections.Generic.List<Item> rewardItems)
		{
			if (Player.whoAmI != Main.myPlayer || Cfg.AnglerQuestPercentOfLevel <= 0)
				return;
			long level = AtMaxLevel ? XPToNext(Progression.MaxLevel) : XPNeeded;
			float insight = 1f + Imbue(ImbueType.Experience);
			insight *= 1f + FishingWebBonus;
			GainXP((long)(level * Cfg.AnglerQuestPercentOfLevel / 100.0 * insight * Cfg.XPMultiplier));
		}

		/// <summary>Why no experience can be earned right now, or null.</summary>
		public string XPBlocked => ImbueTotals[(int)ImbueType.Stasis] > 0f ? "Stasis gem" : Synced ? "synced to world cap"
			: !AtMaxLevel && Level >= CurrentLevelCap && XP >= XPNeeded ? "level cap reached" : null;

		/// <summary>People Person: +1% XP per town NPC nearby.</summary>
		public long WithTownBonus(long amount)
		{
			int town = Player.GetModPlayer<Abilities.TradeoffAbilitiesPlayer>().TownNPCsNear();
			return town > 0 ? (long)Math.Ceiling(amount * (1f + 0.01f * town)) : amount;
		}

		public void GainXP(long amount)
		{
			// A Stasis gem in any gear in use stops all experience, Insight included.
			if (amount <= 0 || ImbueTotals[(int)ImbueType.Stasis] > 0f || Synced)
				return;

			amount = WithTownBonus(amount);

			// A floating "+X XP" number over the player, like vanilla damage numbers.
			if (Player.whoAmI == Main.myPlayer && Main.netMode != NetmodeID.Server && LevelingClientConfig.Instance.ShowXPPopups)
				CombatText.NewText(Player.getRect(), AtMaxLevel ? new Color(150, 200, 255) : new Color(150, 255, 120), $"+{amount:N0} XP");

			if (AtMaxLevel)
			{
				GainResonanceXP(amount);
				return;
			}

			XP += amount;
			TryLevelUp();

			// At the progression cap XP banks up to one full level, so the next boss kill pays out.
			if (Level >= CurrentLevelCap && XP > XPNeeded)
				XP = XPNeeded;
		}

		private void TryLevelUp()
		{
			int cap = Math.Min(CurrentLevelCap, Progression.MaxLevel);
			int gained = 0;
			while (Level < cap && XP >= XPNeeded)
			{
				XP -= XPNeeded;
				Level++;
				gained++;
			}
			if (AtMaxLevel && XP > 0)
			{
				long rest = XP;
				XP = 0;
				GainResonanceXP(rest);
			}
			if (gained > 0)
				OnLevelUp(gained);
		}

		private void GainResonanceXP(long amount)
		{
			ResonanceXP += amount;
			int gained = 0;
			while (ResonanceXP >= ResonanceXPNeeded)
			{
				ResonanceXP -= ResonanceXPNeeded;
				ResonanceEarned++;
				gained++;
			}
			if (gained > 0 && Player.whoAmI == Main.myPlayer)
			{
				SoundEngine.PlaySound(SoundID.Item29, Player.Center);
				CombatText.NewText(Player.getRect(), new Color(140, 200, 255), $"+{gained} Ascension");
				if (LevelingClientConfig.Instance.LevelUpMessages)
					Main.NewText($"You earned {gained} Ascension point{(gained > 1 ? "s" : "")}! Spend them in the leveling menu ({LevelingUISystem.KeyName}).", new Color(140, 200, 255));
			}
		}

		private void OnLevelUp(int levelsGained)
		{
			if (Player.whoAmI != Main.myPlayer)
				return;

			Player.statLife = Player.statLifeMax2;
			Player.statMana = Player.statManaMax2;
			SoundEngine.PlaySound(SoundID.Item4, Player.Center);
			CombatText.NewText(Player.getRect(), Color.Gold, $"Level {Level}!", dramatic: true);
			for (int i = 0; i < 30; i++)
			{
				Dust d = Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.GoldFlame);
				d.velocity *= 2f;
				d.noGravity = true;
			}

			if (LevelingClientConfig.Instance.LevelUpMessages)
			{
				int points = levelsGained * Cfg.PointsPerLevel;
				Main.NewText($"You reached level {Level}! +{points} stat points (press {LevelingUISystem.KeyName} to spend them).", Color.Gold);
				if (AtMaxLevel)
					Main.NewText("Max level! From now on XP earns Ascension points for special stats.", new Color(140, 200, 255));
				else if (Level >= CurrentLevelCap)
					Main.NewText("Level cap reached. Defeat the next boss to raise it.", Color.Orange);
			}
		}

		// ---------- Spending points ----------

		public bool CanAddPoint(StatType stat) => UnspentPoints > 0 && Stats[(int)stat] < CurrentStatCap; // web "+1 stat" bonuses go past the cap

		public void AddPoints(StatType stat, int amount)
		{
			for (int i = 0; i < amount && CanAddPoint(stat); i++)
				Stats[(int)stat]++;
		}

		public bool CanAddResonance(ResonanceType r) => UnspentResonance > 0 && Res(r) < ResonanceCap(r);

		/// <summary>Most points one Ascension stat can hold. Aptitude has its own, smaller cap.</summary>
		public int ResonanceCap(ResonanceType r) => r == ResonanceType.Aptitude ? Cfg.AptitudeMaxPoints : Cfg.ResonanceMaxPerStat;

		public void AddResonance(ResonanceType r, int amount)
		{
			for (int i = 0; i < amount && CanAddResonance(r); i++)
				Resonance[(int)r]++;
		}

		/// <summary>
		/// Coin cost (in copper) to reset stats and Resonance. Grows with the square of points invested, so an early
		/// reset costs a few gold and a level 80 reset about 3 platinum. Resonance points count double.
		/// Scaled by "Respec cost %" (0 = free).
		/// </summary>
		public long RespecCost
		{
			get
			{
				double p = Stats.Sum() + 2 * Resonance.Sum();
				double silver = 5 * p + 0.5 * p * p;
				return (long)(silver * 100 * Cfg.RespecCostPercent / 100.0 * RespecScale);
			}
		}

		/// <summary>Damar: resets should feel like a commitment. 3x the old price, and double again in Hardmode
		/// when players have much more money. Used by every reset (stats, Ascension, proficiency webs).</summary>
		public static double RespecScale => 3.0 * (Main.hardMode ? 2.0 : 1.0);

		/// <summary>Formats copper as "1p 20g 5s".</summary>
		public static string Coins(long copper)
		{
			if (copper <= 0)
				return "free";
			long pl = copper / 1000000, g = copper / 10000 % 100, s = copper / 100 % 100, c = copper % 100;
			var parts = new System.Collections.Generic.List<string>();
			if (pl > 0) parts.Add($"{pl}p");
			if (g > 0) parts.Add($"{g}g");
			if (s > 0) parts.Add($"{s}s");
			if (c > 0 && pl == 0) parts.Add($"{c}c");
			return string.Join(" ", parts);
		}

		/// <summary>Like Coins, but each part in its coin's colour (platinum, gold, silver, copper) using chat colour tags.</summary>
		public static string CoinsColored(long copper)
		{
			if (copper <= 0)
				return "[c/9CFF7A:free]";
			long pl = copper / 1000000, g = copper / 10000 % 100, s = copper / 100 % 100, c = copper % 100;
			var parts = new System.Collections.Generic.List<string>();
			if (pl > 0) parts.Add($"[c/DCDCC6:{pl}p]");
			if (g > 0) parts.Add($"[c/E0C95C:{g}g]");
			if (s > 0) parts.Add($"[c/B5C0C1:{s}s]");
			if (c > 0 && pl == 0) parts.Add($"[c/F68A60:{c}c]");
			return string.Join(" ", parts);
		}

		public void Respec()
		{
			Array.Clear(Stats);
			Array.Clear(Resonance);
		}

		/// <summary>Fixes stats if the config changed (fewer points per level or lower caps).</summary>
		private void ValidateStats()
		{
			if (Stats.Sum() > TotalPoints)
				Array.Clear(Stats);
			for (int i = 0; i < Resonance.Length; i++)
				Resonance[i] = Math.Clamp(Resonance[i], 0, ResonanceCap((ResonanceType)i));
			if (Resonance.Sum() > ResonanceEarned)
				Array.Clear(Resonance);
		}

		// ---------- Effects ----------

		public override void ResetEffects()
		{
			Array.Clear(ImbueTotals);
			Array.Clear(CursedGems);
		}

		public override void ModifyMaxStats(out StatModifier health, out StatModifier mana)
		{
			health = StatModifier.Default;
			mana = StatModifier.Default;
			float p = Cfg.StatPowerMultiplier;
			health.Base += (int)(Pow(StatType.Vitality) * 5 * p);
			mana.Base += (int)(Pow(StatType.Intelligence) * 2 * p);
		}

		/// <summary>
		/// Every mana cost cut this mod gives (Wisdom, Mana Efficiency Resonance, the Magic web) is added here and
		/// capped by "Max mana cost reduction", so casting can never become free. Vanilla gear is not counted.
		/// </summary>
		public override void ModifyManaCost(Item item, ref float reduce, ref float mult)
		{
			float cut = Pow(StatType.Wisdom) * 0.003f * Cfg.StatPowerMultiplier
				+ Res(ResonanceType.ManaEfficiency) * 0.005f
				+ Player.GetModPlayer<Proficiency.ProficiencyPlayer>().ManaCostReduction(item);
			reduce -= Math.Min(cut, Cfg.MaxManaCostReductionPercent / 100f);
		}

		public override void PostUpdateEquips()
		{
			float p = Cfg.StatPowerMultiplier;

			// Base stats (Vitality regen is added further down with the imbue regen)
			float Str = Pow(StatType.Strength), Fin = Pow(StatType.Finesse), Dex = Pow(StatType.Dexterity);
			float Int = Pow(StatType.Intelligence), Wis = Pow(StatType.Wisdom), Spi = Pow(StatType.Spirit);
			float Cmd = Pow(StatType.Command), End = Pow(StatType.Endurance), Agi = Pow(StatType.Agility);

			Player.GetDamage(DamageClass.Melee) += (Str + Fin * 0.5f) * 0.01f * p; // Finesse 0.5% (Damar, 20 Dec)
			Player.GetKnockback(DamageClass.Melee) += Str * 0.01f * p;
			Player.GetAttackSpeed(DamageClass.Melee) += Fin * 0.0075f * p;
			Player.GetCritChance(DamageClass.Melee) += Fin * 0.5f * p;
			Player.GetDamage(DamageClass.Ranged) += Dex * 0.015f * p;
			Player.GetCritChance(DamageClass.Ranged) += Dex * 0.5f * p;
			Player.GetDamage(DamageClass.Throwing) += Pow(StatType.Throwing) * 0.02f * p;
			Player.GetCritChance(DamageClass.Throwing) += Pow(StatType.Throwing) * 1f * p;
			Player.GetDamage(DamageClass.Magic) += Int * 0.015f * p;
			Player.manaRegenBonus += (int)(Wis * 0.5f * p);
			Player.GetCritChance(DamageClass.Magic) += Wis * 0.5f * p;
			Player.GetAttackSpeed(DamageClass.Magic) += Wis * 0.005f * p; // Damar (20 Dec): mages get speed from a stat too
			Player.GetDamage(DamageClass.Summon) += (Spi * 0.015f + Cmd * 0.01f) * p;
			Player.maxMinions += (int)(Spi * p) / 20;
			Player.GetAttackSpeed(DamageClass.SummonMeleeSpeed) += Cmd * 0.01f * p;
			Player.whipRangeMultiplier += Cmd * 0.01f * p;
			Player.maxTurrets += (int)(Cmd * p) / 15;
			Player.statDefense += (int)(End * 0.5f * p);
			Player.GetModPlayer<global::RPGLeveling.Common.Players.DamageReductionCap>().ProgressionDR += End * 0.003f * p;
			Player.aggro += (int)(End * 20 * p);
			Player.aggro += (int)(Pow(StatType.Devotion) * 8 * p); // small enmity so a healer pulls some attention
			Player.moveSpeed += Agi * 0.005f * p;
			Player.GetAttackSpeed(DamageClass.Generic) += Agi * 0.005f * p;
			Player.GetModPlayer<global::RPGLeveling.Common.Players.DamageReductionCap>().ProgressionDR += DevotionAura() * 0.002f * p;

			// Resonance
			Player.GetArmorPenetration(DamageClass.Generic) += Res(ResonanceType.ArmorPenetration);

			// Imbues on the held weapon (armor and accessories are added in ImbueGlobalItem.UpdateEquip)
			Item held = Player.HeldItem;
			if (held != null && !held.IsAir && ImbueGlobalItem.IsWeapon(held) && held.TryGetGlobalItem(out ImbueGlobalItem weaponImbues))
				weaponImbues.AddTotals(this, held, IsSummonStaff(held));
			AddSummonStaffCurses(held);

			Player.GetCritChance(DamageClass.Generic) += Imbue(ImbueType.Crit);
			// Edge (flat damage) is added per weapon in ModifyWeaponDamage, scaled by how fast the weapon is.
			Player.GetDamage(DamageClass.Generic) += Imbue(ImbueType.Damage);
			Player.GetModPlayer<global::RPGLeveling.Common.Players.DamageReductionCap>().ProgressionDR += Imbue(ImbueType.DamageReduction);
			Player.statDefense += (int)Imbue(ImbueType.Defense);
			Player.GetAttackSpeed(DamageClass.Generic) += Imbue(ImbueType.AttackSpeed);
			Player.moveSpeed += Imbue(ImbueType.MoveSpeed);
			Player.statLifeMax2 += (int)Imbue(ImbueType.MaxLife);
			Player.statManaMax2 += (int)Imbue(ImbueType.MaxMana);
			Player.thorns += Imbue(ImbueType.Thorns);

			// lifeRegen is in half-HP per second. Healing received boosts the regen this mod adds.
			float modRegen = Imbue(ImbueType.LifeRegen) * 2 + (int)(Pow(StatType.Vitality) * p) / 10;
			Player.lifeRegen += (int)(modRegen * HealingMultiplier);

			ApplyCurses();
		}

		/// <summary>Total of one curse kind from every Cursed gem socketed.</summary>
		public float CurseTotal(ImbueData.CurseKind kind)
		{
			float sum = 0f;
			for (int t = 0; t < ImbueData.Count; t++)
				if (CursedGems[t] > 0)
				{
					var (k, a) = ImbueData.Curse((ImbueType)t);
					if (k == kind)
						sum += a * CursedGems[t];
				}
			return sum;
		}

		/// <summary>Cursed gem penalties. They always apply, whatever the cap, and stack per gem.</summary>
		private void ApplyCurses()
		{
			if (CursedGems.All(c => c == 0))
				return;
			float life = CurseTotal(ImbueData.CurseKind.MaxLifePercent);
			if (life > 0f)
				Player.statLifeMax2 = Math.Max(20, (int)(Player.statLifeMax2 * (1f - Math.Min(life, 0.9f))));
			Player.endurance -= CurseTotal(ImbueData.CurseKind.DamageTakenPercent);
			Player.GetAttackSpeed(DamageClass.Generic) -= CurseTotal(ImbueData.CurseKind.AttackSpeedPercent);
			Player.moveSpeed -= CurseTotal(ImbueData.CurseKind.MoveSpeedPercent);
			Player.statDefense -= (int)CurseTotal(ImbueData.CurseKind.Defense);
			Player.lifeRegen -= (int)(CurseTotal(ImbueData.CurseKind.LifeRegen) * 2f);
			Player.manaCost += CurseTotal(ImbueData.CurseKind.ManaCostPercent);
			Player.GetDamage(DamageClass.Generic) -= CurseTotal(ImbueData.CurseKind.DamagePercent);
		}

		/// <summary>Healing received bonus. Applies to regen, hearts and lifesteal, never to potions.</summary>
		// Totals shown on the Character tab.
		public float CritDamageBonus => Imbue(ImbueType.CritDamage) + Res(ResonanceType.CritDamage) * 0.02f;
		public float BossDamageBonus => Res(ResonanceType.BossSlayer) * 0.01f;
		public float DodgeChance => Pow(StatType.Agility) * 0.001f * Cfg.StatPowerMultiplier + Res(ResonanceType.Dodge) * 0.002f;
		public float LifestealShare => Math.Min(Imbue(ImbueType.Lifesteal) + Res(ResonanceType.Lifesteal) * 0.001f, ImbueCap(ImbueType.Lifesteal));

		public float HealingMultiplier => 1f + Imbue(ImbueType.HealingReceived) + Pow(StatType.Devotion) * 0.015f * Cfg.StatPowerMultiplier;

		/// <summary>Highest Devotion among other players within 50 tiles (stats are synced, so every client agrees).</summary>
		private float DevotionAura()
		{
			float best = 0f;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player other = Main.player[i];
				if (i == Player.whoAmI || !other.active || other.dead || (other.team != Player.team && Player.team != 0) || other.DistanceSQ(Player.Center) > 800f * 800f)
					continue;
				best = Math.Max(best, other.GetModPlayer<LevelPlayer>().Pow(StatType.Devotion));
			}
			return best;
		}

		public override void NaturalLifeRegen(ref float regen)
		{
			regen *= HealingMultiplier;
		}

		public override void ModifyLuck(ref float luck)
		{
			luck += Res(ResonanceType.Luck) * 0.01f;
		}

		public override bool CanConsumeAmmo(Item weapon, Item ammo)
		{
			return Main.rand.NextFloat() >= Res(ResonanceType.AmmoSaving) * 0.01f;
		}

		public override bool FreeDodge(Player.HurtInfo info)
		{
			float chance = Pow(StatType.Agility) * 0.001f * Cfg.StatPowerMultiplier + Res(ResonanceType.Dodge) * 0.002f;
			chance = Math.Min(chance, 0.15f);
			if (chance <= 0f || Main.rand.NextFloat() >= chance)
				return false;

			Player.SetImmuneTimeForAllTypes(Player.longInvince ? 80 : 40);
			Player.GetModPlayer<Proficiency.ProficiencyPlayer>().OnDodge();
			if (Player.whoAmI == Main.myPlayer)
				CombatText.NewText(Player.getRect(), Color.LightCyan, "Dodge!");
			return true;
		}

		// ---------- Minions and sentries (Damar, 19 Dec) ----------

		public static bool IsSummonStaff(Item item) =>
			Proficiency.ProficiencyData.Classify(item) is Proficiency.WeaponType.Minions or Proficiency.WeaponType.Sentries;

		private readonly System.Collections.Generic.List<Item> staffsOut = new();

		/// <summary>A Cursed summon gem in a staff whose summons are out keeps its curse while they are out, held or not.</summary>
		private void AddSummonStaffCurses(Item held)
		{
			staffsOut.Clear();
			for (int i = 0; i < Main.maxProjectiles; i++)
			{
				Projectile p = Main.projectile[i];
				if (!p.active || p.owner != Player.whoAmI || !(p.minion || p.sentry)
					|| !p.TryGetGlobalProjectile(out Proficiency.ProficiencyGlobalProjectile g) || g.SourceItem == null)
					continue;
				Item staff = g.SourceItem;
				if (ReferenceEquals(staff, held) || staff.IsAir || staffsOut.Contains(staff))
					continue;
				staffsOut.Add(staff);
				if (staff.TryGetGlobalItem(out ImbueGlobalItem gems))
					gems.AddTotals(this, staff, cursesOnly: true);
			}
		}

		/// <summary>How much of a gem type a summon staff adds on top of what you already have, within the gem's cap.</summary>
		private float StaffGem(Item staff, ImbueType t, float alreadyHave)
		{
			if (staff == null)
				return 0f;
			float room = Math.Max(0f, ImbueCap(t) - alreadyHave);
			return Math.Min(ImbueGlobalItem.GemTotal(staff, t), room);
		}

		/// <summary>True for a minion or sentry and the shots they make (not whips).</summary>
		private static bool IsSummonHit(Projectile proj, out Proficiency.ProficiencyGlobalProjectile g) =>
			proj.TryGetGlobalProjectile(out g) && g.Type is Proficiency.WeaponType.Minions or Proficiency.WeaponType.Sentries
			&& !ProjectileID.Sets.IsAWhip[proj.type];

		public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (!IsSummonHit(proj, out Proficiency.ProficiencyGlobalProjectile g))
				return;
			Item staff = g.SourceItem;
			// Gems in the staff work on its summons only, within each gem's cap (on top of what your other gear gives).
			modifiers.SourceDamage += StaffGem(staff, ImbueType.Damage, ImbueTotals[(int)ImbueType.Damage]);
			modifiers.CritDamage += StaffGem(staff, ImbueType.CritDamage, ImbueTotals[(int)ImbueType.CritDamage]);
			modifiers.Knockback += StaffGem(staff, ImbueType.Knockback, ImbueTotals[(int)ImbueType.Knockback]);
			float edge = StaffGem(staff, ImbueType.FlatDamage, ImbueTotals[(int)ImbueType.FlatDamage]);
			if (edge > 0f)
			{
				int reference = Cfg.EdgeReferenceUseTime;
				modifiers.FlatBonusDamage += reference <= 0 ? edge : edge * Math.Clamp(g.HitTicks(proj) / reference, 0.25f, 2f);
			}
			// Minions and sentries can't crit in vanilla. Here they crit with your own crit chance (all of it, from any
			// source, scaled by the config) plus Precision gems in their staff.
			if (Cfg.MinionCrit)
			{
				float chance = Player.GetTotalCritChance(DamageClass.Generic) * Cfg.MinionCritPercentOfYours / 100f
					+ StaffGem(staff, ImbueType.Crit, ImbueTotals[(int)ImbueType.Crit]);
				if (Main.rand.NextFloat(100f) < chance)
					modifiers.SetCrit();
			}
		}

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Player.whoAmI != Main.myPlayer || target.friendly || target.immortal || target.CountsAsACritter || FargosBosses.IsDummy(target))
				return;
			if (IsSummonHit(proj, out Proficiency.ProficiencyGlobalProjectile g) && g.SourceItem != null)
			{
				float have = ImbueTotals[(int)ImbueType.Lifesteal] + Res(ResonanceType.Lifesteal) * 0.001f;
				GiveLifesteal(damageDone, StaffGem(g.SourceItem, ImbueType.Lifesteal, have));
			}
		}

		// ---------- Hitting enemies ----------

		public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
		{
			// True melee: the weapon itself touched the enemy. Damar (20 Dec, balancing): 1% per point, and it adds to your
			// melee damage instead of multiplying it (divided by your melee damage bonus, so it counts like +1% melee damage).
			float meleeBonus = Math.Max(1f, Player.GetTotalDamage(DamageClass.Melee).Additive);
			modifiers.SourceDamage += Pow(StatType.Strength) * 0.005f * Cfg.StatPowerMultiplier / meleeBonus;
		}

		/// <summary>
		/// Edge per hit for this weapon. Flat damage on a fast weapon (Minishark: 8 ticks) used to beat everything, so
		/// it scales by use time against EdgeReferenceUseTime (20 ticks): x0.25 at 5 ticks, up to x2 at 40 or slower.
		/// Damage per second from Edge is then about the same for every weapon.
		/// </summary>
		public float EdgeFor(Item item)
		{
			float edge = Imbue(ImbueType.FlatDamage);
			int reference = Cfg.EdgeReferenceUseTime;
			if (edge <= 0f || reference <= 0 || item == null)
				return edge;
			int use = item.useAnimation > 0 ? item.useAnimation : item.useTime;
			return edge * Math.Clamp(use / (float)reference, 0.25f, 2f);
		}

		public override void ModifyWeaponDamage(Item item, ref StatModifier damage)
		{
			if (item.damage > 0)
				damage.Flat += EdgeFor(item);
			// Vanilla throwing weapons count as ranged, so give Throwing to them too.
			if (item.DamageType != DamageClass.Throwing && IsThrown(item))
				damage += Pow(StatType.Throwing) * 0.02f * Cfg.StatPowerMultiplier;
		}

		public override void ModifyWeaponCrit(Item item, ref float crit)
		{
			if (item.DamageType != DamageClass.Throwing && IsThrown(item))
				crit += Pow(StatType.Throwing) * 1f * Cfg.StatPowerMultiplier;
		}

		/// <summary>Consumable thrown weapons (shuriken, knives, grenades, javelins) and modded throwing weapons.</summary>
		public static bool IsThrown(Item item) =>
			item.damage > 0 && item.ammo == AmmoID.None && (item.DamageType.CountsAsClass(DamageClass.Throwing) || (item.consumable && item.shoot > ProjectileID.None && item.DamageType.CountsAsClass(DamageClass.Ranged)));

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			modifiers.CritDamage += Imbue(ImbueType.CritDamage) + Res(ResonanceType.CritDamage) * 0.02f;

			if (LevelGlobalNPC.IsBossLike(target))
				modifiers.FinalDamage *= 1f + Res(ResonanceType.BossSlayer) * 0.01f;

			// Fighting above your level: your hits are weaker.
			int gap = Math.Min(LevelGlobalNPC.LevelOf(target), Progression.MaxLevel) - EffectiveLevel; // no penalty for levels nobody can reach
			if (Cfg.EnableMobLevels && gap > 0)
			{
				float penalty = Math.Min(gap * Cfg.UnderlevelDamageDealtPenaltyPercentPerLevel, Cfg.UnderlevelDamageDealtMaxPenaltyPercent) / 100f;
				modifiers.FinalDamage *= 1f - penalty;
			}
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Player.whoAmI != Main.myPlayer || target.friendly || target.immortal || target.CountsAsACritter || FargosBosses.IsDummy(target))
				return;

			float steal = Math.Min(Imbue(ImbueType.Lifesteal) + Res(ResonanceType.Lifesteal) * 0.001f, ImbueCap(ImbueType.Lifesteal));
			GiveLifesteal(damageDone, steal);
		}

		/// <summary>Heals a share of damage dealt, at most 12 HP a second from all lifesteal together.</summary>
		private void GiveLifesteal(int damageDone, float steal)
		{
			if (steal <= 0f)
				return;

			lifestealPool += damageDone * steal * HealingMultiplier;
			const int maxPerSecond = 12;
			int heal = Math.Min((int)lifestealPool, maxPerSecond - lifestealHealedThisSecond);
			if (heal > 0)
			{
				lifestealPool -= heal;
				lifestealHealedThisSecond += heal;
				Player.Heal(heal);
			}
		}

		// ---------- Getting hit: underlevel penalty ----------

		private float DamageTakenMultiplier(int mobLevel)
		{
			int gap = Math.Min(mobLevel, Progression.MaxLevel) - EffectiveLevel;
			if (!Cfg.EnableMobLevels || gap <= 0)
				return 1f;
			// The first few levels of gap are mild; every level past that hurts a lot more.
			int grace = Math.Min(gap, Cfg.UnderlevelGraceLevels);
			int beyond = gap - grace;
			float percent = grace * Cfg.UnderlevelGraceDamageTakenPercentPerLevel + beyond * Cfg.UnderlevelDamageTakenPercentPerLevel;
			float extra = Math.Min(percent, Cfg.UnderlevelDamageTakenMaxPercent) / 100f;
			return 1f + extra;
		}

		public override void ModifyHitByNPC(NPC npc, ref Player.HurtModifiers modifiers)
		{
			modifiers.SourceDamage *= DamageTakenMultiplier(LevelGlobalNPC.LevelOf(npc));
		}

		public override void ModifyHitByProjectile(Projectile proj, ref Player.HurtModifiers modifiers)
		{
			if (proj.TryGetGlobalProjectile(out LevelGlobalProjectile lp) && lp.SourceLevel > 0)
				modifiers.SourceDamage *= DamageTakenMultiplier(lp.SourceLevel);
		}

		// ---------- Misc hooks ----------

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer)
				return;

			if (++lifestealTimer >= 60)
			{
				lifestealTimer = 0;
				lifestealHealedThisSecond = 0;
			}

			// Pick up level-ups when a boss kill raises the cap, and fix stats after config changes.
			if (++levelCheckTimer >= 60)
			{
				levelCheckTimer = 0;
				TryLevelUp();
				ValidateStats();
			}
		}

		public override void ProcessTriggers(TriggersSet triggersSet)
		{
			if (LevelingUISystem.OpenMenuKey?.JustPressed == true)
				ModContent.GetInstance<LevelingUISystem>().ToggleMenu();
		}

		public override void ModifyCaughtFish(Item fish)
		{
			if (!Cfg.FishingXP || Player.whoAmI != Main.myPlayer)
				return;
			GainXP((long)((10 + Math.Max(0, fish.rare) * 10) * (1 + Level * 0.05f) * (1f + FishingWebBonus) * Cfg.XPMultiplier));
		}

		private float FishingWebBonus => Player.GetModPlayer<global::RPGLeveling.Common.Proficiency.ProficiencyPlayer>()
			.Value(global::RPGLeveling.Common.Proficiency.WeaponType.Fishing, global::RPGLeveling.Common.Proficiency.NodeEffect.FishingXPPct);

		public override void Kill(double damage, int hitDirection, bool pvp, PlayerDeathReason damageSource)
		{
			// Damar (26 Dec): dying costs a share of your progress toward the next level (7/10/12% in Classic, Expert and
			// Master), so never a level. The enemy that killed you holds half of it (see DeathXP). Nothing is lost at max
			// level, or while a world's level cap has you playing below your real level.
			if (Player.whoAmI != Main.myPlayer || pvp || !Cfg.DeathXPLoss)
				return;
			long lost = AtMaxLevel || Synced ? 0 : XP * Systems.DeathXP.LossPercent / 100;
			XP -= lost;
			if (lost > 0)
			{
				CombatText.NewText(Player.getRect(), Color.OrangeRed, $"-{lost:N0} XP");
				Main.NewText($"You lost {lost:N0} XP.", Color.OrangeRed);
			}
			Systems.DeathXP.FindKiller(damageSource, out int npc, out int id);
			Systems.DeathXP.ReportDeath(Player.whoAmI, lost * Cfg.DeathXPReturnPercent / 100, npc, id);
		}

		/// <summary>
		/// XP won back from the enemy that killed you: exactly the amount it held. It skips GainXP on purpose, so no gem,
		/// banner, ability, quest or config bonus touches it, and a Stasis gem doesn't stop it.
		/// </summary>
		public void RecoverXP(long amount)
		{
			if (amount <= 0)
				return;
			CombatText.NewText(Player.getRect(), Color.Gold, $"+{amount:N0} XP");
			Main.NewText($"You won back {amount:N0} XP.", Color.Gold);
			if (AtMaxLevel)
			{
				GainResonanceXP(amount); // reached max level since dying
				return;
			}
			XP += amount;
			TryLevelUp();
			if (Level >= CurrentLevelCap && XP > XPNeeded)
				XP = XPNeeded;
		}

		// ---------- Saving ----------

		public override void SaveData(TagCompound tag)
		{
			tag["level"] = Level;
			tag["xp"] = XP;
			tag["stats"] = Stats;
			tag["resXp"] = ResonanceXP;
			tag["resEarned"] = ResonanceEarned;
			tag["resonance"] = Resonance;
			tag["pointsVersion"] = PointsVersion;
		}

		/// <summary>
		/// Bumped when the points per level change (3 to 2 in 0.2.16). A character saved on an older version gets one
		/// free stat reset on load, so they re-spend the new number of points; it never repeats.
		/// </summary>
		public const int PointsVersion = 2;
		private bool freeResetPending;

		public override void LoadData(TagCompound tag)
		{
			Level = Math.Max(1, tag.GetInt("level"));
			XP = tag.GetLong("xp");
			Stats = CopySized(tag.GetIntArray("stats"), StatInfo.Count);
			ResonanceXP = tag.GetLong("resXp");
			ResonanceEarned = tag.GetInt("resEarned");
			Resonance = CopySized(tag.GetIntArray("resonance"), StatInfo.ResonanceCount);
			if (tag.GetInt("pointsVersion") < PointsVersion && Level > 1)
			{
				Array.Clear(Stats);
				freeResetPending = true;
			}
		}

		public override void OnEnterWorld()
		{
			if (freeResetPending)
			{
				freeResetPending = false;
				Main.NewText($"Vanilla RPG Experience: you now get {Cfg.PointsPerLevel} stat points per level, so your stats were reset for free. You have {UnspentPoints} points to spend (press K).", 255, 214, 64);
			}
		}

		private static int[] CopySized(int[] source, int size)
		{
			int[] result = new int[size];
			Array.Copy(source, result, Math.Min(source.Length, size));
			return result;
		}

		// ---------- Multiplayer ----------

		/// <summary>Life Fruit this player has eaten, as other clients know it (sent with the level sync; Scan's gold segments).</summary>
		public int LifeFruitSeen;

		public int LifeFruit => Player.whoAmI == Main.myPlayer ? Player.ConsumedLifeFruit : LifeFruitSeen;

		public void SendSync(int toWho, int fromWho)
		{
			ModPacket packet = Mod.GetPacket();
			packet.Write((byte)RPGLeveling.MessageType.SyncLevelPlayer);
			packet.Write((byte)Player.whoAmI);
			packet.Write(Level);
			foreach (int s in Stats)
				packet.Write(s);
			foreach (int r in Resonance)
				packet.Write(r);
			packet.Write((byte)(Player.whoAmI == Main.myPlayer ? Player.ConsumedLifeFruit : LifeFruitSeen));
			packet.Send(toWho, fromWho);
		}

		public void ReceiveSync(BinaryReader reader)
		{
			Level = reader.ReadInt32();
			for (int i = 0; i < Stats.Length; i++)
				Stats[i] = reader.ReadInt32();
			for (int i = 0; i < Resonance.Length; i++)
				Resonance[i] = reader.ReadInt32();
			LifeFruitSeen = reader.ReadByte();
		}

		public override void SyncPlayer(int toWho, int fromWho, bool newPlayer) => SendSync(toWho, fromWho);

		public override void CopyClientState(ModPlayer targetCopy)
		{
			var clone = (LevelPlayer)targetCopy;
			clone.Level = Level;
			clone.Stats = (int[])Stats.Clone();
			clone.Resonance = (int[])Resonance.Clone();
			clone.LifeFruitSeen = Player.ConsumedLifeFruit;
		}

		public override void SendClientChanges(ModPlayer clientPlayer)
		{
			var clone = (LevelPlayer)clientPlayer;
			if (clone.Level != Level || !clone.Stats.SequenceEqual(Stats) || !clone.Resonance.SequenceEqual(Resonance) || clone.LifeFruitSeen != Player.ConsumedLifeFruit)
				SendSync(-1, -1);
		}
	}
}
