using System.IO;
using RPGLeveling.Common.Players;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling
{
	public class RPGLeveling : Mod
	{
		internal enum MessageType : byte
		{
			GainXP,
			SyncLevelPlayer,
			AbilityCredit,
			SyncAbilities,
			BardSong,
			RequestNPCLevel,
			RequestOverview,
			OverviewSnapshot,
			DebuffOwner,
			SyncProficiency,
			PotionShare,
			TemperArm,
			RushStart,
			RushState,
			Secret,
			RushChampion,
			TemperedSummon,
			MoonRoar,
			BubblePop,
			DeathXPLost,
			DeathXPNote,
			Rescue,
			DeflectShot,
			SoulLink,
			BrainIllusionHit
		}

		public override void Load() => Content.Bosses.TemperedSummon.LoadAll(this);

		public override void HandlePacket(BinaryReader reader, int whoAmI)
		{
			MessageType msg = (MessageType)reader.ReadByte();
			switch (msg)
			{
				case MessageType.TemperedSummon:
					// Client -> server: a Tempered summon was used.
					{
						int boss = reader.ReadInt32();
						if (Main.netMode == NetmodeID.Server)
							Content.Bosses.TemperedSummon.Summon(whoAmI, boss);
					}
					break;
				case MessageType.RushChampion:
					// Server -> one client: you finished the boss rush.
					if (Main.netMode == NetmodeID.MultiplayerClient)
						Main.LocalPlayer.GetModPlayer<Common.Bosses.RushChampionPlayer>().Award();
					break;
				case MessageType.Secret:
					Common.Secrets.SecretNet.Receive(reader, whoAmI);
					break;
				case MessageType.BubblePop:
				{
					// Client -> server: a Bubble Prison bubble hit someone and popped.
					int identity = reader.ReadInt16();
					if (Main.netMode == NetmodeID.Server)
						Content.Bosses.Arch.ArchPrisonBubble.PopFrom(identity);
					break;
				}
				case MessageType.MoonRoar:
				{
					// Server -> clients: Moon Lord's second Barrage starts, so play its roar.
					float x = reader.ReadSingle(), y = reader.ReadSingle();
					if (Main.netMode == NetmodeID.MultiplayerClient)
						Terraria.Audio.SoundEngine.PlaySound(SoundID.Zombie100, new Microsoft.Xna.Framework.Vector2(x, y));
					break;
				}
				case MessageType.TemperArm:
					// Client -> server: a Tempering Stone was used.
					if (Main.netMode == NetmodeID.Server)
						Common.Bosses.BossVariantSystem.Arm(whoAmI);
					break;
				case MessageType.RushStart:
					// Client -> server: a Gauntlet Sigil was used (and confirmed).
					if (Main.netMode == NetmodeID.Server)
						Common.Bosses.BossRushSystem.Start(whoAmI);
					break;
				case MessageType.RushState:
					// Server -> clients: the boss rush phase, for the build-up effect.
					Common.Bosses.BossRushSystem.ReceiveState(reader);
					break;
				case MessageType.DeathXPLost:
				{
					// Client -> server: I died, and this much of the lost XP can be won back from that enemy.
					long amount = reader.ReadInt64();
					int npc = reader.ReadInt16(), id = reader.ReadInt32();
					if (Main.netMode == NetmodeID.Server)
						Common.Systems.DeathXP.Died(whoAmI, amount, npc, id);
					break;
				}
				case MessageType.DeathXPNote:
				{
					// Server -> client: an enemy holds your XP, you won it back, or it is gone.
					var note = (Common.Systems.DeathXP.Note)reader.ReadByte();
					long amount = reader.ReadInt64();
					string name = Lang.GetNPCNameValue(reader.ReadInt16());
					if (Main.netMode == NetmodeID.MultiplayerClient)
						Common.Systems.DeathXP.Hear(note, amount, name);
					break;
				}
				case MessageType.GainXP:
				{
					// Server -> client: XP earned from a kill.
					long amount = reader.ReadInt64();
					int mobLevel = reader.ReadInt32();
					int npcType = reader.ReadInt32();
					if (Main.netMode == NetmodeID.MultiplayerClient)
						Main.LocalPlayer.GetModPlayer<LevelPlayer>().GainKillXP(amount, mobLevel, npcType);
					break;
				}
				case MessageType.SyncLevelPlayer:
				{
					int playerIndex = reader.ReadByte();
					if (Main.netMode == NetmodeID.Server)
						playerIndex = whoAmI; // a client may only update its own player
					LevelPlayer lp = Main.player[playerIndex].GetModPlayer<LevelPlayer>();
					lp.ReceiveSync(reader);

					// The server relays a client's changes to everyone else.
					if (Main.netMode == NetmodeID.Server)
						lp.SendSync(-1, whoAmI);
					break;
				}
				case MessageType.AbilityCredit:
				{
					var kind = (Common.Abilities.AbilityPlayer.CreditKind)reader.ReadByte();
					int a = reader.ReadInt32(), b = reader.ReadInt32(), c = reader.ReadInt32();
					if (Main.netMode == NetmodeID.MultiplayerClient)
						Main.LocalPlayer.GetModPlayer<Common.Abilities.AbilityPlayer>().ReceiveCredit(kind, a, b, c);
					break;
				}
				case MessageType.BardSong:
				{
					// Client -> server -> other clients: someone with Bard played an instrument.
					byte song = reader.ReadByte();
					sbyte entry = reader.ReadSByte();
					bool heal = reader.ReadBoolean();
					bool ease = reader.ReadBoolean();
					var at = new Microsoft.Xna.Framework.Vector2(reader.ReadSingle(), reader.ReadSingle());
					byte from = reader.ReadByte();
					if (Main.netMode == NetmodeID.Server)
					{
						ModPacket p = GetPacket();
						p.Write((byte)MessageType.BardSong);
						p.Write(song);
						p.Write(entry);
						p.Write(heal);
						p.Write(ease);
						p.Write(at.X);
						p.Write(at.Y);
						p.Write(from);
						p.Send(-1, whoAmI);
					}
					else if (from != Main.myPlayer)
						Common.Abilities.Bard.Hear(song, entry, heal, at, own: false, ease);
					break;
				}
				case MessageType.SyncAbilities:
				{
					int playerIndex = reader.ReadByte();
					if (Main.netMode == NetmodeID.Server)
						playerIndex = whoAmI; // a client may only update its own player
					var ap = Main.player[playerIndex].GetModPlayer<Common.Abilities.AbilityPlayer>();
					ap.ReceiveSync(reader);
					if (Main.netMode == NetmodeID.Server)
						ap.Sync(-1, whoAmI);
					break;
				}
				case MessageType.RequestOverview:
					OverviewSnapshot.HandleRequest(reader, whoAmI);
					break;
				case MessageType.OverviewSnapshot:
					OverviewSnapshot.HandleSnapshot(reader, whoAmI);
					break;
				case MessageType.RequestNPCLevel:
				{
					// A client sees an enemy with no level (it missed the sync): resend that enemy's data.
					int index = reader.ReadInt16();
					if (Main.netMode == NetmodeID.Server && index >= 0 && index < Main.maxNPCs && Main.npc[index].active)
						Common.NPCs.LevelGlobalNPC.EnsureLevel(Main.npc[index]);
					break;
				}
				case MessageType.SyncProficiency:
				{
					int playerIndex = reader.ReadByte();
					if (Main.netMode == NetmodeID.Server)
						playerIndex = whoAmI; // a client may only update its own player
					var pp = Main.player[playerIndex].GetModPlayer<Common.Proficiency.ProficiencyPlayer>();
					pp.ReceiveSync(reader);
					if (Main.netMode == NetmodeID.Server)
						pp.SendSync(-1, whoAmI);
					break;
				}
				case MessageType.DebuffOwner:
				{
					// Client -> server: the sender just put this debuff on this enemy.
					int index = reader.ReadInt16();
					int buff = reader.ReadInt32();
					if (Main.netMode == NetmodeID.Server && index >= 0 && index < Main.maxNPCs && Main.npc[index].active)
						Common.Abilities.DotAbilitiesNPC.SetOwner(Main.npc[index], buff, whoAmI);
					break;
				}
				case MessageType.DeflectShot:
					// Deflect: client -> server, an enemy shot was sent back.
					Common.Abilities.DeflectPlayer.ReceiveShot(reader.ReadInt16(), reader.ReadByte());
					break;
				case MessageType.BrainIllusionHit:
					// Client -> server: an illusion of the Tempered Brain was hit.
					Common.Bosses.CalamityPort.FalseBrain.ReceiveHit(reader.ReadInt16(), whoAmI);
					break;
				case MessageType.SoulLink:
					Common.Abilities.SoulLinkPlayer.Receive(reader);
					break;
				case MessageType.Rescue:
					// Rescuer: server -> clients (ring, progress, and the respawn itself).
					Common.Abilities.RescuerSystem.Receive(reader);
					break;
				case MessageType.PotionShare:
				{
					// Field Medic: client -> server -> other clients. Each client heals its own player if in range.
					int from = reader.ReadByte();
					int amount = reader.ReadInt32();
					if (Main.netMode == NetmodeID.Server)
					{
						ModPacket p = GetPacket();
						p.Write((byte)MessageType.PotionShare);
						p.Write((byte)whoAmI);
						p.Write(amount);
						p.Send(-1, whoAmI);
					}
					else
						Common.Abilities.TradeoffAbilitiesPlayer.ReceivePotionShare(from, amount);
					break;
				}
				default:
					Logger.WarnFormat("RPGLeveling: unknown message type {0}", msg);
					break;
			}
		}
	}
}
