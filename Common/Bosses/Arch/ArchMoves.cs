using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Content.Bosses.Arch;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Bosses.Arch
{
	/// <summary>
	/// Arch Tempered movesets (boss rush), batch 1: King Slime, Eye of Cthulhu, Eater of Worlds, Brain of Cthulhu.
	/// Rule (Damar, 24 Dec): while one of these moves runs, the boss's own attacks pause (PreAI returns false), and a
	/// move that copies a vanilla one replaces it. The server picks moves; every side runs the same timeline, so
	/// clients draw the tells and check hits on their own player.
	/// </summary>
	public partial class ArchMoves : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) =>
			AppliesLater(npc.type);

		/// <summary>The running move (0 = none) and its tick.</summary>
		public byte Move;
		public int T;
		public int Tgt = -1;
		public Vector2 A;
		public float D, E;
		public readonly Vector2[] Spots = new Vector2[12];
		public byte SpotCount;

		// Server only.
		private int cd1 = -1, cd2 = -1, cd3 = -1;
		// Set once a boss's first cooldowns are dealt. (A cooldown left waiting below 0 used to reset them all, so
		// attacks that waited on a condition, like King Slime landing, rarely came.)
		private bool cdReady;

		private void Start(NPC npc, byte move, int target)
		{
			Move = move;
			T = 0;
			Tgt = target;
			SpotCount = 0;
			npc.netUpdate = true;
		}

		private void End(NPC npc)
		{
			if (ArchUtil.Server && Move != 0 && Chains(npc))
			{
				if (npc.type == NPCID.HallowBoss && Move == EmLastLight)
					EndChain(npc); // she's stunned at the end of it, nothing follows
				else
					Linked(npc);
			}
			Move = 0;
			T = 0;
			SpotCount = 0;
			npc.netUpdate = true;
		}

		public override bool PreAI(NPC npc)
		{
			if (PartAI(npc, out bool partResult))
				return partResult;

			if (!ArchUtil.IsArch(npc))
				return true;

			if (npc.type == NPCID.MoonLordCore && !MoonFighting(npc))
			{
				// Appearing, teleporting to you, leaving or dying: his own AI fades a full-screen light in and out then,
				// and a move starting there paused it halfway, which flashed the screen (Damar, 25 Dec).
				Move = 0;
				T = 0;
				pairMove = 0;
				chainCount = chainWait = 0;
				return true;
			}
			if (npc.type == NPCID.TheDestroyer && ArchUtil.Server)
				ReleaseProbes(npc);
			if (Move == 0)
			{
				if (ArchUtil.Server && !TwinsChanging(npc))
					DecideOrChain(npc);
				if (Move == 0)
				{
					TwinMechPre(npc);
					return true;
				}
			}

			T++;
			return MoveLater(npc);
		}

		/// <summary>Server: each boss's own choice of its next move, by its cooldowns.</summary>
		private void Decide(NPC npc) => DecideLater(npc);

		public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter w)
		{
			bitWriter.WriteBit(lastLightUsed);
			bitWriter.WriteBit(mechFinal);
			w.Write(Move);
			w.Write((short)T);
			w.Write((short)Tgt);
			w.WriteVector2(A);
			w.Write(D);
			w.Write(E);
			w.Write(SpotCount);
			for (int i = 0; i < SpotCount; i++)
				w.WriteVector2(Spots[i]);
			w.Write((short)surgeLeft);
		}

		public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader r)
		{
			lastLightUsed = bitReader.ReadBit();
			mechFinal = bitReader.ReadBit();
			Move = r.ReadByte();
			T = r.ReadInt16();
			Tgt = r.ReadInt16();
			A = r.ReadVector2();
			D = r.ReadSingle();
			E = r.ReadSingle();
			SpotCount = Math.Min(r.ReadByte(), (byte)Spots.Length);
			for (int i = 0; i < SpotCount; i++)
				Spots[i] = r.ReadVector2();
			surgeLeft = r.ReadInt16();
		}

		private void AddSpot(Vector2 v)
		{
			if (SpotCount < Spots.Length)
				Spots[SpotCount++] = v;
		}

		public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
		{
			if (npc.type != NPCID.HallowBoss)
				return;
			modifiers.FinalDamage *= EmpressDamageTaken();
			if (EmpressHolds(npc))
				modifiers.ModifyHitInfo += (ref NPC.HitInfo info) => info.Damage = Math.Min(info.Damage, Math.Max(0, npc.life - 1));
		}

		public override void Load() => On_NPC.GetDestroyerSegmentsCount += DestroyerLength;

		public override void OnKill(NPC npc) => OnKillBatch3(npc);
	}
}
