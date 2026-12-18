using System;
using System.Collections.Generic;
using System.IO;
using RPGLeveling.Common.Abilities;
using RPGLeveling.Common.Systems;
using RPGLeveling.Common.UI;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Players
{
	/// <summary>
	/// A read-only copy of another player's Overview tab, taken at the moment a party member's portrait is clicked.
	/// The clicked player's own game fills it in (it knows their real totals) and the server passes it back.
	/// Only party members can be viewed, and only by a player with Scan equipped.
	/// </summary>
	public class OverviewSnapshot
	{
		public string Name = "", Title = "";
		public DateTime At;
		public Dictionary<string, string> Values = new();
		public float[] Shape = new float[5];

		/// <summary>The snapshot the Overview tab is showing on this client, or null for your own live overview.</summary>
		public static OverviewSnapshot Current;

		/// <summary>Client: ask the server for this player's overview.</summary>
		public static void Request(int target)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
				return;
			ModPacket p = ModContent.GetInstance<global::RPGLeveling.RPGLeveling>().GetPacket();
			p.Write((byte)global::RPGLeveling.RPGLeveling.MessageType.RequestOverview);
			p.Write((byte)target);
			p.Send();
		}

		private static bool SameParty(Player a, Player b) => a.active && b.active && a.team != 0 && a.team == b.team && a.whoAmI != b.whoAmI;

		/// <summary>Server: a client asked for a player's overview. Client: the server asks us for our own.</summary>
		public static void HandleRequest(BinaryReader reader, int whoAmI)
		{
			int other = reader.ReadByte();
			if (Main.netMode == NetmodeID.Server)
			{
				// whoAmI is the asker, other the player to view.
				if (other >= Main.maxPlayers || !SameParty(Main.player[whoAmI], Main.player[other])
					|| !Main.player[whoAmI].GetModPlayer<AbilityPlayer>().Has(AbilityId.Scan))
					return;
				ModPacket p = ModContent.GetInstance<global::RPGLeveling.RPGLeveling>().GetPacket();
				p.Write((byte)global::RPGLeveling.RPGLeveling.MessageType.RequestOverview);
				p.Write((byte)whoAmI);
				p.Send(other);
				return;
			}
			// Our client: other is the asker. Take the snapshot of ourselves and send it back through the server.
			ModPacket reply = ModContent.GetInstance<global::RPGLeveling.RPGLeveling>().GetPacket();
			reply.Write((byte)global::RPGLeveling.RPGLeveling.MessageType.OverviewSnapshot);
			reply.Write((byte)other);
			Write(reply, TakeOwn());
			reply.Send();
		}

		/// <summary>Server: forward a snapshot to the player who asked. Client: show it.</summary>
		public static void HandleSnapshot(BinaryReader reader, int whoAmI)
		{
			int asker = reader.ReadByte();
			OverviewSnapshot snap = Read(reader);
			if (Main.netMode == NetmodeID.Server)
			{
				if (asker >= Main.maxPlayers || !SameParty(Main.player[asker], Main.player[whoAmI]))
					return;
				snap.Name = Main.player[whoAmI].name; // the sender can't pretend to be someone else
				ModPacket p = ModContent.GetInstance<global::RPGLeveling.RPGLeveling>().GetPacket();
				p.Write((byte)global::RPGLeveling.RPGLeveling.MessageType.OverviewSnapshot);
				p.Write((byte)whoAmI);
				Write(p, snap);
				p.Send(asker);
				return;
			}
			snap.At = DateTime.Now;
			Current = snap;
			LevelingUISystemAccess.OpenOverview();
		}

		private static OverviewSnapshot TakeOwn()
		{
			Player me = Main.LocalPlayer;
			return new OverviewSnapshot
			{
				Name = me.name,
				Title = BuildTitle.For(me),
				Values = LevelingMenu.CaptureOverview(),
				Shape = StatPentagon.Values(me),
			};
		}

		private static void Write(BinaryWriter w, OverviewSnapshot s)
		{
			w.Write(s.Name ?? "");
			w.Write(s.Title ?? "");
			w.Write((byte)Math.Min(s.Values.Count, 255));
			int n = 0;
			foreach (var (k, v) in s.Values)
			{
				if (n++ >= 255)
					break;
				w.Write(k);
				w.Write(v);
			}
			for (int i = 0; i < 5; i++)
				w.Write(i < s.Shape.Length ? s.Shape[i] : 0f);
		}

		private static OverviewSnapshot Read(BinaryReader r)
		{
			var s = new OverviewSnapshot { Name = r.ReadString(), Title = r.ReadString() };
			int count = r.ReadByte();
			for (int i = 0; i < count; i++)
				s.Values[r.ReadString()] = r.ReadString();
			for (int i = 0; i < 5; i++)
				s.Shape[i] = r.ReadSingle();
			return s;
		}
	}
}
