using System;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGLeveling.Common.Configs;
using RPGLeveling.Common.Players;
using RPGLeveling.Common.Proficiency;
using RPGLeveling.Content.Imbues;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace RPGLeveling.Common.UI
{
	/// <summary>The leveling menu (dark wood and gold style): Stats, Proficiency and (after the first Resonance point) Resonance tabs.</summary>
	public class LevelingMenu : UIState
	{
		public bool Hovering => panel != null && panel.ContainsPoint(Main.MouseScreen);
		public bool HoveringAt(Microsoft.Xna.Framework.Vector2 p) => panel != null && panel.ContainsPoint(p);

		private const float PanelWidth = 740f; // Damar: a bit smaller (was 780 x 660)
		private const float PanelHeight = 620f;

		private OrnatePanel panel;
		private UIText title;
		private MarqueeText subtitle;
		private LevelMedallion medallion;
		private OrnateBar xpBar;
		private UIElement statsTab, resonanceTab, proficiencyTab, abilitiesTab, characterTab, bannersTab, journalTab, currentTab;
		private OrnateButton resonanceButton;
		private WeaponType selectedTree;
		private readonly List<Action> updaters = new();
		private UIText hint;
		private OrnateButton pointsBox;

		/// <summary>The player the panel shows: a party member's snapshot while one is open, otherwise you.</summary>
		public static Player Viewed => OverviewSnapshot.Current?.Ghost ?? Main.LocalPlayer;
		/// <summary>Showing someone else's snapshot: nothing can be spent, equipped or reset.</summary>
		public static bool ReadOnly => OverviewSnapshot.Current != null;

		/// <summary>Damar (18 Dec): a teammate's snapshot shows nothing that suggests it can be changed.
		/// Moves the element far off screen while a snapshot is open, and back when it closes.</summary>
		private void EditOnly(UIElement e)
		{
			float left = e.Left.Pixels;
			bool hidden = false;
			updaters.Add(() =>
			{
				if (ReadOnly == hidden)
					return;
				hidden = ReadOnly;
				e.Left.Pixels = hidden ? left - 10000f : left;
				e.Recalculate();
			});
		}
		private static LevelPlayer LP => Viewed.GetModPlayer<LevelPlayer>();

		public override void OnInitialize()
		{
			panel = new OrnatePanel();
			panel.Width.Set(PanelWidth, 0f);
			panel.Height.Set(PanelHeight, 0f);
			panel.HAlign = 0.5f;
			panel.Top.Set(180f, 0f);
			panel.SetPadding(20f);
			Append(panel);

			// Red ribbon with the window name, sitting on the top edge of the frame.
			var ribbon = new OrnateBox("Ribbon") { Corner = 12, HAlign = 0.5f };
			ribbon.Width.Set(270f, 0f);
			ribbon.Height.Set(28f, 0f);
			ribbon.Top.Set(-34f, 0f);
			// Damar (18 Dec): the ribbon shows whose panel this is (yours, or the party member you're viewing).
			var ribbonText = new UIText("", 0.95f) { HAlign = 0.5f, VAlign = 0.5f, TextColor = new Color(255, 236, 190), Top = { Pixels = 2f } };
			ribbon.Append(ribbonText);
			panel.Append(ribbon);
			string shownName = null;
			updaters.Add(() =>
			{
				string name = Viewed.name;
				if (name == shownName)
					return;
				shownName = name;
				string text = string.IsNullOrWhiteSpace(name) ? "Character" : name;
				if (text.Length > 18)
					text = text.Substring(0, 17) + "…";
				ribbonText.SetText(text.Length <= 10 ? string.Join(" ", text.ToUpperInvariant().ToCharArray()) : text.ToUpperInvariant());
				// Long names widen the ribbon instead of running past its ends.
				float textWidth = Terraria.GameContent.FontAssets.MouseText.Value.MeasureString(ribbonText.Text).X * 0.95f;
				ribbon.Width.Set(Math.Max(270f, textWidth + 56f), 0f);
				ribbon.Recalculate();
			});

			// Viewing a party member: a note and a way back, shown on every tab.
			var viewing = new UIText("", 0.65f) { TextColor = new Color(140, 220, 255), HAlign = 0.5f };
			viewing.Top.Set(-56f, 0f);
			panel.Append(viewing);
			var backToMine = new OrnateButton("Back to mine", 110f, 24f, 0.6f);
			backToMine.Top.Set(-34f, 0f);
			backToMine.OnLeftClick += (_, _) => { OverviewSnapshot.Current = null; SoundEngine.PlaySound(SoundID.MenuTick); };
			updaters.Add(() =>
			{
				var snap = OverviewSnapshot.Current;
				viewing.SetText(snap == null ? "" : $"Snapshot of {snap.Name} from {snap.At:HH:mm}, read-only");
				if (snap != null && backToMine.Parent == null)
				{
					backToMine.Left.Set(-110f - 44f, 1f);
					panel.Append(backToMine);
				}
				else if (snap == null && backToMine.Parent != null)
					backToMine.Remove();
			});

			medallion = new LevelMedallion();
			panel.Append(medallion);

			// Header like the mockup: XP on the left above the bar, the level cap and next milestone on the right,
			// and a box with the unspent stat points.
			title = new UIText("", 0.8f) { TextColor = new Color(235, 225, 200) };
			title.Left.Set(76f, 0f);
			title.Top.Set(10f, 0f);
			panel.Append(title);

			// Damar (19 Dec): the cap/milestone line overlapped the XP text. It now starts after the XP text and pans if too long.
			subtitle = new MarqueeText("", 0.75f) { TextColor = UIArt.Muted };
			subtitle.Top.Set(10f, 0f);
			subtitle.Height.Set(20f, 0f);
			panel.Append(subtitle);

			xpBar = new OrnateBar(() =>
			{
				LevelPlayer lp = LP;
				return lp.AtMaxLevel ? lp.ResonanceXP / (float)Math.Max(1, lp.ResonanceXPNeeded) : lp.XP / (float)Math.Max(1, lp.XPNeeded);
			});
			xpBar.Left.Set(76f, 0f);
			xpBar.Top.Set(32f, 0f);
			xpBar.Width.Set(-284f, 1f);
			xpBar.Height.Set(16f, 0f);
			panel.Append(xpBar);

			pointsBox = new OrnateButton("", 160f, 32f, 0.8f);
			pointsBox.Left.Set(-200f, 1f);
			pointsBox.Top.Set(16f, 0f);
			pointsBox.IgnoresMouseInteraction = true;
			panel.Append(pointsBox);

			updaters.Add(() =>
			{
				LevelPlayer lp = LP;
				medallion.SetLevel(!ReadOnly && lp.Player.GetModPlayer<Secrets.SecretPlayer>().LevelGone ? 404 : lp.Level);
				title.SetText(lp.AtMaxLevel
					? $"Ascension {lp.ResonanceXP:N0} / {lp.ResonanceXPNeeded:N0} XP"
					: $"{lp.XP:N0} / {lp.XPNeeded:N0} XP");
				int tier = Progression.CurrentTier;
				float subLeft = 76f + Terraria.GameContent.FontAssets.MouseText.Value.MeasureString(title.Text).X * 0.8f + 18f;
				if (Math.Abs(subtitle.Left.Pixels - subLeft) > 0.5f)
				{
					subtitle.Left.Set(subLeft, 0f);
					subtitle.Width.Set(-subLeft - 216f, 1f);
					subtitle.Recalculate();
				}
				subtitle.SetText(lp.AtMaxLevel ? "Max level"
					: tier >= Progression.MaxTier && NPCs.ModSupport.NextCapBoss == null ? $"Level cap {lp.CurrentLevelCap}"
					: $"Cap {lp.CurrentLevelCap}  ·  next: {(tier >= Progression.MaxTier ? NPCs.ModSupport.NextCapBoss : Progression.TierNames[tier + 1])}");
				xpBar.SetText("");
				pointsBox.SetText(ReadOnly ? "" : lp.ResonanceEarned > 0
					? $"Points [c/8CFF6A:{lp.UnspentPoints}]  ·  Asc. [c/8CFF6A:{lp.UnspentResonance}]"
					: $"Stat points [c/8CFF6A:{lp.UnspentPoints}]");

				// The Resonance tab stays hidden until level 80 has earned its first point.
				bool showResonance = lp.ResonanceEarned > 0;
				if (showResonance && resonanceButton.Parent == null)
					panel.Append(resonanceButton);
				else if (!showResonance && resonanceButton.Parent != null)
				{
					resonanceButton.Remove();
					if (currentTab == resonanceTab)
						ShowTab(statsTab);
				}
			});

			var close = new OrnateButton("X", 32f, 32f, 0.9f);
			close.Left.Set(-32f, 1f);
			close.Top.Set(0f, 0f);
			close.OnLeftClick += (_, _) => Systems.LevelingUISystemAccess.Close();
			panel.Append(close);

			// Seven tabs share the panel's inner width (panel minus 20 px padding each side), 4 px apart. Order agreed with
			// Damar (26 Dec): what you spend or equip, then the summary, Ascension, and the things you track.
			const int TabCount = 7;
			const float TabGap = 4f;
			float tabStep = (PanelWidth - 40f + TabGap) / TabCount, tabX = 0f;
			bool afterAscension = false;
			foreach ((string name, Func<UIElement> tab) in new (string, Func<UIElement>)[]
			{
				("Stats", () => statsTab), ("Proficiency", () => proficiencyTab), ("Abilities", () => abilitiesTab), ("Overview", () => characterTab), ("Ascension", () => resonanceTab), ("Banners", () => bannersTab), ("Journal", () => journalTab),
			})
			{
				Func<UIElement> getTab = tab;
				var btn = new OrnateButton(name, tabStep - TabGap, 30f, 0.72f, "Tab", "TabOn") { Highlight = () => currentTab == getTab() };
				float left = tabX;
				btn.Left.Set(left, 0f);
				btn.Top.Set(74f, 0f);
				if (afterAscension)
					updaters.Add(() =>
					{
						// While Ascension is hidden, the tabs after it close the gap.
						float x = resonanceButton.Parent == null ? left - tabStep : left;
						if (btn.Left.Pixels == x)
							return;
						btn.Left.Set(x, 0f);
						btn.Recalculate();
					});
				btn.OnLeftClick += (_, _) => ShowTab(getTab());
				updaters.Add(() => btn.TextColor = currentTab == getTab() ? UIArt.Gold : UIArt.Muted);
				tabX += tabStep;
				if (name == "Ascension")
				{
					resonanceButton = btn; // only shown once the first Resonance point is earned
					afterAscension = true;
				}
				else
					panel.Append(btn);
			}

			hint = new UIText("", 0.75f);
			hint.Top.Set(-22f, 1f);
			hint.HAlign = 0.5f;
			hint.TextColor = UIArt.Muted;
			panel.Append(hint);

			statsTab = WithOwnUpdaters(BuildStatsTab);
			resonanceTab = WithOwnUpdaters(BuildResonanceTab);
			proficiencyTab = WithOwnUpdaters(BuildProficiencyTab);
			abilitiesTab = WithOwnUpdaters(BuildAbilitiesTab);
			characterTab = WithOwnUpdaters(BuildCharacterTab);
			bannersTab = WithOwnUpdaters(BuildBannersTab);
			journalTab = WithOwnUpdaters(BuildJournalTab);
			ShowTab(statsTab);
		}

		/// <summary>Updaters that belong to one tab. Only the open tab's run each frame, so the hidden tabs
		/// (dozens of ability cards and Overview totals) don't rebuild their text while nobody can see it.</summary>
		private readonly Dictionary<UIElement, List<Action>> tabUpdaters = new();

		private UIElement WithOwnUpdaters(Func<UIElement> build)
		{
			int start = updaters.Count;
			UIElement tab = build();
			tabUpdaters[tab] = updaters.GetRange(start, updaters.Count - start);
			updaters.RemoveRange(start, updaters.Count - start);
			return tab;
		}

		private void ShowTab(UIElement tab)
		{
			if (currentTab == tab)
				return;
			currentTab?.Remove();
			currentTab = tab;
			panel.Append(tab);
			SoundEngine.PlaySound(SoundID.MenuTick);
		}

		/// <summary>The dark well under the tabs that holds a tab's content.</summary>
		private static UIElement MakeTabArea()
		{
			var well = new OrnateBox("Inset");
			well.Top.Set(104f, 0f);
			well.Width.Set(0f, 1f);
			well.Height.Set(-134f, 1f);
			well.SetPadding(10f);
			return well;
		}

		/// <summary>One stat card: icon, name, value, description and a "+" button. Shift-click adds 5.</summary>
		private UIElement MakeRow(int icon, string name, string description, Func<string> value, Func<bool> canAdd, Action<int> add, Color nameColor, Color? accent = null)
		{
			var row = new OrnateBox("Card", "CardHover");
			row.Width.Set(-6f, 0.5f);
			row.Height.Set(62f, 0f);

			var image = new ItemIcon(icon, 44f) { IgnoresMouseInteraction = true, VAlign = 0.5f, Tint = accent };
			image.Left.Set(4f, 0f);
			row.Append(image);

			var nameText = new UIText(name, 0.9f) { TextColor = nameColor };
			nameText.Left.Set(54f, 0f);
			nameText.Top.Set(7f, 0f);
			row.Append(nameText);

			// One line that pans when it is too long to fit, so every bonus can be read.
			var desc = new MarqueeText(description, 0.7f) { TextColor = new Color(200, 220, 200) };
			desc.Left.Set(54f, 0f);
			desc.Top.Set(32f, 0f);
			desc.Width.Set(-104f, 1f);
			row.Append(desc);

			var valueText = new UIText("", 0.85f) { HAlign = 1f };
			valueText.Left.Set(-46f, 0f);
			valueText.Top.Set(7f, 0f);
			row.Append(valueText);

			// Thin bar under the description showing points against the current cap, like the mockup.
			var mini = new MiniBar(() =>
			{
				string[] parts = value().Split('/');
				return parts.Length == 2 && float.TryParse(parts[0].Trim(), out float a) && float.TryParse(parts[1].Trim(), out float b) && b > 0 ? a / b : 0f;
			});
			if (accent is Color barColor)
				mini.FillColor = barColor;
			mini.Left.Set(54f, 0f);
			mini.Top.Set(-12f, 1f);
			mini.Width.Set(-104f, 1f);
			row.Append(mini);

			var plus = new PlusButton(() => !ReadOnly && canAdd()) { VAlign = 0.5f };
			plus.Left.Set(-36f, 1f);
			plus.OnLeftClick += (_, _) =>
			{
				if (ReadOnly || !canAdd())
					return;
				add(Main.keyState.PressingShift() ? 5 : 1);
				SoundEngine.PlaySound(SoundID.Item37);
			};
			row.Append(plus);
			EditOnly(plus);

			updaters.Add(() => valueText.SetText(value()));
			return row;
		}

		/// <summary>Two columns of cards.</summary>
		private static void PlaceInGrid(UIElement row, int index)
		{
			int column = index % 2;
			int line = index / 2;
			row.Left.Set(column == 0 ? 0f : 6f, column * 0.5f);
			row.Top.Set(24f + line * 64f, 0f);
		}

		private UIElement BuildStatsTab()
		{
			UIElement area = MakeTabArea();
			var info = new UIText("", 0.75f) { TextColor = UIArt.Muted };
			area.Append(info);
			updaters.Add(() => info.SetText($"Max points per stat: {LP.CurrentStatCap} (rises as you beat bosses). Shift-click + to add 5."));

			int index = 0;
			foreach (StatType stat in Enum.GetValues<StatType>())
			{
				StatType s = stat;
				UIElement row = MakeRow(Icons.Stat(s), StatInfo.Name(s), StatInfo.Description(s),
					() => { int web = Viewed.GetModPlayer<ProficiencyPlayer>().StatBonus(s); return web > 0 && !LP.Synced ? $"{LP.Stats[(int)s]} +{web} / {LP.CurrentStatCap}" : $"{LP.Stat(s)} / {LP.CurrentStatCap}"; },
					() => LP.CanAddPoint(s),
					n => LP.AddPoints(s, n),
					UIArt.Gold);
				PlaceInGrid(row, index++);
				area.Append(row);
			}

			var respec = new OrnateButton("Reset all points", 320f, 30f) { HAlign = 0.5f };
			respec.Top.Set(24f + 6 * 64f + 4f, 0f);
			respec.OnLeftClick += (_, _) =>
			{
				if (ReadOnly)
					return;
				if (!LevelingConfig.Instance.AllowRespec)
				{
					Main.NewText("Respec is turned off in this world's config.", Color.OrangeRed);
					return;
				}
				if (LP.Stats.Sum() + LP.Resonance.Sum() == 0)
					return;
				if (!ConfirmClick("stats"))
					return;
				long cost = LP.RespecCost;
				if (!Main.LocalPlayer.BuyItem(cost))
				{
					Main.NewText($"Resetting costs {LevelPlayer.CoinsColored(cost)}. You don't have enough money.", Color.OrangeRed);
					return;
				}
				LP.Respec();
				SoundEngine.PlaySound(SoundID.Coins);
				Main.NewText($"Points reset for {LevelPlayer.CoinsColored(cost)}.", new Color(255, 220, 120));
			};
			updaters.Add(() => respec.SetText(confirmKey == "stats"
				? $"Click again to pay {LevelPlayer.CoinsColored(LP.RespecCost)}"
				: $"Reset all points ({LevelPlayer.CoinsColored(LP.RespecCost)})"));
			area.Append(respec);
			EditOnly(respec);
			return area;
		}

		private static Abilities.AbilityPlayer AP => Viewed.GetModPlayer<Abilities.AbilityPlayer>();

		/// <summary>Abilities: 5 slots across the top (they open one at a time), then every ability with its cost, effect and unlock progress.</summary>
		private static Abilities.AbilityTag abilityFilter;
		private static bool abilityUnlockedOnly;

		private UIElement BuildAbilitiesTab()
		{
			UIElement area = MakeTabArea();
			var info = new MarqueeText("", 0.75f) { TextColor = UIArt.Muted };
			info.Width.Set(-196f, 1f);
			area.Append(info);
			// Loadout buttons (Damar, 18 Dec): four saved sets of abilities; the lit one is what's equipped now.
			var loadoutLabel = new UIText("Loadout", 0.7f) { TextColor = UIArt.Gold };
			loadoutLabel.Left.Set(-190f, 1f);
			loadoutLabel.Top.Set(1f, 0f);
			area.Append(loadoutLabel);
			EditOnly(loadoutLabel);
			for (int l = 0; l < Abilities.AbilityPlayer.LoadoutCount; l++)
			{
				int index = l;
				var lb = new OrnateButton((index + 1).ToString(), 28f, 20f, 0.65f);
				lb.Left.Set(-128f + index * 32f, 1f);
				lb.Top.Set(-2f, 0f);
				lb.Highlight = () => AP.ActiveLoadout == index;
				// An empty loadout's number is greyed out.
				updaters.Add(() =>
				{
					bool open = AP.LoadoutOpen(index);
					lb.SetText(open ? (index + 1).ToString() : $"{index + 1}");
					lb.TextColor = !open ? new Color(110, 95, 75) : AP.ActiveLoadout != index && AP.Loadouts[index].Count == 0 ? UIArt.Muted : new Color(255, 236, 190);
					if (lb.IsMouseHovering)
						hoverText = (!open ? $"Loadout {index + 1}: opens at level {Abilities.AbilityPlayer.LoadoutLevel(index)}"
							: AP.Loadouts[index].Count == 0 ? $"Loadout {index + 1}: empty. Switch to it, then equip abilities to fill it."
							: $"Loadout {index + 1}: " + string.Join(", ", AP.Loadouts[index].Select(a => Abilities.AbilityData.Get(a).Name)));
				});
				lb.OnLeftClick += (_, _) =>
				{
					if (!ReadOnly)
						AP.SwitchLoadout(index);
				};
				area.Append(lb);
				EditOnly(lb);
			}
			updaters.Add(() =>
			{
				var ap = AP;
				string combat = ap.InCombat && !ReadOnly ? "  ·  Boss fight: abilities are locked" : "";
				info.SetText($"AP {ap.UsedAP} / {ap.MaxAPText} (max {LevelingConfig.Instance.AbilityMaxAPFromLevels} by level {LevelingConfig.Instance.AbilityFullAPLevel}{(ap.AptitudeAP > 0 ? $", +{ap.AptitudeAP:0.#} Aptitude" : "")})  ·  Slots {ap.Equipped.Count} / {ap.Slots}  ·  Unlocked {ap.Unlocked.Count} / {Abilities.AbilityData.All.Count(ap.Visible)}{combat}");
			});

			// The nine slots (Damar, 20 Dec): two rows, five on top and four below.
			for (int s = 0; s < Abilities.AbilityPlayer.MaxSlots; s++)
			{
				int slot = s, col = s % 5, row = s / 5;
				var box = new OrnateBox("Card", "CardHover");
				box.Width.Set(-4.8f, 0.2f);
				box.Height.Set(52f, 0f);
				box.Left.Set(col * 6f - col * 4.8f, col * 0.2f);
				box.Top.Set(22f + row * 56f, 0f);
				var icon = new ItemIcon(ItemID.None, 34f) { IgnoresMouseInteraction = true, VAlign = 0.5f };
				icon.Left.Set(5f, 0f);
				box.Append(icon);
				var label = new MarqueeText("", 0.7f) { IgnoresMouseInteraction = true };
				label.Left.Set(42f, 0f);
				label.Top.Set(8f, 0f);
				label.Width.Set(-48f, 1f);
				box.Append(label);
				var sub = new MarqueeText("", 0.6f) { IgnoresMouseInteraction = true, TextColor = UIArt.Muted };
				sub.Left.Set(42f, 0f);
				sub.Top.Set(28f, 0f);
				sub.Width.Set(-48f, 1f);
				box.Append(sub);
				box.OnLeftClick += (_, _) =>
				{
					if (ReadOnly)
						return;
					var ap = AP;
					if (slot < ap.Equipped.Count)
					{
						if (!ap.Unequip(ap.Equipped[slot]))
							Main.NewText("Can't change abilities during a boss fight.", Color.OrangeRed);
						else
							SoundEngine.PlaySound(SoundID.Grab);
					}
				};
				updaters.Add(() =>
				{
					var ap = AP;
					if (slot < ap.Equipped.Count)
					{
						var def = Abilities.AbilityData.Get(ap.Equipped[slot]);
						icon.SetItem(def.Icon);
						label.SetText(def.Name);
						label.TextColor = UIArt.Gold;
						// Damar (24 Dec): only the AP stays on the slot; "click to remove" moved into the hover box.
						sub.SetText($"{def.Cost} AP");
						// Damar (24 Dec): hovering an equipped ability shows what it does.
						if (box.IsMouseHovering)
							hoverText = $"{def.Name} ({def.Cost} AP)\n{def.Effect}" + (ReadOnly ? "" : "\nClick to remove");
					}
					else if (slot < ap.Slots)
					{
						icon.SetItem(ItemID.None);
						label.SetText("Empty slot");
						label.TextColor = new Color(200, 220, 200);
						sub.SetText(ReadOnly ? "" : "Equip an ability below");
					}
					else
					{
						icon.SetItem(ItemID.None);
						label.SetText("Locked");
						label.TextColor = UIArt.Muted;
						sub.SetText(Abilities.AbilityPlayer.SlotUnlockText(slot));
					}
				});
				area.Append(box);
			}

			// Filter buttons (Damar, 18 Dec): pick one or more; an ability shows if it has any picked tag. None picked = all.
			var filters = new[] { Abilities.AbilityTag.Offense, Abilities.AbilityTag.Defense, Abilities.AbilityTag.Support, Abilities.AbilityTag.Mobility,
				Abilities.AbilityTag.Utility, Abilities.AbilityTag.Mining, Abilities.AbilityTag.Fishing, Abilities.AbilityTag.Building,
				Abilities.AbilityTag.Class, Abilities.AbilityTag.Events };
			int buttons = filters.Length + 1;
			for (int i = 0; i < buttons; i++)
			{
				var tag = i == 0 ? Abilities.AbilityTag.None : filters[i - 1];
				var fb = new OrnateButton(i == 0 ? "All" : tag.ToString(), 60f, 24f, 0.6f);
				fb.Width.Set(-3f - 96f / buttons, 1f / buttons);
				fb.Left.Set(-i * 96f / buttons, i / (float)buttons);
				fb.Top.Set(136f, 0f);
				fb.Selected = () => tag == Abilities.AbilityTag.None ? abilityFilter == Abilities.AbilityTag.None : (abilityFilter & tag) != 0;
				fb.OnLeftClick += (_, _) =>
				{
					abilityFilter = tag == Abilities.AbilityTag.None ? Abilities.AbilityTag.None : abilityFilter ^ tag;
					SoundEngine.PlaySound(SoundID.MenuTick);
				};
				area.Append(fb);
			}

			// "Unlocked only" toggle (Damar, 18 Dec): hides abilities you haven't unlocked yet.
			var onlyUnlocked = new SmallCheckBox("Hide locked", () => abilityUnlockedOnly);
			onlyUnlocked.Left.Set(-onlyUnlocked.Width.Pixels, 1f);
			onlyUnlocked.Top.Set(139f, 0f);
			onlyUnlocked.OnLeftClick += (_, _) => { abilityUnlockedOnly = !abilityUnlockedOnly; SoundEngine.PlaySound(SoundID.MenuTick); };
			area.Append(onlyUnlocked);

			var list = new UIList();
			list.Top.Set(166f, 0f);
			list.Width.Set(-24f, 1f);
			list.Height.Set(-166f, 1f);
			list.ListPadding = 4f;
			list.ManualSortMethod = _ => { };
			area.Append(list);
			var bar = new OrnateScrollbar();
			bar.Top.Set(170f, 0f);
			bar.Height.Set(-174f, 1f);
			bar.Left.Set(-18f, 1f);
			area.Append(bar);
			list.SetScrollbar(bar);

			// Cards for abilities that can't be earned yet (Hardmode ones before Hardmode) are left out of the list.
			var cards = Abilities.AbilityData.All.OrderBy(d => d.Category).Select(d => (def: d, card: MakeAbilityCard(d))).ToList();
			string shown = null;
			updaters.Add(() =>
			{
				var ap = AP;
				bool Shown(Abilities.AbilityDef d) => ap.Visible(d) && (abilityFilter == Abilities.AbilityTag.None || (d.Tags & abilityFilter) != 0)
					&& (!abilityUnlockedOnly || ap.Unlocked.Contains(d.Id));
				string now = (int)abilityFilter + (abilityUnlockedOnly ? "u:" : ":") + string.Concat(cards.Select(c => Shown(c.def) ? '1' : '0'));
				if (now == shown)
					return;
				shown = now;
				list.Clear();
				foreach (var (def, card) in cards)
					if (Shown(def))
						list.Add(card);
				list.ViewPosition = 0f;
			});
			return area;
		}

		private UIElement MakeAbilityCard(Abilities.AbilityDef def)
		{
			var card = new OrnateBox("Card", "CardHover");
			card.Width.Set(0f, 1f);
			card.Height.Set(70f, 0f);
			// Damar (18 Dec): locked abilities must read as locked at a glance: the card is shaded dark, the icon dimmed
			// under a padlock, the name greyed, and the unlock requirements shown in amber.
			Func<bool> locked = () => !AP.Unlocked.Contains(def.Id);
			card.Append(new LockShade(locked, false));
			var icon = new ItemIcon(def.Icon, 44f) { IgnoresMouseInteraction = true, VAlign = 0.5f };
			icon.Left.Set(5f, 0f);
			card.Append(icon);
			var iconLock = new LockShade(locked, true) { IgnoresMouseInteraction = true, VAlign = 0.5f };
			iconLock.Left.Set(5f, 0f);
			iconLock.Width.Set(44f, 0f);
			iconLock.Height.Set(44f, 0f);
			card.Append(iconLock);

			string unlockedName = $"{def.Name}  [c/9ED0FF:{def.Cost} AP]  [c/A09080:{def.Category}]";
			var name = new UIText(unlockedName, 0.85f);
			name.Left.Set(56f, 0f);
			name.Top.Set(5f, 0f);
			card.Append(name);

			var effect = new MarqueeText(def.Effect, 0.7f) { TextColor = new Color(200, 220, 200) };
			effect.Left.Set(56f, 0f);
			effect.Top.Set(28f, 0f);
			effect.Width.Set(-186f, 1f);
			card.Append(effect);

			var status = new MarqueeText("", 0.65f);
			status.Left.Set(56f, 0f);
			status.Top.Set(48f, 0f);
			status.Width.Set(-186f, 1f);
			card.Append(status);

			var button = new OrnateButton("Equip", 110f, 30f, 0.75f);
			button.Left.Set(-116f, 1f);
			button.Top.Set(20f, 0f);
			button.OnLeftClick += (_, _) =>
			{
				if (ReadOnly)
					return;
				var ap = AP;
				if (ap.Has(def.Id))
				{
					if (ap.Unequip(def.Id)) SoundEngine.PlaySound(SoundID.Grab);
					else Main.NewText("Can't change abilities during a boss fight.", Color.OrangeRed);
					return;
				}
				string why = ap.CantEquip(def.Id);
				if (why != null)
				{
					Main.NewText($"{def.Name}: {why}.", Color.OrangeRed);
					return;
				}
				ap.Equip(def.Id);
				SoundEngine.PlaySound(SoundID.Item37);
			};
			card.Append(button);
			EditOnly(button);

			updaters.Add(() =>
			{
				var ap = AP;
				bool unlocked = ap.Unlocked.Contains(def.Id);
				name.SetText(unlocked ? unlockedName : $"{def.Name}  {def.Cost} AP  {def.Category}");
				name.TextColor = unlocked ? Color.White : new Color(135, 125, 112);
				effect.TextColor = unlocked ? new Color(200, 220, 200) : new Color(125, 125, 120);
				if (unlocked)
				{
					status.SetText(ap.Has(def.Id) ? "Equipped" : "Unlocked");
					status.TextColor = ap.Has(def.Id) ? UIArt.Gold : new Color(140, 230, 140);
				}
				else
				{
					status.SetText("Unlock: " + string.Join("  ·  ", def.Needs.Select(n =>
					{
						long cur = Math.Min(n.Current(ap), n.Target);
						return n.Target > 1 ? $"{n.Text} ({cur:N0} / {n.Target:N0})" : $"{n.Text}{(cur >= n.Target ? " ✓" : "")}";
					})));
					status.TextColor = new Color(235, 170, 90);
				}
				button.SetText(ap.Has(def.Id) ? "Remove" : unlocked ? "Equip" : "Locked");
				button.TextColor = ap.Has(def.Id) ? new Color(255, 190, 150) : unlocked && ap.CantEquip(def.Id) == null ? UIArt.Gold : UIArt.Muted;
			});
			return card;
		}

		/// <summary>Character: the totals that matter, with the gear, held weapon, stats, gems, webs and abilities all counted in.</summary>
		/// <summary>Every Overview line (section/label -> your live value), for taking a snapshot to send to a party member.</summary>
		private static readonly Dictionary<string, Func<string>> OverviewLines = new();

		public static Dictionary<string, string> CaptureOverview()
		{
			var d = new Dictionary<string, string>();
			foreach (var (k, f) in OverviewLines)
			{
				try { d[k] = f(); }
				catch { d[k] = "-"; }
			}
			return d;
		}

		public void ShowOverview() => ShowTab(characterTab);

		/// <summary>The "By damage type" row an item belongs to (tools count by their damage type), or "" for none.</summary>
		public static string DamageTypeOf(Item item)
		{
			if (item == null || item.IsAir)
				return "";
			if (item.useStyle > 0 && NPCs.ModSupport.DamageTypeOf(item.DamageType) is string added)
				return added; // first, as an add-on's tools may deal no damage
			if (item.damage <= 0 || item.ammo != AmmoID.None)
				return "";
			if (LevelPlayer.IsThrown(item))
				return NPCs.ModSupport.ThrowingName;
			DamageClass d = item.DamageType;
			return d.CountsAsClass(DamageClass.Summon) ? "Summon" : d.CountsAsClass(DamageClass.Magic) ? "Magic"
				: d.CountsAsClass(DamageClass.Ranged) ? "Ranged" : d.CountsAsClass(DamageClass.Melee) ? "Melee"
				: d.CountsAsClass(DamageClass.Throwing) ? NPCs.ModSupport.ThrowingName : "";
		}

		private UIElement BuildCharacterTab()
		{
			UIElement area = MakeTabArea();
			Player P() => Main.LocalPlayer;
			string Pct(float v) => $"{v * 100f:0.#}%";
			string Signed(float v) => (v >= 0 ? "+" : "") + Pct(v);
			// Every line is kept by name, so a party member's snapshot can show the same tab.
			void Lines(string section, IEnumerable<(string label, Func<string> value)> lines)
			{
				foreach (var (label, value) in lines)
					OverviewLines[section + "/" + label] = value;
			}
			string Value(string key)
			{
				var snap = Players.OverviewSnapshot.Current;
				if (snap != null)
					return snap.Values.TryGetValue(key, out string sv) ? sv : "-";
				return OverviewLines.TryGetValue(key, out var f) ? f() : "-";
			}

			Lines("Survival", new (string, Func<string>)[]
			{
				("Max life", () => $"{P().statLifeMax2}"),
				("Life regen", () => $"{P().lifeRegen / 2f:0.#}/s"),
				("Defense", () => $"{(int)P().statDefense}"),
				("Defense blocks per hit", () => $"{(int)Math.Ceiling((int)P().statDefense * P().DefenseEffectiveness.Value)}"),
				("Damage reduction", () => Pct(P().endurance) + (P().endurance >= global::RPGLeveling.Common.Players.DamageReductionCap.Cap - 0.0005f ? " (cap)" : $" / {(global::RPGLeveling.Common.Players.DamageReductionCap.Cap * 100f):0}%")),
				("Dodge chance", () => Pct(LP.DodgeChance)),
				("Healing received", () => Signed(LP.HealingMultiplier - 1f)),
				("Lifesteal", () => Pct(LP.LifestealShare)),
				("Movement speed", () => Pct(P().moveSpeed)),
				("Max run speed", () => $"{P().maxRunSpeed * 60f / 8f * 0.6818f:0.#} mph"),
				("Luck", () => $"{P().luck:0.00}"),
				("Breath", () => $"{P().breathMax}"),
			});
			Lines("Held weapon", new (string, Func<string>)[]
			{
				("Item", () => $"{(P().HeldItem.damage > 0 ? P().HeldItem.type : 0)}"),
				("Type", () => DamageTypeOf(P().HeldItem)),
				("Proficiency", () => P().HeldItem.damage > 0 && ProficiencyData.Classify(P().HeldItem) is WeaponType w
					? $"{ProficiencyData.Name(w)} proficiency {P().GetModPlayer<ProficiencyPlayer>().Level[(int)w]}" : ""),
				("Weapon", () => P().HeldItem.damage > 0 ? Truncate(P().HeldItem.Name, 18) : "none"),
				("Damage", () => P().HeldItem.damage > 0 ? $"{P().GetWeaponDamage(P().HeldItem)}" : "-"),
				("Crit chance", () => P().HeldItem.damage > 0 ? $"{P().GetWeaponCrit(P().HeldItem)}%" : "-"),
				("Crit damage", () => Pct(2f + LP.CritDamageBonus)),
				("Attacks per second", () => P().HeldItem.damage > 0 ? $"{60f / Math.Max(1f, P().HeldItem.useAnimation / P().GetTotalAttackSpeed(P().HeldItem.DamageType)):0.0}" : "-"),
				("Knockback", () => P().HeldItem.damage > 0 ? $"{P().GetWeaponKnockback(P().HeldItem):0.0}" : "-"),
				("Armor penetration", () => P().HeldItem.damage > 0 ? $"{P().GetTotalArmorPenetration(P().HeldItem.DamageType):0}" : "-"),
			});
			Lines("Mana and summons", new (string, Func<string>)[]
			{
				("Max mana", () => $"{P().statManaMax2}"),
				("Mana cost", () => Pct(P().manaCost)),
				("Minion slots", () => $"{P().maxMinions}"),
				("Sentry slots", () => $"{P().maxTurrets}"),
			});
			var classes = new List<(string, DamageClass)>
			{
				("Melee", DamageClass.Melee), ("Ranged", DamageClass.Ranged), ("Magic", DamageClass.Magic),
				("Summon", DamageClass.Summon), (NPCs.ModSupport.ThrowingName, DamageClass.Throwing),
			};
			var typeRows = new List<StatCard.Row>
			{
				new("Melee", Icons.Weapon(WeaponType.Melee)), new("Ranged", Icons.Weapon(WeaponType.Bows)), new("Magic", Icons.Weapon(WeaponType.Magic)),
				new("Summon", Icons.Weapon(WeaponType.Minions)), new(NPCs.ModSupport.ThrowingName, Icons.Weapon(WeaponType.Throwing)),
			};
			foreach (var (name, type, _, icon) in NPCs.ModSupport.DamageTypes)
			{
				classes.Add((name, type));
				typeRows.Add(new(name, icon));
			}
			typeRows.Add(new("Boss damage", ItemID.SuspiciousLookingEye, 0f));
			typeRows.Add(new("Whip range", ItemID.BlandWhip, 100f));
			var classLines = new List<(string, Func<string>)>();
			foreach (var (name, dc) in classes)
			{
				DamageClass c = dc;
				classLines.Add((name, () =>
				{
					StatModifier m = P().GetTotalDamage(c);
					float dmg = (m.Additive * m.Multiplicative) - 1f;
					string crit = c == DamageClass.Summon ? "-" : $"{P().GetTotalCritChance(c):0}%";
					return $"{Signed(dmg)}|{crit}|{Signed(P().GetTotalAttackSpeed(c) - 1f)}";
				}));
			}
			classLines.Add(("Boss damage", () => Signed(LP.BossDamageBonus)));
			classLines.Add(("Whip range", () => Pct(P().whipRangeMultiplier)));
			Lines("By damage type", classLines);

			// The header card: head, name, level and title, and the four key numbers.
			var header = new OverviewHeader(Value);
			header.Width.Set(0f, 1f);
			header.Height.Set(48f, 0f);
			area.Append(header);
			var who = new MarqueeText("", 0.88f) { TextColor = UIArt.Gold };
			who.Left.Set(52f, 0f);
			who.Top.Set(6f, 0f);
			who.Width.Set(150f, 0f);
			header.Append(who);
			// Build title (cosmetic): what the character is building into, from every progression system.
			var title = new MarqueeText("", 0.66f) { TextColor = PanelArt.Soft };
			title.Left.Set(52f, 0f);
			title.Top.Set(27f, 0f);
			title.Width.Set(150f, 0f);
			header.Append(title);
			// Damar (26 Dec): earned titles are kept, and this opens the list to pick one.
			UIElement picker = BuildTitlePicker(area);
			var change = new OrnateButton("Change", 64f, 22f, 0.6f) { VAlign = 0.5f };
			change.Left.Set(206f, 0f);
			change.OnLeftClick += (_, _) => { area.Append(picker); area.Recalculate(); SoundEngine.PlaySound(SoundID.MenuTick); };
			header.Append(change);
			updaters.Add(() =>
			{
				var snap = Players.OverviewSnapshot.Current;
				who.SetText(snap?.Name ?? Main.LocalPlayer.name);
				title.SetText(snap == null ? $"Level {LP.Level}  ·  {Players.BuildTitle.For(Main.LocalPlayer)}"
					: $"Level {LP.Level}  ·  {snap.Title}  ·  Snapshot from {snap.At:HH:mm}, read-only");
				float left = snap == null ? 206f : -10000f, width = snap == null ? 150f : 220f;
				if (change.Left.Pixels != left)
				{
					change.Left.Set(left, 0f);
					who.Width.Set(width, 0f);
					title.Width.Set(width, 0f);
					header.Recalculate();
				}
			});

			const float col = 222f, gap = 8f, top = 56f;
			StatCard Card(string section, int icon, float left, float cardTop, float height, params StatCard.Row[] rows)
			{
				var card = new StatCard(section, icon, rows, label => Value(section + "/" + label));
				card.Left.Set(left, 0f);
				card.Top.Set(cardTop, 0f);
				card.Width.Set(left > col + gap ? -left : col, left > col + gap ? 1f : 0f);
				card.Height.Set(height > 0f ? height : -cardTop, height > 0f ? 0f : 1f); // 0: down to the bottom
				area.Append(card);
				return card;
			}

			// The number after an icon is the normal value: above it is green, exactly it is greyed out.
			Card("Survival", ItemID.LifeCrystal, 0f, top, 0f,
				new("Max life", ItemID.LifeCrystal), new("Life regen", ItemID.BandofRegeneration, 0f), new("Defense", ItemID.CobaltShield),
				new("Defense blocks per hit", ItemID.IronskinPotion), new("Damage reduction", ItemID.WormScarf), new("Dodge chance", ItemID.BlackBelt, 0f),
				new("Healing received", ItemID.HealingPotion, 0f), new("Lifesteal", ItemID.VampireKnives, 0f), new("Movement speed", ItemID.HermesBoots, 100f),
				new("Max run speed", ItemID.Aglet), new("Luck", ItemID.LuckyHorseshoe, 0f), new("Breath", ItemID.BreathingReed)).BarRow = "Damage reduction";

			const float heldHeight = 214f;
			var held = Card("Held weapon", ItemID.IronBroadsword, col + gap, top, heldHeight,
				new("Damage", ItemID.AvengerEmblem), new("Crit chance", ItemID.EyeoftheGolem, 4f), new("Crit damage", ItemID.DestroyerEmblem, 200f),
				new("Attacks per second", ItemID.FeralClaws), new("Knockback", ItemID.TitanGlove), new("Armor penetration", ItemID.SharkToothNecklace, 0f));
			held.RowTop = 84f;
			var plate = new HeldWeaponPlate(k => Value("Held weapon/" + k));
			plate.Left.Set(10f, 0f);
			plate.Top.Set(37f, 0f);
			plate.Width.Set(-20f, 1f);
			plate.Height.Set(40f, 0f);
			held.Append(plate);

			Card("Mana and summons", ItemID.ManaCrystal, col + gap, top + heldHeight + gap, 0f,
				new("Max mana", ItemID.ManaCrystal), new("Mana cost", ItemID.ManaFlower, 100f, true), new("Minion slots", ItemID.PygmyNecklace, 1f), new("Sentry slots", ItemID.HuntressBuckler, 1f));

			float typesHeight = 196f + 20f * NPCs.ModSupport.DamageTypes.Count;
			var types = Card("By damage type", ItemID.AvengerEmblem, 2 * (col + gap), top, typesHeight, typeRows.ToArray());
			types.RowTop = 47f;
			types.Heads = new[] { "Dmg", "Crit", "Speed" };
			types.Compete = classes.Count;
			types.HotRow = () => Value("Held weapon/Type");

			// Build shape: the five-sided chart of where your points went.
			var chartBox = new OrnateBox("Card");
			chartBox.Left.Set(2 * (col + gap), 0f);
			chartBox.Top.Set(top + typesHeight + gap, 0f);
			chartBox.Width.Set(-2 * (col + gap), 1f);
			chartBox.Height.Set(-(top + typesHeight + gap), 1f);
			chartBox.Append(new UIText("Build shape", 0.8f) { TextColor = UIArt.Gold, Left = { Pixels = 10f }, Top = { Pixels = 7f } });
			var chart = new StatPentagon();
			chart.Top.Set(18f, 0f);
			chart.Width.Set(0f, 1f);
			chart.Height.Set(-18f, 1f);
			chartBox.Append(chart);
			area.Append(chartBox);
			return area;
		}

		/// <summary>The list of earned titles that opens over the Overview. It only ever shows earned ones: no locked
		/// entries, count or hint that there are more.</summary>
		private UIElement BuildTitlePicker(UIElement area)
		{
			var box = new OrnateBox("Card");
			box.Top.Set(56f, 0f);
			box.Width.Set(0f, 1f);
			box.Height.Set(-56f, 1f);
			box.Append(new UIText("Your titles", 0.85f) { TextColor = UIArt.Gold, Left = { Pixels = 10f }, Top = { Pixels = 8f } });
			var close = new OrnateButton("Close", 70f, 24f, 0.65f);
			close.Left.Set(-78f, 1f);
			close.Top.Set(5f, 0f);
			close.OnLeftClick += (_, _) => { box.Remove(); SoundEngine.PlaySound(SoundID.MenuTick); };
			box.Append(close);

			var list = new UIList();
			list.Left.Set(10f, 0f);
			list.Top.Set(38f, 0f);
			list.Width.Set(-44f, 1f);
			list.Height.Set(-48f, 1f);
			list.ListPadding = 4f;
			list.ManualSortMethod = _ => { };
			box.Append(list);
			var bar = new OrnateScrollbar();
			bar.Top.Set(42f, 0f);
			bar.Height.Set(-56f, 1f);
			bar.Left.Set(-26f, 1f);
			box.Append(bar);
			list.SetScrollbar(bar);

			OrnateButton Entry(string label, string earned)
			{
				bool Worn() => Main.LocalPlayer.GetModPlayer<TitlePlayer>().Chosen == earned;
				var b = new OrnateButton(label, 0f, 28f, 0.7f) { Highlight = Worn };
				b.TextColor = Worn() ? UIArt.Gold : UIArt.Muted;
				b.OnLeftClick += (_, _) =>
				{
					Main.LocalPlayer.GetModPlayer<TitlePlayer>().Choose(earned);
					box.Remove();
					SoundEngine.PlaySound(SoundID.MenuTick);
				};
				return b;
			}

			TitlePlayer shownFor = null;
			int shownCount = -1;
			string shownWorn = null;
			updaters.Add(() =>
			{
				if (box.Parent == null)
					return;
				if (ReadOnly)
				{
					box.Remove();
					return;
				}
				var tp = Main.LocalPlayer.GetModPlayer<TitlePlayer>();
				if (tp == shownFor && tp.Earned.Count == shownCount && tp.Chosen == shownWorn)
					return;
				(shownFor, shownCount, shownWorn) = (tp, tp.Earned.Count, tp.Chosen);
				list.Clear();
				var auto = Entry("Automatic", null);
				auto.Width.Set(0f, 1f);
				list.Add(auto);
				// Newest first, two to a row.
				var titles = tp.Earned.Reverse().ToList();
				for (int i = 0; i < titles.Count; i += 2)
				{
					var row = new UIElement();
					row.Width.Set(0f, 1f);
					row.Height.Set(28f, 0f);
					for (int c = 0; c < 2 && i + c < titles.Count; c++)
					{
						var b = Entry(titles[i + c], titles[i + c]);
						b.Width.Set(-2f, 0.5f);
						b.Left.Set(c * 2f, c * 0.5f);
						row.Append(b);
					}
					list.Add(row);
				}
				box.Recalculate();
			});
			return box;
		}

		/// <summary>Journal tab (Damar, 23 Dec): the Guide's quests, with progress bars, Track and Abandon.</summary>
		private UIElement BuildJournalTab()
		{
			UIElement area = MakeTabArea();
			var info = new UIText("", 0.72f) { TextColor = UIArt.Muted };
			area.Append(info);
			updaters.Add(() =>
			{
				if (ReadOnly)
				{
					info.SetText("Quests are private: you can only read your own Journal.");
					return;
				}
				if (!Quests.QuestPlayer.Enabled)
				{
					info.SetText("Guide quests are turned off in this world's settings.");
					return;
				}
				var qp = Main.LocalPlayer.GetModPlayer<Quests.QuestPlayer>();
				int slots = Quests.QuestPlayer.SlotCount(), next = Quests.QuestPlayer.NPCsForNextSlot(), have = Quests.QuestPlayer.MovedInCount();
				string more = next > 0 ? $" Next slot at {next} town NPCs (you have {have})." : "";
				int waiting = qp.Board.Count(a => a.Offered && Quests.QuestPlayer.Requester(a.Def) != null);
				string offers = waiting > 0 ? $" {waiting} {(waiting == 1 ? "NPC has" : "NPCs have")} a request." : "";
				info.SetText($"Quest slots: {qp.SlotsUsed} of {slots} used.{more}\nPick up and hand in at the NPC who asked, or at the Guide.{offers} New requests at dawn. Completed: {qp.TotalCompleted:N0}.");
			});

			var list = new UIList();
			list.Top.Set(44f, 0f);
			list.Width.Set(-24f, 1f);
			list.Height.Set(-44f, 1f);
			list.ListPadding = 4f;
			list.ManualSortMethod = _ => { };
			area.Append(list);
			var bar = new OrnateScrollbar();
			bar.Top.Set(32f, 0f);
			bar.Height.Set(-36f, 1f);
			bar.Left.Set(-18f, 1f);
			area.Append(bar);
			list.SetScrollbar(bar);

			int shown = -1;
			updaters.Add(() =>
			{
				if (Main.gameMenu)
					return;
				var qp = Main.LocalPlayer.GetModPlayer<Quests.QuestPlayer>();
				int version = ReadOnly ? -2 : qp.Version;
				if (version == shown)
					return;
				shown = version;
				list.Clear();
				if (ReadOnly || !Quests.QuestPlayer.Enabled)
					return;
				var order = qp.Board.Where(a => a.Accepted).OrderBy(a => a.Open ? 0 : 1).ToList();
				foreach (var a in order)
					list.Add(new QuestCard(a));
				if (order.Count == 0)
				{
					var none = new UIText("No quests picked up yet. Ask the town's NPCs, or the Guide, who passes on some of their requests.", 0.75f) { TextColor = UIArt.Muted };
					none.Width.Set(0f, 1f);
					none.Height.Set(30f, 0f);
					list.Add(none);
				}
				// Quest chains this character has begun: how far, and the story so far.
				foreach (var c in Quests.QuestChains.All.Where(c => qp.StepsDone(c) > 0).OrderBy(c => qp.NextStep(c) == null))
					list.Add(new ChainCard(c));
			});
			return area;
		}

		/// <summary>Banners tab: every enemy banner, your kills toward it and whether you've earned it.</summary>
		private UIElement BuildBannersTab()
		{
			UIElement area = MakeTabArea();
			// Two short lines that stay inside the box (Damar, 19 Dec: one long line ran past the edge).
			var info = new UIText("", 0.72f) { TextColor = UIArt.Muted };
			area.Append(info);
			updaters.Add(() => info.SetText($"Banners earned: {Viewed.GetModPlayer<Players.BannerPlayer>().EarnedCount}. Each earned banner gives its banner bonus plus {Players.BannerPlayer.XPBonus * 100:0.#}% XP from that enemy.\nClick an earned banner to turn it on or off."));

			var list = new UIList();
			list.Top.Set(44f, 0f);
			list.Width.Set(-24f, 1f);
			list.Height.Set(-44f, 1f);
			list.ListPadding = 3f;
			list.ManualSortMethod = _ => { };
			area.Append(list);
			var bar = new OrnateScrollbar();
			bar.Top.Set(32f, 0f);
			bar.Height.Set(-36f, 1f);
			bar.Left.Set(-18f, 1f);
			area.Append(bar);
			list.SetScrollbar(bar);

			// Filled the first time the tab is opened in a world (banner tables aren't ready while the mod loads).
			updaters.Add(() =>
			{
				if (list.Count > 0 || Main.gameMenu || Main.SceneMetrics?.NPCBannerBuff == null)
					return;
				var rows = new List<BannerRow>();
				for (int banner = 1; banner < Main.SceneMetrics.NPCBannerBuff.Length; banner++)
				{
					int npc = Item.BannerToNPC(banner);
					int item = Item.BannerToItem(banner);
					if (npc <= 0 || item <= 0)
						continue;
					string name = Lang.GetNPCNameValue(npc);
					if (string.IsNullOrWhiteSpace(name))
						continue;
					rows.Add(new BannerRow(banner, item, name));
				}
				foreach (var row in rows.OrderBy(r => r.Name))
					list.Add(row);
			});
			return area;
		}

		private static string Truncate(string s, int n) => s.Length <= n ? s : s.Substring(0, n - 1) + "…";

		/// <summary>Each Ascension node gets its own colour so they are easy to tell apart.</summary>
		private static Color AscensionColor(ResonanceType r) => r switch
		{
			ResonanceType.CritDamage => new Color(200, 120, 255),      // violet
			ResonanceType.BossSlayer => new Color(255, 96, 80),        // red
			ResonanceType.Lifesteal => new Color(235, 60, 120),        // crimson pink
			ResonanceType.ArmorPenetration => new Color(255, 160, 60), // orange
			ResonanceType.Dodge => new Color(80, 230, 200),            // teal
			ResonanceType.ManaEfficiency => new Color(90, 170, 255),   // blue
			ResonanceType.AmmoSaving => new Color(215, 190, 120),      // brass
			ResonanceType.Luck => new Color(120, 235, 90),             // green
			ResonanceType.Aptitude => new Color(255, 225, 90),         // star yellow
			_ => new Color(160, 200, 255),
		};

		private UIElement BuildResonanceTab()
		{
			UIElement area = MakeTabArea();
			var info = new UIText("", 0.75f) { TextColor = UIArt.Muted };
			area.Append(info);
			updaters.Add(() =>
			{
				LevelPlayer lp = LP;
				info.SetText(lp.AtMaxLevel
					? $"Ascension points earned: {lp.ResonanceEarned}. Next point: {lp.ResonanceXP:N0} / {lp.ResonanceXPNeeded:N0} XP"
					: $"Unlocks at level {Progression.MaxLevel}. After that, XP earns Ascension points.");
			});

			int index = 0;
			foreach (ResonanceType r in Enum.GetValues<ResonanceType>())
			{
				ResonanceType res = r;
				UIElement row = MakeRow(Icons.Resonance(res), StatInfo.Name(res), StatInfo.Description(res),
					() => $"{LP.Res(res)} / {LP.ResonanceCap(res)}",
					() => LP.CanAddResonance(res),
					n => LP.AddResonance(res, n),
					AscensionColor(res), AscensionColor(res));
				PlaceInGrid(row, index++);
				area.Append(row);
			}
			return area;
		}

		private static ProficiencyPlayer PP => Viewed.GetModPlayer<ProficiencyPlayer>();

		private static string NeedsText(WeaponType t, int node)
		{
			if (PP.OtherCapstoneTaken(t, node))
				return "Locked: you chose another capstone (reset the web to swap)";
			WebNode w = ProficiencyData.LayoutOf(t)[node];
			string level = PP.LevelMet(t, node) ? "" : $"Needs level {ProficiencyPlayer.TierLevel(w.Row)} (tier {w.Row + 1}). ";
			if (w.Parents.Length == 0)
				return level.TrimEnd();
			// A sub node's parent is a main node; a main node's parents are the sub nodes on its links, so name the
			// main nodes those links come from.
			// A junction (a sub node where two links cross) has two main nodes behind it: either one opens it.
			if (ProficiencyData.IsSub(t, node))
				return level + "Needs " + string.Join(" or ", Array.ConvertAll(w.Parents,
					p => $"{ProficiencyData.ParentNeed(t, p)} ranks in {ProficiencyData.Trees[(int)t][p].Name}"));
			// Each link names the main nodes that open it (not this node itself, on a link that works both ways).
			string[] links = w.Parents.Select(p => string.Join(" or ", ProficiencyData.LayoutOf(t)[p].Parents.Where(m => m != node)
				.Select(m => ProficiencyData.Trees[(int)t][m].Name))).Distinct().ToArray();
			return level + (w.RequireAll && links.Length > 1
				? "Needs both links: from " + string.Join(", and from ", links)
				: "Needs the link from " + string.Join(" or ", links.SelectMany(l => l.Split(" or ")).Distinct()));
		}

		private UIElement BuildProficiencyTab()
		{
			UIElement area = MakeTabArea();
			const float listWidth = 170f;
			const float webLeft = listWidth + 10f;

			// Weapon type list on the left, each with its icon.
			int rows = 0;
			for (int i = 0; i < ProficiencyData.TypeCount; i++)
			{
				WeaponType t = (WeaponType)i;
				if (!ProficiencyData.InUse(t))
					continue;
				int row = rows++;
				var btn = new WeaponRow(t) { Highlight = () => selectedTree == t };
				btn.Width.Set(listWidth, 0f);
				btn.Height.Set(32f, 0f);
				// Mining and Fishing sit below the weapons, with a small gap.
				btn.Top.Set(row * 35f + (ProficiencyData.IsGathering(t) ? 8f : 0f), 0f);
				btn.OnLeftClick += (_, _) => { selectedTree = t; SoundEngine.PlaySound(SoundID.MenuTick); };
				area.Append(btn);
			}

			var header = new WebHeader(() => selectedTree);
			header.Left.Set(webLeft, 0f);
			header.Width.Set(-webLeft, 1f);
			header.Height.Set(48f, 0f);
			area.Append(header);
			const string noteText = "Click a node to rank it up. Nodes with a blue glow can be taken next.\nSmall dots on the links are 1-point bonuses for one kind of weapon. Take one to reach the next node.\nHexagon keystones need both links. Only one diamond capstone per web.\nDrag to look around, scroll to zoom. Zoom in to see every dot.";
			var help = new OrnateButton("?", 24f, 26f, 0.8f);
			help.Left.Set(-32f, 1f);
			help.VAlign = 0.5f;
			header.Append(help);
			updaters.Add(() =>
			{
				if (help.IsMouseHovering)
					hoverText = ReadOnly ? "A snapshot of this web. Drag to look around and hover a node for details." : noteText;
			});

			// The web: a starry field with the links drawn first and the nodes on top.
			// Drag to pan, + and - buttons to zoom, "Reset view" fits the whole web again (WebView).
			var field = new StarField { OverflowHidden = true };
			field.Left.Set(webLeft, 0f);
			field.Top.Set(54f, 0f);
			field.Width.Set(-webLeft, 1f);
			field.Height.Set(-54f, 1f);
			area.Append(field);
			field.Append(new TreeLines(() => selectedTree));
			var nextTier = new UIText("", 0.62f) { TextColor = new Color(185, 198, 240), VAlign = 1f, IgnoresMouseInteraction = true };
			nextTier.Left.Set(14f, 0f);
			nextTier.Top.Set(-8f, 0f);
			field.Append(nextTier);
			updaters.Add(() => nextTier.SetText(PP.NextTierLevel(selectedTree) is > 0 and int level ? $"Next tier opens at character level {level}" : ""));
			WebView.Field = field;
			WeaponType viewFor = selectedTree;
			updaters.Add(() =>
			{
				if (viewFor != selectedTree)
				{
					viewFor = selectedTree;
					WebView.Reset();
				}
				WebView.Update(field);
			});
			for (int n = 0; n < ProficiencyData.MaxNodes; n++)
			{
				int node = n;
				var box = new SkillNode(() => selectedTree, node);
				// Mining and Fishing use a smaller web, so each node moves (or hides) when the selected web changes.
				WeaponType placedFor = (WeaponType)(-1);
				Vector2 placedSize = Vector2.Zero, placedPan = Vector2.Zero;
				float placedZoom = 0f;
				void Place()
				{
					Vector2 fieldSize = field.GetDimensions().ToRectangle().Size();
					if (placedFor == selectedTree && placedSize == fieldSize && placedZoom == WebView.Zoom && placedPan == WebView.Pan)
						return;
					placedFor = selectedTree;
					placedSize = fieldSize;
					placedZoom = WebView.Zoom;
					placedPan = WebView.Pan;
					if (node >= ProficiencyData.NodeCount(selectedTree))
					{
						box.Left.Set(-10000f, 0f); // not part of this (smaller) web
						box.Recalculate();
						return;
					}
					Vector2 c = WebView.Map(TreeLines.NodeCenter(selectedTree, node, fieldSize), fieldSize);
					float d = SkillNode.DrawSize(selectedTree, node, fieldSize) * WebView.NodeScale;
					box.Width.Set(d, 0f);
					box.Height.Set(d, 0f);
					box.Left.Set(c.X - d / 2f, 0f);
					box.Top.Set(c.Y - d / 2f, 0f);
					box.Recalculate();
				}
				Place();
				updaters.Add(Place);
				box.OnLeftClick += (_, _) =>
				{
					if (ReadOnly || WebView.Dragged || !PP.CanRankUp(selectedTree, node))
						return;
					PP.RankUp(selectedTree, node);
					SoundEngine.PlaySound(SoundID.Item37);
				};
				field.Append(box);
				updaters.Add(() =>
				{
					if (!box.IsMouseHovering)
						return;
					ProficiencyPlayer pp = PP;
					Node def = ProficiencyData.Trees[(int)selectedTree][node];
					int rank = pp.Ranks[(int)selectedTree][node];
					if (node >= ProficiencyData.NodeCount(selectedTree))
						return;
					int max = ProficiencyPlayer.MaxRanksFor(selectedTree, node);
					float power = def.Effect == NodeEffect.StatPoint ? 1f : LevelingConfig.Instance.ProficiencyPower;
					bool unlocked = pp.IsUnlocked(selectedTree, node);
					string kind = ProficiencyData.IsCapstone(selectedTree, node) ? " (capstone)" : ProficiencyData.IsKeystone(selectedTree, node) ? " (keystone)"
						: ProficiencyData.IsJunction(selectedTree, node) ? " (junction)"
						: ProficiencyData.IsSub(selectedTree, node) ? (def.Effect == NodeEffect.StatPoint ? " (stat bonus)" : " (weapon bonus)") : "";
					string now = rank > 0 ? "Now: " + string.Format(def.Text, def.PerRank * rank * power) : "Per rank: " + string.Format(def.Text, def.PerRank * power);
					string next = rank >= max ? "Maxed" : unlocked ? "Next: " + string.Format(def.Text, def.PerRank * (rank + 1) * power) : NeedsText(selectedTree, node);
					hoverText = $"{def.Name}{kind}  {rank}/{max}\n{now}\n{next}";
				});
			}

			// Map controls in the web's top-right corner, stacked like a game map's zoom buttons: + over -, then a
			// small "Reset view" that fits the whole web again.
			OrnateButton MapButton(string text, float w, float top, float left, float textScale, Action act)
			{
				var b = new OrnateButton(text, w, 28f, textScale);
				b.Left.Set(left, 1f);
				b.Top.Set(top, 0f);
				b.OnLeftClick += (_, _) => { act(); SoundEngine.PlaySound(SoundID.MenuTick); };
				field.Append(b);
				WebView.Buttons.Add(b);
				return b;
			}
			WebView.Buttons.Clear();
			Vector2 FieldSize() => field.GetDimensions().ToRectangle().Size();
			MapButton("+", 28f, 10f, -38f, 0.95f, () => WebView.ZoomAt(1.25f, Vector2.Zero, FieldSize()));
			MapButton("-", 28f, 42f, -38f, 0.95f, () => WebView.ZoomAt(1f / 1.25f, Vector2.Zero, FieldSize()));
			MapButton("Reset view", 92f, 10f, -136f, 0.55f, WebView.Reset);

			// Two separate lines (title, cost), each placed inside the button, so neither sits on the button's edge.
			var reset = new OrnateButton("", listWidth, 54f, 0.7f);
			reset.Top.Set(rows * 35f + 12f, 0f);
			var resetTitle = new UIText("Reset this web", 0.7f) { HAlign = 0.5f, TextColor = UIArt.Gold };
			resetTitle.Top.Set(8f, 0f);
			var resetCost = new UIText("", 0.7f) { HAlign = 0.5f, TextColor = UIArt.Gold };
			resetCost.Top.Set(29f, 0f);
			reset.Append(resetTitle);
			reset.Append(resetCost);
			reset.OnLeftClick += (_, _) =>
			{
				if (ReadOnly)
					return;
				if (!LevelingConfig.Instance.AllowRespec)
				{
					Main.NewText("Respec is turned off in this world's config.", Color.OrangeRed);
					return;
				}
				if (PP.Ranks[(int)selectedTree].Sum() == 0)
					return;
				if (!ConfirmClick("web" + selectedTree))
					return;
				long cost = PP.ResetCost(selectedTree);
				if (!Main.LocalPlayer.BuyItem(cost))
				{
					Main.NewText($"Resetting this web costs {LevelPlayer.CoinsColored(cost)}. You don't have enough money.", Color.OrangeRed);
					return;
				}
				PP.ResetTree(selectedTree);
				SoundEngine.PlaySound(SoundID.Coins);
				Main.NewText($"{ProficiencyData.Name(selectedTree)} web reset for {LevelPlayer.CoinsColored(cost)}.", new Color(255, 220, 120));
			};
			updaters.Add(() =>
			{
				resetTitle.SetText(confirmKey == "web" + selectedTree ? "Click again to reset" : "Reset this web");
				resetCost.SetText(LevelPlayer.CoinsColored(PP.ResetCost(selectedTree)));
			});
			area.Append(reset);
			EditOnly(reset);
			return area;
		}

		// Two-click confirmation for paid resets: the first click arms it for 3 seconds.
		private string confirmKey;
		private uint confirmUntil;

		private bool ConfirmClick(string key)
		{
			if (confirmKey == key && Main.GameUpdateCount < confirmUntil)
			{
				confirmKey = null;
				return true;
			}
			confirmKey = key;
			confirmUntil = Main.GameUpdateCount + 180;
			SoundEngine.PlaySound(SoundID.MenuTick);
			return false;
		}

		private string hoverText;

		public override void Draw(SpriteBatch spriteBatch)
		{
			base.Draw(spriteBatch);
			if (hoverText != null)
				HoverBox.Set(hoverText);
		}

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			hoverText = null;
			if (confirmKey != null && Main.GameUpdateCount >= confirmUntil)
				confirmKey = null;
			foreach (Action update in updaters)
				update();
			if (currentTab != null && tabUpdaters.TryGetValue(currentTab, out List<Action> tabUpdates))
				foreach (Action update in tabUpdates)
					update();

			hint.SetText(ReadOnly ? $"A snapshot of {Viewed.name}'s character, for viewing only."
				: LP.ResonanceEarned > 0
				? "Points from levels go into stats. Ascension points come from XP after the max level."
				: "Points from levels go into stats. Use a weapon type to earn its proficiency points.");

			if (panel.ContainsPoint(Main.MouseScreen))
			{
				Main.LocalPlayer.mouseInterface = true;
				// The wheel belongs to the panel while the cursor is over it: no hotbar or crafting list scrolling behind it.
				Terraria.GameInput.PlayerInput.LockVanillaMouseScroll("RPGLeveling/CharacterPanel");
			}
		}
	}

	/// <summary>Draws the links between proficiency nodes: gold once a link is open, dim blue before.</summary>
	/// <summary>
	/// Pan and zoom for the proficiency web. Positions from TreeLines.NodeCenter (the fitted, default view) are scaled
	/// about the field's centre by Zoom and moved by Pan. Dragging only counts after the mouse moves a few pixels, and a
	/// drag never ranks up the node it started on.
	/// </summary>
	public static class WebView
	{
		public const float MinZoom = 0.6f, MaxZoom = 4f;
		public static float Zoom = 1f;
		public static Vector2 Pan;
		public static bool Dragged;
		public static UIElement Field;
		public static readonly System.Collections.Generic.List<UIElement> Buttons = new();
		private static bool pressed, wasDown;
		private static Vector2 pressAt, panAt;

		public static Vector2 Map(Vector2 basePos, Vector2 field) => field / 2f + (basePos - field / 2f) * Zoom + Pan;

		/// <summary>
		/// How much nodes and links grow with the zoom. Zooming in spreads the nodes faster than it grows them, so there is
		/// more room between them the closer you look.
		/// </summary>
		public static float NodeScale => Zoom <= 1f ? Zoom : (float)Math.Sqrt(Zoom);

		/// <summary>
		/// Damar (26 Dec): the big webs looked cluttered zoomed out. 0 in the default view and further out, where only the
		/// main nodes, the path taken and what can be taken next are drawn in full; 1 from about 1.45x, where everything is.
		/// The small webs always show everything.
		/// </summary>
		public static float Detail(WeaponType t) => ProficiencyData.NodeCount(t) <= 40 ? 1f : MathHelper.Clamp((Zoom - 1.15f) / 0.3f, 0f, 1f);

		public static void Reset()
		{
			Zoom = 1f;
			Pan = Vector2.Zero;
		}

		/// <summary>Zooms by a factor, keeping the given point (relative to the field's centre) still.</summary>
		public static void ZoomAt(float factor, Vector2 fromCentre, Vector2 field)
		{
			float z = MathHelper.Clamp(Zoom * factor, MinZoom, MaxZoom);
			Pan = fromCentre - (fromCentre - Pan) * (z / Zoom);
			Zoom = z;
			ClampPan(field);
		}

		private static void ClampPan(Vector2 field)
		{
			Vector2 lim = field * 0.5f * Math.Max(Zoom, 1f);
			Pan = Vector2.Clamp(Pan, -lim, lim);
		}

		public static void Update(UIElement field)
		{
			bool down = Main.mouseLeft;
			Rectangle r = field.GetDimensions().ToRectangle();
			// Mouse wheel zooms the web, but only while the cursor is over it (Damar, 19 Dec).
			int wheel = Terraria.GameInput.PlayerInput.ScrollWheelDeltaForUI;
			if (wheel != 0 && field.IsMouseHovering)
				ZoomAt(wheel > 0 ? 1.15f : 1f / 1.15f, Main.MouseScreen - r.Center.ToVector2(), r.Size());
			if (down && !wasDown)
			{
				Dragged = false;
				pressed = field.IsMouseHovering && !Buttons.Exists(b => b.IsMouseHovering);
				pressAt = Main.MouseScreen;
				panAt = Pan;
			}
			if (down && pressed)
			{
				Vector2 moved = Main.MouseScreen - pressAt;
				if (Dragged || moved.Length() > 4f)
				{
					Dragged = true;
					Pan = panAt + moved;
					ClampPan(r.Size());
				}
			}
			if (!down)
				pressed = false;
			wasDown = down;
		}
	}

	public class TreeLines : UIElement
	{
		/// <summary>
		/// Centre of a node inside the star field, before panning and zooming. The radial web is fitted to the field with a
		/// margin, so the whole web shows in the default view on any panel size and UI scale.
		/// </summary>
		public static Vector2 NodeCenter(WeaponType t, int node, Vector2 field)
		{
			WebNode w = ProficiencyData.LayoutOf(t)[node];
			return field / 2f + new Vector2(w.X, w.Y) * RadiusXY(t, field);
		}

		/// <summary>
		/// The web's radius across and down. The big weapon webs stretch up to 1.35x sideways to use the wide web box
		/// (Damar, 19 Dec: nodes were too close together).
		/// </summary>
		public static Vector2 RadiusXY(WeaponType t, Vector2 field)
		{
			float r = Radius(field);
			if (ProficiencyData.NodeCount(t) <= 40)
				return new Vector2(r, r);
			return new Vector2(Math.Max(r, Math.Min(field.X / 2f - 34f, r * 1.35f)), r);
		}

		/// <summary>Radius of the web (centre to capstone) in the default view.</summary>
		public static float Radius(Vector2 field) => Math.Max(20f, Math.Min(field.X, field.Y) / 2f - 34f);

		private readonly Func<WeaponType> tree;

		public TreeLines(Func<WeaponType> tree)
		{
			this.tree = tree;
			Width.Set(0f, 1f);
			Height.Set(0f, 1f);
			IgnoresMouseInteraction = true;
		}

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			Vector2 origin = GetDimensions().Position();
			var pp = LevelingMenu.Viewed.GetModPlayer<ProficiencyPlayer>();
			WeaponType t = tree();
			var layout = ProficiencyData.LayoutOf(t);
			Vector2 size = GetDimensions().ToRectangle().Size();
			int[] ranks = pp.Ranks[(int)t];
			// Thinner links for the big weapon webs, so 112 nodes stay readable when zoomed out.
			float z = WebView.NodeScale * (layout.Length > 40 ? 0.5f : 0.75f);
			float detail = WebView.Detail(t);
			// Each branch has its own faint colour behind it, moving with the web.
			for (int n = 0; n < layout.Length; n++)
				if (layout[n].Kind == 2 && layout[n].Branch >= 0)
				{
					Vector2 at = origin + WebView.Map(size / 2f + (NodeCenter(t, n, size) - size / 2f) * 0.72f, size);
					PanelArt.Glow(spriteBatch, at, 330f * WebView.Zoom, 250f * WebView.Zoom, PanelArt.BranchGlow[layout[n].Branch % 3], 0.24f);
				}
			// Closed links first, so the path taken is never crossed by them. They are thin and faint while zoomed out.
			foreach (bool open in new[] { false, true })
				for (int n = 0; n < layout.Length; n++)
				{
					Vector2 to = origin + WebView.Map(NodeCenter(t, n, size), size);
					foreach (int p in layout[n].Parents)
					{
						if (open != (p < ranks.Length && ranks[p] >= ProficiencyData.ParentNeed(t, p)))
							continue;
						Vector2 from = origin + WebView.Map(NodeCenter(t, p, size), size);
						if (detail > 0f)
							UIArt.Line(spriteBatch, from, to, new Color(13, 8, 5) * detail, 8f * z);
						if (open && n < ranks.Length && ranks[n] > 0)
						{
							// The path taken glows gold.
							PanelArt.GlowLine(spriteBatch, from, to, new Color(255, 165, 50), 20f * z + 4f, 0.55f);
							UIArt.Line(spriteBatch, from, to, new Color(240, 190, 80), 4.6f * z);
							UIArt.Line(spriteBatch, from, to, new Color(255, 244, 200), 1.6f * z);
						}
						else if (open)
							UIArt.Line(spriteBatch, from, to, new Color(150, 185, 255) * 0.85f, 3f * z);
						else
							UIArt.Line(spriteBatch, from, to, new Color(120, 128, 175) * MathHelper.Lerp(0.5f, 1f, detail), Math.Max(1f, MathHelper.Lerp(2.2f, 4f, detail) * z));
					}
				}

			// A name plate by each branch's capstone, with the points spent in that branch.
			string[] branches = ProficiencyData.BranchNames[(int)t];
			float ps = MathHelper.Clamp(WebView.Zoom, 0.75f, 1f), textScale = 0.65f * ps;
			for (int n = 0; n < layout.Length; n++)
			{
				if (layout[n].Kind != 2 || layout[n].Branch < 0)
					continue;
				int branch = layout[n].Branch, spent = 0;
				for (int k = 0; k < layout.Length && k < ranks.Length; k++)
					if (layout[k].Branch == branch)
						spent += ranks[k];
				string text = branches[branch].ToUpperInvariant();
				float nameWidth = PanelArt.Width(text, textScale);
				int w = (int)(nameWidth + PanelArt.Width(spent.ToString(), textScale) + 28f * ps), h = (int)(20f * ps);
				Vector2 at = origin + WebView.Map(NodeCenter(t, n, size), size);
				// Beside a capstone at the bottom, above one at the side.
				at += layout[n].Y > 0.7f ? new Vector2(16f * WebView.NodeScale + w / 2f, 0f) : new Vector2(0f, -26f * WebView.NodeScale);
				if (WebView.Zoom <= 1f && WebView.Pan == Vector2.Zero)
				{
					// The whole plate stays inside the box in the default view.
					at.X = MathHelper.Clamp(at.X, origin.X + w / 2f + 10f, origin.X + size.X - w / 2f - 10f);
					at.Y = MathHelper.Clamp(at.Y, origin.Y + h / 2f + 6f, origin.Y + size.Y - h / 2f - 6f);
				}
				var plate = new Rectangle((int)at.X - w / 2, (int)at.Y - h / 2, w, h);
				UIArt.Box(spriteBatch, plate, "Card", null, false, 6);
				PanelArt.Text(spriteBatch, text, plate.X + 9f * ps, plate.Center.Y, textScale, PanelArt.BranchText[branch % 3]);
				PanelArt.Text(spriteBatch, spent.ToString(), plate.Right - 9f * ps, plate.Center.Y, textScale, PanelArt.Soft, 1f);
			}
		}
	}

	/// <summary>A vanilla-looking item slot that only accepts gear.</summary>
	public class GearSlot : UIElement
	{
		public Item Item = new();

		public GearSlot()
		{
			Width.Set(52f, 0f);
			Height.Set(52f, 0f);
		}

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			float oldScale = Main.inventoryScale;
			Main.inventoryScale = 1f;
			Rectangle r = GetDimensions().ToRectangle();

			if (ContainsPoint(Main.MouseScreen) && !PlayerInput.IgnoreMouseInterface)
			{
				Main.LocalPlayer.mouseInterface = true;
				if (Main.mouseItem.IsAir || ImbueGlobalItem.IsGear(Main.mouseItem))
					ItemSlot.Handle(ref Item, ItemSlot.Context.BankItem);
			}
			ItemSlot.Draw(spriteBatch, ref Item, ItemSlot.Context.BankItem, r.TopLeft());
			Main.inventoryScale = oldScale;
		}
	}

	/// <summary>One socket of the item in the gear slot.</summary>
	public class SocketButton : UIPanel
	{
		private readonly ImbueMenu menu;
		private readonly int index;
		private readonly UIText text;

		/// <summary>Shown if the config allows this many sockets, or if an old gem still sits in it.</summary>
		public bool ShouldShow()
		{
			Item gear = menu.GearItem;
			if (gear.IsAir)
				return index == 0;
			// Open sockets, the next one to unlock, and any old socket still holding a gem.
			return index <= ImbueGlobalItem.SocketCount(gear) && index < ImbueGlobalItem.SocketLimitFor(gear) ||
				(gear.TryGetGlobalItem(out ImbueGlobalItem s) && s.Sockets[index] != 0);
		}

		public SocketButton(ImbueMenu menu, int index)
		{
			this.menu = menu;
			this.index = index;
			Width.Set(0f, 1f);
			Height.Set(50f, 0f);
			text = new UIText("", 0.8f);
			text.VAlign = 0.5f;
			text.Left.Set(8f, 0f);
			Append(text);
			OnLeftClick += (_, _) => Insert();
			OnRightClick += (_, _) => TakeOut();
		}

		private bool TryGetSockets(out ImbueGlobalItem sockets)
		{
			sockets = null;
			Item gear = menu.GearItem;
			return !gear.IsAir && index < ImbueGlobalItem.SocketCount(gear) && gear.TryGetGlobalItem(out sockets);
		}

		private void Insert()
		{
			// A chisel works on any socket row of the item, the locked one included.
			if (Main.mouseItem.ModItem is SocketChiselBase chisel)
			{
				if (!menu.GearItem.IsAir && menu.GearItem.TryGetGlobalItem(out ImbueGlobalItem target))
					UseChisel(target, chisel);
				return;
			}
			if (!TryGetSockets(out ImbueGlobalItem sockets))
				return;
			if (Main.mouseItem.ModItem is not ImbueItem gem)
				return;

			if (!ImbueGlobalItem.GemFits(gem.Kind, menu.GearItem))
			{
				Main.NewText($"{ImbueData.Name(gem.Kind)} gems only fit {ImbueData.FitsText(ImbueData.Fits(gem.Kind))}.", Color.OrangeRed);
				return;
			}
			if (LevelingConfig.Instance.OneOfEachImbuePerItem && sockets.HasType(gem.Kind, index))
			{
				Main.NewText($"This item already has a {ImbueData.Name(gem.Kind)} gem.", Color.OrangeRed);
				return;
			}

			int old = sockets.Sockets[index];
			sockets.Sockets[index] = ImbueData.Pack(gem.Kind, gem.Tier);
			if (--Main.mouseItem.stack <= 0)
				Main.mouseItem.TurnToAir();
			GiveBack(old);
			SoundEngine.PlaySound(SoundID.Item37);
		}

		private void UseChisel(ImbueGlobalItem sockets, SocketChiselBase chisel)
		{
			int count = ImbueGlobalItem.SocketCount(menu.GearItem);
			if (count >= ImbueGlobalItem.SocketLimitFor(menu.GearItem))
			{
				Main.NewText(count < ImbueGlobalItem.SocketLimit
					? $"This item's rarity allows {count} socket(s). Rarer gear can hold more."
					: "This item already has every socket it can have.", Color.OrangeRed);
				return;
			}
			if (chisel.OpensSocket != count + 1)
			{
				string need = count + 1 == 2 ? "a Socket Chisel" : "a Runed Socket Chisel";
				Main.NewText($"This item has {count} socket(s). Opening socket {count + 1} needs {need}.", Color.OrangeRed);
				return;
			}
			sockets.Unlocked = count + 1;
			if (--Main.mouseItem.stack <= 0)
				Main.mouseItem.TurnToAir();
			SoundEngine.PlaySound(SoundID.Item37);
			SoundEngine.PlaySound(SoundID.Tink);
		}

		private void TakeOut()
		{
			// Allowed on any socket holding a gem, even one past the item's socket count.
			Item gear = menu.GearItem;
			if (gear.IsAir || !gear.TryGetGlobalItem(out ImbueGlobalItem sockets) || sockets.Sockets[index] == 0)
				return;
			int old = sockets.Sockets[index];
			// An inactive gem (socket closed by the item's rarity) comes out free.
			long cost = index >= ImbueGlobalItem.SocketCount(gear) ? 0 : RemovalCost(old);
			if (cost > 0 && !Main.LocalPlayer.BuyItem(cost))
			{
				Main.NewText($"Taking this gem out costs {LevelPlayer.CoinsColored(cost)}.", 255, 120, 90);
				return;
			}
			sockets.Sockets[index] = 0;
			GiveBack(old);
			SoundEngine.PlaySound(SoundID.Grab);
			if (cost > 0)
				SoundEngine.PlaySound(SoundID.Coins);
		}

		/// <summary>Coins (copper) to take a gem out: 10 silver x tier squared (tier I 10s, tier V 2g 50s,
		/// tier X 10g), scaled by the config. Stasis is always free to remove.</summary>
		public static long RemovalCost(int packed)
		{
			if (!ImbueData.Unpack(packed, out ImbueType type, out int tier) || ImbueData.SingleTier(type))
				return 0;
			return (long)(tier * tier * 1000L * LevelingConfig.Instance.GemRemovalCostPercent / 100.0);
		}

		private static void GiveBack(int packed)
		{
			if (!ImbueData.Unpack(packed, out ImbueType type, out int tier))
				return;
			Player p = Main.LocalPlayer;
			p.QuickSpawnItem(p.GetSource_Misc("RPGLeveling"), ImbueItem.GetType(type, tier));
		}

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			Item gear = menu.GearItem;
			if (gear.IsAir)
			{
				text.SetText($"Socket {index + 1}: -");
				text.TextColor = Color.Gray;
			}
			else if (index >= ImbueGlobalItem.SocketCount(gear))
			{
				text.SetText(gear.TryGetGlobalItem(out ImbueGlobalItem extra) && extra.Sockets[index] != 0
					? $"Socket {index + 1}: inactive gem (this item's rarity allows {ImbueGlobalItem.SocketLimitFor(gear)})\nRight-click to take it out, free"
					: index >= ImbueGlobalItem.SocketLimitFor(gear)
						? $"Socket {index + 1}: closed\nThis item's rarity allows {ImbueGlobalItem.SocketLimitFor(gear)} socket(s)"
						: $"Socket {index + 1}: locked\nUse a {(index == 1 ? "Socket Chisel" : "Runed Socket Chisel")} on an open socket");
				text.TextColor = Color.Gray;
			}
			else if (gear.TryGetGlobalItem(out ImbueGlobalItem sockets) && ImbueData.Unpack(sockets.Sockets[index], out ImbueType type, out int tier))
			{
				long cost = RemovalCost(sockets.Sockets[index]);
				// Two lines so long effects and the removal cost stay inside the row (Damar, 19 Dec).
				text.SetText($"Socket {index + 1}: {ImbueData.Name(type)} {ImbueData.Roman(tier)}\n{ImbueData.Describe(type, tier)}"
					+ (cost > 0 ? $"  ·  remove: {LevelPlayer.CoinsColored(cost)}" : ""));
				text.TextColor = ImbueData.Color(type);
			}
			else
			{
				text.SetText($"Socket {index + 1}: empty (click with a gem)");
				text.TextColor = Color.White;
			}
			// Damar (19 Dec): long gem names and effects (Cursed gems, coin costs) ran past the row. Shrink to fit.
			FitText(text, text.Text, 0.8f, GetInnerDimensions().Width - 16f);
			BackgroundColor = IsMouseHovering ? new Color(73, 94, 171) : new Color(63, 82, 151) * 0.8f;
		}

		/// <summary>Sets the text at the largest scale up to maxScale whose widest line fits in width pixels.</summary>
		internal static void FitText(UIText ui, string value, float maxScale, float width)
		{
			if (width <= 0f)
				return;
			float raw = Terraria.UI.Chat.ChatManager.GetStringSize(Terraria.GameContent.FontAssets.MouseText.Value, value, Vector2.One).X;
			float scale = raw * maxScale > width ? MathF.Max(0.45f, width / raw) : maxScale;
			var last = fitScales.GetOrCreateValue(ui);
			if (ui.Text != value || MathF.Abs(last.Value - scale) > 0.001f)
			{
				ui.SetText(value, scale, false);
				last.Value = scale;
			}
		}

		private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<UIText, System.Runtime.CompilerServices.StrongBox<float>> fitScales = new();
	}
}

