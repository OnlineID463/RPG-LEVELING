using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Players
{
	/// <summary>
	/// Where this character keeps the Scan panel. By default it sits beside the hotbar (moving right while the
	/// inventory is open). Clicking the small move icon on the panel unlocks it so it can be dragged anywhere;
	/// right-clicking the icon puts it back in its default spot.
	/// </summary>
	public class ScanPositionPlayer : ModPlayer
	{
		public bool Custom, Unlocked;
		public float X, Y;

		public override void SaveData(TagCompound tag)
		{
			tag["scanCustom"] = Custom;
			tag["scanX"] = X;
			tag["scanY"] = Y;
		}

		public override void LoadData(TagCompound tag)
		{
			Custom = tag.GetBool("scanCustom");
			X = tag.GetFloat("scanX");
			Y = tag.GetFloat("scanY");
		}
	}
}
