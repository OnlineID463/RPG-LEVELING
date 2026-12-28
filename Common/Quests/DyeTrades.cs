using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Quests
{
	/// <summary>The dyes the Dye Trader pays for his ordinary quests.</summary>
	public static class DyeTrades
	{
		public const int PerDye = 6;

		/// <summary>Whichever colour was brought. A mix of both pays three of each.</summary>
		public static List<(int, int)> OrangeOrTeal(Dictionary<int, int> taken)
		{
			bool orange = taken.ContainsKey(ItemID.OrangeBloodroot), teal = taken.ContainsKey(ItemID.TealMushroom);
			if (orange && teal)
				return new() { (ItemID.OrangeDye, PerDye / 2), (ItemID.TealDye, PerDye / 2) };
			return new() { (teal ? ItemID.TealDye : ItemID.OrangeDye, PerDye) };
		}

		/// <summary>Six of a random rare dye per Strange Plant, the same trade he makes outside of quests, but never the same dye twice.</summary>
		public static List<(int, int)> Strange(Dictionary<int, int> taken)
		{
			// The game's own list (Player.GetDyeTraderReward), so nothing shows up earlier than it should.
			var pool = new List<int> { 3560, 3028, 3041, 3040, 3025, 3190, 3027, 3026, 3554, 3553, 3555, 2872, 3534, 2871 };
			if (Main.hardMode)
			{
				pool.AddRange(new[] { 3039, 3038, 3598, 3597, 3600, 3042, 3533, 3561 });
				if (NPC.downedMechBossAny) pool.AddRange(new[] { 2883, 2869, 2873, 2870 });
				if (NPC.downedPlantBoss) pool.AddRange(new[] { 2878, 2879, 2884, 2885 });
				if (NPC.downedMartians) pool.AddRange(new[] { 2864, 3556 });
				if (NPC.downedMoonlord) pool.Add(3024);
			}
			PlayerLoader.GetDyeTraderReward(Main.LocalPlayer, pool);
			return pool.Distinct().OrderBy(_ => Main.rand.Next()).Take(taken.Values.Sum()).Select(d => (d, PerDye)).ToList();
		}
	}
}
