using Terraria;

namespace RPGLeveling.Common.Bosses.Arch
{
	/// <summary>Batch 3: Queen Slime, The Destroyer, The Twins, Skeletron Prime.</summary>
	public partial class ArchMoves
	{
		private static bool AppliesBatch3(int type) => false;

		private bool PartAI3(NPC npc, out bool result)
		{
			result = true;
			return false;
		}

		private void DecideBatch3(NPC npc) { }

		private bool MoveBatch3(NPC npc)
		{
			if (ArchUtil.Server)
				End(npc);
			return true;
		}

		private void PostAIBatch3(NPC npc) { }
	}
}
