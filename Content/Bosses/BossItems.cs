using Microsoft.Xna.Framework;
using RPGLeveling.Common.Bosses;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Content.Bosses
{
	/// <summary>
	/// Damar (23 Dec): makes the next boss summoned within 5 minutes Tempered. Works for every boss, including those
	/// with no summon item of their own (Wall of Flesh, Plantera, Golem, the evil bosses from orbs and hearts).
	/// </summary>
	public class TemperingStone : ModItem
	{
		public override string Texture => "Terraria/Images/Item_" + ItemID.LargeRuby;

		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 3;

		public override void SetDefaults()
		{
			Item.width = 24;
			Item.height = 24;
			Item.maxStack = 30;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = Item.useAnimation = 30;
			Item.consumable = true;
			Item.rare = ItemRarityID.Orange;
			Item.value = Item.sellPrice(gold: 2);
			Item.UseSound = SoundID.Item119;
			Item.color = new Color(255, 150, 80);
		}

		public override bool CanUseItem(Player player) => Common.Configs.LevelingConfig.Instance.EnableTemperedBosses
			&& !BossVariantSystem.AnyBossAlive() && !BossRushSystem.ClientActive;

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI != Main.myPlayer)
				return true;
			if (player.HasBuff(BuffID.Tipsy))
				player.GetModPlayer<Common.Secrets.SecretPlayer>().Find(Common.Secrets.SecretId.SlurredSummons);
			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				ModPacket p = Mod.GetPacket();
				p.Write((byte)global::RPGLeveling.RPGLeveling.MessageType.TemperArm);
				p.Send();
			}
			else
				BossVariantSystem.Arm(player.whoAmI);
			return true;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.SoulofNight, 5)
				.AddIngredient(ItemID.SoulofLight, 5)
				.AddRecipeGroup(BossVariantSystem.AnyGemGroup)
				.AddTile(TileID.Anvils)
				.Register();
		}
	}

	/// <summary>Dropped by every Tempered boss. Five of them go into a Gauntlet Sigil.</summary>
	public class TemperedTrophy : ModItem
	{
		public override string Texture => "Terraria/Images/Item_" + ItemID.KingSlimeTrophy;

		public override void SetDefaults()
		{
			Item.width = 30;
			Item.height = 30;
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = ItemRarityID.LightPurple;
			Item.value = Item.sellPrice(gold: 1);
			Item.color = new Color(255, 150, 80);
		}
	}

	/// <summary>
	/// Damar (23 Dec): starts the boss rush after Moon Lord. Every boss from King Slime to Moon Lord comes in order, all
	/// Arch Tempered. Used twice within 5 seconds to start, after a warning about the Wall of Flesh fight.
	/// </summary>
	public class GauntletSigil : ModItem
	{
		public override string Texture => "Terraria/Images/Item_" + ItemID.CelestialSigil;

		private static ulong confirmUntil;

		public override void SetDefaults()
		{
			Item.width = 30;
			Item.height = 30;
			Item.maxStack = 20;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = Item.useAnimation = 45;
			Item.consumable = true;
			Item.rare = ItemRarityID.Red;
			Item.value = Item.sellPrice(gold: 10);
			Item.color = new Color(200, 130, 255);
		}

		public override bool CanUseItem(Player player) => Common.Configs.LevelingConfig.Instance.EnableTemperedBosses
			&& NPC.downedMoonlord && !BossVariantSystem.AnyBossAlive() && !BossRushSystem.ClientActive;

		// Only used up once the rush actually starts.
		public override bool ConsumeItem(Player player) => player.whoAmI == Main.myPlayer && starting;

		private static bool starting;

		public override bool? UseItem(Player player)
		{
			starting = false;
			if (player.whoAmI != Main.myPlayer)
				return true;
			ulong now = Main.GameUpdateCount;
			if (now > confirmUntil)
			{
				confirmUntil = now + 300;
				Main.NewText("The Wall of Flesh fight takes place in the far right of the Underworld. Prepare a bridge there before starting the rush.", new Color(255, 120, 90));
				Main.NewText("Use the Gauntlet Sigil again within 5 seconds to begin.", new Color(200, 130, 255));
				return true;
			}
			confirmUntil = 0;
			starting = true;
			if (BossRushSystem.WearsPartyHat(player))
				player.GetModPlayer<Common.Secrets.SecretPlayer>().Find(Common.Secrets.SecretId.DressCode);
			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				ModPacket p = Mod.GetPacket();
				p.Write((byte)global::RPGLeveling.RPGLeveling.MessageType.RushStart);
				p.Send();
			}
			else
				BossRushSystem.Start(player.whoAmI);
			return true;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.LunarBar, 20)
				.AddIngredient<TemperedTrophy>(5)
				.AddTile(TileID.LunarCraftingStation)
				.AddCondition(Condition.DownedMoonLord)
				.Register();
		}
	}

	/// <summary>The reward for finishing the boss rush.</summary>
	public class ChampionEmblem : ModItem
	{
		public override string Texture => "Terraria/Images/Item_" + ItemID.CelestialEmblem;

		public override void SetDefaults()
		{
			Item.width = 28;
			Item.height = 28;
			Item.accessory = true;
			Item.rare = ItemRarityID.Purple;
			Item.value = Item.sellPrice(gold: 25);
			Item.defense = 4;
			Item.color = new Color(200, 130, 255);
		}

		public override void UpdateAccessory(Player player, bool hideVisual)
		{
			player.GetDamage(DamageClass.Generic) += 0.08f;
			player.GetCritChance(DamageClass.Generic) += 4f;
			player.moveSpeed += 0.05f;
		}
	}
}
