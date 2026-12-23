using System.IO;
using RPGLeveling.Common.NPCs;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Projectiles
{
	/// <summary>Hostile projectiles carry the level of the enemy that fired them.</summary>
	public class LevelGlobalProjectile : GlobalProjectile
	{
		public int SourceLevel;

		public override bool InstancePerEntity => true;

		public override bool AppliesToEntity(Projectile entity, bool lateInstantiation) => lateInstantiation && entity.hostile;

		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			if (source is not EntitySource_Parent { Entity: NPC npc })
				return;
			int level = LevelGlobalNPC.LevelOf(npc);
			if (level <= 0)
				return;

			SourceLevel = level;
			// Runs where the projectile is made (the server in multiplayer); the damage is synced with the projectile.
			projectile.damage = (int)(projectile.damage * MobLevels.DamageFor(npc, level) * LevelGlobalNPC.VariantDamage(npc));
		}

		public override void SendExtraAI(Projectile projectile, BitWriter bitWriter, BinaryWriter binaryWriter)
		{
			binaryWriter.Write((short)SourceLevel);
		}

		public override void ReceiveExtraAI(Projectile projectile, BitReader bitReader, BinaryReader binaryReader)
		{
			SourceLevel = binaryReader.ReadInt16();
		}
	}
}
