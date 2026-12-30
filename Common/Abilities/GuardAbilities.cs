using System;
using RPGLeveling.Common.NPCs;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>Guard Dogs, Mana Ward and Grudge (Damar, 30 Dec). All of it runs on the player's own client.</summary>
	public class GuardAbilitiesPlayer : ModPlayer
	{
		public const int RushTicks = 240;
		public const float RushDamage = 0.25f, WardShare = 0.25f, GrudgeDamage = 0.08f;
		public const int ManaPerLife = 2;
		private const float BossRange = 300 * 16f;

		private AbilityPlayer AP => Player.GetModPlayer<AbilityPlayer>();
		private bool Mine => Player.whoAmI == Main.myPlayer;

		// ---------- Guard Dogs ----------
		private int rushTarget = -1, rushType, rushTimer, targetBefore = -1;

		private static int Root(NPC npc) => npc.realLife >= 0 ? npc.realLife : npc.whoAmI;

		private bool Rushing(NPC npc) => rushTimer > 0 && Main.npc[rushTarget].active && Main.npc[rushTarget].type == rushType
			&& Root(npc) == Root(Main.npc[rushTarget]);

		private void Rush(int attacker)
		{
			NPC npc = Main.npc[attacker];
			if (!npc.active || !npc.CanBeChasedBy())
				return;
			if (rushTimer <= 0)
				targetBefore = Player.MinionAttackTargetNPC; // what the player had them on, to go back to
			rushTarget = attacker;
			rushType = npc.type;
			rushTimer = RushTicks;
			Player.MinionAttackTargetNPC = attacker; // the game's own minion target, which it also sends to other players
		}

		private void EndRush()
		{
			// Leave a target the player picked in the meantime alone.
			if (Player.MinionAttackTargetNPC == rushTarget)
				Player.MinionAttackTargetNPC = targetBefore >= 0 && Main.npc[targetBefore].CanBeChasedBy() ? targetBefore : -1;
			rushTimer = 0;
			rushTarget = targetBefore = -1;
		}

		public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
		{
			if ((proj.minion || ProjectileID.Sets.MinionShot[proj.type]) && Rushing(target) && AP.Has(AbilityId.GuardDogs))
				modifiers.SourceDamage *= 1f + RushDamage;
		}

		// ---------- Mana Ward ----------
		private int wardMana;

		/// <summary>Moves a share of the hit to mana, as far as the mana goes. It's only spent once the hit lands (OnHurt), as a
		/// hit can still be dodged after this.</summary>
		public int Ward(int damage)
		{
			wardMana = 0;
			if (!AP.Has(AbilityId.ManaWard))
				return damage;
			int saved = Math.Min((int)(damage * WardShare), Player.statMana / ManaPerLife);
			wardMana = saved * ManaPerLife;
			return damage - saved;
		}

		// ---------- Grudge ----------
		private string grudge = "";
		private int beatenCheck;

		/// <summary>One name for a boss and all its listed parts, the same in every session.</summary>
		private static string KeyOf(NPC npc)
		{
			NPC root = Main.npc[Root(npc)];
			int type = root.active ? root.type : npc.type;
			return MobLevels.BossKey(type) ?? AbilityData.BossKey(type);
		}

		private static bool IsBoss(NPC npc) => BossUtil.IsBoss(npc) || BossUtil.IsEater(npc.type);

		private bool GrudgeBossAlive()
		{
			foreach (NPC n in Main.ActiveNPCs)
				if (IsBoss(n) && KeyOf(n) == grudge)
					return true;
			return false;
		}

		private bool HoldsGrudge(NPC npc)
		{
			if (grudge == "" || !LevelGlobalNPC.IsBossLike(npc) && !BossUtil.IsEater(npc.type))
				return false;
			// A modded boss's hands and such have no link to it, so they count while it's alive.
			return KeyOf(npc) == grudge || ModSupport.IsPart(npc.type) && GrudgeBossAlive();
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			if (AP.Has(AbilityId.Grudge) && HoldsGrudge(target))
				modifiers.SourceDamage *= 1f + GrudgeDamage;
		}

		public override void Kill(double damage, int hitDirection, bool pvp, PlayerDeathReason damageSource)
		{
			if (!Mine || pvp)
				return;
			Systems.DeathXP.FindKiller(damageSource, out int killer, out _);
			NPC boss = killer >= 0 && Main.npc[killer].active && (IsBoss(Main.npc[killer]) || MobLevels.BossKey(Main.npc[killer].type) != null) ? Main.npc[killer] : null;
			// Its minions, its debuffs and anything else that finishes you off in its fight count for the nearest boss.
			float best = BossRange;
			if (boss == null)
				foreach (NPC n in Main.ActiveNPCs)
					if (IsBoss(n) && n.Distance(Player.Center) is float d && d < best)
						(boss, best) = (n, d);
			if (boss == null)
				return;
			AP.Add("bossDeaths");
			string key = KeyOf(boss);
			if (key != grudge && AP.Has(AbilityId.Grudge))
				Main.NewText($"You now hold a grudge against {boss.GivenOrTypeName}.", 255, 160, 110);
			grudge = key;
			beatenCheck = 0;
		}

		/// <summary>A boss was beaten. Looked at a moment later, so one Twin going down doesn't end it while the other fights on.</summary>
		public void BossDown(int npcType)
		{
			if (grudge != "" && (MobLevels.BossKey(npcType) ?? AbilityData.BossKey(npcType)) == grudge)
				beatenCheck = 3;
		}

		// ---------- Shared ----------
		public override void OnHurt(Player.HurtInfo info)
		{
			if (!Mine || info.PvP)
				return;
			if (wardMana > 0)
				Player.statMana = Math.Max(0, Player.statMana - wardMana);
			wardMana = 0;
			Systems.DeathXP.FindKiller(info.DamageSource, out int attacker, out _);
			if (attacker < 0)
				return;
			Item held = Player.HeldItem;
			if (held.damage > 0 && held.CountsAsClass(DamageClass.Magic))
				AP.Add("magicHitsTaken");
			if (AP.Has(AbilityId.GuardDogs))
				Rush(attacker);
		}

		public override void PostUpdate()
		{
			if (!Mine)
				return;
			if (rushTimer > 0 && (--rushTimer == 0 || !Main.npc[rushTarget].active || Main.npc[rushTarget].type != rushType))
				EndRush();
			if (beatenCheck > 0 && --beatenCheck == 0 && !GrudgeBossAlive())
				grudge = "";
		}

		public override void UpdateDead()
		{
			if (rushTimer > 0)
				EndRush();
		}

		public override void SaveData(TagCompound tag)
		{
			if (grudge != "") tag["grudge"] = grudge;
		}

		public override void LoadData(TagCompound tag) => grudge = tag.GetString("grudge");
	}
}
