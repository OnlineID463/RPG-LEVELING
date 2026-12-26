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
		public int Asker;
		public readonly List<QuestDef> Steps = new();
		/// <summary>What happened, one line per finished step: said at the hand-in and kept in the Journal.</summary>
		public readonly List<string> Story = new();
		public Func<int> Reward;
		/// <summary>Kills added to an ability's counter at the end (the Demolitionist's explosive kills).</summary>
		public string Counter;
		public int CounterAmount;

		public string RewardName => Lang.GetItemNameValue(Reward());
	}

	public static class QuestChains
	{
		public static readonly List<QuestChain> All = new();

		/// <summary>Chance a day that an NPC opens their story instead of asking for something ordinary.</summary>
		public const float OpenChance = 0.5f;

		private static QuestChain New(string id, int asker, string title, Func<int> reward)
		{
			var c = new QuestChain { Id = id, Asker = asker, Title = title, Reward = reward };
			All.Add(c);
			return c;
		}

		private static QuestDef Step(this QuestChain c, QuestStage stage, bool hard, string objective, string voice, string story)
		{
			var q = new QuestDef { Requesters = new[] { c.Asker }, Stage = stage, Hard = hard, Objective = objective, Voice = voice, Kind = QuestKind.Fetch,
				Chain = c, Step = c.Steps.Count, Id = $"chain:{c.Id}:{c.Steps.Count + 1}" };
			c.Steps.Add(q);
			c.Story.Add(story);
			return q;
		}

		public static void Load()
		{
			All.Clear();

			var m = New("shipment", NPCID.Merchant, "The Merchant's Lost Shipment", ModContent.ItemType<Content.Quests.MerchantsPurse>);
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

			foreach (var c in All)
				foreach (var q in c.Steps)
					QuestData.ById[q.Id] = q;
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
			QuestStage.PostEvil => "the Eater of Worlds or Brain of Cthulhu is beaten",
			QuestStage.Hardmode => "Hardmode begins",
			QuestStage.PostPlantera => "Plantera is beaten",
			QuestStage.PostGolem => "Golem is beaten",
			_ => "the world is ready",
		};
	}
}
