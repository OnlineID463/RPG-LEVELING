using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Abilities;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.NPCs
{
	/// <summary>Enemy life (health bars, boss bars, hover text) is only visible with Scan equipped.</summary>
	public static class ScanVisibility
	{
		public static bool CanSeeEnemyLife
		{
			get
			{
				if (Main.dedServ || Main.gameMenu || Main.myPlayer < 0)
					return true;
				var player = Main.LocalPlayer;
				return player != null && player.active && player.GetModPlayer<AbilityPlayer>().Has(AbilityId.Scan);
			}
		}

		/// <summary>
		/// The Scan rule for illusions (Damar, 24 Dec): with Scan the tell is always shown; without it the same tell
		/// only flashes for <paramref name="on"/> seconds every <paramref name="period"/> seconds.
		/// </summary>
		public static bool TellShowing(float period, float on, float offset = 0f) =>
			CanSeeEnemyLife || (Main.GlobalTimeWrappedHourly + offset) % period < on;

		public static bool IsEnemy(NPC npc) => npc != null && !npc.friendly && !npc.townNPC && npc.lifeMax > 5;
	}

	public class ScanHealthBarNPC : GlobalNPC
	{
		public override bool? DrawHealthBar(NPC npc, byte hbPosition, ref float scale, ref Vector2 position)
		{
			if (ScanVisibility.IsEnemy(npc) && !ScanVisibility.CanSeeEnemyLife)
				return false;
			return null;
		}
	}

	public class ScanBossBar : GlobalBossBar
	{
		// Damar (18 Dec): the game's big boss bar is off for everyone, Scan or not (server config, on by default).
		// Scan's own panel is the only boss life display.
		public override bool PreDraw(SpriteBatch spriteBatch, NPC npc, ref BossBarDrawParams drawParams)
			=> !Configs.LevelingConfig.Instance.HideBossLifeBars && ScanVisibility.CanSeeEnemyLife;
	}

	/// <summary>Vanilla adds "life/max" to an enemy's hover name; hide it without Scan.</summary>
	public class ScanHoverText : ModSystem
	{
		public override void Load()
		{
			if (!Main.dedServ)
				On_Main.HoverOverNPCs += HideLifeOnHover;
		}

		private static void HideLifeOnHover(On_Main.orig_HoverOverNPCs orig, Main self, Rectangle mouseRectangle)
		{
			if (ScanVisibility.CanSeeEnemyLife)
			{
				orig(self, mouseRectangle);
				return;
			}
			// The game skips the life numbers for NPCs that can't take damage; flag enemies for this call only.
			var changed = Changed;
			changed.Clear();
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC n = Main.npc[i];
				if (n.active && !n.dontTakeDamage && ScanVisibility.IsEnemy(n))
				{
					n.dontTakeDamage = true;
					changed.Add(i);
				}
			}
			try { orig(self, mouseRectangle); }
			finally
			{
				foreach (int i in changed)
					Main.npc[i].dontTakeDamage = false;
				changed.Clear();
			}
		}

		// Reused every frame instead of allocating a new list (this runs every frame without Scan).
		private static readonly System.Collections.Generic.List<int> Changed = new(Main.maxNPCs);
	}
}