namespace RPGLeveling.Common.UI
{
	/// <summary>One line of the Banners tab, drawn directly (no per-frame text updates for hundreds of rows).</summary>
	public class BannerRow : Terraria.UI.UIElement
	{
		public readonly int Banner, ItemType;
		public readonly string Name;

		public BannerRow(int banner, int itemType, string name)
		{
			Banner = banner;
			ItemType = itemType;
			Name = name;
			Width.Set(0f, 1f);
			Height.Set(34f, 0f);
		}

		public override void LeftClick(Terraria.UI.UIMouseEvent evt)
		{
			base.LeftClick(evt);
			var bp = LevelingMenu.Viewed.GetModPlayer<Players.BannerPlayer>();
			if (LevelingMenu.ReadOnly || !bp.Earned(Banner))
				return;
			bp.Toggle(Banner);
			Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.MenuTick);
		}

		protected override void DrawSelf(Microsoft.Xna.Framework.Graphics.SpriteBatch sb)
		{
			var r = GetDimensions().ToRectangle();
			var bp = LevelingMenu.Viewed.GetModPlayer<Players.BannerPlayer>();
			int kills = bp.KillsFor(Banner), need = Players.BannerPlayer.KillsNeeded(Banner);
			bool earned = kills >= need;
			bool on = earned && !bp.Disabled.Contains(Banner);
			if (earned && IsMouseHovering && !LevelingMenu.ReadOnly)
				HoverBox.Set(on ? "Click to turn this banner's effects off" : "Click to turn this banner's effects on");
			var px = Terraria.GameContent.TextureAssets.MagicPixel.Value;
			UIArt.CardRow(sb, r, IsMouseHovering && earned, !on);

			Terraria.Main.instance.LoadItem(ItemType);
			var tex = Terraria.GameContent.TextureAssets.Item[ItemType].Value;
			float scale = System.Math.Min(28f / tex.Width, 28f / tex.Height);
			sb.Draw(tex, new Microsoft.Xna.Framework.Vector2(r.X + 18, r.Center.Y), null, earned ? Microsoft.Xna.Framework.Color.White : Microsoft.Xna.Framework.Color.White * 0.45f,
				0f, tex.Size() / 2f, scale, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);

			string count = on ? "Earned: On" : earned ? "Earned: Off" : $"{kills:N0} / {need:N0}";
			var size = Terraria.GameContent.FontAssets.MouseText.Value.MeasureString(count) * 0.72f;
			// Damar (19 Dec): long banner names ran into the count. Shrink the name to fit the room left of it.
			float room = r.Width - 48 - size.X - 10;
			float nameWidth = Terraria.GameContent.FontAssets.MouseText.Value.MeasureString(Name).X;
			float nameScale = System.Math.Min(0.75f, room / System.Math.Max(1f, nameWidth));
			Terraria.Utils.DrawBorderString(sb, Name, new Microsoft.Xna.Framework.Vector2(r.X + 40, r.Y + 3 + (0.75f - nameScale) * 12f), earned ? UIArt.Gold : UIArt.Muted, nameScale);
			Terraria.Utils.DrawBorderString(sb, count, new Microsoft.Xna.Framework.Vector2(r.Right - 8 - size.X, r.Y + 3), on ? new Microsoft.Xna.Framework.Color(150, 255, 120) : earned ? new Microsoft.Xna.Framework.Color(230, 110, 90) : UIArt.Muted, 0.72f);

			// Progress bar along the bottom of the row.
			var barRect = new Microsoft.Xna.Framework.Rectangle(r.X + 40, r.Bottom - 8, r.Width - 48, 4);
			int w = (int)(barRect.Width * System.Math.Clamp(kills / (float)need, 0f, 1f));
			UIArt.Groove(sb, barRect, w, earned ? new Microsoft.Xna.Framework.Color(150, 255, 120) : new Microsoft.Xna.Framework.Color(226, 184, 90));
		}
	}
}

