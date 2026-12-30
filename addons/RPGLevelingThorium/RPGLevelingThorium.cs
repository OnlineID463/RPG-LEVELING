using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLevelingThorium
{
	public class RPGLevelingThorium : Mod
	{
		public override void HandlePacket(BinaryReader reader, int whoAmI)
		{
			// The one message: Guardian Angel. Healer -> server -> the healed player.
			int target = reader.ReadByte();
			float reduction = reader.ReadSingle();
			if (Main.netMode == NetmodeID.Server)
				SendGuard(target, reduction);
			else if (target == Main.myPlayer)
				Main.LocalPlayer.GetModPlayer<SupportPlayer>().Guard(reduction);
		}

		internal void SendGuard(int target, float reduction)
		{
			if (Main.netMode == NetmodeID.SinglePlayer)
				return;
			ModPacket p = GetPacket();
			p.Write((byte)target);
			p.Write(reduction);
			p.Send(Main.netMode == NetmodeID.Server ? target : -1);
		}
	}
}
