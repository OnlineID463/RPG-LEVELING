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
		/// <summary>What the NPC says at hand-in instead, once the world has changed (the Painter, when the Clothier lives in town).</summary>
		public readonly Dictionary<int, (Func<bool> When, string Line)> StoryLater = new();
		public string StoryAt(int step) => StoryLater.TryGetValue(step, out var l) && l.When() ? l.Line : Story[step];
		/// <summary>A step's line as somebody else shows it: in quotes, unless a narrator tells it.</summary>
		public string Quoted(int step, string more = null)
		{
			string line = more == null ? StoryAt(step) : $"{StoryAt(step)} {more}";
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
		/// <summary>Shown instead of the items when the story pays out, for a reward the NPC keeps quiet about.</summary>
		public string Secret;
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

		/// <summary>Whether the player can still use Life Crystals. Counts crystals used, so life from stats and buffs doesn't matter.</summary>
		private static bool NeedsCrystals => Main.LocalPlayer.ConsumedLifeCrystals < Player.LifeCrystalMax;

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
				.Named("Sacks First", "The Merchant was expecting a shipment and it never arrived. He wants new sacks ready in case it turns up.", "You brought silk for the sacks. The driver was last seen heading into the desert.")
				.Need(20, "Silk", ItemID.Silk);
			m.Step(QuestStage.Start, true, "Defeat 30 enemies in the Underground Desert",
				"They found the wagon next to a big hole in the desert. Go down there and kill whatever's eating my stock!",
				"Empty! Every crate! There was a note in one, though. Half of it went by boat and the boat sank. Of course it did.")
				.Named("Hole in the Desert", "The Merchant's lost wagon has been found next to a big hole in the desert. Something down there got to it first.", "You cleared the hole, but the crates were empty. A note said the other half went by boat, which sank.")
				.Kill(30, (_, p) => p.ZoneUndergroundDesert);
			m.Step(QuestStage.Start, true, "Bring a treasure from a Water Chest",
				"Have a look in the chests on the sea floor. Boots, flippers, a trident, anything out of there is probably mine.",
				"That's the last of it! I'd given up on that lot. Here's some gold. Just don't tell anyone I paid this much.")
				.Named("On the Sea Floor", "Half of the Merchant's lost shipment went down with a boat. It should be in a chest on the sea floor.", "You brought the last of the shipment up from the sea floor. The Merchant paid you in gold.")
				.Need(1, "Water Chest treasure", ItemID.WaterWalkingBoots, ItemID.BreathingReed, ItemID.Trident, ItemID.Flipper, ItemID.FloatingTube);

			var d = New("corruption", NPCID.Dryad, "The Dryad's Corruption", null);
			d.JournalReward = "Purification Powder";
			d.Extra = () => (ItemID.PurificationPowder, 50);
			d.LuckLine = "Have some Green Solution too. The Steampunker came by and I've got extra.";
			d.Luck = () => NPC.AnyNPCs(NPCID.Steampunker) && Main.rand.NextFloat() < 1f / 3f ? (ItemID.GreenSolution, 50) : (0, 0);
			d.ExtraText = () => QuestChain.Name(ItemID.PurificationPowder, 50) + (NPC.AnyNPCs(NPCID.Steampunker) ? ", maybe Green Solution" : "");
			d.Step(QuestStage.Hardmode, false, "Bring 5 Cursed Flames or 5 Ichor",
				"I haven't felt right since the Wall fell and my powder isn't helping. Bring me Cursed Flames or Ichor, so I can see what I'm dealing with.",
				"Ugh, it's the same stuff that's in me. I've made some medicine from it, but that only works until nightfall.")
				.Named("Same as Me", "The Dryad has been ill since the Wall of Flesh fell. Her powder doesn't help. She wants a sample of the evil to study.", "The sample matched what was making the Dryad ill. Her medicine only works until nightfall.")
				.Need(5, "Cursed Flames", ItemID.CursedFlame).Or().Need(5, "Ichor", ItemID.Ichor);
			d.Step(QuestStage.Hardmode, true, "Defeat 100 enemies in the Corruption or Crimson",
				"I can't hear anything over all the monsters in there. Kill as many as you can and I'll try to find out what's doing this.",
				"I can hear it now. It sounds like an engine. Who would put an engine in the ground?")
				.Named("Too Much Noise", "The Dryad is ill. The cause is somewhere in the evil. She can't hear it over all the monsters.", "With the monsters thinned out, the Dryad heard something like an engine in the ground.")
				.Kill(100, (_, p) => p.ZoneCorrupt || p.ZoneCrimson);
			d.Step(QuestStage.Hardmode, true, "Defeat a mechanical boss",
				"It's one of those big machines. The evil has been getting stronger ever since they turned up. Please break one for me.",
				"It's stopped. I feel like myself again! Take this powder, I won't need it now.")
				.Named("The Engine", "The engine the Dryad heard belongs to one of the mechanical bosses. They're feeding the evil that's making her ill.", "You broke one of the machines and the Dryad got better.")
				.Kill(1, MechBoss)
				.Later(() => NPC.downedMechBossAny, "You've broken one of those big machines already, but I can still hear an engine. There must be more of them. Please break another one for me.", "The engine the Dryad heard belongs to one of the mechanical bosses. You've broken one before. Another one is still feeding the evil.");

			var b = New("bigbang", NPCID.Demolitionist, "The Demolitionist's Big Bang", null);
			b.JournalReward = "sticky explosives";
			b.Counter = "explosiveKills";
			b.CounterAmount = 50;
			b.Extra = () => Main.hardMode ? (ItemID.StickyDynamite, 15) : (ItemID.StickyBomb, 30);
			b.Step(QuestStage.Start, false, "Bring 50 Gel and 20 Cobwebs",
				"I'm gonna make the biggest explosion ever! I've got the bombs, but I need gel to stick them together and cobwebs for the fuse!",
				"That's plenty! Well, no, but it's a start. Now where can I set it off without getting yelled at?")
				.Named("Glue and Fuse", "The Demolitionist is planning the biggest explosion ever. He has the bombs, but not the parts to join them up.", "You brought gel and cobwebs. After that he needed somewhere to set it off.")
				.Need(50, "Gel", ItemID.Gel).Need(20, "Cobwebs", ItemID.Cobweb);
			b.Step(QuestStage.PostEvil, true, "Reach the Underworld",
				"What's the Underworld like? If the ceiling's high enough I'll do it there. Go and have a look for me!",
				"Nobody lives there and it's already on fire? That's perfect! Why didn't I think of that?")
				.Named("Somewhere Already on Fire", "The Demolitionist has his giant bomb and needs a place to set it off. He's thinking of the Underworld.", "You checked the Underworld for him. Nobody lives there and it's already on fire, so it's perfect.")
				.Reach(p => p.ZoneUnderworldHeight);
			b.Step(QuestStage.PostEvil, true, "Defeat 50 enemies with explosives",
				"You're helping me light it, so you'd better practice. Blow up fifty monsters and try to keep your eyebrows!",
				"Did you hear it?! I can't hear anything now! Here, these are the ones that didn't go off!")
				.Named("Eyebrows", "The big bang is nearly ready and you're helping to light it. The Demolitionist wants you to practise first.", "The bomb went off and neither of you could hear for a while. He gave you the ones that didn't explode.")
				.Kill(50, (_, _) => true, KillRule.WithExplosive);

			var w = New("tome", NPCID.Wizard, "The Wizard's Lost Tome", null);
			w.JournalReward = "mana potions";
			w.Extra = () => (Main.hardMode ? ItemID.GreaterManaPotion : ItemID.ManaPotion, 15);
			w.Step(QuestStage.PostPlantera, false, "Bring 10 Ectoplasm",
				"I wrote a spell book once and I've no idea where I put it. Ghosts are good at finding things. Get me some Ectoplasm and I'll ask one.",
				"It says a man in a robe took it into the Dungeon. I thought that was me, but no, I checked.")
				.Named("Ask a Ghost", "The Wizard lost a spell book he wrote years ago. He thinks a ghost could tell him where it went.", "The ghost said a man in a robe took the book into the Dungeon.")
				.Need(10, "Ectoplasm", ItemID.Ectoplasm);
			w.Step(QuestStage.PostPlantera, true, "Defeat 3 Necromancers",
				"The Necromancers have got it! I bet they're folding the corners down. Go and get it back off them.",
				"They only had a few pages. The rest went to that fellow in the hood, the one who's always chanting outside.")
				.Named("Folded Corners", "The Wizard's lost spell book ended up in the Dungeon. The Necromancers have been reading it.", "The Necromancers only had a few pages. The rest had gone to the hooded man chanting outside.")
				.Kill(3, (n, _) => n is NPCID.Necromancer or NPCID.NecromancerArmored);
			w.Step(QuestStage.PostGolem, true, "Defeat the Lunatic Cultist",
				"That's my book he's chanting from! You'd better stop him. I never did find out what the last spell does.",
				"Ooh, what a nice book. Who wrote it? Me? Well, there you go. Have some mana potions.")
				.Named("The Last Spell", "The Lunatic Cultist is chanting out of the Wizard's lost book. Nobody knows what the last spell does, including the Wizard.", "You won the book back. The Wizard liked it so much that he had to be told he wrote it.")
				.Kill(1, (n, _) => n == NPCID.CultistBoss)
				.Later(() => NPC.downedAncientCultist, "There's another fellow in a hood out there and he's chanting from my book too! You'd better stop him. I never did find out what the last spell does.", "A new Lunatic Cultist is chanting out of the Wizard's lost book. Nobody knows what the last spell does, including the Wizard.");

			QuestChain q;
			// ---------- The other 24 (Damar, 26 Dec: "all of them") ----------

			q = New("dream", NPCID.Guide, "The Guide's Bad Dream", () => ItemID.GreenCap);
			q.Step(QuestStage.PostEvil, false, "Bring 5 Fallen Stars and 5 Moonglow",
				"I had that nightmare again. It's boiling hot and there's this massive wall with a mouth. Can you get me some stars and Moonglow? I'd love one good night's sleep.",
				"Well, I slept! But it was the same dream... Somebody was holding a doll this time, and, uh, I think it was me...")
				.Named("One Good Night", "The Guide keeps dreaming about heat and a wall with a mouth. He wants something to help him sleep.", "He slept, but the dream came back. This time somebody was holding a doll that looked like him.")
				.Need(5, "Fallen Stars", ItemID.FallenStar).Need(5, "Moonglow", ItemID.Moonglow);
			q.Step(QuestStage.PostEvil, true, "Bring a Guide Voodoo Doll",
				"So, funny story, the doll's real. The demons in the Underworld have got it and it looks just like me! Can you go and get it? And please, please don't drop it in the lava.",
				"Oh wow, yep, that's my face. They even got the hair right! Why is it warm, though? I don't like that at all... I think I know what the wall is now.")
				.Named("The Doll", "The doll from the Guide's nightmare is real. The demons in the Underworld are carrying it and it has his face.", "You brought him the doll. It was warm. He worked out what the wall in his dream was.")
				.Need(1, "Guide Voodoo Doll", ItemID.GuideVoodooDoll);
			q.Step(QuestStage.PostSkeletron, true, "Defeat the Wall of Flesh",
				"Okay, so the wall's real and it only turns up if I die. Yeah, I know! You've still got to do it, though. Somebody else will move in, they always do.",
				"Guess what I dreamt about last night? Being late for work! It was brilliant. Here, have my hat. It's fine, I've got another one.")
				.Named("The Wall With a Mouth", "The wall from the Guide's nightmare is the Wall of Flesh. It only appears when he dies. He wants you to do it anyway.", "You killed the Wall of Flesh. The Guide sleeps fine now and he gave you his hat.")
				.Kill(1, QuestData.Types(NPCID.WallofFlesh))
				.Later(() => Main.hardMode, "Okay, so the wall's real. Yeah, I know, you've already killed it! I'm still dreaming about it, though. Can you do it one more time? Somebody else will move in, they always do.", "The wall from the Guide's nightmare is the Wall of Flesh. You've killed it before, but he's still dreaming about it.");

			q = New("nightshift", NPCID.Nurse, "The Patient Who Got Up", () => NeedsCrystals ? ItemID.LifeCrystal : ItemID.MedicatedBandage);
			// Damar, 28 Dec: Life Crystals until the player has 400 life, a Medicated Bandage after that, and maybe a Band of Regeneration.
			q.CountNow = () => NeedsCrystals ? 3 : 1;
			q.JournalReward = "healing potions plus Life Crystals or a Medicated Bandage";
			q.Extra = () => (Main.hardMode ? ItemID.GreaterHealingPotion : ItemID.HealingPotion, 15);
			q.ExtraText = () => QuestChain.Name(Main.hardMode ? ItemID.GreaterHealingPotion : ItemID.HealingPotion, 15) + ", maybe a regen band";
			q.Luck = () => Main.rand.NextBool(3) ? (ItemID.BandofRegeneration, 1) : (0, 0);
			q.LuckLine = "And have this band, nobody's claimed it.";
			q.Step(QuestStage.Start, false, "Defeat 15 Zombies",
				"A patient of mine died last night. This morning his bed's empty and the window's open. Go and check the zombies for me, will you?",
				"One of them had my bandage on? Then it's him. But he was dead, I checked! Nobody with a bite is leaving here until I work this out.")
				.Named("The Empty Bed", "One of the Nurse's patients died in the night. By morning his bed was empty and the window was open.", "One of the zombies was wearing the Nurse's bandage. It was the patient who had died.")
				.Kill(15, (n, _) => NPCID.Sets.Zombies[n]);
			q.Step(QuestStage.PostEye, true, "Defeat 20 enemies during a Blood Moon",
				"Two more of them got up last night and they won't stop staring at the moon. If it turns red they'll all go at once. Keep the monsters off us!",
				"They all lay back down at sunrise. It's something in their blood. So why haven't you caught it? You get bitten every day.")
				.Named("Red Moon", "The Nurse's dead patient got up. Now others are doing the same. She thinks a Blood Moon will wake them all.", "They lay down again at sunrise. Whatever it is, it's in their blood. You've never caught it.")
				.Kill(20, (_, _) => true, KillRule.BloodMoon);
			q.Step(QuestStage.PostEvil, true, "Defeat 25 enemies without drinking a healing potion",
				"Your blood's the cure! I need some with no potions in it. Drink one and you start again.",
				"It worked! He sat up and asked where his trousers were. They're all going home. Here, have some potions, you're allowed them again.")
				.Named("Clean Blood", "The Nurse's patients keep getting up after they die. Your blood is the cure. It only works with no healing potion in it.", "The cure worked. Her first patient sat up and asked for his trousers. They all went home.")
				.Kill(25, (_, _) => true, KillRule.NoPotion);

			q = New("colour", NPCID.DyeTrader, "The Perfect Colour", () => ItemID.DyeTradersScimitar);
			q.Step(QuestStage.Start, false, "Bring 3 Red Husks or 3 Cyan Husks",
				"Forty years I have looked for the perfect colour! I think it starts with beetles. Bring me red husks, or cyan if you are up north.",
				"Yes, yes, very shiny! But I look at it and I feel nothing. It needs something darker.")
				.Named("Beetle Shine", "The Dye Trader has looked for the perfect colour for forty years. He thinks it starts with beetles.", "The beetle husks were shiny, but he felt nothing. He wanted something darker.")
				.Need(3, "Red Husks", ItemID.RedHusk).Or().Need(3, "Cyan Husks", ItemID.CyanHusk);
			q.Step(QuestStage.PostEye, true, "Bring 3 Violet Husks or 3 Purple Mucus",
				"Now I need purple. The jungle beetles have it. So do the sea snails. Do not wash them, you will ruin it!",
				"Oh, this is close. I did not sleep, I only looked at it. But it does not glow! It must glow!")
				.Named("Something Darker", "The Dye Trader's perfect colour has its shine, but not its depth. He needs purple from the jungle or the sea.", "The purple brought him close. All it needed was a glow.")
				.Need(3, "Violet Husks", ItemID.VioletHusk).Or().Need(3, "Purple Mucus", ItemID.PurpleMucos);
			q.Step(QuestStage.Hardmode, true, "Defeat 20 Pixies",
				"Pixies! They glow, so I will use Pixies. Go and catch me what falls off them.",
				"I have it! No, you may not see it. But you were a great help, my friend, so take my scimitar.")
				.Named("It Must Glow", "The Dye Trader's perfect colour is nearly finished. The last thing it needs is the glow of a Pixie.", "He made his perfect colour and wouldn't let you see it. He gave you his scimitar instead.")
				.Kill(20, QuestData.Types(NPCID.Pixie));

			q = New("masterpiece", NPCID.ArmsDealer, "The Arms Dealer's Special", null);
			q.JournalReward = "something from the top shelf";
			q.Luck = () => (Main.rand.Next(Bullets), 200);
			q.ExtraText = () => "a surprise"; // Damar, 28 Dec: the bullets are a secret
			q.Secret = "a box from under the counter";
			q.LuckLine = "That's the top shelf stuff. Anyone asks, say you found it.";
			q.Step(QuestStage.PostEye, false, "Bring 10 Iron or Lead Bars and 5 Demonite or Crimtane Bars",
				"I've been wanting to build my own gun for years. I've got the bullets. Get me some iron and a few of those evil bars for the barrel.",
				"It shoots. It also took out my window, so it's not done yet.")
				.Named("First Shot", "The Arms Dealer has always wanted to build his own gun. He has the bullets and needs metal for the rest.", "The first version worked but it also broke his window.")
				.Need(10, "Iron or Lead Bars", ItemID.IronBar, ItemID.LeadBar).Need(5, "Demonite or Crimtane Bars", ItemID.DemoniteBar, ItemID.CrimtaneBar);
			q.Step(QuestStage.PostEvil, true, "Defeat 40 enemies with a gun",
				"I need to know how it should sit in your hand. Go use a gun on forty of them and I'll look at your grip after.",
				"You hold it too tight, but I can work with that. Give me a day.")
				.Named("Grip", "The Arms Dealer's homemade gun fires, but it doesn't sit right. He wants to see how you hold one.", "You hold a gun too tightly, he says. He used what he learnt to shape the grip.")
				.Kill(40, (_, _) => true, KillRule.WithGun);
			q.Step(QuestStage.PostSkeletron, true, "Bring 30 Bones and 5 Hellstone Bars",
				"Just two more things. I want bone for the grip and Hellstone so the barrel doesn't melt. The last one did.",
				"She's done and she kicks like a mule. I'm keeping her. There's a box under the counter for you. Wait till you're home to open it.")
				.Named("Bone and Hellstone", "The Arms Dealer's gun is nearly done. It still needs a proper grip and a barrel that won't melt.", "The gun is finished and he's keeping it. He gave you a box and told you not to open it until you got home.")
				.Need(30, "Bones", ItemID.Bone).Need(5, "Hellstone Bars", ItemID.HellstoneBar);

			q = New("painting", NPCID.Painter, "The Missing Masterpiece", () => ItemID.PainterPaintballGun);
			q.Extra = () => (ItemID.GoldenKey, 1); // Damar, 28 Dec
			q.JournalReward = "a Paintball Gun and a Golden Key";
			q.Step(QuestStage.Start, false, "Bring 5 Blinkroot, 5 Waterleaf and 5 Daybloom",
				"Somebody stole my best painting! I'll just have to do it again. Can you get me Blinkroot, Waterleaf and Daybloom for the paint?",
				"The paint's perfect. Now I just have to remember what it was a painting of.")
				.Named("Painting It Again", "Someone stole the Painter's best painting. He's going to do it again and needs plants for the paint.", "The paint came out perfectly, but he couldn't remember what the painting was of.")
				.Need(5, "Blinkroot", ItemID.Blinkroot).Need(5, "Waterleaf", ItemID.Waterleaf).Need(5, "Daybloom", ItemID.Daybloom);
			q.Step(QuestStage.Start, true, "Visit a Marble Cave, a Granite Cave and a Glowing Mushroom biome",
				"It had white rock and black rock and something blue that glowed. Can you go and find those places and tell me how they look?",
				"Yes, that's it! And I remember the man who bought the frame. He was a tailor and he looked cursed. I should've asked for his name.")
				.Named("White, Black and Blue", "The Painter is remaking his stolen painting from memory. He remembers white rock, black rock and something blue that glowed.", "You described the places and it came back to him. So did the man who bought the frame, a tailor who looked cursed.")
				.ReachBits(3, p => (p.ZoneMarble ? 1 : 0) | (p.ZoneGranite ? 2 : 0) | (p.ZoneGlowshroom ? 4 : 0));
			q.Step(QuestStage.PostSkeletron, true, "Defeat 30 enemies in the Dungeon",
				"It's in the Dungeon! It'll be getting all damp down there. Clear out some skeletons and get it back for me, please!",
				"There it is! It's gone a bit mouldy but I sort of like it. Take my paintball gun and go make your own. This key was stuck to the back, so have that too.")
				.Named("Behind the Bones", "The Painter's stolen painting went to a cursed tailor, so it must be hanging in the Dungeon.", "You brought the painting home. It's a bit mouldy. The Painter likes it that way.")
				.Kill(30, (_, p) => p.ZoneDungeon)
				.Later(() => NPC.AnyNPCs(NPCID.Clothier), "I asked that tailor who moved in and he's got my painting! He hung it in the Dungeon when he was cursed. Clear out some skeletons and get it back for me, please!", "The tailor who had the Painter's masterpiece lives in town now. He says he hung it up in the Dungeon when he was cursed.");
			q.StoryLater[1] = (() => NPC.AnyNPCs(NPCID.Clothier), "Yes, that's it! And I remember the man who bought the frame. He was a tailor and he looked cursed. Hang on, didn't a tailor just move in?");

			q = New("round", NPCID.Golfer, "The Perfect Round", null);
			q.JournalReward = "Luck Potions";
			q.Extra = () => (ItemID.LuckPotion, 5);
			q.ExtraText = () => QuestChain.Name(ItemID.LuckPotion, 5) + ", maybe Golf Cart Keys";
			q.Luck = () => Main.rand.NextFloat() < 0.1f ? (ItemID.GolfCart, 1) : (0, 0);
			q.Step(QuestStage.Start, false, "Defeat 15 enemies in the Snow biome",
				"I'm building a golf course. The first nine holes are in the snow, but something growls at me when I putt. Could you sort that out?",
				"Lovely, nine holes done. I should've thought about white balls in the snow, but it's too late now.")
				.Named("The Front Nine", "The Golfer is building a golf course. The first nine holes are in the snow. Something growls when he putts.", "Nine holes are done. He forgot that golf balls are white and so is snow.")
				.Kill(15, (_, p) => p.ZoneSnow);
			q.Step(QuestStage.Start, true, "Defeat 25 enemies in the Jungle",
				"The other nine are in the jungle. I went to measure it and a plant tried to eat my tape. Clear some of it out, please.",
				"That's seventeen holes you can play and one I haven't built. I've got an idea for that one.")
				.Named("The Back Nine", "The Golfer's course has nine holes in the snow. The rest go in the jungle, where a plant tried to eat his tape measure.", "Seventeen holes are ready to play. He had an idea for the last one.")
				.Kill(25, (_, p) => p.ZoneJungle);
			q.Step(QuestStage.PostEvil, true, "Reach Space and the Underworld",
				"You tee off in space and the hole's in the Underworld. Could you walk it for me? I need to know what par is.",
				"You walked all that? Then it's par nine hundred. Take these Luck Potions, you'd need them to play it.")
				.Named("The Eighteenth Hole", "The last hole of the Golfer's course starts in Space and ends in the Underworld. Somebody has to walk it.", "You walked the whole thing. The Golfer set it at par nine hundred.")
				.ReachBits(2, p => (p.ZoneSkyHeight ? 1 : 0) | (p.ZoneUnderworldHeight ? 2 : 0));

			q = New("owlet", NPCID.BestiaryGirl, "The Fallen Owlet", null);
			q.JournalReward = "a few critters";
			q.Bundle = Critters;
			q.ExtraText = () => "a few critters, maybe a gold one";
			q.Step(QuestStage.Start, false, "Bring 5 worms or grubs",
				"Oh my gosh, look! A baby owl fell out of a tree and it's so mad! Quick, it needs worms!",
				"It ate every single one and fell asleep on my head! I can't move! I don't want to move!")
				.Named("It's So Mad", "A baby owl has fallen out of a tree. The Zoologist has taken it in. It's hungry and very angry.", "It ate every worm and fell asleep on the Zoologist's head.")
				.Need(5, "worms or grubs", ItemID.Worm, ItemID.Grubby, ItemID.Sluggy, ItemID.EnchantedNightcrawler);
			q.Step(QuestStage.Start, true, "Defeat 25 enemies on the surface at night",
				"It has to learn to fly, but it's not safe out there at night! Can you get rid of some of the monsters first?",
				"It flew! It went right around the house and crashed into my flower pot. I'm so proud!")
				.Named("Flying Lessons", "The baby owl the Zoologist rescued needs to learn to fly, but the nights are full of monsters.", "It flew around the house once and crashed into a flower pot.")
				.Kill(25, (_, p) => p.ZoneOverworldHeight, KillRule.Night);
			q.Step(QuestStage.PostEye, true, "Bring 10 Feathers and 20 Hay",
				"It's almost big enough to leave! I'm going to make it a really good nest first. Can you get me feathers and hay?",
				"It moved right in! I cried a bit. Hey, can you take some of these guys? I'm kind of out of room.")
				.Named("A Really Good Nest", "The Zoologist's owlet has learnt to fly and is almost ready to leave. She wants to build it a nest first.", "The owl moved in and the shelter was full, so the Zoologist gave you some of her other animals.")
				.Need(10, "Feathers", ItemID.Feather).Need(20, "Hay", ItemID.Hay);

			q = New("cask", NPCID.DD2Bartender, "The Last Cask of Etheria", () => ItemID.AleThrowingGlove);
			q.Step(QuestStage.PostEvil, false, "Bring 5 Cooked Fish or 5 Bowls of Soup",
				"I've got one cask left from back home and I'm not opening it on an empty stomach. Bring me something hot to go with it.",
				"That was good! I've eaten all of it, though, so now there's nothing to go with the cask. It stays shut.")
				.Named("Something Hot With It", "The Tavernkeep has one cask left from his home, Etheria. He won't open it on an empty stomach.", "He ate everything you brought, so there was nothing left to go with the drink. The cask stayed shut.")
				.Need(5, "Cooked Fish", ItemID.CookedFish).Or().Need(5, "Bowls of Soup", ItemID.BowlofSoup);
			q.Step(QuestStage.PostEvil, true, "Defeat 40 of the Old One's Army",
				"The Old One's Army burned the brewery down. I knew the people there. Go and kill forty of them, then we'll talk about a drink.",
				"That's for the brewery. I had the mugs out and everything, then the horns started again.")
				.Named("For the Brewery", "The Tavernkeep still hasn't opened his last cask. The Old One's Army burned the brewery it came from. He wants them to pay.", "You paid them back for the brewery. He had the mugs out when the horns started again.")
				.Kill(40, (n, _) => n != NPCID.DD2EterniaCrystal && QuestData.InSet(NPCID.Sets.BelongsToInvasionOldOnesArmy, n));
			q.Step(QuestStage.PostMech, true, "Defeat an Ogre of the Old One's Army",
				"An Ogre got into my brother's cellar and drank it dry. Find me one. I don't care if it's the same one.",
				"Right, that calls for a drink. It's even better than I remember. Take the Ale Tosser and don't use it in here.")
				.Named("My Brother's Cellar", "The Tavernkeep's last cask is still shut. First he wants the Ogre that drank his brother's cellar dry.", "You beat an Ogre and he finally opened the cask. It was better than he remembered.")
				.Kill(1, QuestData.Types(NPCID.DD2OgreT2, NPCID.DD2OgreT3));

			q = New("reforge", NPCID.GoblinTinkerer, "The Tinkerer's Last Reforge", null);
			q.JournalReward = "3 gems";
			q.Gems = 3;
			q.ExtraText = () => "3 random gems";
			q.Step(QuestStage.PostGoblins, false, "Bring 20 Iron or Lead Bars",
				"I've got a tool I never finished. The warchief broke it over my head. Can you get me some bars so I can try again?",
				"It holds together now! It doesn't do anything yet. I need some goblin parts. I didn't exactly get to pack.")
				.Named("Broken Over My Head", "The Goblin Tinkerer has a tool he never finished, because his warchief broke it over his head.", "The tool holds together again, but it doesn't do anything yet. He needed goblin parts.")
				.Need(20, "Iron or Lead Bars", ItemID.IronBar, ItemID.LeadBar);
			q.Step(QuestStage.PostGoblins, true, "Defeat 60 goblins",
				"Goblin soldiers keep all sorts in their pockets. Get a Battle Standard, fight the army and bring me whatever falls out.",
				"Springs, screws and half a sandwich. I'm keeping the sandwich. Now I need something really hot.")
				.Named("Goblin Pockets", "The Goblin Tinkerer's unfinished tool needs goblin parts. Soldiers carry plenty in their pockets.", "You got him springs, screws and half a sandwich. After that he needed something very hot.")
				.Kill(60, (n, _) => QuestData.InSet(NPCID.Sets.BelongsToInvasionGoblinArmy, n));
			q.Step(QuestStage.Hardmode, true, "Defeat a Goblin Warlock",
				"Normal fire won't do it. I need Shadowflame and only the warlocks have that. Good luck asking for it.",
				"It works! I can't tell you what it does, because you'd laugh. Here, I had some gems left over.")
				.Named("Hot Enough", "Only Shadowflame is hot enough to finish the Goblin Tinkerer's tool. Only the warlocks have it.", "The tool works. He won't say what it does, but he gave you his spare gems.")
				.Kill(1, QuestData.Types(NPCID.GoblinSummoner));

			q = New("totem", NPCID.WitchDoctor, "The Silent Totem", null);
			q.JournalReward = "flasks";
			q.Extra = () => (Main.rand.Next(Flasks()), 20);
			q.ExtraText = () => "20 flasks of a random kind";
			q.Step(QuestStage.PostQueenBee, false, "Bring 10 Jungle Spores and 5 Vines",
				"One of my totems has stopped talking. It may be hungry. Bring jungle spores to feed it and vines so it does not fall over.",
				"It has eaten. Now it hums at night and I cannot sleep.")
				.Named("Feeding the Totem", "One of the Witch Doctor's totems has stopped talking. He thinks it might be hungry.", "The totem ate and began to hum at night. The Witch Doctor couldn't sleep.")
				.Need(10, "Jungle Spores", ItemID.JungleSpores).Need(5, "Vines", ItemID.Vine);
			q.Step(QuestStage.PostQueenBee, true, "Defeat 40 enemies in the Underground Jungle",
				"It says the jungle is too loud. I agree with it. Go down there and make it quiet.",
				"It spoke! It said one word. The word was temple. I had hoped for more than that.")
				.Named("Too Loud", "The Witch Doctor's silent totem has started to hum. It wants the jungle to be quieter before it speaks.", "The totem finally spoke. It said one word, \"temple\".")
				.Kill(40, (_, p) => p.ZoneJungle && !p.ZoneOverworldHeight && !p.ZoneSkyHeight);
			q.Step(QuestStage.PostPlantera, true, "Defeat 25 enemies in the Jungle Temple",
				"The totem was carved in the temple. The Lihzahrds do not want it back. Go and change their minds.",
				"Now it will not stop talking. It told me how to mix these flasks. Please take them. Take the totem too, if you like. I am joking.")
				.Named("Changing Their Minds", "The Witch Doctor's totem said one word, \"temple\". It was carved there. The Lihzahrds don't want it back.", "Now the totem won't stop talking. It taught the Witch Doctor how to mix the flasks he gave you.")
				.Kill(25, QuestData.Types(NPCID.Lihzahrd, NPCID.LihzahrdCrawler, NPCID.FlyingSnake));

			q = New("machine", NPCID.Mechanic, "The Unfinished Machine", () => ItemID.CombatWrench);
			q.Step(QuestStage.PostSkeletron, false, "Bring 10 Copper or Tin Bars and 5 Meteorite Bars",
				"When I was locked up I designed something just for me. I've got the wire, but I need some copper and a bit of that space metal.",
				"It beeps when you walk past! It's not supposed to do that. I need the rest of my plans.")
				.Named("Something Just for Me", "The Mechanic designed a machine for herself while she was locked in the Dungeon. Now she wants to build it.", "It beeps when you walk past. It isn't meant to. She needed the rest of her plans.")
				.Need(10, "Copper or Tin Bars", ItemID.CopperBar, ItemID.TinBar).Need(5, "Meteorite Bars", ItemID.MeteoriteBar);
			q.Step(QuestStage.PostSkeletron, true, "Defeat 30 enemies in the Dungeon",
				"I left my plans in the cell and I really don't want to go back there. Could you clear out some of the skeletons and grab them?",
				"You found them! Somebody's drawn on the back, though. It's three huge machines. Oh no. I think I helped with those.")
				.Named("Left in the Cell", "The Mechanic can't finish her machine without her plans. She left them in her old cell in the Dungeon.", "You found the plans. Someone had drawn three huge machines on the back.")
				.Kill(30, (_, p) => p.ZoneDungeon);
			q.Step(QuestStage.PostMech, true, "Bring 15 Souls of Might, Sight or Fright",
				"They used my drawings to build those things. So I'm going to use their souls to run mine. Get me fifteen, any kind.",
				"It's finished! It makes toast. Don't laugh, I waited years for this. Here, you can have my wrench.")
				.Named("Their Souls, My Machine", "The Mechanic's drawings were used to build the mechanical bosses. She wants to run her own machine on their souls.", "The machine is finished and it makes toast. She gave you her wrench.")
				.Need(15, "Souls of Might, Sight or Fright", ItemID.SoulofMight, ItemID.SoulofSight, ItemID.SoulofFright);

			q = New("suit", NPCID.Clothier, "The Old Man's Curse", () => ItemID.RedHat);
			q.Extra = () => (ItemID.GoldenKey, 1); // Damar, 28 Dec
			q.JournalReward = "a Red Hat and a Golden Key";
			q.Step(QuestStage.PostSkeletron, false, "Bring 10 Silk and 30 Cobwebs",
				"I still wake up cold, even now the curse is gone. Bring me some silk and cobwebs. My hands want to make something and I don't know what.",
				"I woke up and I'd been knitting. I don't know how to knit. I think it's a hat.")
				.Named("Knitting in My Sleep", "The Clothier's curse is gone, but his hands want to make something and he doesn't know what.", "He woke up knitting but he doesn't know how to knit. It looked like a hat.")
				.Need(10, "Silk", ItemID.Silk).Need(30, "Cobwebs", ItemID.Cobweb);
			q.Step(QuestStage.PostSkeletron, true, "Defeat 5 Dark Casters",
				"It's the Dark Casters. They put this pattern in my head along with the curse. Get rid of a few before I finish the thing.",
				"My hands stopped this morning. I've got half a hat and it's stopped whispering.")
				.Named("Someone Else's Pattern", "The Clothier has been knitting a hat in his sleep. The Dark Casters put the pattern in his head.", "His hands stopped. He was left with half a hat that no longer whispers.")
				.Kill(5, QuestData.Types(NPCID.DarkCaster));
			q.Step(QuestStage.PostSkeletron, true, "Bring 50 Bones",
				"I want to finish it myself this time. I just need some bones to use as needles.",
				"There, all done! I was awake for all of it. You have it, I don't want to see it again. Take this old Dungeon key too. I'm never going back there.")
				.Named("Awake This Time", "The Clothier has half a hat from a pattern he never chose. He wants to finish it himself, wide awake.", "He finished the hat wide awake. He gave it to you so he'd never have to see it again.")
				.Need(50, "Bones", ItemID.Bone);

			q = New("cut", NPCID.Stylist, "A Cut Above", () => ItemID.StylistKilLaKillScissorsIWish);
			q.Step(QuestStage.Start, false, "Bring 20 Cobwebs",
				"Hon, look at my hair. That spider cave wrecked it! Get me some cobwebs and I'll make extensions. Yes, really.",
				"Don't I look amazing? You can hardly tell what it's made of. Now I want my scissors back.")
				.Named("Spider Extensions", "The spider cave ruined the Stylist's hair. She's going to fix it with cobwebs.", "Her hair looks amazing. Next she wanted her scissors back.")
				.Need(20, "Cobwebs", ItemID.Cobweb);
			q.Step(QuestStage.PostEye, true, "Defeat 15 spiders in their caves",
				"I dropped my best scissors in that cave. Kill some spiders and grab them for me. Just don't touch the walls. I mean it.",
				"Oh, my poor babies. They're all sticky and they couldn't cut butter. I need something to sharpen them with.")
				.Named("My Poor Babies", "The Stylist dropped her best scissors in the spider cave and won't go back for them.", "You found the scissors, but they were sticky and blunt.")
				.Kill(15, QuestData.Types(NPCID.WallCreeper, NPCID.WallCreeperWall, NPCID.BlackRecluse, NPCID.BlackRecluseWall));
			q.Step(QuestStage.Hardmode, true, "Bring 10 Spider Fangs",
				"You know what's really sharp? Spider teeth. Bring me ten of those fangs and I'll fix these right up.",
				"Look at that edge! I bought new ones while I was waiting, though, so you have these.")
				.Named("Sharper Than Before", "The Stylist's best scissors came back from the spider cave blunt. She wants to sharpen them with Spider Fangs.", "The scissors have a new edge. She had already bought another pair, so she gave them to you.")
				.Need(10, "Spider Fangs", ItemID.SpiderFang);

			q = New("party", NPCID.PartyGirl, "The Party of the Century", () => ItemID.PartyGirlGrenade);
			q.RewardCount = 40;
			q.Step(QuestStage.Start, false, "Bring 10 Fallen Stars and 20 Gel",
				"I'm throwing the biggest party ever! I need lights! Get me some stars and gel to stick them up with!",
				"They look so good! One of them's on fire! Leave it, I like it!")
				.Named("I Need Lights", "The Party Girl is planning the biggest party ever. She wants stars stuck up everywhere for lights.", "The lights went up and one caught fire. She liked it and left it.")
				.Need(10, "Fallen Stars", ItemID.FallenStar).Need(20, "Gel", ItemID.Gel);
			q.Step(QuestStage.PostEye, true, "Defeat 30 enemies at night",
				"Everyone says they can't come because of the monsters! Can you get rid of some? Then they have to come!",
				"Everyone's coming! Even people I didn't ask! I don't know who some of them are!")
				.Named("No Excuses", "The Party Girl's big party has its lights, but nobody will come out while there are monsters about.", "Everyone said yes, including people she hadn't invited.")
				.Kill(30, (_, _) => true, KillRule.Night);
			q.Step(QuestStage.PostEvil, true, "Defeat 15 enemies during a Party",
				"Okay, when the balloons are up it's started! Keep the monsters out and save me some cake!",
				"Best party ever! I've got loads of Happy Grenades left over, so you can have them! Don't open them inside!")
				.Named("Save Me Some Cake", "The Party Girl's big party is about to start. Someone has to keep the monsters out.", "It was the best party ever. She gave you the leftover grenades.")
				.Kill(15, (_, _) => true, KillRule.Party);

			q = New("bill", NPCID.TaxCollector, "The Unpaid Bill", () => ItemID.TaxCollectorsStickOfDoom); // and taxes: see QuestTaxes
			q.JournalReward = $"a Classy Cane and {QuestTaxes.Text(100)}";
			q.Secret = $"{q.MainReward}, {QuestTaxes.Text(100)}";
			q.ExtraText = () => QuestTaxes.Text(100);
			q.Step(QuestStage.Hardmode, false, "Bring 1 Gold Coin",
				"There's one bill in my book that nobody's paid. It's, uh, mine. Don't you dare tell anyone. Lend me a gold coin.",
				"I've written that down. I'm still not saying who I owe. All right, it's demons.")
				.Named("My Own Bill", "One bill in the Tax Collector's book has never been paid. It's his. He wants to borrow a gold coin.", "He wrote down your loan and admitted who he owes. It's demons.")
				.Coins(10000);
			q.Step(QuestStage.Hardmode, true, "Defeat 40 enemies in the Underworld",
				"They've put the interest up again. Go down to the Underworld and get rid of some of them. That's how I'd do it, if I had the knees.",
				"Ha! They've taken a bit off the bill. It's amazing how reasonable people get. They still want paying, mind.")
				.Named("Talking Them Down", "The Tax Collector owes money to demons and they've put the interest up. He wants you to bargain for him.", "The demons took some off the bill. They still wanted the rest.")
				.Kill(40, (_, p) => p.ZoneUnderworldHeight);
			q.Step(QuestStage.PostMech, true, "Bring 2 Gold Coins",
				"Two gold clears it. Yes, I'm asking you. Who else would lend me money?",
				"Paid! I don't owe anybody a penny. Take my cane. I'm in such a good mood I'll knock on every door in town twice. It won't last.")
				.Named("Paid in Full", "The Tax Collector has got the demons down to two gold. He wants you to lend it to him.", "The debt is paid. He gave you his cane and is collecting twice the taxes for a day.")
				.Coins(20000);

			q = New("captain", NPCID.Pirate, "The Captain's Lost Medal", null);
			q.JournalReward = "100 Cannonballs";
			q.Extra = () => (ItemID.Cannonball, 100);
			q.ExtraText = () => QuestChain.Name(ItemID.Cannonball, 100) + ", maybe a Pirate Map";
			q.Luck = () => Main.rand.NextFloat() < 0.15f ? (ItemID.PirateMap, 1) : (0, 0);
			q.Step(QuestStage.PostPirates, false, "Bring 10 Coral and 50 Rope",
				"Me medal went down with me ship! I'm goin' in after it. Fetch me some rope and a bit of coral for luck!",
				"I found the ship, but no medal! Some dog got there first and left his flag. I know that flag, too.")
				.Named("Going in After It", "The Pirate's medal went down with his ship and he means to dive for it.", "He found the wreck, but the medal had been stolen. He recognised the flag that was left behind.")
				.Need(10, "Coral", ItemID.Coral).Need(50, "Rope", ItemID.Rope);
			q.Step(QuestStage.PostPirates, true, "Defeat 40 Pirate Invasion enemies",
				"It was me own crew! Get a Pirate Map, bring 'em here and hit 'em till one of 'em talks!",
				"One of 'em talked! It's hangin' on the mast of the Flyin' Dutchman. They nailed it up there to spite me!")
				.Named("Make One of 'em Talk", "The Pirate's own crew stole the medal from his wreck. He wants you to fight them until one of them talks.", "One of them talked. The medal is nailed to the mast of the Flying Dutchman.")
				.Kill(40, (n, _) => QuestData.InSet(NPCID.Sets.BelongsToInvasionPirate, n));
			q.Step(QuestStage.PostPirates, true, "Defeat the Flying Dutchman",
				"Go get the Dutchman! Bring her down and mind me medal when she lands!",
				"Look at her shine! I ain't takin' it off, not even in the bath. Have the Dutchman's cannonballs, she won't be needin' 'em!")
				.Named("Nailed to the Mast", "The Pirate's stolen medal is on the mast of the Flying Dutchman. The only way to get it is to bring her down.", "You brought down the Dutchman. The Pirate won't take the medal off, even in the bath.")
				.Kill(1, QuestData.Types(NPCID.PirateShip));

			q = New("flight", NPCID.Steampunker, "The First Clockwork Flight", () => ItemID.IvyGuitar);
			q.Step(QuestStage.PostMech, false, "Bring 20 Cogs",
				"I'm building a flying machine and I need twenty cogs. Yes, you can buy them from me. That's how I'm paying for it.",
				"The engine runs! It ran right off the bench, but it runs.")
				.Named("Off the Bench", "The Steampunker is building a flying machine. She needs cogs and she's happy to sell you them.", "The engine ran so well that it ran off the bench.")
				.Need(20, "Cogs", ItemID.Cog);
			q.Step(QuestStage.PostMech, true, "Defeat 15 Harpies or Wyverns",
				"I took it up and hit a harpy. She hit me first, actually. Can you clear some of them out before I try again?",
				"It flew for nearly a minute that time. Then it stopped and I was still up there.")
				.Named("She Hit Me First", "The Steampunker's flying machine got off the ground and straight into a harpy.", "It flew for nearly a minute. Then it stopped while she was still up there.")
				.Kill(15, QuestData.Types(NPCID.Harpy, NPCID.WyvernHead));
			q.Step(QuestStage.PostPlantera, true, "Bring 20 Souls of Flight and 5 Hallowed Bars",
				"I need it to stay up on its own. Get me some Souls of Flight and Hallowed Bars for the casing.",
				"It's still up! I wasn't in it, but it's still up. Have my guitar, I'm going to go and find it.")
				.Named("Staying Up", "The Steampunker's flying machine keeps stopping in midair. Souls of Flight should keep it up.", "It's still in the air, without her in it. She gave you her guitar and went to find it.")
				.Need(20, "Souls of Flight", ItemID.SoulofFlight).Need(5, "Hallowed Bars", ItemID.HallowedBar);

			q = New("garden", NPCID.Truffle, "The Truffle's Secret Garden", null);
			q.JournalReward = "an Autohammer";
			q.Extra = () => (ItemID.Autohammer, 1); // Damar, 28 Dec
			q.ExtraText = () => QuestChain.Name(ItemID.Autohammer, 1) + (NPC.downedPlantBoss ? ", maybe Shroomite Bars" : "");
			q.LuckLine = "Take these Shroomite Bars too. I had a few just lying around.";
			q.Luck = () => NPC.downedPlantBoss && Main.rand.NextFloat() < 0.15f ? (ItemID.ShroomiteBar, 8) : (0, 0);
			q.Step(QuestStage.Hardmode, false, "Bring 50 Glowing Mushrooms",
				"Can you keep a secret? I'm planting a garden. I need Glowing Mushrooms, but don't squeeze them, they don't like it.",
				"They're all in! They glow really brightly at night. I didn't think about that. Anyone can see them!")
				.Named("Can You Keep a Secret", "The Truffle is planting a secret garden and needs some Glowing Mushrooms to start it.", "The garden is planted. It glows so brightly at night that anyone can find it.")
				.Need(50, "Glowing Mushrooms", ItemID.GlowingMushroom);
			q.Step(QuestStage.Hardmode, true, "Defeat 40 enemies in a Glowing Mushroom biome",
				"Something's found my garden! Please get them out before they reach the little ones!",
				"Thank you, thank you! They're all okay. They've started humming. I think that means they're happy.")
				.Named("Garden Pests", "Something has found the Truffle's secret garden and is getting close to the smallest mushrooms.", "You saved the garden and the mushrooms started humming.")
				.Kill(40, (_, p) => p.ZoneGlowshroom);
			q.Step(QuestStage.PostMech, true, "Bring 10 Mushroom Grass Seeds and 1 Glowing Snail",
				"I've got room for one more bed. Can you find me some mushroom seeds? And a glowing snail, to keep them company.",
				"It's finished! I'm not crying, I'm just damp. Here, you can have my Autohammer. I've got two.")
				.Named("One More Bed", "The Truffle's secret garden has room for one last bed and a snail to keep it company.", "The garden is finished. The Truffle got a bit emotional and gave you an Autohammer.")
				.Need(10, "Mushroom Grass Seeds", ItemID.MushroomGrassSeeds).Need(1, "Glowing Snail", ItemID.GlowingSnail);

			q = New("signal", NPCID.Cyborg, "Signal Lost", null);
			q.JournalReward = "100 rockets";
			q.Extra = () => (ItemID.RocketIII, 100);
			q.Step(QuestStage.PostPlantera, false, "Bring 10 Chlorophyte Bars",
				"I lost contact with home 4,012 days ago. I'd like to try again. Get me some Chlorophyte Bars and I'll grow an antenna.",
				"It works, I'm picking something up. It isn't home, though. They're being quite rude.")
				.Named("4,012 Days", "The Cyborg lost contact with home 4,012 days ago and wants to grow a new antenna.", "The antenna works, but the voices on it weren't from home. They were rude.")
				.Need(10, "Chlorophyte Bars", ItemID.ChlorophyteBar);
			q.Step(QuestStage.PostGolem, true, "Defeat 30 Martian enemies",
				"It's Martians! They're on my channel. Shoot thirty of them and I'll see if the line clears up.",
				"That's better. There's a voice behind the noise now. It's just reading out numbers.")
				.Named("Wrong Number", "The Cyborg's new antenna only picks up Martians. They're using its channel.", "The line got clearer. Behind the noise, a voice was reading out numbers.")
				.Kill(30, (n, _) => QuestData.InSet(NPCID.Sets.BelongsToInvasionMartianMadness, n));
			q.Step(QuestStage.PostGolem, true, "Defeat the Martian Saucer",
				"The big saucer is blocking the signal. Shoot it down and I can call home.",
				"I got through! They said I can stay as long as I like. I'd packed and everything. You have the rockets.")
				.Named("Calling Home", "There's a voice from home on the Cyborg's line, but the Martian Saucer is blocking it.", "It got through to home and they said it can stay here. It had already packed.")
				.Kill(1, QuestData.Types(NPCID.MartianSaucerCore));

			q = New("naughty", NPCID.SantaClaus, "The Naughty List", null);
			q.JournalReward = "10 Presents";
			q.Extra = () => (ItemID.Present, 10);
			q.Step(QuestStage.PostFrost, false, "Bring 10 Silk and 50 Wood",
				"Ho ho... no. My sack's split and I'm behind on the toys. Could you bring me some silk and a bit of wood?",
				"Good as new! I found a list at the bottom, but it's not the nice one.")
				.Named("Split Sack", "Santa's sack has split and he's behind on the toys.", "The sack is mended. There was a list at the bottom but it wasn't the nice one.")
				.Need(10, "Silk", ItemID.Silk).Need(50, "Wood", ItemID.Wood);
			q.Step(QuestStage.PostFrost, true, "Defeat 40 enemies in the Snow biome",
				"It's the naughty list and there's nobody on it but monsters. A lot of them live in the snow. No presents for that lot!",
				"That's forty crossed off! There are three names left and somebody's written them very big.")
				.Named("Crossing Off Names", "Santa found the naughty list in his sack. It's all monsters and most of them live in the snow.", "You crossed off forty names. Three were left, written very big.")
				.Kill(40, (_, p) => p.ZoneSnow);
			q.Step(QuestStage.PostPlantera, true, "Defeat Everscream, Santa-NK1 or the Ice Queen",
				"It's a tree, a queen and a tank with my face on it! Use a Naughty Present and get me any one of them.",
				"That's the list done! I checked the other one too and you're on it. Merry Christmas!")
				.Named("Three Big Names", "Three names are left on Santa's naughty list: a tree, a queen and a tank with his face on it. He'll settle for one.", "The list is done. Santa checked the nice list too and you're on it.")
				.Kill(1, QuestData.Types(NPCID.Everscream, NPCID.SantaNK1, NPCID.IceQueen));

			q = New("royal", NPCID.Princess, "The Royal Garden Party", () => ItemID.PrincessWeapon);
			q.Step(QuestStage.PostPlantera, false, "Bring 10 Sunflowers and 1 Jungle Rose",
				"I'm having a garden party! I don't have a garden, though. Can you bring me sunflowers and a Jungle Rose for the middle?",
				"It's so pretty! Everybody's coming! There's just one more person I want to invite.")
				.Named("A Garden Party", "The Princess is having a garden party. First she needs a garden.", "The garden is ready and everybody's coming. She had one more guest to invite.")
				.Need(10, "Sunflowers", ItemID.Sunflower).Need(1, "Jungle Rose", ItemID.JungleRose);
			q.Step(QuestStage.PostPlantera, true, "Defeat 40 enemies in the Hallow",
				"She lives in the Hallow, but the unicorns chased my postman away! Can you get rid of some? I feel awful about it.",
				"She got my letter! She sent it back and it was on fire. I think that's a no.")
				.Named("The Last Invitation", "The Princess wants to invite a lady from the Hallow to her garden party, but unicorns chased the postman away.", "The letter came back on fire.")
				.Kill(40, (_, p) => p.ZoneHallow);
			q.Step(QuestStage.PostPlantera, true, "Defeat the Empress of Light",
				"She said my garden's small! It is small, but she didn't have to say it! Will you go and talk to her?",
				"You beat her? I only meant talk! Well, she did deserve it. You can have my scepter.")
				.Named("A Small Garden", "The Empress of Light turned down the Princess's garden party and called her garden small.", "You were only meant to talk to her. The Princess forgave you and gave you her scepter.")
				.Kill(1, QuestData.Types(NPCID.HallowBoss));

			q = New("road", NPCID.TravellingMerchant, "The Long Road Home", () => ItemID.PeddlersHat);
			q.Step(QuestStage.Start, false, "Bring 5 Leather and 50 Rope",
				"I've been walking so long I've forgotten which way home is. My boots are done for, too. Get me leather and rope for the laces.",
				"These are great! I'll set off for home at sundown. If you see me back here selling things, it didn't work.")
				.Named("New Boots", "The Travelling Merchant has been walking so long that they've forgotten the way home and their boots have worn out.", "The boots were great. They set off for home at sundown.")
				.Need(5, "Leather", ItemID.Leather).Need(50, "Rope", ItemID.Rope);
			q.Step(QuestStage.Start, true, "Reach a Floating Island",
				"It didn't work. I walked all night and came out right back here. I'd know my house if I saw it from above. Go up to one of those floating islands and tell me what's out there.",
				"A crooked chimney, off to the east? That's my house! I built that chimney! I'll go and look for it as soon as the sun's down.")
				.Named("The View From Up There", "The Travelling Merchant walked all night and ended up right back in town. They'd know their house if they could see it from above.", "You saw a crooked chimney to the east. They built that chimney themselves. At sundown they went to look for it.")
				.Reach(p => p.ZoneSkyHeight && QuestData.NearTile(p, TileID.Sunplate, 10));
			q.Step(QuestStage.PostSkeletron, true, "Bring a Compass and a Depth Meter",
				"I went looking for that chimney. I head east every night and I get lost every night. Get me a compass and a depth meter and I can't go wrong.",
				"So that's which way east is! I'll be home tonight. I'm going to have some soup and put my feet up. Here, keep my hat, so I've got a reason to come back.")
				.Named("Can't Go Wrong", "You spotted the Travelling Merchant's house from the sky. They look for it every time they leave town and keep getting lost.", "They set off for home with the compass. They left you their hat, so they'd have a reason to come back.")
				.Need(1, "Compass", ItemID.Compass).Need(1, "Depth Meter", ItemID.DepthMeter);

			q = New("bone", new int[] { NPCID.TownCat, NPCID.TownDog, NPCID.TownBunny }, "The Buried Treasure", null);
			q.JournalReward = "something they dug up";
			q.Extra = DugUp;
			q.ExtraText = () => "something they dug up";
			q.Step(QuestStage.Start, false, "Bring 5 fish of any kind",
				"The pet has something in its mouth and won't let go. It keeps looking at the river. Maybe it would swap for some fish.",
				"It dropped it for the fish. It's half of an old collar, all muddy.")
				.Named("Won't Let Go", "The pet has something in its mouth and won't let go. It might swap for some fish.", "It dropped half of an old, muddy collar.")
				.Need(5, "fish", QuestData.Fish);
			q.Step(QuestStage.Start, true, "Reach the Cavern layer",
				"The pet is digging at the floor. It stops, looks at you and starts digging again.",
				"You found an old bone down there, all chewed up. The pet is very happy to see it.")
				.Named("Digging at the Floor", "The pet traded you half of an old collar. Now it's digging at the floor, as if there's more below.", "You found an old chewed bone deep underground and the pet was very happy to see it.")
				.Reach(p => p.ZoneRockLayerHeight);
			q.Step(QuestStage.PostSkeletron, true, "Bring 25 Bones",
				"The pet puts the old bone on your foot and waits. It wants more.",
				"It buried all of them. While it was digging it found the other half of the collar and something for you.")
				.Named("More Bones", "The pet has its old bone back and wants more to go with it.", "It buried all of them and dug up the other half of the collar and something for you.")
				.Need(25, "Bones", ItemID.Bone);

			q = New("crown", new int[] { NPCID.TownSlimeBlue, NPCID.TownSlimeGreen, NPCID.TownSlimeOld, NPCID.TownSlimePurple, NPCID.TownSlimeRainbow, NPCID.TownSlimeRed, NPCID.TownSlimeYellow, NPCID.TownSlimeCopper }, "The Slime Who Would Be King", null);
			q.JournalReward = "royal gel";
			q.Bundle = () => new[] { ((int)ItemID.Gel, 100), ((int)ItemID.PinkGel, 25) };
			q.ExtraText = () => $"{QuestChain.Name(ItemID.Gel, 100)}, {QuestChain.Name(ItemID.PinkGel, 25)}";
			q.Step(QuestStage.Start, false, "Bring 99 Gel",
				"The town slime has put three buckets on its head. It looks like it wants to be taller. Gel might help.",
				"It's twice the size now. It fell over when it tried to turn around.")
				.Named("Three Buckets", "The town slime has put three buckets on its head. It seems to want to be bigger.", "It grew to twice the size and fell over when it tried to turn around.")
				.Need(99, "Gel", ItemID.Gel);
			q.Step(QuestStage.PostEye, true, "Defeat King Slime",
				"The town slime draws a crown in the dirt, then a big slime wearing it. Then it jumps on the drawing.",
				"The town slime had a go on King Slime's throne. It got down again after a minute.")
				.Named("A Crown in the Dirt", "The town slime has made itself bigger. Now it wants King Slime's crown.", "It sat on King Slime's throne for a minute and got down again.")
				.Kill(1, QuestData.Types(NPCID.KingSlime));
			q.Step(QuestStage.Hardmode, true, "Defeat Queen Slime",
				"The town slime is hiding behind you. Queen Slime has come for the throne.",
				"It doesn't want the crown any more. It gave you all of the royal gel and went back to its bucket.")
				.Named("She Wants the Throne", "King Slime is gone and the town slime tried his throne. Now Queen Slime has come for it.", "The town slime gave up on being king. It gave you the royal gel and went back to its bucket.")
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