namespace RPGLeveling.Common.UI
{
	/// <summary>Shading for something locked: a dark veil over a card, or over an icon with a padlock on it.</summary>
	public class LockShade : Terraria.UI.UIElement
	{
		private readonly System.Func<bool> locked;
		private readonly bool icon;

		public LockShade(System.Func<bool> locked, bool icon)
		{
			this.locked = locked;
			this.icon = icon;
			IgnoresMouseInteraction = true;
			if (!icon)
			{
				Width.Set(0f, 1f);
				Height.Set(0f, 1f);
			}
		}

		protected override void DrawSelf(Microsoft.Xna.Framework.Graphics.SpriteBatch sb)
		{
			if (!locked())
				return;
			var r = GetDimensions().ToRectangle();
			var px = Terraria.GameContent.TextureAssets.MagicPixel.Value;
			if (!icon)
			{
				sb.Draw(px, new Microsoft.Xna.Framework.Rectangle(r.X + 4, r.Y + 4, r.Width - 8, r.Height - 8), new Microsoft.Xna.Framework.Color(8, 6, 10) * 0.45f);
				return;
			}
			sb.Draw(px, r, new Microsoft.Xna.Framework.Color(8, 6, 10) * 0.5f);
			// A small padlock badge in the icon's bottom-right corner (HbLock holds two frames side by side: use the first).
			var lockTex = Terraria.GameContent.TextureAssets.HbLock[0].Value;
			var frame = lockTex.Frame(2, 1, 0, 0);
			var pos = new Microsoft.Xna.Framework.Vector2(r.Right - frame.Width * 0.75f, r.Bottom - frame.Height * 0.75f);
			sb.Draw(lockTex, pos, frame, Microsoft.Xna.Framework.Color.White, 0f, Microsoft.Xna.Framework.Vector2.Zero, 0.75f, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);
		}
	}
}

