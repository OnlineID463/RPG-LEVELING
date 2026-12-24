using System;
using System.Collections.Generic;
using System.Linq;
using RPGLeveling.Common.Abilities;
using Terraria;
using Terraria.ID;

namespace RPGLeveling.Common.Secrets
{
	/// <summary>Damar's easter eggs (24 Dec). The numbers match the design doc; 25 and 36 were cut. They are saved by
	/// number, so never renumber them. Keep them out of tooltips, the Journal and the patch notes.</summary>
	public enum SecretId : byte
	{
		SecretTitles = 1, VoodooScan, Encore, ToughCrowd, OverkillSlime, NotToday, Owl, SlowReflection, OneOfUs, NinjaRespect,
		LivingStatue = 11, MixedSignals, Jackpot, NotInvited, SickNote, TooMuchCoffee, Enlightenment, HammerTime, SunAndMoon, FineIllDoIt, GroupHug,
		FullSpectrum = 22, GemsTalk, ReallyThat, NiceMask = 26, SwanSong, BagOfTricks,
		OldCode = 29, LevelNotFound, LateHero, YouLvYou, HeadInTheStars, OutOfOffice, StraightDown, BackwardsDay = 37,
		RemembersYou = 38, LooksBack, SlurredSummons, Starving, DressCode, QuestCancelled, Untouched,
		FirstNameTerms = 45, TaxAudit, PetParade, SlimeChorus, YourTurnToGuess, BirthdayGuest,
		Canary = 51, Geologist, ThisBig, MessageInABottle, KnowsTooMuch = 55,
	}

	/// <summary>One secret: who hints at it and what they say. Clear is the plainer hint (a note in a bottle, or once
	/// you know too much). Look is what a town pet or slime, who can't talk, stares at instead.</summary>
	public class SecretDef
	{
		public SecretId Id;
		public int Npc;
		public string Rumour, Clear, Look;
		public AbilityId[] Needs = Array.Empty<AbilityId>();
		public Func<bool> Stage;

		/// <summary>Could this character do it at this point of the game? Rumours never hint at things out of reach.</summary>
		public bool Possible(Player p)
		{
			var ap = p.GetModPlayer<AbilityPlayer>();
			foreach (AbilityId a in Needs)
				if (!ap.Visible(AbilityData.Get(a)))
					return false;
			return Stage == null || Stage();
		}
	}

	public static class SecretData
	{
		public static readonly List<SecretDef> All = new();
		private static readonly Dictionary<SecretId, SecretDef> byId = new();

		public static SecretDef Get(SecretId id) => byId.TryGetValue(id, out var d) ? d : null;

		private static void Add(SecretId id, int npc, string rumour, string clear, string look, Func<bool> stage = null, params AbilityId[] needs)
		{
			var d = new SecretDef { Id = id, Npc = npc, Rumour = rumour, Clear = clear, Look = look, Stage = stage, Needs = needs };
			All.Add(d);
			byId[id] = d;
		}

