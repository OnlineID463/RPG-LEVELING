using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Secrets;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLevelingCalamity
{
	/// <summary>The add-on's easter eggs (Damar, 30 Dec). Keep them out of the README, the patch notes and every tooltip.</summary>
	public class CalamitySecretsPlayer : ModPlayer
	{
		private const int StrikesInARow = 10;
		private const int ViewTicks = 60 * 60;

		private int strikes;
		private bool strikeInTheAir;
		private int viewTicks;

		public void OnStealthStrike()
		{
			if (strikeInTheAir)
				strikes = 0; // the last one never reached the dummy
			strikeInTheAir = true;
		}

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Player.whoAmI != Main.myPlayer || !strikeInTheAir || target.type != TopplingDummy.DummyType || !CalamityStealth.IsStrike(proj))
				return;
			strikeInTheAir = false;
			if (++strikes < StrikesInARow)
				return;
			strikes = 0;
			TopplingDummy.Topple(target.whoAmI);
			((RPGLevelingCalamity)Mod).SendTopple(target.whoAmI);
		}

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			bool admiring = !Player.dead && Player.velocity == Vector2.Zero && Player.HeldItem.type == ItemID.MarshmallowonaStick
				&& TopplingDummy.Crags != null && Player.InModBiome(TopplingDummy.Crags);
			viewTicks = admiring ? viewTicks + 1 : 0;
			if (viewTicks == ViewTicks)
				SecretNet.Show(SecretShow.PlayerSays, Player.whoAmI, "The view's nice, apart from the screaming.", value: SecretVisuals.Pack(new Color(255, 190, 150)));
		}
	}

	/// <summary>The Super Dummy falls over and gets back up. Only the drawing changes.</summary>
	public class TopplingDummy : GlobalNPC
	{
		private const int FallTicks = 18, DownTicks = 90, RiseTicks = 45;

		public static int DummyType { get; private set; } = -1;
		public static ModBiome Crags { get; private set; }

		public override bool InstancePerEntity => true;

		public int Timer;

		// Asked before SetStaticDefaults has run, so it goes by name.
		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) =>
			NPCLoader.GetNPC(npc.type) is ModNPC { Name: "SuperDummyNPC", Mod.Name: "CalamityMod" };

		public override void SetStaticDefaults()
		{
			Mod calamity = ModLoader.GetMod("CalamityMod");
			DummyType = calamity.TryFind("SuperDummyNPC", out ModNPC dummy) ? dummy.Type : -1;
			Crags = calamity.TryFind("BrimstoneCragsBiome", out ModBiome crags) ? crags : null;
		}

		public override void Unload()
		{
			DummyType = -1;
			Crags = null;
		}

		public static void Topple(int npc)
		{
			if (npc >= 0 && npc < Main.maxNPCs && Main.npc[npc].active && Main.npc[npc].TryGetGlobalNPC(out TopplingDummy dummy) && dummy.Timer == 0)
				dummy.Timer = FallTicks + DownTicks + RiseTicks;
		}

		public override void PostAI(NPC npc)
		{
			if (Timer <= 0)
				return;
			Timer--;
			if (Timer == DownTicks + RiseTicks && !Main.dedServ)
			{
				SoundEngine.PlaySound(SoundID.Dig, npc.Center);
				for (int i = 0; i < 12; i++)
					Dust.NewDust(npc.BottomLeft - new Vector2(16f, 6f), npc.width + 32, 6, DustID.Smoke, 0f, -0.5f, 120);
			}
		}

		/// <summary>How far over it is: 0 standing, 1 flat on the ground.</summary>
		public float Lean()
		{
			if (Timer > DownTicks + RiseTicks)
			{
				float t = 1f - (Timer - DownTicks - RiseTicks) / (float)FallTicks;
				return t * t;
			}
			return Timer > RiseTicks ? 1f : MathHelper.SmoothStep(0f, 1f, Timer / (float)RiseTicks);
		}

		private float rotation, offset;

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			(rotation, offset) = (npc.rotation, npc.gfxOffY);
			if (Timer > 0)
			{
				float angle = Lean() * MathHelper.PiOver2;
				npc.rotation += angle * npc.spriteDirection;
				npc.gfxOffY += MathF.Sin(angle) * (npc.height - npc.width) / 2f; // lies on the ground instead of in the air
			}
			return true;
		}

		public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) => (npc.rotation, npc.gfxOffY) = (rotation, offset);
	}
}
