using Microsoft.Xna.Framework;
using RPGLeveling.Common.NPCs;
using RPGLeveling.Common.Secrets;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLevelingThorium
{
	/// <summary>The add-on's easter eggs (Damar, 30 Dec). Keep them out of the README, the patch notes and every tooltip.</summary>
	public class ThoriumSecretsPlayer : ModPlayer
	{
		private const int SameSongHits = 50, UnderwaterNotes = 10;
		private const int Rest = 10 * 60 * 60;

		private int sameSong, lastInstrument, underwater, dummyRest, blubRest;

		public override void PostUpdate()
		{
			if (dummyRest > 0)
				dummyRest--;
			if (blubRest > 0)
				blubRest--;
		}

		/// <summary>The Boss Dummy gets bored of one instrument.</summary>
		public void OnDummyHit(NPC dummy)
		{
			int held = Player.HeldItem.type;
			sameSong = held == lastInstrument ? sameSong + 1 : 1;
			lastInstrument = held;
			if (sameSong < SameSongHits || dummyRest > 0)
				return;
			sameSong = 0;
			dummyRest = Rest;
			SecretNet.Show(SecretShow.NpcSays, dummy.whoAmI, "Do you know any other songs?", value: SecretVisuals.Pack(new Color(255, 230, 170)));
		}

		/// <summary>Wind instruments need air.</summary>
		public void OnNote(int buckets)
		{
			bool blowing = (buckets & 1 << SupportWeb.Wind) != 0 && Collision.DrownCollision(Player.position, Player.width, Player.height, Player.gravDir);
			underwater = blowing ? underwater + 1 : 0;
			if (underwater < UnderwaterNotes || blubRest > 0)
				return;
			underwater = 0;
			blubRest = Rest;
			SecretNet.Show(SecretShow.PlayerSays, Player.whoAmI, "Blub blub blub.", value: SecretVisuals.Pack(new Color(150, 210, 255)));
		}
	}

	public class NurseChat : GlobalNPC
	{
		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.Nurse;

		public override void GetChat(NPC npc, ref string chat)
		{
			if ((ModSupport.AddedWeaponMask(Main.LocalPlayer.HeldItem.type) & 1 << SupportWeb.HealingTools) != 0 && Main.rand.NextBool(3))
				chat = "You heal people for free? Do you have any idea what that does to my prices?";
		}
	}
}
