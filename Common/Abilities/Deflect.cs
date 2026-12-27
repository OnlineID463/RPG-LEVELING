using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Projectiles;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>Deflect (Damar, 27 Dec): works like the Brand of the Inferno's parry, but opens on the first swing of a fresh
	/// click with a melee weapon. The hit is blocked outright and the attacker takes thorns, as with the Brand; there is no
	/// damage bonus afterwards. Shots are also sent back. Autoswing repeats never open it.</summary>
	public class DeflectPlayer : ModPlayer
	{
		/// <summary>The Brand's parry window, and the rest after it so that mashing the button isn't a permanent shield.</summary>
		public const int WindowTicks = 20, RestTicks = 120;
		public const float ReturnDamage = 2f;
		public const int MaxReturnDamage = 1000; // the same cap the Brand has

		public int Window { get; private set; }
		public int Rest { get; private set; }
		private bool heldBefore, freshClick, shownThisWindow, deflecting;
		private int animationBefore;
		private Projectile incoming;
		private readonly List<Projectile> toReturn = new();

		public override void Load()
		{
			On_Player.CanParryAgainst += (orig, self, mine, theirs, velocity) =>
			{
				DeflectPlayer d = self.GetModPlayer<DeflectPlayer>();
				d.deflecting = false;
				return orig(self, mine, theirs, velocity) || d.TryDeflect(mine, theirs, velocity);
			};
			// The Brand's parry grants Striking Moment (a damage boost). A Deflect doesn't.
			On_Player.AddBuff += (orig, self, type, time, quiet, foodHack) =>
			{
				if (type == BuffID.ParryDamageBuff && self.TryGetModPlayer(out DeflectPlayer d) && d.deflecting)
				{
					d.deflecting = false;
					return;
				}
				orig(self, type, time, quiet, foodHack);
			};
		}

		private bool Has() => Player.GetModPlayer<AbilityPlayer>().Has(AbilityId.Deflect);

		public override bool PreItemCheck()
		{
			if (Player.whoAmI != Main.myPlayer)
				return true;
			if (Window > 0)
				Window--;
			else if (Rest > 0 && --Rest == 0 && Has())
				ReadyCue();

			bool held = Player.controlUseItem;
			freshClick = held && (freshClick || !heldBefore);
			heldBefore = held;
			animationBefore = Player.itemAnimation;
			return true;
		}

		public override void PostItemCheck()
		{
			if (Player.whoAmI != Main.myPlayer || Player.itemAnimation <= animationBefore)
				return;
			// A swing just started. Only the first one after a click counts.
			bool first = freshClick;
			freshClick = false;
			Item item = Player.HeldItem;
			if (!first || Window > 0 || Rest > 0 || Player.altFunctionUse == 2 || Player.mount.Active
				|| item.damage <= 0 || !item.CountsAsClass(DamageClass.Melee) || !Has())
				return;
			Window = WindowTicks;
			Rest = RestTicks;
			shownThisWindow = false;
		}

		public override void UpdateDead()
		{
			Window = Rest = 0;
			toReturn.Clear();
		}

		public override bool CanBeHitByNPC(NPC npc, ref int cooldownSlot)
		{
			incoming = null;
			return true;
		}

		public override bool CanBeHitByProjectile(Projectile proj)
		{
			incoming = proj; // the game asks this right before it checks for a parry
			return true;
		}

		private bool TryDeflect(Rectangle mine, Rectangle theirs, Vector2 velocity)
		{
			// The same conditions as the Brand: facing it, it's moving, and you aren't already immune.
			if (Window <= 0 || Player.immune || velocity == Vector2.Zero || Math.Sign(theirs.Center.X - mine.Center.X) != Player.direction)
				return false;
			deflecting = true;
			if (!shownThisWindow)
			{
				shownThisWindow = true;
				SoundEngine.PlaySound(SoundID.NPCHit4, Player.Center);
				for (int i = 0; i < 12; i++)
					Dust.NewDustPerfect(Player.Center + new Vector2(Player.direction * 16, 0f), DustID.GoldFlame, Main.rand.NextVector2Circular(4f, 4f)).noGravity = true;
			}
			if (incoming != null && incoming.Hitbox == theirs && CanSendBack(incoming) && !toReturn.Contains(incoming))
				toReturn.Add(incoming);
			return true;
		}

		/// <summary>Lasers, big area attacks and anything that also hurts enemies are only blocked.</summary>
		public static bool CanSendBack(Projectile p) => p.active && p.hostile && !p.friendly && p.damage > 0
			&& p.aiStyle != ProjAIStyleID.ThickLaser && p.velocity.Length() * (p.extraUpdates + 1) >= 2f
			&& p.width <= 64 && p.height <= 64 && (p.ModProjectile == null || p.ModProjectile.ShouldUpdatePosition());

		/// <summary>Swaps the blocked shots for returned ones once all projectiles have moved.</summary>
		public void SendBack()
		{
			foreach (Projectile p in toReturn)
			{
				if (!CanSendBack(p))
					continue;
				float speed = MathHelper.Clamp(p.velocity.Length() * (p.extraUpdates + 1), 8f, 24f);
				NPC target = FindTarget(p);
				Vector2 way = target != null ? (target.Center - p.Center).SafeNormalize(-Vector2.UnitX) : -p.velocity.SafeNormalize(Vector2.UnitX);
				// The game doubles a hostile shot's damage when it hits a player.
				int damage = Math.Min((int)(p.damage * 2 * ReturnDamage), MaxReturnDamage);
				Vector2 from = p.Center;
				int type = p.type, identity = p.identity, owner = p.owner;
				p.active = false;
				if (Main.netMode == NetmodeID.MultiplayerClient)
				{
					ModPacket packet = Mod.GetPacket();
					packet.Write((byte)RPGLeveling.MessageType.DeflectShot);
					packet.Write((short)identity);
					packet.Write((byte)owner);
					packet.Send();
				}
				Projectile.NewProjectile(Player.GetSource_FromThis("Deflect"), from, way * speed, ModContent.ProjectileType<DeflectedShot>(), damage, 5f, Player.whoAmI, type);
			}
			toReturn.Clear();
		}

		/// <summary>Whoever fired it if known, otherwise the nearest enemy within 60 tiles.</summary>
		private NPC FindTarget(Projectile p)
		{
			if (p.TryGetGlobalProjectile(out LevelGlobalProjectile g) && g.SourceNPC >= 0 && g.SourceNPC < Main.maxNPCs && Main.npc[g.SourceNPC].CanBeChasedBy())
				return Main.npc[g.SourceNPC];
			NPC best = null;
			float nearest = 60 * 16;
			foreach (NPC n in Main.ActiveNPCs)
			{
				float distance = n.Distance(Player.Center);
				if (distance < nearest && n.CanBeChasedBy())
				{
					nearest = distance;
					best = n;
				}
			}
			return best;
		}

		/// <summary>Server: a player sent this shot back, so remove it for everyone.</summary>
		public static void ReceiveShot(int identity, int owner)
		{
			if (Main.netMode != NetmodeID.Server || owner != Main.myPlayer)
				return; // only the server's own (enemy) shots
			foreach (Projectile p in Main.ActiveProjectiles)
			{
				if (p.identity != identity || p.owner != owner || !CanSendBack(p))
					continue;
				p.active = false;
				NetMessage.SendData(MessageID.KillProjectile, -1, -1, null, identity, owner);
				return;
			}
		}

		private void ReadyCue()
		{
			SoundEngine.PlaySound(SoundID.MaxMana, Player.Center);
			for (int i = 0; i < 8; i++)
				Dust.NewDustPerfect(Player.Center + new Vector2(Player.direction * 10, -4f), DustID.GoldFlame, Main.rand.NextVector2Circular(1.5f, 1.5f)).noGravity = true;
		}
	}

	public class DeflectSystem : ModSystem
	{
		public override void PostUpdateProjectiles()
		{
			if (!Main.dedServ && !Main.gameMenu)
				Main.LocalPlayer.GetModPlayer<DeflectPlayer>().SendBack();
		}
	}

	/// <summary>An enemy's shot flying back. ai[0] is the original type, so it looks the same for everyone.</summary>
	public class DeflectedShot : ModProjectile
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Bullet;

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 16;
			Projectile.friendly = true;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 180;
			Projectile.DamageType = DamageClass.Default;
		}

		public override void AI()
		{
			Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
			if (Main.dedServ)
				return;
			Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.GoldFlame, Projectile.velocity * 0.1f);
			d.noGravity = true;
			Lighting.AddLight(Projectile.Center, 0.4f, 0.3f, 0.1f);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			int type = (int)Projectile.ai[0];
			if (type <= 0 || type >= ProjectileLoader.ProjectileCount)
				return true;
			Main.instance.LoadProjectile(type);
			Texture2D texture = TextureAssets.Projectile[type].Value;
			Rectangle frame = texture.Frame(1, Math.Max(1, Main.projFrames[type]));
			Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, frame, Color.White, Projectile.rotation, frame.Size() / 2f, 1f, SpriteEffects.None);
			return false;
		}
	}
}
