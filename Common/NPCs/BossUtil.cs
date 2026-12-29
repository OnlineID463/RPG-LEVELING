using Terraria;
using Terraria.ID;

namespace RPGLeveling.Common.NPCs
{
	/// <summary>Small questions about bosses that several parts of the mod ask.</summary>
	public static class BossUtil
	{
		/// <summary>The main NPC of a listed boss (not a part).</summary>
		public static bool IsMainBoss(NPC npc) => npc.boss && MobLevels.BossKey(npc.type) != null && !LevelGlobalNPC.IsBossPart(npc);

		/// <summary>The Eater of Worlds' segments aren't flagged as a boss in vanilla, so they're counted here by type.</summary>
		public static bool IsEater(int type) => type is NPCID.EaterofWorldsHead or NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail;

		public static bool AnyBossAlive(int except = -1)
		{
			foreach (NPC n in Main.ActiveNPCs)
				if ((n.boss || IsEater(n.type)) && n.whoAmI != except)
					return true;
			return false;
		}
	}
}
