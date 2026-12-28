using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Quests
{
	/// <summary>The Tax Collector pays in taxes (Damar, 28 Dec): his quests raise what he collects for the next day. He gives no coins or gems, only his cane at the end of his story.
	/// 50% for an ordinary quest, 75% for the first two story steps and 100% for the last one.</summary>
	public class QuestTaxes : ModPlayer
	{
		/// <summary>One full day and night, in the game's own time.</summary>
		public const double Length = Main.dayLength + Main.nightLength;

		// Time left per boost. The highest one running counts; they never add up.
		private readonly Dictionary<int, double> left = new();

		public int Percent => left.Count == 0 ? 0 : left.Keys.Max();

		/// <summary>How much a quest raises his taxes, in percent. 0 for every other NPC.</summary>
		public static int Boost(QuestDef q) => q.Asker != NPCID.TaxCollector ? 0 : q.Chain == null ? 50 : q.LastStep ? 100 : 75;

		public static string Text(int percent) => $"+{percent}% taxes for a day";

		public void OnHandIn(QuestDef q)
		{
			int boost = Boost(q);
			if (boost > 0)
				left[boost] = Length;
		}

		public override void Load() => On_Player.CollectTaxes += Collect;

		private static void Collect(On_Player.orig_CollectTaxes orig, Player self)
		{
			int before = self.taxMoney;
			orig(self);
			int percent = self.GetModPlayer<QuestTaxes>().Percent;
			if (percent > 0 && self.taxMoney > before) // the game's own limit on what he can hold still applies
				self.taxMoney = Math.Max(self.taxMoney, Math.Min(Cap, self.taxMoney + (self.taxMoney - before) * percent / 100));
		}

		private static int Cap => Item.buyPrice(gold: Main.tenthAnniversaryWorld ? 50 : 25);

		// Runs with the world's clock, so sleeping through the night shortens it the same way it speeds up his collecting.
		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer || Main.netMode == NetmodeID.Server || left.Count == 0)
				return;
			foreach (int k in left.Keys.ToList())
				if ((left[k] -= Main.dayRate) <= 0)
					left.Remove(k);
		}

		public override void SaveData(TagCompound tag)
		{
			if (left.Count == 0)
				return;
			tag["taxBoost"] = left.Keys.ToList();
			tag["taxBoostLeft"] = left.Values.ToList();
		}

		public override void LoadData(TagCompound tag)
		{
			left.Clear();
			var k = tag.GetList<int>("taxBoost");
			var v = tag.GetList<double>("taxBoostLeft");
			for (int i = 0; i < k.Count && i < v.Count; i++)
				left[k[i]] = v[i];
		}
	}
}
