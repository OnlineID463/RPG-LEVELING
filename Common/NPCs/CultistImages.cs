using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Bosses.Arch;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.NPCs
{
	/// <summary>
	/// The Lunatic Cultist's ritual (Scan rule, every fight): without Scan the clones are drawn solid like him and only
	/// flicker for 0.25 s every 1.6 s; he never flickers; nobody shows a name or life on hover. With Scan the clones stay
	/// faint.
	/// </summary>
	public class CultistImages : GlobalNPC
	{
		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type is NPCID.CultistBoss or NPCID.CultistBossClone;

		public override void PostAI(NPC npc)
		{
			if (!Main.dedServ)
				npc.ShowNameOnHover = !NPC.AnyNPCs(NPCID.CultistBossClone) || ArchUtil.LocalScan;
		}

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!NPC.AnyNPCs(NPCID.CultistBossClone))
				return true;
			// Everyone is drawn the same way, with his own texture, so the clones' shimmer doesn't give them away.
			Main.instance.LoadNPC(NPCID.CultistBoss);
			Texture2D tex = TextureAssets.Npc[NPCID.CultistBoss].Value;
			Rectangle f = npc.frame;
			float alpha = 1f;
			if (npc.type == NPCID.CultistBossClone && ArchUtil.TellShowing(1.6f, 0.25f, npc.whoAmI * 0.37f))
				alpha = 0.45f;
			Color c = Lighting.GetColor(npc.Center.ToTileCoordinates()) * alpha;
			spriteBatch.Draw(tex, npc.Center - screenPos + new Vector2(0f, npc.gfxOffY), f, c, npc.rotation, f.Size() / 2f, npc.scale,
				npc.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
			return false;
		}
	}
}
