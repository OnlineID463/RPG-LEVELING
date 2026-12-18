using RPGLeveling.Common.Players;
using System;
using System.Linq;
using Microsoft.Xna.Framework;
using RPGLeveling.Common.Configs;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Proficiency
{
	/// <summary>Weapon proficiency: using a weapon type trains it and earns points for that type's skill tree.</summary>
	public class ProficiencyPlayer : ModPlayer
	{
		public long[] XP = new long[ProficiencyData.TypeCount];
		public int[] Level = new int[ProficiencyData.TypeCount];
		public int[][] Ranks = NewRanks();

		private static int[][] NewRanks() => Enumerable.Range(0, ProficiencyData.TypeCount).Select(_ => new int[ProficiencyData.NodesPerTree]).ToArray();

		private static LevelingConfig Cfg => LevelingConfig.Instance;

		public static int MaxRanks => Cfg.ProficiencyRanksPerNode;
		/// <summary>Points a web can ever earn: enough to max one capstone and the nodes leading to it, never the whole web.</summary>
		public static int MaxLevel => MaxRanks * Math.Clamp(Cfg.ProficiencyMaxNodes, 1, ProficiencyData.NodesPerTree);

		/// <summary>Mining and Fishing webs earn at most 6 nodes' worth (one capstone and its path, never the whole web).</summary>
		public static int MaxLevelFor(WeaponType t) => ProficiencyData.IsGathering(t) ? MaxRanks * Math.Min(6, Math.Max(1, Cfg.ProficiencyMaxNodes)) : MaxLevel;

		public int Unspent(WeaponType t) => Level[(int)t] - Ranks[(int)t].Sum();

		/// <summary>Player level needed for each row (tier) of the web. Row 0, the start node, needs none.</summary>
		public static int TierLevel(int row) => row switch
		{
			1 => Cfg.ProficiencyTier2Level,
			2 => Cfg.ProficiencyTier3Level,
			3 => Cfg.ProficiencyTier4Level,
			4 => Cfg.ProficiencyTier5Level,
			5 => Cfg.ProficiencyTier6Level,
			_ => 1,
		};

		/// <summary>Tiers (rows) a web has: 6 for weapon webs, fewer for Mining and Fishing.</summary>
		public static int TierCount(WeaponType t) => ProficiencyData.LayoutOf(t).Max(n => n.Row) + 1;

		/// <summary>Tiers of this web the character's level has opened (tier 1 is always open).</summary>
		public int UnlockedTiers(WeaponType t)
		{
			int level = Player.GetModPlayer<LevelPlayer>().EffectiveLevel, count = TierCount(t), open = 1;
			while (open < count && level >= TierLevel(open))
				open++;
			return open;
		}

		/// <summary>
		/// Proficiency levels (points) the character can hold in a web right now: the web's max shared evenly over its
		/// tiers, rounded up, times the tiers their level has opened. Past it, that weapon earns no XP until the next tier.
		/// </summary>
		public int CapFor(WeaponType t) => (int)Math.Ceiling(MaxLevelFor(t) * (double)UnlockedTiers(t) / TierCount(t));

		/// <summary>Level of the next tier, or 0 if every tier is open.</summary>
		public int NextTierLevel(WeaponType t) { int u = UnlockedTiers(t); return u < TierCount(t) ? TierLevel(u) : 0; }

		public bool LevelMet(WeaponType t, int node) => Player.GetModPlayer<LevelPlayer>().EffectiveLevel >= TierLevel(ProficiencyData.LayoutOf(t)[node].Row);

		/// <summary>True while the held item is a summon weapon (minion or sentry staff) or a whip.</summary>
		public bool HoldingSummonWeapon()
		{
			Item held = Player.HeldItem;
			return held != null && !held.IsAir && held.damage > 0 && held.CountsAsClass(DamageClass.Summon);
		}

		public bool IsUnlocked(WeaponType t, int node)
		{
			if (node >= ProficiencyData.NodeCount(t))
				return false;
			var (_, _, parents, requireAll) = ProficiencyData.LayoutOf(t)[node];
			// Each row is a tier: the player's level must be high enough as well as the links below it.
			if (!LevelMet(t, node))
				return false;
			if (parents.Length == 0)
				return true;
			// Only one capstone per web: taking a rank in one locks the other.
			if (ProficiencyData.IsCapstone(t, node) && Ranks[(int)t][ProficiencyData.OtherCapstone(t, node)] > 0)
				return false;
			int need = ProficiencyData.NodeUnlockRanks(t, node);
			int met = 0;
			foreach (int p in parents)
				if (Ranks[(int)t][p] >= need)
					met++;
			return requireAll ? met == parents.Length : met > 0;
		}

		public bool CanRankUp(WeaponType t, int node) => Unspent(t) > 0 && Ranks[(int)t][node] < MaxRanks && IsUnlocked(t, node);

		public void RankUp(WeaponType t, int node)
		{
			if (CanRankUp(t, node))
			{
				Ranks[(int)t][node]++;
				InvalidateValues();
			}
		}

		public void ResetTree(WeaponType t)
		{
			Array.Clear(Ranks[(int)t]);
			InvalidateValues();
		}

		/// <summary>Coin cost (copper) to reset one web: grows with the square of points spent (a full web is about 70 gold).</summary>
		public long ResetCost(WeaponType t)
		{
			double r = Ranks[(int)t].Sum();
			double silver = 20 * r + 2 * r * r;
			return (long)(silver * 100 * Cfg.RespecCostPercent / 100.0 * LevelPlayer.RespecScale);
		}

		/// <summary>Total value of one effect in one tree.</summary>
		public float Value(WeaponType t, NodeEffect effect)
		{
			// Value is asked for dozens of times per player every tick (stats, hits, regen, tooltips), so the totals
			// of every tree are worked out once per tick, and again whenever ranks change.
			if (valueCache == null || valueCacheTick != Main.GameUpdateCount || valueCachePower != Cfg.ProficiencyPower)
				RebuildValueCache();
			return valueCache[(int)t * EffectCount + (int)effect];
		}

		private static readonly int EffectCount = (int)Enum.GetValues<NodeEffect>().Max() + 1;
		private float[] valueCache;
		private uint valueCacheTick;
		private float valueCachePower;

		/// <summary>Call after changing Ranks so Value() picks it up straight away (the game may be paused).</summary>
		private void InvalidateValues() => valueCache = null;

		private void RebuildValueCache()
		{
			valueCache ??= new float[ProficiencyData.TypeCount * EffectCount];
			Array.Clear(valueCache);
			for (int t = 0; t < ProficiencyData.TypeCount; t++)
			{
				Node[] tree = ProficiencyData.Trees[t];
				int[] ranks = Ranks[t];
				for (int i = 0; i < tree.Length; i++)
					valueCache[t * EffectCount + (int)tree[i].Effect] += tree[i].PerRank * ranks[i];
			}
			float power = Cfg.ProficiencyPower;
			for (int i = 0; i < valueCache.Length; i++)
				valueCache[i] *= power;
			valueCacheTick = Main.GameUpdateCount;
			valueCachePower = power;
		}

		/// <summary>Sum of an effect over every tree (for effects that are not tied to one weapon).</summary>
		private float ValueAll(NodeEffect effect)
		{
			float total = 0f;
			for (int t = 0; t < ProficiencyData.TypeCount; t++)
				total += Value((WeaponType)t, effect);
			return total;
		}

		// ---------- Earning proficiency ----------

		/// <summary>
		/// Weapon XP comes from connecting hits, not damage. Each hit is worth the base XP scaled by how long the weapon
		/// takes per use (ticks / standard ticks), clamped between the config min and max, so slow weapons earn more per
		/// hit and fast ones less, and XP per second stays even from the first sword to the end game. Damage over time,
		/// dummies, critters, statue spawns and other trivial targets give nothing. An earned banner for the mob adds 2%.
		/// </summary>
		private void Train(WeaponType? type, NPC target, float useTicks, float pierceFactor = 1f)
		{
			if (type == null || Player.whoAmI != Main.myPlayer)
				return;
			if (target.friendly || target.immortal || target.dontTakeDamage || target.CountsAsACritter || target.lifeMax <= 5
				|| target.type == NPCID.TargetDummy || target.SpawnedFromStatue)
				return;

			float speed = Math.Clamp(useTicks / Math.Max(1f, Cfg.ProficiencyStandardUseTicks),
				Cfg.ProficiencyMinHitXPPercent / 100f, Math.Max(Cfg.ProficiencyMinHitXPPercent, Cfg.ProficiencyMaxHitXPPercent) / 100f);
			float xp = Cfg.ProficiencyBaseXPPerHit * speed * pierceFactor * Cfg.ProficiencyXPMultiplier;
			if (Player.GetModPlayer<BannerPlayer>().Active(Item.NPCtoBanner(target.BannerID())))
				xp *= 1f + BannerProficiencyBonus;
			partialXP[(int)type.Value] += xp;
			long whole = (long)partialXP[(int)type.Value];
			if (whole <= 0)
				return;
			partialXP[(int)type.Value] -= whole;
			AddProficiencyXP(type.Value, whole);
		}

		/// <summary>An earned banner gives this much more weapon XP against that mob, for its owner only.</summary>
		public const float BannerProficiencyBonus = 0.02f;

		/// <summary>Fractions of weapon XP carried between hits, so small per-hit values are never rounded away.</summary>
		private readonly float[] partialXP = new float[ProficiencyData.TypeCount];

		/// <summary>Mining and Fishing train from blocks mined and fish caught.</summary>
		public void TrainGathering(WeaponType type, long amount)
		{
			if (Player.whoAmI != Main.myPlayer || amount <= 0)
				return;
			AddProficiencyXP(type, Math.Max(1, (long)(amount * Cfg.ProficiencyXPMultiplier)));
		}

		private void AddProficiencyXP(WeaponType type, long amount)
		{
			int t = (int)type;
			int max = CapFor(type);
			if (Level[t] >= max)
				return; // capped for this tier: no XP until the character reaches the next tier's level
			XP[t] += amount;
			while (Level[t] < max && XP[t] >= ProficiencyData.XPToNext(type, Level[t]))
			{
				XP[t] -= ProficiencyData.XPToNext(type, Level[t]);
				Level[t]++;
				SoundEngine.PlaySound(SoundID.Item35, Player.Center);
				CombatText.NewText(Player.getRect(), new Color(180, 255, 140), $"{type} proficiency {Level[t]}");
			}
		}

		public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
		{
			WeaponType? type = ProficiencyData.Classify(item);
			Train(type, target, Player.itemAnimationMax > 0 ? Player.itemAnimationMax : item.useAnimation);
			AfterHit(type, target);
			HealOnKill(type, target);
		}

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (proj.TryGetGlobalProjectile(out ProficiencyGlobalProjectile g))
			{
				Train(g.Type, target, g.HitTicks(proj), g.PierceFactor());
				g.Hits++;
				AfterHit(g.Type, target);
				HealOnKill(g.Type, target);
			}
		}

		private void AfterHit(WeaponType? type, NPC target)
		{
			if (type == WeaponType.Whips && Value(WeaponType.Whips, NodeEffect.WhipRally) > 0f)
				rallyTimer = 180;
			float suppress = type is WeaponType t ? Value(t, NodeEffect.Suppress) : 0f;
			if (suppress > 0f && target.TryGetGlobalNPC(out SuppressedNPC s))
			{
				s.Timer = 120;
				s.Amount = Math.Min(suppress, 0.08f); // Suppressing Fire caps at 8% (Damar)
				s.By = Player.whoAmI;
			}
		}

		private void HealOnKill(WeaponType? type, NPC target)
		{
			if (type == null || target.life > 0 || target.CountsAsACritter || target.SpawnedFromStatue || Player.whoAmI != Main.myPlayer)
				return;
			int heal = (int)Value(type.Value, NodeEffect.LifeOnKill);
			if (heal > 0)
				Player.Heal(heal);
		}

		// ---------- Effects ----------

		private void ApplyHitBonuses(WeaponType? type, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (type == null)
				return;
			WeaponType t = type.Value;
			modifiers.FlatBonusDamage += Value(t, NodeEffect.FlatDamage);
			modifiers.ArmorPenetration += Value(t, NodeEffect.ArmorPen);
			modifiers.SourceDamage += Value(t, NodeEffect.HitDamagePct);
			modifiers.CritDamage += Value(t, NodeEffect.CritDamage);

			float life = Player.statLifeMax2 > 0 ? (float)Player.statLife / Player.statLifeMax2 : 1f;
			float berserk = Value(t, NodeEffect.LowHpDamage);
			if (berserk > 0f && life < 0.3f)
				modifiers.SourceDamage += berserk * (1f + 2f * (0.3f - life) / 0.3f);
			float composure = Value(t, NodeEffect.HighHpDamage);
			if (composure > 0f && life >= 0.75f)
				modifiers.SourceDamage += composure * (Player.statLife >= Player.statLifeMax2 ? 1.5f : (life - 0.75f) / 0.25f);
			if (dodgeTimer > 0)
				modifiers.SourceDamage += Value(t, NodeEffect.DodgeDamage);

			// Class keystones. Each effect only exists in one web, so Value() is 0 for every other weapon type.
			float targetLife = target.lifeMax > 0 ? (float)target.life / target.lifeMax : 1f;
			float tiles = Vector2.Distance(Player.Center, target.Center) / 16f;
			if (targetLife < 0.5f)
				modifiers.SourceDamage += Value(t, NodeEffect.ExecuteDamage);
			if (targetLife >= 0.9f)
				modifiers.SourceDamage += Value(t, NodeEffect.OpenerDamage);
			if (tiles <= 14f) // Point Blank range (Damar: 14 tiles)
				modifiers.SourceDamage += Value(t, NodeEffect.CloseRangeDamage);
			if (tiles > 30f)
				modifiers.SourceDamage += Value(t, NodeEffect.LongRangeDamage);
			if (t == WeaponType.Sentries && tiles <= 15f)
				modifiers.SourceDamage += Value(t, NodeEffect.NearYouDamage);
			if (hurtTimer > 0)
				modifiers.SourceDamage += Value(t, NodeEffect.HurtDamage);
			if (Player.velocity.Length() > 4f)
				modifiers.SourceDamage += Value(t, NodeEffect.MovingDamage);
			if (Player.statManaMax2 > 0)
				modifiers.SourceDamage += Value(t, NodeEffect.ManaFractionDamage) * Player.statMana / Player.statManaMax2;
			if (placeTimer > 0)
				modifiers.SourceDamage += Value(t, NodeEffect.PlaceRush);
			if (t == WeaponType.Minions)
			{
				if (rallyTimer > 0)
					modifiers.SourceDamage += Value(WeaponType.Whips, NodeEffect.WhipRally);
				float used = Player.slotsMinions;
				modifiers.SourceDamage += Value(t, NodeEffect.UnusedSlotDamage) * Math.Clamp(Player.maxMinions - used, 0f, 5f);
				modifiers.SourceDamage += Value(t, NodeEffect.PerMinionDamage) * Math.Clamp(used, 0f, 10f);
			}
			float focus = Value(t, NodeEffect.FocusStack);
			if (focus > 0f)
			{
				focusStacks = target.whoAmI == focusTarget ? Math.Min(focusStacks + 1, 5) : 1;
				focusTarget = target.whoAmI;
				modifiers.SourceDamage += Math.Min(focus * focusStacks, 0.04f); // Hunter's Mark caps at +4% (Damar)
			}
		}

		// ---------- Keystone state ----------

		private int hurtTimer, rallyTimer, placeTimer, fireStacks, fireTimer, castStacks, castTimer, focusTarget = -1, focusStacks;

		/// <summary>Overclock: called when this player places a sentry.</summary>
		public void OnSentryPlaced() => placeTimer = 300;

		public override void OnHurt(Player.HurtInfo info) => hurtTimer = 180;

		public override void ModifyHitByNPC(NPC npc, ref Player.HurtModifiers modifiers) => ApplyDecoy(npc.Center, ref modifiers);

		public override void ModifyHitByProjectile(Projectile proj, ref Player.HurtModifiers modifiers) => ApplyDecoy(proj.Center, ref modifiers);

		/// <summary>Decoy: an attack from near one of your sentries hurts less.</summary>
		private void ApplyDecoy(Vector2 from, ref Player.HurtModifiers modifiers)
		{
			float decoy = Value(WeaponType.Sentries, NodeEffect.DecoyDR);
			if (decoy <= 0f)
				return;
			for (int i = 0; i < Main.maxProjectiles; i++)
			{
				Projectile p = Main.projectile[i];
				if (p.active && p.sentry && p.owner == Player.whoAmI && Vector2.Distance(p.Center, from) <= 15f * 16f)
				{
					modifiers.FinalDamage *= 1f - Math.Min(decoy, 0.5f);
					return;
				}
			}
		}

		/// <summary>Mana cost cut from the Magic web for this item. LevelPlayer applies it under the mod-wide cap.</summary>
		public float ManaCostReduction(Item item)
		{
			if (ProficiencyData.Classify(item) is not WeaponType t)
				return 0f;
			return Value(t, NodeEffect.ManaCostHeld) + (castTimer > 0 ? Value(t, NodeEffect.CastStack) * castStacks : 0f);
		}

		public override void OnConsumeMana(Item item, int manaConsumed)
		{
			if (ProficiencyData.Classify(item) is WeaponType t && Value(t, NodeEffect.CastStack) > 0f)
			{
				castStacks = castTimer > 0 ? Math.Min(castStacks + 1, 5) : 1;
				castTimer = 60;
			}
		}

		// ---------- Dodging (Counterstrike / Retaliation) ----------

		private int dodgeTimer;

		/// <summary>Called whenever this player dodges a hit (Agility dodge, Black Belt, Shadow Dodge, Brain of Confusion).</summary>
		public void OnDodge() => dodgeTimer = 240;

		public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers) =>
			ApplyHitBonuses(ProficiencyData.Classify(item), target, ref modifiers);

		public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (proj.TryGetGlobalProjectile(out ProficiencyGlobalProjectile g))
				ApplyHitBonuses(g.Type, target, ref modifiers);
		}

		public override void ModifyWeaponCrit(Item item, ref float crit)
		{
			if (ProficiencyData.Classify(item) is WeaponType t)
			{
				crit += Value(t, NodeEffect.Crit);
				if (dodgeTimer > 0)
					crit += Value(t, NodeEffect.DodgeCrit);
			}
		}

		public override void ModifyWeaponKnockback(Item item, ref StatModifier knockback)
		{
			if (ProficiencyData.Classify(item) is WeaponType t)
				knockback += Value(t, NodeEffect.Knockback);
		}

		public override void UpdateLifeRegen()
		{
			float hpPerSecond = ValueAll(NodeEffect.LifeRegen);
			if (ProficiencyData.Classify(Player.HeldItem) is WeaponType held)
				hpPerSecond += Value(held, NodeEffect.LifeRegenHeld);
			if (Player.HeldItem.fishingPole > 0)
				hpPerSecond += Value(WeaponType.Fishing, NodeEffect.LifeRegenRod);
			Player.lifeRegen += (int)(hpPerSecond * 2f);
		}

		public override void ModifyItemScale(Item item, ref float scale)
		{
			if (ProficiencyData.Classify(item) is WeaponType t)
				scale *= 1f + Value(t, NodeEffect.ItemScale);
		}

		public override float UseSpeedMultiplier(Item item)
		{
			if (ProficiencyData.Classify(item) is WeaponType t)
				return 1f + Value(t, NodeEffect.UseSpeed) + (fireTimer > 0 ? Math.Min(Value(t, NodeEffect.FireRateStack) * fireStacks, 0.07f) : 0f) /* Hair Trigger caps at +7% */;
			return 1f;
		}

		public override void ModifyShootStats(Item item, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
		{
			if (ProficiencyData.Classify(item) is WeaponType t)
			{
				velocity *= 1f + Value(t, NodeEffect.Velocity);
				if (Value(t, NodeEffect.FireRateStack) > 0f)
				{
					fireStacks = fireTimer > 0 ? Math.Min(fireStacks + 1, 5) : 1;
					fireTimer = Math.Max(item.useAnimation, item.useTime) + 20;
				}
			}
		}

		public override bool CanConsumeAmmo(Item weapon, Item ammo)
		{
			if (ProficiencyData.Classify(weapon) is WeaponType t)
				return Main.rand.NextFloat() >= Value(t, NodeEffect.AmmoSave);
			return true;
		}

		public override void PostUpdateEquips()
		{
			if (ProficiencyData.Classify(Player.HeldItem) is WeaponType held)
			{
				Player.endurance += Value(held, NodeEffect.HeldDR);
				Player.statDefense += (int)Value(held, NodeEffect.HeldDefense);
				Player.moveSpeed += Value(held, NodeEffect.MoveSpeedHeld);
				Player.statLifeMax2 += (int)Value(held, NodeEffect.MaxLifeHeld);
			}

			Player.statDefense += (int)ValueAll(NodeEffect.Defense);
			Player.endurance += ValueAll(NodeEffect.DamageReduction);
			Player.statLifeMax2 += (int)ValueAll(NodeEffect.MaxLife);
			Player.moveSpeed += ValueAll(NodeEffect.MoveSpeed);

			// Minions and sentries never die in Terraria, so "while you have minions/sentries out" would be free and
			// permanent, even for a melee player who summons one just for the defense. These defensive bonuses only
			// count while a summon weapon or whip is held, so they stay part of playing a summoner.
			bool summoning = HoldingSummonWeapon();
			if (summoning && Player.numMinions > 0)
				Player.endurance += Value(WeaponType.Whips, NodeEffect.MinionsOutDR);
			if (summoning)
				Player.endurance += Value(WeaponType.Minions, NodeEffect.PerMinionDR) * Math.Clamp(Player.slotsMinions, 0f, 5f);
			if (Player.statManaMax2 > 0 && Player.statMana > Player.statManaMax2 / 2)
				Player.endurance += Value(WeaponType.Magic, NodeEffect.HighManaDR);
			float distanceDR = Value(WeaponType.Bows, NodeEffect.NoNearbyDR);
			if (distanceDR > 0f && !EnemyWithin(10f * 16f))
				Player.endurance += distanceDR;

			Player.manaRegenBonus += (int)ValueAll(NodeEffect.ManaRegen);
			Player.statManaMax2 += (int)ValueAll(NodeEffect.MaxMana);
			Player.whipRangeMultiplier += ValueAll(NodeEffect.WhipRange);
			Player.GetKnockback(DamageClass.Summon) += ValueAll(NodeEffect.SummonKnockback);
			Player.GetDamage(DamageClass.Summon) += ValueAll(NodeEffect.SummonDamage);
			Player.maxMinions += (int)ValueAll(NodeEffect.MinionSlots);
			Player.maxTurrets += (int)ValueAll(NodeEffect.SentrySlots);

			int sentries = 0;
			for (int i = 0; summoning && i < Main.maxProjectiles && sentries < 3; i++)
			{
				Projectile p = Main.projectile[i];
				if (p.active && p.sentry && p.owner == Player.whoAmI)
					sentries++;
			}
			Player.statDefense += (int)(ValueAll(NodeEffect.DefensePerSentry) * sentries);
			Player.endurance += ValueAll(NodeEffect.DRPerSentry) * sentries;

			// Mining web
			Player.pickSpeed -= Value(WeaponType.Mining, NodeEffect.MiningSpeed) + Value(WeaponType.Mining, NodeEffect.SpelunkerSight);
			Player.breathMax += (int)Value(WeaponType.Mining, NodeEffect.BreathMax);
			bool underground = Player.ZoneDirtLayerHeight || Player.ZoneRockLayerHeight || Player.ZoneUnderworldHeight;
			if (underground)
			{
				Player.moveSpeed += Value(WeaponType.Mining, NodeEffect.UndergroundMoveSpeed);
				Player.statDefense += (int)Value(WeaponType.Mining, NodeEffect.UndergroundDefense);
				if (Value(WeaponType.Mining, NodeEffect.SpelunkerSight) > 0f)
					Player.findTreasure = true;
			}

			// Fishing web
			if (Value(WeaponType.Fishing, NodeEffect.SonarSight) > 0f)
				Player.sonarPotion = true;
		}

		// ---------- Fishing web ----------

		public override void GetFishingLevel(Item fishingRod, Item bait, ref float fishingLevel)
		{
			fishingLevel += Value(WeaponType.Fishing, NodeEffect.FishingPower) + Value(WeaponType.Fishing, NodeEffect.SonarSight);
		}

		public override bool? CanConsumeBait(Item bait)
		{
			float save = Value(WeaponType.Fishing, NodeEffect.BaitSave);
			if (save > 0f && Main.rand.NextFloat() < save)
				return false;
			return null;
		}

		public override void ModifyFishingAttempt(ref Terraria.DataStructures.FishingAttempt attempt)
		{
			float up = Value(WeaponType.Fishing, NodeEffect.RarityUp);
			if (up > 0f && Main.rand.NextFloat() < up)
			{
				if (!attempt.uncommon) attempt.uncommon = true;
				else if (!attempt.rare) attempt.rare = true;
				else if (!attempt.veryrare) attempt.veryrare = true;
				else attempt.legendary = true;
			}
			float crate = Value(WeaponType.Fishing, NodeEffect.CrateChance);
			if (crate > 0f && !attempt.crate && Main.rand.NextFloat() < crate)
				attempt.crate = true;
		}

		public override void ModifyCaughtFish(Item fish)
		{
			bool questFish = Main.anglerQuestItemNetIDs != null && Main.anglerQuestItemNetIDs.Contains(fish.type);
			float twin = Value(WeaponType.Fishing, NodeEffect.DoubleCatch);
			if (twin > 0f && !questFish && fish.maxStack > 1 && Main.rand.NextFloat() < twin)
				fish.stack *= 2;
			// Training: every catch counts, rarer catches and quest fish count more.
			TrainGathering(WeaponType.Fishing, questFish ? 120 : 30 + Math.Max(0, fish.rare) * 15);
		}

		public override void AnglerQuestReward(float rareMultiplier, System.Collections.Generic.List<Item> rewardItems)
			=> TrainGathering(WeaponType.Fishing, 300);

		private bool EnemyWithin(float range)
		{
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC n = Main.npc[i];
				if (n.active && !n.friendly && n.lifeMax > 5 && !n.CountsAsACritter && Vector2.Distance(n.Center, Player.Center) <= range)
					return true;
			}
			return false;
		}

		// ---------- Saving ----------

		public override void SaveData(TagCompound tag)
		{
			tag["profXp"] = XP.ToList();
			tag["profLevel"] = Level;
			tag["profRanks"] = Ranks.SelectMany(r => r).ToArray();
			tag["profLayout"] = ProficiencyData.NodesPerTree;
		}

		public override void LoadData(TagCompound tag)
		{
			var xp = tag.GetList<long>("profXp");
			for (int i = 0; i < Math.Min(xp.Count, XP.Length); i++)
				XP[i] = xp[i];
			int[] lv = tag.GetIntArray("profLevel");
			Array.Copy(lv, Level, Math.Min(lv.Length, Level.Length));
			int[] flat = tag.GetIntArray("profRanks");
			Ranks = NewRanks();
			InvalidateValues();
			if (tag.GetInt("profLayout") == ProficiencyData.NodesPerTree)
			{
				for (int i = 0; i < flat.Length && i < ProficiencyData.TypeCount * ProficiencyData.NodesPerTree; i++)
					Ranks[i / ProficiencyData.NodesPerTree][i % ProficiencyData.NodesPerTree] = flat[i];
			}
			else
			{
				// Saves from before v0.2 had 6 nodes per tree: move those ranks to their place in the new web.
				int oldCount = ProficiencyData.OldNodeMap.Length;
				for (int i = 0; i < flat.Length && i < ProficiencyData.TypeCount * oldCount; i++)
					Ranks[i / oldCount][ProficiencyData.OldNodeMap[i % oldCount]] = flat[i];
			}
		}

		public override void PostUpdate()
		{
			if (dodgeTimer > 0)
				dodgeTimer--;
			if (hurtTimer > 0)
				hurtTimer--;
			if (rallyTimer > 0)
				rallyTimer--;
			if (placeTimer > 0)
				placeTimer--;
			if (fireTimer > 0)
				fireTimer--;
			if (castTimer > 0)
				castTimer--;

			// Keep things valid if the ranks-per-node setting is lowered. (Plain loops: this runs every tick for every player.)
			int maxRanks = MaxRanks;
			for (int t = 0; t < ProficiencyData.TypeCount; t++)
			{
				WeaponType wt = (WeaponType)t;
				Level[t] = Math.Min(Level[t], MaxLevelFor(wt));
				int a = ProficiencyData.IsGathering(wt) ? 6 : 14;
				int[] ranks = Ranks[t];
				int nodeCount = ProficiencyData.NodeCount(wt);
				int sum = 0;
				bool invalid = false;
				for (int i = 0; i < ranks.Length; i++)
				{
					sum += ranks[i];
					if (ranks[i] > maxRanks || (i >= nodeCount && ranks[i] > 0))
						invalid = true;
				}
				if (invalid || sum > Level[t] || ranks[a] > 0 && ranks[a + 1] > 0)
					ResetTree(wt);
			}
		}
	}

	/// <summary>Remembers which weapon type fired a projectile, so its hits train and use the right tree.</summary>
	public class ProficiencyGlobalProjectile : GlobalProjectile
	{
		public WeaponType? Type;

		/// <summary>Ticks per use of the weapon that made this projectile (0 if unknown), and the hits it has landed.</summary>
		public float UseTicks;
		public int Hits;

		public override bool InstancePerEntity => true;

		/// <summary>
		/// How long this source takes per hit, for weapon XP. Minions and sentries go by how often they can hit one enemy
		/// (their hit cooldown), with a default for those that use the normal enemy immunity. Everything else goes by
		/// the weapon's time per use (whips included).
		/// </summary>
		public float HitTicks(Projectile proj)
		{
			if (Type == WeaponType.Minions || Type == WeaponType.Sentries)
			{
				if (proj.usesLocalNPCImmunity && proj.localNPCHitCooldown > 0)
					return proj.localNPCHitCooldown;
				if (proj.usesIDStaticNPCImmunity && proj.idStaticNPCHitCooldown > 0)
					return proj.idStaticNPCHitCooldown;
				return LevelingConfig.Instance.ProficiencyMinionDefaultHitTicks;
			}
			return UseTicks > 0 ? UseTicks : LevelingConfig.Instance.ProficiencyStandardUseTicks;
		}

		/// <summary>Each further hit from the same shot is worth less than the last, down to a floor. Minions and sentries keep full value.</summary>
		public float PierceFactor()
		{
			if (Type == WeaponType.Minions || Type == WeaponType.Sentries || Hits == 0)
				return 1f;
			var c = LevelingConfig.Instance;
			return Math.Max(c.PierceXPFloorPercent / 100f, (float)Math.Pow(c.PierceXPFalloffPercent / 100f, Hits));
		}

		public override bool AppliesToEntity(Projectile entity, bool lateInstantiation) => lateInstantiation && entity.friendly;

		public override void OnSpawn(Projectile projectile, Terraria.DataStructures.IEntitySource source)
		{
			if (source is Terraria.DataStructures.EntitySource_ItemUse use)
			{
				Type = ProficiencyData.Classify(use.Item);
				Player owner = use.Player ?? (projectile.owner >= 0 && projectile.owner < Main.maxPlayers ? Main.player[projectile.owner] : null);
				UseTicks = owner != null && owner.itemTimeMax > 0 ? owner.itemTimeMax : use.Item.useTime;
				if (ProjectileID.Sets.IsAWhip[projectile.type] || UseTicks <= 0)
					UseTicks = owner != null && owner.itemAnimationMax > 0 ? owner.itemAnimationMax : use.Item.useAnimation;
			}
			else if (source is Terraria.DataStructures.EntitySource_Parent { Entity: Projectile parent } && parent.TryGetGlobalProjectile(out ProficiencyGlobalProjectile pg))
			{
				Type = pg.Type;
				UseTicks = pg.UseTicks;
			}

			if (projectile.sentry)
			{
				Type = WeaponType.Sentries;
				if (source is Terraria.DataStructures.EntitySource_ItemUse && projectile.owner >= 0 && projectile.owner < Main.maxPlayers)
					Main.player[projectile.owner].GetModPlayer<ProficiencyPlayer>().OnSentryPlaced();
			}
			else if (projectile.minion && Type != WeaponType.Sentries)
				Type = WeaponType.Minions;
		}
	}

	/// <summary>Suppressing Fire: an enemy you shot recently deals less damage to you.</summary>
	public class SuppressedNPC : GlobalNPC
	{
		public int Timer, By = -1;
		public float Amount;

		public override bool InstancePerEntity => true;

		public override void PostAI(NPC npc)
		{
			if (Timer > 0)
				Timer--;
		}

		public override void ModifyHitPlayer(NPC npc, Player target, ref Player.HurtModifiers modifiers)
		{
			if (Timer > 0 && target.whoAmI == By)
				modifiers.FinalDamage *= 1f - Amount;
		}
	}

	/// <summary>Tells proficiency when a vanilla dodge happens.</summary>
	public class DodgeHooks : ModSystem
	{
		public override void Load()
		{
			On_Player.NinjaDodge += (orig, self) => { orig(self); self.GetModPlayer<ProficiencyPlayer>().OnDodge(); };
			On_Player.ShadowDodge += (orig, self) => { orig(self); self.GetModPlayer<ProficiencyPlayer>().OnDodge(); };
			On_Player.BrainOfConfusionDodge += (orig, self) => { orig(self); self.GetModPlayer<ProficiencyPlayer>().OnDodge(); };
		}
	}

	/// <summary>Throwing proficiency: a chance not to use up thrown weapons.</summary>
	public class ProficiencyGlobalItem : GlobalItem
	{
		public override bool AppliesToEntity(Item entity, bool lateInstantiation) => lateInstantiation && entity.consumable && entity.damage > 0;

		public override bool ConsumeItem(Item item, Player player)
		{
			if (ProficiencyData.Classify(item) != WeaponType.Throwing)
				return true;
			float save = player.GetModPlayer<ProficiencyPlayer>().Value(WeaponType.Throwing, NodeEffect.ConsumeSave);
			return Main.rand.NextFloat() >= save;
		}
	}
}
