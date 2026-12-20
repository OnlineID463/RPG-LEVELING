using RPGLeveling.Common.Configs;
using Terraria;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Players
{
	/// <summary>
	/// Testing switches from the client config (Damar, 18 Dec): invulnerability and unlimited ammo. They are client
	/// settings, so they only ever affect the player who turned them on. Damage and ammo use are worked out on that
	/// player's own game, which is where these checks run.
	/// </summary>
	public class TestTogglesPlayer : ModPlayer
	{
		private bool Mine => Player.whoAmI == Main.myPlayer;
		private static LevelingClientConfig Client => LevelingClientConfig.Instance;
		/// <summary>Set by "/rpg god" and "/rpg ammo" (single player, this session only).</summary>
		public static bool DevGod, DevAmmo;
		private static bool God => Client.TestInvulnerable || DevGod;

		public override bool FreeDodge(Player.HurtInfo info) => Mine && God;

		public override void PostUpdateEquips()
		{
			if (!Mine || !God)
				return;
			Player.lavaImmune = true;
			Player.noFallDmg = true;
			Player.breath = Player.breathMax; // no drowning
		}

		public override bool CanConsumeAmmo(Item weapon, Item ammo) => !(Mine && (Client.TestUnlimitedAmmo || DevAmmo));
	}
}
