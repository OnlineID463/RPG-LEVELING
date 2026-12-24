using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using RPGLeveling.Common.Abilities;
using RPGLeveling.Common.Configs;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLeveling.Common.Secrets
{
	/// <summary>The NPC side of the secrets: rumours and special lines, polite Bone Lees, friendly sharks, and town pets
	/// and slimes that follow or bounce.</summary>
	public class SecretNPC : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		private int bow;                       // Bone Lee: ticks left of its bow
		private int followTicks, followWho;    // town pet (server)
		private int bounces, bounceTimer;      // town slime (server)
		private bool hidWet;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) =>
			npc.townNPC || npc.type is NPCID.BoneLee or NPCID.Shark or NPCID.OldMan or NPCID.SkeletonMerchant or NPCID.TravellingMerchant;

		// ---------- Talking ----------

		public static bool CantTalk(NPC n) => NPCID.Sets.IsTownPet[n.type] || NPCID.Sets.IsTownSlime[n.type];

		/// <summary>A secret this player hasn't found and could do now.</summary>
		public static bool PickRumour(SecretPlayer sp, out SecretDef def, int npcType = -1)
		{
			var pool = SecretData.All.Where(d => !sp.Found.Contains(d.Id) && d.Id != SecretId.KnowsTooMuch && d.Possible(sp.Player)).ToList();
			// Half the time NPCs tell their own rumours, if they have any left.
			var own = pool.Where(d => d.Npc == npcType).ToList();
			if (own.Count > 0 && Main.rand.NextBool(2))
				pool = own;
			def = pool.Count > 0 ? pool[Main.rand.Next(pool.Count)] : null;
			return def != null;
		}

		public static string Gossip(NPC npc, SecretPlayer sp)
		{
			if (!PickRumour(sp, out SecretDef d, npc.type))
				return null;
			if (CantTalk(npc))
				return $"({npc.GivenOrTypeName} looks at {d.Look}.)";
			string line = sp.KnowsTooMuch ? d.Clear : d.Rumour;
			if (sp.KnowsTooMuch)
				return $"(They go quiet as you walk up.) ...Fine. You'd work it out anyway. {line}";
			return d.Npc == npc.type ? line : $"The {Lang.GetNPCNameValue(d.Npc)} told me something odd: \"{line}\"";
		}

		public override void GetChat(NPC npc, ref string chat)
		{
			if (Main.dedServ)
				return;
			var sp = Main.LocalPlayer.GetModPlayer<SecretPlayer>();
			if (!CantTalk(npc) && sp.SpecialLine(npc) is string special)
				chat = special;
			else if (Main.rand.Next(100) < LevelingConfig.Instance.RumourChancePercent && sp.MayGossip(npc.type) && Gossip(npc, sp) is string rumour)
				chat = rumour;
		}

		public override bool PreChatButtonClicked(NPC npc, bool firstButton)
		{
			if (npc.type != NPCID.Angler || !firstButton)
				return true;
			var sp = Main.LocalPlayer.GetModPlayer<SecretPlayer>();
			if (!sp.PesterAngler())
				return true;
			int level = Main.LocalPlayer.GetModPlayer<Players.LevelPlayer>().Level;
			Main.npcChatText = $"FIVE times! You've asked me FIVE times! You're level {level} and you can't remember one fish? My goldfish is level {level + 1}!";
			sp.Find(SecretId.YourTurnToGuess);
			return false;
		}

		// ---------- Moving ----------

		public static void Hop(NPC n, float speed)
		{
			n.velocity.Y = -speed;
			n.netUpdate = true;
		}

		public void Follow(int player)
		{
			followWho = player;
			followTicks = 60 * 60;
		}

		public void Bounce()
		{
			bounces = 8;
			bounceTimer = 0;
		}

		// ---------- Sharks and Bone Lees ----------

		/// <summary>Server: day each player was last bowed to.</summary>
		private static readonly int[] bowedOn = new int[Main.maxPlayers];
		private static int days = 1;

		public static void ResetWorld()
		{
			Array.Clear(bowedOn);
			days = 1;
		}

		/// <summary>Counts dawns for the server's once-a-day bows.</summary>
		public static void NewDay() => days++;

		public static bool SharkFriend(Player p) => AbilityPlayer.Has(p, AbilityId.Tidecaller) && AbilityPlayer.Has(p, AbilityId.Riptide);

		/// <summary>A shark that has been hurt holds a grudge; the rest leave friends alone.</summary>
		private static bool Calm(NPC npc) => npc.type == NPCID.Shark && npc.life >= npc.lifeMax;

		private static bool WellDressed(Player p)
		{
			if (!AbilityPlayer.Has(p, AbilityId.LuckyStrike))
				return false;
			for (int i = 3; i < 10; i++)
				if (p.armor[i].type == ItemID.MasterNinjaGear)
					return true;
			return false;
		}

		public override bool PreAI(NPC npc)
		{
			if (npc.type == NPCID.BoneLee)
				return !Bowing(npc);
			if (Calm(npc) && npc.HasPlayerTarget && SharkFriend(Main.player[npc.target]) && Main.player[npc.target].wet)
			{
				// Sharks only chase players they see in the water, so for this one the player is dry for a moment.
				Main.player[npc.target].wet = false;
				hidWet = true;
				hidFrom = npc.target;
			}
			return true;
		}

		private int hidFrom;

		private bool Bowing(NPC npc)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient && bow == 0 && npc.HasPlayerTarget && npc.life >= npc.lifeMax)
			{
				Player p = Main.player[npc.target];
				if (p.active && !p.dead && bowedOn[p.whoAmI] != days && npc.DistanceSQ(p.Center) < 400f * 400f && WellDressed(p))
				{
					bowedOn[p.whoAmI] = days;
					bow = 60;
					npc.netUpdate = true;
				}
			}
			if (bow <= 0)
				return false;
			if (npc.life < npc.lifeMax)
			{
				bow = -1; // rude
				npc.rotation = 0f;
				return false;
			}
			npc.velocity.X = 0f;
			npc.direction = npc.spriteDirection = Main.player[npc.target].Center.X > npc.Center.X ? 1 : -1;
			npc.rotation = npc.direction * 0.6f * MathF.Sin(MathHelper.Pi * (1f - bow / 60f));
			if (npc.target == Main.myPlayer && !Main.dedServ)
				Main.LocalPlayer.GetModPlayer<SecretPlayer>().Find(SecretId.NinjaRespect);
			if (--bow == 0)
			{
				bow = -1;
				npc.rotation = 0f;
			}
			return true;
		}

		public override void PostAI(NPC npc)
		{
			if (hidWet)
			{
				Main.player[hidFrom].wet = true;
				hidWet = false;
			}
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (followTicks > 0)
				FollowPlayer(npc);
			if (bounces > 0 && ++bounceTimer >= 30)
			{
				bounceTimer = 0;
				bounces--;
				Hop(npc, 5f);
			}
		}

		private void FollowPlayer(NPC npc)
		{
			followTicks--;
			Player p = Main.player[followWho];
			float dx = p.Center.X - npc.Center.X;
			if (!p.active || p.dead || npc.DistanceSQ(p.Center) > 1600f * 1600f)
			{
				followTicks = 0;
				return;
			}
			if (Math.Abs(dx) > 60f)
			{
				npc.direction = npc.spriteDirection = Math.Sign(dx);
				npc.velocity.X = npc.direction * 3f;
				if (npc.collideX && npc.velocity.Y == 0f)
					npc.velocity.Y = -6f;
			}
			if (followTicks % 15 == 0)
				npc.netUpdate = true;
		}

		public override bool CanHitPlayer(NPC npc, Player target, ref int cooldownSlot) => !(bow > 0 || Calm(npc) && SharkFriend(target));

		public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter binaryWriter)
		{
			if (npc.type == NPCID.BoneLee)
				binaryWriter.Write((sbyte)bow);
		}

		public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader binaryReader)
		{
			if (npc.type == NPCID.BoneLee)
				bow = binaryReader.ReadSByte();
		}
	}

	/// <summary>World-side bookkeeping for the secrets.</summary>
	public class SecretWorld : ModSystem
	{
		private static bool wasDay;

		public override void PostUpdateWorld()
		{
			if (Main.dayTime && !wasDay)
				SecretNPC.NewDay();
			wasDay = Main.dayTime;
		}
	}

	/// <summary>Tells the player's own secrets about the tiles they mine.</summary>
	public class SecretTiles : GlobalTile
	{
		public override void KillTile(int i, int j, int type, ref bool fail, ref bool effectOnly, ref bool noItem)
		{
			if (fail || effectOnly || Main.dedServ || Main.gameMenu || WorldGen.gen)
				return;
			Player p = Main.LocalPlayer;
			if (p.active && !p.dead && p.HeldItem.pick > 0 && p.itemAnimation > 0 && Player.tileTargetX == i && Player.tileTargetY == j)
				p.GetModPlayer<SecretPlayer>().Mined(type, i, j);
		}
	}

	/// <summary>Notices a line pulled back before anything bit.</summary>
	public class SecretBobber : GlobalProjectile
	{
		public override bool InstancePerEntity => true;
		private bool reeled;

		public override bool AppliesToEntity(Projectile p, bool lateInstantiation) => p.bobber;

		public override void PostAI(Projectile p)
		{
			if (reeled || p.owner != Main.myPlayer || p.ai[0] < 1f)
				return;
			reeled = true;
			// ai[1] holds the catch while the line comes back; 0 means nothing.
			if (p.ai[1] == 0f && p.wet)
				Main.player[p.owner].GetModPlayer<SecretPlayer>().ReeledInEarly();
		}
	}
}
