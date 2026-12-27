using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>
	/// Debuff ownership (Damar, 19 Dec): every debuff on an enemy remembers which player put it there, so
	/// Virulence (+10% damage over time) and Lingering Venom (+20% debuff duration) only touch your own debuffs.
	///
	/// The game doesn't say who adds a buff, so the player is taken from what is running at the time: a player's
	/// melee hit (Player.ProcessHitAgainstNPC) or a friendly projectile's hit (Projectile.Damage), which covers
	/// weapons, whips, minions, sentries, accessories like the Magma Stone and the mod's own on-hit effects.
	/// In multiplayer the hit runs on the attacker's client, which tells the server (MessageType.DebuffOwner).
	/// </summary>
	public class DotAbilitiesNPC : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		/// <summary>Debuff type -> player index who last applied it.</summary>
		private readonly Dictionary<int, int> owners = new();
		private float carry;

		/// <summary>The player whose hit is being processed right now, or -1.</summary>
		private static int attacker = -1;

		public override void Load()
		{
			On_Player.ProcessHitAgainstNPC += (orig, self, item, rect, damage, knockBack, npcIndex) =>
			{
				int was = attacker;
				attacker = self.whoAmI;
				try { orig(self, item, rect, damage, knockBack, npcIndex); }
				finally { attacker = was; }
			};
			On_Projectile.Damage += (orig, self) =>
			{
				int was = attacker;
				attacker = self.friendly && !self.hostile && self.owner >= 0 && self.owner < Main.maxPlayers ? self.owner : -1;
				try { orig(self); }
				finally { attacker = was; }
			};
			On_NPC.AddBuff += (orig, self, type, time, quiet) =>
			{
				int who = attacker;
				if (who >= 0 && type > 0 && type < Main.debuff.Length && Main.debuff[type] && !self.buffImmune[type] && !self.friendly)
				{
					Player p = Main.player[who];
					if (p.active && p.GetModPlayer<AbilityPlayer>().Has(AbilityId.LingeringVenom))
						time = (int)(time * 1.2f); // sent to the server with the longer time by the game's own buff message
					SetOwner(self, type, who);
					if (Main.netMode == NetmodeID.MultiplayerClient && who == Main.myPlayer)
					{
						ModPacket packet = ModContent.GetInstance<RPGLeveling>().GetPacket();
						packet.Write((byte)RPGLeveling.MessageType.DebuffOwner);
						packet.Write((short)self.whoAmI);
						packet.Write(type);
						packet.Send();
					}
				}
				orig(self, type, time, quiet);
			};
		}

		/// <summary>Puts a debuff on an enemy as the local player's own, for effects that aren't a hit.</summary>
		public static void AddOwned(NPC npc, int type, int time)
		{
			int was = attacker;
			attacker = Main.myPlayer;
			try { npc.AddBuff(type, time); }
			finally { attacker = was; }
		}

		public static void SetOwner(NPC npc, int buffType, int player)
		{
			if (npc.TryGetGlobalNPC(out DotAbilitiesNPC g))
				g.owners[buffType] = player;
		}

		/// <summary>Who put this debuff on the enemy, or -1.</summary>
		public static int OwnerOf(NPC npc, int buffType) => npc.TryGetGlobalNPC(out DotAbilitiesNPC g) && g.owners.TryGetValue(buffType, out int who) ? who : -1;

		// How hard each vanilla damage-over-time debuff hits (its life regen loss), so a mix of debuffs from
		// different players is split fairly. Anything not listed counts as 8.
		private static int Weight(int type) => type switch
		{
			BuffID.Poisoned => 12,
			BuffID.OnFire => 8,
			BuffID.OnFire3 => 30,
			BuffID.CursedInferno => 48,
			BuffID.Venom => 60,
			BuffID.ShadowFlame => 30,
			BuffID.Frostburn => 16,
			BuffID.Frostburn2 => 50,
			BuffID.Daybreak => 100,
			BuffID.BetsysCurse => 0,
			BuffID.Oiled => 4,
			BuffID.DryadsWardDebuff => 8,
			BuffID.BoneJavelin => 6,
			BuffID.StardustMinionBleed => 20,
			BuffID.TentacleSpike => 6,
			_ => 8,
		};

		public override void UpdateLifeRegen(NPC npc, ref int damage)
		{
			// Enemy life is decided in single player or on the server.
			if (Main.netMode == NetmodeID.MultiplayerClient || npc.lifeRegen >= 0 || npc.friendly || owners.Count == 0)
				return;
			int total = 0, mine = 0;
			for (int i = 0; i < NPC.maxBuffs; i++)
			{
				int type = npc.buffType[i];
				if (type <= 0 || npc.buffTime[i] <= 0 || !Main.debuff[type])
					continue;
				int w = Weight(type);
				total += w;
				if (owners.TryGetValue(type, out int who) && who >= 0 && who < Main.maxPlayers && Main.player[who].active
					&& Main.player[who].GetModPlayer<AbilityPlayer>().Has(AbilityId.Virulence))
					mine += w;
			}
			if (mine == 0 || total == 0)
				return;
			float share = mine / (float)total;
			// lifeRegen counts half-life per second; keep the fraction so small DoTs get the full 10% too.
			float extra = npc.lifeRegen * 0.1f * share + carry;
			int add = (int)extra;
			carry = extra - add;
			npc.lifeRegen += add;
			if (damage > 0)
				damage = Math.Max(damage, (int)Math.Ceiling(damage * (1f + 0.1f * share)));
		}
	}
}