namespace RPGLeveling.Common.UI
{
	/// <summary>A quest chain in the Journal: its title, the step reached and the story so far.</summary>
	public class ChainCard : Terraria.UI.UIElement
	{
		private readonly Quests.QuestChain chain;
		private const float TextScale = 0.66f, LineHeight = 17f, WrapWidth = 630f;
		private readonly System.Collections.Generic.List<string> recap = new();

		public ChainCard(Quests.QuestChain chain)
		{
			this.chain = chain;
			int done = Terraria.Main.LocalPlayer.GetModPlayer<Quests.QuestPlayer>().StepsDone(chain);
			for (int i = 0; i < done; i++)
				recap.AddRange(Wrap($"{i + 1}. {chain.Steps[i].Name}: {chain.Steps[i].Recap}", WrapWidth, TextScale));
			Width.Set(0f, 1f);
			Height.Set(36f + (recap.Count + 1) * LineHeight, 0f);
		}

		/// <summary>Breaks a text into lines that fit a width at a scale.</summary>
		internal static System.Collections.Generic.List<string> Wrap(string text, float width, float scale)
		{
			var font = Terraria.GameContent.FontAssets.MouseText.Value;
			var lines = new System.Collections.Generic.List<string>();
			string line = "";
			foreach (string word in text.Split(' '))
			{
				string longer = line == "" ? word : $"{line} {word}";
				if (line != "" && font.MeasureString(longer).X * scale > width)
				{
					lines.Add(line);
					line = word;
				}
				else
					line = longer;
			}
			lines.Add(line);
			return lines;
		}