		/// <summary>Secret titles for wearing a whole set of abilities (Damar's number 1). The biggest matching set wins.</summary>
		public static readonly (string Title, AbilityId[] Set)[] TitleSets = new (string, AbilityId[])[]
		{
			("The Cockroach", new[] { AbilityId.Guts, AbilityId.LastStand, AbilityId.Heroics, AbilityId.Lifeline, AbilityId.Rebound }),
			("Ore Else", new[] { AbilityId.OreSense, AbilityId.Prospector, AbilityId.GemFinder, AbilityId.Excavator, AbilityId.DeepDelver }),
			("The Fish Whisperer", new[] { AbilityId.PatientAngler, AbilityId.CrateHunter, AbilityId.QuestBoard, AbilityId.MasterAngler, AbilityId.LavaLine }),
			("The Landlord", new[] { AbilityId.Builder, AbilityId.SwiftBuilder, AbilityId.Plasterer, AbilityId.ThriftyBuilder, AbilityId.LongArms }),
			("Please Don't Hit Me", new[] { AbilityId.ThickSkin, AbilityId.IronWill, AbilityId.Stoneskin, AbilityId.Ironhide, AbilityId.Steadfast }),
			("Gone with the Wind", new[] { AbilityId.Sprinter, AbilityId.AirStep, AbilityId.SafeLanding, AbilityId.AerialAce, AbilityId.Momentum }),
			("Walking Plague", new[] { AbilityId.Virulence, AbilityId.LingeringVenom, AbilityId.ExploitWeakness, AbilityId.Adversity }),
			("The Cheapskate", new[] { AbilityId.BargainHunter, AbilityId.ThriftyBuilder, AbilityId.ThriftyBrewer, AbilityId.LuckyFind }),
			("The Amphibian", new[] { AbilityId.DeepBreath, AbilityId.Riptide, AbilityId.Tidecaller, AbilityId.LavaWader }),
			("Competitive Eater", new[] { AbilityId.HeartyMeals, AbilityId.IronStomach, AbilityId.ThriftyBrewer, AbilityId.Antidote }),
			("Never Sleeps", new[] { AbilityId.NightOwl, AbilityId.HarvestMoon, AbilityId.WatchfulEye }),
			("Bad Life Choices", new[] { AbilityId.BloodPrice, AbilityId.Overchannel, AbilityId.Stagger }),
		}.OrderByDescending(t => t.Item2.Length).ToArray();

		/// <summary>Boss -> its mask, for Nice mask.</summary>
		public static readonly Dictionary<int, int> Masks = new()
		{
			[NPCID.KingSlime] = ItemID.KingSlimeMask, [NPCID.EyeofCthulhu] = ItemID.EyeMask, [NPCID.EaterofWorldsHead] = ItemID.EaterMask,
			[NPCID.BrainofCthulhu] = ItemID.BrainMask, [NPCID.QueenBee] = ItemID.BeeMask, [NPCID.SkeletronHead] = ItemID.SkeletronMask,
			[NPCID.Deerclops] = ItemID.DeerclopsMask, [NPCID.WallofFlesh] = ItemID.FleshMask, [NPCID.QueenSlimeBoss] = ItemID.QueenSlimeMask,
			[NPCID.TheDestroyer] = ItemID.DestroyerMask, [NPCID.Retinazer] = ItemID.TwinMask, [NPCID.Spazmatism] = ItemID.TwinMask,
			[NPCID.SkeletronPrime] = ItemID.SkeletronPrimeMask, [NPCID.Plantera] = ItemID.PlanteraMask, [NPCID.Golem] = ItemID.GolemMask,
			[NPCID.DukeFishron] = ItemID.DukeFishronMask, [NPCID.HallowBoss] = ItemID.FairyQueenMask, [NPCID.CultistBoss] = ItemID.BossMaskCultist,
			[NPCID.MoonLordCore] = ItemID.BossMaskMoonlord,
		};

		/// <summary>Boss -> the ability earned by farming it, for It remembers you.</summary>
		public static readonly Dictionary<int, AbilityId> Farmed = new()
		{
			[NPCID.SkeletronPrime] = AbilityId.Ironhide, [NPCID.TheDestroyer] = AbilityId.Borer, [NPCID.Spazmatism] = AbilityId.WatchfulEye,
			[NPCID.Golem] = AbilityId.Stoneskin, [NPCID.DukeFishron] = AbilityId.Tidecaller,
		};

