using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLevelingThorium
{
	/// <summary>What a healer tells the player they healed. Healer -> server -> that player.</summary>
	public enum ThoriumMessage : byte { Guard, Soothe, Overflow }

	public class RPGLevelingThorium : Mod
	{
		public override void HandlePacket(BinaryReader reader, int whoAmI)
		{
			var kind = (ThoriumMessage)reader.ReadByte();
			int target = reader.ReadByte();
			float value = reader.ReadSingle();
			if (Main.netMode == NetmodeID.Server)
				Send(kind, target, value);
			else if (target == Main.myPlayer)
			{
				if (kind == ThoriumMessage.Guard)
					Main.LocalPlayer.GetModPlayer<SupportPlayer>().Guard(value);
				else if (kind == ThoriumMessage.Overflow)
					Main.LocalPlayer.GetModPlayer<ThoriumAbilitiesPlayer>().Overflow();
				else
					Main.LocalPlayer.GetModPlayer<ThoriumAbilitiesPlayer>().Soothe();
			}
		}

		internal void Send(ThoriumMessage kind, int target, float value = 0f)
		{
			if (Main.netMode == NetmodeID.SinglePlayer)
				return;
			ModPacket p = GetPacket();
			p.Write((byte)kind);
			p.Write((byte)target);
			p.Write(value);
			p.Send(Main.netMode == NetmodeID.Server ? target : -1);
		}
	}
}
