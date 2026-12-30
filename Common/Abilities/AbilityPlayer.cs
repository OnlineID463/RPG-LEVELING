using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using RPGLeveling.Common.Configs;
using RPGLeveling.Common.Players;
using RPGLeveling.Common.Systems;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.UI;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>
	/// The Abilities tab: passive abilities each player unlocks through their own play (counters, stats, bosses and
	/// events they took part in) and equips in up to 5 slots, paid for with AP that grows with level.
	/// </summary>
	public class AbilityPlayer : ModPlayer
	{
		public const int MaxSlots = 9;

		public readonly Dictionary<string, long> Counters = new();
		public readonly HashSet<AbilityId> Unlocked = new();
		/// <summary>Unlocks from an add-on that isn't on now, kept for when it's back.</summary>
		private readonly List<string> missingUnlocks = new();
		public readonly List<AbilityId> Equipped = new();

		private uint lastCombatTick;
		private int gutsCooldown, reboundCooldown, lifelineCooldown, reboundTimer, tranceTimer, bloodrushCooldown, underwaterTicks;
		private readonly Queue<uint> recentKills = new();
		private readonly HashSet<int> activeDebuffs = new();
		private readonly HashSet<int> debuffsNow = new(); // scratch set reused every tick
		private int lastHeldType, lastHeldStack, lastChest = -1, lastAnglerQuest = -1;
		private static readonly HashSet<Point> openedGoldChests = new();
		/// <summary>Buffs a potion or food just gave, and the time they should last. Quick Buff can add several at once.</summary>
		private readonly Dictionary<int, int> pendingBuffs = new();

		/// <summary>Index of the enemy Scan shows, and when it was last fought.</summary>
		public int ScanTarget = -1;

		/// <summary>
		/// Another player on Scan (local player only): one you hit in PvP (ScanPlayerEnemy) or a party member whose
		/// portrait you clicked. Shown in the main Scan spot instead of an enemy NPC.
		/// </summary>
		public int ScanPlayer = -1;
		public bool ScanPlayerEnemy;
		public uint ScanPlayerTick;
		public uint ScanTick;
		/// <summary>The boss last fought, kept apart so its own Scan bar doesn't take the regular Scan's place.</summary>
		public int ScanBoss = -1;
		public uint ScanBossTick;

		private void ScanNPC(int index)
		{
			if (Systems.LevelingUISystem.HasBossBar(Main.npc[index]))
			{
				ScanBoss = index;
				ScanBossTick = Main.GameUpdateCount;
				return;
			}
			ScanTarget = index;
			ScanTick = Main.GameUpdateCount;
		}

		public LevelPlayer LP => Player.GetModPlayer<LevelPlayer>();
		public long Count(string key) => Counters.TryGetValue(key, out long v) ? v : 0;
		public void Add(string key, long amount = 1) => Counters[key] = Count(key) + amount;
		public bool Has(AbilityId id) => Equipped.Contains(id);
		public static bool Has(Player p, AbilityId id) => p.active && p.GetModPlayer<AbilityPlayer>().Has(id);

		// ---------- Slots and AP ----------

		/// <summary>AP grows with level, Kingdom Hearts style: 1 plus 1 every 5 levels (17 at level 80).</summary>
		/// <summary>
		/// AP from levels: the base, rising evenly to the level cap of AP at the "full at" level (1 to 17 by level 70,
		/// one more about every 4.4 levels). Aptitude (Ascension) adds 0.5 AP per point on top, past that cap; only
		/// whole AP can be spent, so an odd half waits for the next point.
		/// </summary>
		public int LevelAP
		{
			get
			{
				var c = LevelingConfig.Instance;
				int cap = Math.Max(c.AbilityBaseAP, c.AbilityMaxAPFromLevels);
				return Math.Min(cap, c.AbilityBaseAP + LP.EffectiveLevel * (cap - c.AbilityBaseAP) / Math.Max(1, c.AbilityFullAPLevel));
			}
		}

		public float AptitudeAP => LP.Res(ResonanceType.Aptitude) * 0.5f;

		public int MaxAP => Math.Max(0, LevelAP + (int)AptitudeAP);

		/// <summary>Max AP for display, with the banked half shown (e.g. 17.5).</summary>
		public string MaxAPText => (LevelAP + AptitudeAP).ToString("0.#");
		public int UsedAP => Equipped.Sum(a => AbilityData.Get(a).Cost);

		/// <summary>
		/// Damar (20 Dec, Phase 3): up to 9 slots, opened by level and boss progression. Each slot counts on its own, so
		/// beating Plantera before reaching level 30 still opens the Plantera slot.
		/// </summary>
		public int Slots
		{
			get
			{
				bool Beat(int type) => Count(AbilityData.BossKey(type)) > 0;
				int level = LP.EffectiveLevel;
				int mechs = (Beat(NPCID.TheDestroyer) ? 1 : 0) + (Beat(NPCID.Spazmatism) || Beat(NPCID.Retinazer) ? 1 : 0) + (Beat(NPCID.SkeletronPrime) ? 1 : 0);
				return (level >= 5 ? 1 : 0) + (Beat(NPCID.KingSlime) ? 1 : 0) + (level >= Progression.LevelCap(3) ? 1 : 0)
					+ (mechs >= 1 ? 1 : 0) + (mechs >= 3 ? 1 : 0) + (Beat(NPCID.Plantera) ? 1 : 0) + (Beat(NPCID.Golem) ? 1 : 0)
					+ (level >= 80 ? 1 : 0) + (Beat(NPCID.MoonLordCore) ? 1 : 0);
			}
		}

		public static string SlotUnlockText(int slot) => slot switch
		{
			0 => "Opens at level 5",
			1 => "Opens after you beat King Slime",
			2 => $"Opens at level {Progression.LevelCap(3)}",
			3 => "Opens after you beat a mechanical boss",
			4 => "Opens after you beat all three mechanical bosses",
			5 => "Opens after you beat Plantera",
			6 => "Opens after you beat Golem",
			7 => "Opens at level 80",
			_ => "Opens after you beat the Moon Lord",
		};

		/// <summary>Abilities can be swapped any time except while a boss is alive (Damar's rule).</summary>
		public bool InCombat
		{
			get
			{
				// Checked by every ability card while the menu is open, so look through the NPCs once per tick.
				if (bossCheckTick != Main.GameUpdateCount || !bossChecked)
				{
					bossChecked = true;
					bossCheckTick = Main.GameUpdateCount;
					bossAlive = false;
					for (int i = 0; i < Main.maxNPCs; i++)
						if (Main.npc[i].active && NPCs.BossUtil.IsBoss(Main.npc[i]))
						{
							bossAlive = true;
							break;
						}
				}
				return bossAlive;
			}
		}

		private static uint bossCheckTick;
		private static bool bossChecked, bossAlive;

		/// <summary>Why the ability can't be equipped right now, or null if it can.</summary>
		/// <summary>Hardmode-only abilities are hidden before Hardmode unless already unlocked.</summary>
		public bool Visible(AbilityDef def) => (!def.MultiplayerOnly || Main.netMode != NetmodeID.SinglePlayer)
			&& (!def.Hardmode || Main.hardMode || Unlocked.Contains(def.Id));

		public string CantEquip(AbilityId id)
		{
			if (!Unlocked.Contains(id)) return "Not unlocked yet";
			if (Has(id)) return "Already equipped";
			if (AbilityData.Get(id).MultiplayerOnly && Main.netMode == NetmodeID.SinglePlayer) return "Multiplayer only";
			if (InCombat) return "Can't change abilities during a boss fight";
			if (Equipped.Count >= Slots) return "No free slot";
			if (UsedAP + AbilityData.Get(id).Cost > MaxAP) return "Not enough AP";
			return null;
		}

		public bool Equip(AbilityId id)
		{
			if (CantEquip(id) != null)
				return false;
			Equipped.Add(id);
			if (id == AbilityId.QuestBoard)
				ShowQuestFish();
			RememberLoadout();
			Sync();
			return true;
		}

		public bool Unequip(AbilityId id)
		{
			if (!Has(id) || InCombat)
				return false;
			Equipped.Remove(id);
			RememberLoadout();
			Sync();
			return true;
		}

		// ---------- Loadouts (Damar, 18 Dec) ----------
		// Four presets per character, blank at first. The active one always matches what is equipped, so equipping
		// or removing an ability edits it. Switching follows the normal rules: only unlocked abilities, within AP and
		// slots, and not while a boss is alive. Anything that doesn't fit is left out, with a note in chat.

		public const int LoadoutCount = 4;
		public List<AbilityId>[] Loadouts = NewLoadouts();
		public int ActiveLoadout;

		/// <summary>Character level that opens this loadout (0-based index; loadout 1 is always open).</summary>
		public static int LoadoutLevel(int index) => index switch
		{
			1 => LevelingConfig.Instance.Loadout2Level,
			2 => LevelingConfig.Instance.Loadout3Level,
			3 => LevelingConfig.Instance.Loadout4Level,
			_ => 1,
		};

		public bool LoadoutOpen(int index) => Player.GetModPlayer<LevelPlayer>().Level >= LoadoutLevel(index);

		private static List<AbilityId>[] NewLoadouts() => Enumerable.Range(0, LoadoutCount).Select(_ => new List<AbilityId>()).ToArray();

		private void RememberLoadout() => Loadouts[ActiveLoadout] = new List<AbilityId>(Equipped);

		public bool SwitchLoadout(int index)
		{
			if (index < 0 || index >= LoadoutCount || index == ActiveLoadout)
				return false;
			if (!LoadoutOpen(index))
			{
				if (Player.whoAmI == Main.myPlayer)
					Main.NewText($"Ability loadout {index + 1} opens at level {LoadoutLevel(index)}.", 255, 200, 120);
				return false;
			}
			if (InCombat)
			{
				if (Player.whoAmI == Main.myPlayer)
					Main.NewText("Can't change abilities during a boss fight.", Color.OrangeRed);
				return false;
			}
			var wanted = new List<AbilityId>(Loadouts[index]);
			Equipped.Clear();
			ActiveLoadout = index;
			var skipped = new List<string>();
			foreach (AbilityId id in wanted)
			{
				string why = CantEquip(id);
				if (why == null)
				{
					Equipped.Add(id);
					if (id == AbilityId.QuestBoard)
						ShowQuestFish();
				}
				else
					skipped.Add($"{AbilityData.Get(id).Name} ({why.ToLowerInvariant()})");
			}
			RememberLoadout();
			Sync();
			if (Player.whoAmI == Main.myPlayer)
			{
				Main.NewText(Equipped.Count == 0 ? $"Ability loadout {index + 1} (empty)." : $"Ability loadout {index + 1}: {string.Join(", ", Equipped.Select(a => AbilityData.Get(a).Name))}.", 255, 214, 64);
				if (skipped.Count > 0)
					Main.NewText("Left out: " + string.Join(", ", skipped) + ".", 255, 200, 120);
				SoundEngine.PlaySound(SoundID.MenuTick);
			}
			return true;
		}

		public override void ProcessTriggers(Terraria.GameInput.TriggersSet triggersSet)
		{
			if (LevelingUISystem.CycleLoadoutKey?.JustPressed == true)
			{
				// Next open loadout; with only loadout 1 open there's nothing to switch to.
				for (int step = 1; step < LoadoutCount; step++)
				{
					int next = (ActiveLoadout + step) % LoadoutCount;
					if (LoadoutOpen(next))
					{
						SwitchLoadout(next);
						break;
					}
				}
			}
		}

		// ---------- Saving and syncing ----------

		public override void SaveData(TagCompound tag)
		{
			tag["abilityCounterKeys"] = Counters.Keys.ToList();
			tag["abilityCounterValues"] = Counters.Values.ToList();
			tag["abilitiesUnlocked"] = Unlocked.Select(AbilityData.SaveName).Concat(missingUnlocks).ToList();
			tag["abilitiesEquipped"] = Equipped.Select(AbilityData.SaveName).ToList();
			tag["abilityLoadout"] = ActiveLoadout;
			for (int i = 0; i < LoadoutCount; i++)
				tag["abilityLoadout" + i] = Loadouts[i].Select(AbilityData.SaveName).ToList();
		}

		public override void LoadData(TagCompound tag)
		{
			Counters.Clear(); Unlocked.Clear(); Equipped.Clear(); missingUnlocks.Clear();
			var keys = tag.GetList<string>("abilityCounterKeys");
			var values = tag.GetList<long>("abilityCounterValues");
			for (int i = 0; i < Math.Min(keys.Count, values.Count); i++)
				Counters[keys[i]] = values[i];
			foreach (string s in tag.GetList<string>("abilitiesUnlocked"))
				if (AbilityData.TryFind(s, out AbilityId a)) Unlocked.Add(a);
				else if (s.Contains('/')) missingUnlocks.Add(s);
			foreach (string s in tag.GetList<string>("abilitiesEquipped"))
				if (AbilityData.TryFind(s, out AbilityId a) && !Equipped.Contains(a)) Equipped.Add(a);
			Loadouts = NewLoadouts();
			ActiveLoadout = Math.Clamp(tag.GetInt("abilityLoadout"), 0, LoadoutCount - 1);
			for (int i = 0; i < LoadoutCount; i++)
				foreach (string s in tag.GetList<string>("abilityLoadout" + i))
					if (AbilityData.TryFind(s, out AbilityId a) && !Loadouts[i].Contains(a)) Loadouts[i].Add(a);
			// Older saves have no loadouts: what's equipped becomes loadout 1.
			RememberLoadout();
		}

		/// <summary>Other machines only need the equipped list (the server uses it for Plunder and Bounty Hunter).</summary>
		public void Sync(int toWho = -1, int fromWho = -1)
		{
			if (Main.netMode == NetmodeID.SinglePlayer)
				return;
			ModPacket p = Mod.GetPacket();
			p.Write((byte)RPGLeveling.MessageType.SyncAbilities);
			p.Write((byte)Player.whoAmI);
			p.Write((byte)Equipped.Count);
			foreach (AbilityId a in Equipped)
				p.Write((byte)a);
			p.Send(toWho, fromWho);
		}

		public void ReceiveSync(BinaryReader r)
		{
			Equipped.Clear();
			int n = r.ReadByte();
			for (int i = 0; i < n; i++)
				Equipped.Add((AbilityId)r.ReadByte());
		}

		public override void SyncPlayer(int toWho, int fromWho, bool newPlayer) => Sync(toWho, fromWho);

		// ---------- Credit from the server: kills and events the player took part in ----------

		public enum CreditKind : byte { Kill, Event }

		/// <summary>Server side: tells a player they took part in a kill or an event.</summary>
		public static void SendCredit(int player, CreditKind kind, int a, int b, int c)
		{
			if (Main.netMode == NetmodeID.Server)
			{
				ModPacket p = ModContent.GetInstance<RPGLeveling>().GetPacket();
				p.Write((byte)RPGLeveling.MessageType.AbilityCredit);
				p.Write((byte)kind);
				p.Write(a); p.Write(b); p.Write(c);
				p.Send(player);
			}
			else if (player == Main.myPlayer)
				Main.LocalPlayer.GetModPlayer<AbilityPlayer>().ReceiveCredit(kind, a, b, c);
		}

		/// <summary>Kill: a = NPC type, b = its level, c = flags (1 boss, 2 elite, 4 ended an EoW/BoC fight). Event: a = event, b = completion %, c = Old One's Army tier.</summary>
		public void ReceiveCredit(CreditKind kind, int a, int b, int c)
		{
			if (kind == CreditKind.Kill)
			{
				bool boss = (c & 1) != 0, elite = (c & 2) != 0;
				Add("kills");
				Player.GetModPlayer<Players.BannerPlayer>().CountKill(a);
				Player.GetModPlayer<Quests.QuestPlayer>().OnKillCredit(a, c);
				if (!Main.dayTime) Add("nightKills");
				if (Player.ZoneUnderworldHeight) Add("hellKills");
				if (Player.velocity.Y != 0f && !Player.mount.Active) Add("airKills");
				if (PlaystyleAbilitiesPlayer.Riding(Player)) Add("mountKills");
				if (PlaystyleAbilitiesPlayer.EmptyArmorSlots(Player) > 0) Add("bareKills");
				if (elite) Add("elites");
				if ((c & 4) != 0) Add("evilBossDefeats");
				if (a == NPCID.Shark) Add("sharks");
				if (a == NPCID.Mothron) Add("mothrons");
				if (a == NPCID.BoneLee) Add("boneLees");
				if (Player.statLife < Player.statLifeMax2 / 2) Add("lowLifeKills");
				if (Player.GetModPlayer<TradeoffAbilitiesPlayer>().AlliesNear() > 0) Add("allyKills");
				if (a >= 0 && a < NPCID.Sets.BelongsToInvasionGoblinArmy.Length && NPCID.Sets.BelongsToInvasionGoblinArmy[a]) Add("goblins");
				if (boss || (c & 4) != 0)
					Player.GetModPlayer<GuardAbilitiesPlayer>().BossDown(a);
				if (boss || a == NPCID.PirateShip)
				{
					Add(AbilityData.BossKey(a));
					if (boss)
					{
						Player.GetModPlayer<Secrets.SecretPlayer>().OnBossCredit(a, b);
						NPCs.ModSupport.TellBossBeaten(Player, a);
					}
					if (Player.statLife < Player.statLifeMax2 * 0.2f) Add("lowLifeBossKills");
					if (boss && Player.GetModPlayer<TradeoffAbilitiesPlayer>().AlliesNear() > 0) Add("allyBossKills");
					if (boss && b - LP.EffectiveLevel >= 5) Add("underBossKills");
				}
			}
			else
			{
				var e = (GameEvent)a;
				Add(AbilityData.EventKey(e));
				if (e == GameEvent.PumpkinMoon && b >= 100) Add("pumpkin15");
				if (e == GameEvent.FrostMoon && b >= 100) Add("frost15");
				if (e == GameEvent.OldOnesArmy && c >= 3) Add("ooa3");
			}
		}

		// ---------- Tracking the local player's own activity ----------

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			lastCombatTick = Main.GameUpdateCount;
			ScanNPC(target.realLife >= 0 ? target.realLife : target.whoAmI);
			ScanPlayer = -1;

			if (Has(AbilityId.Frostbite) && Main.rand.NextFloat() < 0.06f)
				target.AddBuff(BuffID.Frostburn, 180);

			if (target.life > 0 || target.immortal || target.friendly || target.lifeMax <= 5)
				return;
			// Our own killing blow.
			if (hit.Crit) Add("critKills");
			if (Has(AbilityId.Bloodrush) && bloodrushCooldown <= 0)
			{
				Player.Heal(Math.Max(1, (int)(Player.statLifeMax2 * 0.008f)));
				bloodrushCooldown = 60;
			}
			recentKills.Enqueue(Main.GameUpdateCount);
			while (recentKills.Count > 0 && Main.GameUpdateCount - recentKills.Peek() > 600)
				recentKills.Dequeue();
			if (Has(AbilityId.BattleTrance) && recentKills.Count >= 10)
			{
				tranceTimer = 360;
				recentKills.Clear();
			}
		}

		public override void OnHurt(Player.HurtInfo info)
		{
			// PvP: the local player hit this player, so it shows on the local player's Scan as an enemy. (The attacker's
			// game applies PvP hits, so this runs there for the victim.)
			if (info.PvP && info.DamageSource.SourcePlayerIndex == Main.myPlayer && Player.whoAmI != Main.myPlayer)
			{
				var me = Main.LocalPlayer.GetModPlayer<AbilityPlayer>();
				me.ScanPlayer = Player.whoAmI;
				me.ScanPlayerEnemy = true;
				me.ScanPlayerTick = Main.GameUpdateCount;
				me.ScanTarget = -1;
			}
			if (Player.whoAmI != Main.myPlayer && Main.netMode != NetmodeID.Server)
				return; // the rest tracks the local player's own activity
			lastCombatTick = Main.GameUpdateCount;
			if (info.DamageSource.SourceNPCIndex >= 0)
			{
				ScanNPC(info.DamageSource.SourceNPCIndex);
				ScanPlayer = -1;
			}
			if (info.DamageSource.SourceOtherIndex == 0)
				Add("falls");
			int lifeAfter = Player.statLife - info.Damage;
			if (lifeAfter < Player.statLifeMax2 / 4)
			{
				Add("lowHits");
				if (Has(AbilityId.Rebound) && reboundCooldown <= 0)
				{
					reboundTimer = 240;
					reboundCooldown = 90 * 60;
				}
			}
		}

		/// <summary>Add-ons' abilities change a hit first, while it's still whole: this class runs before Stagger and Soul Link.</summary>
		public override void ModifyHurt(ref Player.HurtModifiers modifiers)
		{
			if (Player.whoAmI == Main.myPlayer && !modifiers.PvP)
				modifiers.ModifyHurtInfo += (ref Player.HurtInfo info) => 
					info.Damage = Player.GetModPlayer<GuardAbilitiesPlayer>().Ward(NPCs.ModSupport.ChangeHit(Player, info.Damage));
		}

		public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genDust, ref PlayerDeathReason damageSource)
		{
			if (pvp || !Has(AbilityId.Guts) || gutsCooldown > 0)
				return true;
			Player.statLife = 1;
			gutsCooldown = 5 * 60 * 60;
			CombatText.NewText(Player.getRect(), new Color(255, 200, 80), "Guts!", true);
			SoundEngine.PlaySound(SoundID.Item4, Player.Center);
			GutsInvincibility();
			Player.GetModPlayer<Secrets.SecretPlayer>().OnGuts();
			gutsInvincPending = true; // applied again after the hit, in case the game sets its own shorter window
			return false;
		}

		private bool gutsInvincPending;

		/// <summary>Guts: the Cross Necklace's long invincibility (80 ticks), or double that (160) if you already
		/// wear a Cross Necklace or anything else that gives long invincibility.</summary>
		private void GutsInvincibility()
		{
			int ticks = Player.longInvince ? 160 : 80;
			Player.immune = true;
			Player.immuneNoBlink = false;
			Player.immuneTime = Math.Max(Player.immuneTime, ticks);
			for (int i = 0; i < Player.hurtCooldowns.Length; i++)
				Player.hurtCooldowns[i] = Math.Max(Player.hurtCooldowns[i], ticks);
		}

		public override void PostHurt(Player.HurtInfo info)
		{
			if (!gutsInvincPending)
				return;
			gutsInvincPending = false;
			GutsInvincibility();
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			if (Has(AbilityId.CoupDeGrace) && target.life < target.lifeMax * 0.15f)
				modifiers.SourceDamage *= 1.08f;
			if (Has(AbilityId.OpeningStrike) && target.life >= target.lifeMax)
				modifiers.SourceDamage *= 1.12f;
			if (Has(AbilityId.GiantSlayer) && target.TryGetGlobalNPC(out NPCs.LevelGlobalNPC g) && g.Level - LP.EffectiveLevel >= 5)
				modifiers.SourceDamage *= 1.06f;
		}

		public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (Has(AbilityId.EterniaWard) && proj.sentry)
				modifiers.SourceDamage *= 1.05f;
		}

		public override void PostUpdateBuffs()
		{
			// Count each new debuff once, and wear debuffs down faster with Antidote.
			var now = debuffsNow;
			now.Clear();
			for (int i = 0; i < Player.MaxBuffs; i++)
			{
				int type = Player.buffType[i];
				if (type <= 0 || Player.buffTime[i] <= 0 || !Main.debuff[type] || type is BuffID.PotionSickness or BuffID.ManaSickness or BuffID.Werewolf or BuffID.Merfolk)
					continue;
				now.Add(type);
				if (!activeDebuffs.Contains(type))
					Add("debuffs");
				if (Has(AbilityId.Antidote) && Main.GameUpdateCount % 4 == 0 && Player.buffTime[i] > 1)
					Player.buffTime[i]--;
			}
			activeDebuffs.Clear();
			activeDebuffs.UnionWith(now);
			now.Clear();

			// Thrifty Brewer, Brewmaster and Hearty Meals: stretch the buffs the potions or food just gave.
			// Set, not added, so drinking the same potion again can't pile up time.
			foreach (var (type, time) in pendingBuffs)
			{
				int idx = Player.FindBuffIndex(type);
				if (idx >= 0)
					Player.buffTime[idx] = Math.Max(Player.buffTime[idx], time);
			}
			pendingBuffs.Clear();
		}

		/// <summary>Called by AbilityGlobalItem when the local player eats or drinks something.</summary>
		public void Consumed(Item item)
		{
			bool food = item.buffType is BuffID.WellFed or BuffID.WellFed2 or BuffID.WellFed3;
			if (item.healLife > 0 && item.potion)
			{
				Add("healPotions");
				if (Has(AbilityId.FieldMedic))
					TradeoffAbilitiesPlayer.SendPotionShare(Player, item.healLife);
			}
			else if (food)
				Add("foods");
			else if (item.buffType > 0 && item.buffTime > 0)
				Add("buffPotions");

			if (item.buffType > 0 && item.buffTime > 0)
			{
				float extra = food ? (Has(AbilityId.HeartyMeals) ? 0.3f : 0f) : (Has(AbilityId.ThriftyBrewer) && !Main.debuff[item.buffType] ? 0.15f : 0f);
				if (Has(AbilityId.Brewmaster) && BrewmasterPlayer.IsBuffPotion(item))
					extra += BrewmasterPlayer.Longer;
				if (extra > 0f)
					pendingBuffs[item.buffType] = (int)(item.buffTime * (1f + extra));
				Player.GetModPlayer<BrewmasterPlayer>().Drank(item);
			}
		}

		public override void PostUpdateEquips()
		{
			if (Has(AbilityId.LastStand) && Player.statLife < Player.statLifeMax2 * 0.2f)
				Player.GetDamage(DamageClass.Generic) += 0.06f;
			if (Has(AbilityId.AerialAce) && Player.velocity.Y != 0f)
				Player.GetDamage(DamageClass.Generic) += 0.05f;
			if (tranceTimer > 0)
				Player.GetAttackSpeed(DamageClass.Generic) += 0.06f;
			if (Has(AbilityId.ThickSkin))
				Player.statDefense += 3;
			if (Has(AbilityId.Steadfast) && Player.velocity.X == 0f)
				Player.noKnockback = true;
			if (Has(AbilityId.IronStomach))
				Player.potionDelayTime = Math.Max(60, Player.potionDelayTime - 300);
			if (Has(AbilityId.LavaWader))
				Player.lavaMax += 120;
			if (Has(AbilityId.DeepBreath))
				Player.breathMax += 60;
			if (Has(AbilityId.Riptide) && Player.wet && !Player.lavaWet && !Player.honeyWet)
			{
				Player.moveSpeed += 0.2f;
				Player.GetDamage(DamageClass.Generic) += 0.04f;
			}
			if (Has(AbilityId.AirStep))
			{
				// Damar: with wings on, Air Step gives 20% more flight time instead of the extra jump.
				if (Player.wingsLogic > 0 && Player.wingTimeMax > 0)
					Player.wingTimeMax = (int)(Player.wingTimeMax * 1.2f);
				else
					Player.GetJumpState(ExtraJump.CloudInABottle).Enable();
			}
			if (Has(AbilityId.SafeLanding))
				Player.extraFall += 10;
			if (Has(AbilityId.Excavator))
				Player.pickSpeed -= 0.1f;
			if (Has(AbilityId.LavaLine))
				Player.accLavaFishing = true;
			if (Has(AbilityId.Builder))
				Player.blockRange += 2;
			if (Has(AbilityId.LongArms))
				Player.blockRange += 2;
			if (Has(AbilityId.SwiftBuilder))
				Player.tileSpeed += 0.25f;
			if (Has(AbilityId.Plasterer))
				Player.wallSpeed += 0.5f;
			if (Has(AbilityId.HarvestMoon) && !Main.dayTime)
				Player.GetDamage(DamageClass.Generic) += 0.05f;
			if (Has(AbilityId.HeavyBlows))
			{
				Player.GetKnockback(DamageClass.Melee) += 0.15f;
				Player.GetDamage(DamageClass.MeleeNoSpeed) += 0.03f;
			}
			if (Has(AbilityId.Momentum) && Math.Abs(Player.velocity.X) > 1f)
				Player.GetAttackSpeed(DamageClass.Melee) += 0.05f;
			if (Has(AbilityId.SteadyAim) && Player.velocity.X == 0f && Player.velocity.Y == 0f)
				Player.GetDamage(DamageClass.Ranged) += 0.04f;
			if (Has(AbilityId.QuickHands))
				Player.GetAttackSpeed(DamageClass.Throwing) += 0.06f;
			if (Has(AbilityId.ArcaneFocus) && Player.statMana > Player.statManaMax2 / 2)
				Player.GetDamage(DamageClass.Magic) += 0.04f;
			if (Has(AbilityId.Meditation) && Player.itemAnimation == 0)
				Player.manaRegenBonus += 20;
			if (Has(AbilityId.PackLeader))
				Player.GetDamage(DamageClass.Summon) += 0.04f;
			if (Has(AbilityId.DrillSergeant))
				Player.whipRangeMultiplier += 0.1f;
			// Guardian Aura: any player (this one included) within 30 tiles of someone who has it equipped.
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player other = Main.player[i];
				if (other.active && !other.dead && Has(other, AbilityId.GuardianAura) && other.DistanceSQ(Player.Center) <= 480f * 480f
					&& (other.whoAmI == Player.whoAmI || other.team == 0 || other.team == Player.team))
				{
					Player.statDefense += 2;
					break;
				}
			}
			if (Has(AbilityId.Sunspot) && Main.dayTime)
				Player.GetCritChance(DamageClass.Generic) += 3f;
		}

		public override void PostUpdateRunSpeeds()
		{
			if (Has(AbilityId.Sprinter))
				Player.runAcceleration *= 1.5f;
		}

		public override void UpdateLifeRegen()
		{
			if (reboundTimer > 0)
				Player.lifeRegen += 8;
		}

		public override void ModifyLuck(ref float luck)
		{
			if (Has(AbilityId.LuckyFind))
				luck += 0.05f;
		}

		public override void GetFishingLevel(Item fishingRod, Item bait, ref float fishingLevel)
		{
			if (Has(AbilityId.PatientAngler))
				fishingLevel += 6f;
		}

		public override void ModifyFishingAttempt(ref FishingAttempt attempt)
		{
			if (Has(AbilityId.CrateHunter) && !attempt.crate && Main.rand.NextFloat() < 0.05f)
				attempt.crate = true;
		}

		public override void ModifyCaughtFish(Item fish)
		{
			Add("fish");
			if (fish.type is ItemID.Obsidifish or ItemID.FlarefinKoi or ItemID.LavaCrate or ItemID.LavaCrateHard or ItemID.DemonConch
				or ItemID.BottomlessLavaBucket or ItemID.LavaAbsorbantSponge)
				Add("lavaCatches");
			bool questFish = Main.anglerQuestItemNetIDs != null && Main.anglerQuestItemNetIDs.Contains(fish.type);
			if (Has(AbilityId.MasterAngler) && !questFish && fish.maxStack > 1 && Main.rand.NextFloat() < 0.08f)
				fish.stack *= 2;
		}

		public override void AnglerQuestReward(float rareMultiplier, List<Item> rewardItems) => Add("anglerQuests");

		public override void PostBuyItem(NPC vendor, Item[] shopInventory, Item item) => Add("coinsSpent", (long)item.GetStoreValue() * Math.Max(1, item.stack));

		public override void PostItemCheck()
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			// A block placed: the held stack of a placeable item went down by one.
			Item held = Player.HeldItem;
			if (held.type == lastHeldType && held.createTile > -1 && held.stack == lastHeldStack - 1 && Player.itemAnimation > 0)
				Add("placed");
			else if (held.type == lastHeldType && held.createWall > 0 && held.stack == lastHeldStack - 1 && Player.itemAnimation > 0)
				Add("walls");
			lastHeldType = held.type;
			lastHeldStack = held.stack;
		}

		/// <summary>Lifeline: drink the best healing potion now, ignoring (and not adding) Potion Sickness.</summary>
		private void Lifeline()
		{
			Item potion = Player.QuickHeal_GetItemToUse();
			if (potion == null || potion.healLife <= 0)
				return;
			Player.Heal(Player.GetHealLife(potion, true));
			if (potion.buffType > 0 && potion.buffType != BuffID.PotionSickness)
				Player.AddBuff(potion.buffType, potion.buffTime);
			SoundEngine.PlaySound(potion.UseSound ?? SoundID.Item3, Player.Center);
			CombatText.NewText(Player.getRect(), new Color(255, 120, 140), "Lifeline!");
			if (--potion.stack <= 0)
				potion.TurnToAir();
			lifelineCooldown = 30 * 60;
		}

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			if (gutsCooldown > 0) gutsCooldown--;
			if (reboundCooldown > 0) reboundCooldown--;
			if (lifelineCooldown > 0) lifelineCooldown--;
			else if (Has(AbilityId.Lifeline) && !Player.dead && Player.statLife <= Player.statLifeMax2 * 15 / 100) // Lifeline at 15% (Damar)
				Lifeline();
			if (reboundTimer > 0) reboundTimer--;
			if (tranceTimer > 0) tranceTimer--;
			if (bloodrushCooldown > 0) bloodrushCooldown--;

			if (Player.breath < Player.breathMax && Player.wet && !Player.lavaWet && ++underwaterTicks >= 60)
			{
				underwaterTicks = 0;
				Add("underwaterSeconds");
			}

			// Gold Chests opened for the first time.
			if (Player.chest != lastChest && Player.chest >= 0 && Main.chest[Player.chest] is Chest c)
			{
				Tile t = Main.tile[c.x, c.y];
				int style = t.TileFrameX / 36;
				if (t.TileType == TileID.Containers && (style == 1 || style == 2) && openedGoldChests.Add(new Point(c.x, c.y)))
					Add("goldChests");
			}
			lastChest = Player.chest;

			if (Has(AbilityId.QuestBoard) && Main.anglerQuest != lastAnglerQuest)
				ShowQuestFish();

			if (Has(AbilityId.NightOwl) && !Main.dayTime)
				Lighting.AddLight(Player.Center, 0.45f, 0.4f, 0.32f);

			if (Has(AbilityId.OreSense) && Main.GameUpdateCount % 20 == 0)
				SparkleOre(Has(AbilityId.DeepDelver) ? 16 : 8);

			if (ScanTarget >= 0 && (!Main.npc[ScanTarget].active || Main.GameUpdateCount - ScanTick > 600))
				ScanTarget = -1;
			if (ScanBoss >= 0 && (!Main.npc[ScanBoss].active || Main.GameUpdateCount - ScanBossTick > 600))
				ScanBoss = -1;
			// A PvP enemy drops off 10 s after your last hit; a clicked party member stays until they leave or die.
			if (ScanPlayer >= 0 && (!Main.player[ScanPlayer].active || Main.player[ScanPlayer].dead
				|| (ScanPlayerEnemy && Main.GameUpdateCount - ScanPlayerTick > 600)))
				ScanPlayer = -1;

			if (Main.GameUpdateCount % 60 == 0)
			{
				CheckUnlocks();
				TrimOverBudget();
			}
		}

		/// <summary>If the AP or slot rules changed (config edit, older save), take off abilities from the end until the build fits again.</summary>
		private void TrimOverBudget()
		{
			bool changed = false;
			while (Equipped.Count > 0 && (Equipped.Count > Slots || UsedAP > MaxAP))
			{
				AbilityId removed = Equipped[^1];
				Equipped.RemoveAt(Equipped.Count - 1);
				Main.NewText($"{AbilityData.Get(removed).Name} was unequipped: not enough AP or slots.", 255, 200, 120);
				changed = true;
			}
			if (changed)
				RememberLoadout();
			if (changed && Main.netMode == NetmodeID.MultiplayerClient)
				Sync();
		}

		private void SparkleOre(int radius)
		{
			Point c = Player.Center.ToTileCoordinates();
			for (int x = c.X - radius; x <= c.X + radius; x++)
				for (int y = c.Y - radius; y <= c.Y + radius; y++)
				{
					if (!WorldGen.InWorld(x, y, 1) || (x - c.X) * (x - c.X) + (y - c.Y) * (y - c.Y) > radius * radius)
						continue;
					Tile t = Main.tile[x, y];
					if (!t.HasTile || MiningXPTile.OreValue(t.TileType) <= 0f || !Main.rand.NextBool(3))
						continue;
					Dust d = Dust.NewDustPerfect(new Vector2(x * 16 + Main.rand.Next(16), y * 16 + Main.rand.Next(16)), DustID.GoldFlame, Vector2.Zero, 120, default, 0.7f);
					d.noGravity = true;
					d.noLight = false;
				}
		}

		private void ShowQuestFish()
		{
			lastAnglerQuest = Main.anglerQuest;
			if (Main.anglerQuestItemNetIDs == null || Main.anglerQuest < 0 || Main.anglerQuest >= Main.anglerQuestItemNetIDs.Length)
				return;
			int fish = Main.anglerQuestItemNetIDs[Main.anglerQuest];
			var tip = Lang.GetTooltip(fish);
			string where = "";
			for (int i = 0; i < tip.Lines; i++)
				if (tip.GetLine(i).Contains("Caught")) where = tip.GetLine(i);
			Main.NewText($"Quest Board: today's quest fish is [i:{fish}] {Lang.GetItemNameValue(fish)}. {where}", new Color(120, 200, 255));
		}

		public void CheckUnlocks()
		{
			foreach (AbilityDef def in AbilityData.All)
			{
				if (Unlocked.Contains(def.Id) || !def.Needs.All(n => n.Current(this) >= n.Target))
					continue;
				Unlocked.Add(def.Id);
				Main.NewText($"Ability unlocked: [i:{def.Icon}] {def.Name}. Equip it in the Abilities tab.", new Color(255, 220, 120));
				SoundEngine.PlaySound(SoundID.AchievementComplete);
				if (!Main.dedServ)
					InGameNotificationsTracker.AddNotification(new AbilityUnlockedPopup(def));
			}
		}

		public override void OnEnterWorld()
		{
			openedGoldChests.Clear();
			lastAnglerQuest = -1;
			CheckUnlocks();
		}
	}

	public class AbilityGlobalItem : GlobalItem
	{
		private static bool IsRecall(int type) => type is ItemID.MagicMirror or ItemID.IceMirror or ItemID.CellPhone or ItemID.RecallPotion
			or ItemID.Shellphone or ItemID.ShellphoneSpawn or ItemID.MagicConch or ItemID.DemonConch;

		public override void GrabRange(Item item, Player player, ref int grabRange)
		{
			if (AbilityPlayer.Has(player, AbilityId.MagnetHands))
				grabRange = (int)(grabRange * 1.3f);
		}

		public override float UseSpeedMultiplier(Item item, Player player) =>
			IsRecall(item.type) && AbilityPlayer.Has(player, AbilityId.Wayfinder) ? 1.3f : 1f;

		public override bool? UseItem(Item item, Player player)
		{
			if (IsRecall(item.type) && player.whoAmI == Main.myPlayer)
				player.GetModPlayer<AbilityPlayer>().Add("recalls");
			return null;
		}

		public override bool ConsumeItem(Item item, Player player)
		{
			// Thrifty Builder: sometimes a placed block or wall isn't used up.
			if ((item.createTile > -1 || item.createWall > 0) && AbilityPlayer.Has(player, AbilityId.ThriftyBuilder) && Main.rand.NextFloat() < 0.1f)
				return false;
			return true;
		}

		public override void OnConsumeItem(Item item, Player player)
		{
			if (player.whoAmI == Main.myPlayer)
				player.GetModPlayer<AbilityPlayer>().Consumed(item);
		}

		public override void RightClick(Item item, Player player)
		{
			if (ItemID.Sets.IsFishingCrate[item.type] && player.whoAmI == Main.myPlayer)
				player.GetModPlayer<AbilityPlayer>().Add("crates");
		}
	}

	public class AbilityGlobalTile : GlobalTile
	{
		private static bool IsGem(int type) => type is TileID.Amethyst or TileID.Topaz or TileID.Sapphire or TileID.Emerald or TileID.Ruby or TileID.Diamond;
		private static bool IsHardmodeOre(int type) => type is TileID.Cobalt or TileID.Palladium or TileID.Mythril or TileID.Orichalcum
			or TileID.Adamantite or TileID.Titanium or TileID.Chlorophyte or TileID.LunarOre;
		private static readonly int[] Herbs = { ItemID.Daybloom, ItemID.Moonglow, ItemID.Blinkroot, ItemID.Deathweed, ItemID.Waterleaf, ItemID.Fireblossom, ItemID.Shiverthorn };

		public override void KillTile(int i, int j, int type, ref bool fail, ref bool effectOnly, ref bool noItem)
		{
			if (fail || effectOnly || Main.netMode == NetmodeID.Server)
				return;
			Player p = Main.LocalPlayer;
			if (p.dead || Player.tileTargetX != i || Player.tileTargetY != j || p.itemAnimation <= 0)
				return;
			var ap = p.GetModPlayer<AbilityPlayer>();
			var source = p.GetSource_TileInteraction(i, j);

			if (type is TileID.MatureHerbs or TileID.BloomingHerbs)
			{
				ap.Add("herbs");
				int style = Main.tile[i, j].TileFrameX / 18;
				if (!noItem && ap.Has(AbilityId.Herbalist) && style >= 0 && style < Herbs.Length && Main.rand.NextFloat() < 0.2f)
					p.QuickSpawnItem(source, Herbs[style]);
				return;
			}

			if (p.HeldItem.pick <= 0)
				return;
			var prof = p.GetModPlayer<Proficiency.ProficiencyPlayer>();
			bool placedByPlayer = MiningXPTile.Placed.Contains((i, j));
			if (Main.tileSolid[type])
			{
				ap.Add("blocks");
				if (!placedByPlayer)
					prof.TrainGathering(Proficiency.WeaponType.Mining, 2);
				// Mining web capstone: stone can turn up a gem.
				float gemChance = prof.Value(Proficiency.WeaponType.Mining, Proficiency.NodeEffect.StoneGem);
				if (!noItem && !placedByPlayer && gemChance > 0f && TileID.Sets.Conversion.Stone[type] && Main.rand.NextFloat() < gemChance)
					p.QuickSpawnItem(source, Main.rand.Next(new[] { ItemID.Amethyst, ItemID.Topaz, ItemID.Sapphire, ItemID.Emerald, ItemID.Ruby, ItemID.Diamond }));
			}
			if (MiningXPTile.OreValue(type) <= 0f || placedByPlayer)
				return;
			ap.Add("ore");
			prof.TrainGathering(Proficiency.WeaponType.Mining, 8 + (long)(MiningXPTile.OreValue(type) * 4f));
			float twinOre = prof.V(Proficiency.WeaponType.Mining, prof.HeldMask, Proficiency.NodeEffect.DoubleOre);
			if (!noItem && twinOre > 0f && Main.rand.NextFloat() < twinOre)
			{
				int extra = TileLoader.GetItemDropFromTypeAndStyle(type);
				if (extra > 0)
					p.QuickSpawnItem(source, extra);
			}
			if (IsGem(type)) ap.Add("gems");
			if (IsHardmodeOre(type)) ap.Add("hmOre");

			if (noItem)
				return;
			float chance = IsGem(type) ? (ap.Has(AbilityId.GemFinder) ? 0.1f : 0f) : (ap.Has(AbilityId.Prospector) ? 0.06f : 0f);
			if (chance > 0f && Main.rand.NextFloat() < chance)
			{
				int drop = TileLoader.GetItemDropFromTypeAndStyle(type);
				if (drop > 0)
					p.QuickSpawnItem(source, drop);
			}
		}
	}

	public class AbilityGlobalNPC : GlobalNPC
	{
		public override bool PreKill(NPC npc)
		{
			// Plunder: more coins when the player who last hit it has the ability (runs where loot is dropped).
			int last = npc.lastInteraction;
			if (last >= 0 && last < Main.maxPlayers && AbilityPlayer.Has(Main.player[last], AbilityId.Plunder))
				npc.value *= 1.08f;
			return true;
		}

		public override void ModifyActiveShop(NPC npc, string shopName, Item[] items)
		{
			if (!AbilityPlayer.Has(Main.LocalPlayer, AbilityId.BargainHunter))
				return;
			foreach (Item item in items)
				if (item != null && !item.IsAir)
					item.shopCustomPrice = Math.Max(1, (int)((item.shopCustomPrice ?? item.value) * 0.95f));
		}
	}
}
