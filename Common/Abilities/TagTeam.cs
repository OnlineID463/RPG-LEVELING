using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>
	/// Tag Team (Damar, 30 Dec: "a 2% buff for each other player that has hit the enemy up to 6%"). The game doesn't tell a client
	/// who else hit an enemy, so each client says so itself, and only while someone else has the ability equipped.
	/// </summary>
	public class TagTeamPlayer : ModPlayer
	{
		public const float DamagePerPlayer = 0.02f;
		public const int MaxPlayers = 3;

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			if (Main.netMode != NetmodeID.SinglePlayer && AbilityPlayer.Has(Player, AbilityId.TagTeam))
				modifiers.SourceDamage *= 1f + DamagePerPlayer * TagTeamNPC.Of(target).OthersOn(Player);
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI == Main.myPlayer && SomeoneElseHasIt() && TagTeamNPC.Of(target).ShouldTell())
				Send(TagTeamNPC.Root(target).whoAmI);
		}

		private bool SomeoneElseHasIt()
		{
			foreach (Player other in Main.ActivePlayers)
				if (other.whoAmI != Player.whoAmI && AbilityPlayer.Has(other, AbilityId.TagTeam))
					return true;
			return false;
		}

		private static void Send(int npc, int from = -1)
		{
			ModPacket p = ModContent.GetInstance<RPGLeveling>().GetPacket();
			p.Write((byte)RPGLeveling.MessageType.TagTeam);
			p.Write((byte)(from < 0 ? Main.myPlayer : from));
			p.Write((short)npc);
			p.Send(-1, from);
		}

		/// <summary>Client -> server -> the other clients: this player hit that enemy.</summary>
		public static void Receive(BinaryReader reader, int whoAmI)
		{
			int from = reader.ReadByte(), npc = reader.ReadInt16();
			if (npc < 0 || npc >= Main.maxNPCs)
				return;
			if (Main.netMode == NetmodeID.Server)
				Send(npc, whoAmI);
			else if (from < Main.maxPlayers && Main.npc[npc].active)
				TagTeamNPC.Of(Main.npc[npc]).Hit(from);
		}
	}

	/// <summary>Who hit this enemy lately. Kept on the first segment for a worm.</summary>
	public class TagTeamNPC : GlobalNPC
	{
		public const int Window = 3 * 60;
		private const int TellEvery = 60;

		private uint[] lastHit;
		private uint lastTold;

		public override bool InstancePerEntity => true;

		public static NPC Root(NPC npc) => npc.realLife >= 0 && Main.npc[npc.realLife].active ? Main.npc[npc.realLife] : npc;

		public static TagTeamNPC Of(NPC npc) => Root(npc).GetGlobalNPC<TagTeamNPC>();

		public void Hit(int player) => (lastHit ??= new uint[Main.maxPlayers])[player] = Main.GameUpdateCount + 1; // 0 means never

		/// <summary>One message a second for each enemy is enough, as a hit counts for three.</summary>
		public bool ShouldTell()
		{
			if (lastTold != 0 && Main.GameUpdateCount + 1 - lastTold < TellEvery)
				return false;
			lastTold = Main.GameUpdateCount + 1;
			return true;
		}

		public int OthersOn(Player me)
		{
			if (lastHit == null)
				return 0;
			int count = 0;
			foreach (Player other in Main.ActivePlayers)
				if (other.whoAmI != me.whoAmI && (me.team == 0 || other.team == me.team) && lastHit[other.whoAmI] != 0
					&& Main.GameUpdateCount + 1 - lastHit[other.whoAmI] <= Window && ++count == TagTeamPlayer.MaxPlayers)
					break;
			return count;
		}
	}
}
