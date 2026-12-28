using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.GameContent.Achievements;
using Terraria.GameContent.Events;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Quests
{
	/// <summary>The Party Girl's third step throws the party itself: the day it's picked up, or the next one if it's night (Damar, 28 Dec).
	/// The server (or single player) keeps the plan. It is saved with the world.</summary>
	public class QuestParty : ModSystem
	{
		private static readonly Color Pink = new(255, 0, 160); // the game's own party message color
		private static bool planned;

		public static bool Planned => planned;

		private static bool StartsParty(QuestDef q) => q.Chain?.Id == "party" && q.LastStep;

		/// <summary>Called on the player's own game when a quest is picked up.</summary>
		public static void OnAccept(QuestDef q)
		{
			if (!StartsParty(q))
				return;
			if (!Main.dayTime)
				Main.NewText("The Party Girl's party starts in the morning!", Pink);
			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				ModPacket p = ModContent.GetInstance<global::RPGLeveling.RPGLeveling>().GetPacket();
				p.Write((byte)global::RPGLeveling.RPGLeveling.MessageType.QuestParty);
				p.Send();
			}
			else
				Plan();
		}

		public static void Plan() => planned = true;

		// Runs after the game's own dawn check, so a natural party that morning counts and isn't doubled.
		public override void PostUpdateTime()
		{
			if (!planned || Main.netMode == NetmodeID.MultiplayerClient || !Main.dayTime)
				return;
			if (BirthdayParty.PartyIsUp)
			{
				planned = false;
				return;
			}
			// She hosts it. If she's dead at dawn, the party waits until she's back.
			int host = NPC.FindFirstNPC(NPCID.PartyGirl);
			if (host < 0)
				return;
			planned = false;
			BirthdayParty.GenuineParty = true;
			BirthdayParty.CelebratingNPCs.Clear();
			BirthdayParty.CelebratingNPCs.Add(host);
			NPC.freeCake = true;
			ChatHelper.BroadcastChatMessage(NetworkText.FromKey("Game.BirthdayParty_1", Main.npc[host].GetGivenOrTypeNetName()), Pink);
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
			else
				AchievementsHelper.NotifyProgressionEvent(25); // what the game sends when a party starts
		}

		public override void ClearWorld() => planned = false;

		public override void SaveWorldData(TagCompound tag)
		{
			if (planned)
				tag["partyPlanned"] = true;
		}

		public override void LoadWorldData(TagCompound tag) => planned = tag.GetBool("partyPlanned");
	}
}
