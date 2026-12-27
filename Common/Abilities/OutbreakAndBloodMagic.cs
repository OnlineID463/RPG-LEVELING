using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>Outbreak (Damar, 27 Dec): when an enemy dies, the debuffs you put on it jump to up to 3 enemies nearby
	/// for half the time that was left. Runs where enemies die: single player or the server.</summary>
	public class OutbreakNPC : GlobalNPC
	{
		public const int MaxTargets = 3, MinTicks = 30;
		public const float Range = 12 * 16f, TimeKept = 0.5f;

		public override void OnKill(NPC npc)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || npc.friendly || npc.lifeMax <= 5)
				return;
			List<(int Type, int Time, int Owner)> spread = null;
			for (int i = 0; i < NPC.maxBuffs; i++)
			{
				int type = npc.buffType[i], time = (int)(npc.buffTime[i] * TimeKept);
				if (type <= 0 || time < MinTicks || !CanSpread(type))
					continue;
				int who = DotAbilitiesNPC.OwnerOf(npc, type);
				if (who >= 0 && who < Main.maxPlayers && Main.player[who].active && Main.player[who].GetModPlayer<AbilityPlayer>().Has(AbilityId.Outbreak))
					(spread ??= new()).Add((type, time, who));
			}
			if (spread == null)
				return;
			foreach (NPC target in Nearest(npc))
				foreach (var (type, time, owner) in spread)
				{
					int had = target.FindBuffIndex(type);
					if (target.buffImmune[type] || (had >= 0 && target.buffTime[had] >= time))
						continue;
					target.AddBuff(type, time); // the server tells the clients
					DotAbilitiesNPC.SetOwner(target, type, owner);
				}
		}

		/// <summary>Real debuffs only: not whip marks, and not ones that come from something stuck in the enemy.</summary>
		private static bool CanSpread(int type) => Main.debuff[type] && !BuffID.Sets.IsATagBuff[type]
			&& type is not (BuffID.BoneJavelin or BuffID.StardustMinionBleed or BuffID.TentacleSpike or BuffID.BloodButcherer or BuffID.Daybreak or BuffID.DryadsWardDebuff);

		private static List<NPC> Nearest(NPC dead)
		{
			var found = new List<NPC>();
			foreach (NPC n in Main.ActiveNPCs)
				if (n.whoAmI != dead.whoAmI && !n.friendly && !n.townNPC && !n.dontTakeDamage && !n.immortal && n.life > 0 && n.lifeMax > 5
					&& (dead.realLife < 0 || n.realLife != dead.realLife) && n.DistanceSQ(dead.Center) <= Range * Range)
					found.Add(n);
			found.Sort((a, b) => a.DistanceSQ(dead.Center).CompareTo(b.DistanceSQ(dead.Center)));
			if (found.Count > MaxTargets)
				found.RemoveRange(MaxTargets, found.Count - MaxTargets);
			return found;
		}
	}

	/// <summary>Blood Magic (Damar, 27 Dec): mana you're missing for a spell is paid with half as much life, never going
	/// below 20% of max life. Spells paid for that way deal 10% more damage.</summary>
	public class BloodMagicPlayer : ModPlayer
	{
		public const float LifePerMana = 0.5f, LifeFloor = 0.20f, Damage = 1.10f;
		private bool paidWithLife;
		/// <summary>The last spell cast was paid for with life.</summary>
		public bool BloodCast { get; private set; }

		private bool Has() => Player.GetModPlayer<AbilityPlayer>().Has(AbilityId.BloodMagic);

		public override void OnMissingMana(Item item, int neededMana)
		{
			if (Player.whoAmI != Main.myPlayer || Player.dead || !item.CountsAsClass(DamageClass.Magic) || !Has())
				return;
			int missing = neededMana - Player.statMana;
			int cost = (int)Math.Ceiling(missing * LifePerMana);
			if (missing <= 0 || Player.statLife - cost < Player.statLifeMax2 * LifeFloor)
				return; // too low: a Mana Flower can still drink a potion, as normal
			Player.statLife -= cost;
			Player.lifeRegenTime = 0; // like taking a hit, so natural regeneration doesn't pay for the spells
			Player.statMana = neededMana; // the game takes this for the spell right after
			paidWithLife = true;
			for (int i = 0; i < 4; i++)
				Dust.NewDust(Player.position, Player.width, Player.height, DustID.Blood);
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.PlayerLifeMana, -1, -1, null, Player.whoAmI);
		}

		public override void OnConsumeMana(Item item, int manaConsumed)
		{
			BloodCast = paidWithLife;
			paidWithLife = false;
		}

		public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (proj.CountsAsClass(DamageClass.Magic) && Has() && proj.TryGetGlobalProjectile(out BloodMagicProjectile g)
				&& (g.Blood || (Player.channel && BloodCast))) // beams you keep casting pay as they go
				modifiers.SourceDamage *= Damage;
		}
	}

	/// <summary>Remembers which spells were paid for with life.</summary>
	public class BloodMagicProjectile : GlobalProjectile
	{
		public override bool InstancePerEntity => true;
		public bool Blood;

		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			if (projectile.owner != Main.myPlayer || !projectile.friendly)
				return;
			if (source is EntitySource_Parent { Entity: Projectile parent } && parent.TryGetGlobalProjectile(out BloodMagicProjectile g))
				Blood = g.Blood;
			else if (source is EntitySource_ItemUse use && use.Item.mana > 0)
				Blood = Main.LocalPlayer.GetModPlayer<BloodMagicPlayer>().BloodCast;
		}
	}
}
