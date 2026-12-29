using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using RPGLeveling.Common.Configs;
using RPGLeveling.Common.Players;
using RPGLeveling.Common.Projectiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Systems
{
	/// <summary>
	/// Damar (26 Dec): dying costs part of your progress toward the next level, and the enemy that killed you holds half
	/// of it until someone kills it. Who holds what is decided by the server (or single player) and sent with the world
	/// data, so late joiners get it too. It is kept per NPC slot, not on the NPC, because some enemies (Eater of Worlds
	/// segments, wall crawlers) reset their own data when they change type.
	/// </summary>
	public class DeathXP : ModSystem
	{
		public struct Entry
		{
			public byte Owner;
			public short Npc;
			public long Amount;
		}

		private static readonly List<Entry> held = new();

		// Server: which spawn each NPC slot is on, and what spawned it, so a shot whose owner is gone can't blame a newcomer.
		private static readonly int[] spawnId = new int[Main.maxNPCs + 1];
		private static readonly int[] parent = new int[Main.maxNPCs + 1];
		private static readonly int[] parentId = new int[Main.maxNPCs + 1];
		private static int nextId;

		private static LevelingConfig Cfg => LevelingConfig.Instance;
		private static bool Authority => Main.netMode != NetmodeID.MultiplayerClient;

		public static int SpawnIdOf(int npc) => npc >= 0 && npc < Main.maxNPCs ? spawnId[npc] : 0;

		public static int LossPercent => !Cfg.DeathXPLoss ? 0
			: Main.masterMode ? Cfg.DeathXPLossMaster : Main.expertMode ? Cfg.DeathXPLossExpert : Cfg.DeathXPLossClassic;

		public override void ClearWorld() => held.Clear();

		// ---------- Dying ----------

		/// <summary>The dying player's own game: who dealt the killing blow (-1 for lava, falls, traps and debuffs).</summary>
		public static void FindKiller(PlayerDeathReason reason, out int npc, out int id)
		{
			npc = -1;
			id = 0; // 0 = whatever is in that slot now
			if (reason == null)
				return;
			if (reason.SourceNPCIndex >= 0 && reason.SourceNPCIndex < Main.maxNPCs)
				npc = reason.SourceNPCIndex;
			else if (reason.SourceProjectileLocalIndex >= 0 && reason.SourceProjectileLocalIndex < Main.maxProjectiles
				&& Main.projectile[reason.SourceProjectileLocalIndex].TryGetGlobalProjectile(out LevelGlobalProjectile g) && g.SourceNPC >= 0)
			{
				npc = g.SourceNPC;
				id = g.SourceId;
			}
		}

		/// <summary>Sends a death to whoever keeps the list. Also sent when nothing can be won back, as a new death replaces the old one.</summary>
		public static void ReportDeath(int player, long amount, int npc, int id)
		{
			if (Authority)
			{
				Died(player, amount, npc, id);
				return;
			}
			ModPacket p = ModContent.GetInstance<RPGLeveling>().GetPacket();
			p.Write((byte)RPGLeveling.MessageType.DeathXPLost);
			p.Write(amount);
			p.Write((short)npc);
			p.Write(id);
			p.Send();
		}

		public static void Died(int player, long amount, int npc, int id)
		{
			bool changed = held.RemoveAll(e => e.Owner == player) > 0;
			npc = Holder(npc, id);
			if (npc >= 0 && amount > 0)
			{
				held.Add(new Entry { Owner = (byte)player, Npc = (short)npc, Amount = amount });
				changed = true;
				Tell(player, npc, amount, Note.Held);
			}
			if (changed)
				Sync();
		}

		/// <summary>The enemy to mark: the head of a worm, the boss behind its parts, and whoever fired an enemy that is really a shot.</summary>
		private static int Holder(int npc, int id)
		{
			for (int step = 0; step < 4; step++)
			{
				if (npc < 0 || npc >= Main.maxNPCs || !Main.npc[npc].active || id != 0 && spawnId[npc] != id)
					return -1;
				NPC n = Main.npc[npc];
				if (n.realLife >= 0 && n.realLife != npc && n.realLife < Main.maxNPCs && Main.npc[n.realLife].active)
				{
					npc = n.realLife;
					id = 0;
					continue;
				}
				int boss = BossOf(n);
				if (boss >= 0)
					return boss;
				bool shot = NPCID.Sets.ProjectileNPC[n.type] || n.ModNPC?.Mod is RPGLeveling;
				if (!shot || parent[npc] < 0)
					return npc;
				id = parentId[npc];
				npc = parent[npc];
			}
			return npc;
		}

		private static int BossOf(NPC n) => n.type switch
		{
			NPCID.SkeletronHand => Find(NPCID.SkeletronHead),
			NPCID.PrimeCannon or NPCID.PrimeSaw or NPCID.PrimeVice or NPCID.PrimeLaser => Find(NPCID.SkeletronPrime),
			NPCID.PlanterasHook or NPCID.PlanterasTentacle => Find(NPCID.Plantera),
			NPCID.GolemHead or NPCID.GolemHeadFree or NPCID.GolemFistLeft or NPCID.GolemFistRight => Find(NPCID.Golem),
			NPCID.MoonLordHand or NPCID.MoonLordHead or NPCID.MoonLordFreeEye => Find(NPCID.MoonLordCore),
			NPCID.CultistBossClone => Find(NPCID.CultistBoss),
			_ => -1,
		};

		private static int Find(int type) => NPC.FindFirstNPC(type);

		// ---------- Winning it back ----------

		/// <summary>Server or single player: this enemy was killed. Pays exactly what it held, with no bonus of any kind.</summary>
		public static void Killed(NPC npc)
		{
			if (held.Count == 0)
				return;
			bool changed = false;
			for (int i = held.Count - 1; i >= 0; i--)
			{
				Entry e = held[i];
				if (e.Npc != npc.whoAmI)
					continue;
				held.RemoveAt(i);
				changed = true;
				if (CanCollect(Main.player[e.Owner], npc))
					Tell(e.Owner, npc.whoAmI, e.Amount, Note.Won);
				else
					Tell(e.Owner, npc.whoAmI, e.Amount, Note.Gone);
			}
			if (changed)
				Sync();
		}

		/// <summary>The owner has to be alive, and near whoever made the kill if that was a teammate.</summary>
		private static bool CanCollect(Player owner, NPC npc)
		{
			if (!owner.active || owner.dead)
				return false;
			if (Main.netMode == NetmodeID.SinglePlayer || npc.lastInteraction == owner.whoAmI)
				return true;
			float range = Cfg.DeathXPTeammateRangeTiles * 16f;
			Vector2 at = npc.lastInteraction >= 0 && npc.lastInteraction < Main.maxPlayers && Main.player[npc.lastInteraction].active
				? Main.player[npc.lastInteraction].Center : npc.Center;
			return owner.DistanceSQ(at) <= range * range;
		}

		/// <summary>
		/// Damar (26 Dec): an ordinary enemy holding XP waits for its owner. The game removes enemies as soon as no player is
		/// near, so after a far respawn there was nothing left to win back. Bosses and their parts still leave as usual.
		/// </summary>
		public static bool Waits(NPC npc)
		{
			if (held.Count == 0 || NPCs.LevelGlobalNPC.IsBossPart(npc))
				return false;
			int at = npc.realLife >= 0 && npc.realLife < Main.maxNPCs ? npc.realLife : npc.whoAmI; // all of a worm stays
			if (NPCs.BossUtil.IsBoss(npc) || NPCs.BossUtil.IsBoss(Main.npc[at]))
				return false;
			foreach (Entry e in held)
				if (e.Npc == at)
					return true;
			return false;
		}

		/// <summary>An enemy that left without being killed takes the XP with it.</summary>
		public override void PostUpdateNPCs()
		{
			if (!Authority || held.Count == 0)
				return;
			bool changed = false;
			for (int i = held.Count - 1; i >= 0; i--)
			{
				Entry e = held[i];
				if (Main.npc[e.Npc].active && Main.player[e.Owner].active)
					continue;
				held.RemoveAt(i);
				changed = true;
				if (Main.player[e.Owner].active)
					Tell(e.Owner, e.Npc, e.Amount, Note.Gone);
			}
			if (changed)
				Sync();
		}

		internal static void Spawned(NPC npc, IEntitySource source)
		{
			int i = npc.whoAmI;
			if (!Authority || i < 0 || i >= Main.maxNPCs)
				return;
			// The slot was freed and filled again within one tick: the old enemy is gone.
			bool changed = false;
			for (int k = held.Count - 1; k >= 0; k--)
				if (held[k].Npc == i)
				{
					Entry e = held[k];
					held.RemoveAt(k);
					changed = true;
					Tell(e.Owner, i, e.Amount, Note.Gone);
				}
			spawnId[i] = ++nextId;
			parent[i] = -1;
			parentId[i] = 0;
			if (source is EntitySource_Parent { Entity: NPC p } && p.whoAmI != i)
			{
				parent[i] = p.whoAmI;
				parentId[i] = SpawnIdOf(p.whoAmI);
			}
			else if (source is EntitySource_Parent { Entity: Projectile shot } && shot.TryGetGlobalProjectile(out LevelGlobalProjectile g) && g.SourceNPC != i)
			{
				parent[i] = g.SourceNPC;
				parentId[i] = g.SourceId;
			}
			if (changed)
				Sync();
		}

		// ---------- Telling the player ----------

		public enum Note : byte { Held, Won, Gone }

		private static void Tell(int player, int npc, long amount, Note note)
		{
			string name = Main.npc[npc].GivenOrTypeName;
			if (Main.netMode == NetmodeID.SinglePlayer)
			{
				Hear(note, amount, name);
				return;
			}
			ModPacket p = ModContent.GetInstance<RPGLeveling>().GetPacket();
			p.Write((byte)RPGLeveling.MessageType.DeathXPNote);
			p.Write((byte)note);
			p.Write(amount);
			p.Write((short)Main.npc[npc].netID);
			p.Send(player);
		}

		public static void Hear(Note note, long amount, string name)
		{
			switch (note)
			{
				case Note.Held:
					Main.NewText($"{name} is holding {amount:N0} of it. Kill it to win that back.", Color.Orange);
					break;
				case Note.Won:
					Main.LocalPlayer.GetModPlayer<LevelPlayer>().RecoverXP(amount);
					break;
				case Note.Gone:
					Main.NewText($"The {amount:N0} XP held by {name} is gone.", Color.Gray);
					break;
			}
		}

		/// <summary>Scan's text for an enemy holding XP, or null. Your own XP comes first.</summary>
		public static string ScanTag(NPC npc)
		{
			if (held.Count == 0)
				return null;
			int at = npc.realLife >= 0 ? npc.realLife : npc.whoAmI;
			bool eater = NPCs.BossUtil.IsEater(npc.type);
			string other = null;
			foreach (Entry e in held)
			{
				if (e.Npc != at && !(eater && NPCs.BossUtil.IsEater(Main.npc[e.Npc].type)))
					continue;
				if (e.Owner == Main.myPlayer)
					return $"Holding {e.Amount:N0} XP";
				other = $"Holding {e.Amount:N0} XP ({Main.player[e.Owner].name})";
			}
			return other;
		}

		// ---------- Multiplayer ----------

		private static void Sync()
		{
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
		}

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write((byte)held.Count);
			foreach (Entry e in held)
			{
				writer.Write(e.Owner);
				writer.Write(e.Npc);
				writer.Write(e.Amount);
			}
		}

		public override void NetReceive(BinaryReader reader)
		{
			held.Clear();
			int n = reader.ReadByte();
			for (int i = 0; i < n; i++)
				held.Add(new Entry { Owner = reader.ReadByte(), Npc = reader.ReadInt16(), Amount = reader.ReadInt64() });
		}
	}

	/// <summary>Tells the list above about spawns and kills.</summary>
	public class DeathXPNPC : GlobalNPC
	{
		public override void OnSpawn(NPC npc, IEntitySource source) => DeathXP.Spawned(npc, source);

		public override bool CheckActive(NPC npc) => !DeathXP.Waits(npc);

		/// <summary>
		/// While nobody alive is near, a waiting enemy stays where it is. Otherwise it wanders off, and worms dig themselves
		/// out of the world as soon as the player they hunted is dead.
		/// </summary>
		public override bool PreAI(NPC npc)
		{
			if (!DeathXP.Waits(npc))
				return true;
			const float wake = 120 * 16f;
			foreach (Player p in Main.ActivePlayers)
				if (!p.dead && p.DistanceSQ(npc.Center) < wake * wake)
					return true;
			npc.velocity.X = 0f;
			if (npc.noGravity)
				npc.velocity.Y = 0f;
			return false;
		}

		public override void OnKill(NPC npc) => DeathXP.Killed(npc);
	}
}
