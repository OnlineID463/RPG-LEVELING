using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace RPGLeveling.Content.Imbues
{
	/// <summary>One item per gem type and tier (14 types x 10 tiers), registered by ImbueRegistration.</summary>
	[Autoload(false)]
	public class ImbueItem : ModItem
	{
		/// <summary>Item type id for [imbue type, tier].</summary>
		public static int[,] ItemTypes = new int[ImbueData.Count, ImbueData.CursedTier + 1];

		public readonly ImbueType Kind;
		public readonly int Tier;

		public ImbueItem(ImbueType kind, int tier)
		{
			Kind = kind;
			Tier = tier;
		}

		protected override bool CloneNewInstances => true;

		public override string Name => $"{Kind}Gem{Tier}";

		public override string Texture => $"RPGLeveling/Content/Imbues/Gems/{Kind}";

		public override LocalizedText DisplayName => ImbueData.IsCursed(Tier)
			? Language.GetText("Mods.RPGLeveling.Imbues.CursedGemName").WithFormatArgs(ImbueData.Name(Kind))
			: Language.GetText("Mods.RPGLeveling.Imbues.GemName").WithFormatArgs(ImbueData.Name(Kind), ImbueData.Roman(Tier));

		public override LocalizedText Tooltip => LocalizedText.Empty;

		public static int GetType(ImbueType kind, int tier) => ItemTypes[(int)kind, tier];

		public override void SetStaticDefaults()
		{
			ItemTypes[(int)Kind, Tier] = Type;
			Item.ResearchUnlockCount = 3;
		}

		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 20;
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = ImbueData.IsCursed(Tier) ? ItemRarityID.Purple : Tier;
			Item.value = Item.sellPrice(silver: 10 * Tier * Tier);
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			tooltips.Add(new TooltipLine(Mod, "ImbueEffect", ImbueData.Describe(Kind, Tier)) { OverrideColor = ImbueData.Color(Kind) });
			string fits = Common.Configs.LevelingConfig.Instance.RestrictGemsByGearType
				? ImbueData.FitsText(ImbueData.Fits(Kind))
				: "weapons, armor and accessories";
			tooltips.Add(new TooltipLine(Mod, "ImbueFits", $"Fits {fits}") { OverrideColor = new Color(255, 220, 120) });
			tooltips.Add(new TooltipLine(Mod, "ImbueHow", "Socket it at a Tinkerer's Workshop (right-click it)"));
			if (Common.Configs.LevelingConfig.Instance.SocketingNeedsGoblinArmy && !NPC.downedGoblins)
				tooltips.Add(new TooltipLine(Mod, "ImbueLocked", "Socketing unlocks after the Goblin Army is defeated") { OverrideColor = new Color(255, 120, 90) });
			if (ImbueData.SingleTier(Kind))
			{
				tooltips.Add(new TooltipLine(Mod, "ImbueStasis", "For challenge runs, or to hold your level while you help a friend") { OverrideColor = Color.Gray });
				return;
			}
			if (ImbueData.IsCursed(Tier))
			{
				tooltips.Add(new TooltipLine(Mod, "ImbueCurse", $"Curse: {ImbueData.CurseText(Kind)} (every Cursed gem adds its own)") { OverrideColor = new Color(255, 80, 80) });
				tooltips.Add(new TooltipLine(Mod, "ImbueCurseCap", $"While one is socketed, the {ImbueData.Name(Kind)} cap rises by {Common.Configs.LevelingConfig.Instance.CursedGemCapRaisePercent}%") { OverrideColor = new Color(200, 140, 255) });
			}
			if (Tier == ImbueData.MaxTier && ImbueData.HasCursed(Kind))
				tooltips.Add(new TooltipLine(Mod, "ImbueUpgrade", $"Combine {ImbueRecipes.Combine} at an Ancient Manipulator with Lunar Bars and souls to make a Cursed gem (after Moon Lord). They also drop rarely after Plantera"));
			if (Tier < ImbueData.MaxTier)
				tooltips.Add(new TooltipLine(Mod, "ImbueUpgrade", $"Combine {ImbueRecipes.Combine} at a Work Bench with materials to make tier {ImbueData.Roman(Tier + 1)}"));
			if (Tier == Math.Clamp(Common.Configs.LevelingConfig.Instance.CraftedGemTier, 1, ImbueData.MaxTier))
				tooltips.Add(new TooltipLine(Mod, "ImbueCraft", "In Hardmode it can also be crafted at a Mythril Anvil from a Large Gem") { OverrideColor = Color.Gray });
			tooltips.Add(new TooltipLine(Mod, "ImbueCap", $"Total from all {ImbueData.Name(Kind)} gems is capped at {ImbueData.Format(Kind, ImbueData.Cap(Kind) * Common.Progression.CurrentCapScale)} now ({ImbueData.Format(Kind, ImbueData.Cap(Kind))} after Moon Lord)") { OverrideColor = Color.Gray });
		}

		public override Color? GetAlpha(Color lightColor) => ImbueData.IsCursed(Tier)
			? Color.Lerp(lightColor, new Color(120, 30, 60), 0.45f)
			: Color.Lerp(lightColor, Color.White, 0.4f);

		public override bool PreDrawInInventory(Microsoft.Xna.Framework.Graphics.SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
		{
			if (!ImbueData.IsCursed(Tier))
				return true;
			// A dark red aura behind the gem marks it as Cursed.
			var tex = Terraria.GameContent.TextureAssets.Item[Type].Value;
			float pulse = 0.6f + 0.25f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 3f);
			for (int i = 0; i < 4; i++)
			{
				Vector2 off = new Vector2(2f, 0f).RotatedBy(MathHelper.PiOver2 * i);
				spriteBatch.Draw(tex, position + off, frame, new Color(170, 20, 40) * pulse, 0f, origin, scale, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);
			}
			spriteBatch.Draw(tex, position, frame, Color.Lerp(drawColor, new Color(150, 40, 70), 0.4f), 0f, origin, scale, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);
			return false;
		}

		public override void AddRecipes()
		{
			if (ImbueData.SingleTier(Kind))
			{
				// Stasis: cheap on purpose, since it only takes something away. Any time, at a Work Bench.
				Recipe stasis = CreateRecipe();
				stasis.AddIngredient(ItemID.Amethyst);
				stasis.AddIngredient(ItemID.StoneBlock, 20);
				stasis.AddTile(TileID.WorkBenches);
				stasis.Register();
				return;
			}

			// Hardmode crafting: a Large Gem, potion materials and souls make this tier from scratch.
			if (Tier == Math.Clamp(Common.Configs.LevelingConfig.Instance.CraftedGemTier, 1, ImbueData.MaxTier))
				ImbueRecipes.AddGemCraft(CreateRecipe(), Kind);

			if (ImbueData.IsCursed(Tier))
			{
				// Damar (19 Dec): Cursed gems are boss-gated like the other tiers: after Moon Lord, two tier X gems.
				Recipe cursed = CreateRecipe();
				cursed.AddIngredient(GetType(Kind, ImbueData.MaxTier), ImbueRecipes.Combine);
				cursed.AddIngredient(ItemID.LunarBar, 10);
				cursed.AddIngredient(ItemID.SoulofNight, 15);
				cursed.AddIngredient(ItemID.Ectoplasm, 5);
				ImbueRecipes.ScaleCost(cursed, 1);
				cursed.AddCondition(Condition.DownedMoonLord);
				cursed.AddTile(TileID.LunarCraftingStation);
				cursed.Register();
				return;
			}

			if (Tier < 2)
				return;

			Recipe recipe = CreateRecipe();
			recipe.AddIngredient(GetType(Kind, Tier - 1), ImbueRecipes.Combine);
			ImbueRecipes.AddUpgradeCost(recipe, Tier);
			ImbueRecipes.ScaleCost(recipe, 1);
			recipe.AddTile(TileID.WorkBenches);
			recipe.Register();
		}
	}

	/// <summary>Registers every gem type and tier.</summary>
	public class ImbueRegistration : ILoadable
	{
		public void Load(Mod mod)
		{
			for (int t = 0; t < ImbueData.Count; t++)
			{
				for (int tier = 1; tier <= (ImbueData.SingleTier((ImbueType)t) ? 1 : ImbueData.MaxTier); tier++)
					mod.AddContent(new ImbueItem((ImbueType)t, tier));
				if (ImbueData.HasCursed((ImbueType)t))
					mod.AddContent(new ImbueItem((ImbueType)t, ImbueData.CursedTier));
			}
		}

		public void Unload()
		{
			ImbueItem.ItemTypes = new int[ImbueData.Count, ImbueData.CursedTier + 1];
		}
	}

	/// <summary>Materials and boss gates for making each tier. Edit here to rebalance.</summary>
	public static class ImbueRecipes
	{
		public const string GoldBars = "RPGLeveling:GoldBars";
		public const string EvilBars = "RPGLeveling:EvilBars";
		public const string EvilScales = "RPGLeveling:EvilScales";
		public const string EvilChunks = "RPGLeveling:EvilChunks";
		public const string IronOres = "RPGLeveling:IronOres";

		private static Condition eocOrEvil;

		public static void AddRecipeGroups()
		{
			RecipeGroup.RegisterGroup(GoldBars, new RecipeGroup(() => "Any Gold Bar", ItemID.GoldBar, ItemID.PlatinumBar));
			RecipeGroup.RegisterGroup(EvilBars, new RecipeGroup(() => "Any Evil Bar", ItemID.DemoniteBar, ItemID.CrimtaneBar));
			RecipeGroup.RegisterGroup(EvilScales, new RecipeGroup(() => "Shadow Scale or Tissue Sample", ItemID.ShadowScale, ItemID.TissueSample));
			RecipeGroup.RegisterGroup(EvilChunks, new RecipeGroup(() => "Rotten Chunk or Vertebra", ItemID.RottenChunk, ItemID.Vertebrae));
			RecipeGroup.RegisterGroup(IronOres, new RecipeGroup(() => "Iron or Lead Ore", ItemID.IronOre, ItemID.LeadOre));
		}

		/// <summary>
		/// Hardmode recipe for crafting a gem outright, at a Mythril or Orichalcum Anvil. Each gem needs a Large Gem,
		/// the ingredients of the potion that matches its effect, and souls. Rarer gems (lower drop weight in the
		/// config) cost rarer souls: common gems take Light and Night, mid ones Flight, rare ones mechanical-boss souls.
		/// </summary>
		public static void AddGemCraft(Recipe r, ImbueType kind)
		{
			switch (kind)
			{
				case ImbueType.Crit: // Rage Potion herb, plus Lenses for a keen eye
					r.AddIngredient(ItemID.LargeAmber).AddIngredient(ItemID.Deathweed, 5).AddIngredient(ItemID.Lens, 3); break;
				case ImbueType.CritDamage: // Rage + Inferno
					r.AddIngredient(ItemID.LargeAmber).AddIngredient(ItemID.Fireblossom, 5).AddIngredient(ItemID.Deathweed, 3); break;
				case ImbueType.FlatDamage: // Titan Potion
					r.AddIngredient(ItemID.LargeDiamond).AddIngredient(ItemID.Shiverthorn, 5).AddIngredient(ItemID.Bone, 10); break;
				case ImbueType.Damage: // Wrath Potion herbs, plus evil boss scales
					r.AddIngredient(ItemID.LargeRuby).AddIngredient(ItemID.Deathweed, 5).AddRecipeGroup(EvilScales, 5).AddIngredient(ItemID.Fireblossom, 3); break;
				case ImbueType.DamageReduction: // Endurance Potion herb, plus Obsidian for toughness
					r.AddIngredient(ItemID.LargeSapphire).AddIngredient(ItemID.Obsidian, 10).AddIngredient(ItemID.Blinkroot, 5); break;
				case ImbueType.Defense: // Ironskin Potion
					r.AddIngredient(ItemID.LargeTopaz).AddRecipeGroup(IronOres, 10).AddIngredient(ItemID.Daybloom, 5); break;
				case ImbueType.AttackSpeed: // Tipsy / Ale
					r.AddIngredient(ItemID.LargeTopaz).AddIngredient(ItemID.Ale, 5).AddIngredient(ItemID.Shiverthorn, 3); break;
				case ImbueType.MoveSpeed: // Swiftness Potion
					r.AddIngredient(ItemID.LargeEmerald).AddIngredient(ItemID.Blinkroot, 5).AddIngredient(ItemID.Cactus, 10); break;
				case ImbueType.MaxLife: // Lifeforce Potion
					r.AddIngredient(ItemID.LargeRuby).AddIngredient(ItemID.Moonglow, 3).AddIngredient(ItemID.Shiverthorn, 3).AddIngredient(ItemID.Waterleaf, 3); break;
				case ImbueType.MaxMana: // Mana / Magic Power Potion
					r.AddIngredient(ItemID.LargeAmethyst).AddIngredient(ItemID.Moonglow, 5).AddIngredient(ItemID.FallenStar, 5); break;
				case ImbueType.LifeRegen: // Regeneration Potion
					r.AddIngredient(ItemID.LargeEmerald).AddIngredient(ItemID.Daybloom, 5).AddIngredient(ItemID.Mushroom, 5); break;
				case ImbueType.Lifesteal: // blood themed
					r.AddIngredient(ItemID.LargeAmethyst).AddIngredient(ItemID.Deathweed, 5).AddRecipeGroup(EvilChunks, 10); break;
				case ImbueType.HealingReceived: // Heartreach Potion herb, plus healing honey
					r.AddIngredient(ItemID.LargeEmerald).AddIngredient(ItemID.BottledHoney, 5).AddIngredient(ItemID.Daybloom, 5); break;
				case ImbueType.Experience: // knowledge themed: a Book from the Dungeon
					r.AddIngredient(ItemID.LargeSapphire).AddIngredient(ItemID.Book, 3).AddIngredient(ItemID.FallenStar, 5).AddIngredient(ItemID.Moonglow, 3); break;
				case ImbueType.Knockback: // heavy: Titan Potion herb plus Iron/Lead for weight
					r.AddIngredient(ItemID.LargeTopaz).AddIngredient(ItemID.Shiverthorn, 5).AddRecipeGroup(IronOres, 15); break;
				case ImbueType.MiningSpeed: // Mining Potion
					r.AddIngredient(ItemID.LargeTopaz).AddIngredient(ItemID.Blinkroot, 5).AddRecipeGroup(IronOres, 10).AddIngredient(ItemID.Moonglow, 3); break;
				case ImbueType.Reach: // Builder Potion
					r.AddIngredient(ItemID.LargeDiamond).AddIngredient(ItemID.Blinkroot, 5).AddIngredient(ItemID.Moonglow, 3).AddIngredient(ItemID.Wood, 25); break;
				case ImbueType.FishingPower: // Fishing Potion
					r.AddIngredient(ItemID.LargeSapphire).AddIngredient(ItemID.Waterleaf, 5).AddIngredient(ItemID.Moonglow, 3).AddIngredient(ItemID.Bass, 3); break;
				case ImbueType.Luck: // Luck Potion: Ladybugs and clovers
					r.AddIngredient(ItemID.LargeEmerald).AddIngredient(ItemID.Daybloom, 5).AddIngredient(ItemID.Waterleaf, 5).AddIngredient(ItemID.FallenStar, 5); break;
				case ImbueType.Thorns: // Thorns Potion
					r.AddIngredient(ItemID.LargeDiamond).AddIngredient(ItemID.Cactus, 10).AddIngredient(ItemID.Stinger, 5).AddIngredient(ItemID.Deathweed, 3); break;
			}

			int weight = Common.Configs.LevelingConfig.Instance.GemWeights.Get(kind);
			if (weight >= 12)
				r.AddIngredient(ItemID.SoulofLight, 5).AddIngredient(ItemID.SoulofNight, 5);
			else if (weight >= 8)
				r.AddIngredient(ItemID.SoulofLight, 4).AddIngredient(ItemID.SoulofNight, 4).AddIngredient(ItemID.SoulofFlight, 5);
			else if (weight >= 5)
				r.AddIngredient(ItemID.SoulofFlight, 10).AddIngredient(ItemID.SoulofNight, 5);
			else if (weight == 4)
				r.AddIngredient(kind switch
				{
					ImbueType.CritDamage => ItemID.SoulofMight,
					ImbueType.Damage => ItemID.SoulofFright,
					_ => ItemID.SoulofSight,
				}, 10).AddIngredient(ItemID.SoulofNight, 5);
			else
				r.AddIngredient(ItemID.SoulofMight, 5).AddIngredient(ItemID.SoulofSight, 5).AddIngredient(ItemID.SoulofFright, 5);

			ScaleCost(r, 0);
			r.AddTile(TileID.MythrilAnvil);
			r.AddCondition(Condition.Hardmode);
			r.Register();
		}

		public static int Combine => System.Math.Clamp(Common.Configs.LevelingConfig.Instance.GemsToCombine, 2, 5);

		/// <summary>Damar (20 Dec): scales every material after the first <paramref name="skip"/> ingredients
		/// (the gems) by the Gem recipe material cost % config. Single items (a Large Gem) stay at one.</summary>
		public static void ScaleCost(Recipe r, int skip)
		{
			int pct = Common.Configs.LevelingConfig.Instance.GemRecipeCostPercent;
			for (int i = skip; i < r.requiredItem.Count; i++)
				if (r.requiredItem[i].stack > 1)
					r.requiredItem[i].stack = System.Math.Max(1, (int)System.Math.Round(r.requiredItem[i].stack * pct / 100f));
		}

		public static void AddUpgradeCost(Recipe r, int tier)
		{
			eocOrEvil ??= new Condition(
				Language.GetText("Mods.RPGLeveling.Conditions.EocOrEvil"),
				() => NPC.downedBoss1 || NPC.downedBoss2);

			switch (tier)
			{
				case 2: // from the start
					r.AddIngredient(ItemID.FallenStar, 3);
					r.AddIngredient(ItemID.Gel, 10);
					break;
				case 3: // from the start
					r.AddRecipeGroup(GoldBars, 5);
					r.AddIngredient(ItemID.FallenStar, 5);
					break;
				case 4: // Eye of Cthulhu or evil boss
					r.AddRecipeGroup(EvilBars, 8);
					r.AddCondition(eocOrEvil);
					break;
				case 5: // Skeletron
					r.AddIngredient(ItemID.Bone, 20);
					r.AddIngredient(ItemID.HellstoneBar, 5);
					r.AddCondition(Condition.DownedSkeletron);
					break;
				case 6: // Wall of Flesh
					r.AddIngredient(ItemID.SoulofLight, 6);
					r.AddIngredient(ItemID.SoulofNight, 6);
					r.AddCondition(Condition.Hardmode);
					break;
				case 7: // all mechanical bosses
					r.AddIngredient(ItemID.HallowedBar, 6);
					r.AddIngredient(ItemID.SoulofMight, 3);
					r.AddIngredient(ItemID.SoulofSight, 3);
					r.AddIngredient(ItemID.SoulofFright, 3);
					r.AddCondition(Condition.DownedMechBossAll);
					break;
				case 8: // Plantera
					r.AddIngredient(ItemID.Ectoplasm, 8);
					r.AddIngredient(ItemID.ChlorophyteBar, 4);
					r.AddCondition(Condition.DownedPlantera);
					break;
				case 9: // Golem
					r.AddIngredient(ItemID.BeetleHusk, 6);
					r.AddCondition(Condition.DownedGolem);
					break;
				case 10: // Moon Lord
					r.AddIngredient(ItemID.LunarBar, 6);
					r.AddCondition(Condition.DownedMoonLord);
					break;
			}
		}
	}
}
