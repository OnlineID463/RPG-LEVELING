using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Bosses
{
	/// <summary>
	/// The title for finishing the boss rush. Saved per character. It replaces the build title, but a secret title
	/// someone has earned still shows first.
	/// </summary>
	public class RushChampionPlayer : ModPlayer
	{
		public const string TitleName = "Gauntlet Champion";
		public bool Champion;

		/// <summary>Server or single player: tell this player's client it earned the title.</summary>
		public static void Send(Player p)
		{
			if (Main.netMode == NetmodeID.Server)
			{
				ModPacket pk = ModContent.GetInstance<RPGLeveling>().GetPacket();
				pk.Write((byte)RPGLeveling.MessageType.RushChampion);
				pk.Send(p.whoAmI);
			}
			else if (p.whoAmI == Main.myPlayer)
				p.GetModPlayer<RushChampionPlayer>().Award();
		}

		public void Award()
		{
			if (Champion)
				return;
			Champion = true;
			Main.NewText($"New title: {TitleName}", new Color(255, 220, 120));
		}

		public override void SaveData(TagCompound tag)
		{
			if (Champion)
				tag["rushChampion"] = true;
		}

		public override void LoadData(TagCompound tag) => Champion = tag.ContainsKey("rushChampion");

	}
}
