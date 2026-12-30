using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using RPGLeveling.Common.Proficiency;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace RPGLeveling.Common.UI
{
	/// <summary>Draws the mod's UI textures (Assets/UI): dark wood, gold trim and gem corners, as in the menu mockup.</summary>
	public static class UIArt
	{
		public static readonly Color Gold = new(255, 236, 170);
		public static readonly Color Muted = new(200, 190, 170);

		// Looked up once per texture name: menus draw dozens of these every frame.
		private static readonly System.Collections.Generic.Dictionary<string, Asset<Texture2D>> assetCache = new();

		public static Asset<Texture2D> Asset(string name)
		{
			if (!assetCache.TryGetValue(name, out Asset<Texture2D> asset))
				assetCache[name] = asset = ModContent.Request<Texture2D>("RPGLeveling/Assets/UI/" + name, AssetRequestMode.ImmediateLoad);
			return asset;
		}

		/// <summary>Called when the mod unloads, so a reload doesn't keep the old textures.</summary>
		public static void ClearCache() => assetCache.Clear();

		public static Texture2D Tex(string name) => Asset(name).Value;

		/// <summary>9-slice draw: corners keep their size, edges and centre stretch.</summary>
		public static void Draw9(SpriteBatch sb, Texture2D t, Rectangle r, int c, Color color, bool drawCenter = true)
		{
			int[] sx = { 0, c, t.Width - c, t.Width }, sy = { 0, c, t.Height - c, t.Height };
			int[] dx = { r.X, r.X + c, r.Right - c, r.Right }, dy = { r.Y, r.Y + c, r.Bottom - c, r.Bottom };
			for (int i = 0; i < 3; i++)
				for (int j = 0; j < 3; j++)
				{
					if (!drawCenter && i == 1 && j == 1)
						continue;
					var dest = new Rectangle(dx[i], dy[j], dx[i + 1] - dx[i], dy[j + 1] - dy[j]);
					if (dest.Width > 0 && dest.Height > 0)
						sb.Draw(t, dest, new Rectangle(sx[i], sy[j], sx[i + 1] - sx[i], sy[j + 1] - sy[j]), color);
				}
		}

		// ---------- Depth (Damar, 28 Dec: the menu looked "just a little flat") ----------

		private static readonly Color RimLight = new(255, 222, 150);

		/// <summary>A soft shadow under something raised, spreading that many pixels past its edges.</summary>
		public static void Shadow(SpriteBatch sb, Rectangle r, int spread, float opacity, int drop = 2)
		{
			var o = new Rectangle(r.X - spread, r.Y - spread + drop, r.Width + spread * 2, r.Height + spread * 2);
			if (o.Width >= 32 && o.Height >= 32)
				Draw9(sb, Tex("Shadow"), o, 16, Color.White * opacity);
			else
				sb.Draw(Tex("Shadow"), o, Color.White * opacity);
		}

		/// <summary>Darkens the inside of a sunken area toward its rim.</summary>
		public static void InnerShadow(SpriteBatch sb, Rectangle r, float opacity)
		{
			if (r.Width >= 32 && r.Height >= 32)
				Draw9(sb, Tex("InnerShadow"), r, 16, Color.White * opacity, false);
		}

		/// <summary>Light from above on a raised surface: a sheen over the top half, a darker lower half, a lit top edge and a dark bottom one.</summary>
		public static void Bevel(SpriteBatch sb, Rectangle r, float strength)
		{
			if (r.Width < 4 || r.Height < 6)
				return;
			Texture2D px = TextureAssets.MagicPixel.Value;
			int half = r.Height / 2;
			sb.Draw(Tex("ShineDown"), new Rectangle(r.X, r.Y, r.Width, half), RimLight * (0.10f * strength));
			sb.Draw(Tex("ShadeDown"), new Rectangle(r.X, r.Y + half, r.Width, r.Height - half), Color.White * (0.38f * strength));
			sb.Draw(px, new Rectangle(r.X, r.Y, r.Width, 1), RimLight * (0.28f * strength));
			sb.Draw(px, new Rectangle(r.X, r.Bottom - 1, r.Width, 1), Color.Black * (0.45f * strength));
		}

		/// <summary>Any of the menu's framed boxes with its shading. The one way they're all drawn, so rows match across tabs.</summary>
		public static void Box(SpriteBatch sb, Rectangle r, string texture, string hoverTexture, bool hot, int corner = 8)
		{
			var inside = new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6);
			bool raised = texture is "Card" or "Button";
			if (raised)
				Shadow(sb, r, 5, 0.6f);
			Draw9(sb, Tex(hot ? hoverTexture : texture), r, corner, Color.White);
			if (raised || texture == "Tab")
				Bevel(sb, inside, hot ? 1.2f : 0.9f);
			else if (texture == "Inset")
				InnerShadow(sb, inside, 0.8f);
		}

		/// <summary>A card row drawn by hand: gold rim under the mouse, darker when it's finished or not earned.</summary>
		public static void CardRow(SpriteBatch sb, Rectangle r, bool hover, bool dim)
		{
			Box(sb, r, "Card", "CardHover", hover);
			if (dim)
				sb.Draw(TextureAssets.MagicPixel.Value, new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6), new Color(8, 6, 10) * 0.4f);
		}

		/// <summary>A thin groove for a progress bar or tick box, with its filled part standing out a little.</summary>
		public static void Groove(SpriteBatch sb, Rectangle r, int filled, Color fill)
		{
			Texture2D px = TextureAssets.MagicPixel.Value;
			sb.Draw(px, new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), new Color(6, 4, 2));
			sb.Draw(px, new Rectangle(r.X - 1, r.Bottom + 1, r.Width + 2, 1), RimLight * 0.16f);
			sb.Draw(px, r, new Color(18, 12, 7));
			if (filled <= 0)
				return;
			sb.Draw(px, new Rectangle(r.X, r.Y, filled, r.Height), fill);
			sb.Draw(px, new Rectangle(r.X, r.Y, filled, 1), Color.White * 0.35f);
			sb.Draw(px, new Rectangle(r.X, r.Bottom - 1, filled, 1), Color.Black * 0.35f);
		}

		/// <summary>Repeats a texture over a rectangle (no stretching, so pixels stay crisp).</summary>
		public static void Tile(SpriteBatch sb, Texture2D t, Rectangle r, Color color)
		{
			for (int y = r.Y; y < r.Bottom; y += t.Height)
				for (int x = r.X; x < r.Right; x += t.Width)
				{
					int w = Math.Min(t.Width, r.Right - x), h = Math.Min(t.Height, r.Bottom - y);
					sb.Draw(t, new Rectangle(x, y, w, h), new Rectangle(0, 0, w, h), color);
				}
		}

		private static readonly RasterizerState ClipRaster = new() { CullMode = CullMode.None, ScissorTestEnable = true };

		/// <summary>Runs draw with the sprite batch clipped to clip (screen space), then restores the batch.</summary>
		public static void DrawClipped(SpriteBatch sb, Rectangle clip, Action draw)
		{
			GraphicsDevice gd = sb.GraphicsDevice;
			Rectangle oldScissor = gd.ScissorRectangle;
			RasterizerState oldRaster = gd.RasterizerState;
			sb.End();
			gd.ScissorRectangle = Rectangle.Intersect(clip, oldScissor);
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.AnisotropicClamp, DepthStencilState.None, ClipRaster, null, Main.UIScaleMatrix);
			draw();
			sb.End();
			gd.ScissorRectangle = oldScissor;
			gd.RasterizerState = oldRaster;
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.AnisotropicClamp, DepthStencilState.None, ClipRaster, null, Main.UIScaleMatrix);
		}

		public static void Line(SpriteBatch sb, Vector2 a, Vector2 b, Color color, float thickness)
		{
			Vector2 d = b - a;
			sb.Draw(TextureAssets.MagicPixel.Value, a, new Rectangle(0, 0, 1, 1), color, (float)Math.Atan2(d.Y, d.X),
				new Vector2(0f, 0.5f), new Vector2(d.Length(), thickness), SpriteEffects.None, 0f);
		}
	}

	/// <summary>The main window: tiled wood inside a gold frame with gem corners.</summary>
	public class OrnatePanel : UIElement
	{
		protected override void DrawSelf(SpriteBatch sb)
		{
			Rectangle r = GetDimensions().ToRectangle();
			UIArt.Shadow(sb, r, 14, 0.75f, 5);
			var wood = new Rectangle(r.X + 8, r.Y + 8, r.Width - 16, r.Height - 16);
			sb.Draw(UIArt.Tex("Wood"), wood, Color.White);
			UIArt.InnerShadow(sb, wood, 0.7f);
			UIArt.Draw9(sb, UIArt.Tex("Frame"), r, 16, Color.White, false);
		}
	}

	/// <summary>A 9-sliced box (card, inset, button, tab). Swaps to its hover texture on hover or when Highlight says so.</summary>
	public class OrnateBox : UIElement
	{
		public string Texture, HoverTexture;
		public int Corner = 8;
		public Func<bool> Highlight;

		public OrnateBox(string texture, string hoverTexture = null)
		{
			Texture = texture;
			HoverTexture = hoverTexture;
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			bool hot = HoverTexture != null && (IsMouseHovering || (Highlight?.Invoke() ?? false));
			UIArt.Box(sb, GetDimensions().ToRectangle(), Texture, HoverTexture, hot, Corner);
		}
	}

	/// <summary>A wooden button with a gold label. Used for buttons and (with Tab textures) for tabs.</summary>
	public class OrnateButton : OrnateBox
	{
		private readonly UIText label;

		public OrnateButton(string text, float width, float height = 30f, float scale = 0.8f, string texture = "Button", string hover = "ButtonHover")
			: base(texture, hover)
		{
			Width.Set(width, 0f);
			Height.Set(height, 0f);
			label = new UIText(text, scale) { HAlign = 0.5f, VAlign = 0.5f, TextColor = UIArt.Gold };
			Append(label);
		}

		public void SetText(string text) => label.SetText(text);

		public Color TextColor
		{
			get => label.TextColor;
			set => label.TextColor = value;
		}

		/// <summary>Puts a round item icon on the left and left-aligns the label after it.</summary>
		public OrnateButton WithIcon(int itemType)
		{
			var image = new ItemIcon(itemType, 30f) { VAlign = 0.5f, IgnoresMouseInteraction = true };
			image.Left.Set(3f, 0f);
			Append(image);
			label.HAlign = 0f;
			label.Left.Set(40f, 0f);
			return this;
		}

		public override void MouseOver(UIMouseEvent evt)
		{
			base.MouseOver(evt);
			SoundEngine.PlaySound(SoundID.MenuTick);
		}

		/// <summary>A toggle that is on: drawn with a warm glow and a bright gold border, text bright; off: text dimmed.</summary>
		public Func<bool> Selected;

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			bool? on = Selected?.Invoke();
			if (on.HasValue)
				label.TextColor = on.Value ? UIArt.Gold : new Color(120, 104, 82);
			base.DrawSelf(spriteBatch);
			// Damar (19 Dec): a selected toggle keeps the normal button look; unselected ones are a little darker.
			if (on == false)
			{
				var r = GetDimensions().ToRectangle();
				spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4), new Color(6, 4, 8) * 0.45f);
			}
		}
	}

	/// <summary>
	/// One line of text that fits its box. If it is too long it waits, pans left until the end of the line is
	/// visible, waits again, then jumps back to the start, so the whole line can be read.
	/// </summary>
	public class MarqueeText : UIElement
	{
		private string text;
		private readonly float scale;
		public Color TextColor = Color.White;
		private const float Speed = 40f;     // pixels per second
		private const float Pause = 1.5f;    // seconds at each end

		public MarqueeText(string text, float scale)
		{
			this.text = text;
			this.scale = scale;
			OverflowHidden = true;
			Height.Set(FontAssets.MouseText.Value.MeasureString("Ay").Y * scale, 0f);
		}

		public void SetText(string value) => text = value;

		protected override void DrawSelf(SpriteBatch sb)
		{
			CalculatedStyle box = GetInnerDimensions();
			float scale = this.scale;
			float width = FontAssets.MouseText.Value.MeasureString(text).X * scale;
			// Damar (19 Dec): text that is only a little too long shrinks (down to 80%) to fit instead of being cut.
			if (width > box.Width - 4f && width * 0.8f <= box.Width - 4f)
			{
				scale *= (box.Width - 4f) / width;
				width = box.Width - 4f;
			}
			float overflow = width - box.Width + 4f;
			float offset = 0f;
			if (overflow > 0f)
			{
				float travel = overflow / Speed;
				float cycle = Pause + travel + Pause;
				float t = (float)(Main.timeForVisualEffects / 60.0 % cycle);
				offset = t < Pause ? 0f : t < Pause + travel ? (t - Pause) * Speed : overflow;
			}
			if (overflow <= 0f)
			{
				Utils.DrawBorderString(sb, text, new Vector2(box.X, box.Y), TextColor, scale);
				return;
			}
			// Clip to this element so panning text never spills outside its card.
			UIArt.DrawClipped(sb, GetClippingRectangle(sb), () =>
				Utils.DrawBorderString(sb, text, new Vector2(box.X - offset, box.Y), TextColor, scale));
		}
	}

	/// <summary>A vanilla item sprite in a round gold-rimmed bubble.</summary>
	public class ItemIcon : UIElement
	{
		private int itemType;
		private readonly float size;

		/// <summary>Optional accent: tints the ring and adds a soft glow behind the sprite.</summary>
		public Color? Tint;

		public void SetItem(int type) => itemType = type;

		public ItemIcon(int itemType, float size = 40f)
		{
			this.itemType = itemType;
			this.size = size;
			Width.Set(size, 0f);
			Height.Set(size, 0f);
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			Rectangle r = GetDimensions().ToRectangle();
			if (Tint is Color tint)
			{
				// Tinted ring, plus a faint round glow (the bubble again, inset) so the accent reads at a glance.
				var glow = new Rectangle(r.X + 5, r.Y + 5, r.Width - 10, r.Height - 10);
				sb.Draw(UIArt.Tex("IconBubble"), r, Color.Lerp(Color.White, tint, 0.75f));
				sb.Draw(UIArt.Tex("IconBubble"), glow, tint * 0.35f);
			}
			else
				sb.Draw(UIArt.Tex("IconBubble"), r, Color.White);
			if (itemType <= 0)
				return;
			Main.instance.LoadItem(itemType);
			Texture2D tex = TextureAssets.Item[itemType].Value;
			Rectangle frame = Main.itemAnimations[itemType] != null ? Main.itemAnimations[itemType].GetFrame(tex) : tex.Frame();
			// Fill about three quarters of the bubble; small sprites are scaled up in half steps so pixels stay even.
			float scale = size * 0.74f / Math.Max(frame.Width, frame.Height);
			scale = scale >= 1f ? Math.Min(MathF.Floor(scale * 2f) / 2f, 2.5f) : scale;
			Vector2 centre = new(r.X + r.Width / 2f, r.Y + r.Height / 2f);
			sb.Draw(tex, centre, frame, Color.White, 0f, new Vector2(frame.Width / 2f, frame.Height / 2f), scale, SpriteEffects.None, 0f);
		}
	}

	/// <summary>Which vanilla item stands for each stat, Resonance stat and weapon type.</summary>
	public static class Icons
	{
		public static int Stat(Players.StatType s) => s switch
		{
			Players.StatType.Vitality => ItemID.LifeCrystal,
			Players.StatType.Strength => ItemID.TitanGlove,
			Players.StatType.Finesse => ItemID.WoodYoyo,
			Players.StatType.Dexterity => ItemID.GoldBow,
			Players.StatType.Throwing => ItemID.Shuriken,
			Players.StatType.Intelligence => ItemID.SorcererEmblem,
			Players.StatType.Wisdom => ItemID.ManaFlower,
			Players.StatType.Spirit => ItemID.SummonerEmblem,
			Players.StatType.Command => ItemID.BlandWhip,
			Players.StatType.Endurance => ItemID.CobaltShield,
			Players.StatType.Agility => ItemID.HermesBoots,
			Players.StatType.Devotion => ItemID.HeartLantern,
			_ => ItemID.FallenStar,
		};

		public static int Resonance(Players.ResonanceType r) => r switch
		{
			Players.ResonanceType.CritDamage => ItemID.EyeoftheGolem,
			Players.ResonanceType.BossSlayer => ItemID.DestroyerEmblem,
			Players.ResonanceType.Lifesteal => ItemID.VampireKnives,
			Players.ResonanceType.ArmorPenetration => ItemID.SharkToothNecklace,
			Players.ResonanceType.Dodge => ItemID.BlackBelt,
			Players.ResonanceType.ManaEfficiency => ItemID.MagicCuffs,
			Players.ResonanceType.AmmoSaving => ItemID.AmmoBox,
			Players.ResonanceType.Luck => ItemID.LuckyCoin,
			Players.ResonanceType.Aptitude => ItemID.FallenStar,
			_ => ItemID.CelestialSigil,
		};

		/// <summary>An item sprite for each skill-web effect, so every node in a web looks different.</summary>
		public static int Node(NodeEffect e) => e switch
		{
			NodeEffect.FlatDamage => ItemID.SharpeningStation,
			NodeEffect.ArmorPen => ItemID.SharkToothNecklace,
			NodeEffect.Crit => ItemID.EyeoftheGolem,
			NodeEffect.UseSpeed => ItemID.FeralClaws,
			NodeEffect.Velocity => ItemID.MoltenQuiver,
			NodeEffect.AmmoSave => ItemID.AmmoBox,
			NodeEffect.ConsumeSave => ItemID.BoneGlove,
			NodeEffect.HeldDR => ItemID.WormScarf,
			NodeEffect.HeldDefense => ItemID.CobaltShield,
			NodeEffect.ManaCostHeld => ItemID.ManaFlower,
			NodeEffect.ManaRegen => ItemID.ManaRegenerationBand,
			NodeEffect.MaxMana => ItemID.ManaCrystal,
			NodeEffect.WhipRange => ItemID.BlandWhip,
			NodeEffect.SummonKnockback => ItemID.ApprenticeScarf,
			NodeEffect.SummonDamage => ItemID.PapyrusScarab,
			NodeEffect.MinionSlots => ItemID.PygmyNecklace,
			NodeEffect.SentrySlots => ItemID.HuntressBuckler,
			NodeEffect.HitDamagePct => ItemID.AvengerEmblem,
			NodeEffect.DefensePerSentry => ItemID.SquireShield,
			NodeEffect.DRPerSentry => ItemID.MonkBelt,
			NodeEffect.Knockback => ItemID.TitanGlove,
			NodeEffect.CritDamage => ItemID.DestroyerEmblem,
			NodeEffect.MoveSpeedHeld => ItemID.Aglet,
			NodeEffect.LifeRegenHeld => ItemID.BandofRegeneration,
			NodeEffect.Defense => ItemID.IronskinPotion,
			NodeEffect.LowHpDamage => ItemID.BerserkerGlove,
			NodeEffect.HighHpDamage => ItemID.CelestialStone,
			NodeEffect.DodgeCrit => ItemID.BlackBelt,
			NodeEffect.DodgeDamage => ItemID.MasterNinjaGear,
			NodeEffect.MaxLifeHeld => ItemID.LifeCrystal,
			NodeEffect.ItemScale => ItemID.BreakerBlade,
			NodeEffect.DamageReduction => ItemID.FrozenTurtleShell,
			NodeEffect.LifeRegen => ItemID.Campfire,
			NodeEffect.MaxLife => ItemID.LifeFruit,
			NodeEffect.MoveSpeed => ItemID.HermesBoots,
			NodeEffect.LifeOnKill => ItemID.Heart,
			NodeEffect.ExecuteDamage => ItemID.DeathSickle,
			NodeEffect.MinionsOutDR => ItemID.HerculesBeetle,
			NodeEffect.WhipRally => ItemID.RainbowWhip,
			NodeEffect.CloseRangeDamage => ItemID.Shotgun,
			NodeEffect.Suppress => ItemID.Minishark,
			NodeEffect.FireRateStack => ItemID.Megashark,
			NodeEffect.LongRangeDamage => ItemID.SniperRifle,
			NodeEffect.NoNearbyDR => ItemID.Binoculars,
			NodeEffect.FocusStack => ItemID.RifleScope,
			NodeEffect.OpenerDamage => ItemID.ShadowFlameKnife,
			NodeEffect.HurtDamage => ItemID.PanicNecklace,
			NodeEffect.MovingDamage => ItemID.Tabi,
			NodeEffect.ManaFractionDamage => ItemID.CelestialEmblem,
			NodeEffect.HighManaDR => ItemID.ManaCloak,
			NodeEffect.CastStack => ItemID.SpellTome,
			NodeEffect.UnusedSlotDamage => ItemID.NecromanticScroll,
			NodeEffect.PerMinionDR => ItemID.TurtleShell,
			NodeEffect.PerMinionDamage => ItemID.XenoStaff,
			NodeEffect.NearYouDamage => ItemID.StaffoftheFrostHydra,
			NodeEffect.DecoyDR => ItemID.DD2BallistraTowerT1Popper,
			NodeEffect.PlaceRush => ItemID.DD2LightningAuraT1Popper,
			NodeEffect.MiningSpeed => ItemID.ShroomiteDiggingClaw,
			NodeEffect.UndergroundMoveSpeed => ItemID.Minecart,
			NodeEffect.MiningXPPct => ItemID.GoldOre,
			NodeEffect.UndergroundDefense => ItemID.StoneBlock,
			NodeEffect.BreathMax => ItemID.BreathingReed,
			NodeEffect.DoubleOre => ItemID.PlatinumOre,
			NodeEffect.StoneGem => ItemID.Diamond,
			NodeEffect.SpelunkerSight => ItemID.SpelunkerPotion,
			NodeEffect.FishingPower => ItemID.FishingPotion,
			NodeEffect.BaitSave => ItemID.MasterBait,
			NodeEffect.FishingXPPct => ItemID.AnglerHat,
			NodeEffect.RarityUp => ItemID.GoldenCarp,
			NodeEffect.LifeRegenRod => ItemID.CookedFish,
			NodeEffect.DoubleCatch => ItemID.Tuna,
			NodeEffect.CrateChance => ItemID.WoodenCrate,
			NodeEffect.SonarSight => ItemID.SonarPotion,
			NodeEffect.BossDamage => ItemID.SuspiciousLookingEye,
			NodeEffect.FinisherDamage => ItemID.DeathSickle,
			NodeEffect.KillRushDamage => ItemID.RagePotion,
			NodeEffect.CrowdDamage => ItemID.WarTable,
			NodeEffect.ArmoredDamage => ItemID.Pwnhammer,
			NodeEffect.LifeOnCrit => ItemID.VampireKnives,
			NodeEffect.NightDamage => ItemID.MoonCharm,
			NodeEffect.DayDamage => ItemID.SunStone,
			NodeEffect.KillRushSpeed => ItemID.SwiftnessPotion,
			NodeEffect.HitStreakSpeed => ItemID.PowerGlove,
			NodeEffect.HeldDodge => ItemID.Tabi,
			NodeEffect.JumpHeld => ItemID.FrogLeg,
			NodeEffect.AccelHeld => ItemID.SailfishBoots,
			NodeEffect.LowHpDR => ItemID.PaladinsShield,
			NodeEffect.ThornsHeld => ItemID.ThornsPotion,
			NodeEffect.HurtDefense => ItemID.CrossNecklace,
			NodeEffect.BastionDR => ItemID.AnkhShield,
			NodeEffect.KillFrenzy => ItemID.BloodButcherer,
			NodeEffect.FlowStack => ItemID.Katana,
			NodeEffect.Unbreakable => ItemID.CobaltShield,
			NodeEffect.WhipHeal => ItemID.ScytheWhip,
			NodeEffect.WhipHaste => ItemID.CoolWhip,
			NodeEffect.WhipWard => ItemID.BoneWhip,
			NodeEffect.SustainedFire => ItemID.ChainGun,
			NodeEffect.ShootMoveSpeed => ItemID.Uzi,
			NodeEffect.KillDR => ItemID.TacticalShotgun,
			NodeEffect.AirborneDamage => ItemID.HarpyWings,
			NodeEffect.StillCrit => ItemID.MagicQuiver,
			NodeEffect.LowAggroHeld => ItemID.InvisibilityPotion,
			NodeEffect.AirborneCrit => ItemID.Shuriken,
			NodeEffect.MovingSpeed => ItemID.HermesBoots,
			NodeEffect.KillDodge => ItemID.BlackBelt,
			NodeEffect.CritChain => ItemID.ManaCrystal,
			NodeEffect.StillManaRegen => ItemID.ManaRegenerationPotion,
			NodeEffect.ManaOnKill => ItemID.Star,
			NodeEffect.PerMinionMove => ItemID.FlinxStaff,
			NodeEffect.HurtMinionDamage => ItemID.VampireFrogStaff,
			NodeEffect.PerMinionRegen => ItemID.AbigailsFlower,
			NodeEffect.FarSentryDamage => ItemID.DD2BallistraTowerT3Popper,
			NodeEffect.SentryMoveSpeed => ItemID.DD2FlameburstTowerT1Popper,
			NodeEffect.NearSentryDR => ItemID.DD2SquireDemonSword,
			NodeEffect.TileReach => ItemID.Toolbelt,
			NodeEffect.NightVisionUnder => ItemID.NightOwlPotion,
			NodeEffect.DangerSense => ItemID.TrapsightPotion,
			NodeEffect.UndergroundDR => ItemID.ObsidianSkinPotion,
			NodeEffect.FishingLineSafe => ItemID.HighTestFishingLine,
			NodeEffect.LavaFishing => ItemID.LavaFishingHook,
			NodeEffect.RodDefense => ItemID.DivingHelmet,
			NodeEffect.RodMoveSpeed => ItemID.FlipperPotion,
			NodeEffect.FishFinder => ItemID.FishFinder,
			NodeEffect.StatPoint => ItemID.LifeCrystal,
			_ when NPCs.ModSupport.EffectIcon(e) is int added and > 0 => added,
			_ => ItemID.FallenStar,
		};

		public static int Weapon(WeaponType t) => t switch
		{
			WeaponType.Melee => ItemID.IronBroadsword,
			WeaponType.Whips => ItemID.ThornWhip,
			WeaponType.Guns => ItemID.Uzi,
			WeaponType.Bows => ItemID.DemonBow,
			WeaponType.Throwing => ItemID.ThrowingKnife,
			WeaponType.Magic => ItemID.AmethystStaff,
			WeaponType.Minions => ItemID.SlimeStaff,
			WeaponType.Added => NPCs.ModSupport.AddedWebIcon,
			WeaponType.Mining => ItemID.GoldPickaxe,
			WeaponType.Fishing => ItemID.ReinforcedFishingPole,
			_ => ItemID.CopperShortsword,
		};
	}

	/// <summary>The round green "+" button; grey when no point can be added.</summary>
	public class PlusButton : UIElement
	{
		private readonly Func<bool> enabled;

		public PlusButton(Func<bool> enabled)
		{
			this.enabled = enabled;
			Width.Set(28f, 0f);
			Height.Set(28f, 0f);
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			// Damar (19 Dec): a square button with rounded corners in the wood-and-gold theme instead of the green circle.
			bool on = enabled();
			bool hover = on && IsMouseHovering;
			var r = GetDimensions().ToRectangle();
			var px = TextureAssets.MagicPixel.Value;
			Color edge = !on ? new Color(96, 84, 68) : hover ? new Color(255, 230, 160) : new Color(226, 184, 90);
			Color top = !on ? new Color(40, 32, 26) : hover ? new Color(92, 62, 34) : new Color(70, 46, 26);
			Color bottom = !on ? new Color(30, 24, 20) : hover ? new Color(70, 46, 26) : new Color(48, 31, 18);
			Color mark = !on ? new Color(110, 98, 80) : hover ? new Color(255, 244, 205) : new Color(240, 204, 120);
			const int R = 3; // corner radius in pixels
			// Border: a rounded rectangle made of a cross of two rectangles plus the corner steps.
			sb.Draw(px, new Rectangle(r.X + R, r.Y, r.Width - 2 * R, r.Height), edge);
			sb.Draw(px, new Rectangle(r.X, r.Y + R, r.Width, r.Height - 2 * R), edge);
			sb.Draw(px, new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), edge);
			// Fill, darker toward the bottom.
			var inner = new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4);
			sb.Draw(px, new Rectangle(inner.X + 1, inner.Y, inner.Width - 2, inner.Height), bottom);
			sb.Draw(px, new Rectangle(inner.X, inner.Y + 1, inner.Width, inner.Height - 2), bottom);
			sb.Draw(px, new Rectangle(inner.X + 1, inner.Y, inner.Width - 2, inner.Height / 2), top);
			sb.Draw(px, new Rectangle(inner.X, inner.Y + 1, inner.Width, inner.Height / 2 - 1), top);
			// The plus.
			int len = r.Width / 2, thick = 3;
			var c = r.Center;
			sb.Draw(px, new Rectangle(c.X - len / 2, c.Y - thick / 2, len, thick), mark);
			sb.Draw(px, new Rectangle(c.X - thick / 2, c.Y - len / 2, thick, len), mark);
		}
	}

	/// <summary>Gold medallion with the player's level in the middle.</summary>
	public class LevelMedallion : UIElement
	{
		private readonly UIText text;

		public LevelMedallion()
		{
			Width.Set(60f, 0f);
			Height.Set(60f, 0f);
			text = new UIText("1", 0.45f, true) { HAlign = 0.5f, TextColor = new Color(255, 233, 168) };
			text.Top.Set(10f, 0f);
			Append(text);
			Append(new UIText("LEVEL", 0.5f) { HAlign = 0.5f, Top = { Pixels = 38f }, TextColor = new Color(203, 191, 156) });
		}

		public void SetLevel(int level) => text.SetText(level.ToString());

		protected override void DrawSelf(SpriteBatch sb) => sb.Draw(UIArt.Tex("Medallion"), GetDimensions().Position(), Color.White);
	}

	/// <summary>Framed bar with a gold fill and a centred label.</summary>
	public class OrnateBar : UIElement
	{
		private readonly Func<float> fill;
		private readonly UIText label;

		public OrnateBar(Func<float> fill)
		{
			this.fill = fill;
			Height.Set(20f, 0f);
			label = new UIText("", 0.7f) { HAlign = 0.5f, VAlign = 0.5f };
			label.Top.Set(2f, 0f);
			Append(label);
		}

		public void SetText(string s) => label.SetText(s);

		protected override void DrawSelf(SpriteBatch sb)
		{
			Rectangle r = GetDimensions().ToRectangle();
			UIArt.Draw9(sb, UIArt.Tex("BarFrame"), r, 6, Color.White);
			float f = MathHelper.Clamp(fill(), 0f, 1f);
			int w = (int)((r.Width - 8) * f);
			if (w > 0)
				sb.Draw(UIArt.Tex("BarFill"), new Rectangle(r.X + 4, r.Y + 4, w, r.Height - 8), Color.White);
		}
	}

	/// <summary>The starry backdrop behind a proficiency web.</summary>
	public class StarField : UIElement
	{
		protected override void DrawSelf(SpriteBatch sb)
		{
			Rectangle r = GetDimensions().ToRectangle();
			sb.Draw(UIArt.Tex("Stars"), new Rectangle(r.X + 4, r.Y + 4, r.Width - 8, r.Height - 8), Color.White);
			UIArt.Draw9(sb, UIArt.Tex("Inset"), r, 8, Color.White, false);
		}
	}

	/// <summary>
	/// One skill node: circle, purple hexagon (keystone) or gold diamond (capstone) with its icon and rank pips, or a small
	/// sub node dot on a link (1 rank, no icon).
	/// </summary>
	public class SkillNode : UIElement
	{
		public const float Size = 56f;
		private readonly Func<WeaponType> tree;
		private readonly int node;

		public SkillNode(Func<WeaponType> tree, int node)
		{
			this.tree = tree;
			this.node = node;
			Width.Set(Size, 0f);
			Height.Set(Size, 0f);
		}

		/// <summary>
		/// Size of a node in the default view. Main nodes shrink with the web's radius so the 112-node weapon webs fit
		/// when zoomed out (zoom in to see them full size); sub nodes are about a third of that.
		/// </summary>
		public static float DrawSize(WeaponType t, int node, Vector2 field)
		{
			float r = TreeLines.Radius(field);
			bool big = ProficiencyData.NodeCount(t) > 40;
			float main = MathHelper.Clamp(r * (big ? 0.105f : 0.15f), 16f, Size);
			if (!ProficiencyData.IsSub(t, node) || ProficiencyData.IsJunction(t, node))
				return main;
			return Math.Max(10f, main * (ProficiencyData.Trees[(int)t][node].Effect == NodeEffect.StatPoint ? 0.5f : 0.4f));
		}

		// Nodes panned outside the web box can't be hovered or clicked.
		public override bool ContainsPoint(Vector2 point) => node < ProficiencyData.NodeCount(tree()) && base.ContainsPoint(point)
			&& (Parent == null || Parent.ContainsPoint(point)) && Shown(tree()) > 0.5f;

		/// <summary>How visible this node is, 0 to 1. Zoomed out, a big web hides its sub nodes except those that can be
		/// taken right now; a taken one shows as the gold link running through it.</summary>
		private float Shown(WeaponType t)
		{
			float detail = WebView.Detail(t);
			if (detail >= 1f || !ProficiencyData.IsSub(t, node) || ProficiencyData.IsJunction(t, node))
				return 1f;
			var pp = LevelingMenu.Viewed.GetModPlayer<ProficiencyPlayer>();
			int[] ranks = pp.Ranks[(int)t];
			return node < ranks.Length && ranks[node] == 0 && pp.IsUnlocked(t, node) && pp.LevelMet(t, node) ? 1f : detail;
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			var pp = LevelingMenu.Viewed.GetModPlayer<ProficiencyPlayer>();
			WeaponType t = tree();
			if (node >= ProficiencyData.NodeCount(t) || node >= pp.Ranks[(int)t].Length)
				return; // not part of this (smaller) web
			int rank = pp.Ranks[(int)t][node];
			bool junction = ProficiencyData.IsJunction(t, node), sub = ProficiencyData.IsSub(t, node) && !junction;
			string shape = ProficiencyData.IsCapstone(t, node) ? "Capstone" : ProficiencyData.IsKeystone(t, node) ? "Keystone" : "Node";
			string state = rank > 0 ? "Learned" : pp.IsUnlocked(t, node) ? "Open" : "Locked";
			Texture2D tex = UIArt.Tex(shape + state);

			Rectangle box = GetDimensions().ToRectangle();
			Vector2 centre = box.Center.ToVector2();
			float hover = IsMouseHovering && pp.CanRankUp(t, node) ? 1.12f : 1f;
			// Nodes in a tier your level hasn't reached are drawn darker (Damar, 19 Dec).
			bool levelLocked = !pp.LevelMet(t, node);
			Color dim = levelLocked ? new Color(78, 74, 84) : Color.White;
			float scale = box.Width / (float)Math.Max(tex.Width, 1) * hover;
			float detail = WebView.Detail(t);
			// Nodes you own glow gold; the ones you can take next have a blue glow that slowly breathes.
			if (rank > 0 && !sub)
				PanelArt.Glow(sb, centre, box.Width * 2.1f, box.Width * 2.1f, new Color(255, 170, 60), 0.75f);
			else if (state == "Open" && Shown(t) > 0f)
			{
				float breath = 0.5f + 0.5f * (float)Math.Sin(Main.timeForVisualEffects / 60.0 * 2.2);
				float reach = Math.Max(box.Width * 2.1f, 22f * WebView.NodeScale);
				PanelArt.Glow(sb, centre, reach, reach, new Color(110, 165, 255), MathHelper.Lerp(0.4f, 0.9f, breath));
			}
			if (sub)
			{
				float shown = Shown(t);
				if (shown <= 0f)
					return;
				dim *= shown;
				// Stat sub nodes get a green rim so the two "+1 stat" dots stand out.
				if (ProficiencyData.Trees[(int)t][node].Effect == NodeEffect.StatPoint)
					sb.Draw(tex, centre, null, new Color(120, 230, 140) * ((levelLocked ? 0.4f : 0.9f) * shown), 0f, tex.Size() / 2f, scale * 1.3f, SpriteEffects.None, 0f);
				sb.Draw(tex, centre, null, dim, 0f, tex.Size() / 2f, scale, SpriteEffects.None, 0f);
				return;
			}
			// Zoomed out, locked ordinary nodes are small plain dots; keystones and capstones stay as landmarks.
			bool landmark = shape != "Node";
			float iconShown = state == "Locked" && !landmark ? detail : 1f;
			if (state == "Locked" && !landmark && !IsMouseHovering)
				scale *= MathHelper.Lerp(0.65f, 1f, detail);
			if (levelLocked)
				dim = Color.Lerp(new Color(150, 145, 160), dim, detail);
			sb.Draw(tex, centre, null, dim, 0f, tex.Size() / 2f, scale, SpriteEffects.None, 0f);

			// The node's own item icon on top (dimmed until it can be learned).
			int icon = Icons.Node(ProficiencyData.Trees[(int)t][node].Effect);
			Main.instance.LoadItem(icon);
			Texture2D itemTex = TextureAssets.Item[icon].Value;
			Rectangle frame = Main.itemAnimations[icon] != null ? Main.itemAnimations[icon].GetFrame(itemTex) : itemTex.Frame();
			float fit = tex.Width * 0.6f * scale / Math.Max(frame.Width, frame.Height);
			fit = fit >= 1f ? Math.Min(MathF.Floor(fit * 2f) / 2f, 2f) : fit;
			Color tintIcon = levelLocked ? new Color(48, 45, 54) : state == "Locked" ? new Color(110, 110, 125) * 0.85f : Color.White;
			sb.Draw(itemTex, centre, frame, tintIcon * iconShown, 0f, frame.Size() / 2f, fit, SpriteEffects.None, 0f);

			int max = ProficiencyPlayer.MaxRanks;
			float pipsShown = rank > 0 ? 1f : detail;
			if (max <= 0 || pipsShown <= 0f || junction) // a junction has a single rank, so no pips
				return;
			Texture2D on = UIArt.Tex("PipOn"), off = UIArt.Tex("PipOff");
			// Zoomed out they shrink with the web, so they keep clear of the nodes below just as in the default view.
			float zoomOut = Math.Min(1f, WebView.Zoom);
			float pipScale = MathHelper.Clamp(box.Width / zoomOut / Size, 0.35f, 1f) * 1.4f * zoomOut;
			float step = Math.Min(10f * pipScale, (box.Width + 4f * zoomOut) / max);
			float x0 = centre.X - step * (max - 1) / 2f - on.Width * pipScale / 2f;
			for (int k = 0; k < max; k++)
				sb.Draw(k < rank ? on : off, new Vector2(x0 + k * step, centre.Y + box.Height / 2f), null, dim * pipsShown, 0f, Vector2.Zero, pipScale, SpriteEffects.None, 0f);
		}
	}

	/// <summary>The game's scrollbar, drawn with the menu's own dark-and-gold textures.</summary>
	public class OrnateScrollbar : Terraria.GameContent.UI.Elements.UIScrollbar
	{
		private static readonly System.Reflection.FieldInfo Track = typeof(Terraria.GameContent.UI.Elements.UIScrollbar)
			.GetField("_texture", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
		private static readonly System.Reflection.FieldInfo Handle = typeof(Terraria.GameContent.UI.Elements.UIScrollbar)
			.GetField("_innerTexture", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

		public OrnateScrollbar()
		{
			if (Main.dedServ)
				return;
			Track?.SetValue(this, UIArt.Asset("ScrollTrack"));
			Handle?.SetValue(this, UIArt.Asset("ScrollHandle"));
		}
	}

	/// <summary>A thin gold progress line (points against the cap).</summary>
	public class MiniBar : UIElement
	{
		private readonly Func<float> fill;
		public Color FillColor = new(226, 184, 90);

		public MiniBar(Func<float> fill)
		{
			this.fill = fill;
			Height.Set(5f, 0f);
			IgnoresMouseInteraction = true;
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			Rectangle r = GetDimensions().ToRectangle();
			UIArt.Groove(sb, r, (int)(r.Width * MathHelper.Clamp(fill(), 0f, 1f)), FillColor);
		}
	}

	/// <summary>A small checkbox with a short label (Damar, 19 Dec: "Hide locked").</summary>
	public class SmallCheckBox : UIElement
	{
		private readonly string text;
		private readonly Func<bool> value;

		public SmallCheckBox(string text, Func<bool> value)
		{
			this.text = text;
			this.value = value;
			Width.Set(14f + 6f + FontAssets.MouseText.Value.MeasureString(text).X * 0.65f, 0f);
			Height.Set(18f, 0f);
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			var r = GetDimensions().ToRectangle();
			var px = TextureAssets.MagicPixel.Value;
			var box = new Rectangle(r.X, r.Y + 2, 14, 14);
			Color edge = IsMouseHovering ? new Color(255, 236, 190) : UIArt.Gold;
			sb.Draw(px, box, edge);
			sb.Draw(px, new Rectangle(box.X + 1, box.Y + 1, 12, 12), new Color(20, 14, 9));
			if (value())
				sb.Draw(px, new Rectangle(box.X + 3, box.Y + 3, 8, 8), UIArt.Gold);
			Utils.DrawBorderString(sb, text, new Vector2(box.Right + 6, r.Y + 2), value() ? UIArt.Gold : new Color(200, 185, 160), 0.65f);
		}
	}
}
