using System.Linq;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Quests
{
	/// <summary>
	/// Damar (26 Dec): a few quests from one NPC that tell a short story and end in a reward: the NPC's own drop, or for
	/// those without one, what Damar picked for them. No items made for the mod (Damar, 27 Dec). The next step is
	/// offered at the dawn after the last one is handed in, once its boss and level are reached. Once per character.
	/// </summary>
	public class QuestChain
	{
		public string Id, Title;
		public int[] Requesters;
		/// <summary>Who asks, as one type (all town pets count as one asker, and so do all town slimes).</summary>
		public int Asker => Requesters[0];
		public readonly List<QuestDef> Steps = new();
		/// <summary>What the NPC says when a step is handed in (told by a narrator for pets and slimes). Kept in the Journal.</summary>
		public readonly List<string> Story = new();
		/// <summary>Town pets and town slimes can't talk, so their story is told instead of quoted.</summary>
		public bool Narrated => NPCID.Sets.IsTownPet[Asker] || NPCID.Sets.IsTownSlime[Asker];
		/// <summary>A step's line as somebody else shows it: in quotes, unless a narrator tells it.</summary>
		public string Quoted(int step, string more = null)
		{
			string line = more == null ? Story[step] : $"{Story[step]} {more}";
			return Narrated ? line : $"\"{line}\"";
		}
		/// <summary>The NPC's own drop (or the Merchant's gold). Null when the reward is all in Extra, Luck, Gems or Bundle.</summary>
		public Func<int> Reward;
		public int RewardCount = 1;
		/// <summary>For a count that grows with the world (the Merchant's gold).</summary>
		public Func<int> CountNow;
		public int Count => CountNow?.Invoke() ?? RewardCount;
		/// <summary>What the Journal says was given, when the count could have changed since.</summary>
		public string JournalReward;
		/// <summary>Kills added to an ability's counter at the end (the Demolitionist's explosive kills).</summary>
		public string Counter;
		public int CounterAmount;

		/// <summary>What an NPC without a drop of their own gives, like the Nurse's potions (Damar, 26 Dec).</summary>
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
		/// <summary>The one fixed item, or null for the chains that have none.</summary>
		public string MainReward => Reward == null ? null : Name(Reward(), Count);
		public string RewardName => string.Join(", ", new[] { MainReward, ExtraText?.Invoke() ?? (Extra == null ? null : Name(Extra().Type, Extra().Count)) }.Where(t => t != null));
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

			var m = New("shipment", NPCID.Merchant, "The Merchant's Lost Shipment", () => ItemID.GoldCoin);
			// Damar, 27 Dec: plain gold, well over a normal quest's pay.
			m.CountNow = () => Main.hardMode ? 40 : 10;
			m.JournalReward = "a big bag of gold";
			m.Step(QuestStage.Start, false, "Bring 20 Silk",
				"I had a shipment coming in and it never showed up. I'll need new sacks if I ever find it. Can you bring me some silk?",
				"Good, that's the sacks done. The driver was last seen going into the desert, so that's where I'd look.")
				.Need(20, "Silk", ItemID.Silk);
			m.Step(QuestStage.Start, true, "Defeat 30 enemies in the Underground Desert",
				"They found the wagon next to a big hole in the desert. Go down there and kill whatever's eating my stock!",
				"Empty! Every crate! There was a note in one, though. Half of it went by boat, and the boat sank. Of course it did.")
				.Kill(30, (_, p) => p.ZoneUndergroundDesert);
			m.Step(QuestStage.Start, true, "Bring a treasure from a Water Chest",
				"Have a look in the chests on the sea floor. Boots, flippers, a trident, anything out of there is probably mine.",
				"That's the last of it! I'd given up on that lot. Here's some gold, and don't tell anyone I paid this much.")
				.Need(1, "Water Chest treasure", ItemID.WaterWalkingBoots, ItemID.BreathingReed, ItemID.Trident, ItemID.Flipper, ItemID.FloatingTube);

			var d = New("corruption", NPCID.Dryad, "The Dryad's Corruption", null);
			d.JournalReward = "Purification Powder";
			d.Extra = () => (ItemID.PurificationPowder, 50);
			d.LuckLine = "Oh, and have some Green Solution. The Steampunker came by and I've got extra.";
			d.Luck = () => NPC.AnyNPCs(NPCID.Steampunker) && Main.rand.NextFloat() < 1f / 3f ? (ItemID.GreenSolution, 50) : (0, 0);
			d.ExtraText = () => QuestChain.Name(ItemID.PurificationPowder, 50) + (NPC.AnyNPCs(NPCID.Steampunker) ? ", maybe Green Solution" : "");
			d.Step(QuestStage.Hardmode, false, "Bring 5 Cursed Flames or 5 Ichor",
				"I haven't felt right since the Wall fell, and my powder isn't helping. Bring me Cursed Flames or Ichor, so I can see what I'm dealing with.",
				"Ugh, it's the same stuff that's in me. I've made some medicine from it, but that only works until nightfall.")
				.Need(5, "Cursed Flames", ItemID.CursedFlame).Or().Need(5, "Ichor", ItemID.Ichor);
			d.Step(QuestStage.Hardmode, true, "Defeat 100 enemies in the Corruption or Crimson",
				"I can't hear anything over all the monsters in there. Kill as many as you can and I'll try to find out what's doing this.",
				"I can hear it now. It sounds like an engine. Who would put an engine in the ground?")
				.Kill(100, (_, p) => p.ZoneCorrupt || p.ZoneCrimson);
			d.Step(QuestStage.Hardmode, true, "Defeat a mechanical boss",
				"It's one of those big machines. The evil has been getting stronger ever since they turned up. Please break one for me.",
				"It's stopped. I feel like myself again! Take this powder, I won't need it now.")
				.Kill(1, MechBoss);

			var b = New("bigbang", NPCID.Demolitionist, "The Demolitionist's Big Bang", null);
			b.JournalReward = "sticky explosives";
			b.Counter = "explosiveKills";
			b.CounterAmount = 50;
			b.Extra = () => Main.hardMode ? (ItemID.StickyDynamite, 15) : (ItemID.StickyBomb, 30);
			b.Step(QuestStage.Start, false, "Bring 50 Gel and 20 Cobwebs",
				"I'm gonna make the biggest explosion ever! I've got the bombs, but I need gel to stick them together and cobwebs for the fuse!",
				"That's plenty! Well, no, but it's a start. Now where can I set it off without getting yelled at?")
				.Need(50, "Gel", ItemID.Gel).Need(20, "Cobwebs", ItemID.Cobweb);
			b.Step(QuestStage.PostEvil, true, "Reach the Underworld",
				"What's the Underworld like? If the ceiling's high enough I'll do it there. Go and have a look for me!",
				"Nobody lives there and it's already on fire? That's perfect! Why didn't I think of that?")
				.Reach(p => p.ZoneUnderworldHeight);
			b.Step(QuestStage.PostEvil, true, "Defeat 50 enemies with explosives",
				"You're helping me light it, so you'd better practice. Blow up fifty monsters and try to keep your eyebrows!",
				"Did you hear it?! I can't hear anything now! Here, these are the ones that didn't go off!")
				.Kill(50, (_, _) => true, KillRule.WithExplosive);

			var w = New("tome", NPCID.Wizard, "The Wizard's Lost Tome", null);
			w.JournalReward = "mana potions";
			w.Extra = () => (Main.hardMode ? ItemID.GreaterManaPotion : ItemID.ManaPotion, 15);
			w.Step(QuestStage.PostPlantera, false, "Bring 10 Ectoplasm",
				"I wrote a spell book once and I've no idea where I put it. Ghosts are good at finding things. Get me some Ectoplasm and I'll ask one.",
				"It says a man in a robe took it into the Dungeon. I thought that was me, but no, I checked.")
				.Need(10, "Ectoplasm", ItemID.Ectoplasm);
			w.Step(QuestStage.PostPlantera, true, "Defeat 3 Necromancers",
				"The Necromancers have got it! I bet they're folding the corners down. Go and get it back off them.",
				"They only had a few pages. The rest went to that fellow in the hood, the one who's always chanting outside.")
				.Kill(3, (n, _) => n is NPCID.Necromancer or NPCID.NecromancerArmored);
			w.Step(QuestStage.PostGolem, true, "Defeat the Lunatic Cultist",
				"That's my book he's chanting from! You'd better stop him. I never did find out what the last spell does.",
				"Ooh, what a nice book. Who wrote it? Me? Well, there you go. Have some mana potions.")
				.Kill(1, (n, _) => n == NPCID.CultistBoss);

			QuestChain q;
			// ---------- The other 24 (Damar, 26 Dec: "all of them") ----------

			q = New("dream", NPCID.Guide, "The Guide's Bad Dream", () => ItemID.GreenCap);
			q.Step(QuestStage.PostEvil, false, "Bring 5 Fallen Stars and 5 Moonglow",
				"I had that nightmare again. It's really hot, and there's this wall with a mouth. Can you get me stars and Moonglow? I just want one good night.",
				"I slept, but it was the same dream. This time somebody was holding a doll and I think it was me.")
				.Need(5, "Fallen Stars", ItemID.FallenStar).Need(5, "Moonglow", ItemID.Moonglow);
			q.Step(QuestStage.PostEvil, true, "Bring a Guide Voodoo Doll",
				"So the doll's real. The demons in the Underworld have got it, and it looks just like me! Can you get it? And please, please don't drop it in the lava.",
				"Yep, that's my face. They even got the hair right. It's warm, too, and I don't like that at all. I think I know what the wall is now.")
				.Need(1, "Guide Voodoo Doll", ItemID.GuideVoodooDoll);
			q.Step(QuestStage.PostSkeletron, true, "Defeat the Wall of Flesh",
				"Okay, so the wall's real, and it only turns up if I die. I know! You've got to do it anyway. Somebody else will move in, they always do.",
				"Guess what I dreamt about? Being late for something! It was great. Here, have my hat, I've got another one.")
				.Kill(1, QuestData.Types(NPCID.WallofFlesh));

			q = New("nightshift", NPCID.Nurse, "The Patient Who Got Up", null);
			q.JournalReward = "healing potions";
			q.Extra = () => (Main.hardMode ? ItemID.GreaterHealingPotion : ItemID.HealingPotion, 15);
			q.Step(QuestStage.Start, false, "Defeat 15 Zombies",
				"A patient of mine died last night. This morning his bed's empty and the window's open. Go and check the zombies for me, will you?",
				"One of them had my bandage on? Then it's him. But he was dead, I checked! Nobody with a bite is leaving here until I work this out.")
				.Kill(15, (n, _) => NPCID.Sets.Zombies[n]);
			q.Step(QuestStage.PostEye, true, "Defeat 20 enemies during a Blood Moon",
				"Two more of them got up last night, and they won't stop staring at the moon. If it turns red they'll all go at once. Keep the monsters off us!",
				"They all lay back down at sunrise. It's something in their blood. So why haven't you caught it? You get bitten every day.")
				.Kill(20, (_, _) => true, KillRule.BloodMoon);
			q.Step(QuestStage.PostEvil, true, "Defeat 25 enemies without drinking a healing potion",
				"It's your blood, it kills the stuff! I need some for a cure, straight after a fight. No healing potions, though. Drink one and you start again.",
				"It worked! He sat up and asked where his trousers were. They're all going home. Here, have some potions, you're allowed them again.")
				.Kill(25, (_, _) => true, KillRule.NoPotion);

			q = New("colour", NPCID.DyeTrader, "The Perfect Colour", () => ItemID.DyeTradersScimitar);
			q.Step(QuestStage.Start, false, "Bring 3 Red Husks or 3 Cyan Husks",
				"Forty years I have looked for the perfect colour! I think it starts with beetles. Bring me red husks, or cyan if you are up north.",
				"Yes, yes, very shiny! But I look at it and I feel nothing. It needs something darker.")
				.Need(3, "Red Husks", ItemID.RedHusk).Or().Need(3, "Cyan Husks", ItemID.CyanHusk);
			q.Step(QuestStage.PostEye, true, "Bring 3 Violet Husks or 3 Purple Mucus",
				"Now I need purple. The jungle beetles have it, and the sea snails too. Do not wash them, you will ruin it!",
				"Oh, this is close. I did not sleep, I only looked at it. But it does not glow, and it must glow!")
				.Need(3, "Violet Husks", ItemID.VioletHusk).Or().Need(3, "Purple Mucus", ItemID.PurpleMucos);
			q.Step(QuestStage.Hardmode, true, "Defeat 20 Pixies",
				"Pixies! They glow, so I will use Pixies. Go and catch me what falls off them.",
				"I have it! No, you may not see it. But you were a great help, my friend, so take my scimitar.")
				.Kill(20, QuestData.Types(NPCID.Pixie));

			q = New("masterpiece", NPCID.ArmsDealer, "The Arms Dealer's Special", null);
			q.JournalReward = "top shelf bullets";
			q.Luck = () => (Main.rand.Next(Bullets), 200);
			q.ExtraText = () => "200 bullets of a random kind";
			q.LuckLine = "That's the top shelf stuff. Anyone asks, say you found it.";
			q.Step(QuestStage.PostEye, false, "Bring 10 Iron or Lead Bars and 5 Demonite or Crimtane Bars",
				"I've been wanting to build my own gun for years. I've got the bullets. Get me some iron, and a few of those evil bars for the barrel.",
				"It shoots. It also took out my window, so it's not done yet.")
				.Need(10, "Iron or Lead Bars", ItemID.IronBar, ItemID.LeadBar).Need(5, "Demonite or Crimtane Bars", ItemID.DemoniteBar, ItemID.CrimtaneBar);
			q.Step(QuestStage.PostEvil, true, "Defeat 40 enemies with a gun",
				"I need to know how it should sit in your hand. Go use a gun on forty of them and I'll look at your grip after.",
				"You hold it too tight, but I can work with that. Give me a day.")
				.Kill(40, (_, _) => true, KillRule.WithGun);
			q.Step(QuestStage.PostSkeletron, true, "Bring 30 Bones and 5 Hellstone Bars",
				"Just two more things. I want bone for the grip, and Hellstone so the barrel doesn't melt. The last one did.",
				"She's done, and she kicks like a mule. I'm keeping her, so I'll pay you in bullets.")
				.Need(30, "Bones", ItemID.Bone).Need(5, "Hellstone Bars", ItemID.HellstoneBar);

			q = New("painting", NPCID.Painter, "The Missing Masterpiece", () => ItemID.PainterPaintballGun);
			q.Step(QuestStage.Start, false, "Bring 5 Blinkroot, 5 Waterleaf and 5 Daybloom",
				"Somebody stole my best painting! I'll just have to do it again. Can you get me Blinkroot, Waterleaf and Daybloom for the paint?",
				"The paint's perfect. Now I just have to remember what it was a painting of.")
				.Need(5, "Blinkroot", ItemID.Blinkroot).Need(5, "Waterleaf", ItemID.Waterleaf).Need(5, "Daybloom", ItemID.Daybloom);
			q.Step(QuestStage.Start, true, "Visit a Marble Cave, a Granite Cave and a Glowing Mushroom biome",
				"There was white rock in it, and black rock, and something blue that glowed. Can you go and find those places and tell me how they look?",
				"Yes, that's it! And I remember the man who bought the frame. A tailor, and he looked cursed. I should've asked for his name.")
				.ReachBits(3, p => (p.ZoneMarble ? 1 : 0) | (p.ZoneGranite ? 2 : 0) | (p.ZoneGlowshroom ? 4 : 0));
			q.Step(QuestStage.PostSkeletron, true, "Defeat 30 enemies in the Dungeon",
				"It's in the Dungeon! It'll be getting all damp down there. Clear out some skeletons and get it back for me, please!",
				"There it is! It's gone a bit mouldy, but I sort of like it. Take my paintball gun and go make your own.")
				.Kill(30, (_, p) => p.ZoneDungeon);

			q = New("round", NPCID.Golfer, "The Perfect Round", null);
			q.JournalReward = "Luck Potions";
			q.Extra = () => (ItemID.LuckPotion, 5);
			q.ExtraText = () => QuestChain.Name(ItemID.LuckPotion, 5) + ", maybe Golf Cart Keys";
			q.Luck = () => Main.rand.NextFloat() < 0.1f ? (ItemID.GolfCart, 1) : (0, 0);
			q.Step(QuestStage.Start, false, "Defeat 15 enemies in the Snow biome",
				"I'm building a golf course. The first nine holes are in the snow, but something growls at me when I putt. Could you sort that out?",
				"Lovely, nine holes done. I should've thought about white balls in the snow, but it's too late now.")
				.Kill(15, (_, p) => p.ZoneSnow);
			q.Step(QuestStage.Start, true, "Defeat 25 enemies in the Jungle",
				"The other nine are in the jungle. I went to measure it and a plant tried to eat my tape. Clear some of it out, please.",
				"That's seventeen holes you can play and one I haven't built. I've got an idea for that one.")
				.Kill(25, (_, p) => p.ZoneJungle);
			q.Step(QuestStage.PostEvil, true, "Reach Space and the Underworld",
				"You tee off in space and the hole's in the Underworld. Could you walk it for me? I need to know what par is.",
				"You walked all that? Then it's par nine hundred. Take these Luck Potions, you'd need them to play it.")
				.ReachBits(2, p => (p.ZoneSkyHeight ? 1 : 0) | (p.ZoneUnderworldHeight ? 2 : 0));

			q = New("owlet", NPCID.BestiaryGirl, "The Fallen Owlet", null);
			q.JournalReward = "a few critters";
			q.Bundle = Critters;
			q.ExtraText = () => "a few critters, maybe a gold one";
			q.Step(QuestStage.Start, false, "Bring 5 worms or grubs",
				"Oh my gosh, look! A baby owl fell out of a tree and it's so mad! Quick, it needs worms!",
				"It ate every single one and fell asleep on my head! I can't move! I don't want to move!")
				.Need(5, "worms or grubs", ItemID.Worm, ItemID.Grubby, ItemID.Sluggy, ItemID.EnchantedNightcrawler);
			q.Step(QuestStage.Start, true, "Defeat 25 enemies on the surface at night",
				"It has to learn to fly, but it's not safe out there at night! Can you get rid of some of the monsters first?",
				"It flew! It went right around the house and crashed into my flower pot. I'm so proud!")
				.Kill(25, (_, p) => p.ZoneOverworldHeight, KillRule.Night);
			q.Step(QuestStage.PostEye, true, "Bring 10 Feathers and 20 Hay",
				"It's almost big enough to leave! I'm going to make it a really good nest first. Can you get me feathers and hay?",
				"It moved right in! I cried a bit. Hey, can you take some of these guys? I'm kind of out of room.")
				.Need(10, "Feathers", ItemID.Feather).Need(20, "Hay", ItemID.Hay);

			q = New("cask", NPCID.DD2Bartender, "The Last Cask of Etheria", () => ItemID.AleThrowingGlove);
			q.Step(QuestStage.PostEvil, false, "Bring 5 Cooked Fish or 5 Bowls of Soup",
				"I've got one cask left from back home, and I'm not opening it on an empty stomach. Bring me something hot to go with it.",
				"That was good! I've eaten all of it, though, so now there's nothing to go with the cask. It stays shut.")
				.Need(5, "Cooked Fish", ItemID.CookedFish).Or().Need(5, "Bowls of Soup", ItemID.BowlofSoup);
			q.Step(QuestStage.PostEvil, true, "Defeat 40 of the Old One's Army",
				"The Old One's Army burned the brewery down. I knew the people there. Go and kill forty of them, then we'll talk about a drink.",
				"That's for the brewery. I had the mugs out and everything, and then the horns started again.")
				.Kill(40, (n, _) => n != NPCID.DD2EterniaCrystal && QuestData.InSet(NPCID.Sets.BelongsToInvasionOldOnesArmy, n));
			q.Step(QuestStage.PostMech, true, "Defeat an Ogre of the Old One's Army",
				"An Ogre got into my brother's cellar and drank it dry. Find me one. I don't care if it's the same one.",
				"Right, that calls for a drink. It's even better than I remember. Take the Ale Tosser, and don't use it in here.")
				.Kill(1, QuestData.Types(NPCID.DD2OgreT2, NPCID.DD2OgreT3));

			q = New("reforge", NPCID.GoblinTinkerer, "The Tinkerer's Last Reforge", null);
			q.JournalReward = "3 gems";
			q.Gems = 3;
			q.ExtraText = () => "3 random gems";
			q.Step(QuestStage.PostGoblins, false, "Bring 20 Iron or Lead Bars",
				"I've got a tool I never finished. The warchief broke it over my head. Can you get me some bars so I can try again?",
				"It holds together now! It doesn't do anything yet. I need some goblin parts, and I left without packing.")
				.Need(20, "Iron or Lead Bars", ItemID.IronBar, ItemID.LeadBar);
			q.Step(QuestStage.PostGoblins, true, "Defeat 60 goblins",
				"Goblin soldiers keep all sorts in their pockets. Get a Battle Standard, fight the army, and bring me whatever falls out.",
				"Springs, screws and half a sandwich. I'm keeping the sandwich. Now I need something really hot.")
				.Kill(60, (n, _) => QuestData.InSet(NPCID.Sets.BelongsToInvasionGoblinArmy, n));
			q.Step(QuestStage.Hardmode, true, "Defeat a Goblin Warlock",
				"Normal fire won't do it. I need Shadowflame, and only the warlocks have that. Good luck asking for it.",
				"It works! I can't tell you what it does, because you'd laugh. Here, I had some gems left over.")
				.Kill(1, QuestData.Types(NPCID.GoblinSummoner));

			q = New("totem", NPCID.WitchDoctor, "The Silent Totem", null);
			q.JournalReward = "flasks";
			q.Extra = () => (Main.rand.Next(Flasks()), 20);
			q.ExtraText = () => "20 flasks of a random kind";
			q.Step(QuestStage.PostQueenBee, false, "Bring 10 Jungle Spores and 5 Vines",
				"One of my totems has stopped talking. It may be hungry. Bring jungle spores to feed it, and vines so it does not fall over.",
				"It has eaten. Now it hums at night, and I cannot sleep.")
				.Need(10, "Jungle Spores", ItemID.JungleSpores).Need(5, "Vines", ItemID.Vine);
			q.Step(QuestStage.PostQueenBee, true, "Defeat 40 enemies in the Underground Jungle",
				"It says the jungle is too loud. I agree with it. Go down there and make it quiet.",
				"It spoke! It said one word, and the word was temple. I had hoped for more than that.")
				.Kill(40, (_, p) => p.ZoneJungle && !p.ZoneOverworldHeight && !p.ZoneSkyHeight);
			q.Step(QuestStage.PostPlantera, true, "Defeat 25 enemies in the Jungle Temple",
				"The totem was carved in the temple, and the Lihzahrds do not want it back. Go and change their minds.",
				"Now it will not stop talking. It told me how to mix these flasks. Please take them. Take the totem too, if you like. I am joking.")
				.Kill(25, QuestData.Types(NPCID.Lihzahrd, NPCID.LihzahrdCrawler, NPCID.FlyingSnake));

			q = New("machine", NPCID.Mechanic, "The Unfinished Machine", () => ItemID.CombatWrench);
			q.Step(QuestStage.PostSkeletron, false, "Bring 10 Copper or Tin Bars and 5 Meteorite Bars",
				"When I was locked up I designed something just for me. I've got the wire, but I need some copper and a bit of that space metal.",
				"It beeps when you walk past! It's not supposed to do that. I need the rest of my plans.")
				.Need(10, "Copper or Tin Bars", ItemID.CopperBar, ItemID.TinBar).Need(5, "Meteorite Bars", ItemID.MeteoriteBar);
			q.Step(QuestStage.PostSkeletron, true, "Defeat 30 enemies in the Dungeon",
				"I left my plans in the cell and I don't want to go back there. Could you clear out some of the skeletons and grab them?",
				"You found them! Somebody's drawn on the back, though. It's three huge machines. Oh no. I think I helped with those.")
				.Kill(30, (_, p) => p.ZoneDungeon);
			q.Step(QuestStage.PostMech, true, "Bring 15 Souls of Might, Sight or Fright",
				"They used my drawings to build those things. So I'm going to use their souls to run mine. Get me fifteen, any kind.",
				"It's finished! It makes toast. Don't laugh, I waited years for this. Here, you can have my wrench.")
				.Need(15, "Souls of Might, Sight or Fright", ItemID.SoulofMight, ItemID.SoulofSight, ItemID.SoulofFright);

			q = New("suit", NPCID.Clothier, "The Old Man's Curse", () => ItemID.RedHat);
			q.Step(QuestStage.PostSkeletron, false, "Bring 10 Silk and 30 Cobwebs",
				"I still wake up cold, even now the curse is gone. Bring me some silk and cobwebs. My hands want to make something and I don't know what.",
				"I woke up and I'd been knitting. I don't know how to knit. I think it's a hat.")
				.Need(10, "Silk", ItemID.Silk).Need(30, "Cobwebs", ItemID.Cobweb);
			q.Step(QuestStage.PostSkeletron, true, "Defeat 5 Dark Casters",
				"It's the Dark Casters. They put this pattern in my head along with the curse. Get rid of a few before I finish the thing.",
				"My hands stopped this morning. I've got half a hat, and it's stopped whispering.")
				.Kill(5, QuestData.Types(NPCID.DarkCaster));
			q.Step(QuestStage.PostSkeletron, true, "Bring 50 Bones and 1 Golden Key",
				"I want to finish it myself this time. I need bones for needles, and a Golden Key to lock the pattern away after.",
				"There, all done, and I was awake for all of it. You have it. I don't want to see it again.")
				.Need(50, "Bones", ItemID.Bone).Need(1, "Golden Key", ItemID.GoldenKey);

			q = New("cut", NPCID.Stylist, "A Cut Above", () => ItemID.StylistKilLaKillScissorsIWish);
			q.Step(QuestStage.Start, false, "Bring 20 Cobwebs",
				"Hon, look at my hair. That spider cave wrecked it! Get me some cobwebs and I'll make extensions. Yes, really.",
				"Don't I look amazing? You can hardly tell what it's made of. Now I want my scissors back.")
				.Need(20, "Cobwebs", ItemID.Cobweb);
			q.Step(QuestStage.PostEye, true, "Defeat 15 spiders in their caves",
				"I dropped my best scissors in that cave. Kill some spiders and grab them for me, and don't touch the walls. I mean it.",
				"Oh, my poor babies. They're all sticky, and they couldn't cut butter. I need something to sharpen them with.")
				.Kill(15, QuestData.Types(NPCID.WallCreeper, NPCID.WallCreeperWall, NPCID.BlackRecluse, NPCID.BlackRecluseWall));
			q.Step(QuestStage.Hardmode, true, "Bring 10 Spider Fangs",
				"You know what's really sharp? Spider teeth. Bring me ten of those fangs and I'll fix these right up.",
				"Look at that edge! I bought new ones while I was waiting, though, so you have these.")
				.Need(10, "Spider Fangs", ItemID.SpiderFang);

			q = New("party", NPCID.PartyGirl, "The Party of the Century", () => ItemID.PartyGirlGrenade);
			q.RewardCount = 40;
			q.Step(QuestStage.Start, false, "Bring 10 Fallen Stars and 20 Gel",
				"I'm throwing the biggest party ever! I need lights! Get me some stars, and gel to stick them up with!",
				"They look so good! One of them's on fire! Leave it, I like it!")
				.Need(10, "Fallen Stars", ItemID.FallenStar).Need(20, "Gel", ItemID.Gel);
			q.Step(QuestStage.PostEye, true, "Defeat 30 enemies at night",
				"Everyone says they can't come because of the monsters! Can you get rid of some? Then they have to come!",
				"Everyone's coming! Even people I didn't ask! I don't know who some of them are!")
				.Kill(30, (_, _) => true, KillRule.Night);
			q.Step(QuestStage.PostEvil, true, "Defeat 15 enemies during a Party",
				"Okay, when the balloons are up it's started! Keep the monsters out, and save me some cake!",
				"Best party ever! I've got loads of Happy Grenades left over, so you can have them! Don't open them inside!")
				.Kill(15, (_, _) => true, KillRule.Party);

			q = New("bill", NPCID.TaxCollector, "The Unpaid Bill", () => ItemID.TaxCollectorsStickOfDoom);
			q.Step(QuestStage.Hardmode, false, "Bring 5 Gold Coins",
				"There's one bill in my book that nobody's paid, and it's mine. Don't you dare tell anyone. Lend me five gold.",
				"I've written that down. I'm still not saying who I owe. All right, it's demons.")
				.Coins(50000);
			q.Step(QuestStage.Hardmode, true, "Defeat 40 enemies in the Underworld",
				"They've put the interest up again. Go down to the Underworld and get rid of some of them. That's how I'd do it, if I had the knees.",
				"Ha! They've taken a bit off the bill. It's amazing how reasonable people get. They still want paying, mind.")
				.Kill(40, (_, p) => p.ZoneUnderworldHeight);
			q.Step(QuestStage.PostMech, true, "Bring 30 Gold Coins",
				"Thirty gold clears it. Yes, I'm asking you. Who else would lend me money?",
				"Paid! I don't owe anybody a penny. Take my cane, I've got a spring in my step. It won't last.")
				.Coins(300000);

			q = New("captain", NPCID.Pirate, "The Captain's Lost Medal", null);
			q.JournalReward = "100 Cannonballs";
			q.Extra = () => (ItemID.Cannonball, 100);
			q.ExtraText = () => QuestChain.Name(ItemID.Cannonball, 100) + ", maybe a Pirate Map";
			q.Luck = () => Main.rand.NextFloat() < 0.15f ? (ItemID.PirateMap, 1) : (0, 0);
			q.Step(QuestStage.PostPirates, false, "Bring 10 Coral and 50 Rope",
				"Me medal went down with me ship! I'm goin' in after it. Fetch me some rope, and coral for luck!",
				"I found the ship, but no medal! Some dog got there first and left his flag. I know that flag, too.")
				.Need(10, "Coral", ItemID.Coral).Need(50, "Rope", ItemID.Rope);
			q.Step(QuestStage.PostPirates, true, "Defeat 40 Pirate Invasion enemies",
				"It was me own crew! Get a Pirate Map, bring 'em here, and hit 'em till one of 'em talks!",
				"One of 'em talked! It's hangin' on the mast of the Flyin' Dutchman. They nailed it up there to spite me!")
				.Kill(40, (n, _) => QuestData.InSet(NPCID.Sets.BelongsToInvasionPirate, n));
			q.Step(QuestStage.PostPirates, true, "Defeat the Flying Dutchman",
				"Go get the Dutchman! Bring her down, and mind me medal when she lands!",
				"Look at her shine! I ain't takin' it off, not even in the bath. Have the Dutchman's cannonballs, she won't be needin' 'em!")
				.Kill(1, QuestData.Types(NPCID.PirateShip));

			q = New("flight", NPCID.Steampunker, "The First Clockwork Flight", () => ItemID.IvyGuitar);
			q.Step(QuestStage.PostMech, false, "Bring 20 Cogs",
				"I'm building a flying machine, and I need twenty cogs. Yes, you can buy them from me. That's how I'm paying for it.",
				"The engine runs! It ran right off the bench, but it runs.")
				.Need(20, "Cogs", ItemID.Cog);
			q.Step(QuestStage.PostMech, true, "Defeat 15 Harpies or Wyverns",
				"I took it up and hit a harpy. She hit me first, actually. Can you clear some of them out before I try again?",
				"It flew for nearly a minute that time. Then it stopped, and I was still up there.")
				.Kill(15, QuestData.Types(NPCID.Harpy, NPCID.WyvernHead));
			q.Step(QuestStage.PostPlantera, true, "Bring 20 Souls of Flight and 5 Hallowed Bars",
				"I need it to stay up on its own. Get me some Souls of Flight, and Hallowed Bars for the casing.",
				"It's still up! I wasn't in it, but it's still up. Have my guitar, I'm going to go and find it.")
				.Need(20, "Souls of Flight", ItemID.SoulofFlight).Need(5, "Hallowed Bars", ItemID.HallowedBar);

			q = New("garden", NPCID.Truffle, "The Truffle's Secret Garden", null);
			q.JournalReward = "a share of the garden";
			q.Extra = () => Main.rand.NextBool() ? (ItemID.MushroomGrassSeeds, 25) : (ItemID.GlowingMushroom, 50);
			q.ExtraText = () => "mushroom seeds or glowing mushrooms" + (NPC.downedPlantBoss ? ", maybe Shroomite Bars" : "");
			q.LuckLine = "Oh, and take these Shroomite Bars. I had a few just lying around.";
			q.Luck = () => NPC.downedPlantBoss && Main.rand.NextFloat() < 0.15f ? (ItemID.ShroomiteBar, 8) : (0, 0);
			q.Step(QuestStage.Hardmode, false, "Bring 50 Glowing Mushrooms",
				"Can you keep a secret? I'm planting a garden. I need Glowing Mushrooms, but don't squeeze them, they don't like it.",
				"They're all in! They glow really brightly at night. I didn't think about that. Anyone can see them!")
				.Need(50, "Glowing Mushrooms", ItemID.GlowingMushroom);
			q.Step(QuestStage.Hardmode, true, "Defeat 40 enemies in a Glowing Mushroom biome",
				"Something's found my garden! Please get them out before they reach the little ones!",
				"Thank you, thank you! They're all okay. They've started humming, and I think that means they're happy.")
				.Kill(40, (_, p) => p.ZoneGlowshroom);
			q.Step(QuestStage.PostMech, true, "Bring 10 Mushroom Grass Seeds and 1 Glowing Snail",
				"I've got room for one more bed. Can you find me some mushroom seeds? And a glowing snail, to keep them company.",
				"It's finished! I'm not crying, I'm just damp. Here, this is your share.")
				.Need(10, "Mushroom Grass Seeds", ItemID.MushroomGrassSeeds).Need(1, "Glowing Snail", ItemID.GlowingSnail);

			q = New("signal", NPCID.Cyborg, "Signal Lost", null);
			q.JournalReward = "100 rockets";
			q.Extra = () => (ItemID.RocketIII, 100);
			q.Step(QuestStage.PostPlantera, false, "Bring 10 Chlorophyte Bars",
				"I lost contact with home 4,012 days ago. I'd like to try again. Get me some Chlorophyte Bars and I'll grow an antenna.",
				"It works, I'm picking something up. It isn't home, though. They're being quite rude.")
				.Need(10, "Chlorophyte Bars", ItemID.ChlorophyteBar);
			q.Step(QuestStage.PostGolem, true, "Defeat 30 Martian enemies",
				"It's Martians, and they're on my channel. Shoot thirty of them and I'll see if the line clears up.",
				"That's better. There's a voice behind the noise now. It's just reading out numbers.")
				.Kill(30, (n, _) => QuestData.InSet(NPCID.Sets.BelongsToInvasionMartianMadness, n));
			q.Step(QuestStage.PostGolem, true, "Defeat the Martian Saucer",
				"The big saucer is blocking the signal. Shoot it down and I can call home.",
				"I got through! They said I can stay as long as I like. I'd packed and everything. You have the rockets.")
				.Kill(1, QuestData.Types(NPCID.MartianSaucerCore));

			q = New("naughty", NPCID.SantaClaus, "The Naughty List", null);
			q.JournalReward = "10 Presents";
			q.Extra = () => (ItemID.Present, 10);
			q.Step(QuestStage.PostFrost, false, "Bring 10 Silk and 50 Wood",
				"Ho ho... no. My sack's split and I'm behind on the toys. Could you bring me some silk, and a bit of wood?",
				"Good as new! I found a list at the bottom, but it's not the nice one.")
				.Need(10, "Silk", ItemID.Silk).Need(50, "Wood", ItemID.Wood);
			q.Step(QuestStage.PostFrost, true, "Defeat 40 enemies in the Snow biome",
				"It's the naughty list, and there's nobody on it but monsters. A lot of them live in the snow. No presents for that lot!",
				"That's forty crossed off! There are three names left, and somebody's written them very big.")
				.Kill(40, (_, p) => p.ZoneSnow);
			q.Step(QuestStage.PostPlantera, true, "Defeat Everscream, Santa-NK1 or the Ice Queen",
				"It's a tree, a queen, and a tank with my face on it! Use a Naughty Present and get me any one of them.",
				"That's the list done! I checked the other one too, and you're on it. Merry Christmas!")
				.Kill(1, QuestData.Types(NPCID.Everscream, NPCID.SantaNK1, NPCID.IceQueen));

			q = New("royal", NPCID.Princess, "The Royal Garden Party", () => ItemID.PrincessWeapon);
			q.Step(QuestStage.PostPlantera, false, "Bring 10 Sunflowers and 1 Jungle Rose",
				"I'm having a garden party! I don't have a garden, though. Can you bring me sunflowers, and a Jungle Rose for the middle?",
				"It's so pretty! Everybody's coming! There's just one more person I want to invite.")
				.Need(10, "Sunflowers", ItemID.Sunflower).Need(1, "Jungle Rose", ItemID.JungleRose);
			q.Step(QuestStage.PostPlantera, true, "Defeat 40 enemies in the Hallow",
				"She lives in the Hallow, but the unicorns chased my postman away! Can you get rid of some? I feel awful about it.",
				"She got my letter! She sent it back, and it was on fire. I think that's a no.")
				.Kill(40, (_, p) => p.ZoneHallow);
			q.Step(QuestStage.PostPlantera, true, "Defeat the Empress of Light",
				"She said my garden's small! It is small, but she didn't have to say it! Will you go and talk to her?",
				"You beat her? I only meant talk! Well, she did deserve it. You can have my scepter.")
				.Kill(1, QuestData.Types(NPCID.HallowBoss));

			q = New("road", NPCID.TravellingMerchant, "The Long Road Home", () => ItemID.PeddlersHat);
			q.Step(QuestStage.Start, false, "Bring 5 Leather and 50 Rope",
				"I've been walking so long I've forgotten which way home is. My boots are done for, too. Get me leather, and rope for the laces.",
				"These are great. I set off home yesterday and ended up right back here. Good boots, though.")
				.Need(5, "Leather", ItemID.Leather).Need(50, "Rope", ItemID.Rope);
			q.Step(QuestStage.Start, true, "Reach a Floating Island",
				"If I could see it from above I'd know it. Go up to one of those floating islands and tell me what's out there.",
				"A crooked chimney, off to the east? That's my house! I built that chimney. I need to sit down.")
				.Reach(p => p.ZoneSkyHeight && QuestData.NearTile(p, TileID.Sunplate, 10));
			q.Step(QuestStage.PostSkeletron, true, "Bring a Compass and a Depth Meter",
				"So it's still there! Now I just need to find it. Get me a compass and a depth meter and I can't go wrong.",
				"I made it home! I had some soup and got bored. Here, keep my hat, so I've got a reason to come back.")
				.Need(1, "Compass", ItemID.Compass).Need(1, "Depth Meter", ItemID.DepthMeter);

			q = New("bone", new int[] { NPCID.TownCat, NPCID.TownDog, NPCID.TownBunny }, "The Buried Treasure", null);
			q.JournalReward = "something they dug up";
			q.Extra = DugUp;
			q.ExtraText = () => "something they dug up";
			q.Step(QuestStage.Start, false, "Bring 5 fish of any kind",
				"The pet has something in its mouth and won't let go. It keeps looking at the river. Maybe it would swap for some fish.",
				"It dropped it for the fish. It's half of an old collar, all muddy.")
				.Need(5, "fish", QuestData.Fish);
			q.Step(QuestStage.Start, true, "Reach the Cavern layer",
				"The pet is digging at the floor. It stops, looks at you, and starts digging again.",
				"You found an old bone down there, all chewed up. The pet is very happy to see it.")
				.Reach(p => p.ZoneRockLayerHeight);
			q.Step(QuestStage.PostSkeletron, true, "Bring 25 Bones",
				"The pet puts the old bone on your foot and waits. It wants more.",
				"It buried all of them. While it was digging it found the other half of the collar, and something for you.")
				.Need(25, "Bones", ItemID.Bone);

			q = New("crown", new int[] { NPCID.TownSlimeBlue, NPCID.TownSlimeGreen, NPCID.TownSlimeOld, NPCID.TownSlimePurple, NPCID.TownSlimeRainbow, NPCID.TownSlimeRed, NPCID.TownSlimeYellow, NPCID.TownSlimeCopper }, "The Slime Who Would Be King", null);
			q.JournalReward = "royal gel";
			q.Bundle = () => new[] { ((int)ItemID.Gel, 100), ((int)ItemID.PinkGel, 25) };
			q.ExtraText = () => $"{QuestChain.Name(ItemID.Gel, 100)}, {QuestChain.Name(ItemID.PinkGel, 25)}";
			q.Step(QuestStage.Start, false, "Bring 99 Gel",
				"The town slime has put three buckets on its head. It looks like it wants to be taller. Gel might help.",
				"It's twice the size now. It fell over when it tried to turn around.")
				.Need(99, "Gel", ItemID.Gel);
			q.Step(QuestStage.PostEye, true, "Defeat King Slime",
				"The town slime draws a crown in the dirt, then a big slime wearing it. Then it jumps on the drawing.",
				"The town slime had a go on King Slime's throne. It got down again after a minute.")
				.Kill(1, QuestData.Types(NPCID.KingSlime));
			q.Step(QuestStage.Hardmode, true, "Defeat Queen Slime",
				"The town slime is hiding behind you. Queen Slime has come for the throne.",
				"It doesn't want the crown any more. It gave you all of the royal gel and went back to its bucket.")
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
