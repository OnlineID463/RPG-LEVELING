using System;
using System.Collections.Generic;
using System.IO;
using RPGLeveling.Common.Abilities;
using RPGLeveling.Common.Systems;
using RPGLeveling.Common.UI;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using RPGLeveling.Common.Proficiency;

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
		/// <summary>The player's saved progression (levels and stats, webs, abilities, banners), as their own save would hold it.</summary>
		public List<TagCompound> Data = new();
		/// <summary>Client: a stand-in player built from Data, which the Stats, Proficiency, Abilities and Banners tabs read while viewing.</summary>
		public Player Ghost;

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
			snap.Ghost = BuildGhost(snap);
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
				Data = new List<TagCompound> { Save(me.GetModPlayer<LevelPlayer>()), Save(me.GetModPlayer<ProficiencyPlayer>()),
					Save(me.GetModPlayer<AbilityPlayer>()), Save(me.GetModPlayer<BannerPlayer>()) },
			};
		}

		private static TagCompound Save(ModPlayer mp)
		{
			var tag = new TagCompound();
			mp.SaveData(tag);
			return tag;
		}

		/// <summary>Builds the read-only stand-in player the menu shows. Nothing on it is ever saved or sent.</summary>
		private static Player BuildGhost(OverviewSnapshot s)
		{
			try
			{
				var g = new Player { name = s.Name };
				ModPlayer[] parts = { g.GetModPlayer<LevelPlayer>(), g.GetModPlayer<ProficiencyPlayer>(), g.GetModPlayer<AbilityPlayer>(), g.GetModPlayer<BannerPlayer>() };
				for (int i = 0; i < parts.Length && i < s.Data.Count; i++)
					parts[i].LoadData(s.Data[i]);
				return g;
			}
			catch (Exception e)
			{
				ModContent.GetInstance<global::RPGLeveling.RPGLeveling>().Logger.Warn("Couldn't build party profile: " + e.Message);
				return null;
			}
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
			w.Write((byte)Math.Min(s.Data.Count, 8));
			for (int i = 0; i < s.Data.Count && i < 8; i++)
				TagIO.Write(s.Data[i], w);
		}

		private static OverviewSnapshot Read(BinaryReader r)
		{
			var s = new OverviewSnapshot { Name = r.ReadString(), Title = r.ReadString() };
			int count = r.ReadByte();
			for (int i = 0; i < count; i++)
				s.Values[r.ReadString()] = r.ReadString();
			for (int i = 0; i < 5; i++)
				s.Shape[i] = r.ReadSingle();
			int parts = r.ReadByte();
			for (int i = 0; i < parts; i++)
				s.Data.Add(TagIO.Read(r));
			return s;
		}
	}
}
