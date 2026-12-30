using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLevelingFargos
{
	public class RPGLevelingFargos : Mod
	{
		// The only message, client -> server: this player's score against the Mutant. The server makes the tombstones.
		public override void HandlePacket(BinaryReader reader, int whoAmI)
		{
			int deaths = reader.ReadInt32(), wins = reader.ReadInt32();
			if (Main.netMode == NetmodeID.Server)
				Main.player[whoAmI].GetModPlayer<FargosPlayer>().SetScore(deaths, wins);
		}

		internal void SendScore(int deaths, int wins)
		{
			ModPacket p = GetPacket();
			p.Write(deaths);
			p.Write(wins);
			p.Send();
		}
	}
}
