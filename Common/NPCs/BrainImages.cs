using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Bosses;
using RPGLeveling.Common.Bosses.Arch;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.NPCs
{
	/// <summary>
	/// The Scan rule for the normal Brain of Cthulhu's Expert images: the game draws the real Brain solid and the images
	/// faint, which gives it away. Without Scan everything is drawn equally faint, and the real one shows solid only briefly.
	/// </summary>
	public class BrainImages : GlobalNPC
	{
		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.BrainofCthulhu;

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			// Tempered Brains draw their own illusions (CalamityPort).
			if (npc.IsABestiaryIconDummy || LevelGlobalNPC.VariantOf(npc) != BossVariant.Normal
				|| !Main.expertMode || npc.life >= npc.lifeMax || ArchUtil.LocalScan)
				return true;
			Texture2D tex = TextureAssets.Npc[npc.type].Value;
			Vector2 origin = npc.frame.Size() / 2f;
			void Draw(Vector2 center, Color c) =>
				spriteBatch.Draw(tex, center - screenPos + new Vector2(0, npc.gfxOffY), npc.frame, c, npc.rotation, origin, npc.scale, SpriteEffects.None, 0f);

			float fade = 2f * (1f - (float)npc.life / npc.lifeMax);
			fade = Math.Max(MathHelper.Clamp(fade * fade, 0f, 1f), 0.35f);
			Player me = Main.LocalPlayer;
			float dx = Math.Abs(npc.Center.X - me.Center.X), dy = Math.Abs(npc.Center.Y - me.Center.Y);
			for (int i = 0; i < 4; i++)
			{
				Vector2 at = new Vector2(me.Center.X + (i == 0 || i == 2 ? dx : -dx), me.Center.Y + (i < 2 ? dy : -dy));
				Draw(at, npc.GetAlpha(Lighting.GetColor(at.ToTileCoordinates())) * fade);
			}
			if (ArchUtil.TellShowing(1.1f, 0.35f))
				Draw(npc.Center, npc.GetAlpha(drawColor));
			return false;
		}
	}
}
