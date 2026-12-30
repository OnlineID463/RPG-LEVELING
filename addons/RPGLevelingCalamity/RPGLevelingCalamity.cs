using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLevelingCalamity
{
	public class RPGLevelingCalamity : Mod
	{
		internal enum Message : byte { Vanish, Topple }

		public override void HandlePacket(BinaryReader reader, int whoAmI)
		{
			switch ((Message)reader.ReadByte())
			{
				case Message.Vanish:
					// Client -> server: enemies pick their targets there.
					if (Main.netMode == NetmodeID.Server)
						Main.player[whoAmI].GetModPlayer<CalamityAbilitiesPlayer>().Vanish();
					break;
				case Message.Topple:
				{
					// Client -> server -> the other clients.
					int npc = reader.ReadByte();
					if (Main.netMode == NetmodeID.Server)
						SendTopple(npc, whoAmI);
					else
						TopplingDummy.Topple(npc);
					break;
				}
			}
		}

		internal void SendVanish()
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
				return;
			ModPacket p = GetPacket();
			p.Write((byte)Message.Vanish);
			p.Send();
		}

		internal void SendTopple(int npc, int ignore = -1)
		{
			if (Main.netMode == NetmodeID.SinglePlayer)
				return;
			ModPacket p = GetPacket();
			p.Write((byte)Message.Topple);
			p.Write((byte)npc);
			p.Send(-1, ignore);
		}
	}
}
