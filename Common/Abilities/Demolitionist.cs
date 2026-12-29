using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>Demolitionist (Damar): your explosives hurt you far less, spare the blocks and reach further.</summary>
	public class DemolitionistPlayer : ModPlayer
	{
		public const float SelfDamage = 0.25f;
		public const float BlastSize = 1.25f;

		/// <summary>
		/// An explosive this player fired or threw. In singleplayer, enemy and town NPC shots also carry the player's
		/// number as their owner, so those and traps are ruled out by hand.
		/// </summary>
		public static bool IsOwnExplosive(Projectile p, int player) =>
			p.owner == player && p.friendly && !p.hostile && !p.npcProj && !p.trap
			&& (p.aiStyle == ProjAIStyleID.Explosive || ProjectileID.Sets.Explosive[p.type]);

		public static bool Applies(Projectile p) =>
			p.owner >= 0 && p.owner < Main.maxPlayers && IsOwnExplosive(p, p.owner) && AbilityPlayer.Has(Main.player[p.owner], AbilityId.Demolitionist);

		public override void ModifyHurt(ref Player.HurtModifiers modifiers)
		{
			int i = modifiers.DamageSource.SourceProjectileLocalIndex;
			if (i >= 0 && i < Main.maxProjectiles && Main.projectile[i].owner == Player.whoAmI && Applies(Main.projectile[i]))
				modifiers.FinalDamage *= SelfDamage;
		}

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Player.whoAmI == Main.myPlayer && target.life <= 0 && target.lifeMax > 5 && !target.friendly && !target.SpawnedFromStatue
				&& !NPCs.FargosBosses.IsDummy(target) && IsOwnExplosive(proj, Player.whoAmI))
				Player.GetModPlayer<AbilityPlayer>().Add("explosiveKills");
		}
	}

	public class DemolitionistSystem : ModSystem
	{
		public override void Load()
		{
			On_Projectile.PrepareBombToBlow += (orig, self) =>
			{
				int w = self.width, h = self.height;
				orig(self);
				// It runs again on each of the last few ticks, and always sets the size from scratch, so this can't add up.
				if ((self.width != w || self.height != h) && DemolitionistPlayer.Applies(self))
					self.Resize((int)(self.width * DemolitionistPlayer.BlastSize), (int)(self.height * DemolitionistPlayer.BlastSize));
			};
			On_Projectile.ExplodeTiles += (orig, self, spot, radius, minI, maxI, minJ, maxJ, walls) =>
			{
				if (!DemolitionistPlayer.Applies(self))
					orig(self, spot, radius, minI, maxI, minJ, maxJ, walls);
			};
		}
	}
}