		protected override void DrawSelf(Microsoft.Xna.Framework.Graphics.SpriteBatch sb)
		{
			var r = GetDimensions().ToRectangle();
			var qp = Terraria.Main.LocalPlayer.GetModPlayer<Quests.QuestPlayer>();
			var font = Terraria.GameContent.FontAssets.MouseText.Value;
			int done = qp.StepsDone(chain);
			bool finished = done >= chain.Steps.Count;
			UIArt.CardRow(sb, r, IsMouseHovering, finished);
			var green = new Microsoft.Xna.Framework.Color(150, 255, 120);
			void Line(string text, float y, Microsoft.Xna.Framework.Color c, float scale)
			{
				scale = System.Math.Min(scale, (r.Width - 24) / System.Math.Max(1f, font.MeasureString(text).X)); // shrinks to fit
				Terraria.Utils.DrawBorderString(sb, text, new Microsoft.Xna.Framework.Vector2(r.X + 12, r.Y + y), c, scale);
			}
			string count = $"{done}/{chain.Steps.Count}";
			Line(chain.Title, 6f, UIArt.Gold, 0.8f);
			Terraria.Utils.DrawBorderString(sb, count, new Microsoft.Xna.Framework.Vector2(r.Right - 12 - font.MeasureString(count).X * 0.8f, r.Y + 6), finished ? green : UIArt.Gold, 0.8f);
			float at = 29f;
			foreach (string line in recap)
			{
				Line(line, at, UIArt.Muted, TextScale);
				at += LineHeight;
			}
			var active = qp.Board.FirstOrDefault(a => a.Active && a.Def.Chain == chain);
			var offer = qp.Board.FirstOrDefault(a => a.Offered && a.Def.Chain == chain);
			Line(finished ? $"Finished. You were given: {chain.JournalReward ?? chain.MainReward}" : active != null ? $"Now, part {active.Def.Step + 1}: {active.Def.Name}. {active.Def.Objective}"
				: offer != null ? $"{Quests.QuestPlayer.RequesterName(offer.Def)} has the next step for you." : qp.Waiting(chain), at, finished ? green : new Microsoft.Xna.Framework.Color(127, 214, 255), TextScale);
			if (IsMouseHovering && done > 0) // what they said at the time
				HoverBox.Set(string.Join("\n", Enumerable.Range(0, System.Math.Min(done, chain.Steps.Count)).Select(i => $"{i + 1}. {chain.Quoted(i)}")));
		}
	}

