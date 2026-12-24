using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.UI;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Secrets
{
	/// <summary>What a secret shows to the world.</summary>
	public enum SecretShow : byte
	{
		Chat, PlayerSays, NpcSays, NpcEmote, Aura, Notes, Encore, Confetti, GelSplat, Shockwave, Hearts, EclipseRing, ShootingStars, Rainbow, PetFollow, SlimeBounce,
	}

	/// <summary>
	/// Damar's multiplayer rule (24 Dec): others see a secret when it happens where they could see it. Chat reaches
	/// everyone; bubbles and world effects are drawn on every client at their place in the world, so whoever is nearby
	/// sees them; Scan, the character panel and NPC conversations never go through here. One packet type carries all of
	/// it: client -> server -> other clients, with the server moving NPCs where an effect needs it.
	/// </summary>
	public static class SecretNet
	{
		private const int MaxText = 200;

		/// <param name="who">Player or NPC index, depending on the kind.</param>
		public static void Show(SecretShow kind, int who = 0, string text = "", Vector2 at = default, int value = 0)
		{
			Apply(kind, who, text, at, value, Main.myPlayer);
			if (Main.netMode == NetmodeID.MultiplayerClient)
				Send(kind, who, text, at, value, Main.myPlayer, -1, -1);
		}

		internal static void Send(SecretShow kind, int who, string text, Vector2 at, int value, int from, int toWho, int ignore)
		{
			ModPacket p = ModContent.GetInstance<global::RPGLeveling.RPGLeveling>().GetPacket();
			p.Write((byte)global::RPGLeveling.RPGLeveling.MessageType.Secret);
			p.Write((byte)kind);
			p.Write((byte)from);
			p.Write((short)who);
			p.Write(text.Length > MaxText ? text[..MaxText] : text);
			p.WriteVector2(at);
			p.Write(value);
			p.Send(toWho, ignore);
		}

		public static void Receive(BinaryReader r, int sender)
		{
			var kind = (SecretShow)r.ReadByte();
			int from = r.ReadByte();
			int who = r.ReadInt16();
			string text = r.ReadString();
			Vector2 at = r.ReadVector2();
			int value = r.ReadInt32();
			if (Main.netMode == NetmodeID.Server)
				from = sender; // a client only speaks for itself
			if (kind is SecretShow.Aura or SecretShow.PlayerSays)
				who = from;
			Apply(kind, who, text, at, value, from);
			if (Main.netMode == NetmodeID.Server && kind != SecretShow.NpcEmote) // the game sends emotes out itself
				Send(kind, who, text, at, value, from, -1, sender);
		}

		private static NPC NpcAt(int i) => i >= 0 && i < Main.maxNPCs && Main.npc[i].active ? Main.npc[i] : null;

		private static void Apply(SecretShow kind, int who, string text, Vector2 at, int value, int from)
		{
			// State and NPC movement: the server's part (or the local game in single player).
			switch (kind)
			{
				case SecretShow.Aura:
					Main.player[who].GetModPlayer<SecretPlayer>().Auras = (SecretAura)value;
					return;
				case SecretShow.NpcEmote:
					if (Main.netMode != NetmodeID.MultiplayerClient && NpcAt(who) is NPC feeler && value >= 0 && value < EmoteBubbleLoader.EmoteBubbleCount)
						EmoteBubble.NewBubble(value, new WorldUIAnchor(feeler), 120);
					return;
				case SecretShow.Shockwave when Main.netMode != NetmodeID.MultiplayerClient:
					foreach (NPC n in Main.ActiveNPCs)
						if ((n.townNPC || n.CountsAsACritter) && n.velocity.Y == 0f && n.DistanceSQ(at) < 640f * 640f)
							SecretNPC.Hop(n, 6f);
					break;
				case SecretShow.PetFollow when Main.netMode != NetmodeID.MultiplayerClient && NpcAt(who) is NPC pet && NPCID.Sets.IsTownPet[pet.type]:
					pet.GetGlobalNPC<SecretNPC>().Follow(from);
					break;
				case SecretShow.SlimeBounce when Main.netMode != NetmodeID.MultiplayerClient:
					foreach (NPC n in Main.ActiveNPCs)
						if (NPCID.Sets.IsTownSlime[n.type] && n.DistanceSQ(at) < 640f * 640f)
							n.GetGlobalNPC<SecretNPC>().Bounce();
					break;
			}
			if (Main.dedServ)
				return;

			switch (kind)
			{
				case SecretShow.Chat:
					Main.NewText(text, SecretVisuals.Unpack(value));
					break;
				case SecretShow.PlayerSays:
					CombatText.NewText(Main.player[who].getRect(), SecretVisuals.Unpack(value), text, true);
					break;
				case SecretShow.NpcSays:
					if (NpcAt(who) is NPC speaker)
						CombatText.NewText(speaker.getRect(), SecretVisuals.Unpack(value), text);
					break;
				case SecretShow.Encore:
					SecretVisuals.Start(SecretShow.Notes, at, 90);
					if (Main.LocalPlayer.DistanceSQ(at) < Abilities.Bard.Range * Abilities.Bard.Range)
						Main.LocalPlayer.GetModPlayer<SecretPlayer>().RefreshSongs();
					break;
				case SecretShow.Notes:
				case SecretShow.ShootingStars:
					SecretVisuals.Start(kind, at, Math.Clamp(value, 1, 600));
					break;
				default:
					SecretVisuals.Burst(kind, at);
					break;
			}
		}
	}
}
