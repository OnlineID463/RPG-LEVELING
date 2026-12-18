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

		public override bool FreeDodge(Player.HurtInfo info) => Mine && Client.TestInvulnerable;

		public override void PostUpdateEquips()
		{
			if (!Mine || !Client.TestInvulnerable)
				return;
			Player.lavaImmune = true;
			Player.noFallDmg = true;
			Player.breath = Player.breathMax; // no drowning
		}

		public override bool CanConsumeAmmo(Item weapon, Item ammo) => !(Mine && Client.TestUnlimitedAmmo);
	}
}
