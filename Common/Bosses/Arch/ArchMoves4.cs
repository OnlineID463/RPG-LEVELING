using Terraria;

namespace RPGLeveling.Common.Bosses.Arch
{
	/// <summary>Batch 4: Plantera, Golem, Duke Fishron, Empress of Light (filled in by the next version).</summary>
	public partial class ArchMoves
	{
		private static bool AppliesBatch4(int type) => false;

		private bool PartAI4(NPC npc, out bool result)
		{
			result = true;
			return false;
		}

		private void DecideBatch4(NPC npc) { }

		private bool MoveBatch4(NPC npc)
		{
			if (ArchUtil.Server)
				End(npc);
			return true;
		}

		private void PostAIBatch4(NPC npc) { }
	}
}
