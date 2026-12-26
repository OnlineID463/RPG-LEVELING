using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Bosses.Arch;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Content.Bosses.Arch
{
	/// <summary>One of Plantera's Hook Lunge hooks has you: you can't move until she charges, but you can still attack.</summary>
	public class ArchHooked : ModBuff
	{
		public override string Texture => "Terraria/Images/Buff_" + BuffID.Webbed;

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
			BuffID.Sets.NurseCannotRemoveDebuff[Type] = true;
		}
	}

	public class ArchHookPlayer : ModPlayer
	{
		public static bool Caught(Player p) => p.active && !p.dead && p.HasBuff(ModContent.BuffType<ArchHooked>());

		/// <summary>Caught, and Plantera hasn't started her charge yet.</summary>
		public static bool Held(Player p)
		{
			if (!Caught(p))
				return false;
			NPC pl = ArchUtil.BossAt(NPC.plantBoss, NPCID.Plantera);
			return pl != null && pl.GetGlobalNPC<ArchMoves>().HookHolding;
		}

		public override void SetControls()
		{
			if (Player.whoAmI != Main.myPlayer || !Caught(Player))
				return;
			if (!Held(Player))
			{
				Player.ClearBuff(ModContent.BuffType<ArchHooked>()); // free on the tick she charges
				return;
			}
			Player.controlLeft = Player.controlRight = Player.controlUp = Player.controlDown = false;
			Player.controlJump = Player.controlHook = Player.controlMount = false;
			Player.RemoveAllGrapplingHooks();
		}

		public override void PreUpdateMovement()
		{
			if (!Held(Player))
				return;
			Player.velocity = Vector2.Zero;
			Player.fallStart = (int)(Player.position.Y / 16f);
		}
	}

	/// <summary>
	/// Bubble Prison's big bubble (Damar, 26 Dec). ai[0] = Duke, ai[1] = player, ai[2] = small bubbles in it (+100 when it
	/// holds the player), ai[3] = timer. Never more than one per player.
	/// Holding: 5 tiles in radius down to 3 (room for the tallest mounts), taking the player's breath, and pops with a
	/// hit after 5.5 s. Chasing: merges for 0.7 s, then follows for 8 s, slower than a running player.
	/// </summary>
	public class ArchBigBubble : ArchMinion
	{
		public const int Merge = 42, Chase = 480, Hold = 330;
		public const float TrapFrom = 80f, TrapTo = 48f;
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Bubble;

		public bool Traps => NPC.ai[2] >= 100f;
		private int Count => (int)NPC.ai[2] % 100;
		private int Time => (int)NPC.ai[3];
		/// <summary>It popped by itself on the player it held. It lingers unseen for a moment so every side sees that.</summary>
		public bool Popped => Traps && Time >= Hold;

		public float Radius => Traps ? MathHelper.Lerp(TrapFrom, TrapTo, MathHelper.Clamp(Time / (float)Hold, 0f, 1f))
			: (24f + Count * 2.3f) * MathHelper.Clamp(Time / (float)Merge, 0.25f, 1f);

		public static ArchBigBubble Of(int player, bool traps)
		{
			int type = ModContent.NPCType<ArchBigBubble>();
			foreach (NPC n in Main.ActiveNPCs)
				if (n.type == type && (int)n.ai[1] == player && n.ModNPC is ArchBigBubble b && b.Traps == traps)
					return b;
			return null;
		}

		public override void SetDefaults()
		{
			Base(60, 60, 1000);
			NPC.HitSound = SoundID.NPCHit3;
			NPC.DeathSound = SoundID.Item54;
		}

		/// <summary>About 3.5 s of the player's own damage for a full ring, half as much again per extra player.</summary>
		private void Toughen(Player p)
		{
			int others = Math.Max(0, ArchUtil.Fighters(NPC.Center).Count - 1);
			NPC.lifeMax = NPC.life = Math.Max(100, (int)(ArchUtil.Dps(p) * 3.5f * (Traps ? Math.Min(14, Count) : Count) / 14f * (1f + 0.5f * others)));
			NPC.netUpdate = true;
		}

		/// <summary>Server: a second ring's leftovers join it, and its 8 s start again.</summary>
		public void Join(int bubbles)
		{
			NPC.ai[2] = Math.Min(24, Count + bubbles);
			NPC.ai[3] = Merge;
			Toughen(Main.player[(int)NPC.ai[1]]);
		}

		public void Pop() => ArchUtil.Remove(NPC);

		public override void AI()
		{
			NPC duke = ArchUtil.BossAt((int)NPC.ai[0], NPCID.DukeFishron);
			Player p = Main.player[(int)NPC.ai[1]];
			int t = (int)++NPC.ai[3];
			bool over = Traps ? t >= Hold + 30 || p.Distance(NPC.Center) > 60f * 16f : t >= Merge + Chase;
			if (duke == null || !p.active || p.dead || over)
			{
				Burst();
				if (ArchUtil.Server)
					Pop();
				return;
			}
			if (t == 1)
			{
				SoundEngine.PlaySound(SoundID.Item85, NPC.Center);
				if (ArchUtil.Server)
					Toughen(p);
			}
			Vector2 at = NPC.Center;
			NPC.width = NPC.height = (int)(Radius * 2f);
			NPC.Center = at;
			NPC.damage = 0;
			if (Traps)
			{
				NPC.velocity = Vector2.Zero;
				NPC.dontTakeDamage = Popped;
				if (t == Hold)
					Burst();
				return;
			}
			NPC.dontTakeDamage = t < Merge;
			if (t < Merge)
			{
				NPC.velocity = Vector2.Zero;
				return;
			}
			NPC.damage = ArchUtil.MinionDamage(duke, 0.3f);
			ArchUtil.Fly(NPC, p.Center, ArchUtil.RunSpeed(p) * 0.62f, 23f);
			if (Main.rand.NextBool(6))
				ArchUtil.Dust(NPC.Center + Main.rand.NextVector2Circular(Radius, Radius), DustID.BubbleBurst_White, Vector2.Zero, 1f);
		}

		private void Burst()
		{
			SoundEngine.PlaySound(SoundID.Item54, NPC.Center);
			ArchUtil.Poof(NPC.Center, DustID.BubbleBurst_White, 30, 7f);
		}

		public override void HitEffect(NPC.HitInfo hit)
		{
			if (NPC.life <= 0)
				Burst();
		}

		// Round, not square; and once it holds someone it doesn't hurt by touch.
		public override bool CanHitPlayer(Player target, ref int cooldownSlot) =>
			!Traps && NPC.damage > 0 && target.Distance(NPC.Center) < Radius + 8f;

		public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo) =>
			target.velocity = (target.Center - NPC.Center).SafeNormalize(-Vector2.UnitY) * 10f;

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (Popped)
				return false;
			Texture2D tex = TextureAssets.Projectile[ProjectileID.Bubble].Value;
			spriteBatch.Draw(tex, NPC.Center - screenPos, null, Color.White * 0.7f, 0f, tex.Size() / 2f, Radius * 2f / tex.Width, SpriteEffects.None, 0f);
			return false;
		}
	}

	/// <summary>What the big bubble does to the player inside it, and what a latched Overgrowth tentacle does.</summary>
	public class ArchBubblePlayer : ModPlayer
	{
		private float air;
		private bool wasIn, burst;

		private static ArchBigBubble Around(Player p)
		{
			ArchBigBubble b = ArchBigBubble.Of(p.whoAmI, true);
			return b == null || b.Popped ? null : b;
		}

		public static bool Trapped(Player p) => Around(p) != null;

		/// <summary>Damar (26 Dec): inside the bubble every other attack does half damage. Its own pop is not reduced.</summary>
		public override void ModifyHurt(ref Player.HurtModifiers modifiers)
		{
			if (Trapped(Player))
				modifiers.FinalDamage *= 0.5f;
		}

		public override void SetControls()
		{
			if (Player.whoAmI != Main.myPlayer || !Trapped(Player))
				return;
			Player.controlHook = false;
			Player.RemoveAllGrapplingHooks();
		}

		public override void PreUpdateMovement()
		{
			ArchBigBubble b = Around(Player);
			if (b == null)
				return;
			// Keep the whole player inside: the smaller it gets, the closer to its middle.
			float room = Math.Max(0f, b.Radius - 6f - Player.Size.Length() / 2f);
			Vector2 off = Player.Center + Player.velocity - b.NPC.Center;
			if (off.Length() > room)
			{
				Vector2 v = b.NPC.Center + off.SafeNormalize(Vector2.Zero) * room - Player.Center;
				Player.velocity = v.Length() > 16f ? Vector2.Normalize(v) * 16f : v;
			}
			Player.fallStart = (int)(Player.position.Y / 16f);
		}

		// No life regen while a tentacle drains you, even with poison immunity.
		public override void UpdateBadLifeRegen()
		{
			if (!ArchTentacle.TakenBy(Player.whoAmI))
				return;
			Player.lifeRegen = Math.Min(0, Player.lifeRegen);
			Player.lifeRegenTime = 0f;
		}

		public override void UpdateDead() => wasIn = burst = false;

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer || Player.dead)
				return;
			Tentacle();
			ArchBigBubble b = ArchBigBubble.Of(Player.whoAmI, true);
			if (b == null || b.Popped)
			{
				if (b != null && !burst)
				{
					// 5.5 s without breaking out or drowning: it pops on you, twice a small bubble's hit.
					burst = true;
					NPC duke = ArchUtil.BossAt((int)b.NPC.ai[0], NPCID.DukeFishron);
					if (duke != null)
						ArchUtil.HurtLocal(duke, 0.3f, b.NPC.Center);
				}
				else if (b == null)
				{
					if (wasIn && !burst)
					{
						// Broke out: a moment to get clear.
						Player.immune = true;
						Player.immuneTime = Math.Max(Player.immuneTime, 36);
					}
					burst = false;
				}
				wasIn = false;
				return;
			}
			if (!wasIn)
				air = Player.breath;
			wasIn = true;
			// The game's own breath, 5 times faster than under water, so gear that stretches it or does without still works.
			if (Player.gills || Player.accMerman || Player.merman)
				return;
			air -= 5f / Math.Max(1, Player.breathCDMax);
			Player.breath = Math.Max(0, (int)Math.Ceiling(air));
			if (Main.rand.NextBool(8))
				ArchUtil.Dust(Player.Top, DustID.BreatheBubble, new Vector2(0f, -1f), 1f);
			if (air <= 0f)
			{
				Player.breath = 0;
				Player.statLife = 0;
				Player.KillMe(PlayerDeathReason.ByOther(1), 10.0, 0); // drowned
			}
		}

		/// <summary>A latched Overgrowth tentacle: poison, no life regen, and 5% of your life every half second.</summary>
		private void Tentacle()
		{
			int type = ModContent.NPCType<ArchTentacle>();
			foreach (NPC n in Main.ActiveNPCs)
			{
				if (n.type != type || (int)n.ai[1] != Player.whoAmI || n.ModNPC is not ArchTentacle { Latched: true })
					continue;
				Player.AddBuff(BuffID.MoonLeech, 2);
				Player.AddBuff(BuffID.Poisoned, 60);
				int t = (int)n.ai[3];
				if (t <= 0 || t % ArchTentacle.Bite != 0 || Trapped(Player))
					return;
				int bite = Math.Max(1, Player.statLifeMax2 / 20);
				Player.statLife -= bite;
				CombatText.NewText(Player.Hitbox, CombatText.DamagedFriendly, bite);
				if (Player.statLife <= 0)
				{
					Player.statLife = 0;
					Player.KillMe(PlayerDeathReason.ByNPC(n.whoAmI), bite, 0);
				}
				else if (Main.netMode == NetmodeID.MultiplayerClient)
					NetMessage.SendData(MessageID.PlayerLifeMana, -1, -1, null, Player.whoAmI);
				return;
			}
		}
	}

	/// <summary>
	/// The Cultist's lightning (Damar, 26 Dec): every half second there is a 1 in 4 chance you can't do anything at all
	/// for 0.2 s. You still fall.
	/// </summary>
	public class ArchParalysis : ModBuff
	{
		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	public class ArchParalysisPlayer : ModPlayer
	{
		private const int Stop = 12, Every = 30;
		private int stopped, roll;

		public override void UpdateDead() => stopped = roll = 0;

		public override void SetControls()
		{
			// Rolled on the player's own side; the others see it through their movement.
			if (Player.whoAmI != Main.myPlayer)
				return;
			if (stopped > 0)
				stopped--;
			if (!Player.HasBuff(ModContent.BuffType<ArchParalysis>()))
				roll = 0;
			else if (++roll % Every == 0 && Main.rand.NextBool(4))
			{
				stopped = Stop;
				Player.itemAnimation = Player.itemTime = 0; // a swing already going stops too
				Player.channel = false;
				Player.RemoveAllGrapplingHooks();
				SoundEngine.PlaySound(SoundID.Item93 with { Volume = 0.5f }, Player.Center);
				ArchUtil.Poof(Player.Center, DustID.Electric, 14, 3f);
			}
			if (stopped <= 0)
				return;
			Player.controlLeft = Player.controlRight = Player.controlUp = Player.controlDown = Player.controlJump = false;
			Player.controlHook = Player.controlMount = Player.controlUseItem = Player.controlUseTile = Player.controlThrow = false;
			Player.controlQuickHeal = Player.controlQuickMana = false;
			Player.dashTime = 0;
		}

		// Also stops quick heal, quick buff and the like.
		public override bool CanUseItem(Item item) => stopped <= 0;

		public override void PreUpdateMovement()
		{
			if (stopped > 0)
				Player.velocity = new Vector2(0f, Math.Max(0f, Player.velocity.Y));
		}
	}
}
