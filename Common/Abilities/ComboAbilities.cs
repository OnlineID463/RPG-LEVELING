using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Proficiency;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	/// <summary>Pincushion, Payback and Spellweaver (Damar, 27 Dec). Their extra hits are plain strikes: defense applies, but
	/// there's no crit, lifesteal or on-hit effect, so none of them can set another off.</summary>
	public class ComboAbilitiesPlayer : ModPlayer
	{
		// ---------- Pincushion ----------
		public const int BladesMax = 8, RipOutAfter = 60;
		public const float RipOutShare = 0.40f;
		private int sinceThrow;
		private bool bladesOut;

		// ---------- Payback ----------
		public const float PaybackCap = 0.5f, PaybackPower = 5f, PaybackRange = 15 * 16f;
		public float Stored { get; private set; }
		public bool PaybackReady => Stored > 0f && Stored >= Player.statLifeMax2 * PaybackCap;
		/// <summary>Set by Stagger, which turns the hit itself into 1 damage and drains the rest.</summary>
		public int StaggeredHit;

		// ---------- Spellweaver ----------
		public const int WeaveWindow = 6 * 60, WeaveWait = 8 * 60, SpellsNeeded = 3;
		public const float WeavePower = 1.5f, WeaveRange = 6 * 16f;
		private readonly Dictionary<int, uint> spells = new();
		private int weaveWait;

		private AbilityPlayer AP => Player.GetModPlayer<AbilityPlayer>();
		private bool Has(AbilityId id) => AP.Has(id);
		private static bool Counts(NPC npc) => !npc.friendly && npc.lifeMax > 5;

		private static void Strike(NPC n, float damage, Vector2 from, DamageClass type) =>
			n.SimpleStrikeNPC(Math.Max(1, (int)damage), n.Center.X >= from.X ? 1 : -1, false, 0f, type);

		private static void StrikeAround(Vector2 center, float range, float damage, DamageClass type)
		{
			foreach (NPC n in Main.ActiveNPCs)
				if (n.CanBeChasedBy() && n.Hitbox.Distance(center) <= range)
					Strike(n, damage, center, type);
		}

		private void Ring(Vector2 center, float range, int dust)
		{
			for (int i = 0; i < 48; i++)
				Dust.NewDustPerfect(center + (MathHelper.TwoPi * i / 48f).ToRotationVector2() * range * 0.3f, dust,
					(MathHelper.TwoPi * i / 48f).ToRotationVector2() * range / 24f).noGravity = true;
		}

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			if (weaveWait > 0)
				weaveWait--;
			if (!Has(AbilityId.Payback))
				Stored = 0f;
			else if (PaybackReady && Main.GameUpdateCount % 12 == 0)
				Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.Torch, 0f, -2f).noGravity = true;

			bool throwing = Player.itemAnimation > 0 && ProficiencyData.Classify(Player.HeldItem) == WeaponType.Throwing;
			sinceThrow = throwing ? 0 : sinceThrow + 1;
			if (bladesOut && sinceThrow >= RipOutAfter)
				RipOut();
		}

		public override void UpdateDead()
		{
			Stored = 0f;
			spells.Clear();
			if (bladesOut)
				DropBlades();
		}

		private void DropBlades()
		{
			bladesOut = false;
			foreach (NPC n in Main.ActiveNPCs)
				if (n.TryGetGlobalNPC(out PincushionNPC g))
					g.Blades.Clear();
		}

		private void RipOut()
		{
			bladesOut = false;
			bool any = false;
			foreach (NPC n in Main.ActiveNPCs)
			{
				if (!n.TryGetGlobalNPC(out PincushionNPC g) || g.Blades.Count == 0)
					continue;
				float total = 0f;
				foreach (var blade in g.Blades)
					total += blade.Damage;
				g.Blades.Clear();
				if (!Has(AbilityId.Pincushion) || n.dontTakeDamage)
					continue;
				any = true;
				Strike(n, total * RipOutShare, Player.Center, DamageClass.Throwing);
				for (int i = 0; i < 10; i++)
					Dust.NewDust(n.position, n.width, n.height, DustID.Blood);
			}
			if (any)
				SoundEngine.PlaySound(SoundID.Item71, Player.Center);
		}

		public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Player.whoAmI != Main.myPlayer || !Counts(target))
				return;
			if (item.CountsAsClass(DamageClass.Melee))
				TryPayback();
			else if (item.CountsAsClass(DamageClass.Magic))
				Weave(item.type, target, damageDone);
		}

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Player.whoAmI != Main.myPlayer || !Counts(target) || proj.minion || proj.sentry || !proj.TryGetGlobalProjectile(out ComboProjectile g))
				return;
			if (g.Thrown && target.life <= 0)
				AP.Add("thrownKills");
			if (g.Thrown && target.life > 0 && Has(AbilityId.Pincushion) && proj.aiStyle != ProjAIStyleID.Explosive
				&& target.TryGetGlobalNPC(out PincushionNPC pins) && pins.Blades.Count < BladesMax)
			{
				pins.Blades.Add((damageDone, proj.type, Main.rand.NextVector2Circular(target.width * 0.35f, target.height * 0.35f), Main.rand.NextFloat(MathHelper.TwoPi)));
				bladesOut = true;
			}
			if (g.ItemType <= 0)
				return;
			if (proj.CountsAsClass(DamageClass.Melee))
				TryPayback();
			else if (proj.CountsAsClass(DamageClass.Magic))
				Weave(g.ItemType, target, damageDone);
		}

		private void Weave(int itemType, NPC target, int damageDone)
		{
			if (weaveWait > 0 || !Has(AbilityId.Spellweaver))
				return;
			uint now = Main.GameUpdateCount;
			spells[itemType] = now;
			int recent = 0;
			foreach (uint at in spells.Values)
				if (now - at <= WeaveWindow)
					recent++;
			if (recent < SpellsNeeded)
				return;
			spells.Clear();
			weaveWait = WeaveWait;
			StrikeAround(target.Center, WeaveRange, damageDone * WeavePower, DamageClass.Magic);
			SoundEngine.PlaySound(SoundID.Item14, target.Center);
			Ring(target.Center, WeaveRange, DustID.PurpleTorch);
		}

		public override void OnHurt(Player.HurtInfo info)
		{
			int damage = Math.Max(info.Damage, StaggeredHit);
			StaggeredHit = 0;
			if (Player.whoAmI != Main.myPlayer || info.PvP || !Has(AbilityId.Payback) || !FromEnemy(info.DamageSource))
				return;
			bool was = PaybackReady;
			Stored = Math.Min(Stored + damage, Player.statLifeMax2 * PaybackCap);
			if (!was && PaybackReady)
				CombatText.NewText(Player.getRect(), new Color(255, 140, 60), "Payback ready!");
		}

		private static bool FromEnemy(PlayerDeathReason why)
		{
			if (why.SourceNPCIndex >= 0)
				return true;
			int i = why.SourceProjectileLocalIndex;
			return i >= 0 && i < Main.maxProjectiles && Main.projectile[i].hostile && !Main.projectile[i].trap;
		}

		private void TryPayback()
		{
			if (!PaybackReady || !Has(AbilityId.Payback))
				return;
			float damage = Stored * PaybackPower;
			Stored = 0f; // before the blast, so nothing it causes can release it twice
			StrikeAround(Player.Center, PaybackRange, damage, DamageClass.Melee);
			SoundEngine.PlaySound(SoundID.Item14, Player.Center);
			Ring(Player.Center, PaybackRange, DustID.Torch);
		}
	}

	/// <summary>Which weapon a shot came from, and whether it's a thrown weapon itself.</summary>
	public class ComboProjectile : GlobalProjectile
	{
		public override bool InstancePerEntity => true;
		public int ItemType;
		public bool Thrown;

		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			if (source is EntitySource_ItemUse use && use.Item != null)
			{
				ItemType = use.Item.type;
				Thrown = ProficiencyData.Classify(use.Item) == WeaponType.Throwing;
			}
			else if (source is EntitySource_Parent { Entity: Projectile parent } && parent.TryGetGlobalProjectile(out ComboProjectile g))
				ItemType = g.ItemType;
		}
	}

	/// <summary>Thrown weapons stuck in an enemy. Only the thrower sees and tracks their own.</summary>
	public class PincushionNPC : GlobalNPC
	{
		public override bool InstancePerEntity => true;
		public List<(int Damage, int Type, Vector2 Offset, float Rotation)> Blades = new();

		public override GlobalNPC Clone(NPC from, NPC to)
		{
			var clone = (PincushionNPC)base.Clone(from, to);
			clone.Blades = new();
			return clone;
		}

		public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			foreach (var blade in Blades)
			{
				Main.instance.LoadProjectile(blade.Type);
				Texture2D texture = TextureAssets.Projectile[blade.Type].Value;
				Rectangle frame = texture.Frame(1, Math.Max(1, Main.projFrames[blade.Type]));
				spriteBatch.Draw(texture, npc.Center + blade.Offset - screenPos, frame, drawColor, blade.Rotation, frame.Size() / 2f, 0.8f, SpriteEffects.None, 0f);
			}
		}
	}

	/// <summary>Soul Link (Damar, 27 Dec), multiplayer only: the linked player takes 30% of the damage their nearest ally
	/// would take, and half of their life regeneration also heals that ally.</summary>
	public class SoulLinkPlayer : ModPlayer
	{
		public const float DamageShare = 0.30f, RegenShare = 0.50f, LifeFloor = 0.25f, Range = 40 * 16f;
		public const int HealEvery = 120;
		private enum Kind : byte { Damage, Heal }
		private float healing;
		private int healTimer;

		private static bool Linked(Player p) => p.active && !p.dead && !p.ghost && p.GetModPlayer<AbilityPlayer>().Has(AbilityId.SoulLink)
			&& p.statLife > p.statLifeMax2 * LifeFloor;

		/// <summary>The nearest living ally within 40 tiles of a player, or null.</summary>
		public static Player NearestAlly(Player from)
		{
			Player best = null;
			float nearest = Range * Range;
			foreach (Player p in Main.ActivePlayers)
			{
				if (p.whoAmI == from.whoAmI || p.dead || p.ghost || (from.team != 0 && p.team != from.team))
					continue;
				float d = p.DistanceSQ(from.Center);
				if (d <= nearest)
				{
					nearest = d;
					best = p;
				}
			}
			return best;
		}

		/// <summary>Whoever is linked to this player, nearest first. Only one of them shares each hit.</summary>
		private static Player FindLinker(Player hurt)
		{
			Player best = null;
			foreach (Player p in Main.ActivePlayers)
				if (p.whoAmI != hurt.whoAmI && Linked(p) && NearestAlly(p) == hurt && (best == null || p.DistanceSQ(hurt.Center) < best.DistanceSQ(hurt.Center)))
					best = p;
			return best;
		}

		/// <summary>How much of a hit the linked player can take without going below 25% life.</summary>
		public static int Share(Player linker, int damage) =>
			Math.Max(0, Math.Min((int)(damage * DamageShare), linker.statLife - (int)Math.Ceiling(linker.statLifeMax2 * LifeFloor)));

		public override void ModifyHurt(ref Player.HurtModifiers modifiers)
		{
			if (Player.whoAmI != Main.myPlayer || Main.netMode != NetmodeID.MultiplayerClient || modifiers.PvP)
				return;
			modifiers.ModifyHurtInfo += (ref Player.HurtInfo info) =>
			{
				Player linker = info.Damage > 1 ? FindLinker(Player) : null;
				int share = linker == null ? 0 : Share(linker, info.Damage);
				if (share <= 0)
					return;
				info.Damage -= share;
				Send(Kind.Damage, linker.whoAmI, share);
			};
		}

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer || Main.netMode != NetmodeID.MultiplayerClient)
				return;
			Player ally = Linked(Player) ? NearestAlly(Player) : null;
			if (ally == null)
			{
				healing = 0f;
				healTimer = 0;
				return;
			}
			healing += Math.Max(0, Player.lifeRegen) / 120f * RegenShare; // lifeRegen is half-life per second
			if (Main.GameUpdateCount % 20 == 0)
				Dust.NewDustPerfect(Vector2.Lerp(Player.Center, ally.Center, Main.rand.NextFloat()), DustID.LifeDrain, Vector2.Zero).noGravity = true;
			if (++healTimer < HealEvery)
				return;
			healTimer = 0;
			int whole = (int)healing;
			healing -= whole;
			if (whole > 0 && ally.statLife < ally.statLifeMax2)
				Send(Kind.Heal, ally.whoAmI, whole);
		}

		private void Send(Kind kind, int to, int amount)
		{
			ModPacket p = Mod.GetPacket();
			p.Write((byte)RPGLeveling.MessageType.SoulLink);
			p.Write((byte)kind);
			p.Write((byte)to);
			p.Write(amount);
			p.Send();
		}

		/// <summary>Client -> server -> the one player it's for, who changes their own life.</summary>
		public static void Receive(BinaryReader reader)
		{
			var kind = (Kind)reader.ReadByte();
			int to = reader.ReadByte(), amount = reader.ReadInt32();
			if (Main.netMode == NetmodeID.Server)
			{
				if (to >= Main.maxPlayers || !Main.player[to].active)
					return;
				ModPacket p = ModContent.GetInstance<RPGLeveling>().GetPacket();
				p.Write((byte)RPGLeveling.MessageType.SoulLink);
				p.Write((byte)kind);
				p.Write((byte)to);
				p.Write(amount);
				p.Send(to);
				return;
			}
			if (to == Main.myPlayer)
				Apply(Main.LocalPlayer, kind == Kind.Heal, amount);
		}

		public static void Apply(Player me, bool heal, int amount)
		{
			if (me.dead || amount <= 0)
				return;
			if (heal)
			{
				me.Heal(Math.Min(amount, 50));
				return;
			}
			// Straight off your life, not a hit: no invincibility, and it can't be shared again.
			int floor = (int)Math.Ceiling(me.statLifeMax2 * LifeFloor);
			int take = Math.Min(amount, me.statLife - floor);
			if (take <= 0)
				return;
			me.statLife -= take;
			CombatText.NewText(me.getRect(), new Color(255, 90, 140), take);
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.PlayerLifeMana, -1, -1, null, me.whoAmI);
		}
	}
}