		public static void Load()
		{
			All.Clear();
			byId.Clear();
			Func<bool> hm = () => Main.hardMode, rush = () => NPC.downedMoonlord, multi = () => Main.netMode != NetmodeID.SinglePlayer;

			Add(SecretId.SecretTitles, NPCID.Stylist, "Wear the right things together and people start calling you names.", "Equip abilities that share a theme. All of them.", "your boots, then your hat");
			Add(SecretId.VoodooScan, NPCID.WitchDoctor, "Look closely at the one the doll resembles.", "Wear a voodoo doll, equip Scan, then hit whoever it looks like.", "a small doll, then at the Guide", null, AbilityId.Scan);
			Add(SecretId.Encore, NPCID.PartyGirl, "One instrument is a song. Four is a show!", "Play four different instruments within twenty seconds.", "four spots on the floor, in rhythm", null, AbilityId.Bard);
			Add(SecretId.ToughCrowd, NPCID.DD2Bartender, "This town tips well, if the whole room is listening.", "Play music for five townsfolk who already like you.", "a harp, then at a pile of coins", null, AbilityId.Bard, AbilityId.PeoplePerson);
			Add(SecretId.OverkillSlime, NPCID.Demolitionist, "Ever used far too much on something far too small?", "Hit a slime for a hundred times its life, with Overkill on.", "a slime, then at your biggest weapon", null, AbilityId.Overkill);
			Add(SecretId.NotToday, NPCID.Nurse, "I had a patient with one heartbeat left. They won.", "Let Guts save you, then finish the boss before you heal.", "your heart, then at the horizon", null, AbilityId.Guts);
			Add(SecretId.Owl, NPCID.BestiaryGirl, "Owls only trust people who stay up as late as they do.", "Go outside under a full moon with Night Owl on.", "the full moon", null, AbilityId.NightOwl);
			Add(SecretId.SlowReflection, NPCID.Wizard, "At midnight the mirror runs a little slow.", "Use a Magic Mirror at midnight with Wayfinder on.", "a mirror, then at the moon", null, AbilityId.Wayfinder);
			Add(SecretId.OneOfUs, NPCID.Pirate, "Some sailors, the sharks just let be.", "Swim in the ocean with Tidecaller and Riptide on.", "the sea", null, AbilityId.Tidecaller, AbilityId.Riptide);
			Add(SecretId.NinjaRespect, NPCID.Clothier, "The bony ones downstairs still have manners. Dress for it.", "Meet a Bone Lee wearing Master Ninja Gear, with Lucky Strike on.", "the Dungeon, then bows", () => NPC.downedPlantBoss, AbilityId.LuckyStrike);

			Add(SecretId.LivingStatue, NPCID.Painter, "Best model I ever had never moved. Birds loved them.", "Iron Will, Steadfast, Steady Aim. Stand still outside for a minute, by day.", "a statue, then at a bird", null, AbilityId.IronWill, AbilityId.Steadfast, AbilityId.SteadyAim);
			Add(SecretId.MixedSignals, NPCID.Guide, "Hide or shout. Doing both only confuses them.", "Wear Enmity and Low Profile at the same time.", "left, then right, then left again", null, AbilityId.Enmity, AbilityId.LowProfile);
			Add(SecretId.Jackpot, NPCID.GoblinTinkerer, "Three kinds of luck at once? The odds are obscene.", "Lucky Find, Lucky Strike and Plunder, then finish something with a double crit.", "a copper coin", null, AbilityId.LuckyFind, AbilityId.LuckyStrike, AbilityId.Plunder);
			Add(SecretId.NotInvited, NPCID.Dryad, "The thirsty ones must always ask first.", "Bloodrush and a Thirst gem. Visit someone on a Blood Moon.", "the door, then at your teeth", null, AbilityId.Bloodrush);
			Add(SecretId.SickNote, NPCID.Nurse, "Come in looking truly awful and I may take pity.", "See the Nurse with Adversity on and three debuffs.", "the Nurse, and coughs", null, AbilityId.Adversity);
			Add(SecretId.TooMuchCoffee, NPCID.Steampunker, "Run hot enough and you'll see where you just were.", "Sprinter, Momentum, and Relentless all the way up. Keep running.", "its own tail, very quickly", null, AbilityId.Sprinter, AbilityId.Momentum, AbilityId.Relentless);
			Add(SecretId.Enlightenment, NPCID.Wizard, "I found wisdom in a chair once, just before sunrise.", "Sit from four in the morning until dawn with Meditation on.", "an empty chair, then at the east", null, AbilityId.Meditation);
			Add(SecretId.HammerTime, NPCID.Mechanic, "Heavy tool, long drop, soft knees. The whole town felt it.", "Safe Landing and Heavy Blows. Fall thirty tiles holding a hammer.", "a hammer, then straight up", null, AbilityId.SafeLanding, AbilityId.HeavyBlows);
			Add(SecretId.SunAndMoon, NPCID.Dryad, "For a breath, day and night both claim you.", "Wear Sunspot and Harvest Moon outside, right as day turns.", "the horizon", null, AbilityId.Sunspot, AbilityId.HarvestMoon);
			Add(SecretId.FineIllDoIt, NPCID.ArmsDealer, "The last one up always has the best line.", "Be the last one standing in the world when Guts saves you.", "everyone, one by one, then at you", multi, AbilityId.LastManStanding, AbilityId.Guts);
			Add(SecretId.GroupHug, NPCID.Princess, "A healer, a guardian and a friend. Then stand really close!", "Three friends together: Field Medic, Guardian Aura and War Band, one each.", "three people, and purrs", multi, AbilityId.FieldMedic, AbilityId.GuardianAura, AbilityId.WarBand);

			Add(SecretId.FullSpectrum, NPCID.DyeTrader, "Seven colours, worn at speed. Exquisite.", "Socket seven different kinds of gem, then run flat out.", "a rainbow that isn't there");
			Add(SecretId.GemsTalk, NPCID.WitchDoctor, "One curse is quiet. Five hold a conversation.", "Wear five Cursed gems at midnight, and listen.", "your gems, ears flat", () => NPC.downedPlantBoss);
			Add(SecretId.ReallyThat, NPCID.Merchant, "Nobody respects the first sword they were given.", "Finish a boss with a Copper Shortsword.", "a very small sword");
			Add(SecretId.NiceMask, NPCID.Clothier, "Wear their face and see how they take it.", "Be wearing a boss's own mask when it arrives.", "a mask, then at you, then at the mask");
			Add(SecretId.SwanSong, NPCID.PartyGirl, "Even the end of the world deserves a closing number.", "Finish the Moon Lord with an instrument.", "the moon, and hums", () => Main.hardMode && NPC.downedGolemBoss);
			Add(SecretId.BagOfTricks, NPCID.SkeletonMerchant, "Four weights on strings. Seen it once. Worth it.", "Counterbalance with four different counterweights. Then stand still.", "something circling your head", null, AbilityId.Counterbalance);

			Add(SecretId.OldCode, NPCID.Cyborg, "Legacy input detected. Up. Up. The rest is corrupted.", "Hold a Harp: up, up, down, down, left, right, left, right.", "up, up, then down, down");
			Add(SecretId.LevelNotFound, NPCID.Cyborg, "At four past four, records go missing.", "Have your character panel open at 4:04 in the morning.", "the clock");
			Add(SecretId.LateHero, NPCID.TaxCollector, "Visit your own grave. See what they call you.", "Stand right beside your own tombstone for half a minute, then check your title.", "a tombstone, then at you");
			Add(SecretId.YouLvYou, NPCID.Truffle, "The shiny water knows who your worst enemy is.", "Step into Shimmer with Scan on.", "its reflection", null, AbilityId.Scan);
			Add(SecretId.HeadInTheStars, NPCID.Steampunker, "Go up. Further. Now stop and look.", "Attunement and Air Step. Reach space on a clear night.", "straight up", null, AbilityId.Attunement, AbilityId.AirStep);
			Add(SecretId.OutOfOffice, NPCID.Golfer, "Fell asleep on the green once. Everyone had an opinion.", "Do nothing at all in town for ten minutes.", "you, and yawns");
			Add(SecretId.StraightDown, NPCID.Demolitionist, "There's one direction every miner is warned about.", "Excavator and Borer. Dig from the surface to the Underworld, straight down.", "the floor", null, AbilityId.Excavator, AbilityId.Borer);
			Add(SecretId.BackwardsDay, NPCID.PartyGirl, "There's one day a year you can't trust anything.", "Play on the first of April.", "backwards, somehow");

			Add(SecretId.RemembersYou, NPCID.Mechanic, "Beat a machine often enough and it keeps a file on you.", "Wear the ability you earned from a boss, and call that boss.", "a heap of scrap metal", null, AbilityId.Borer);
			Add(SecretId.LooksBack, NPCID.Guide, "Some eyes are only shy because it's daytime.", "Watchful Eye. Try a Suspicious Looking Eye by day.", "you, without blinking", null, AbilityId.WatchfulEye);
			Add(SecretId.SlurredSummons, NPCID.DD2Bartender, "Never announce anything important after an ale.", "Use a Tempering Stone while tipsy.", "an empty mug");
			Add(SecretId.Starving, NPCID.BestiaryGirl, "The big antlered one gets so jealous at dinner time.", "Be well fed, with Hearty Meals on, when Deerclops arrives.", "your lunch, then at the snow", null, AbilityId.HeartyMeals);
			Add(SecretId.DressCode, NPCID.Princess, "If eighteen guests are coming, wear a hat!", "Start the gauntlet in a Party Hat.", "a party hat", rush);
			Add(SecretId.QuestCancelled, NPCID.Clothier, "Ask the new Guide what happened to the old one.", "Take on a favour for the Guide, then wake the Wall of Flesh.", "the Guide, then at the lava");
			Add(SecretId.Untouched, NPCID.ArmsDealer, "Flawless work leaves a mark on them, not you.", "Beat a boss of level thirty or more without being hit. Watch its face on Scan.", "you, then looks away, blushing", hm, AbilityId.Scan);

			Add(SecretId.FirstNameTerms, NPCID.Merchant, "Help someone six days running and they'll remember it.", "Finish a quest for the same person six days in a row.", "you, and wags");
			Add(SecretId.TaxAudit, NPCID.GoblinTinkerer, "Earn more, pay less, and a certain old man notices.", "Visit the Tax Collector with Bargain Hunter and Plunder on.", "your purse", null, AbilityId.BargainHunter, AbilityId.Plunder);
			Add(SecretId.PetParade, NPCID.BestiaryGirl, "Ten good pats and you've got a friend for life. Well, a minute.", "People Person. Pet a town pet ten times in a day.", "your hand, hopefully", null, AbilityId.PeoplePerson);
			Add(SecretId.SlimeChorus, NPCID.TownSlimeBlue, "They keep better time than most drummers.", "Play the Drum Set for four town slimes, with Pitch Perfect on.", "a drum, and bounces four times", null, AbilityId.Bard);
			Add(SecretId.YourTurnToGuess, NPCID.Angler, "Ask me again. Go on. See what happens.", "Quest Board. Ask the Angler for his quest five times in a day.", "the Angler, and sighs", null, AbilityId.QuestBoard);
			Add(SecretId.BirthdayGuest, NPCID.PartyGirl, "Wouldn't it be perfect if you got better at something mid-party?", "Level up during a Party.", "a balloon");

			Add(SecretId.Canary, NPCID.SkeletonMerchant, "The old miners never went down without something that sings.", "Deep Delver. Carry a live bird through the caverns.", "a bird, then at the mine", null, AbilityId.DeepDelver);
			Add(SecretId.Geologist, NPCID.DyeTrader, "All six, between one dawn and the next. Imagine the light!", "Gem Finder. Mine all six gems in one day.", "six pebbles in a row", null, AbilityId.GemFinder);
			Add(SecretId.ThisBig, NPCID.Angler, "Grown-ups always lie about the one that got away.", "Patient Angler. Reel in too early five times running.", "a fish, paws held wide apart", null, AbilityId.PatientAngler);
			Add(SecretId.MessageInABottle, NPCID.Pirate, "Keep the rubbish, matey. The sea writes back.", "Master Angler. Catch three pieces of junk in a row, then one more.", "an old boot", null, AbilityId.MasterAngler);
			Add(SecretId.KnowsTooMuch, NPCID.Guide, "We've said enough. You already know more than we do.", "Find twenty-five secrets.", "you, for a long time");
		}

		public static void Unload()
		{
			All.Clear();
			byId.Clear();
		}
	}
}
