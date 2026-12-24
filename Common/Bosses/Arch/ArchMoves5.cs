using Terraria;

namespace RPGLeveling.Common.Bosses.Arch
{
	/// <summary>Batch 5: Lunatic Cultist and Moon Lord (filled in by the next version).</summary>
	public partial class ArchMoves
	{
		private static bool AppliesBatch5(int type) => false;

		private bool PartAI5(NPC npc, out bool result)
		{
			result = true;
			return false;
		}

		private void DecideBatch5(NPC npc) { }

		private bool MoveBatch5(NPC npc)
		{
			if (ArchUtil.Server)
				End(npc);
			return true;
		}

		private void PostAIBatch5(NPC npc) { }
	}
}