	/// <summary>One quest in the Journal: who asked, what for, a progress bar, and an Abandon button.</summary>
	public class QuestCard : Terraria.UI.UIElement
	{
		private readonly Quests.ActiveQuest quest;
		private readonly System.Collections.Generic.List<string> about;
		private Microsoft.Xna.Framework.Rectangle abandonRect, trackRect;

		public QuestCard(Quests.ActiveQuest quest)
		{
			this.quest = quest;
			about = ChainCard.Wrap(quest.Def.About, 590f, 0.66f);
			Width.Set(0f, 1f);
			Height.Set(94f + about.Count * 17f, 0f);
		}

		private static Quests.QuestPlayer QP => Terraria.Main.LocalPlayer.GetModPlayer<Quests.QuestPlayer>();

		public override void LeftClick(Terraria.UI.UIMouseEvent evt)
		{
			base.LeftClick(evt);
			if (!quest.Open || LevelingMenu.ReadOnly)
				return;
			var m = evt.MousePosition.ToPoint();
			if (abandonRect.Contains(m))
			{
				QP.Abandon(quest);
				Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.MenuClose);
			}
			else if (trackRect.Contains(m) && QP.ToggleTrack(quest))
				Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.MenuTick);
		}

		private static void Button(Microsoft.Xna.Framework.Graphics.SpriteBatch sb, Microsoft.Xna.Framework.Rectangle r, string text, Microsoft.Xna.Framework.Color? color = null)
		{
			bool hover = r.Contains(Terraria.Main.MouseScreen.ToPoint());
			UIArt.Box(sb, r, "Button", "ButtonHover", hover);
			var size = Terraria.GameContent.FontAssets.MouseText.Value.MeasureString(text) * 0.62f;
			Terraria.Utils.DrawBorderString(sb, text, new Microsoft.Xna.Framework.Vector2(r.Center.X - size.X / 2f, r.Y + 4), color ?? UIArt.Gold, 0.62f);
		}

		protected override void DrawSelf(Microsoft.Xna.Framework.Graphics.SpriteBatch sb)
		{
			var r = GetDimensions().ToRectangle();
			var def = quest.Def;
			var qp = QP;
			var px = Terraria.GameContent.TextureAssets.MagicPixel.Value;
			var font = Terraria.GameContent.FontAssets.MouseText.Value;
			bool open = quest.Open;
			bool ready = qp.IsReady(quest);
			UIArt.CardRow(sb, r, IsMouseHovering, !open);

			// The asking NPC's head, in the same round frame as the icons on the other tabs.
			sb.Draw(UIArt.Tex("IconBubble"), new Microsoft.Xna.Framework.Rectangle(r.X + 5, r.Y + 7, 38, 38), Microsoft.Xna.Framework.Color.White * (open ? 1f : 0.6f));
			int npcType = Quests.QuestPlayer.RequesterType(def);
			int head = Terraria.NPC.TypeToDefaultHeadIndex(npcType);
			if (head >= 0 && head < Terraria.GameContent.TextureAssets.NpcHead.Length)
			{
				var tex = Terraria.GameContent.TextureAssets.NpcHead[head].Value;
				float sc = System.Math.Min(1f, System.Math.Min(28f / tex.Width, 28f / tex.Height));
				sb.Draw(tex, new Microsoft.Xna.Framework.Vector2(r.X + 24, r.Y + 26), null, Microsoft.Xna.Framework.Color.White * (open ? 1f : 0.5f), 0f, tex.Size() / 2f, sc, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);
			}

			// Buttons (open quests only).
			int bw = 68, bh = 22;
			abandonRect = new Microsoft.Xna.Framework.Rectangle(r.Right - 9 - bw, r.Y + 7, bw, bh);
			trackRect = new Microsoft.Xna.Framework.Rectangle(abandonRect.X - 6 - bw, abandonRect.Y, bw, bh);
			float textRight = open && !LevelingMenu.ReadOnly ? trackRect.X - 8 : r.Right - 8;
			if (open && !LevelingMenu.ReadOnly)
			{
				Button(sb, abandonRect, "Abandon");
				bool full = !quest.Tracked && System.Linq.Enumerable.Count(qp.TrackedQuests) >= Quests.QuestPlayer.MaxTracked;
				Button(sb, trackRect, quest.Tracked ? "Tracked" : "Track", quest.Tracked ? new Microsoft.Xna.Framework.Color(150, 255, 120) : full ? UIArt.Muted : null);
				if (trackRect.Contains(Terraria.Main.MouseScreen.ToPoint()))
					HoverBox.Set(quest.Tracked ? "Click to take it off the screen" : full ? $"You can track {Quests.QuestPlayer.MaxTracked} quests at once" : "Show this quest under the map");
			}

			// Title, shrunk to fit.
			float left = r.X + 48;
			float titleW = font.MeasureString(def.FullName).X;
			float titleScale = System.Math.Min(0.8f, (textRight - left) / System.Math.Max(1f, titleW));
			Terraria.Utils.DrawBorderString(sb, def.FullName, new Microsoft.Xna.Framework.Vector2(left, r.Y + 6 + (0.8f - titleScale) * 12f), open ? UIArt.Gold : UIArt.Muted, titleScale);

			// What to do, then the overview.
			float goalScale = System.Math.Min(0.72f, (r.Right - 8 - left) / System.Math.Max(1f, font.MeasureString(def.Objective).X));
			Terraria.Utils.DrawBorderString(sb, def.Objective, new Microsoft.Xna.Framework.Vector2(left, r.Y + 30), open ? Microsoft.Xna.Framework.Color.White : UIArt.Muted, goalScale);
			for (int i = 0; i < about.Count; i++)
				Terraria.Utils.DrawBorderString(sb, about[i], new Microsoft.Xna.Framework.Vector2(left, r.Y + 49 + i * 17), UIArt.Muted, 0.66f);

			string diff = def.Hard ? "Hard" : "Easy";
			string kind = def.Kind switch { Quests.QuestKind.Fetch => "Fetch", Quests.QuestKind.Kill => "Kill", _ => "Explore" };
			string line2 = (def.Chain != null ? "Story · " : "") + $"From {Quests.QuestPlayer.RequesterName(def)} · {diff} · {kind} · Reward: {Quests.QuestPlayer.RewardText(def)}";
			float l2w = font.MeasureString(line2).X;
			float l2s = System.Math.Min(0.62f, (r.Right - 8 - left) / System.Math.Max(1f, l2w));
			Terraria.Utils.DrawBorderString(sb, line2, new Microsoft.Xna.Framework.Vector2(left, r.Y + 52 + about.Count * 17), def.Hard ? new Microsoft.Xna.Framework.Color(255, 150, 100) : UIArt.Muted, l2s);

			// Progress: bar with a count, or a found / not found box for single-place explore quests.
			var (have, need, detail) = qp.Progress(quest);
			string status;
			Microsoft.Xna.Framework.Color statusColor = UIArt.Muted;
			if (quest.Done) { status = "Completed"; statusColor = new Microsoft.Xna.Framework.Color(150, 255, 120); }
			else if (quest.Abandoned) { status = "Abandoned (slot frees at dawn)"; statusColor = new Microsoft.Xna.Framework.Color(230, 110, 90); }
			else if (ready) { status = "Ready: hand in to the Guide"; statusColor = new Microsoft.Xna.Framework.Color(150, 255, 120); }
			else if (def.Kind == Quests.QuestKind.Explore && need == 1) status = "Not found yet";
			else if (def.Kind == Quests.QuestKind.Fetch && def.CoinCost > 0) status = detail;
			else status = $"{have:N0} / {need:N0}";

			bool showBar = open && !(def.Kind == Quests.QuestKind.Explore && need == 1);
			var statusSize = font.MeasureString(status) * 0.62f;
			if (showBar)
			{
				var barRect = new Microsoft.Xna.Framework.Rectangle((int)left, r.Bottom - 16, (int)(r.Right - 16 - statusSize.X - left), 6);
				int w = (int)(barRect.Width * System.Math.Clamp(have / (float)System.Math.Max(1, need), 0f, 1f));
				UIArt.Groove(sb, barRect, w, ready ? new Microsoft.Xna.Framework.Color(150, 255, 120) : new Microsoft.Xna.Framework.Color(226, 184, 90));
				Terraria.Utils.DrawBorderString(sb, status, new Microsoft.Xna.Framework.Vector2(r.Right - 8 - statusSize.X, r.Bottom - 22), statusColor, 0.62f);
			}
			else
			{
				// Box that ticks when the place is reached.
				if (open)
				{
					var box = new Microsoft.Xna.Framework.Rectangle((int)left, r.Bottom - 22, 14, 14);
					sb.Draw(px, box, UIArt.Gold);
					sb.Draw(px, new Microsoft.Xna.Framework.Rectangle(box.X + 1, box.Y + 1, 12, 12), new Microsoft.Xna.Framework.Color(20, 14, 9));
					if (ready)
						sb.Draw(px, new Microsoft.Xna.Framework.Rectangle(box.X + 3, box.Y + 3, 8, 8), new Microsoft.Xna.Framework.Color(150, 255, 120));
					Terraria.Utils.DrawBorderString(sb, status, new Microsoft.Xna.Framework.Vector2(left + 22, r.Bottom - 22), statusColor, 0.62f);
				}
				else
					Terraria.Utils.DrawBorderString(sb, status, new Microsoft.Xna.Framework.Vector2(left, r.Bottom - 22), statusColor, 0.62f);
			}

			if (IsMouseHovering && !abandonRect.Contains(Terraria.Main.MouseScreen.ToPoint()))
			{
				int asker = def.Requesters[0];
				string tip = Terraria.ID.NPCID.Sets.IsTownPet[asker] || Terraria.ID.NPCID.Sets.IsTownSlime[asker] ? def.Voice : $"\"{def.Voice}\""; // pets and slimes can't talk
				if (def.Kind == Quests.QuestKind.Fetch && !string.IsNullOrEmpty(detail) && def.CoinCost == 0)
					tip += $"\nIn your inventory: {detail}";
				if (open && def.Kind == Quests.QuestKind.Kill && def.Rule != Quests.KillRule.None)
					tip += "\nOnly kills that meet the quest's condition count.";
				HoverBox.Set(tip);
			}
		}
	}
}
