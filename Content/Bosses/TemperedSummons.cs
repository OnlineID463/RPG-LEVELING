using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Bosses;
using RPGLeveling.Common.Configs;
using RPGLeveling.Common.NPCs;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Content.Bosses
{
	/// <summary>
	/// Damar (24 Dec): a gem with no stats, dropped by elites after Plantera. Infusing a boss's normal summon with one
	/// makes its Tempered summon. Two go into the Gauntlet Sigil.
	/// </summary>
	public class TemperingGem : ModItem
	{
		public override string Texture => "Terraria/Images/Item_" + ItemID.LargeAmethyst;

		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 5;

		public override void SetDefaults()
		{
			Item.width = 22;
			Item.height = 22;
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = ItemRarityID.Lime;
			Item.value = Item.sellPrice(gold: 3);
			Item.color = new Color(150, 90, 170);
		}

		public override void PostUpdate() => Lighting.AddLight(Item.Center, 0.25f, 0.1f, 0.3f);
	}

	/// <summary>Elites drop Tempering Gems after Plantera (server or single player).</summary>
	public class TemperingGemDrop : GlobalNPC
	{
		public override void OnKill(NPC npc)
		{
			if (!NPC.downedPlantBoss || npc.boss || npc.friendly || npc.SpawnedFromStatue || !npc.TryGetGlobalNPC(out LevelGlobalNPC g) || !g.Elite)
				return;
			if (Main.rand.NextFloat(100f) < LevelingConfig.Instance.TemperingGemDropPercent)
				Item.NewItem(npc.GetSource_Loot(), npc.Hitbox, ModContent.ItemType<TemperingGem>());
		}
	}

	/// <summary>
	/// A Tempered boss summon: the boss's normal summon infused with a Tempering Gem. It calls that boss, Tempered,
	/// where and when the normal summon could. One instance is loaded per boss.
	/// </summary>
	[Autoload(false)]
	public class TemperedSummon : ModItem
	{
		public readonly string Key;
		public readonly int Boss, Base;
		private readonly Func<Player, bool> where;
		private readonly Func<bool> unlocked;

		public TemperedSummon() { }

		private TemperedSummon(string key, int boss, int baseItem, Func<Player, bool> where, Func<bool> unlocked)
		{
			Key = key;
			Boss = boss;
			Base = baseItem;
			this.where = where;
			this.unlocked = unlocked;
		}

		public override string Name => "Tempered" + Key;
		public override string Texture => "Terraria/Images/Item_" + Base;
		protected override bool CloneNewInstances => true;

		/// <summary>The summons in boss rush order.</summary>
		public static readonly TemperedSummon[] All =
		{
			new("SlimeCrown", NPCID.KingSlime, ItemID.SlimeCrown, _ => true, () => NPC.downedSlimeKing),
			new("Eye", NPCID.EyeofCthulhu, ItemID.SuspiciousLookingEye, _ => !Main.dayTime, () => NPC.downedBoss1),
			new("WormFood", NPCID.EaterofWorldsHead, ItemID.WormFood, p => p.ZoneCorrupt, () => NPC.downedBoss2),
			new("BloodySpine", NPCID.BrainofCthulhu, ItemID.BloodySpine, p => p.ZoneCrimson, () => NPC.downedBoss2),
			new("Abeemination", NPCID.QueenBee, ItemID.Abeemination, p => p.ZoneJungle, () => NPC.downedQueenBee),
			new("ClothierDoll", NPCID.SkeletronHead, ItemID.ClothierVoodooDoll, _ => !Main.dayTime, () => NPC.downedBoss3),
			new("DeerThing", NPCID.Deerclops, ItemID.DeerThing, p => p.ZoneSnow, () => NPC.downedDeerclops),
			new("GuideDoll", NPCID.WallofFlesh, ItemID.GuideVoodooDoll, p => p.ZoneUnderworldHeight, () => Main.hardMode),
			new("GelatinCrystal", NPCID.QueenSlimeBoss, ItemID.QueenSlimeCrystal, p => p.ZoneHallow, () => NPC.downedQueenSlime),
			new("MechanicalWorm", NPCID.TheDestroyer, ItemID.MechanicalWorm, _ => !Main.dayTime, () => NPC.downedMechBoss1),
			new("MechanicalEye", NPCID.Retinazer, ItemID.MechanicalEye, _ => !Main.dayTime, () => NPC.downedMechBoss2),
			new("MechanicalSkull", NPCID.SkeletronPrime, ItemID.MechanicalSkull, _ => !Main.dayTime, () => NPC.downedMechBoss3),
			new("LifeFruit", NPCID.Plantera, ItemID.LifeFruit, p => p.ZoneJungle && (p.ZoneRockLayerHeight || p.ZoneDirtLayerHeight), () => NPC.downedPlantBoss),
			new("PowerCell", NPCID.Golem, ItemID.LihzahrdPowerCell, p => p.ZoneLihzhardTemple, () => NPC.downedGolemBoss),
			new("TruffleWorm", NPCID.DukeFishron, ItemID.TruffleWorm, p => p.ZoneBeach, () => NPC.downedFishron),
			new("Lacewing", NPCID.HallowBoss, ItemID.EmpressButterfly, p => p.ZoneHallow && !Main.dayTime, () => NPC.downedEmpressOfLight),
			new("AncientCloth", NPCID.CultistBoss, ItemID.AncientCloth, p => p.ZoneDungeon, () => NPC.downedAncientCultist),
			new("CelestialSigil", NPCID.MoonLordCore, ItemID.CelestialSigil, _ => true, () => NPC.downedMoonlord),
		};

		public static TemperedSummon ByBoss(int boss) => Array.Find(All, s => s.Boss == boss);

		public static void LoadAll(Mod mod)
		{
			foreach (TemperedSummon s in All)
				mod.AddContent(s);
		}

		public override void SetStaticDefaults()
		{
			Item.ResearchUnlockCount = 1;
			ItemID.Sets.SortingPriorityBossSpawns[Type] = 20;
		}

		public override void SetDefaults()
		{
			Item.CloneDefaults(Base);
			Item.consumable = false; // Damar (24 Dec): reusable, like a key
			Item.maxStack = 20;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = Item.useAnimation = 45;
			Item.makeNPC = 0;
			Item.shoot = ProjectileID.None;
			Item.bait = 0;
			Item.createTile = -1;
			Item.healLife = 0;
			Item.rare = ItemRarityID.Yellow;
			Item.value = Item.sellPrice(gold: 5);
			Item.UseSound = SoundID.Roar;
		}

		public override bool CanUseItem(Player player)
		{
			if (!LevelingConfig.Instance.EnableTemperedBosses || BossVariantSystem.AnyBossAlive() || BossRushSystem.ClientActive)
				return false;
			if (Boss == NPCID.WallofFlesh && Main.wofNPCIndex >= 0)
				return false;
			return where(player);
		}

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI != Main.myPlayer)
				return true;
			if (player.HasBuff(BuffID.Tipsy))
				player.GetModPlayer<Common.Secrets.SecretPlayer>().Find(Common.Secrets.SecretId.SlurredSummons);
			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				ModPacket p = Mod.GetPacket();
				p.Write((byte)global::RPGLeveling.RPGLeveling.MessageType.TemperedSummon);
				p.Write(Boss);
				p.Send();
			}
			else
				Summon(player.whoAmI, Boss);
			return true;
		}

		/// <summary>Server or single player: calls the boss, Tempered.</summary>
		public static void Summon(int byPlayer, int boss)
		{
			if (byPlayer < 0 || byPlayer >= Main.maxPlayers || !Main.player[byPlayer].active || ByBoss(boss) == null
				|| BossVariantSystem.AnyBossAlive() || BossRushSystem.Active)
				return;
			BossVariantSystem.Arm(byPlayer, Lang.GetNPCNameValue(boss));
			BossVariantSystem.LastSummonTick = Main.GameUpdateCount;
			BossRushSystem.SpawnBoss(Main.player[byPlayer], boss);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(Base)
				.AddIngredient<TemperingGem>()
				.AddTile(TileID.MythrilAnvil)
				.AddCondition(Terraria.Localization.Language.GetOrRegister("Mods.RPGLeveling.Conditions.BossBeaten"), unlocked)
				.Register();
		}

		// ---------- The corrupted aura (Damar, 24 Dec) ----------

		private static float Pulse => 0.55f + 0.25f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 2.2f);

		private static void DrawAura(SpriteBatch sb, Texture2D tex, Vector2 pos, Rectangle? frame, Vector2 origin, float scale, float rotation)
		{
			Color c = new Color(110, 30, 150, 0) * Pulse;
			for (int i = 0; i < 4; i++)
			{
				Vector2 off = (MathHelper.PiOver2 * i + Main.GlobalTimeWrappedHourly).ToRotationVector2() * 2.5f * scale;
				sb.Draw(tex, pos + off, frame, c, rotation, origin, scale, SpriteEffects.None, 0f);
			}
		}

		public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
		{
			DrawAura(spriteBatch, TextureAssets.Item[Type].Value, position, frame, origin, scale, 0f);
			return true;
		}

		public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
		{
			Texture2D tex = TextureAssets.Item[Type].Value;
			Rectangle frame = Main.itemAnimations[Type] != null ? Main.itemAnimations[Type].GetFrame(tex, Main.itemFrameCounter[whoAmI]) : tex.Frame();
			Vector2 pos = Item.Bottom - Main.screenPosition - new Vector2(0, frame.Height / 2f);
			DrawAura(spriteBatch, tex, pos, frame, frame.Size() / 2f, scale, rotation);
			return true;
		}

		public override void PostUpdate()
		{
			if (Main.rand.NextBool(12))
			{
				Dust d = Dust.NewDustDirect(Item.position, Item.width, Item.height, DustID.Shadowflame, 0f, -0.6f, 120, default, 0.8f);
				d.noGravity = true;
			}
		}
	}
}
