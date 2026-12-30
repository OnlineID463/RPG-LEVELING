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

		private static int[][] NewRanks() => Enumerable.Range(0, ProficiencyData.TypeCount).Select(t => new int[ProficiencyData.NodeCount((WeaponType)t)]).ToArray();

		private static LevelingConfig Cfg => LevelingConfig.Instance;

		public static int MaxRanks => Cfg.ProficiencyRanksPerNode;
		/// <summary>Points a weapon web can ever earn (90 by default): a capstone path and some breadth, never the whole web.</summary>
		public static int MaxPoints => Cfg.ProficiencyWeaponPointCap;

		/// <summary>Points one proficiency level gives: 2 for weapon webs by default, always 1 for Mining and Fishing.</summary>
		public static int PointsPerLevel(WeaponType t) => ProficiencyData.IsGathering(t) ? 1 : Math.Max(1, Cfg.ProficiencyPointsPerLevel);

		/// <summary>Mining and Fishing use the smaller web and their own cap (50 by default).</summary>
		public static int MaxLevelFor(WeaponType t) => ProficiencyData.IsGathering(t) ? Cfg.ProficiencyGatheringMaxPoints
			: (MaxPoints + PointsPerLevel(t) - 1) / PointsPerLevel(t);

		/// <summary>Points this web has earned (levels x points per level, never past the point cap).</summary>
		public int Points(WeaponType t) => ProficiencyData.IsGathering(t) ? Level[(int)t] : Math.Min(Level[(int)t] * PointsPerLevel(t), MaxPoints);

		/// <summary>Sub nodes have one rank, main nodes the configured ranks.</summary>
		public static int MaxRanksFor(WeaponType t, int node) => ProficiencyData.IsSub(t, node) ? 1 : MaxRanks;

		public int Unspent(WeaponType t) => Points(t) - Ranks[(int)t].Sum();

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
		public static int TierCount(WeaponType t) => ProficiencyData.IsGathering(t) ? SmallTiers : BigTiers;
		private static readonly int BigTiers = ProficiencyData.BigLayout.Max(n => n.Row) + 1, SmallTiers = ProficiencyData.SmallLayout.Max(n => n.Row) + 1;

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
			WebNode w = ProficiencyData.LayoutOf(t)[node];
			int[] parents = w.Parents;
			bool requireAll = w.RequireAll;
			// Each row is a tier: the player's level must be high enough as well as the links below it.
			if (!LevelMet(t, node))
				return false;
			if (parents.Length == 0)
				return true;
			// Only one capstone per web: taking a rank in one locks the other.
			if (OtherCapstoneTaken(t, node))
				return false;
			int met = 0;
			foreach (int p in parents)
				if (Ranks[(int)t][p] >= ProficiencyData.ParentNeed(t, p))
					met++;
			return requireAll ? met == parents.Length : met > 0;
		}

		public bool CanRankUp(WeaponType t, int node) => Unspent(t) > 0 && Ranks[(int)t][node] < MaxRanksFor(t, node) && IsUnlocked(t, node);

		/// <summary>True if this is a capstone and another capstone of the web already has a rank (one capstone per web).</summary>
		public bool OtherCapstoneTaken(WeaponType t, int node)
		{
			if (!ProficiencyData.IsCapstone(t, node))
				return false;
			int[] r = Ranks[(int)t];
			var layout = ProficiencyData.LayoutOf(t);
			for (int i = 0; i < r.Length; i++)
				if (i != node && r[i] > 0 && layout[i].Kind == 2)
					return true;
			return false;
		}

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
			// of every tree are kept, and worked out again only when ranks or the power setting change.
			EnsureCache();
			return valueCache[(int)t * EffectCount + (int)effect];
		}

		/// <summary>
		/// A sub node bonus with the item's buckets (bits from ProficiencyData.BucketMask). Most items are in one bucket,
		/// so this is one or two array reads.
		/// </summary>
		public float SubValue(WeaponType t, int mask, NodeEffect effect)
		{
			if (mask == 0)
				return 0f;
			EnsureCache();
			float total = 0f;
			int baseIndex = (int)t * ProficiencyData.MaxBuckets;
			for (int b = 0; mask != 0 && b < ProficiencyData.MaxBuckets; b++, mask >>= 1)
				if ((mask & 1) != 0)
					total += subCache[(baseIndex + b) * EffectCount + (int)effect];
			return total;
		}

		/// <summary>Main node value plus the sub node bonus for these buckets.</summary>
		public float V(WeaponType t, int mask, NodeEffect effect) => Value(t, effect) + SubValue(t, mask, effect);

		/// <summary>Stat points from "+1 stat" sub nodes over every web.</summary>
		public int StatBonus(StatType stat)
		{
			EnsureCache();
			return statBonus[(int)stat];
		}

		/// <summary>Buckets of the held item (cached per item type).</summary>
		public int HeldMask => ProficiencyData.BucketMask(Player.HeldItem);

		private static int EffectCount => NPCs.ModSupport.EffectCount;
		private float[] valueCache, subCache;
		private readonly int[] statBonus = new int[StatInfo.Count];
		private float valueCachePower;

		/// <summary>Call after changing Ranks so Value() picks it up straight away (the game may be paused).</summary>
		public void InvalidateValues() => valueCache = null;

		private void EnsureCache()
		{
			if (valueCache == null || valueCachePower != Cfg.ProficiencyPower)
				RebuildValueCache();
		}

		private void RebuildValueCache()
		{
			valueCache ??= new float[ProficiencyData.TypeCount * EffectCount];
			subCache ??= new float[ProficiencyData.TypeCount * ProficiencyData.MaxBuckets * EffectCount];
			Array.Clear(valueCache);
			Array.Clear(subCache);
			Array.Clear(statBonus);
			for (int t = 0; t < ProficiencyData.TypeCount; t++)
			{
				Node[] tree = ProficiencyData.Trees[t];
				int[] ranks = Ranks[t];
				var layout = ProficiencyData.LayoutOf((WeaponType)t);
				for (int i = 0; i < tree.Length && i < ranks.Length; i++)
				{
					if (ranks[i] <= 0)
						continue;
					Node n = tree[i];
					if (n.Effect == NodeEffect.StatPoint)
						statBonus[n.Bucket] += (int)n.PerRank * ranks[i]; // stat points are not scaled by power
					else if (n.Bucket >= 0 && (layout[i].Kind == 3 || t == (int)WeaponType.Added))
						subCache[(t * ProficiencyData.MaxBuckets + n.Bucket) * EffectCount + (int)n.Effect] += n.PerRank * ranks[i];
					else
						valueCache[t * EffectCount + (int)n.Effect] += n.PerRank * ranks[i];
				}
			}
			float power = Cfg.ProficiencyPower;
			for (int i = 0; i < valueCache.Length; i++)
				valueCache[i] *= power;
			for (int i = 0; i < subCache.Length; i++)
				subCache[i] *= power;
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
				|| NPCs.ModSupport.IsDummy(target) || target.SpawnedFromStatue)
				return;

			float xp = pierceFactor;
			if (Player.GetModPlayer<BannerPlayer>().Active(Item.NPCtoBanner(target.BannerID())))
				xp *= 1f + BannerProficiencyBonus;
			EarnFromUse(type.Value, useTicks, xp);
		}

		/// <summary>Weapon XP for one use, as if it had hit an enemy. Add-ons call it for what doesn't hit, such as healing a teammate.</summary>
		public void EarnFromUse(WeaponType type, float useTicks, float factor = 1f)
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			float speed = Math.Clamp(useTicks / Math.Max(1f, Cfg.ProficiencyStandardUseTicks),
				Cfg.ProficiencyMinHitXPPercent / 100f, Math.Max(Cfg.ProficiencyMinHitXPPercent, Cfg.ProficiencyMaxHitXPPercent) / 100f);
			partialXP[(int)type] += Cfg.ProficiencyBaseXPPerHit * speed * factor * Cfg.ProficiencyXPMultiplier;
			long whole = (long)partialXP[(int)type];
			if (whole <= 0)
				return;
			partialXP[(int)type] -= whole;
			AddProficiencyXP(type, whole);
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

		public void AddProficiencyXP(WeaponType type, long amount)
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
				CombatText.NewText(Player.getRect(), new Color(180, 255, 140), $"{ProficiencyData.Name(type)} proficiency {Level[t]}" + (PointsPerLevel(type) > 1 ? $" (+{PointsPerLevel(type)} points)" : ""));
			}
		}

		public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
		{
			WeaponType? type = ProficiencyData.Classify(item);
			Train(type, target, Player.itemAnimationMax > 0 ? Player.itemAnimationMax : item.useAnimation);
			AfterHit(type, target, hit);
		}

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (proj.TryGetGlobalProjectile(out ProficiencyGlobalProjectile g))
			{
				Train(g.Type, target, g.HitTicks(proj), g.PierceFactor());
				g.Hits++;
				AfterHit(g.Type, target, hit);
			}
		}

		private void AfterHit(WeaponType? type, NPC target, NPC.HitInfo hit)
		{
			if (type is not WeaponType t)
				return;
			if (t == WeaponType.Whips)
			{
				if (Value(t, NodeEffect.WhipRally) > 0f)
					rallyTimer = 180;
				whipHitTimer = 180;
				float heal = Value(t, NodeEffect.WhipHeal);
				if (heal > 0f && healCooldown <= 0 && Player.whoAmI == Main.myPlayer)
				{
					Player.Heal((int)heal);
					healCooldown = 60;
				}
			}
			float suppress = Value(t, NodeEffect.Suppress);
			if (suppress > 0f && target.TryGetGlobalNPC(out SuppressedNPC s))
			{
				s.Timer = 120;
				s.Amount = Math.Min(suppress, 0.08f); // Suppressing Fire caps at 8% (Damar)
				s.By = Player.whoAmI;
			}

			// Hits in a row (Rhythm, Flow State): each hit within 1.5s of the last adds a stack, up to 5.
			streakStacks = streakTimer > 0 ? Math.Min(streakStacks + 1, 5) : 1;
			streakTimer = 90;
			streakType = t;

			if (hit.Crit)
			{
				if (Value(t, NodeEffect.CritChain) > 0f)
					critChainTimer = 180;
				float lifeOnCrit = Value(t, NodeEffect.LifeOnCrit);
				if (lifeOnCrit > 0f && critHealCooldown <= 0 && Player.whoAmI == Main.myPlayer)
				{
					Player.Heal((int)lifeOnCrit);
					critHealCooldown = 60;
				}
			}

			if (target.life <= 0 && !target.CountsAsACritter && !target.SpawnedFromStatue && target.lifeMax > 5)
				OnKill(t);
		}

		/// <summary>Kill effects for the weapon type that landed the killing blow.</summary>
		private void OnKill(WeaponType t)
		{
			killType = t;
			killTimer = 240;
			frenzyStacks = frenzyTimer > 0 ? Math.Min(frenzyStacks + 1, 5) : 1;
			frenzyTimer = 300;
			if (Player.whoAmI != Main.myPlayer)
				return;
			int heal = (int)Value(t, NodeEffect.LifeOnKill);
			if (heal > 0)
				Player.Heal(heal);
			int mana = (int)Value(t, NodeEffect.ManaOnKill);
			if (mana > 0 && Player.statMana < Player.statManaMax2)
			{
				Player.statMana = Math.Min(Player.statManaMax2, Player.statMana + mana);
				Player.ManaEffect(mana);
			}
		}

		// ---------- Effects ----------

		private bool Still => Math.Abs(Player.velocity.X) < 0.2f && Math.Abs(Player.velocity.Y) < 0.2f;
		private bool Airborne => Player.velocity.Y != 0f && !Player.mount.Active;

		private void ApplyHitBonuses(WeaponType? type, int mask, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (type == null)
				return;
			WeaponType t = type.Value;
			modifiers.FlatBonusDamage += V(t, mask, NodeEffect.FlatDamage);
			modifiers.ArmorPenetration += V(t, mask, NodeEffect.ArmorPen);
			float damage = V(t, mask, NodeEffect.HitDamagePct);
			modifiers.CritDamage += V(t, mask, NodeEffect.CritDamage);

			float life = Player.statLifeMax2 > 0 ? (float)Player.statLife / Player.statLifeMax2 : 1f;
			float berserk = Value(t, NodeEffect.LowHpDamage);
			if (berserk > 0f && life < 0.3f)
				damage += berserk * (1f + 2f * (0.3f - life) / 0.3f);
			float composure = Value(t, NodeEffect.HighHpDamage);
			if (composure > 0f && life >= 0.75f)
				damage += composure * (Player.statLife >= Player.statLifeMax2 ? 1.5f : (life - 0.75f) / 0.25f);
			if (dodgeTimer > 0)
				damage += Value(t, NodeEffect.DodgeDamage);

			float targetLife = target.lifeMax > 0 ? (float)target.life / target.lifeMax : 1f;
			float tiles = Vector2.Distance(Player.Center, target.Center) / 16f;
			if (NPCs.BossUtil.IsBoss(target) || NPCID.Sets.ShouldBeCountedAsBoss[target.type])
				damage += V(t, mask, NodeEffect.BossDamage);
			if (targetLife < 0.25f)
				damage += Value(t, NodeEffect.FinisherDamage);
			if (target.defense >= 20)
				damage += Value(t, NodeEffect.ArmoredDamage);
			if (killTimer > 0)
				damage += Value(t, NodeEffect.KillRushDamage);
			damage += Value(t, Main.dayTime ? NodeEffect.DayDamage : NodeEffect.NightDamage);
			float crowd = Value(t, NodeEffect.CrowdDamage);
			if (crowd > 0f)
				damage += crowd * EnemiesWithin(12f * 16f, 3);
			if (frenzyTimer > 0)
				damage += Value(t, NodeEffect.KillFrenzy) * frenzyStacks;
			if (fireHeld > 0)
				damage += Value(t, NodeEffect.SustainedFire) * Math.Min(fireHeld / 60f, 4f);
			if (Airborne)
				damage += Value(t, NodeEffect.AirborneDamage);

			// Class keystones. Each effect only exists in one web, so Value() is 0 for every other weapon type.
			if (targetLife < 0.5f)
				damage += Value(t, NodeEffect.ExecuteDamage);
			if (targetLife >= 0.75f)
				damage += Value(t, NodeEffect.OpenerDamage);
			if (tiles <= 14f) // Point Blank range (Damar: 14 tiles)
				damage += Value(t, NodeEffect.CloseRangeDamage);
			if (tiles > 30f)
				damage += Value(t, NodeEffect.LongRangeDamage);
			if (hitFromSentry && tiles <= 15f)
				damage += Value(t, NodeEffect.NearYouDamage);
			if (hitFromSentry && tiles > 20f)
				damage += Value(t, NodeEffect.FarSentryDamage);
			if (hurtTimer > 0)
				damage += Value(t, NodeEffect.HurtDamage) + Value(t, NodeEffect.HurtMinionDamage);
			if (Player.velocity.Length() > 4f)
				damage += Value(t, NodeEffect.MovingDamage);
			if (Player.statManaMax2 > 0)
				damage += Value(t, NodeEffect.ManaFractionDamage) * Player.statMana / Player.statManaMax2;
			if (placeTimer > 0)
				damage += Value(t, NodeEffect.PlaceRush);
			if (t == WeaponType.Minions && !hitFromSentry)
			{
				if (rallyTimer > 0)
					damage += Value(WeaponType.Whips, NodeEffect.WhipRally);
				float used = Player.slotsMinions;
				damage += Value(t, NodeEffect.UnusedSlotDamage) * Math.Clamp(Player.maxMinions - used, 0f, 5f);
				damage += Value(t, NodeEffect.PerMinionDamage) * Math.Clamp(used, 0f, 10f);
			}
			// Minions and sentries take their knockback bonus here (their weapon's knockback isn't used per hit).
			if (t == WeaponType.Minions)
				modifiers.Knockback += V(t, mask, NodeEffect.Knockback);
			float focus = Value(t, NodeEffect.FocusStack);
			if (focus > 0f)
			{
				focusStacks = target.whoAmI == focusTarget ? Math.Min(focusStacks + 1, 5) : 1;
				focusTarget = target.whoAmI;
				damage += Math.Min(focus * focusStacks, 0.04f); // Hunter's Mark caps at +4% (Damar)
			}
			modifiers.SourceDamage += damage;
		}

		/// <summary>Enemies within range of the player, counted up to a limit.</summary>
		private int EnemiesWithin(float range, int max)
		{
			int count = 0;
			float r2 = range * range;
			for (int i = 0; i < Main.maxNPCs && count < max; i++)
			{
				NPC n = Main.npc[i];
				if (n.active && !n.friendly && n.lifeMax > 5 && !n.CountsAsACritter && Vector2.DistanceSquared(n.Center, Player.Center) <= r2)
					count++;
			}
			return count;
		}

		// ---------- Keystone state ----------

		private int hurtTimer, rallyTimer, placeTimer, fireStacks, fireTimer, castStacks, castTimer, focusTarget = -1, focusStacks;
		private int whipHitTimer, healCooldown, critHealCooldown, critChainTimer, streakTimer, streakStacks, killTimer, frenzyTimer,
			frenzyStacks, shootTimer, fireHeld;
		private WeaponType streakType, killType;

		/// <summary>Overclock: called when this player places a sentry.</summary>
		public void OnSentryPlaced() => placeTimer = 300;

		public override void OnHurt(Player.HurtInfo info) => hurtTimer = 180;

		public override void ModifyHitByNPC(NPC npc, ref Player.HurtModifiers modifiers) => ApplyDecoy(npc.Center, ref modifiers);

		public override void ModifyHitByProjectile(Projectile proj, ref Player.HurtModifiers modifiers) => ApplyDecoy(proj.Center, ref modifiers);

		/// <summary>Evasion (while holding) and Shadowstep (after a throwing kill): a chance to take no damage.</summary>
		public override bool FreeDodge(Player.HurtInfo info)
		{
			float chance = 0f;
			int heldCount = HeldTypes();
			for (int i = 0; i < heldCount; i++)
				chance += Value(heldBuf[i].Type, NodeEffect.HeldDodge);
			if (killTimer > 180) // the 2s after a kill
				chance += Value(killType, NodeEffect.KillDodge);
			if (chance <= 0f || Main.rand.NextFloat() >= Math.Min(chance, 0.25f))
				return false;
			Player.SetImmuneTimeForAllTypes(Player.longInvince ? 80 : 40);
			OnDodge();
			return true;
		}

		/// <summary>Decoy: an attack from near one of your sentries hurts less.</summary>
		private void ApplyDecoy(Vector2 from, ref Player.HurtModifiers modifiers)
		{
			float decoy = Value(WeaponType.Minions, NodeEffect.DecoyDR);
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
			return V(t, ProficiencyData.BucketMask(item), NodeEffect.ManaCostHeld) + (castTimer > 0 ? Value(t, NodeEffect.CastStack) * castStacks : 0f);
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
			ApplyHitBonuses(ProficiencyData.Classify(item), ProficiencyData.BucketMask(item), target, ref modifiers);

		public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (proj.TryGetGlobalProjectile(out ProficiencyGlobalProjectile g))
			{
				hitFromSentry = g.IsSentry;
				ApplyHitBonuses(g.Type, g.Mask, target, ref modifiers);
				hitFromSentry = false;
			}
		}

		public override void ModifyWeaponCrit(Item item, ref float crit)
		{
			if (ProficiencyData.Classify(item) is WeaponType t)
			{
				crit += V(t, ProficiencyData.BucketMask(item), NodeEffect.Crit);
				if (dodgeTimer > 0)
					crit += Value(t, NodeEffect.DodgeCrit);
				if (critChainTimer > 0)
					crit += Value(t, NodeEffect.CritChain);
				if (Still)
					crit += Value(t, NodeEffect.StillCrit);
				if (Airborne)
					crit += Value(t, NodeEffect.AirborneCrit);
			}
		}

		public override void ModifyWeaponKnockback(Item item, ref StatModifier knockback)
		{
			if (ProficiencyData.Classify(item) is WeaponType t)
				knockback += V(t, ProficiencyData.BucketMask(item), NodeEffect.Knockback);
		}

		public override void UpdateLifeRegen()
		{
			float hpPerSecond = ValueAll(NodeEffect.LifeRegen);
			int heldCount = HeldTypes();
			for (int i = 0; i < heldCount; i++)
				hpPerSecond += V(heldBuf[i].Type, heldBuf[i].Mask, NodeEffect.LifeRegenHeld);
			if (Player.HeldItem.fishingPole > 0)
				hpPerSecond += V(WeaponType.Fishing, 1, NodeEffect.LifeRegenRod);
			hpPerSecond += Value(WeaponType.Minions, NodeEffect.PerMinionRegen) * Math.Clamp(Player.numMinions, 0, 5);
			Player.lifeRegen += (int)(hpPerSecond * 2f);
		}

		public override void ModifyItemScale(Item item, ref float scale)
		{
			if (ProficiencyData.Classify(item) is WeaponType t)
				scale *= 1f + V(t, ProficiencyData.BucketMask(item), NodeEffect.ItemScale);
		}

		public override float UseSpeedMultiplier(Item item)
		{
			if (ProficiencyData.Classify(item) is not WeaponType t)
				return 1f;
			float speed = 1f + V(t, ProficiencyData.BucketMask(item), NodeEffect.UseSpeed)
				+ (fireTimer > 0 ? Math.Min(Value(t, NodeEffect.FireRateStack) * fireStacks, 0.07f) : 0f); // Hair Trigger caps at +7%
			if (killTimer > 60) // the 3s after a kill
				speed += Value(t, NodeEffect.KillRushSpeed);
			if (streakTimer > 0 && streakType == t)
				speed += (Value(t, NodeEffect.HitStreakSpeed) + Value(t, NodeEffect.FlowStack)) * streakStacks;
			if (Player.velocity.Length() > 4f)
				speed += Value(t, NodeEffect.MovingSpeed);
			return speed;
		}

		public override void ModifyShootStats(Item item, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
		{
			if (ProficiencyData.Classify(item) is WeaponType t)
			{
				velocity *= 1f + V(t, ProficiencyData.BucketMask(item), NodeEffect.Velocity);
				if (Value(t, NodeEffect.FireRateStack) > 0f)
				{
					fireStacks = fireTimer > 0 ? Math.Min(fireStacks + 1, 5) : 1;
					fireTimer = Math.Max(item.useAnimation, item.useTime) + 20;
				}
				shootTimer = 60;
			}
		}

		public override bool CanConsumeAmmo(Item weapon, Item ammo)
		{
			if (ProficiencyData.Classify(weapon) is WeaponType t)
				return Main.rand.NextFloat() >= V(t, ProficiencyData.BucketMask(weapon), NodeEffect.AmmoSave);
			return true;
		}

		/// <summary>The "while holding" effects of one web.</summary>
		private void ApplyHeld(WeaponType held, int mask)
		{
			Player.GetModPlayer<global::RPGLeveling.Common.Players.DamageReductionCap>().ProgressionDR += V(held, mask, NodeEffect.HeldDR);
			Player.statDefense += (int)V(held, mask, NodeEffect.HeldDefense);
			Player.moveSpeed += V(held, mask, NodeEffect.MoveSpeedHeld);
			Player.statLifeMax2 += (int)Value(held, NodeEffect.MaxLifeHeld);
			Player.thorns += Value(held, NodeEffect.ThornsHeld);
			Player.jumpSpeedBoost += Value(held, NodeEffect.JumpHeld);
			Player.runAcceleration *= 1f + Value(held, NodeEffect.AccelHeld);
			if (Still)
				Player.GetModPlayer<global::RPGLeveling.Common.Players.DamageReductionCap>().ProgressionDR += Value(held, NodeEffect.BastionDR);
			float unbreakable = Value(held, NodeEffect.Unbreakable);
			if (unbreakable > 0f)
			{
				Player.noKnockback = true;
				Player.statDefense += (int)unbreakable;
			}
			Player.aggro -= (int)Value(held, NodeEffect.LowAggroHeld);
			if (held == WeaponType.Mining)
			{
				Player.pickSpeed -= SubValue(held, mask, NodeEffect.MiningSpeed);
				if (Player.ZoneDirtLayerHeight || Player.ZoneRockLayerHeight || Player.ZoneUnderworldHeight)
					Player.moveSpeed += SubValue(held, mask, NodeEffect.UndergroundMoveSpeed);
			}
		}

		private readonly (WeaponType Type, int Mask)[] heldBuf = new (WeaponType, int)[3];
		private int minionMask, sentryMask, sentryCount;
		private bool nearSentry;

		/// <summary>One pass over this player's minions and sentries: how many sentries, whether one is near, and the weapon buckets out.</summary>
		private void ScanSummons()
		{
			minionMask = sentryMask = sentryCount = 0;
			nearSentry = false;
			for (int i = 0; i < Main.maxProjectiles; i++)
			{
				Projectile p = Main.projectile[i];
				if (!p.active || p.owner != Player.whoAmI || !(p.minion || p.sentry))
					continue;
				int m = p.TryGetGlobalProjectile(out ProficiencyGlobalProjectile g) ? g.Mask : 0;
				if (p.sentry)
				{
					sentryCount++;
					sentryMask |= m;
					if (Vector2.DistanceSquared(p.Center, Player.Center) <= 240f * 240f)
						nearSentry = true;
				}
				else
					minionMask |= m;
			}
		}

		/// <summary>
		/// The webs whose "while holding" effects count now: the held weapon's, plus Minions while a minion is out and
		/// Sentries while a sentry is out (Damar, 19 Dec). Filled into heldBuf; returns how many.
		/// </summary>
		private int HeldTypes()
		{
			int n = 0;
			WeaponType? held = ProficiencyData.Classify(Player.HeldItem);
			if (held is WeaponType h)
			{
				int m = HeldMask | (h == WeaponType.Minions ? minionMask | sentryMask : 0);
				heldBuf[n++] = (h, m);
			}
			// Summons web (Damar, 20 Dec): counts once while any minion or sentry is out.
			if (held != WeaponType.Minions && (Player.numMinions > 0 || sentryCount > 0))
				heldBuf[n++] = (WeaponType.Minions, minionMask | sentryMask);
			return n;
		}

		public override void PostUpdateEquips()
		{
			ScanSummons();
			bool summoning = HoldingSummonWeapon();
			// Damar (19 Dec): the minion and sentry webs' "while holding" effects also work while that kind of summon is out.
			int heldCount = HeldTypes();
			for (int i = 0; i < heldCount; i++)
				ApplyHeld(heldBuf[i].Type, heldBuf[i].Mask);

			Player.statDefense += (int)ValueAll(NodeEffect.Defense);
			Player.GetModPlayer<global::RPGLeveling.Common.Players.DamageReductionCap>().ProgressionDR += ValueAll(NodeEffect.DamageReduction);
			Player.statLifeMax2 += (int)ValueAll(NodeEffect.MaxLife);
			Player.moveSpeed += ValueAll(NodeEffect.MoveSpeed);
			if (Player.statLifeMax2 > 0 && Player.statLife < Player.statLifeMax2 * 0.35f)
				Player.GetModPlayer<global::RPGLeveling.Common.Players.DamageReductionCap>().ProgressionDR += ValueAll(NodeEffect.LowHpDR);
			if (hurtTimer > 0)
				Player.statDefense += (int)ValueAll(NodeEffect.HurtDefense);
			if (killTimer > 60)
				Player.moveSpeed += Value(killType, NodeEffect.KillRushSpeed);
			if (killTimer > 120) // the 2s after a kill
				Player.GetModPlayer<global::RPGLeveling.Common.Players.DamageReductionCap>().ProgressionDR += Value(killType, NodeEffect.KillDR);
			if (whipHitTimer > 60)
				Player.moveSpeed += Value(WeaponType.Whips, NodeEffect.WhipHaste);
			if (whipHitTimer > 0)
				Player.GetModPlayer<global::RPGLeveling.Common.Players.DamageReductionCap>().ProgressionDR += Value(WeaponType.Whips, NodeEffect.WhipWard);
			if (shootTimer > 0)
				Player.moveSpeed += Value(WeaponType.Guns, NodeEffect.ShootMoveSpeed);
			if (Still)
				Player.manaRegenBonus += (int)Value(WeaponType.Magic, NodeEffect.StillManaRegen);

			// Minions and sentries never die in Terraria, so "while you have minions/sentries out" would be free and
			// permanent, even for a melee player who summons one just for the defense. These defensive bonuses only
			// count while a summon weapon or whip is held, so they stay part of playing a summoner.
			if (summoning && Player.numMinions > 0)
				Player.GetModPlayer<global::RPGLeveling.Common.Players.DamageReductionCap>().ProgressionDR += Value(WeaponType.Whips, NodeEffect.MinionsOutDR);
			// Damar (19 Dec): minion and sentry web bonuses count while the summons are out, staff held or not.
			Player.GetModPlayer<global::RPGLeveling.Common.Players.DamageReductionCap>().ProgressionDR += Value(WeaponType.Minions, NodeEffect.PerMinionDR) * Math.Clamp(Player.slotsMinions, 0f, 5f);
			Player.moveSpeed += Value(WeaponType.Minions, NodeEffect.PerMinionMove) * Math.Clamp(Player.numMinions, 0, 5);
			if (Player.statManaMax2 > 0 && Player.statMana > Player.statManaMax2 / 2)
				Player.GetModPlayer<global::RPGLeveling.Common.Players.DamageReductionCap>().ProgressionDR += Value(WeaponType.Magic, NodeEffect.HighManaDR);
			float distanceDR = Value(WeaponType.Bows, NodeEffect.NoNearbyDR);
			if (distanceDR > 0f && !EnemyWithin(10f * 16f))
				Player.GetModPlayer<global::RPGLeveling.Common.Players.DamageReductionCap>().ProgressionDR += distanceDR;

			Player.manaRegenBonus += (int)ValueAll(NodeEffect.ManaRegen);
			Player.statManaMax2 += (int)ValueAll(NodeEffect.MaxMana);
			Player.whipRangeMultiplier += ValueAll(NodeEffect.WhipRange) + (Player.HeldItem.CountsAsClass(DamageClass.SummonMeleeSpeed)
				? SubValue(WeaponType.Whips, HeldMask, NodeEffect.WhipRange) : 0f);
			Player.GetKnockback(DamageClass.Summon) += ValueAll(NodeEffect.SummonKnockback);
			Player.GetDamage(DamageClass.Summon) += ValueAll(NodeEffect.SummonDamage);
			Player.maxMinions += (int)ValueAll(NodeEffect.MinionSlots);
			Player.maxTurrets += (int)ValueAll(NodeEffect.SentrySlots);

			int counted = Math.Min(sentryCount, 3);
			Player.statDefense += (int)(ValueAll(NodeEffect.DefensePerSentry) * counted);
			Player.GetModPlayer<global::RPGLeveling.Common.Players.DamageReductionCap>().ProgressionDR += ValueAll(NodeEffect.DRPerSentry) * counted;
			if (sentryCount > 0)
				Player.moveSpeed += Value(WeaponType.Minions, NodeEffect.SentryMoveSpeed);
			if (nearSentry)
				Player.GetModPlayer<global::RPGLeveling.Common.Players.DamageReductionCap>().ProgressionDR += Value(WeaponType.Minions, NodeEffect.NearSentryDR);

			// Mining web
			Player.pickSpeed -= Value(WeaponType.Mining, NodeEffect.MiningSpeed) + Value(WeaponType.Mining, NodeEffect.SpelunkerSight);
			Player.breathMax += (int)Value(WeaponType.Mining, NodeEffect.BreathMax);
			int reach = (int)Value(WeaponType.Mining, NodeEffect.TileReach);
			Player.tileRangeX += reach;
			Player.tileRangeY += reach;
			bool underground = Player.ZoneDirtLayerHeight || Player.ZoneRockLayerHeight || Player.ZoneUnderworldHeight;
			if (underground)
			{
				Player.moveSpeed += Value(WeaponType.Mining, NodeEffect.UndergroundMoveSpeed);
				Player.statDefense += (int)(Value(WeaponType.Mining, NodeEffect.UndergroundDefense) + Value(WeaponType.Mining, NodeEffect.DangerSense));
				Player.GetModPlayer<global::RPGLeveling.Common.Players.DamageReductionCap>().ProgressionDR += Value(WeaponType.Mining, NodeEffect.UndergroundDR);
				if (Value(WeaponType.Mining, NodeEffect.SpelunkerSight) > 0f)
					Player.findTreasure = true;
				if (Value(WeaponType.Mining, NodeEffect.DangerSense) > 0f)
					Player.dangerSense = true;
				if (Value(WeaponType.Mining, NodeEffect.NightVisionUnder) > 0f)
					Player.nightVision = true;
			}

			// Fishing web
			if (Value(WeaponType.Fishing, NodeEffect.SonarSight) > 0f)
				Player.sonarPotion = true;
			if (Value(WeaponType.Fishing, NodeEffect.FishingLineSafe) > 0f)
				Player.accFishingLine = true;
			if (Value(WeaponType.Fishing, NodeEffect.LavaFishing) > 0f)
				Player.accLavaFishing = true;
			if (Value(WeaponType.Fishing, NodeEffect.FishFinder) > 0f)
				Player.accFishFinder = true;
			if (Player.HeldItem.fishingPole > 0)
			{
				Player.statDefense += (int)Value(WeaponType.Fishing, NodeEffect.RodDefense);
				Player.moveSpeed += Value(WeaponType.Fishing, NodeEffect.RodMoveSpeed);
			}
		}

		// ---------- Fishing web ----------

		public override void GetFishingLevel(Item fishingRod, Item bait, ref float fishingLevel)
		{
			fishingLevel += V(WeaponType.Fishing, 1, NodeEffect.FishingPower) + Value(WeaponType.Fishing, NodeEffect.SonarSight)
				+ Value(WeaponType.Fishing, NodeEffect.FishingLineSafe) + Value(WeaponType.Fishing, NodeEffect.LavaFishing) + Value(WeaponType.Fishing, NodeEffect.FishFinder);
		}

		public override bool? CanConsumeBait(Item bait)
		{
			float save = V(WeaponType.Fishing, 1, NodeEffect.BaitSave);
			if (save > 0f && Main.rand.NextFloat() < save)
				return false;
			return null;
		}

		public override void ModifyFishingAttempt(ref Terraria.DataStructures.FishingAttempt attempt)
		{
			float up = V(WeaponType.Fishing, 1, NodeEffect.RarityUp);
			if (up > 0f && Main.rand.NextFloat() < up)
			{
				if (!attempt.uncommon) attempt.uncommon = true;
				else if (!attempt.rare) attempt.rare = true;
				else if (!attempt.veryrare) attempt.veryrare = true;
				else attempt.legendary = true;
			}
			float crate = V(WeaponType.Fishing, 1, NodeEffect.CrateChance);
			if (crate > 0f && !attempt.crate && Main.rand.NextFloat() < crate)
				attempt.crate = true;
		}

		public override void ModifyCaughtFish(Item fish)
		{
			bool questFish = Main.anglerQuestItemNetIDs != null && Main.anglerQuestItemNetIDs.Contains(fish.type);
			float twin = V(WeaponType.Fishing, 1, NodeEffect.DoubleCatch);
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

		/// <summary>Save layout version. 3 = radial webs (19 Dec 2026); older saves get every web reset for free.</summary>
		private const int LayoutVersion = 5; // 4: junction nodes where links crossed (19 Dec); 5: Summons web (20 Dec)
		private bool hitFromSentry;
		private bool freeRespec;
		private const int ResetVersion = 1; // 1: all proficiency reset for the slower weapon curve (22 Dec)
		private bool progressReset;

		// Damar (20 Dec): other players' copies get your web levels and ranks, so their bonuses (and the stat
		// sub nodes) show right in Scan snapshots and in anything the server works out for you.
		public void SendSync(int toWho, int fromWho)
		{
			ModPacket packet = Mod.GetPacket();
			packet.Write((byte)RPGLeveling.MessageType.SyncProficiency);
			packet.Write((byte)Player.whoAmI);
			for (int t = 0; t < ProficiencyData.TypeCount; t++)
			{
				packet.Write(Level[t]);
				packet.Write((short)Ranks[t].Length);
				foreach (int r in Ranks[t])
					packet.Write((byte)r);
			}
			packet.Send(toWho, fromWho);
		}

		public void ReceiveSync(System.IO.BinaryReader reader)
		{
			for (int t = 0; t < ProficiencyData.TypeCount; t++)
			{
				Level[t] = reader.ReadInt32();
				int n = reader.ReadInt16();
				for (int i = 0; i < n; i++)
				{
					int r = reader.ReadByte();
					if (i < Ranks[t].Length)
						Ranks[t][i] = r;
				}
			}
			InvalidateValues();
		}

		public override void SyncPlayer(int toWho, int fromWho, bool newPlayer) => SendSync(toWho, fromWho);

		public override void CopyClientState(ModPlayer targetCopy)
		{
			var clone = (ProficiencyPlayer)targetCopy;
			clone.Level = (int[])Level.Clone();
			clone.Ranks = Ranks.Select(r => (int[])r.Clone()).ToArray();
		}

		public override void SendClientChanges(ModPlayer clientPlayer)
		{
			var clone = (ProficiencyPlayer)clientPlayer;
			for (int t = 0; t < ProficiencyData.TypeCount; t++)
				if (clone.Level[t] != Level[t] || !clone.Ranks[t].SequenceEqual(Ranks[t]))
				{
					SendSync(-1, -1);
					return;
				}
		}

		public override void SaveData(TagCompound tag)
		{
			tag["profXp"] = XP.ToList();
			tag["profLevel"] = Level;
			tag["profLayoutV"] = LayoutVersion;
			tag["profResetV"] = ResetVersion;
			for (int t = 0; t < ProficiencyData.TypeCount; t++)
				if (t != (int)WeaponType.Added)
					tag["profRanks" + t] = Ranks[t];

			// An add-on's web is saved under the add-on's name, so it's still there after playing without it.
			int a = (int)WeaponType.Added;
			if (NPCs.ModSupport.AddedWebKey is string key)
				addedWebs[key] = new TagCompound { ["key"] = key, ["level"] = Level[a], ["xp"] = XP[a], ["ranks"] = Ranks[a] };
			if (addedWebs.Count > 0)
				tag["profAddedWebs"] = addedWebs.Values.ToList();
		}

		private readonly System.Collections.Generic.Dictionary<string, TagCompound> addedWebs = new();

		public override void LoadData(TagCompound tag)
		{
			var xp = tag.GetList<long>("profXp");
			for (int i = 0; i < Math.Min(xp.Count, XP.Length); i++)
				XP[i] = xp[i];
			int[] lv = tag.GetIntArray("profLevel");
			Array.Copy(lv, Level, Math.Min(lv.Length, Level.Length));
			Ranks = NewRanks();
			InvalidateValues();
			if (tag.GetInt("profResetV") < ResetVersion)
			{
				// Damar (22 Dec): with the slower weapon curve, every web (weapons, Mining, Fishing) starts again at 0.
				progressReset = Level.Any(l => l > 0) || XP.Any(x => x > 0);
				Array.Clear(Level);
				Array.Clear(XP);
				return;
			}
			if (tag.GetInt("profLayoutV") < 5)
			{
				// Minions and Sentries merged into Summons: keep whichever of the two was further along.
				int mi = (int)WeaponType.Minions, se = (int)WeaponType.Added; // Sentries, in those saves
				if (Level[se] > Level[mi] || (Level[se] == Level[mi] && XP[se] > XP[mi]))
				{
					Level[mi] = Level[se];
					XP[mi] = XP[se];
				}
				Level[se] = 0;
				XP[se] = 0;
			}
			LoadAddedWeb(tag);
			if (tag.GetInt("profLayoutV") != LayoutVersion)
			{
				// The webs changed shape: every point comes back to spend again (Damar: free respec).
				freeRespec = tag.ContainsKey("profRanks") && tag.GetIntArray("profRanks").Any(r => r > 0);
				return;
			}
			for (int t = 0; t < ProficiencyData.TypeCount; t++)
			{
				if (t == (int)WeaponType.Added)
					continue;
				int[] saved = tag.GetIntArray("profRanks" + t);
				if (saved.Length == Ranks[t].Length)
					Array.Copy(saved, Ranks[t], saved.Length);
			}
		}

		private void LoadAddedWeb(TagCompound tag)
		{
			int a = (int)WeaponType.Added;
			Level[a] = 0;
			XP[a] = 0;
			addedWebs.Clear();
			foreach (TagCompound web in tag.GetList<TagCompound>("profAddedWebs"))
				addedWebs[web.GetString("key")] = web;
			if (NPCs.ModSupport.AddedWebKey is not string key || !addedWebs.TryGetValue(key, out TagCompound mine))
				return;
			Level[a] = mine.GetInt("level");
			XP[a] = mine.GetLong("xp");
			int[] ranks = mine.GetIntArray("ranks");
			if (ranks.Length == Ranks[a].Length)
				Array.Copy(ranks, Ranks[a], ranks.Length);
		}

		public override void OnEnterWorld()
		{
			if (progressReset && Player.whoAmI == Main.myPlayer)
				Main.NewText("Proficiency has been reset: every weapon web, Mining and Fishing start again at level 0, on a slower curve.", new Color(180, 255, 140));
			progressReset = false;
			if (freeRespec && Player.whoAmI == Main.myPlayer)
				Main.NewText("Weapon proficiency webs have a new shape: your points are back to spend again, free of charge (menu key, Proficiency tab).", new Color(180, 255, 140));
			freeRespec = false;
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
			if (whipHitTimer > 0) whipHitTimer--;
			if (healCooldown > 0) healCooldown--;
			if (critHealCooldown > 0) critHealCooldown--;
			if (critChainTimer > 0) critChainTimer--;
			if (streakTimer > 0) streakTimer--;
			if (killTimer > 0) killTimer--;
			if (frenzyTimer > 0) frenzyTimer--;
			if (shootTimer > 0) shootTimer--;
			// Overheat: ticks of nonstop firing with a gun (reset as soon as you stop).
			fireHeld = Player.itemAnimation > 0 && ProficiencyData.Classify(Player.HeldItem) == WeaponType.Guns ? fireHeld + 1 : 0;

			// Keep things valid if the ranks-per-node setting is lowered. (Plain loops: this runs every tick for every player.)
			int maxRanks = MaxRanks;
			for (int t = 0; t < ProficiencyData.TypeCount; t++)
			{
				WeaponType wt = (WeaponType)t;
				Level[t] = Math.Min(Level[t], MaxLevelFor(wt));
				int[] ranks = Ranks[t];
				var layout = ProficiencyData.LayoutOf(wt);
				int sum = 0, capstones = 0;
				bool invalid = ranks.Length != layout.Length;
				for (int i = 0; !invalid && i < ranks.Length; i++)
				{
					sum += ranks[i];
					if (ranks[i] > (layout[i].Kind == 3 ? 1 : maxRanks))
						invalid = true;
					if (layout[i].Kind == 2 && ranks[i] > 0)
						capstones++;
				}
				if (invalid || sum > Points(wt) || capstones > 1)
				{
					if (ranks.Length != layout.Length)
						Ranks[t] = new int[layout.Length];
					ResetTree(wt);
				}
			}
		}
	}

	/// <summary>Remembers which weapon type fired a projectile, so its hits train and use the right tree.</summary>
	public class ProficiencyGlobalProjectile : GlobalProjectile
	{
		public WeaponType? Type;
		/// <summary>A sentry (or shot from one): trains the Summons web, and only sentry keystones apply to it.</summary>
		public bool IsSentry;

		/// <summary>Weapon buckets of the item that fired this (for sub node bonuses).</summary>
		public int Mask;

		/// <summary>The minion or sentry staff that summoned this (or its parent), for that staff's gems. Null otherwise.</summary>
		public Item SourceItem;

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
			if (Type == WeaponType.Minions)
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
			if (Type == WeaponType.Minions || Hits == 0)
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
				Mask = ProficiencyData.BucketMask(use.Item);
				if (Type == WeaponType.Minions)
					SourceItem = use.Item;
				Player owner = use.Player ?? (projectile.owner >= 0 && projectile.owner < Main.maxPlayers ? Main.player[projectile.owner] : null);
				UseTicks = owner != null && owner.itemTimeMax > 0 ? owner.itemTimeMax : use.Item.useTime;
				if (ProjectileID.Sets.IsAWhip[projectile.type] || UseTicks <= 0)
					UseTicks = owner != null && owner.itemAnimationMax > 0 ? owner.itemAnimationMax : use.Item.useAnimation;
			}
			else if (source is Terraria.DataStructures.EntitySource_Parent { Entity: Projectile parent } && parent.TryGetGlobalProjectile(out ProficiencyGlobalProjectile pg))
			{
				Type = pg.Type;
				IsSentry = pg.IsSentry;
				Mask = pg.Mask;
				SourceItem = pg.SourceItem;
				UseTicks = pg.UseTicks;
			}

			if (projectile.sentry)
			{
				Type = WeaponType.Minions; // the Summons web
				IsSentry = true;
				if (source is Terraria.DataStructures.EntitySource_ItemUse && projectile.owner >= 0 && projectile.owner < Main.maxPlayers)
					Main.player[projectile.owner].GetModPlayer<ProficiencyPlayer>().OnSentryPlaced();
			}
			else if (projectile.minion && !IsSentry)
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
			float save = player.GetModPlayer<ProficiencyPlayer>().V(WeaponType.Throwing, ProficiencyData.BucketMask(item), NodeEffect.ConsumeSave);
			return Main.rand.NextFloat() >= save;
		}
	}
}
