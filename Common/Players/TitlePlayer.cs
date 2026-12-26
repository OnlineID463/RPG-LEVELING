using System.Collections.Generic;
using System.Linq;
using RPGLeveling.Common.Abilities;
using RPGLeveling.Common.Bosses;
using RPGLeveling.Common.Secrets;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Players
{
	/// <summary>
	/// Every title this character has earned, kept for good, and the one they picked to wear (Damar, 26 Dec).
	/// Only earned titles are ever listed: nothing shows or hints at the ones still locked. Lives on the owner's
	/// client and is saved with the character; other players see the worn title through the Overview snapshot.
	/// </summary>
	public class TitlePlayer : ModPlayer
	{
		/// <summary>A build title has to last this many seconds, so points passing through a build don't earn its name.</summary>
		private const int HoldSeconds = 5;

		private readonly List<string> earned = new();
		private string building;
		private int held;

		/// <summary>Oldest first.</summary>
		public IReadOnlyList<string> Earned => earned;

		/// <summary>The earned title being worn, or null to follow the build as before.</summary>
		public string Chosen { get; private set; }

		public void Earn(string title)
		{
			if (!string.IsNullOrWhiteSpace(title) && !earned.Contains(title))
				earned.Add(title);
		}

		/// <summary>Wears an earned title. Null goes back to the automatic one; anything not earned is ignored.</summary>
		public void Choose(string title)
		{
			if (title == null || earned.Contains(title))
				Chosen = title;
		}

		public override void OnEnterWorld()
		{
			building = null;
			held = 0;
			// Secrets found before titles were kept still count.
			foreach (SecretId id in Player.GetModPlayer<SecretPlayer>().Found)
				Earn(SecretPlayer.TitleOf(id, Player.name));
		}

		public override void PostUpdate()
		{
			if (Player.whoAmI == Main.myPlayer && !Main.dedServ && Main.GameUpdateCount % 60 == 0)
				Watch();
		}

		/// <summary>Once a second: keeps every title the character qualifies for right now, worn or not.</summary>
		public void Watch()
		{
			var ap = Player.GetModPlayer<AbilityPlayer>();
			foreach (var (title, set) in SecretData.TitleSets)
				if (set.All(ap.Has))
					Earn(title);
			if (Player.GetModPlayer<RushChampionPlayer>().Champion)
				Earn(RushChampionPlayer.TitleName);

			string now = BuildTitle.FromBuild(Player);
			held = now == building ? held + 1 : 0;
			building = now;
			if (held >= HoldSeconds)
				Earn(now);
		}

		public override void SaveData(TagCompound tag)
		{
			if (earned.Count > 0)
				tag["titles"] = earned.ToList();
			if (Chosen != null)
				tag["titleWorn"] = Chosen;
		}

		public override void LoadData(TagCompound tag)
		{
			earned.Clear();
			foreach (string t in tag.GetList<string>("titles"))
				Earn(t);
			Chosen = null;
			if (tag.ContainsKey("titleWorn"))
				Choose(tag.GetString("titleWorn"));
		}
	}
}
