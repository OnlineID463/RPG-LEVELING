using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using RPGLeveling.Common.Abilities;
using RPGLeveling.Common.Bosses;
using RPGLeveling.Common.NPCs;
using RPGLeveling.Common.Players;
using RPGLeveling.Common.Quests;
using RPGLeveling.Common.UI;
using RPGLeveling.Content.Imbues;
using RPGLeveling.Content.Secrets;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent.Events;
using Terraria.GameContent.UI;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Secrets
{
	/// <summary>
	/// Watches the local player for Damar's easter eggs and remembers which ones they found. A trigger decides when, and
	/// calls Do(id), which plays the secret and marks it found; /rpg secret uses the same Do to test one directly.
	/// Only the player's own game checks triggers. What others may see goes through SecretNet.
	/// </summary>
	public class SecretPlayer : ModPlayer
	{
		public const int KnowsTooMuchAt = 25;
		private const int Sec = 60;
		private static readonly Color Gold = new(255, 214, 120), Grey = new(150, 150, 150), Soft = new(200, 220, 255);

		public readonly HashSet<SecretId> Found = new();
		/// <summary>Looks shown to everyone, see SecretAura.</summary>
		public SecretAura Auras;
		private SecretAura sentAuras;

		private AbilityPlayer AP => Player.GetModPlayer<AbilityPlayer>();
		private bool Has(AbilityId id) => AP.Has(id);
		private bool Mine => Player.whoAmI == Main.myPlayer && !Main.dedServ;
		private static uint Now => Main.GameUpdateCount;

		// ---------- Finding ----------

		/// <summary>Marks a secret found. Only the finder is told, so it isn't spoiled for the others.</summary>
		public void Find(SecretId id)
		{
			if (!Mine || !Found.Add(id))
				return;
			Main.NewText("You found a secret.", Gold);
			SoundEngine.PlaySound(SoundID.Item35);
			if (Found.Count >= KnowsTooMuchAt && id != SecretId.KnowsTooMuch)
				Do(SecretId.KnowsTooMuch);
		}

		public bool KnowsTooMuch => Found.Contains(SecretId.KnowsTooMuch);

		// ---------- Titles ----------

		/// <summary>The last title earned from a secret. It lasts until you leave the world.</summary>
		private string earnedTitle;
		private bool atOwnGrave;

		/// <summary>The title a secret gives, or null. Kept for good in <see cref="TitlePlayer"/>.</summary>
		public static string TitleOf(SecretId id, string playerName) => id switch
		{
			SecretId.NotToday => "Too Stubborn to Die",
			SecretId.SwanSong => "Final Note",
			SecretId.BagOfTricks => "Yo",
			SecretId.OldCode => "Player One",
			SecretId.StraightDown => "Straight Down",
			SecretId.Geologist => "Rock Star",
			SecretId.KnowsTooMuch => "Knows Too Much",
			SecretId.LateHero => "The Late " + playerName,
			_ => null,
		};

		private void EarnTitle(SecretId id)
		{
			earnedTitle = TitleOf(id, Player.name);
			Player.GetModPlayer<TitlePlayer>().Earn(earnedTitle);
		}

		/// <summary>A secret title that replaces the build title, or null.</summary>
		public string Title
		{
			get
			{
				if (atOwnGrave)
					return "The Late " + Player.name;
				if (earnedTitle != null)
					return earnedTitle;
				foreach (var (title, set) in SecretData.TitleSets)
					if (set.All(Has))
						return title;
				return null;
			}
		}

		// ---------- Days ----------

		private int day;
		private bool wasDay;
		private readonly Dictionary<SecretId, int> lastDay = new();

		/// <summary>True the first time it's asked for this secret on an in-game day.</summary>
		private bool OncePerDay(SecretId id)
		{
			if (lastDay.TryGetValue(id, out int d) && d == day)
				return false;
			lastDay[id] = day;
			return true;
		}

		private static bool NightBetween(double from, double to) => !Main.dayTime && Main.time >= from && Main.time < to;
		// Night time counts from 7:30 PM, 3,600 ticks an hour.
		private const double Midnight = 4.5 * 3600, FourAM = 8.5 * 3600, FourOhFour = FourAM + 4 * 60;

		// ---------- Playing a secret ----------

		private void Say(string text, Color c) => SecretNet.Show(SecretShow.PlayerSays, Player.whoAmI, text, value: SecretVisuals.Pack(c));
		private static void Chat(string text, Color c) => SecretNet.Show(SecretShow.Chat, text: text, value: SecretVisuals.Pack(c));

		/// <summary>Plays a secret at this player and marks it found.</summary>
		public void Do(SecretId id, NPC npc = null)
		{
			Vector2 at = Player.Center;
			switch (id)
			{
				case SecretId.Encore: SecretNet.Show(SecretShow.Encore, at: at); Say("Encore!", Gold); break;
				case SecretId.ToughCrowd: Crowd(false); break;
				case SecretId.OverkillSlime:
					SecretNet.Show(SecretShow.GelSplat, at: npc?.Center ?? at);
					Say(Main.rand.Next(new[] { "It was only a slime.", "That may have been excessive.", "There is slime in my shoes." }), Soft);
					break;
				case SecretId.NotToday: EarnTitle(id); Chat($"{Player.name} looked death in the eye and said: not today.", Gold); break;
				case SecretId.Owl: SpawnOnce<SecretOwl>(); break;
				case SecretId.SlowReflection: Spawn<SecretReflection>(Player.direction); break;
				case SecretId.LivingStatue: SpawnOnce<SecretBird>(); break;
				case SecretId.Jackpot: Jackpot(npc?.Hitbox ?? Player.Hitbox); break;
				case SecretId.HammerTime: SecretNet.Show(SecretShow.Shockwave, at: Player.Bottom); break;
				case SecretId.SunAndMoon: SecretNet.Show(SecretShow.EclipseRing, at: at); break;
				case SecretId.FineIllDoIt: Say("Fine. I'll do it myself.", new Color(255, 90, 60)); break;
				case SecretId.GroupHug: SecretNet.Show(SecretShow.Hearts, at: Player.Top); break;
				case SecretId.GemsTalk: Chat(Main.rand.Next(new[] { "\"We like this one.\"", "\"This one is warm.\"", "\"Don't tell them we can talk.\"" }), Grey); break;
				case SecretId.ReallyThat: Chat("...with a Copper Shortsword?!", new Color(175, 75, 255)); break;
				case SecretId.SwanSong: EarnTitle(id); SecretNet.Show(SecretShow.Notes, at: at, value: 10 * Sec); break;
				case SecretId.BagOfTricks: EarnTitle(id); break;
				case SecretId.OldCode:
					EarnTitle(id);
					for (int i = 0; i < 4; i++)
						SoundEngine.PlaySound(SoundID.Item26 with { Pitch = -0.4f + i * 0.35f, Volume = 0.6f, MaxInstances = 4 }, at);
					Say("+30 lives", Gold);
					break;
				case SecretId.LevelNotFound: levelGoneUntil = Now + 4 * Sec; break;
				case SecretId.YouLvYou: selfScanUntil = Now + 10 * Sec; break;
				case SecretId.HeadInTheStars: SecretNet.Show(SecretShow.ShootingStars, at: at, value: 6 * Sec); break;
				case SecretId.StraightDown: EarnTitle(id); Chat($"{Player.name} dug straight down. They told you never to do that.", Gold); break;
				case SecretId.RemembersYou: Chat($"{npc?.TypeName ?? "It"} remembers you, {Player.name}.", new Color(175, 75, 255)); break;
				case SecretId.LooksBack: Chat("It looks back.", new Color(230, 60, 60)); SoundEngine.PlaySound(SoundID.Zombie1 with { Pitch = -0.7f }, at); break;
				case SecretId.Starving: Chat($"Deerclops looks hungry. {Player.name} does not.", new Color(175, 75, 255)); break;
				case SecretId.NiceMask:
					if (npc != null)
					{
						maskedType = npc.type;
						SecretNet.Show(SecretShow.NpcEmote, npc.whoAmI, value: EmoteID.EmoteConfused);
					}
					break;
				case SecretId.SlimeChorus: SecretNet.Show(SecretShow.SlimeBounce, at: at); break;
				case SecretId.BirthdayGuest:
					SecretNet.Show(SecretShow.Confetti, at: at);
					TownSays(3, "This is all for you!", "We planned this for weeks.", "Surprise! It was you all along!");
					break;
				case SecretId.Geologist: EarnTitle(id); break;
				case SecretId.ThisBig: Say($"It was THIS big! ({fishTale:0.#} metres)", Soft); break;
				case SecretId.KnowsTooMuch: EarnTitle(id); break;
			}
			Find(id);
		}

		private void Spawn<T>(float ai0 = 0f) where T : ModProjectile =>
			Projectile.NewProjectile(Player.GetSource_Misc("RPGLeveling"), Player.Center, Vector2.Zero, ModContent.ProjectileType<T>(), 0, 0f, Player.whoAmI, ai0);

		private void SpawnOnce<T>() where T : ModProjectile
		{
			if (Player.ownedProjectileCounts[ModContent.ProjectileType<T>()] == 0)
				Spawn<T>();
		}

		/// <summary>Up to max townsfolk near you each say one of the lines, in bubbles everyone nearby can read.</summary>
		private void TownSays(int max, params string[] lines)
		{
			int said = 0;
			foreach (NPC n in Main.ActiveNPCs)
			{
				if (!n.townNPC || SecretNPC.CantTalk(n) || n.DistanceSQ(Player.Center) > 640f * 640f)
					continue;
				SecretNet.Show(SecretShow.NpcSays, n.whoAmI, lines[said % lines.Length], value: SecretVisuals.Pack(Soft));
				if (++said >= max)
					break;
			}
		}

		private void Crowd(bool noise)
		{
			if (noise)
			{
				TownSays(5, "Too loud!", "Some of us are trying to sleep!", "Do you know any other songs?", "My ears!", "Turn it down!");
				return;
			}
			SecretNet.Show(SecretShow.Confetti, at: Player.Center);
			TownSays(5, "Bravo!", "Encore!", "Play it again!", "Woo!", "I cried a little.");
			Player.QuickSpawnItem(Player.GetSource_Misc("RPGLeveling"), ItemID.SilverCoin, Main.rand.Next(3, 6));
		}

		private void Jackpot(Rectangle where)
		{
			int i = Item.NewItem(Player.GetSource_Misc("RPGLeveling"), where, ItemID.CopperCoin, 77, noBroadcast: true);
			if (Main.netMode == NetmodeID.MultiplayerClient && i < Main.maxItems)
				NetMessage.SendData(MessageID.SyncItem, -1, -1, null, i, 1f);
			SoundEngine.PlaySound(SoundID.CoinPickup, where.Center.ToVector2());
			Say("Jackpot!", Gold);
		}

		// ---------- Music ----------

		private readonly Dictionary<int, uint> played = new(); // instrument -> last tick played
		private readonly HashSet<int> songBuffs = new();
		private uint encoreReady;

		/// <summary>Bard: this player used an instrument (with Pitch Perfect on).</summary>
		public void OnInstrument(int instrument)
		{
			if (!Mine)
				return;
			played[instrument] = Now;
			if (Now >= encoreReady && played.Values.Count(t => Now - t <= 20 * Sec) >= 4)
			{
				encoreReady = Now + 5 * 60 * Sec;
				played.Clear();
				Do(SecretId.Encore);
			}
			int item = Bard.Instruments[instrument].Item;
			if (Player.GetModPlayer<TradeoffAbilitiesPlayer>().TownNPCsNear() >= TradeoffAbilitiesPlayer.PeoplePersonMax && OncePerDay(SecretId.ToughCrowd))
			{
				if (item == ItemID.TheAxe)
				{
					Crowd(true);
					Find(SecretId.ToughCrowd);
				}
				else
					Do(SecretId.ToughCrowd);
			}
			if (item == ItemID.DrumStick)
			{
				int slimes = 0;
				foreach (NPC n in Main.ActiveNPCs)
					if (NPCID.Sets.IsTownSlime[n.type] && n.DistanceSQ(Player.Center) < 640f * 640f)
						slimes++;
				if (slimes >= 4)
					Do(SecretId.SlimeChorus);
			}
		}

		/// <summary>Bard: a song gave this player a buff.</summary>
		public void HeardSong(int buff) => songBuffs.Add(buff);

		/// <summary>Encore: song buffs still running go back to their full 30 seconds.</summary>
		public void RefreshSongs()
		{
			foreach (int b in songBuffs)
			{
				int i = Player.FindBuffIndex(b);
				if (i >= 0)
					Player.buffTime[i] = Math.Max(Player.buffTime[i], 30 * Sec);
			}
		}

		// ---------- Fighting ----------

		/// <summary>Tick of the last double crit, set by Lucky Strike.</summary>
		public uint DoubleCritTick;
		private uint jackpotReady;
		private bool savedByGuts;
		private bool hurtThisFight, foughtBoss;
		private int maskedType;
		private readonly HashSet<int> bossesHere = new(), bossesNow = new();

		/// <summary>Guts just kept this player alive.</summary>
		public void OnGuts()
		{
			if (!Mine)
				return;
			savedByGuts = true;
			if (Main.netMode == NetmodeID.SinglePlayer || !Has(AbilityId.LastManStanding))
				return;
			// Damar: every other player in the world right now has to be down.
			int others = 0;
			foreach (Player o in Main.ActivePlayers)
			{
				if (o.whoAmI == Player.whoAmI)
					continue;
				if (!o.dead)
					return;
				others++;
			}
			if (others > 0)
				Do(SecretId.FineIllDoIt);
		}

		public override void OnHurt(Player.HurtInfo info) => hurtThisFight = true;

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (!Mine)
				return;
			if (Has(AbilityId.Scan) && (target.type == NPCID.Guide && Player.killGuide || target.type == NPCID.Clothier && Player.killClothier))
				Find(SecretId.VoodooScan);
			bool boss = target.boss || BossVariantSystem.IsEater(target.type);
			foughtBoss |= boss;
			// The Moon Lord's core doesn't die at 0 life: it starts its death scene (ai[0] = 2) instead.
			bool final = target.life <= 0 || target.type == NPCID.MoonLordCore && target.ai[0] == 2f;
			if (!final || target.friendly || target.immortal || target.lifeMax <= 5)
				return;
			int held = Player.HeldItem.type;
			if (boss && held == ItemID.CopperShortsword && LastOfItsFight(target))
				Do(SecretId.ReallyThat);
			if (target.type == NPCID.MoonLordCore && held is (ItemID.MagicalHarp or ItemID.SparkleGuitar or ItemID.TheAxe))
				Do(SecretId.SwanSong);
			if (target.aiStyle == NPCAIStyleID.Slime && !boss && hit.Damage >= target.lifeMax * 100L && Has(AbilityId.Overkill))
				Do(SecretId.OverkillSlime, target);
			if (DoubleCritTick == Now && Now >= jackpotReady && Has(AbilityId.LuckyFind) && Has(AbilityId.LuckyStrike) && Has(AbilityId.Plunder) && !target.SpawnedFromStatue)
			{
				jackpotReady = Now + 60 * Sec;
				Do(SecretId.Jackpot, target);
			}
		}

		/// <summary>Not while the other Twin or another piece of the Eater of Worlds still fights on.</summary>
		private static bool LastOfItsFight(NPC npc)
		{
			bool eater = BossVariantSystem.IsEater(npc.type);
			int twin = npc.type == NPCID.Retinazer ? NPCID.Spazmatism : npc.type == NPCID.Spazmatism ? NPCID.Retinazer : 0;
			if (!eater && twin == 0)
				return true;
			foreach (NPC n in Main.ActiveNPCs)
				if (n.whoAmI != npc.whoAmI && n.life > 0 && (eater ? BossVariantSystem.IsEater(n.type) : n.type == twin))
					return false;
			return true;
		}

		/// <summary>Kill credit, from AbilityPlayer: this player took part in killing it.</summary>
		public void OnBossCredit(int type, int level)
		{
			if (savedByGuts && Player.statLife <= Math.Max(1, Player.statLifeMax2 / 10))
				Do(SecretId.NotToday);
			if (level >= 30 && foughtBoss && !hurtThisFight)
				Find(SecretId.Untouched);
		}

		/// <summary>Scan: a boss about to lose to someone it never touched.</summary>
		public bool Embarrassed(NPC npc, float life, int lifeMax) => npc.boss && foughtBoss && !hurtThisFight && life < lifeMax * 0.1f && LevelGlobalNPC.LevelOf(npc) >= 30;

		public bool Masked(NPC npc) => maskedType == npc.type;

		private bool Wears(int item) => Player.armor[0].type == item || Player.armor[10].type == item;

		private void WatchBosses()
		{
			bossesNow.Clear();
			foreach (NPC n in Main.ActiveNPCs)
			{
				if (!BossVariantSystem.IsMainBoss(n) && n.type != NPCID.EaterofWorldsHead)
					continue;
				if (bossesNow.Add(n.type) && !bossesHere.Contains(n.type))
				{
					if (bossesHere.Count == 0)
						hurtThisFight = foughtBoss = false;
					BossArrived(n);
				}
			}
			bossesHere.Clear();
			bossesHere.UnionWith(bossesNow);
			if (bossesHere.Count == 0)
				maskedType = 0;
		}

		private void BossArrived(NPC n)
		{
			if (n.type == NPCID.WallofFlesh && Player.GetModPlayer<QuestPlayer>().Board.Any(a => a.Active && a.Def.Requesters.Contains(NPCID.Guide)))
				guideOwesWords = true;
			if (n.DistanceSQ(Player.Center) > 4000f * 4000f)
				return;
			if (SecretData.Masks.TryGetValue(n.type, out int mask) && Wears(mask))
				Do(SecretId.NiceMask, n);
			if (SecretData.Farmed.TryGetValue(n.type, out AbilityId earned) && Has(earned))
				Do(SecretId.RemembersYou, n);
			if (n.type == NPCID.Deerclops && Has(AbilityId.HeartyMeals) && (Player.HasBuff(BuffID.WellFed) || Player.HasBuff(BuffID.WellFed2) || Player.HasBuff(BuffID.WellFed3)))
				Do(SecretId.Starving);
		}

		// ---------- Fishing and mining ----------

		private int early, junk;
		private uint lastReel;
		private bool bottleNext;
		private float fishTale = 1f;
		private readonly HashSet<int> gemsToday = new();
		private bool rainbowGem;
		private int digX, digBlocks;
		private bool digging;

		/// <summary>The line came back with nothing on it.</summary>
		public void ReeledInEarly()
		{
			// Several bobbers on one line still count as one try.
			if (!Has(AbilityId.PatientAngler) || Now - lastReel < 30)
				return;
			lastReel = Now;
			if (++early < 5)
				return;
			early = 0;
			fishTale *= 1.6f;
			Do(SecretId.ThisBig);
		}

		public override void ModifyCaughtFish(Item fish)
		{
			if (!Mine)
				return;
			early = 0;
			if (bottleNext)
			{
				bottleNext = false;
				string note = SecretNPC.PickRumour(this, out SecretDef hint) ? hint.Clear : "The ink has run. Someone wrote a lot, once.";
				Main.NewText($"A note in a bottle comes up with your catch: \"{note}\"", Soft);
				Find(SecretId.MessageInABottle);
			}
			if (fish.type is ItemID.OldShoe or ItemID.FishingSeaweed or ItemID.TinCan or ItemID.JojaCola)
			{
				if (++junk >= 3 && Has(AbilityId.MasterAngler))
				{
					junk = 0;
					bottleNext = true;
				}
			}
			else
				junk = 0;
		}

		/// <summary>This player's pickaxe broke a tile.</summary>
		public void Mined(int type, int x, int y)
		{
			digBlocks++;
			if (type is not (TileID.Amethyst or TileID.Topaz or TileID.Sapphire or TileID.Emerald or TileID.Ruby or TileID.Diamond) || !Has(AbilityId.GemFinder))
				return;
			if (rainbowGem)
			{
				rainbowGem = false;
				SecretNet.Show(SecretShow.Rainbow, at: new Vector2(x * 16 + 8, y * 16 + 8));
				Do(SecretId.Geologist);
			}
			else if (gemsToday.Add(type) && gemsToday.Count == 6)
				rainbowGem = true;
		}

		private void WatchDigging()
		{
			int x = (int)(Player.Center.X / 16f), y = (int)(Player.Center.Y / 16f);
			if (!Has(AbilityId.Excavator) || !Has(AbilityId.Borer))
				digging = false;
			else if (y <= Main.worldSurface)
			{
				digging = true;
				digX = x;
				digBlocks = 0;
			}
			else if (digging && Math.Abs(x - digX) > 5)
				digging = false;
			else if (digging && Player.ZoneUnderworldHeight)
			{
				digging = false;
				if (digBlocks >= 300) // a real dig, not a fall down an old shaft
					Do(SecretId.StraightDown);
			}
		}

		// ---------- Places, time and standing about ----------

		private int stillTicks, graveTicks, idleTicks, seatedSince, reflectionCooldown, lastLevel, codeStep, fallFrom, chirpCooldown, whisperDay = -1;
		private uint levelGoneUntil, selfScanUntil, enteredAt;
		private bool wasInShimmer, starsTonight, statueShown;
		private Point lastMouse;
		private readonly bool[] arrows = new bool[4];
		private readonly List<Point> graves = new();
		private static readonly int[] Code = { 0, 0, 1, 1, 2, 3, 2, 3 }; // up up down down left right left right

		public bool LevelGone => Now < levelGoneUntil;
		public bool SelfScan => Now < selfScanUntil;

		/// <summary>1 April, for the first minute in a world: the XP bar fills from the wrong end.</summary>
		public bool BackwardsBar => Now - enteredAt < 60 * Sec && DateTime.Now is { Month: 4, Day: 1 };

		public override void OnEnterWorld()
		{
			earnedTitle = null;
			enteredAt = Now;
			lastLevel = Player.GetModPlayer<LevelPlayer>().Level;
			wasDay = Main.dayTime;
			Auras = sentAuras = SecretAura.None;
			// Tick counters restart with the game, not with the world, but another character may have left these set.
			encoreReady = jackpotReady = levelGoneUntil = selfScanUntil = 0;
			played.Clear();
			songBuffs.Clear();
			bossesHere.Clear();
			graves.Clear();
			savedByGuts = digging = atOwnGrave = false;
			lastDay.Clear();
			rumourDay.Clear();
			if (BackwardsBar)
				Find(SecretId.BackwardsDay);
		}

		public override void Kill(double damage, int hitDirection, bool pvp, PlayerDeathReason damageSource)
		{
			if (!Mine)
				return;
			savedByGuts = false;
			graves.Add(Player.Center.ToTileCoordinates());
			if (graves.Count > 10)
				graves.RemoveAt(0);
		}

		/// <summary>Vanilla resets fallStart when you land, so remember it on the way down.</summary>
		public override void PreUpdateMovement()
		{
			if (Mine && Player.velocity.Y * Player.gravDir > 0f)
				fallFrom = Player.fallStart;
		}

		public override void PostUpdate()
		{
			if (!Mine || Main.gameMenu)
				return;
			if (Main.dayTime != wasDay)
				DayTurned();
			wasDay = Main.dayTime;
			if (Player.dead)
			{
				SetAuras(SecretAura.None);
				return;
			}

			bool still = Player.velocity == Vector2.Zero && !Player.controlUseItem;
			stillTicks = still ? stillTicks + 1 : 0;
			if (savedByGuts && Player.statLife > Player.statLifeMax2 / 10)
				savedByGuts = false;
			if (reflectionCooldown > 0) reflectionCooldown--;
			if (chirpCooldown > 0) chirpCooldown--;

			WatchIdle();
			WatchLanding();
			WatchCode();
			WatchItemUse();
			if (Now % 10 == 0)
			{
				WatchBosses();
				WatchPlaces();
				WatchDigging();
			}
			if (Now % 60 == 0)
				WatchSlow();
			SetAuras(CurrentAuras());
		}

		private void DayTurned()
		{
			if (Main.dayTime)
			{
				day++;
				gemsToday.Clear();
				if (seatedSince > 0 && Now - (uint)seatedSince >= 25 * Sec && Seated)
					Find(SecretId.Enlightenment);
			}
			starsTonight = false;
			if (Has(AbilityId.Sunspot) && Has(AbilityId.HarvestMoon) && Outdoors)
				Do(SecretId.SunAndMoon);
		}

		private bool Outdoors
		{
			get
			{
				Point c = Player.Center.ToTileCoordinates();
				return Player.ZoneOverworldHeight && WorldGen.InWorld(c.X, c.Y) && Main.tile[c.X, c.Y].WallType == WallID.None;
			}
		}

		private bool Seated => Player.sitting.isSitting && Has(AbilityId.Meditation);

		private SecretAura CurrentAuras()
		{
			SecretAura a = SecretAura.None;
			if (stillTicks >= 60 * Sec && Main.dayTime && Has(AbilityId.IronWill) && Has(AbilityId.Steadfast) && Has(AbilityId.SteadyAim) && Outdoors)
			{
				a |= SecretAura.Statue;
				if (!statueShown)
				{
					statueShown = true;
					Do(SecretId.LivingStatue);
				}
			}
			else
				statueShown = false;

			bool running = Math.Abs(Player.velocity.X) > 3f;
			if (running && Has(AbilityId.Relentless) && Has(AbilityId.Sprinter) && Has(AbilityId.Momentum)
				&& Player.GetModPlayer<TradeoffAbilitiesPlayer>().RelentlessStacks >= TradeoffAbilitiesPlayer.RelentlessMax)
			{
				a |= SecretAura.Coffee;
				Find(SecretId.TooMuchCoffee);
			}
			if (NightBetween(FourAM, 32400) && Seated)
			{
				a |= SecretAura.Enlightened;
				if (seatedSince == 0)
					seatedSince = (int)Now;
			}
			else if (!Main.dayTime)
				seatedSince = 0;
			if (running && Math.Abs(Player.velocity.X) >= Math.Max(Player.maxRunSpeed, Player.accRunSpeed) * 0.9f && gemKinds >= 7)
			{
				a |= SecretAura.Rainbow;
				Find(SecretId.FullSpectrum);
			}
			if (stillTicks >= 2 * Sec && Player.GetModPlayer<MoreAbilitiesPlayer>().Counterweights >= 4)
			{
				a |= SecretAura.Weights;
				if (stillTicks == 2 * Sec)
					Do(SecretId.BagOfTricks);
			}
			if (idleTicks >= 10 * 60 * Sec && Player.townNPCs >= 3f)
			{
				a |= SecretAura.Dozing;
				Find(SecretId.OutOfOffice);
				if ((idleTicks - 10 * 60 * Sec) % (45 * Sec) == 0)
					TownSays(2, "Are they asleep?", "Shh, don't wake them.", "They said five minutes. An hour ago.", "Should we move them?");
			}
			return a;
		}

		private void SetAuras(SecretAura a)
		{
			Auras = a;
			if (a == sentAuras)
				return;
			sentAuras = a;
			SecretNet.Show(SecretShow.Aura, Player.whoAmI, value: (int)a);
		}

		private void WatchIdle()
		{
			var mouse = new Point(Main.mouseX, Main.mouseY);
			bool touched = mouse != lastMouse || Player.controlLeft || Player.controlRight || Player.controlUp || Player.controlDown || Player.controlJump
				|| Player.controlUseItem || Player.controlUseTile || Player.velocity != Vector2.Zero;
			lastMouse = mouse;
			idleTicks = touched ? 0 : idleTicks + 1;
		}

		private void WatchLanding()
		{
			if (fallFrom == 0 || Player.velocity.Y != 0f)
				return;
			int fell = (int)(Player.position.Y / 16f) - fallFrom;
			fallFrom = 0;
			if (fell >= 30 && Player.gravDir == 1f && Player.HeldItem.hammer > 0 && Has(AbilityId.SafeLanding) && Has(AbilityId.HeavyBlows) && !Player.mount.Active)
				Do(SecretId.HammerTime);
		}

		private void WatchCode()
		{
			if (Player.HeldItem.type != ItemID.Harp)
			{
				codeStep = 0;
				return;
			}
			for (int k = 0; k < 4; k++)
			{
				bool down = k switch { 0 => Player.controlUp, 1 => Player.controlDown, 2 => Player.controlLeft, _ => Player.controlRight };
				if (down && !arrows[k])
				{
					codeStep = k == Code[codeStep] ? codeStep + 1 : k == Code[0] ? 1 : 0;
					if (codeStep == Code.Length)
					{
						codeStep = 0;
						Do(SecretId.OldCode);
					}
				}
				arrows[k] = down;
			}
		}

		private bool usedDown;

		private void WatchItemUse()
		{
			bool pressed = Player.controlUseItem && !usedDown;
			usedDown = Player.controlUseItem;
			// The game refuses to use the Eye by day, so watch for the attempt.
			if (pressed && Main.dayTime && !Player.mouseInterface && Player.HeldItem.type == ItemID.SuspiciousLookingEye && Has(AbilityId.WatchfulEye) && OncePerDay(SecretId.LooksBack))
				Do(SecretId.LooksBack);
			// The mirror takes you home at half its use time, so leave the reflection just before that.
			if (reflectionCooldown == 0 && Player.itemTime > 0 && Player.itemTime <= Player.itemTimeMax / 2 + 3 && Player.itemTime > Player.itemTimeMax / 2
				&& Player.HeldItem.type is (ItemID.MagicMirror or ItemID.IceMirror or ItemID.CellPhone or ItemID.Shellphone or ItemID.ShellphoneSpawn or ItemID.ShellphoneOcean or ItemID.ShellphoneHell)
				&& Has(AbilityId.Wayfinder) && NightBetween(Midnight - 1800, Midnight + 1800))
			{
				reflectionCooldown = 10 * Sec;
				Do(SecretId.SlowReflection);
			}
		}

		/// <summary>Six times a second.</summary>
		private void WatchPlaces()
		{
			// Damar: 30 seconds, right next to the tomb.
			graveTicks = stillTicks > 0 && BesideOwnGrave() ? graveTicks + 10 : 0;
			atOwnGrave = graveTicks >= 30 * Sec;
			if (atOwnGrave)
			{
				Find(SecretId.LateHero);
				Player.GetModPlayer<TitlePlayer>().Earn(TitleOf(SecretId.LateHero, Player.name));
			}

			bool shimmer = Player.shimmerWet || Player.shimmering;
			if (shimmer && !wasInShimmer && Has(AbilityId.Scan))
				Do(SecretId.YouLvYou);
			wasInShimmer = shimmer;

			if (!starsTonight && !Main.dayTime && !Main.raining && Player.ZoneSkyHeight && Has(AbilityId.Attunement) && Has(AbilityId.AirStep))
			{
				starsTonight = true;
				Do(SecretId.HeadInTheStars);
			}
			if (!LevelGone && NightBetween(FourOhFour, FourOhFour + 60) && ModContent.GetInstance<Systems.LevelingUISystem>().MenuOpen)
				Do(SecretId.LevelNotFound);
			if (NightBetween(Midnight, Midnight + 60) && whisperDay != day)
			{
				whisperDay = day;
				int cursed = 0;
				foreach (int n in Player.GetModPlayer<LevelPlayer>().CursedGems)
					cursed += n;
				if (cursed >= 5)
					Do(SecretId.GemsTalk);
			}
		}

		private bool BesideOwnGrave()
		{
			Rectangle near = Player.Hitbox;
			near.Inflate(16, 16);
			for (int x = near.Left / 16; x <= near.Right / 16; x++)
				for (int y = near.Top / 16; y <= near.Bottom / 16; y++)
				{
					if (!WorldGen.InWorld(x, y) || !Main.tile[x, y].HasTile || Main.tile[x, y].TileType != TileID.Tombstones)
						continue;
					// The stone starts with its owner's name. In multiplayer the text only arrives once the stone has been
					// read, so also go by where this player died: the stone lands close by.
					int sign = Sign.ReadSign(x, y, false);
					if (sign >= 0 && Main.sign[sign]?.text?.StartsWith(Player.name + " ") == true)
						return true;
					foreach (Point g in graves)
						if (Math.Abs(g.X - x) <= 60 && Math.Abs(g.Y - y) <= 60)
							return true;
				}
			return false;
		}

		private int gemKinds;

		/// <summary>Once a second: things that don't need a quick answer.</summary>
		private void WatchSlow()
		{
			gemKinds = 0;
			foreach (float total in Player.GetModPlayer<LevelPlayer>().ImbueTotals)
				if (total > 0f)
					gemKinds++;

			int level = Player.GetModPlayer<LevelPlayer>().Level;
			if (level > lastLevel && BirthdayParty.PartyIsUp && Player.townNPCs >= 1f)
				Do(SecretId.BirthdayGuest);
			lastLevel = level;

			if (!Found.Contains(SecretId.SecretTitles))
				foreach (var (_, set) in SecretData.TitleSets)
					if (set.All(Has))
					{
						Find(SecretId.SecretTitles);
						break;
					}

			if (Has(AbilityId.NightOwl) && !Main.dayTime && Main.moonPhase == 0 && Outdoors && Player.ownedProjectileCounts[ModContent.ProjectileType<SecretOwl>()] == 0)
				Do(SecretId.Owl);
			if (Player.ZoneBeach && Player.wet && Has(AbilityId.Tidecaller) && Has(AbilityId.Riptide))
				foreach (NPC n in Main.ActiveNPCs)
					if (n.type == NPCID.Shark && n.DistanceSQ(Player.Center) < 400f * 400f)
					{
						Find(SecretId.OneOfUs);
						break;
					}
			if (Has(AbilityId.Enmity) && Has(AbilityId.LowProfile) && Now % (10 * Sec) == 0)
				Confuse();
			if (Main.netMode == NetmodeID.MultiplayerClient)
				WatchHug();
			if (chirpCooldown == 0 && Has(AbilityId.DeepDelver) && (Player.ZoneRockLayerHeight || Player.ZoneDirtLayerHeight))
				Canary();
		}

		private void Confuse()
		{
			foreach (NPC n in Main.ActiveNPCs)
				if (!n.friendly && !n.boss && n.lifeMax > 5 && n.target == Player.whoAmI && n.DistanceSQ(Player.Center) < 500f * 500f)
				{
					SecretNet.Show(SecretShow.NpcEmote, n.whoAmI, value: EmoteID.EmoteConfused);
					Find(SecretId.MixedSignals);
					return;
				}
		}

		private void WatchHug()
		{
			if (lastDay.TryGetValue(SecretId.GroupHug, out int d) && d == day)
				return;
			var near = new List<Player>();
			foreach (Player o in Main.ActivePlayers)
				if (!o.dead && o.DistanceSQ(Player.Center) < 80f * 80f)
					near.Add(o);
			// Three different players, one ability each. Everyone in the hug works this out for themselves.
			foreach (Player a in near)
				foreach (Player b in near)
					foreach (Player c in near)
						if (a != b && b != c && a != c && (a == Player || b == Player || c == Player) && AbilityPlayer.Has(a, AbilityId.FieldMedic)
							&& AbilityPlayer.Has(b, AbilityId.GuardianAura) && AbilityPlayer.Has(c, AbilityId.WarBand))
						{
							OncePerDay(SecretId.GroupHug);
							Do(SecretId.GroupHug);
							return;
						}
		}

		private void Canary()
		{
			bool bird = false;
			for (int i = 0; i < 50 && !bird; i++)
				bird = Player.inventory[i].type is ItemID.Bird or ItemID.BlueJay or ItemID.Cardinal or ItemID.GoldBird;
			if (!bird)
				return;
			Point c = Player.Center.ToTileCoordinates();
			for (int x = c.X - 10; x <= c.X + 10; x++)
				for (int y = c.Y - 10; y <= c.Y + 10; y++)
				{
					if (!WorldGen.InWorld(x, y) || !Main.tile[x, y].HasTile)
						continue;
					int t = Main.tile[x, y].TileType;
					if (t != TileID.PressurePlates && t != TileID.Traps && t != TileID.Boulder && t != TileID.Explosives && t != TileID.LandMine && t != TileID.GeyserTrap)
						continue;
					chirpCooldown = 20 * Sec;
					SoundEngine.PlaySound(SoundID.Bird, Player.Center);
					Say("Chirp!", new Color(255, 240, 120));
					Find(SecretId.Canary);
					return;
				}
		}

		// ---------- Talking to townsfolk (used by SecretNPC) ----------

		/// <summary>NPC type -> day they last shared a rumour.</summary>
		private readonly Dictionary<int, int> rumourDay = new();
		public readonly HashSet<int> Friends = new(); // First-name terms
		private bool guideOwesWords;
		private int anglerDay = -1, anglerAsks, patDay = -1, pats;
		private bool wasPatting;

		public bool MayGossip(int npcType)
		{
			if (rumourDay.TryGetValue(npcType, out int d) && d == day)
				return false;
			rumourDay[npcType] = day;
			return true;
		}

		/// <summary>A six-day quest streak with this requester.</summary>
		public void OnQuestStreak(int npcType, int streak)
		{
			if (streak >= QuestPlayer.StreakMaxDays && Friends.Add(npcType))
				Find(SecretId.FirstNameTerms);
		}

		/// <summary>A special line this NPC has for the player right now, or null for their usual one.</summary>
		public string SpecialLine(NPC npc)
		{
			if (npc.type == NPCID.Guide && guideOwesWords)
			{
				guideOwesWords = false;
				Find(SecretId.QuestCancelled);
				return "About that favour the last fellow asked of you. I think we can call it cancelled. And I would rather not talk about the lava.";
			}
			if (npc.type == NPCID.Nurse && Sick)
			{
				Find(SecretId.SickNote);
				return "Oh, you look dreadful. Here, a note: \"Please excuse this hero from saving the world today.\" I'll knock a little off the bill, too.";
			}
			if (npc.type == NPCID.TaxCollector && Has(AbilityId.BargainHunter) && Has(AbilityId.Plunder) && OncePerDay(SecretId.TaxAudit) && Player.BuyItem(1))
			{
				Find(SecretId.TaxAudit);
				return "Cheap purchases, mysterious income... This is an audit! Hmm. Hmm! You owe exactly one copper. I have taken it. Good day.";
			}
			if (Main.bloodMoon && Has(AbilityId.Bloodrush) && Player.GetModPlayer<LevelPlayer>().Imbue(ImbueType.Lifesteal) > 0f && Main.rand.NextBool(2))
			{
				Find(SecretId.NotInvited);
				return Main.rand.Next(new[] { "I didn't invite you in.", "You can stay on that side of the doorway, thank you.", "Garlic? No? Just a little? ...I see.", "Funny. I don't see you in the mirror behind you." });
			}
			if (Friends.Contains(npc.type) && Main.rand.NextBool(3))
				return Main.rand.Next(new[] { "If it isn't {0}! Good to see you, {1}.", "{1}! Or should I say, {0}?", "Everyone, look, it's {0}! Hello, {1}." })
					.Replace("{0}", BuildTitle.For(Player)).Replace("{1}", Player.name);
			return null;
		}

		private bool Sick => Has(AbilityId.Adversity) && Player.GetModPlayer<TradeoffAbilitiesPlayer>().AdversityStacks() >= 3;

		public override void ModifyNursePrice(NPC nurse, int health, bool removeDebuffs, ref int price)
		{
			if (Sick)
				price = price * 9 / 10;
		}

		/// <summary>The Angler was asked for his quest. True on the fifth time in a day.</summary>
		public bool PesterAngler()
		{
			if (!Has(AbilityId.QuestBoard))
				return false;
			if (anglerDay != day)
			{
				anglerDay = day;
				anglerAsks = 0;
			}
			return ++anglerAsks == 5;
		}

		public override void PostUpdateMiscEffects()
		{
			if (!Mine)
				return;
			bool patting = Player.isPettingAnimal;
			if (patting && !wasPatting && Player.talkNPC >= 0 && Has(AbilityId.PeoplePerson))
			{
				if (patDay != day)
				{
					patDay = day;
					pats = 0;
				}
				if (++pats == 10)
				{
					SecretNet.Show(SecretShow.PetFollow, Player.talkNPC);
					Find(SecretId.PetParade);
				}
			}
			wasPatting = patting;
		}

		// ---------- Looks ----------

		public override void FrameEffects()
		{
			if ((Auras & SecretAura.Coffee) != 0)
				Player.armorEffectDrawShadow = true;
			if ((Auras & SecretAura.Rainbow) != 0 && !Main.gamePaused && Math.Abs(Player.velocity.X) > 1f)
			{
				Dust d = Dust.NewDustPerfect(Player.Bottom + new Vector2(-Player.direction * 8f, -Main.rand.NextFloat(4f, 34f)), DustID.RainbowMk2, Vector2.Zero, 120,
					Main.hslToRgb((float)(Main.timeForVisualEffects * 0.01 % 1.0), 1f, 0.6f), 0.8f);
				d.noGravity = true;
			}
		}

		public override void ModifyDrawInfo(ref PlayerDrawSet drawInfo)
		{
			if ((Auras & SecretAura.Enlightened) != 0)
				drawInfo.Position.Y -= 10f + 3f * MathF.Sin((float)Main.timeForVisualEffects * 0.05f);
			if ((Auras & SecretAura.Statue) == 0)
				return;
			int stone = GameShaders.Armor.GetShaderIdFromItemId(ItemID.SilverDye);
			drawInfo.cHead = drawInfo.cBody = drawInfo.cLegs = drawInfo.cWings = drawInfo.cShoe = drawInfo.cBack = drawInfo.cFront = stone;
			drawInfo.skinDyePacked = drawInfo.hairDyePacked = PlayerDrawHelper.PackShader(stone, PlayerDrawHelper.ShaderConfiguration.ArmorShader);
			Color light = drawInfo.colorArmorBody;
			byte g = (byte)((light.R + light.G + light.B) / 3 * 3 / 4);
			var grey = new Color(g, g, g, light.A);
			drawInfo.colorHead = drawInfo.colorHair = drawInfo.colorBodySkin = drawInfo.colorLegs = drawInfo.colorShirt = drawInfo.colorUnderShirt
				= drawInfo.colorPants = drawInfo.colorShoes = drawInfo.colorEyeWhites = drawInfo.colorEyes = grey;
		}

		// ---------- Saving and syncing ----------

		public override void SaveData(TagCompound tag)
		{
			if (Found.Count > 0)
				tag["secrets"] = Found.Select(s => (byte)s).ToArray();
			if (Friends.Count > 0)
				tag["secretFriends"] = Friends.ToList();
			if (guideOwesWords)
				tag["secretGuide"] = true;
		}

		public override void LoadData(TagCompound tag)
		{
			Found.Clear();
			Friends.Clear();
			foreach (byte b in tag.GetByteArray("secrets"))
				Found.Add((SecretId)b);
			Friends.UnionWith(tag.GetList<int>("secretFriends"));
			guideOwesWords = tag.GetBool("secretGuide");
		}

		/// <summary>Tells someone who just joined what everyone looks like.</summary>
		public override void SyncPlayer(int toWho, int fromWho, bool newPlayer)
		{
			if (Main.netMode == NetmodeID.Server && Auras != SecretAura.None)
				SecretNet.Send(SecretShow.Aura, Player.whoAmI, "", Vector2.Zero, (int)Auras, Player.whoAmI, toWho, fromWho);
		}

		/// <summary>For /rpg secret: a boss to test the boss secrets on, if one is here.</summary>
		public NPC NearestFor(SecretId id)
		{
			if (id is SecretId.NiceMask or SecretId.RemembersYou)
				foreach (NPC n in Main.ActiveNPCs)
					if (n.boss)
						return n;
			return null;
		}

		/// <summary>For /rpg secret reset.</summary>
		public void Forget()
		{
			Found.Clear();
			Friends.Clear();
			lastDay.Clear();
			rumourDay.Clear();
			earnedTitle = null;
		}
	}
}
