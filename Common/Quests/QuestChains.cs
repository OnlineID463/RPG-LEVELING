using System.Linq;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Quests
{
	/// <summary>
	/// Damar (26 Dec): a few quests from one NPC that tell a short story and end in a unique reward. The next step is
	/// offered at the dawn after the last one is handed in, once its boss and level are reached. Once per character.
	/// </summary>
	public class QuestChain
	{
		public string Id, Title;
		public int[] Requesters;
		/// <summary>Who asks, as one type (all town pets count as one asker, and so do all town slimes).</summary>
		public int Asker => Requesters[0];
		public readonly List<QuestDef> Steps = new();
		/// <summary>What happened, one line per finished step: said at the hand-in and kept in the Journal.</summary>
		public readonly List<string> Story = new();
		public Func<int> Reward;
		public int RewardCount = 1;
		/// <summary>Kills added to an ability's counter at the end (the Demolitionist's explosive kills).</summary>
		public string Counter;
		public int CounterAmount;

		/// <summary>Given on top of the reward: what the NPC would drop when killed, or the Nurse's potions (Damar, 26 Dec).</summary>
		public Func<(int Type, int Count)> Extra;

		/// <summary>What the reward line says instead of the item's name, when Extra is random (the Truffle).</summary>
		public Func<string> ExtraText;
		/// <summary>A small chance of something more (the Truffle's Shroomite Bars). A count of 0 is nothing.</summary>
		public Func<(int Type, int Count)> Luck;

		/// <summary>Random gems given at the end, of the tier a hard quest gives at the player's level (the Goblin Tinkerer).</summary>
		public int Gems;
		/// <summary>Several extra items at once (the Zoologist's critters, the town slimes' gel).</summary>
		public Func<(int Type, int Count)[]> Bundle;
		/// <summary>What the NPC says when Luck pays out.</summary>
		public string LuckLine;

		public static string Name(int type, int count) => (count > 1 ? $"{count}x " : "") + Lang.GetItemNameValue(type);
		/// <summary>The chain's own reward, without the extras, which can differ by world state or luck.</summary>
		public string MainReward => Name(Reward(), RewardCount);
		public string RewardName => MainReward + (ExtraText != null ? $", {ExtraText()}" : Extra != null ? $", {Name(Extra().Type, Extra().Count)}" : "");
	}

	public static class QuestChains
	{
		public static readonly List<QuestChain> All = new();

		/// <summary>Chance a day that an NPC opens their story instead of asking for something ordinary.</summary>
		public const float OpenChance = 0.5f;

		/// <summary>Every bullet in the game, early or late: the Arms Dealer hands over one kind at random.</summary>
		public static readonly int[] Bullets = { ItemID.MusketBall, ItemID.SilverBullet, ItemID.TungstenBullet, ItemID.MeteorShot, ItemID.PartyBullet, ItemID.CrystalBullet,
			ItemID.CursedBullet, ItemID.IchorBullet, ItemID.HighVelocityBullet, ItemID.ExplodingBullet, ItemID.GoldenBullet, ItemID.NanoBullet, ItemID.VenomBullet,
			ItemID.ChlorophyteBullet, ItemID.MoonlordBullet };

		/// <summary>The Witch Doctor's flasks: the harder ones once their ingredients exist in the world.</summary>
		public static int[] Flasks()
		{
			var f = new List<int> { ItemID.FlaskofPoison, ItemID.FlaskofFire, ItemID.FlaskofParty };
			if (Main.hardMode)
				f.AddRange(new int[] { ItemID.FlaskofGold, ItemID.FlaskofCursedFlames, ItemID.FlaskofIchor });
			if (NPC.downedPlantBoss)
				f.AddRange(new int[] { ItemID.FlaskofNanites, ItemID.FlaskofVenom });
			return f.ToArray();
		}

		private static readonly int[] PlainCritters = { ItemID.Bunny, ItemID.Squirrel, ItemID.Bird, ItemID.Frog, ItemID.Mouse, ItemID.Penguin, ItemID.Duck, ItemID.Turtle, ItemID.Owl, ItemID.Seagull, ItemID.Grasshopper, ItemID.Snail };
		private static readonly int[] GoldCritters = { ItemID.GoldBird, ItemID.GoldBunny, ItemID.GoldButterfly, ItemID.GoldFrog, ItemID.GoldGrasshopper, ItemID.GoldMouse, ItemID.GoldWorm };

		/// <summary>Two each of three different critters, and a gold one 1 time in 4.</summary>
		private static (int, int)[] Critters()
		{
			var give = PlainCritters.OrderBy(_ => Main.rand.Next()).Take(3).Select(t => (t, 2)).ToList();
			if (Main.rand.NextBool(4))
				give.Add((Main.rand.Next(GoldCritters), 1));
			return give.ToArray();
		}

		/// <summary>What the town pets dug up: 8 of a gem or 30 of an ore that the world is ready for.</summary>
		private static (int, int) DugUp()
		{
			if (Main.rand.NextBool())
				return (Main.rand.Next(new int[] { ItemID.Amethyst, ItemID.Topaz, ItemID.Sapphire, ItemID.Emerald, ItemID.Ruby, ItemID.Diamond, ItemID.Amber }), 8);
			var ore = new List<int> { ItemID.IronOre, ItemID.LeadOre, ItemID.SilverOre, ItemID.TungstenOre, ItemID.GoldOre, ItemID.PlatinumOre };
			if (Main.hardMode)
				ore.AddRange(new int[] { ItemID.CobaltOre, ItemID.PalladiumOre });
			if (NPC.downedMechBossAny)
				ore.AddRange(new int[] { ItemID.MythrilOre, ItemID.OrichalcumOre, ItemID.AdamantiteOre, ItemID.TitaniumOre });
			return (Main.rand.Next(ore), 30);
		}

		private static QuestChain New(string id, int asker, string title, Func<int> reward) => New(id, new[] { asker }, title, reward);

		private static QuestChain New(string id, int[] askers, string title, Func<int> reward)
		{
			var c = new QuestChain { Id = id, Requesters = askers, Title = title, Reward = reward };
			All.Add(c);
			return c;
		}

		private static QuestDef Step(this QuestChain c, QuestStage stage, bool hard, string objective, string voice, string story)
		{
			var q = new QuestDef { Requesters = c.Requesters, Stage = stage, Hard = hard, Objective = objective, Voice = voice, Kind = QuestKind.Fetch,
				Chain = c, Step = c.Steps.Count, Id = $"chain:{c.Id}:{c.Steps.Count + 1}" };
			c.Steps.Add(q);
			c.Story.Add(story);
			return q;
		}

		public static void Load()
		{
			All.Clear();

			var m = New("shipment", NPCID.Merchant, "The Merchant's Lost Shipment", ModContent.ItemType<Content.Quests.MerchantsPurse>);
			m.Extra = () => (ItemID.GoldCoin, Main.hardMode ? 20 : 5);
			m.ExtraText = () => $"{(Main.hardMode ? 20 : 5)} more gold";
			m.Step(QuestStage.Start, false, "Bring 20 Silk",
				"A whole shipment of mine never arrived. Before I send anyone after it I need new sacks. Twenty Silk, and I'll tell you the rest.",
				"The new sacks are sewn. The shipment was last seen crossing the desert.")
				.Need(20, "Silk", ItemID.Silk);
			m.Step(QuestStage.Start, true, "Defeat 30 enemies in the Underground Desert",
				"The caravan's tracks end at a hole in the sand, and something down there has been chewing on my crates. Clear out thirty of them.",
				"The crates in the hive were empty, but a soggy delivery note in one of them pointed out to sea.")
				.Kill(30, (_, p) => p.ZoneUndergroundDesert);
			m.Step(QuestStage.Start, true, "Bring a treasure from a Water Chest",
				"The rest went down with the ship. Bring me what's in a sunken chest: Water Walking Boots, a Breathing Reed, a Trident, Flippers or an Inner Tube.",
				"The last of the shipment is home from the sea floor. The Merchant gave you the purse that was packed on top.")
				.Need(1, "Water Chest treasure", ItemID.WaterWalkingBoots, ItemID.BreathingReed, ItemID.Trident, ItemID.Flipper, ItemID.FloatingTube);

			var d = New("corruption", NPCID.Dryad, "The Dryad's Corruption", ModContent.ItemType<Content.Quests.DryadsCharm>);
			d.Extra = () => (ItemID.PurificationPowder, 50);
			d.LuckLine = "\"Oh, and have some Green Solution. The Steampunker came by and I've got extra.\"";
			d.Luck = () => NPC.AnyNPCs(NPCID.Steampunker) && Main.rand.NextFloat() < 1f / 3f ? (ItemID.GreenSolution, 50) : (0, 0);
			d.ExtraText = () => QuestChain.Name(ItemID.PurificationPowder, 50) + (NPC.AnyNPCs(NPCID.Steampunker) ? ", maybe Green Solution" : "");
			d.Step(QuestStage.Hardmode, false, "Bring 30 Purification Powder",
				"Since that wall fell I feel the rot under my own skin. Thirty Purification Powder will hold it back while I look for the cause.",
				"The powder slowed the rot in the Dryad, but it comes back every night, a little stronger.")
				.Need(30, "Purification Powder", ItemID.PurificationPowder);
			d.Step(QuestStage.Hardmode, true, "Defeat 100 enemies in the Corruption or Crimson",
				"It feeds on everything the evil breeds. Cull a hundred of them inside it, and I may hear what calls to me.",
				"With the evil quiet, the Dryad heard it at last: not a voice, but the hum of a machine.")
				.Kill(100, (_, p) => p.ZoneCorrupt || p.ZoneCrimson);
			d.Step(QuestStage.Hardmode, true, "Defeat a mechanical boss",
				"Steel that thinks it is alive. That is what poisons the land, and me with it. Break one of the great machines.",
				"The hum stopped, and the Dryad is well again. The first leaf to grow back is yours.")
				.Kill(1, MechBoss);

			var b = New("bigbang", NPCID.Demolitionist, "The Demolitionist's Big Bang", ModContent.ItemType<Content.Quests.PowderKegHat>);
			b.Counter = "explosiveKills";
			b.CounterAmount = 50;
			b.Extra = () => Main.hardMode ? (ItemID.StickyDynamite, 15) : (ItemID.StickyBomb, 30);
			b.Step(QuestStage.Start, false, "Bring 50 Bombs",
				"I'm planning the biggest bang this world has ever heard. Step one: bombs. Fifty of them. Don't smoke on the way.",
				"The bombs are packed and labelled. Mostly. Now the big bang needs a place.")
				.Need(50, "Bombs", ItemID.Bomb);
			b.Step(QuestStage.PostEvil, true, "Reach the Underworld",
				"A big bang wants a big room with a strong floor. Go all the way down and tell me if the Underworld will do.",
				"The Underworld will do nicely: a high ceiling, and nobody to complain about the noise.")
				.Reach(p => p.ZoneUnderworldHeight);
			b.Step(QuestStage.PostEvil, true, "Defeat 50 enemies with explosives",
				"Last step: practice. Fifty of them, with bombs, grenades, dynamite or rockets. I want to hear it from here.",
				"The big bang was heard on the other side of the world. The Demolitionist made you a hat from the last keg.")
				.Kill(50, (_, _) => true, KillRule.WithExplosive);

			var w = New("tome", NPCID.Wizard, "The Wizard's Lost Tome", ModContent.ItemType<Content.Quests.LostTome>);
			w.Extra = () => (Main.hardMode ? ItemID.GreaterManaPotion : ItemID.ManaPotion, 15);
			w.Step(QuestStage.PostPlantera, false, "Bring 10 Ectoplasm",
				"I wrote a tome once, a very good one, and then I lost it. Ectoplasm remembers things. Bring me ten and I'll ask it.",
				"The Ectoplasm remembered: robed figures carried the tome into the Dungeon long ago.")
				.Need(10, "Ectoplasm", ItemID.Ectoplasm);
			w.Step(QuestStage.PostPlantera, true, "Defeat 3 Necromancers",
				"Necromancers! They've been reading my book, and badly. Three of them, before they lose my place.",
				"The Necromancers had only torn pages. The tome itself went to their master, outside the Dungeon.")
				.Kill(3, (n, _) => n is NPCID.Necromancer or NPCID.NecromancerArmored);
			w.Step(QuestStage.PostGolem, true, "Defeat the Lunatic Cultist",
				"He's chanting from it. My own tome! Stop him before he reaches the last chapter. I never tested the last chapter.",
				"The tome is found. The Wizard has already forgotten writing it, and says you should keep it.")
				.Kill(1, (n, _) => n == NPCID.CultistBoss);

			QuestChain q;
			// ---------- The other 24 (Damar, 26 Dec: "all of them") ----------

			q = New("dream", NPCID.Guide, "The Guide's Bad Dream", ModContent.ItemType<Content.Quests.GuidesNotes>);
			q.Extra = () => (ItemID.GreenCap, 1);
			q.Step(QuestStage.PostEvil, false, "Bring 5 Fallen Stars and 5 Moonglow",
				"I keep having the same dream: heat, a wall, and a great many teeth. Stars and Moonglow under the pillow might let me sleep.",
				"The Guide slept, and dreamed further. In the dream, somebody was holding a doll.")
				.Need(5, "Fallen Stars", ItemID.FallenStar).Need(5, "Moonglow", ItemID.Moonglow);
			q.Step(QuestStage.PostEvil, true, "Bring a Guide Voodoo Doll",
				"The doll is real. A demon in the Underworld carries it. Bring it to me, and please, whatever you do, don't drop it.",
				"The doll wears the Guide's face, and it is warm. Whatever is in the dream is waiting for it.")
				.Need(1, "Guide Voodoo Doll", ItemID.GuideVoodooDoll);
			q.Step(QuestStage.PostSkeletron, true, "Defeat the Wall of Flesh",
				"Now I know what the wall is, and what I am to it. End it. I'll be... fine. Somebody always moves in.",
				"The Guide doesn't dream any more, and has written down everything the dreams taught.")
				.Kill(1, QuestData.Types(NPCID.WallofFlesh));

			q = New("nightshift", NPCID.Nurse, "The Nurse's Night Shift", ModContent.ItemType<Content.Quests.NursesKit>);
			q.Extra = () => (Main.hardMode ? ItemID.GreaterHealingPotion : ItemID.HealingPotion, 15);
			q.Step(QuestStage.Start, false, "Bring 10 Bottled Water and 5 Daybloom",
				"The night shift starts and the shelves are empty. Ten Bottled Water and five Daybloom, before somebody walks in bleeding.",
				"The shelves are full again, and the first quiet night went by. The Nurse doesn't trust quiet nights.")
				.Need(10, "Bottled Water", ItemID.BottledWater).Need(5, "Daybloom", ItemID.Daybloom);
			q.Step(QuestStage.PostEye, true, "Defeat 20 enemies during a Blood Moon",
				"Every Blood Moon my waiting room fills up. Stop twenty of them out there, so I don't have to stitch twenty in here.",
				"The waiting room stayed empty under a red moon. That has never happened before.")
				.Kill(20, (_, _) => true, KillRule.BloodMoon);
			q.Step(QuestStage.PostEvil, true, "Defeat 25 enemies without drinking a healing potion",
				"Last lesson: the best wound is the one you don't get. Twenty-five fights, no healing potions. Drinking one starts the count again.",
				"The shift is over. The Nurse says you'd make a decent medic, and packed you a kit to prove it.")
				.Kill(25, (_, _) => true, KillRule.NoPotion);

			q = New("colour", NPCID.DyeTrader, "The Perfect Colour", ModContent.ItemType<Content.Quests.PerfectDye>);
			q.RewardCount = 3;
			q.Extra = () => (ItemID.DyeTradersScimitar, 1);
			q.Step(QuestStage.Start, false, "Bring 3 Red Husks or 3 Cyan Husks",
				"I have searched forty years for the perfect colour. It begins with a beetle! Three Red Husks, or Cyan if the beetles are cold.",
				"The husks gave a fine shine, but the Dye Trader says a shine is only half a colour.")
				.Need(3, "Red Husks", ItemID.RedHusk).Or().Need(3, "Cyan Husks", ItemID.CyanHusk);
			q.Step(QuestStage.PostEye, true, "Bring 3 Violet Husks or 3 Purple Mucus",
				"Now depth! Violet from the jungle's beetles, or purple from the snails of the sea. Three. Do not wash them!",
				"Depth and shine, stirred for a day and a night. Only the light itself is still missing.")
				.Need(3, "Violet Husks", ItemID.VioletHusk).Or().Need(3, "Purple Mucus", ItemID.PurpleMucos);
			q.Step(QuestStage.Hardmode, true, "Defeat 20 Pixies",
				"The Hallow's little lights! That glow is what I have been missing. Twenty Pixies, and I'll catch the glow as it falls.",
				"The perfect colour exists. It turned out to be two colours, and the Dye Trader will not discuss it.")
				.Kill(20, QuestData.Types(NPCID.Pixie));

			q = New("masterpiece", NPCID.ArmsDealer, "The Arms Dealer's Special", ModContent.ItemType<Content.Quests.DealersSpecial>);
			q.Luck = () => (Main.rand.Next(Bullets), 200);
			q.ExtraText = () => "200 bullets of a random kind";
			q.LuckLine = "\"That's the top shelf stuff. Anyone asks, say you found it.\"";
			q.Step(QuestStage.PostEye, false, "Bring 10 Iron or Lead Bars and 100 Musket Balls",
				"I've had a gun in my head for years. Time to get it out. Ten bars for the frame, a hundred rounds for testing.",
				"The frame is cast. The first test took the shop's window with it.")
				.Need(10, "Iron or Lead Bars", ItemID.IronBar, ItemID.LeadBar).Need(100, "Musket Balls", ItemID.MusketBall);
			q.Step(QuestStage.PostEvil, true, "Defeat 40 enemies with a gun",
				"A gun like this wants a hand that knows guns. Show me forty kills with whatever you're carrying.",
				"Forty shots that counted. The Arms Dealer measured your grip and went back to the bench.")
				.Kill(40, (_, _) => true, KillRule.WithGun);
			q.Step(QuestStage.PostSkeletron, true, "Bring Illegal Gun Parts and 5 Hellstone Bars",
				"Last parts. The spring isn't legal and the barrel has to come out of the Underworld. Don't tell anyone which is which.",
				"Six chambers, and the sixth one kicks. The Arms Dealer calls it the Special and says it was always yours.")
				.Need(1, "Illegal Gun Parts", ItemID.IllegalGunParts).Need(5, "Hellstone Bars", ItemID.HellstoneBar);

			q = New("painting", NPCID.Painter, "The Missing Masterpiece", ModContent.ItemType<Content.Quests.MissingMasterpiece>);
			q.Extra = () => (ItemID.PainterPaintballGun, 1);
			q.Step(QuestStage.Start, false, "Bring 5 Blinkroot, 5 Waterleaf and 5 Daybloom",
				"My best painting was stolen, so I'll start it again. I need my pigments: Blinkroot, Waterleaf and Daybloom, five of each.",
				"The pigments are ground, but the Painter can't remember the view it was painted from.")
				.Need(5, "Blinkroot", ItemID.Blinkroot).Need(5, "Waterleaf", ItemID.Waterleaf).Need(5, "Daybloom", ItemID.Daybloom);
			q.Step(QuestStage.Start, true, "Visit a Marble Cave, a Granite Cave and a Glowing Mushroom biome",
				"White stone, black stone and a blue glow. I know I saw all three. Find them, and describe the light to me!",
				"White, black and blue: it came back. So did a memory of who bought the frame, a tailor with a curse.")
				.ReachBits(3, p => (p.ZoneMarble ? 1 : 0) | (p.ZoneGranite ? 2 : 0) | (p.ZoneGlowshroom ? 4 : 0));
			q.Step(QuestStage.PostSkeletron, true, "Defeat 30 enemies in the Dungeon",
				"It's in the Dungeon! Hanging there, in the damp! Clear thirty of them out and take it off that wall.",
				"The masterpiece is found, a little mouldy. The Painter prefers the new one and wants you to hang the old one.")
				.Kill(30, (_, p) => p.ZoneDungeon);

			q = New("round", NPCID.Golfer, "The Perfect Round", ModContent.ItemType<Content.Quests.NineIron>);
			q.Extra = () => (ItemID.LuckPotion, 5);
			q.ExtraText = () => QuestChain.Name(ItemID.LuckPotion, 5) + ", maybe Golf Cart Keys";
			q.Luck = () => Main.rand.NextFloat() < 0.1f ? (ItemID.GolfCart, 1) : (0, 0);
			q.Step(QuestStage.Start, false, "Defeat 15 enemies in the Snow biome",
				"I'm designing the perfect course. The front nine goes through the snow, and it's full of hazards. Fifteen, if you please.",
				"The front nine is open. The greens are white, which is confusing, but the Golfer likes it.")
				.Kill(15, (_, p) => p.ZoneSnow);
			q.Step(QuestStage.Start, true, "Defeat 25 enemies in the Jungle",
				"The back nine is all jungle. Beautiful rough, terrible wildlife. Twenty-five of them, off my fairway.",
				"The back nine is open too. Only one hole is left to place, and it has to be special.")
				.Kill(25, (_, p) => p.ZoneJungle);
			q.Step(QuestStage.PostEvil, true, "Reach Space and the Underworld",
				"The last hole: tee off in the sky, sink it in the Underworld. Walk it for me and tell me the par.",
				"The course is finished. Nobody can play it. The Golfer gave you the club that was used to test it.")
				.ReachBits(2, p => (p.ZoneSkyHeight ? 1 : 0) | (p.ZoneUnderworldHeight ? 2 : 0));

			q = New("owlet", NPCID.BestiaryGirl, "The Fallen Owlet", ModContent.ItemType<Content.Quests.OwletWhistle>);
			q.Bundle = Critters;
			q.ExtraText = () => "a few critters, maybe a gold one";
			q.Step(QuestStage.Start, false, "Bring 5 worms or grubs",
				"Look what fell out of a tree! It's so tiny, and so angry! Five worms or grubs, quick, before it eats my notebook.",
				"The owlet ate all five and then slept on the Zoologist's head.")
				.Need(5, "worms or grubs", ItemID.Worm, ItemID.Grubby, ItemID.Sluggy, ItemID.EnchantedNightcrawler);
			q.Step(QuestStage.Start, true, "Defeat 25 enemies on the surface at night",
				"It has to learn to fly at night, and the night is full of teeth. Twenty-five fewer would help a lot.",
				"The owlet flew one whole lap around the house, and landed in a flower pot.")
				.Kill(25, (_, p) => p.ZoneOverworldHeight, KillRule.Night);
			q.Step(QuestStage.PostEye, true, "Bring 10 Feathers and 20 Hay",
				"It's nearly ready to leave! I want to build it a proper nest first. Ten Feathers and twenty Hay.",
				"The nest was perfect. The owlet looked at it, looked at you, and made up its mind.")
				.Need(10, "Feathers", ItemID.Feather).Need(20, "Hay", ItemID.Hay);

			q = New("cask", NPCID.DD2Bartender, "The Last Cask of Etheria", ModContent.ItemType<Content.Quests.EtherianStein>);
			q.Extra = () => (ItemID.AleThrowingGlove, 1);
			q.Step(QuestStage.PostEvil, false, "Bring 5 Ale",
				"I brought one cask from home. One. Before I open it I need to remember how the good stuff tastes next to this. Five Ale.",
				"The Tavernkeep tasted all five, sighed, and put the last cask back under the counter.")
				.Need(5, "Ale", ItemID.Ale);
			q.Step(QuestStage.PostEvil, true, "Defeat 40 of the Old One's Army",
				"They burned the brewery it came from. Forty of the Old One's Army. Then we'll talk about opening it.",
				"Forty down. The Tavernkeep took out two mugs, and then the horns blew again.")
				.Kill(40, (n, _) => n != NPCID.DD2EterniaCrystal && QuestData.InSet(NPCID.Sets.BelongsToInvasionOldOnesArmy, n));
			q.Step(QuestStage.PostMech, true, "Defeat an Ogre of the Old One's Army",
				"An Ogre drank my brother's whole cellar. I want it to know who sent you.",
				"The last cask is open. One stein for the Tavernkeep, one for the brother, and one for you to keep.")
				.Kill(1, QuestData.Types(NPCID.DD2OgreT2, NPCID.DD2OgreT3));

			q = New("reforge", NPCID.GoblinTinkerer, "The Tinkerer's Last Reforge", ModContent.ItemType<Content.Quests.GoblinToolbelt>);
			q.Gems = 3;
			q.ExtraText = () => "3 random gems";
			q.Step(QuestStage.PostGoblins, false, "Bring 20 Iron or Lead Bars",
				"There is one tool I never got to work. My old warchief broke it over my head. Twenty bars, and I'll try again.",
				"The tool holds together, but it needs parts that only the army ever made.")
				.Need(20, "Iron or Lead Bars", ItemID.IronBar, ItemID.LeadBar);
			q.Step(QuestStage.PostGoblins, true, "Defeat 60 goblins",
				"The army carries the parts in its pockets and doesn't know what they are. Sixty goblins should do. Take a Battle Standard.",
				"The pockets were full of springs, screws and one very old sandwich. Only the heat is missing.")
				.Kill(60, (n, _) => QuestData.InSet(NPCID.Sets.BelongsToInvasionGoblinArmy, n));
			q.Step(QuestStage.Hardmode, true, "Defeat a Goblin Warlock",
				"Shadowflame. That's the heat it needs. A Goblin Warlock has it, and she won't lend it.",
				"The tool works. The Goblin Tinkerer hung it on a belt and swore never to overcharge you quite as much again.")
				.Kill(1, QuestData.Types(NPCID.GoblinSummoner));

			q = New("totem", NPCID.WitchDoctor, "The Silent Totem", ModContent.ItemType<Content.Quests.SilentTotem>);
			q.Extra = () => (Main.rand.Next(Flasks()), 20);
			q.ExtraText = () => "20 flasks of a random kind";
			q.Step(QuestStage.PostQueenBee, false, "Bring 10 Jungle Spores and 5 Vines",
				"A totem of my tribe has stopped speaking. First it must be bound and fed. Ten Jungle Spores, five Vines.",
				"The totem is bound and fed, and it hums at night. It does not yet speak.")
				.Need(10, "Jungle Spores", ItemID.JungleSpores).Need(5, "Vines", ItemID.Vine);
			q.Step(QuestStage.PostQueenBee, true, "Defeat 40 enemies in the Underground Jungle",
				"It hears too much noise. The deep jungle is shouting over it. Quiet forty voices down there.",
				"In the quiet, the totem said one word: the name of the temple.")
				.Kill(40, (_, p) => p.ZoneJungle && !p.ZoneOverworldHeight && !p.ZoneSkyHeight);
			q.Step(QuestStage.PostPlantera, true, "Defeat 25 enemies in the Jungle Temple",
				"It was carved there, before the Lihzahrds forgot us. Twenty-five of them, and its voice comes home.",
				"The totem spoke all night. In the morning it asked to go with you, and the Witch Doctor did not argue.")
				.Kill(25, QuestData.Types(NPCID.Lihzahrd, NPCID.LihzahrdCrawler, NPCID.FlyingSnake));

			q = New("machine", NPCID.Mechanic, "The Unfinished Machine", ModContent.ItemType<Content.Quests.MechanicsTurret>);
			q.Extra = () => (ItemID.CombatWrench, 1);
			q.Step(QuestStage.PostSkeletron, false, "Bring 50 Wire and 3 Switches or Levers",
				"I drew one machine down there that was just for me. Fifty Wire and three Switches or Levers, and I can start on it.",
				"The first half of the machine beeps when you walk past. The other half of the plans is missing.")
				.Need(50, "Wire", ItemID.Wire).Need(3, "Switches or Levers", ItemID.Switch, ItemID.Lever);
			q.Step(QuestStage.PostSkeletron, true, "Defeat 30 enemies in the Dungeon",
				"My other drawings are still in that cell, and those bones are sitting on them. Thirty, please. Loudly.",
				"The plans are back. In the margin somebody else had drawn three much bigger machines.")
				.Kill(30, (_, p) => p.ZoneDungeon);
			q.Step(QuestStage.PostMech, true, "Bring 15 Souls of Might, Sight or Fright",
				"They used my drawings for those monsters. Fine. I'll use their souls for mine. Fifteen, of any of the three.",
				"The machine is finished. It is small, it is stubborn, and it only shoots at things you don't like.")
				.Need(15, "Souls of Might, Sight or Fright", ItemID.SoulofMight, ItemID.SoulofSight, ItemID.SoulofFright);

			q = New("suit", NPCID.Clothier, "The Old Man's Curse", ModContent.ItemType<Content.Quests.ClothiersScarf>);
			q.Extra = () => (ItemID.RedHat, 1);
			q.Step(QuestStage.PostSkeletron, false, "Bring 10 Silk and 30 Cobwebs",
				"The curse is gone, but I still wake up cold. Ten Silk and thirty Cobwebs. My hands remember a pattern I never learned.",
				"The Clothier's hands knitted all night without being asked. It's going to be a scarf.")
				.Need(10, "Silk", ItemID.Silk).Need(30, "Cobwebs", ItemID.Cobweb);
			q.Step(QuestStage.PostSkeletron, true, "Defeat 5 Dark Casters",
				"It's their pattern. The Dark Casters wove it into me with the curse. Five of them, before I start on a hat.",
				"The hands are quiet now. The scarf is half done, and it no longer whispers.")
				.Kill(5, QuestData.Types(NPCID.DarkCaster));
			q.Step(QuestStage.PostSkeletron, true, "Bring 50 Bones and 1 Golden Key",
				"I'd like to finish it myself, awake. Bone for the needles, and a Golden Key, to lock the pattern away for good.",
				"The scarf is finished, and it belongs to nobody but you. The Dungeon doesn't seem to like it.")
				.Need(50, "Bones", ItemID.Bone).Need(1, "Golden Key", ItemID.GoldenKey);

			q = New("cut", NPCID.Stylist, "A Cut Above", ModContent.ItemType<Content.Quests.StylistsScissors>);
			q.Extra = () => (ItemID.StylistKilLaKillScissorsIWish, 1);
			q.Step(QuestStage.Start, false, "Bring 20 Cobwebs",
				"That spider cave ruined my hair and my best scissors. Let's start with the hair. Twenty Cobwebs for extensions, sweetie.",
				"The extensions look fabulous. The scissors are still down there, somewhere sticky.")
				.Need(20, "Cobwebs", ItemID.Cobweb);
			q.Step(QuestStage.PostEye, true, "Defeat 15 spiders in their caves",
				"My good scissors are in that web. Fifteen spiders ought to loosen it. Don't touch the walls, trust me.",
				"The scissors are back, blunt and full of web. They need an edge that no whetstone has.")
				.Kill(15, QuestData.Types(NPCID.WallCreeper, NPCID.WallCreeperWall, NPCID.BlackRecluse, NPCID.BlackRecluseWall));
			q.Step(QuestStage.Hardmode, true, "Bring 10 Spider Fangs",
				"The spiders got bigger, and so did their teeth. Ten Spider Fangs, and I'll have an edge that splits hairs.",
				"They cut like nothing else now. The Stylist kept the old pair for sentiment, and gave you the sharp one.")
				.Need(10, "Spider Fangs", ItemID.SpiderFang);

			q = New("party", NPCID.PartyGirl, "The Party of the Century", ModContent.ItemType<Content.Quests.ConfettiCannon>);
			q.Extra = () => (ItemID.PartyGirlGrenade, 40);
			q.Step(QuestStage.Start, false, "Bring 10 Fallen Stars and 20 Gel",
				"I'm throwing the party of the century! We need lights! Ten Fallen Stars, and twenty Gel to stick them up!",
				"The lights are up. Some of them are on fire, which the Party Girl says is even better.")
				.Need(10, "Fallen Stars", ItemID.FallenStar).Need(20, "Gel", ItemID.Gel);
			q.Step(QuestStage.PostEye, true, "Defeat 30 enemies at night",
				"People keep saying they can't come because of the monsters. Thirty fewer at night, and nobody has an excuse!",
				"Everybody said yes. Even the ones who weren't invited.")
				.Kill(30, (_, _) => true, KillRule.Night);
			q.Step(QuestStage.PostEvil, true, "Defeat 15 enemies during a Party",
				"It's happening! Wait for the balloons, then keep the crashers out. Fifteen! And have some cake!",
				"It really was the party of the century. The Party Girl is already planning the next one, and you're in charge of confetti.")
				.Kill(15, (_, _) => true, KillRule.Party);

			q = New("bill", NPCID.TaxCollector, "The Unpaid Bill", ModContent.ItemType<Content.Quests.TaxLedger>);
			q.Extra = () => (ItemID.TaxCollectorsStickOfDoom, 1);
			q.Step(QuestStage.Hardmode, false, "Bring 5 Gold Coins",
				"One bill in my book was never paid, and it is mine. Lend me five gold. I shall write it down. I write everything down.",
				"Five gold, written down twice. The debt is older than the Tax Collector, and it is owed below.")
				.Coins(50000);
			q.Step(QuestStage.Hardmode, true, "Defeat 40 enemies in the Underworld",
				"My creditors down there charge interest by the soul. Forty of them, and I'd call that a negotiation.",
				"The creditors agreed to a lower rate, being mostly dead. They still want it settled in gold.")
				.Kill(40, (_, p) => p.ZoneUnderworldHeight);
			q.Step(QuestStage.PostMech, true, "Bring 30 Gold Coins",
				"The last payment. Thirty gold, and I am a free man. You'll have something better than a receipt.",
				"Paid in full. The Tax Collector closed the book, smiled for the first time, and handed it to you.")
				.Coins(300000);

			q = New("captain", NPCID.Pirate, "The Captain's Lost Medal", ModContent.ItemType<Content.Quests.CaptainsMedallion>);
			q.Extra = () => (ItemID.Cannonball, 100);
			q.ExtraText = () => QuestChain.Name(ItemID.Cannonball, 100) + ", maybe a Pirate Map";
			q.Luck = () => Main.rand.NextFloat() < 0.15f ? (ItemID.PirateMap, 1) : (0, 0);
			q.Step(QuestStage.PostPirates, false, "Bring 10 Coral and 50 Rope",
				"Me medal went down with me ship, matey! To dive for her I'll need Rope, fifty of it, and ten Coral for luck.",
				"The dive found the ship and no medal. Somebody had been there first, and left a flag.")
				.Need(10, "Coral", ItemID.Coral).Need(50, "Rope", ItemID.Rope);
			q.Step(QuestStage.PostPirates, true, "Defeat 40 Pirate Invasion enemies",
				"Me own crew! They took it! Forty of the dogs, and one of 'em will talk. Buy yerself a Pirate Map, yarr.",
				"One of them talked. The medal hangs on the mast of a ship that flies.")
				.Kill(40, (n, _) => QuestData.InSet(NPCID.Sets.BelongsToInvasionPirate, n));
			q.Step(QuestStage.PostPirates, true, "Defeat the Flying Dutchman",
				"The Dutchman herself! Bring her down, and me medal with her!",
				"The medal is back. The Pirate looked at it for a long time, and said the sea picks its captains, not him.")
				.Kill(1, QuestData.Types(NPCID.PirateShip));

			q = New("flight", NPCID.Steampunker, "The First Clockwork Flight", ModContent.ItemType<Content.Quests.ClockworkBooster>);
			q.Extra = () => (ItemID.IvyGuitar, 1);
			q.Step(QuestStage.PostMech, false, "Bring 20 Cogs",
				"I'm going to fly, and not with feathers like some bird. Twenty Cogs for the drive. Yes, from my own shop. It's called economy.",
				"The drive turns. It also turned the workbench over.")
				.Need(20, "Cogs", ItemID.Cog);
			q.Step(QuestStage.PostMech, true, "Defeat 15 Harpies or Wyverns",
				"Test flight one ended in a Harpy. Clear the sky, fifteen of them, Wyverns too if they start it.",
				"Test flight two went very well, up to the point where it stopped.")
				.Kill(15, QuestData.Types(NPCID.Harpy, NPCID.WyvernHead));
			q.Step(QuestStage.PostPlantera, true, "Bring 20 Souls of Flight and 5 Hallowed Bars",
				"It needs a soul that wants to be up there, and a casing that lets it. Twenty Souls of Flight and five Hallowed Bars.",
				"Test flight three hasn't come down yet. The Steampunker had built a spare, and this one is yours.")
				.Need(20, "Souls of Flight", ItemID.SoulofFlight).Need(5, "Hallowed Bars", ItemID.HallowedBar);

			q = New("garden", NPCID.Truffle, "The Truffle's Secret Garden", ModContent.ItemType<Content.Quests.GlowcapCharm>);
			q.Extra = () => Main.rand.NextBool() ? (ItemID.MushroomGrassSeeds, 25) : (ItemID.GlowingMushroom, 50);
			q.ExtraText = () => "mushroom seeds or glowing mushrooms" + (NPC.downedPlantBoss ? ", maybe Shroomite Bars" : "");
			q.LuckLine = "\"Oh, and take these Shroomite Bars. I had a few just lying around.\"";
			q.Luck = () => NPC.downedPlantBoss && Main.rand.NextFloat() < 0.15f ? (ItemID.ShroomiteBar, 8) : (0, 0);
			q.Step(QuestStage.Hardmode, false, "Bring 50 Glowing Mushrooms",
				"Can you keep a secret? I'm growing a garden. Bring fifty Glowing Mushrooms. Gently! Some of them can hear you.",
				"The garden is planted. It glows at night, and everything that eats mushrooms can see it.")
				.Need(50, "Glowing Mushrooms", ItemID.GlowingMushroom);
			q.Step(QuestStage.Hardmode, true, "Defeat 40 enemies in a Glowing Mushroom biome",
				"They've found it! Forty of them, please, before they get to the little ones!",
				"The garden is safe and has started to hum. The Truffle says that's normal.")
				.Kill(40, (_, p) => p.ZoneGlowshroom);
			q.Step(QuestStage.PostMech, true, "Bring 10 Mushroom Grass Seeds and 1 Glowing Snail",
				"One more bed and it's done. Ten Mushroom Grass Seeds, and a Glowing Snail to look after it.",
				"The first cap of the new bed opened today. The Truffle picked it for you, and only cried a little.")
				.Need(10, "Mushroom Grass Seeds", ItemID.MushroomGrassSeeds).Need(1, "Glowing Snail", ItemID.GlowingSnail);

			q = New("signal", NPCID.Cyborg, "Signal Lost", ModContent.ItemType<Content.Quests.TargetingUplink>);
			q.Extra = () => (ItemID.RocketIII, 100);
			q.Step(QuestStage.PostPlantera, false, "Bring 10 Chlorophyte Bars",
				"I had an uplink once. Signal lost, 4,012 days. Ten Chlorophyte Bars to grow a new antenna.",
				"Antenna online. It receives one signal, and the signal is not from home.")
				.Need(10, "Chlorophyte Bars", ItemID.ChlorophyteBar);
			q.Step(QuestStage.PostGolem, true, "Defeat 30 Martian enemies",
				"Signal source: Martian. They are using my frequency. Remove thirty of them from it.",
				"The frequency is clearer. Behind the noise there is a voice, reading out coordinates.")
				.Kill(30, (n, _) => QuestData.InSet(NPCID.Sets.BelongsToInvasionMartianMadness, n));
			q.Step(QuestStage.PostGolem, true, "Defeat the Martian Saucer",
				"The jammer is the mothership. Bring it down and the line is open.",
				"Signal found. The voice said the Cyborg can stay as long as it likes, and that its friend should have the spare uplink.")
				.Kill(1, QuestData.Types(NPCID.MartianSaucerCore));

			q = New("naughty", NPCID.SantaClaus, "The Naughty List", ModContent.ItemType<Content.Quests.SackOfCoal>);
			q.Extra = () => (ItemID.Present, 10);
			q.Step(QuestStage.PostFrost, false, "Bring 10 Silk and 50 Wood",
				"Ho ho... no. The sack is torn and the toys are late. Ten Silk and fifty Wood, and we may still make it.",
				"The sack is patched. At the bottom lay a list, and it was the wrong list.")
				.Need(10, "Silk", ItemID.Silk).Need(50, "Wood", ItemID.Wood);
			q.Step(QuestStage.PostFrost, true, "Defeat 40 enemies in the Snow biome",
				"This is the naughty list, and it is all monsters! Forty of them live in the snow. You know what to do.",
				"Forty names crossed out. The last three were written in much bigger letters.")
				.Kill(40, (_, p) => p.ZoneSnow);
			q.Step(QuestStage.PostPlantera, true, "Defeat Everscream, Santa-NK1 or the Ice Queen",
				"A tree, a tank and a queen. That tank has my FACE. Any one of them. Call the Frost Moon.",
				"The list is finished. There was a lot of coal left over, and Santa thinks you will know who deserves it.")
				.Kill(1, QuestData.Types(NPCID.Everscream, NPCID.SantaNK1, NPCID.IceQueen));

			q = New("royal", NPCID.Princess, "The Royal Garden Party", ModContent.ItemType<Content.Quests.RoyalBlessing>);
			q.Extra = () => (ItemID.PrincessWeapon, 1);
			q.Step(QuestStage.PostPlantera, false, "Bring 10 Sunflowers and 1 Jungle Rose",
				"I'm having a garden party, and I haven't got a garden! Ten Sunflowers and one Jungle Rose, for the middle.",
				"The garden is lovely. Every guest has said so, and there is only one guest left to invite.")
				.Need(10, "Sunflowers", ItemID.Sunflower).Need(1, "Jungle Rose", ItemID.JungleRose);
			q.Step(QuestStage.PostPlantera, true, "Defeat 40 enemies in the Hallow",
				"She lives in the Hallow, and it isn't safe to post a letter there. Forty fewer unicorns, please. I'm sorry, unicorns.",
				"The letter was delivered. The answer came back burning, and it did not say yes.")
				.Kill(40, (_, p) => p.ZoneHallow);
			q.Step(QuestStage.PostPlantera, true, "Defeat the Empress of Light",
				"She called my garden small! An Empress may not speak to a Princess like that. Would you tell her, please?",
				"The Empress sent no flowers, so the Princess took some of her light and made it into something for you and your friends.")
				.Kill(1, QuestData.Types(NPCID.HallowBoss));

			q = New("road", NPCID.TravellingMerchant, "The Long Road Home", ModContent.ItemType<Content.Quests.TravellersStick>);
			q.Extra = () => (ItemID.PeddlersHat, 1);
			q.Step(QuestStage.Start, false, "Bring 5 Leather and 50 Rope",
				"I've been on the road so long I've forgotten which one leads home. New boots first. Five Leather, and fifty Rope for laces. Big boots.",
				"The boots are made. The Travelling Merchant set out for home, and was back within a week.")
				.Need(5, "Leather", ItemID.Leather).Need(50, "Rope", ItemID.Rope);
			q.Step(QuestStage.Start, true, "Reach a Floating Island",
				"From high enough up, I'd know my own chimney. Find an island in the sky and tell me what you see from the edge.",
				"You described a crooked chimney far to the east. The Travelling Merchant sat down for a while.")
				.Reach(p => p.ZoneSkyHeight && QuestData.NearTile(p, TileID.Sunplate, 10));
			q.Step(QuestStage.PostSkeletron, true, "Bring a Compass and a Depth Meter",
				"So it's still standing. Then I only need to know which way, and how far down the hill. A Compass and a Depth Meter.",
				"The Travelling Merchant got home, had supper, and left again. The old stick stays with you: the road is yours too.")
				.Need(1, "Compass", ItemID.Compass).Need(1, "Depth Meter", ItemID.DepthMeter);

			q = New("bone", new int[] { NPCID.TownCat, NPCID.TownDog, NPCID.TownBunny }, "The Buried Treasure", ModContent.ItemType<Content.Quests.OldCollar>);
			q.Extra = DugUp;
			q.ExtraText = () => "something they dug up";
			q.Step(QuestStage.Start, false, "Bring 5 fish of any kind",
				"The pet has something in its mouth and won't let go. It looks at you, then at the river. Five fish, any kind, might be a fair trade.",
				"The pet let go: half of an old collar, with a muddy paw print pointing down.")
				.Need(5, "fish", QuestData.Fish);
			q.Step(QuestStage.Start, true, "Reach the Cavern layer",
				"The pet scratches at the ground, stares at you, and scratches again. Something is a long way down there.",
				"Nothing but stone and dark, and a very old bone with tooth marks. The pet was delighted.")
				.Reach(p => p.ZoneRockLayerHeight);
			q.Step(QuestStage.PostSkeletron, true, "Bring 25 Bones",
				"The pet lays the old bone in front of you and sits down. It seems to think there should be more of them. Twenty-five would do.",
				"The pet buried every single one, and dug up the other half of the collar. It wants you to wear it.")
				.Need(25, "Bones", ItemID.Bone);

			q = New("crown", new int[] { NPCID.TownSlimeBlue, NPCID.TownSlimeGreen, NPCID.TownSlimeOld, NPCID.TownSlimePurple, NPCID.TownSlimeRainbow, NPCID.TownSlimeRed, NPCID.TownSlimeYellow, NPCID.TownSlimeCopper }, "The Slime Who Would Be King", ModContent.ItemType<Content.Quests.GelCushion>);
			q.Bundle = () => new[] { ((int)ItemID.Gel, 100), ((int)ItemID.PinkGel, 25) };
			q.ExtraText = () => $"{QuestChain.Name(ItemID.Gel, 100)}, {QuestChain.Name(ItemID.PinkGel, 25)}";
			q.Step(QuestStage.Start, false, "Bring 99 Gel",
				"The town slime has stacked three buckets on its head and looks at you proudly. Ninety-nine Gel would make it feel much bigger.",
				"The town slime is twice as tall now, and wobbles when it turns around.")
				.Need(99, "Gel", ItemID.Gel);
			q.Step(QuestStage.PostEye, true, "Defeat King Slime",
				"The town slime draws a crown in the dirt, and then a very big slime under it. Then it jumps on the drawing.",
				"The throne is empty. The town slime sat on it for a minute, and looked a little lonely.")
				.Kill(1, QuestData.Types(NPCID.KingSlime));
			q.Step(QuestStage.Hardmode, true, "Defeat Queen Slime",
				"The town slime hides behind you. Somebody has come about the throne, and she sparkles.",
				"The town slime has given up the crown. It kept the royal cushion, and then gave you that as well.")
				.Kill(1, QuestData.Types(NPCID.QueenSlimeBoss));

			foreach (var c in All)
				foreach (var step in c.Steps)
					QuestData.ById[step.Id] = step;
		}

		public static void Unload() => All.Clear();

		/// <summary>The Destroyer, Skeletron Prime, or the second of the Twins to fall.</summary>
		private static bool MechBoss(int n, Player _) => n switch
		{
			NPCID.TheDestroyer or NPCID.SkeletronPrime => true,
			NPCID.Retinazer => !NPC.AnyNPCs(NPCID.Spazmatism),
			NPCID.Spazmatism => !NPC.AnyNPCs(NPCID.Retinazer),
			_ => false,
		};

		public static string StageText(QuestStage s) => s switch
		{
			QuestStage.PostEye => "the Eye of Cthulhu is beaten",
			QuestStage.PostSkeletron => "Skeletron is beaten",
			QuestStage.PostQueenBee => "Queen Bee is beaten",
			QuestStage.PostGoblins => "a Goblin Army is beaten",
			QuestStage.PostPirates => "a Pirate Invasion is beaten",
			QuestStage.PostFrost => "the Frost Legion is beaten",
			QuestStage.PostMech => "a mechanical boss is beaten",
			QuestStage.PostEvil => "the Eater of Worlds or Brain of Cthulhu is beaten",
			QuestStage.Hardmode => "Hardmode begins",
			QuestStage.PostPlantera => "Plantera is beaten",
			QuestStage.PostGolem => "Golem is beaten",
			_ => "the world is ready",
		};
	}
}
