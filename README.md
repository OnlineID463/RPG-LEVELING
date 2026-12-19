# RPG Leveling (tModLoader 1.4.4 mod)

> **Made with AI:** this mod's code was written with AI assistance (Claude by Anthropic), directed and playtested by Damar.

### ⬇️ [Download RPGLeveling.tmod (v0.2.19)](release/RPGLeveling.tmod?raw=1)
Then see [Install](#install) for where to put it on Windows, Linux or macOS.

Built and load-tested against tModLoader v2026.10.3.1 (the current stable release). Every number below can be changed in-game in **Settings > Mod Configuration > Leveling: World Settings**, except the per-node and per-gem values, which live in two data files (`Common/Proficiency/ProficiencyData.cs`, `Content/Imbues/ImbueData.cs`) plus a "power" multiplier in the config.

## What's new in 0.2.19

* **Clearer menus:** unselected filter buttons are darker than the selected ones. A small **Hide locked** checkbox hides locked abilities, and locked abilities are shaded with a small padlock badge and their unlock requirement in amber.
* **Proficiency web:** nodes in tiers your level hasn't reached are drawn darker; hover one to see the level it needs.
* **Scan hearts:** lost bars show the frame's empty heart, like the game's life display, and the draining heart shrinks with its bar.

## What's new in 0.2.18

* **Ability loadouts:** 4 saved loadouts per character, switched with the buttons on the Abilities tab or the L key. Loadout 2 opens at level 11, 3 at 33 and 4 at 55. Switching follows the usual rules (unlocked, AP, slots, not during a boss fight); anything that doesn't fit is left out and named in chat.
* **Ability filters:** filter buttons on the Abilities tab (Offense, Defense, Support, Mobility, Utility, Mining, Fishing, Building, Class, Events); one ability can sit under several.
* **Scan:** the hearts under the bar use the game's gold-bordered Fancy hearts, spaced a little wider. The party panels are about 12% bigger.
* **Boss bar:** the game's big boss life bar is hidden for every player (config, on by default); Scan is the only boss life display.

## What's new in 0.2.17

* **Boss balance:** bosses gain half as much extra health per level as other enemies, and their flat bonus is now +10% health and +10% damage (was +30% and +15%). The Eye of Cthulhu has about 1.2x its normal health instead of 1.5x, and Moon Lord about 1.8x instead of 2.9x.
* **Scan fixes:** in multiplayer, enemies now send their real max life, so Scan never shows more life than max (like 150/100) and every hit shows on the bar. The gold part of the bar uses the game's Life Fruit segments with their dividing lines, the hearts are the Fancy life display's hearts with the low-life pulse, and the move icon sits on the portrait's top-left.
* **Banners:** the banner buff icon stays on steadily instead of flashing. Click an earned banner in the Banners tab to switch its effects off or back on.
* **Party profiles:** clicking a party member's portrait opens their whole character panel (Stats, Proficiency, Abilities, Banners, Overview) as a read-only snapshot. The ribbon on the character panel shows the player's name.
* **Blood Moon:** the top of the night level range goes up 2 more on the surface and in the sky (config), and the biome banner says Blood Moon.

## What's new in 0.2.16

* **Proficiency tiers follow your level:** web tiers open at levels 1, 15, 30, 45, 60 and 75. Each tier opens more of the web's points (10, 19, 28, 37, 46, then all 55; Mining and Fishing 8, 15, 23, 30). At the cap that weapon earns no XP until your next tier. In the web, tiers your level hasn't reached are shaded with a padlock and the level that opens them.
* **Skill webs:** drag to move the web, **+** / **-** buttons to zoom, **Reset view** to fit it again. Nodes always fit inside the box. The "Reset this web" button is tidier.
* **Ability points:** AP rises evenly to 17 by level 70 (was level 80). New Ascension stat **Aptitude**: +0.5 AP per point past the cap, up to 10 points.
* **Stats:** 2 points per level (158 at level 80). Older characters get one free stat reset.
* **Kill XP** is best from enemies 2 levels above you (config), falling to 30% at 10 below.
* **Scan:** sits at the top beside the hotbar (moves right with the inventory open), 12% larger, closed bar end, and a small move icon to drag it anywhere. Enemies 20+ levels above you show a red **Lv ???**.
* **Multiplayer Scan:** players you hit in PvP show as **Enemy**. Up to 3 nearby party members show as small panels on the left (bars sized like their life bar, gold for Life Fruit), clear of the inventory and crafting list. Click a portrait for a read-only snapshot of their Overview tab.
* **Fixes:** biomes showing "Level 0" and enemies stuck at level 1 (older settings files missed the level tables); enemies that lost their level in multiplayer now get it again. The Overview pentagon is finer.
* **Testing switches** (client config, only affect you): Invulnerable and Unlimited ammo.

## What's new in 0.2.15

* **Weapon XP comes from hits, not damage.** Only a hit that connects with a real enemy trains a weapon type (damage over time, target dummies, critters, statue mobs and invincible targets give nothing). Each hit is worth 5 XP for a weapon that takes 30 ticks (half a second) per use. Slower weapons earn more per hit and faster ones less, between 25% and 300% of that, so XP per second stays even from the first sword to the end game. Whips use their swing time. Minions and sentries go by how often they can hit one enemy (20 ticks if the game doesn't say). Each further enemy one shot pierces gives 80% of the previous hit's XP, never below 25% of the first. All of these are in the config.
* **Banners also boost weapon XP:** an earned banner gives +2% weapon XP against that enemy, on top of the 1.5% character XP, only for the character who earned it.
* **Scan hearts are always red.** Only the life bar alternates red and gold.

## What's new in 0.2.8 and 0.2.9

* **Gems (21 types):** new Impact (knockback, +5% to +40%, cap 60%), Delving (mining speed, +3% to +25%, cap 40%), Reach (+1 to +4 tiles, cap 6), Lure (fishing power, +2 to +20, cap 30) and Fortune (luck, +0.01 to +0.1, cap 0.2). New slot rule: weapon gems (Precision, Ferocity, Edge, Might, Haste, Thirst, Impact, Delving, Reach) fit weapons, tools and accessories; armor gems (Resilience, Fortitude, Swiftness, Vigor, Arcana, Renewal, Mending, Brambles) fit armor and accessories; Insight, Lure and Fortune fit accessories only; Stasis fits anything.
* **Abilities (74):** Bard is renamed **Pitch Perfect** (only a player with it can play songs, anyone within 50 tiles receives them). New: Heroics, Last Man Standing (multiplayer only, hidden in single player), Enmity, Low Profile, Exploit Weakness, Spare Hand (7 AP, one extra accessory slot), Attunement (one bonus per biome), Tidecaller, Ironhide, Borer, Watchful Eye, Stoneskin (10 kills of Duke Fishron, Skeletron Prime, The Destroyer, The Twins, Golem) and Slayer (10 Hardmode boss kills). Lifeline triggers at 15%. Air Step no longer needs Queen Slime.
* **Banners:** banner items no longer drop. Each character earns banners at the normal kill count (listed in a Banners tab); an earned banner gives its usual buff, 1.5% XP and 2% weapon XP from that enemy, only to the character who earned it. Click an earned banner in the tab to switch its effects off or back on. Placed vanilla banners do nothing.
* **Scan:** round portrait with a Terraria life bar that drains toward it, hearts under it for extra bars (1 heart = 1 bar; the bars alternate red and gold, the hearts are always red). Without Scan you only see enemy names on hover. UI scale slider in the client config.
* **Overview tab:** build title (Freelancer when nothing stands out) and a Power/Toughness/Speed/Magic/Support pentagon. The menu panel is smaller and the XP bar longer.
* **XP by level gap:** most XP from enemies 2 levels above you (config: Best XP from enemies this many levels above you), no more for higher; lower enemies give less, down to 30% at 10 levels below.
* **Resets** cost 3x as much, 6x in Hardmode. Keystone caps: Hair Trigger +7%, Suppressing Fire 8%, Hunter's Mark +4%; Point Blank works within 14 tiles.
* **Multiplayer level sync** (server config, on by default): a character above the world level cap plays at the cap (stats scaled down, no Ascension, no XP) with a shackle icon by the XP bar, and rises as the cap rises. Off: high levels ignore caps.
* **Test command** (single player): `/rpgtest world` marks every boss up to Moon Lord beaten; `/rpgtest build <name>` makes the character a level 80 copy of a deck build; `/rpgtest list` lists builds.

## Install

The mod needs tModLoader for Terraria 1.4.4. **[Download RPGLeveling.tmod](release/RPGLeveling.tmod?raw=1)** (the ready-built mod file).

**Where the Mods folder is**

| System | Mods folder |
|---|---|
| Windows | `Documents\My Games\Terraria\tModLoader\Mods` |
| Linux (and Steam Deck) | `~/.local/share/Terraria/tModLoader/Mods` |
| macOS | `~/Library/Application Support/Terraria/tModLoader/Mods` |

The easiest way on any system: start tModLoader, open **Workshop > Manage Mods** and click **Open Mods Folder**. On Linux the `.local` folder is hidden, so press Ctrl+H in your file manager to see it. On macOS, in Finder press Cmd+Shift+G and paste the path, since the Library folder is hidden too.

**Quick way (the ready-built file), same on every system**
1. Close tModLoader.
2. Copy `RPGLeveling.tmod` into your Mods folder (table above).
3. Start tModLoader, open **Workshop > Manage Mods**, enable **RPG Leveling**, and click **Reload Mods**.

**From source (if the quick way says the mod was built for a different tModLoader version)**
1. Put this repo's files in a folder called `RPGLeveling` inside the `ModSources` folder, which sits next to `Mods`, so you get `ModSources/RPGLeveling/build.txt`. You can download the repo as a zip from GitHub (**Code > Download ZIP**) and rename the unzipped folder, or clone it:
   * Windows: `git clone https://github.com/OnlineID463/RPG-LEVELING "%USERPROFILE%\Documents\My Games\Terraria\tModLoader\ModSources\RPGLeveling"`
   * Linux: `git clone https://github.com/OnlineID463/RPG-LEVELING ~/.local/share/Terraria/tModLoader/ModSources/RPGLeveling`
   * macOS: `git clone https://github.com/OnlineID463/RPG-LEVELING ~/Library/Application\ Support/Terraria/tModLoader/ModSources/RPGLeveling`
2. In tModLoader open **Workshop > Develop Mods**, find RPG Leveling and click **Build + Reload**. Building needs the .NET 8 SDK, which tModLoader offers to install the first time if it's missing.

Press **K** (rebindable in Controls) to open the leveling menu, with Stats and Proficiency tabs. A Ascension tab appears once you earn your first Ascension point after level 80. To socket gems, right-click a **Tinkerer's Workshop**. Gems drop from the start, but socketing only unlocks once the Goblin Army is defeated (config), so early gear stays modest; Treasure Bag gear still arrives pre-socketed and its gem works. The menu uses a dark wood and gold style, with Terraria's own item sprites as icons (Life Crystal for Vitality, Hermes Boots for Agility, an Uzi for Guns...). Reset costs show in coin colours. Descriptions too long for their card pan to the end, pause, and start again.

## Levels

* XP comes from kills and fishing. Everyone near a kill, or who hit the enemy, gets the full XP.
* **Levelling up fully restores your life and mana.**
* **Each level takes more kills than the last.** A level needs about (4 + 1.8 x level) kills of ordinary enemies at your own level. Higher-level enemies give more XP, but the XP needed grows faster, so level 60 takes about 20 times as many kills as level 1. Enemies with more health than usual for their level count for up to 3 kills.
* A boss at its own level gives 60% of a level (the Twins split it; Eater of Worlds pays on its last segment).

| Level | XP per same-level kill | XP to next level | Kills |
|---|---|---|---|
| 1 | 10 | 68 | 7 |
| 10 | 32 | 759 | 24 |
| 20 | 64 | 2,752 | 43 |
| 30 | 103 | 6,398 | 62 |
| 40 | 148 | 12,001 | 81 |
| 50 | 198 | 19,825 | 100 |
| 60 | 253 | 30,105 | 119 |
| 79 | 369 | 57,155 | 155 |

Config: Kills per level (base 5, growth 1.9), Boss XP (% of a level, 60), XP multiplier. The curve is slightly steeper than before to allow for mining and Angler XP.

**Other XP sources**
* **Mining:** each naturally placed ore or gem block gives ore value x 3 XP (Copper 3, Iron 4.5, Silver 6, Gold 9, Amethyst 6, Sapphire 9, Ruby 12, Diamond 15, Meteorite 12, Demonite/Crimtane 15, Hellstone 21, Cobalt 27, Mythril 33, Adamantite 42, Chlorophyte 54, Luminite 75; pairs like Tin/Lead/Palladium match). Full XP while 10+ levels below your level cap, falling to 10% at the cap. Ore you placed yourself gives nothing. Config: Enable mining XP, XP per ore value (3), levels below cap for full XP (10), minimum % at cap (10).
* **Invasions and events** (Goblin Army, Frost Legion, Pirates, Martian Madness, Old One's Army, Pumpkin Moon, Frost Moon, Solar Eclipse): event enemies give no XP when killed and spawn at the event's level. Finishing the event gives everyone who helped kill at least 10 event enemies 60% of a level at the event's level, like a boss (less if you are well above it). Moons pay at dawn by wave reached (15 / 20 = full). Old One's Army must be won. Each event boss killed during it (Pumpking, Ice Queen, Flying Dutchman, Mothron, Betsy...) adds 5%, up to +25%. Event levels: Goblin Army 16 (34 in Hardmode), Old One's Army 22 / 46 / 68, Frost Legion 34, Pirates 38, Solar Eclipse 44 (58 after Plantera), Pumpkin Moon 60, Martian Madness 66, Frost Moon 68. All in the config.
* **Angler quests:** 25% of your current level per quest (config). Counts toward Ascension at level 80.
* A green "+X XP" number pops up over you on every gain (client config Show XP pop-ups), and a small ornate XP bar with your level sits in the bottom-right corner.
* **Stasis gem:** while one is socketed in gear you use, you gain no XP at all (overrides Insight).
* Max level **80**, 2 stat points per level (158 by level 80; characters from older versions get one free stat reset to re-spend them). Each boss milestone raises the level cap and the max points per stat:

| Milestone | Level cap | Max points per stat |
|---|---|---|
| Start | 10 | 5 |
| Eye of Cthulhu | 16 | 10 |
| Eater of Worlds / Brain of Cthulhu | 22 | 15 |
| Skeletron | 30 | 20 |
| Wall of Flesh | 40 | 25 |
| Any mechanical boss | 48 | 30 |
| All mechanical bosses | 56 | 35 |
| Plantera | 64 | 40 |
| Golem | 72 | 45 |
| Lunatic Cultist | 80 | 50 |
| Moon Lord | 80 | 55 |

At the cap, XP banks up to one level, so the next boss kill pays out straight away. Killing enemies far below your level (more than 5 levels) gives 10% less XP per extra level.

## Stats (2 points per level)

| Stat | Per point | Playstyle |
|---|---|---|
| Vitality | +5 max life, +0.5 regen per 10 pts | everyone, tanks |
| Strength | +1% melee dmg, +1% knockback, +2% true melee dmg | swords that hit directly |
| Finesse | +1% melee dmg, +0.75% melee speed, +0.5% melee crit | yoyos, spears, flails, boomerangs |
| Dexterity | +1.5% ranged dmg, +0.5% ranged crit | bows, guns, launchers |
| Deftness (throwing) | +2% dmg, +1% crit with thrown weapons | knives, shuriken, javelins, grenades |
| Intelligence | +1.5% magic dmg, +2 max mana | mages |
| Wisdom | +0.5 mana regen, -0.3% mana cost, +0.5% magic crit | sustained casting |
| Spirit | +1.5% summon dmg, +1 minion slot per 20 pts | minion summoners |
| Command | +1% whip speed, +1% whip range, +1% summon dmg, +1 sentry per 15 pts | whips, sentries |
| Endurance | +0.5 defense, +0.3% damage reduction, enemies target you more | tanks |
| Agility | +0.5% move speed, +0.5% attack speed, +0.1% dodge | everyone |
| Devotion | +1.5% healing received, +8 enmity (enemy attention); allies within 50 tiles get +0.2% damage reduction per point | support |

## Ascension (after level 80)

XP after 80 fills a second bar, much slower than levels. Every XP source counts (kills, bosses, mining, Angler quests, event rewards). The first Ascension point costs two max-level level-ups (about 315 same-level kills) and each point after costs 15% more than the first: the 10th about 740 kills, the 20th about 1,210. The Ascension tab appears in the menu after your first point. Ascension points count double in respec costs. Max 25 per stat. (Config: Ascension point cost 2, Ascension cost growth 15%.)

| Ascension | Per point |
|---|---|
| Crit Damage | +2% critical hit damage |
| Boss Slayer | +1% damage to bosses |
| Lifesteal | heal 0.1% of damage dealt |
| Armor Pen. | +1 armor penetration |
| Dodge | +0.2% dodge chance |
| Mana Efficiency | -0.5% mana cost |
| Ammo Saving | +1% chance not to use ammo |
| Luck | +0.01 luck |
| Aptitude | +0.5 AP, past the level cap (max 10 points = +5 AP) |

## Abilities (Abilities tab)

Passive abilities you unlock through your own play and equip in the Abilities tab of the menu (K). 59 in all, including one Class ability per stat; many others also need points in a related stat. **Loadouts:** each character has 4 ability loadouts (buttons 1 to 4 at the top of the tab, or the **Next Ability Loadout** key, L by default). Loadout 1 is open from the start; 2 opens at level 11, 3 at level 33 and 4 at level 55 (config). The lit one is what you're wearing, and equipping or removing an ability changes it. Switching follows the normal rules (unlocked, enough AP and slots, not during a boss fight); anything that doesn't fit is left out and named in chat. Locked abilities are shaded with a padlock over their icon and their unlock requirements in amber; the **Unlocked only** button hides them. Filter buttons above the list (All, Offense, Defense, Support, Mobility, Utility, Mining, Fishing, Building, Class, Events) narrow it down: pick one or more, and an ability shows if it fits any of them (many fit several, e.g. Guardian Aura is Defense, Support and Class).

* **AP (Kingdom Hearts style):** each ability costs Ability Points. You have 1 AP, rising evenly to 17 at level 70, about one more every 4.4 levels (levels 5, 9, 14, 18, 22, 27, 31, 35, 40, 44, 49, 53, 57, 62, 66, 70). The Aptitude Ascension stat adds 0.5 AP per point past that cap; only whole AP can be spent, so a half waits for the next point. Strong abilities cost 4 to 6 AP so no build can stack all of them. Config: AbilityBaseAP, AbilityLevelsPerAP.
* **Slots open one by one:** level 5, level 20, after the Wall of Flesh, after Plantera, level 80 (5 max).
* **No swapping in boss fights:** abilities can be changed any time, even mid-fight, except while a boss is alive.
* **Hidden until Hardmode:** Scan+, Riptide, Air Step, Deep Delver, Plunder, Harvest Moon, Frostbite, Eternia Ward, Sunspot and Long Arms can only be earned in Hardmode, so they are left out of the list before then.
* **Unlocks are per player.** Kill, boss and event credit goes to everyone who took part (hit the enemy or was within XP share range), not only the player with the last hit. Mining, fishing, potions and similar count only your own actions.
* **Scan** shows a panel at the top of the screen, beside the hotbar, with the enemy's portrait, level and life bar. It moves right while your inventory is open. Hover the panel and click the small move icon in its top-right corner to drag it anywhere; click it again to lock it, or right-click it to put the panel back. The position is saved per character. Scan+ adds the enemy's defense and contact damage. An enemy 20 or more levels above you shows its level as a red **Lv ???** (client config: Scan hides levels this far above you); a grey **Lv ?** means its level hasn't reached you from the server yet.
* **Multiplayer Scan:** a player you hit in PvP shows in the Scan panel marked **Enemy** (it drops off 10 s after your last hit). With **Show party Scan** on (client config), up to 3 of your closest party members who would be on screen at the widest zoom show as smaller panels on the left, under the buffs, moving down while your inventory is open. Click a party member's portrait to open a read-only **snapshot** of their whole character panel as it was at that moment: Stats, Proficiency webs, Abilities, Banners and Overview. Nothing can be spent or changed; **Back to mine** or closing the menu returns to your own. The ribbon at the top of the character panel shows whose panel it is.

| Ability | Type | AP | Effect | Unlock |
|---|---|---|---|---|
| Scan | Combat | 1 | Shows the portrait, level and life bar of the enemy you're fighting | Reach level 5 |
| Bloodrush | Combat | 4 | Your kills heal 0.8% of max life (once a second) | Kill 1,000 enemies + Devotion 10 + defeat the Eater of Worlds or Brain of Cthulhu 10 times |
| Coup de Grace | Combat | 3 | +8% damage to enemies below 15% life | Finish 500 enemies with a critical hit |
| Last Stand | Combat | 3 | +6% damage while below 20% life | Beat a boss while below 20% life |
| Aerial Ace | Combat | 2 | +5% damage while in the air | Kill 300 enemies while airborne + Agility 10 |
| Battle Trance | Combat | 4 | 10 kills within 10 seconds gives +6% attack speed for 6 seconds | Defeat the Goblin Army + Agility 15 |
| Bounty Hunter | Combat | 2 | +25% XP from Elite enemies and +15% XP from bosses | Kill 25 Elite enemies |
| Giant Slayer | Combat | 3 | +6% damage to enemies 5 or more levels above you | Beat 5 bosses while 5+ levels below them |
| Opening Strike | Combat | 4 | +12% damage on your first hit against an enemy at full life | Kill 2,000 enemies |
| Scan+ | Combat | 2 | Scan also shows the enemy's defense and contact damage | Defeat Martian Madness |
| Heavy Blows | Class | 2 | +15% melee knockback and +3% true melee damage | Strength 20 |
| Momentum | Class | 2 | +5% melee speed while moving | Finesse 20 |
| Steady Aim | Class | 2 | +4% ranged damage while standing still | Dexterity 20 |
| Quick Hands | Class | 2 | +6% throwing speed | Deftness 20 |
| Arcane Focus | Class | 2 | +4% magic damage while above 50% mana | Intelligence 20 |
| Meditation | Class | 2 | +20% mana regeneration while not attacking | Wisdom 15 |
| Pack Leader | Class | 2 | +4% minion damage | Spirit 20 |
| Drill Sergeant | Class | 2 | +10% whip range | Command 20 |
| Guardian Aura | Class | 3 | You and allies within 30 tiles get +2 defense | Devotion 20 |
| Guts | Defense | 6 | A hit that would kill you leaves you on 1 life instead, with Cross Necklace invincibility (doubled if you have it); once every 5 minutes | Reach level 40 + Endurance 20 + Vitality 15 |
| Lifeline | Defense | 5 | Dropping to 20% life drinks your best healing potion automatically, even with Potion Sickness (30 s cooldown). Hardmode | Level 45 + Vitality 20 + take part in a Plantera kill |
| Rebound | Defense | 3 | Dropping below 25% life regenerates 4 life a second for 4 seconds (90 second cooldown) | Take 300 hits while below 25% life + Vitality 15 |
| Steadfast | Defense | 1 | Immune to knockback while standing still | Endurance 10 |
| Antidote | Defense | 2 | Debuffs on you wear off 20% faster | Be hit by 300 debuffs + Devotion 10 |
| Thick Skin | Defense | 2 | +3 defense | Vitality 10 + Endurance 5 |
| Iron Stomach | Defense | 2 | Potion sickness lasts 5 seconds less | Drink 100 healing potions + Vitality 8 |
| Lava Wader | Defense | 2 | 2 seconds of lava immunity (recharges out of lava) | Kill 300 enemies in the Underworld + Endurance 12 |
| Deep Breath | Defense | 1 | +30% breath underwater | Spend 10 minutes underwater + Vitality 5 |
| Riptide | Defense | 3 | In water: +20% movement speed and +4% damage | Kill 50 Sharks + Agility 12 + Take part in a Duke Fishron kill |
| Sprinter | Movement | 2 | Reach top running speed 50% faster | Agility 15 |
| Air Step | Movement | 5 | One extra mid-air jump, or +20% flight time while wearing wings | Agility 25 + Take part in a Queen Slime kill |
| Safe Landing | Movement | 1 | No fall damage from falls under 35 tiles | Take fall damage 50 times + Agility 8 |
| Wayfinder | Movement | 1 | Magic Mirrors and Recall potions work 30% faster | Use a mirror or Recall potion 100 times |
| Ore Sense | Mining | 1 | Ore and gems within 8 tiles sparkle | Mine 500 ore or gems |
| Prospector | Mining | 2 | 6% chance for an extra ore when you mine ore | Mine 3,000 ore or gems |
| Gem Finder | Mining | 2 | 10% chance for an extra gem when you mine gems | Mine 200 gems |
| Excavator | Mining | 2 | +10% mining speed | Mine 10,000 blocks + Strength 10 |
| Deep Delver | Mining | 2 | +5% mining XP and Ore Sense reaches twice as far | Mine 500 Hardmode ore |
| Patient Angler | Fishing | 1 | +6 fishing power | Catch 200 fish |
| Crate Hunter | Fishing | 2 | +5% chance to fish up a crate | Open 50 fishing crates |
| Quest Board | Fishing | 1 | Tells you today's quest fish and where it's caught | Finish 10 Angler quests |
| Master Angler | Fishing | 4 | 8% chance to catch double | Finish 50 Angler quests |
| Lava Line | Fishing | 3 | You can fish in lava | Catch 10 things from lava |
| Magnet Hands | Utility | 1 | +30% item pickup range | Reach level 10 |
| Herbalist | Utility | 1 | 20% chance for an extra herb when harvesting | Harvest 300 herbs + Devotion 5 |
| Night Owl | Utility | 1 | A soft light around you at night | Kill 500 enemies at night |
| Builder | Utility | 1 | +2 block placement range | Place 1,000 blocks |
| Swift Builder | Utility | 1 | Place blocks 25% faster | Place 5,000 blocks |
| Plasterer | Utility | 1 | Place walls 50% faster | Place 2,000 walls |
| Thrifty Builder | Utility | 2 | 10% chance not to use up a block or wall you place | Place 25,000 blocks + Place 10,000 walls |
| Long Arms | Utility | 2 | +2 more block placement range (stacks with Builder) | Place 50,000 blocks (Hardmode) |
| Bargain Hunter | Utility | 2 | Shop prices 5% lower | Spend 50 gold in shops |
| Lucky Find | Utility | 2 | +0.05 luck | Open 25 Gold Chests |
| Thrifty Brewer | Utility | 1 | Buff potions last 15% longer | Drink 200 buff potions |
| Hearty Meals | Utility | 1 | Well Fed lasts 30% longer | Eat 50 foods |
| Bard | Utility | 3 | Playing an instrument rolls a random song buff (30 s) for you and players within 50 tiles; 12 s cooldown per instrument. Bell: Shine/Lifeforce/Ironskin. Ivy: Titan/Regeneration/Water Walking. Rain Song: Thorns/Wrath/Swiftness. Stellar Tune: Rage/Endurance/Battle. The Axe: Thorns/Titan/Wrath. Drum Set: Heartreach/Gravitation/Featherfall for 3 min, 30 s cooldown. Harp and Magical Harp roll from 10 weighted buffs (Magical Harp leans a little more to strong ones) and heal the party 30 / 45 HP on use, every 40 s; each Magical Harp crit brings that heal back 5 s sooner. Hits with Magical Harp, The Axe or Stellar Tune have a 10% (40% on crit) chance to replay the song early, 8 s cooldown | Play instruments 200 times + Devotion 10 |
| Plunder | Events | 3 | +8% coins from enemies | Defeat the Pirate Invasion + Take part in a Flying Dutchman kill |
| Harvest Moon | Events | 3 | +5% damage at night | Reach wave 15 of the Pumpkin Moon |
| Frostbite | Events | 3 | Hits have a 6% chance to inflict Frostburn | Reach wave 15 of the Frost Moon |
| Eternia Ward | Events | 2 | Sentries deal 5% more damage | Win the Old One's Army at tier 3 + Command 15 |
| Sunspot | Events | 3 | +3% critical strike chance during the day | Kill 3 Mothrons |

## Overview tab

The Overview tab of the menu shows your totals with your current gear, held weapon and buffs: max life, life regen, defense and how much it blocks per hit, damage reduction, dodge, healing received, lifesteal, movement and run speed, luck, breath; for the held weapon its damage, crit chance, crit damage, attacks per second, knockback and armor penetration; max mana, mana cost, minion and sentry slots; and damage, crit and attack speed for each damage type, plus boss damage and whip range.

## Socket gems (21 types, tiers I to X)

Taking a gem out of a socket costs 10 silver x tier squared (tier I 10s, tier V 2g 50s, tier X 10g; config Gem removal cost %, 0 = free). Stasis is free to remove. Stasis is a single-tier gem that never drops: craft it at a Work Bench from 1 Amethyst and 20 Stone Blocks. Gear that comes out of a boss Treasure Bag (Expert and Master) arrives with a random gem already in its first socket, rolled with the drop weights from the gems that fit it (config: Treasure Bag gear comes socketed). The gem can be taken out at a Tinkerer's Workshop.

Gems go into sockets on your gear. Right-click a **Tinkerer's Workshop** to open the Socketing window.

Every weapon, armor piece and accessory starts with **1 socket** and can be opened up to **3**, one item at a time:

| Opens | Item | Recipe (at a Demon or Crimson Altar) |
|---|---|---|
| Socket 2 | **Socket Chisel** | 8 Demonite/Crimtane Bars, 6 Shadow Scales/Tissue Samples, 3 Fallen Stars |
| Socket 3 | **Runed Socket Chisel** (after Plantera) | 10 Chlorophyte Bars, 10 Ectoplasm, 5 Souls of Might, 5 Souls of Sight, 5 Souls of Fright, 1 Life Fruit |

To use one, hold it in the Socketing window and left-click any socket on the item. A gem already in that socket stays. Each gem only fits certain gear (config: Gems only fit some gear): weapon gems on weapons, tools and accessories, armor gems on armor and accessories, and a few on accessories only (see What's new). One gem of each type per item. Weapon gems work while the weapon is held. Totals from all your gems are capped so stacking can't break the game.

| Gem | Fits | Tier I | Tier X | Cap (all gems) |
|---|---|---|---|---|
| Precision (crit chance) | Weapons | +1% | +12% | 30% |
| Ferocity (crit damage) | Weapons | +5% | +50% | 75% |
| Edge (flat damage) | Weapons | +1 | +30 | 60 |
| Might (% damage) | Weapons, accessories | +1% | +15% | 30% |
| Resilience (damage reduction) | Armor | +1% | +10% | 25% |
| Fortitude (defense) | Armor | +1 | +20 | 40 |
| Haste (attack speed) | Weapons, accessories | +1% | +10% | 25% |
| Swiftness (move speed) | Armor, accessories | +2% | +20% | 40% |
| Vigor (max life) | Armor, accessories | +10 | +150 | 200 |
| Arcana (max mana) | Armor, accessories | +5 | +60 | 100 |
| Renewal (life regen) | Armor, accessories | +0.5/s | +6/s | 12/s |
| Thirst (lifesteal, weak) | Weapons | 0.3% | 3% | 5%, max 12 HP/s |
| Mending (healing received, not potions) | Armor, accessories | +2% | +25% | 40% |
| Brambles (thorns) | Armor | 5% | 50% | 100% |
| Insight (experience from kills and mining) | Accessories | +2% | +20% | 40% |
| Stasis (no experience at all) | All gear | one tier only | | |

**Crafting gems (Hardmode):** at a Mythril or Orichalcum Anvil, each gem can be crafted at **tier VI** (config: Crafted gem tier) from a Large Gem, the ingredients of the matching potion, and souls. Rarer gems (lower drop weight) cost rarer souls.

| Gem | Large Gem | Potion materials | Souls |
|---|---|---|---|
| Precision | Amber | 5 Deathweed (Rage), 3 Lenses | 10 Sight, 5 Night |
| Ferocity | Amber | 5 Fireblossom, 3 Deathweed | 10 Might, 5 Night |
| Edge | Diamond | 5 Shiverthorn, 10 Bone (Titan) | 4 Light, 4 Night, 5 Flight |
| Might | Ruby | 5 Deathweed, 3 Fireblossom (Wrath), 5 Shadow Scales/Tissue Samples | 10 Fright, 5 Night |
| Resilience | Sapphire | 5 Blinkroot (Endurance), 10 Obsidian | 10 Flight, 5 Night |
| Fortitude | Topaz | 10 Iron/Lead Ore, 5 Daybloom (Ironskin) | 5 Light, 5 Night |
| Haste | Topaz | 5 Ale, 3 Shiverthorn | 10 Flight, 5 Night |
| Swiftness | Emerald | 5 Blinkroot, 10 Cactus (Swiftness) | 5 Light, 5 Night |
| Vigor | Ruby | 3 Moonglow, 3 Shiverthorn, 3 Waterleaf (Lifeforce) | 5 Light, 5 Night |
| Arcana | Amethyst | 5 Moonglow, 5 Fallen Stars (Mana) | 5 Light, 5 Night |
| Renewal | Emerald | 5 Daybloom, 5 Mushrooms (Regeneration) | 4 Light, 4 Night, 5 Flight |
| Thirst | Amethyst | 5 Deathweed, 10 Rotten Chunks/Vertebrae | 5 Might, 5 Sight, 5 Fright |
| Mending | Emerald | 5 Daybloom (Heartreach), 5 Bottled Honey | 4 Light, 4 Night, 5 Flight |
| Brambles | Diamond | 10 Cactus, 5 Stingers, 3 Deathweed (Thorns) | 4 Light, 4 Night, 5 Flight |
| Insight | Sapphire | 3 Books, 5 Fallen Stars, 3 Moonglow | 10 Flight, 5 Night |

**Getting gems:** any enemy can drop one (1.5% + a little per mob level), bosses always drop 1 (2 in Hardmode). The tier that drops follows the enemy's level, but never reaches the top tier you can craft.

**Which gem drops:** each gem type has a drop weight (Settings > Mod Configuration > Gem drop weights). The chance of a given gem is its weight divided by the total (116 by default). The overall drop chance stays the same.

| Gem | Weight | Share |
|---|---|---|
| Vigor (max life) | 14 | 12.1% |
| Fortitude (defense) | 12 | 10.3% |
| Swiftness (move speed) | 12 | 10.3% |
| Arcana (max mana) | 12 | 10.3% |
| Renewal (life regen) | 10 | 8.6% |
| Brambles (thorns) | 10 | 8.6% |
| Edge (flat damage) | 8 | 6.9% |
| Mending (healing received) | 8 | 6.9% |
| Haste (attack speed) | 7 | 6.0% |
| Resilience (damage reduction) | 6 | 5.2% |
| Precision (crit chance) | 4 | 3.4% |
| Ferocity (crit damage) | 4 | 3.4% |
| Might (% damage) | 4 | 3.4% |
| Thirst (lifesteal) | 3 | 2.6% |
| Insight (experience) | 2 | 1.7% |

**Upgrading:** 2 gems of the same type and tier + materials at a Work Bench make the next tier:

| Make tier | Materials | Needs |
|---|---|---|
| II | 3 Fallen Stars, 10 Gel | start |
| III | 5 Gold/Platinum Bars, 5 Fallen Stars | start |
| IV | 8 Demonite/Crimtane Bars | Eye of Cthulhu or evil boss |
| V | 20 Bones, 5 Hellstone Bars | Skeletron |
| VI | 6 Souls of Light, 6 Souls of Night | Wall of Flesh |
| VII | 6 Hallowed Bars, 3 each Soul of Might/Sight/Fright | all mechanical bosses |
| VIII | 8 Ectoplasm, 4 Chlorophyte Bars | Plantera |
| IX | 6 Beetle Husks | Golem |
| X | 6 Luminite Bars | Moon Lord |

## Mob levels

Enemy levels are not shown over enemies. Use the Scan ability (unlocked at level 5) to see an enemy's level: its name turns orange 4+ levels above you, red 10+ above, grey far below. Without Scan equipped, enemy and boss health is hidden too: no health bars under enemies, no boss bar, and no life numbers when you hover an enemy. The game's big boss bar at the bottom of the screen is hidden for everyone, Scan or not, so Scan's panel is the only boss life display (config: Hide the game's boss life bars).

**At night**, enemies on the surface and in the sky roll 3 levels higher than the daytime range (Forest 1–3 becomes 4–6); underground is unaffected (config: Night extra levels). During a **Blood Moon** the top of that night range goes up 2 more (Forest becomes 4–8; config: Blood Moon extra levels), and the biome banner says Blood Moon. Every enemy gets a random level from its biome's range, so one area mixes easier and tougher enemies (each min and max is in the config). Each level adds 1.5% health and 0.8% damage. When you enter a new biome, a small banner at the top of the screen shows its name and enemy level range, coloured by how it compares to your level (client config: Biome banner). Enemy levels and health are hidden unless you have the Scan ability equipped. Scan shows them in a panel at the bottom left, with the name coloured by the gap: white is about your level, orange is 4+ above you, red is 10+ above you, grey is well below.

| Biome | Pre-Hardmode | Hardmode |
|---|---|---|
| Forest | 1–3 | 32–36 |
| Desert | 5–8 | 36–40 |
| Snow | 6–9 | 38–42 |
| Ocean | 6–9 | 36–40 |
| Sky | 8–11 | 38–42 |
| Underground | 8–11 | 40–44 |
| Caverns | 12–15 | 42–47 |
| Glowing Mushroom | 12–15 | 44–48 |
| Corruption / Crimson | 14–18 | 46–51 |
| Hallow | - | 46–51 |
| Jungle | 16–20 | 50–55 |
| Underground Jungle | 19–24 | 54–60 |
| Dungeon | 24–29 | 60–66 |
| Underworld | 26–31 | 50–55 |
| Jungle Temple | - | 64–70 |
| Lunar Pillars | - | 74–80 |

**Elite enemies:** 2% of normal enemies spawn as Elites (gold glow, 15% bigger, +3 levels, 2.5x health, +25% damage, "Elite" in their name). They give 3x XP and always drop a gem one tier better than usual (config: Elite chance, extra levels, health, damage and XP multipliers).

**Dying** costs 5% of the XP your current level needs, never taking you below the start of the level (at level 80 it comes from Ascension progress). Config: XP lost on death %.

**Underleveled?** An enemy (or boss) 1 to 5 levels above you deals 2% more damage per level, so +10% at a 5-level gap. Every level past 5 adds another 5% (up to +200%). You also deal 3% less damage per level of gap (up to -75%). A boss 10 levels above you hits 35% harder (10% + 25%) and takes 30% less damage.

## Boss levels (= recommended player level)

| Boss | Level | | Boss | Level |
|---|---|---|---|---|
| King Slime | 8 | | Queen Slime | 36 |
| Eye of Cthulhu | 10 | | The Destroyer | 40 |
| Eater of Worlds / Brain of Cthulhu | 15 | | The Twins | 43 |
| Queen Bee | 20 | | Skeletron Prime | 46 |
| Deerclops | 22 | | Plantera | 54 |
| Skeletron | 24 | | Golem | 62 |
| Wall of Flesh | 30 | | Duke Fishron | 66 |
| | | | Empress of Light | 70 |
| | | | Lunatic Cultist | 72 |
| | | | Moon Lord | 80 |

Vanilla bosses also get +10% health and +10% damage on top of level scaling, and their health gains only half as much per level as other enemies (Eye of Cthulhu about 1.2x its normal health, Moon Lord about 1.8x) (config: Boss health bonus %, Boss damage bonus %), so they stay beatable unsocketed but socketed gear makes them clearly easier. Modded bosses spawn at the current level cap. Boss parts (EoW segments, Skeletron hands, Prime arms, Golem fists, Moon Lord eyes...) share the boss's level.

## Weapon proficiency (skill webs)

**Moving around the web:** drag the web with the mouse to pan it, and use the **+** and **-** buttons in its top-right corner to zoom in and out. **Reset view** fits the whole web back in the box. A drag never ranks up the node it started on.

Landing hits on enemies with a weapon type trains that type. XP depends on the weapon's speed, not its damage: slow weapons earn more per hit, fast ones less, so every weapon trains at about the same rate (see What's new in 0.2.15). Damage over time, target dummies and statue mobs give none. Each proficiency level is one point for that type's web, and each rank costs 1 point. Every node has 5 ranks.

**Tiers:** each row of a web is a tier with a player level requirement, on top of needing 3 ranks in the linked node(s) below (the Guard core instead needs one of its two links at the full 5 ranks): row 2 needs level 15, row 3 level 30, row 4 level 45, row 5 (keystones) level 60, row 6 (capstones) level 75 (config: Proficiency tier N level). Each open tier also opens a share of the web's points: a weapon web holds 10 points at tier 1, then 19, 28, 37, 46 and all 55 at level 75; Mining and Fishing (4 tiers) hold 8, 15, 23 and all 30 at level 45. A web at its cap earns no XP until your level opens the next tier.

**Point cap:** a web can earn at most 55 points (11 full nodes). That is exactly enough to max one capstone and every node on the way to it, so no web can ever be filled. **Only one capstone per web:** putting a rank in one locks the other until you reset the web. Both are config options.

Every weapon type has a web of 16 nodes that grows out from one starting node into three areas:

* **Fury** (left): raw damage.
* **Guard** (middle): defense and sustain.
* **Tempo** (right): speed and crit.

Each area ends in a **keystone**, and every weapon type has its own three keystones built around how that weapon plays (Berserker exists only on Melee):

| Weapon | Fury keystone | Guard keystone | Tempo keystone |
|---|---|---|---|
| Melee | **Berserker**: +2% melee damage below 30% life, up to 3x near death | **Composure**: up to +1.5% melee damage above 75% life, x1.5 at full life | **Riposte**: +4% melee crit chance for 4s after a dodge |
| Whips | **Flay Alive**: +3% whip damage to enemies below 50% life | **Ringmaster**: +1% damage reduction while you have a minion out (summon weapon held) | **Rally Cry**: whip hits give your minions +3% damage for 3s |
| Guns | **Point Blank**: +3% gun damage to enemies within 10 tiles | **Suppressing Fire**: enemies you shoot deal 2% less damage to you for 2s | **Hair Trigger**: each shot in a row adds +0.6% fire rate, up to 5 stacks |
| Bows | **Long Shot**: +3% bow damage to enemies over 30 tiles away | **Keep Your Distance**: +2% damage reduction while no enemy is within 10 tiles | **Hunter's Mark**: +0.6% bow damage per hit in a row on the same enemy, up to 5 |
| Throwing | **Assassinate**: +5% throwing damage to enemies above 90% life | **Vengeful Toss**: +4% throwing damage for 3s after you are hit | **Strike and Fade**: +2% throwing damage while moving fast |
| Magic | **Full Reservoir**: up to +3% magic damage, scaling with how full your mana is | **Aegis of Mind**: +1.5% damage reduction while above 50% mana | **Chain Casting**: each cast in a row cuts mana cost by 0.6%, up to 5 stacks |
| Minions | **Alpha Bond**: +2% minion damage per unused minion slot (up to 5) | **Protective Pack**: +0.2% damage reduction per active minion (up to 5) (summon weapon held) | **Swarm Tactics**: +0.6% minion damage per active minion (up to 10) |

**Minions and sentries never die in Terraria**, so the defensive bonuses that count minions or sentries (Ringmaster, Protective Pack, Bulwark, Entrenched) only work while you hold a summon weapon or whip. Otherwise any build could summon one minion for free, permanent defense.

| Sentries | **Killzone**: +3% sentry damage to enemies within 15 tiles of you | **Decoy**: enemies near your sentries deal 3% less damage to you | **Overclock**: +4% sentry damage for 5s after you place a sentry |

Values in this table are per rank (x5 at max rank).

Ordinary nodes open once **any** linked node above has 3 ranks, so the Guard links can be reached from two areas. Nodes marked ★ need 3 ranks in **every** linked node, often from two different areas (like Cyberpunk's perks). Capstones give about double a normal node. Every node in a web gives a different effect.

```
                    [Start]
          /            |            \
     [Fury 1]      [Guard 1]       [Tempo 1]
      |     \       /     \       /      |
  [Fury 2] [Link L]         [Link R]  [Tempo 2]
      |          \         /              |
  [Fury 3]       ★[Guard core]         [Tempo 3]
      |  (+Link L)      |       (+Link R)  |
 ★[Fury key]    ★[Guard key]        ★[Tempo key]
          \        /        \        /
       ★[Capstone L]   or   ★[Capstone R]
```

Values are per rank (x5 at max rank).

### Melee

| Spot | Node | Effect per rank | Needs |
|---|---|---|---|
| Start | Melee Training | +1% melee damage |  |
| Fury 1 | Whetstone | +1 melee damage | Start |
| Guard 1 | Parry Stance | +0.5% damage reduction while holding a melee weapon | Start |
| Tempo 1 | Rapid Strikes | +1% melee speed | Start |
| Fury 2 | Crushing Blows | +1 armor penetration with melee | Fury 1 |
| Guard link L | Iron Skin | +1 defense while holding a melee weapon | Fury 1 or Guard 1 |
| Guard link R | Second Wind | +0.5 HP/s life regen while holding a melee weapon | Guard 1 or Tempo 1 |
| Tempo 2 | Killer Instinct | +1% melee crit chance | Tempo 1 |
| Fury 3 | Staggering Swings | +4% melee knockback | Fury 2 |
| ★ Guard core | Stout Heart | +5 max life while holding a melee weapon | both Guard links |
| Tempo 3 | Footwork | +2% move speed while holding a melee weapon | Tempo 2 |
| ★ Keystone (Fury) | Berserker | +2% melee damage below 30% life, up to 3x near death | Fury 3 and Guard link L |
| ★ Keystone (Guard) | Composure | up to +1.5% melee damage above 75% life, x1.5 at full life | Guard core |
| ★ Keystone (Tempo) | Riposte | +4% melee crit chance for 4s after a dodge | Tempo 3 and Guard link R |
| ★ Capstone L | Executioner | +6% melee crit damage | both Berserker and Composure; locks Capstone R |
| ★ Capstone R | Extended Reach | +6% melee weapon size | both Composure and Riposte; locks Capstone L |

### Whips

| Spot | Node | Effect per rank | Needs |
|---|---|---|---|
| Start | Whip Training | +1% whip damage |  |
| Fury 1 | Spiked Cord | +1 whip damage | Start |
| Guard 1 | Coiled Guard | +0.5% damage reduction while holding a whip | Start |
| Tempo 1 | Crack | +1.5% whip speed | Start |
| Fury 2 | Flesh Ripper | +1 armor penetration with whips | Fury 1 |
| Guard link L | Tough Hide | +1 defense while holding a whip | Fury 1 or Guard 1 |
| Guard link R | Handler | +1% summon damage | Guard 1 or Tempo 1 |
| Tempo 2 | Cruel Tip | +1% whip crit chance | Tempo 1 |
| Fury 3 | Knockdown | +5% whip knockback | Fury 2 |
| ★ Guard core | Taskmaster | +0.2 minion slots (whole slots only) | both Guard links |
| Tempo 3 | Whirling Step | +2% move speed while holding a whip | Tempo 2 |
| ★ Keystone (Fury) | Flay Alive | +3% whip damage to enemies below 50% life | Fury 3 and Guard link L |
| ★ Keystone (Guard) | Ringmaster | +1% damage reduction while you have a minion out (summon weapon held) | Guard core |
| ★ Keystone (Tempo) | Rally Cry | whip hits give your minions +3% damage for 3s | Tempo 3 and Guard link R |
| ★ Capstone L | Barbs | +6% whip crit damage | both Flay Alive and Ringmaster; locks Capstone R |
| ★ Capstone R | Far Lash | +6% whip range | both Ringmaster and Rally Cry; locks Capstone L |

### Guns

| Spot | Node | Effect per rank | Needs |
|---|---|---|---|
| Start | Gun Training | +1% gun damage |  |
| Fury 1 | Hot Loads | +1 damage per bullet | Start |
| Guard 1 | Ammo Discipline | 2% chance not to use ammo with guns | Start |
| Tempo 1 | Quickdraw | +1% gun fire rate | Start |
| Fury 2 | AP Rounds | +1 armor penetration with guns | Fury 1 |
| Guard link L | Ballistic Plate | +1 defense while holding a gun | Fury 1 or Guard 1 |
| Guard link R | Field Dressing | +0.5 HP/s life regen while holding a gun | Guard 1 or Tempo 1 |
| Tempo 2 | Marksman | +1% gun crit chance | Tempo 1 |
| Fury 3 | Stopping Power | +5% gun knockback | Fury 2 |
| ★ Guard core | Bulletproof Vest | +0.5% damage reduction while holding a gun | both Guard links |
| Tempo 3 | Run and Gun | +2% move speed while holding a gun | Tempo 2 |
| ★ Keystone (Fury) | Point Blank | +3% gun damage to enemies within 10 tiles | Fury 3 and Guard link L |
| ★ Keystone (Guard) | Suppressing Fire | enemies you shoot deal 2% less damage to you for 2s | Guard core |
| ★ Keystone (Tempo) | Hair Trigger | each shot in a row adds +0.6% fire rate, up to 5 stacks | Tempo 3 and Guard link R |
| ★ Capstone L | Hollow Points | +6% gun crit damage | both Point Blank and Suppressing Fire; locks Capstone R |
| ★ Capstone R | Muzzle Velocity | +6% bullet speed | both Suppressing Fire and Hair Trigger; locks Capstone L |

### Bows

| Spot | Node | Effect per rank | Needs |
|---|---|---|---|
| Start | Archery Training | +1% bow damage |  |
| Fury 1 | Broadheads | +1 damage per arrow | Start |
| Guard 1 | Arrow Recovery | 2% chance not to use arrows | Start |
| Tempo 1 | Draw Speed | +1% bow fire rate | Start |
| Fury 2 | Bodkin Arrows | +1 armor penetration with bows | Fury 1 |
| Guard link L | Leather Bracer | +1 defense while holding a bow | Fury 1 or Guard 1 |
| Guard link R | Campfire Calm | +0.5 HP/s life regen while holding a bow | Guard 1 or Tempo 1 |
| Tempo 2 | Eagle Eye | +1% bow crit chance | Tempo 1 |
| Fury 3 | Bowstring Snap | +5% bow knockback | Fury 2 |
| ★ Guard core | Ranger's Cloak | +0.5% damage reduction while holding a bow | both Guard links |
| Tempo 3 | Skirmisher | +2% move speed while holding a bow | Tempo 2 |
| ★ Keystone (Fury) | Long Shot | +3% bow damage to enemies over 30 tiles away | Fury 3 and Guard link L |
| ★ Keystone (Guard) | Keep Your Distance | +2% damage reduction while no enemy is within 10 tiles | Guard core |
| ★ Keystone (Tempo) | Hunter's Mark | +0.6% bow damage per hit in a row on the same enemy, up to 5 | Tempo 3 and Guard link R |
| ★ Capstone L | Heartseeker | +6% bow crit damage | both Long Shot and Keep Your Distance; locks Capstone R |
| ★ Capstone R | Taut String | +6% arrow speed | both Keep Your Distance and Hunter's Mark; locks Capstone L |

### Throwing

| Spot | Node | Effect per rank | Needs |
|---|---|---|---|
| Start | Throwing Training | +1% throwing damage |  |
| Fury 1 | Weighted | +1 throwing damage | Start |
| Guard 1 | Retrieval | 3% chance not to use up a thrown weapon | Start |
| Tempo 1 | Flick of the Wrist | +1% throwing speed | Start |
| Fury 2 | Hardened Steel | +1 armor penetration with thrown weapons | Fury 1 |
| Guard link L | Padded Jerkin | +1 defense while holding a thrown weapon | Fury 1 or Guard 1 |
| Guard link R | Catch Breath | +0.5 HP/s life regen while holding a thrown weapon | Guard 1 or Tempo 1 |
| Tempo 2 | Deadeye | +1% throwing crit chance | Tempo 1 |
| Fury 3 | Heavy Hand | +5% throwing knockback | Fury 2 |
| ★ Guard core | Braced | +0.5% damage reduction while holding a thrown weapon | both Guard links |
| Tempo 3 | Light Feet | +2% move speed while holding a thrown weapon | Tempo 2 |
| ★ Keystone (Fury) | Assassinate | +5% throwing damage to enemies above 90% life | Fury 3 and Guard link L |
| ★ Keystone (Guard) | Vengeful Toss | +4% throwing damage for 3s after you are hit | Guard core |
| ★ Keystone (Tempo) | Strike and Fade | +2% throwing damage while moving fast | Tempo 3 and Guard link R |
| ★ Capstone L | Vital Spots | +6% throwing crit damage | both Assassinate and Vengeful Toss; locks Capstone R |
| ★ Capstone R | Momentum | +6% flight speed of thrown weapons | both Vengeful Toss and Strike and Fade; locks Capstone L |

### Magic

| Spot | Node | Effect per rank | Needs |
|---|---|---|---|
| Start | Spell Training | +1% magic damage |  |
| Fury 1 | Potency | +1 magic damage | Start |
| Guard 1 | Efficiency | -1% mana cost while holding a magic weapon | Start |
| Tempo 1 | Quick Incantation | +1% casting speed | Start |
| Fury 2 | Piercing Hex | +1 armor penetration with magic | Fury 1 |
| Guard link L | Tranquility | +2 mana regeneration | Fury 1 or Guard 1 |
| Guard link R | Mana Shield | +0.5% damage reduction while holding a magic weapon | Guard 1 or Tempo 1 |
| Tempo 2 | Pinpoint | +1% magic crit chance | Tempo 1 |
| Fury 3 | Overload | +3% magic crit damage | Fury 2 |
| ★ Guard core | Meditation | +0.5 HP/s life regen while holding a magic weapon | both Guard links |
| Tempo 3 | Fleet Caster | +2% move speed while holding a magic weapon | Tempo 2 |
| ★ Keystone (Fury) | Full Reservoir | up to +3% magic damage, scaling with how full your mana is | Fury 3 and Guard link L |
| ★ Keystone (Guard) | Aegis of Mind | +1.5% damage reduction while above 50% mana | Guard core |
| ★ Keystone (Tempo) | Chain Casting | each cast in a row cuts mana cost by 0.6%, up to 5 stacks | Tempo 3 and Guard link R |
| ★ Capstone L | Wellspring | +6 max mana | both Full Reservoir and Aegis of Mind; locks Capstone R |
| ★ Capstone R | Spellweave Robes | +2 defense while holding a magic weapon | both Aegis of Mind and Chain Casting; locks Capstone L |

### Minions

| Spot | Node | Effect per rank | Needs |
|---|---|---|---|
| Start | Minion Training | +1% minion damage |  |
| Fury 1 | Sharp Fangs | +1 minion damage | Start |
| Guard 1 | Guardian Familiar | +1 defense | Start |
| Tempo 1 | Nimble Stride | +2% move speed | Start |
| Fury 2 | Rending Bites | +1 armor penetration for minions | Fury 1 |
| Guard link L | Huddle | +0.5% damage reduction | Fury 1 or Guard 1 |
| Guard link R | Soothing Presence | +0.5 HP/s life regen | Guard 1 or Tempo 1 |
| Tempo 2 | Deep Reserves | +3 max mana | Tempo 1 |
| Fury 3 | Pounce | +3% summon knockback | Fury 2 |
| ★ Guard core | Legion | +0.2 minion slots (whole slots only) | both Guard links |
| Tempo 3 | Soul Feast | heal 1 life when a minion kills an enemy | Tempo 2 |
| ★ Keystone (Fury) | Alpha Bond | +2% minion damage per unused minion slot (up to 5) | Fury 3 and Guard link L |
| ★ Keystone (Guard) | Protective Pack | +0.2% damage reduction per active minion (up to 5) (summon weapon held) | Guard core |
| ★ Keystone (Tempo) | Swarm Tactics | +0.6% minion damage per active minion (up to 10) | Tempo 3 and Guard link R |
| ★ Capstone L | Overseer | +2% summon damage | both Alpha Bond and Protective Pack; locks Capstone R |
| ★ Capstone R | Kindred Life | +10 max life | both Protective Pack and Swarm Tactics; locks Capstone L |

### Sentries

| Spot | Node | Effect per rank | Needs |
|---|---|---|---|
| Start | Sentry Training | +1% sentry damage |  |
| Fury 1 | Bigger Payload | +1 sentry damage | Start |
| Guard 1 | Bulwark | +0.4 defense per active sentry (up to 3) (summon weapon held) | Start |
| Tempo 1 | Mobile Engineer | +2% move speed | Start |
| Fury 2 | Armor Breaker | +1 armor penetration for sentries | Fury 1 |
| Guard link L | Entrenched | +0.4% damage reduction per active sentry (up to 3) (summon weapon held) | Fury 1 or Guard 1 |
| Guard link R | Repair Kit | +0.5 HP/s life regen | Guard 1 or Tempo 1 |
| Tempo 2 | Spare Battery | +3 max mana | Tempo 1 |
| Fury 3 | Impact Charges | +3% summon knockback | Fury 2 |
| ★ Guard core | Architect | +0.2 sentry slots (whole slots only) | both Guard links |
| Tempo 3 | Scrap Salvage | heal 1 life when a sentry kills an enemy | Tempo 2 |
| ★ Keystone (Fury) | Killzone | +3% sentry damage to enemies within 15 tiles of you | Fury 3 and Guard link L |
| ★ Keystone (Guard) | Decoy | enemies near your sentries deal 3% less damage to you | Guard core |
| ★ Keystone (Tempo) | Overclock | +4% sentry damage for 5s after you place a sentry | Tempo 3 and Guard link R |
| ★ Capstone L | Reinforced Frame | +10 max life | both Killzone and Decoy; locks Capstone R |
| ★ Capstone R | Armored Casing | +2 defense | both Decoy and Overclock; locks Capstone L |

### Mining and Fishing (gathering webs)

Two smaller webs of 8 nodes in 4 tiers, ending in two capstones (only one can be taken). They use the same tier levels (rows 2 to 4 need level 5, 15 and 28) and need 3 ranks in a linked node. Each can earn at most 30 points (6 full nodes), so the web can never be filled.

* **Mining** trains from blocks you mine with a pickaxe or drill (2 XP each; blocks you placed don't count) and more from ore and gems.
* **Fishing** trains from every catch (30 XP plus 15 per rarity level, quest fish 120) and from finishing Angler quests (300).

| Spot | Mining node | Effect per rank | Fishing node | Effect per rank |
|---|---|---|---|---|
| Start | Miner's Grip | +2% mining speed | Steady Line | +2 fishing power |
| Tier 2 left | Tunnel Runner | +2% move speed underground | Bait Saver | 5% chance not to use bait |
| Tier 2 right | Rock Study | +3% XP from mining | Logbook | +5% XP from fishing and Angler quests |
| Tier 3 left | Stone Skin | +1 defense underground | Lucky Lure | 2% chance for a catch to roll one rarity higher |
| Tier 3 middle (either link) | Hardy Lungs | +10 breath | Calm Waters | +0.4 HP/s life regen while holding a fishing rod |
| Tier 3 right | Rich Vein | 2% chance for mined ore to drop an extra ore | Twin Hook | 2% chance to catch double (not quest fish) |
| ★ Capstone L | Glittering Stone | 0.4% chance for mined stone to drop a random gem | Treasure Diver | +3% chance to fish up a crate |
| ★ Capstone R | Deep Vision | ore and treasure glow underground; +2% mining speed | Sonar Sense | see what's on the hook; +2 fishing power |

### Mana balance

Wisdom, Mana Efficiency and the Magic web together can cut mana cost by at most **30%** (config: Max mana cost reduction). Vanilla gear such as the Mana Flower is not counted. The most max mana the mod adds is about **+250** (Intelligence +100 at the stat cap, Arcana gems +100, proficiency nodes +60). This keeps mages balanced on today's tModLoader, which still runs Terraria 1.4.4. It also leaves room for the 1.4.5 mana rework, where regen grows with max mana and drops to 5% while casting.

## Example builds

Nothing is locked to a class, so these are only starting points. The deck has 36 builds with stat bars; these are a few older ones.

* **Juggernaut knight**: Vitality, Strength, Endurance. Fortitude, Resilience and Brambles gems. Melee web: Guard area (Parry Stance, Iron Skin, Stout Heart). Ascension: Lifesteal, Dodge.
* **Glass-cannon mage**: Intelligence, Wisdom, Agility. Precision, Ferocity and Arcana gems. Magic web: Fury area up to Full Reservoir (keep your mana topped up). Ascension: Crit Damage.
* **Gunslinger**: Dexterity, Agility, Finesse for speed overlap. Haste and Edge gems. Guns web: Ammo Discipline and Hot Loads. Ascension: Ammo Saving.
* **Ninja**: Deftness, Agility, Dexterity. Swiftness and Precision gems. Throwing web: Tempo area up to Strike and Fade (keep moving).
* **Beastmaster**: Spirit, Vitality, Endurance. Edge, Might and Vigor gems (minions can't crit). Minions web: Guard area up to Protective Pack. Ascension: Boss Slayer.
* **Warlord (whip + minions)**: Command, Spirit, Agility. Haste and Thirst gems. Whips web: Tempo area up to Rally Cry (whip to power up your minions), Far Lash capstone.
* **Fortress engineer**: Command, Endurance, Vitality. Fortitude and Resilience gems. Sentries web: Bulwark, Entrenched.
* **Lifesteal bruiser**: Strength, Finesse, Vitality. Thirst, Mending and Renewal gems. Melee web: Fury area up to Berserker (fight at low life, lifesteal back). Ascension: Lifesteal.
* **Battle medic (support)**: Devotion, Vitality, Endurance, plus any damage stat. Mending, Renewal and Vigor gems. Keeps nearby allies tankier.

## Resetting (respec)

Resets cost coins, and the price grows with the square of the points you've invested, so a late reset really hurts. Clicking a reset button once shows the price; click again within 3 seconds to pay. Money in your piggy bank and safe counts. Config: Respec cost % (0 = free) and Allow respec.

| What | Points invested | Cost |
|---|---|---|
| Stats (+ Ascension, counted double) | 15 (level 5) | about 5.7 gold |
| | 60 (level 20) | about 63 gold |
| | 150 (level 50, Hardmode) | about 7.2 platinum |
| | 240 (level 80, Hardmode) | about 18 platinum |
| One skill web | 10 points | 12 gold (24 in Hardmode) |
| | 55 points (full) | about 2.2 platinum (4.3 in Hardmode) |

## Multiplayer

Supported. The server decides enemy levels and XP and sends it to players; stats and Ascension sync to other players (Devotion's aura needs that). Players keep their own levels in their character file. With Multiplayer level sync on, characters above the world's level cap play at the cap until bosses raise it.

## Not in this version

No runtime playtest yet (it compiles and loads cleanly in a tModLoader server). Expect to tune XP speed, gem drop rates and the level penalties after a few hours of play.
