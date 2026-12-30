# Vanilla RPG Experience (tModLoader 1.4.4 mod)

> **Made with AI:** this mod's code was written with AI assistance (Claude by Anthropic), directed and playtested by Damar.

### ⬇️ [Download RPGLeveling.tmod (v0.2.182)](release/RPGLeveling.tmod?raw=1)
Playing with Calamity? Also get the [Calamity add-on (v0.6)](release/RPGLevelingCalamity.tmod?raw=1).
Playing with Fargo's Souls? Also get the [Fargo's add-on (v0.5)](release/RPGLevelingFargos.tmod?raw=1).
Playing with Thorium? Also get the [Thorium add-on (v0.3)](release/RPGLevelingThorium.tmod?raw=1).

Then see [Install](#install) for where to put it on Windows, Linux or macOS.

Built and load-tested against tModLoader v2026.10.3.1 (the current stable release). Every number below can be changed in-game in **Settings > Mod Configuration > Leveling: World Settings**, except the per-node and per-gem values, which live in two data files (`Common/Proficiency/ProficiencyData.cs`, `Content/Imbues/ImbueData.cs`) plus a "power" multiplier in the config.

## What's new in the Fargo's add-on v0.5

- **New ability, Enchanter (3 AP, Hardmode):** +1.5% damage for each different Enchantment you're wearing, up to +12%. The ones inside a Force, the Soul of Terraria or the Soul of Eternity count too. It unlocks after beating 4 different Champions.

## What's new in v0.2.182

- **New ability, Tag Team (2 AP, multiplayer only):** you deal 2% more damage to an enemy for each other player who hit it in the last 3 seconds, up to 6%. It unlocks after killing 300 enemies with an ally nearby.
- In multiplayer everyone needs this version.

## What's new in the Thorium add-on v0.3

- **Five more abilities:** Sound Check for Bards, Double Act for playing both sides, Overflow and Self Care for Healers and Good Arm for Throwers.
- The main mod stays on v0.2.181. In multiplayer everyone needs the same version of the add-on.

## What's new in the Thorium add-on v0.2

- **Four abilities for Bards and Healers:** Encore gives some Inspiration back when you run out. Full House makes you hit harder for each empowerment on you. Triage makes your heals stronger on badly hurt allies. Bedside Manner shortens the debuffs of allies you heal.
- The main mod stays on v0.2.181.

## What's new in v0.2.181

- **New add-on for the Thorium Mod, [RPGLevelingThorium](addons/RPGLevelingThorium/README.md).** Every Thorium boss has its own level. The level cap rises to 90 after the Moon Lord. The Aquatic Depths have their own enemy levels.
- **A Support web for Bards and Healers** with that add-on. Healing teammates earns proficiency too. Devotion raises symphonic and radiant damage and makes your heals stronger.
- **Pitch Perfect works with Thorium's instruments.** Its thrower weapons are sorted into the Throwing web's branches.
- Without the add-on, nothing changes. The Calamity and Fargo's add-ons stay on v0.6 and v0.4.
- **For add-on makers:** `ModSupport.AddWeb`, `ModSupport.AddInstruments` and `ModSupport.AddDamageType`. `ProficiencyPlayer.EarnFromUse` gives weapon proficiency for something other than a hit.

## What's new in v0.2.180

- **Three new abilities:** Guard Dogs sends your minions after whoever hits you. Mana Ward takes a quarter of the damage you take from your mana. Grudge gives you +8% damage to the last boss that killed you, until you beat it.
- **Two more with the Calamity add-on 0.6:** with Keep Your Cool, a hit never costs more than half of your Adrenaline. Shake It Off makes defense damage wear off twice as fast.
- **One more with the Fargo's add-on 0.4:** Crowd Control gives up to +15% damage in Fargo's swarms.
- **Fixed:** with Stagger equipped, a hit you dodged still drained your life. Now only hits that land do.

## What's new in v0.2.179

- **New abilities with the Calamity add-on 0.5:** Vanishing Act makes you faster and harder to notice after a stealth strike. Cold Fury heals you when you use Rage or Adrenaline.
- **New ability with the Fargo's add-on 0.3:** Unbroken Will softens a very big hit once a minute.
- Abilities from an add-on stay unlocked if you turn the add-on off and on again. You'd need to equip them again.
- **For add-on makers:** `ModSupport.AddAbility`, `ModSupport.AddHitChange` and `ModSupport.BossBeaten`. `AbilityData.BossKey` now names modded bosses instead of numbering them.

## What's new in v0.2.178

- **Calamity's biomes have their own enemy levels** with the Calamity add-on 0.4: the Sulphurous Sea, Sunken Sea, Brimstone Crags, Astral Infection and all four Abyss layers. The biome banner shows their names and levels.
- **Acid Rain and late enemies too:** Acid Rain grows in three steps up to level 98. Plague and Profaned enemies, Draconic Swarmers, Phantom Spirits, Bloom Slimes and Overloaded Soldiers have their own levels, so there are ordinary enemies to fight between level 80 and 120.
- Vanilla biomes keep their levels, with or without the add-on.
- **For add-on makers:** `ModSupport.AddBiome` and `ModSupport.AddEnemy`.

## What's new in v0.2.177

- **Stealth in the Rogue web:** with the Calamity add-on 0.3, 12 small nodes in the Rogue web give stealth bonuses instead of ones that mostly repeat. Knives and stars fill stealth faster, javelins and bones hit harder with stealth strikes, explosives keep some stealth and add defense after a strike. Points already spent on those nodes stay.
- **Without the add-on** nothing changes.
- **For add-on makers:** `ModSupport.AddNodeEffect` and `ModSupport.SwapSubNode`.

## What's new in v0.2.176

- **Calamity add-on v0.2: Rogue weapons are sorted into the Throwing web's branches.** 85 are knives and stars, 31 are javelins and bones, 32 are explosives. Before, they all counted as knives and stars.
- **The menus say "Rogue" instead of "Throwing" while the Calamity add-on is on:** the web, its nodes, the Overview and Quick Hands.
- Without the add-on, nothing changes.

## What's new in v0.2.175

- **Deftness no longer counts twice on modded throwing weapons**, such as Calamity's Rogue weapons. Each point now gives them +2% damage and +1% crit, the same as vanilla throwing weapons (it was +4% and +2%). Vanilla weapons are unchanged.

## What's new in v0.2.174

- **New add-on for the Calamity Mod, [RPGLevelingCalamity](addons/RPGLevelingCalamity/README.md).** Every Calamity boss has its own level. After the Moon Lord the level cap rises in steps: 90, then 100 after Providence, 110 after the Devourer of Gods and 120 after Yharon.
- **The level cap texts name the next boss after the Moon Lord too**, when an add-on raises the cap further.
- **The Fargo's add-on is now v0.2.** Nothing about it plays differently, but v0.1 doesn't work with this version, so update both.
- **For modders:** `ModSupport.cs` now takes cap steps (`AddCapStep`) and health and damage boosts (`AddBossBoost`) from several add-ons at once. Bosses can share one boss's XP.
- Without an add-on, nothing changes.

## What's new in v0.2.173

- **Fargo's Souls support is now its own add-on, [RPGLevelingFargos](addons/RPGLevelingFargos/README.md).** This mod has no Fargo's code or settings left in it. With the add-on, every boss level, health, damage and XP amount is the same as in v0.2.172.
- **If you play with Fargo's, install both.** In multiplayer everyone needs both. If the add-on is missing, a chat message tells you when you enter a world.
- **Moved settings:** the three Fargo's settings are now under "Fargo's Support" and start at their defaults.
- **For modders:** `Common/NPCs/ModSupport.cs` lets an add-on give bosses levels, raise the max level, mark training dummies and share boss health and damage boosts.

## What's new in v0.2.172

- **Fargo's Souls bosses from level 100 up:** now 3 levels apart. Champion of Shadow 100, Spirit 103, Will 106, Eridanus 109, Abominationn 112, Mutant 115 (was 104 to 120). Their health, damage and XP follow their level.

## What's new in v0.2.171

- **Fargo's Souls bosses above level 100:** the penalty for being underlevelled applies to them again. A level 100 player deals 60% less damage to Mutant (level 120) and takes 85% more from it.

## What's new in v0.2.170

Support for Fargo's Eternity Mode. Nothing changes when Eternity Mode is off.

- **Boss health:** bosses get the bigger of the two health boosts, Eternity's or their level's. Before, both were multiplied. Plantera has 2.2x health instead of 4.4x, Wall of Flesh 2x instead of 3.1x, Lunatic Cultist 2.65x instead of 6.2x.
- **Boss damage:** the extra damage bosses get from their level is halved. The Moon Lord hits for 1.625x instead of 2.25x.
- **Setting:** "Extra boss damage kept in Eternity Mode (%)", 50 by default.
- Levels, boss XP, gems and quests stay the same. Eternity's own damage reduction rule is left alone.

## What's new in v0.2.169

Support for Fargo's Souls: Returnal. Nothing here applies unless that mod is on.

- **Level cap 100:** beating the Moon Lord raises the cap from 80 to 100. Ascension then starts at level 100. The caps before the Moon Lord stay the same.
- **Boss levels:** Trojan Squirrel 6, Escarghost 12, Tyrantlion 13, Cursed Coffin 14, Dragon Snatcher 17, Deviantt 29, Banished Baron 38, Lifelight 50. After the Moon Lord: Champion of Timber 80, Terra 84, Earth 88, Nature 92, Life 96, Shadow 100, Spirit 104, Will 108, Eridanus 112, Abominationn 116, Mutant 120.
- **Champions count as bosses:** they give boss XP and gems. They can't turn into Elites.
- **No penalty past the cap:** at level 100 you fight the level 104 to 120 bosses without the penalty for being underlevelled.
- **Super Dummy:** it gives no XP or weapon proficiency.
- **Keys:** Fargo's Mutant Mod also uses K and L. Rebind either mod's keys under Settings, Controls.
- **Settings:** "Extra levels with Fargo's Souls" and "Fargo's Souls boss levels".

## What's new in v0.2.168

- **Tempered and Arch Tempered bosses are gone from this mod.** So are their summons, the Tempering Gem and Stone, the Tempered Trophy, the Gauntlet Sigil boss rush with its emblem and title, and their 14 settings. Notes for older versions below still mention them.
- **Every normal boss is the same as before:** health, damage, level, XP and drops didn't change. Elites still drop gems.
- Any of the removed items you still own turn into "Unloaded Item" placeholders. You can throw them away.

## What's new in v0.2.167

- **Overview tab**: the highlighted row under "By damage type" is now the type of the weapon or tool you're holding. A star marks your best damage type.

## What's new in v0.2.166

- **Proficiency tab**: the path you've taken glows gold and nodes you can take next have a soft blue glow. A card on top shows the weapon, its level, an XP bar and your unspent points, with the help text behind a "?". Each weapon in the list has its own small XP bar and a green badge for points to spend. Fury, Tempo and Guard have their own colours and show the points you've spent there. The webs, costs and bonuses are unchanged.
- **Overview tab**: a card on top shows your character, level, title and four key numbers. Stats have icons, boosted values are green and normal ones are greyed out. Your held weapon gets its own picture.

## What's new in 0.2.165

- **"Points to spend" shows the menu key on a small button again,** like the old wooden sign did.

## What's new in 0.2.164

- **The level cap text names the boss:** for example "Level cap: beat Skeletron" instead of "beat a boss".
- **Shorter level sync text:** "Synced to Lv 40". Put the cursor on the XP bar or the shackle to see what it means.

## What's new in 0.2.163

- **Quest tracker:** press Track on a quest in the Journal and it shows on a small see-through card under the map, with who asked, the goal and your progress. You can track up to 3 at once. The card sits just below the time, weather and other lines from your accessories. It hides while your inventory is open. A finished quest turns green and says who to talk to.
- **Slimmer text above the XP bar:** the wooden sign is gone. It's small gold text between two little gems. "Points to spend" shows for 5 seconds after you earn a point, then only the number stays.

## What's new in 0.2.162

- **Every text above the XP bar is on the wooden sign:** the level cap reminder, the world sync note and the exact XP you see with the cursor on the bar. Only "points to spend" has the slowly brightening rim, so it still stands out.

## What's new in 0.2.161

- **Points to spend:** the green line above the XP bar is now a small wooden sign with a gold rim that slowly brightens and dims. It says how many points you have and which key opens the panel. Putting the cursor on the XP bar still shows the exact XP instead.

## What's new in 0.2.160

- **Weapon proficiency is slower.** Weapon webs need about 2.3 times as much XP in total, so a main weapon should normally sit at about 60% of the cap for your level. Reaching the cap takes roughly three times the usual fighting. Each weapon web level now costs 160 x (level + 1)^1.5 + 5,000 XP (was 80 x (level + 1)^1.45 + 4,000). Levels and spent points you already have stay. Mining and Fishing are unchanged. Config: Weapon proficiency XP base, exponent and flat XP per level (these three go back to their new defaults once).

## What's new in 0.2.159

- **The Journal matches the rest of the character panel.** Quests, quest stories and banner rows now use the same wooden cards with a gold rim as the other tabs. The Abandon button has the panel's button style and the asker's head sits in a round gold frame. Progress bars look the same on every tab.

## What's new in 0.2.158

- **Simpler quest chat.** The window now holds only what the NPC says, with **Accept** and **Decline** buttons. Decline closes the chat and the offer stays open until dawn. The Guide also has **Next**, because he passes on several people's quests.
- **Rewards and details are in the Journal** once you accept: goal, difficulty, XP, coins and progress. When you hand a quest in, what you got is posted in the chat log.

## What's new in 0.2.157

- **Quest rewards show the exact XP** instead of a percentage of a level. The number goes up as you level up. It says "no XP" with the reason if you can't earn any right now: level synced to the world, level cap reached or a Stasis gem.
- **The Track button is gone** from the Journal. Every quest now posts a chat note when it's ready, fetch quests included.

## What's new in 0.2.156

- **A Quest button in the chat window.** Every NPC who gives quests now has it in the same row as Shop, Close and Happiness. It used to hang under the window and only showed while they had something for you. Now it's always there: gold for a new quest, green when it's ready to hand in, grey otherwise. It turns into Accept or Hand in when you need it. If the row is too full, it sits just under the window. The Guide keeps his Quests button.
- **The menu has more depth.** Rows, buttons, tabs and cards have a lit top edge, soft shading and a shadow. Panels and progress bars look sunken. Same colours and layout as before.

## What's new in 0.2.155

- **Golem's beam sweep:** each line now shows 0.4 seconds before its beam fires, down from 1 second.

## What's new in 0.2.154

- **Golem's beam sweep:** every beam now has its own line, like the Empress of Light's lances. The lines appear along the arc in firing order and each one goes out as its beam fires. The arrow is gone.
- **Tracking lines:** Skeletron, his hands, Plantera, the Wall of Flesh's eyes and the Crown Jewel now keep a steady line on the player they are after. Their glow is steady too. You can see that an attack is coming but not when, so the timing is yours to learn.

## What's new in 0.2.153

Clearer boss warnings on the Tempered and Arch Tempered bosses. Damage, hitboxes and timing are the same as before.

- **Lasers are slim now.** Their soft glow used to be drawn as a solid block. The same fix covers every other boss glow, smoke, fire and Golem's circle.
- **The three Destroyer lasers have their own shape:** red is straight, cursed is wavy, electric is a zigzag. You can tell them apart even under a Blood Moon.
- **Destroyer:** the circles are gone. A segment now loads a faint copy of the laser it is about to fire, pointing at its target, then shows an arrow for the last 0.35 seconds. Segments without a clear shot show nothing.
- **Probes** load their laser in plain sight for a second before they fire.
- **Golem's beam sweep** shows the whole fan, with an arrow that runs the way the beams will.
- **Skeletron, his hands, Plantera, the Wall of Flesh's eyes and the Crown Jewel** point an arrow at the player they are about to attack.

## What's new in 0.2.152

- **The Tax Collector gives his Classy Cane again** at the end of his quest chain, as well as the 100% tax boost for a day.
- **The Tax Collector asks for less.** His ordinary quests want 50 silver and 1 gold, down from 5 and 25 gold. His quest chain wants 1 gold and then 2, down from 5 and 30. With about 20 townspeople, each boost earns back more than its quest costs. If you'd already picked up one of those two ordinary quests, it drops out of your list.

## What's new in 0.2.151

- **The Tax Collector pays in taxes.** Finishing one of his ordinary quests raises what he collects for you by 50% for a day. The first two steps of his quest chain raise it by 75% and the last step by 100%. A day is 24 hours of game time from the moment you hand the quest in. Only the highest boost counts at a time. The most he can hold is still 25 gold.
- He gives nothing else now: no coins, no gems and no Classy Cane at the end of his chain. You still get XP.

## What's new in 0.2.150

- **NPCs no longer ask for things they sell.** 19 ordinary quests ask for something else, like the Merchant, who wants gel to make torches instead of the torches themselves. The Dryad also asks for clay instead of Pearlstone, which spreads the Hallow she's trying to stop. If you'd already picked one of those up, it drops out of your list.
- **NPCs keep up with your world.** If a boss is already beaten while its quest is still open, the NPC talks about it coming back instead. All 17 ordinary boss quests do this. So do three boss steps in the quest chains and a few lines about places or neighbours.
- **New Merchant quest**: once the Clothier has moved in, the Merchant wants 15 Silk to sell him.
- **The Dye Trader pays in dyes too.** His ordinary quests give dyes that match what you bring: 6 Orange or Teal, 6 Green, 6 Black or 6 Pink. Five Strange Plants give 5 different rare dyes, 6 of each.
- Quests that couldn't be done yet now wait: the Cyborg's Martian quest until Golem is beaten, the Princess's Empress of Light quest until Plantera is beaten.

## What's new in 0.2.149

- **The Travelling Merchant's quest story explains where they go.** They leave at sundown to look for home and get lost each time, until you bring the compass.

## What's new in 0.2.148

- **The Truffle gives an Autohammer** at the end of his quest chain, instead of mushroom seeds or glowing mushrooms. After Plantera there's still a 15% chance of 8 Shroomite Bars as well.

## What's new in 0.2.147

- **The Party Girl throws a real party.** Picking up the last step of her quest chain starts a party that day. If you pick it up at night, the party starts the next morning. It ends at dusk like any other party.

## What's new in 0.2.146

- **The Clothier gives Golden Keys.** His quest chain gives one with the Red Hat. His ordinary quests have a 1 in 4 chance of one, except the quest that asks you to bring one. The last step of the chain no longer asks you for a key.

## What's new in 0.2.145

- **People Person** now unlocks after 40 quests, and says that quests for any NPC count. If you've already unlocked it, you keep it.

## What's new in 0.2.144

- **The Painter's quest chain also gives a Golden Key**, which opens one locked Gold Chest in the Dungeon.
- **The Arms Dealer's reward is a surprise.** The quest and the Journal no longer say what it is.
- **NPC quest lines and quest overviews read more naturally.** About 150 of them were reworded.

## What's new in 0.2.143

- **The Guide talks more naturally.** All of his quest lines are looser, including his bad dream story and the things he says when he passes on somebody else's quest.
- **The Arms Dealer is more careful.** He no longer says out loud what he's paying you with.

## What's new in 0.2.142

- **The Nurse's quest chain gives more.** On top of the healing potions you get 3 Life Crystals, or a Medicated Bandage if you already have 400 life from crystals. There's also a 1 in 3 chance of a Band of Regeneration.

## What's new in 0.2.141

- The Guide talks more casually, and no longer passes on every quest with the same words.

## What's new in 0.2.140

- **Every quest has a name**: all 153 ordinary quests, and each of the three parts of all 28 quest chains.
- **The Journal shows a short overview of each quest**, under its name and goal.
- **Quest chains keep a recap.** Each finished part has a line on what happened, so the story still makes sense when the next part comes much later. Hover over a chain to read what the NPC said at the time.
- Quest names also show in the chat window when a quest is offered, taken and handed in.

## What's new in 0.2.139

- **The Nurse has a new quest chain story**, The Patient Who Got Up. Her first step is now 15 Zombies instead of Bottled Water and Daybloom. The other two steps and the reward are the same.

## What's new in 0.2.138

- The Guide's quest lines are rewritten again, so he sounds friendlier.

## What's new in 0.2.137

- **Quest chains don't ask for things that NPC sells.** The Demolitionist wants Gel and Cobwebs instead of Bombs, the Arms Dealer wants Demonite or Crimtane Bars instead of Musket Balls and Bones instead of Illegal Gun Parts, the Tavernkeep wants Cooked Fish or Soup instead of Ale, and the Mechanic wants Copper or Tin Bars and Meteorite Bars instead of Wire and Switches. The Steampunker still asks for her own Cogs.

## What's new in 0.2.136

- One of the Merchant's quest chain lines is reworded.

## What's new in 0.2.135

- **The Dryad's quest chain** starts with 5 Cursed Flames or 5 Ichor instead of 30 Purification Powder, which she sells herself.

## What's new in 0.2.134

- **Every quest line is rewritten**, so each NPC sounds like themselves: all 153 ordinary quests and all 28 quest chains.
- When you hand in a quest chain step, the NPC now tells you what happened in their own words. If you hand it in to the Guide, he passes their message on. Town pets and town slimes can't talk, so their stories are still told for them.
- Each NPC has their own lines for taking a quest and handing it in. They used to share one.
- The quests, rewards and unlocks are the same.

## What's new in 0.2.133

- **Quest chains no longer give items made for this mod.** NPCs who drop something when killed give that drop. The others give what's in the [Quest chains](#quest-chains) table, such as the Nurse's healing potions or the Golfer's Luck Potions.
- The Merchant pays 10 gold at the end (40 gold in Hardmode) on top of the normal quest pay.
- All 28 items made for quest chains are gone from the mod. One you already have turns into an unloaded item that does nothing.
- The last line of 15 stories is reworded to match.

## What's new in 0.2.131

- All the other boss pixel sprites are redrawn in Terraria's style too, at its own pixel size: Retinazer's dart, cursed flame, shadowflame, smoke, fireballs, Golem's circle, Plantera's gas bulbs, spores and thorns, and the Brain fight's blood shots, bombs and scythes. Hitboxes are unchanged. The warnings, the lasers and the Brain's pink swirl keep their smooth glow.

## What's new in 0.2.130

- The Crown Jewel and its shards are redrawn in Terraria's pixel style.
- The Destroyer's glint and aiming line now show 0.35 seconds before a segment fires (was 0.5). The ring still closes in over 2 seconds.

## What's new in 0.2.129

- The Arch Crown Jewel turns reddish purple when it charges, instead of green. Its sparks and trail match.

## What's new in 0.2.128

**The Tempered and Arch Tempered bosses have their own art now**, drawn for this mod, instead of dust and borrowed vanilla pictures. Only looks changed: damage, hitboxes and timing are the same, and normal bosses still look vanilla.

- **Warnings:** a target ring in the laser's color closes in on each Destroyer segment about to fire. In the last half second it gets a star glint and a short line toward its target. Golem's eyes and the Brain get the glint too.
- **Lasers:** red, cursed green and electric blue lasers. The red one is also used by the Twins, Skeletron Prime and the Probes. Retinazer's homing dart is a small rocket, and the Brain's telekinetic blast is a pink swirl.
- **Fire and smoke:** new cursed fire, shadowflame, smoke and fireballs. Golem's burning circle has a bright flame edge that shows where it stops, and stays dimmer for the first half second, before it can hurt.
- **Shots:** King Slime's Crown Jewel (red, and green in its Arch charge form) and its shards, Plantera's gas bulbs, spores and thorns, and the Brain fight's blood shots, bombs and scythes.

## What's new in 0.2.127

**Every Tempered and Arch Tempered boss now fights with the Calamity Mod's moves.** 0.2.126 did the first four, and this does the other 14. Tempered is Calamity's Revengeance version and Arch Tempered its Death version. You don't need Calamity installed, and normal bosses don't change. Life thresholds below are Tempered, with Arch in brackets where it differs.

- **Queen Bee:** dashes, swarms and stinger volleys from the start, double stingers below 85% life (triple Arch). Below half life she fires stinger arcs into diagonal dashes and drops bees as she charges. Below 30% the dashes get shorter and there are more of them, and below 10% she keeps up a triple stinger barrage (five Arch). Arch hives send out hornets too.
- **Skeletron:** charges and spins with skulls, and grows his hands back at half life. The Arch one starts with four hands.
- **Deerclops:** double waves of ice spikes, shadow hands and thrown rubble. Leave the ring of dust around it and it takes far less damage.
- **Wall of Flesh:** speeds up at 66% and 33% life. The eyes fire lasers and demon sickles. The Arch one's eyes come off the wall at low life and chase you.
- **Queen Slime:** takes off at half life, with gel spreads, crystal spikes and slams that send out shockwaves.
- **The Destroyer:** each segment warns you with a closing ring in its laser's colour: red at first, green cursed lasers below 85% life and cyan electric ones below 70% (all three from the start for Arch). Below half life it takes to the air. Damaged segments let go of their Probes, which hunt you with lasers of their own.
- **The Twins:** turn mechanical at 70% life (85% Arch) and get a last phase at 25% (40%). Retinazer adds homing laser darts, and Spazmatism shadowflame and fireballs.
- **Skeletron Prime:** all four arms work together, his head spins and fires lasers, skulls and rockets, and he changes at 66% and 33% life.
- **Plantera:** seeds with thorn balls below 85% life and spore gas below 75%. From half life she charges, throws homing gas bulbs and sends tentacles that come loose when you cut them.
- **Golem:** gets faster at 75%, 50% and 25% life. His free head adds inferno blasts that leave a burning circle.
- **Duke Fishron:** changes at 70%, 40% and 20% life, with faster dash chains each time. His tornadoes do no damage for their first second.
- **Empress of Light:** second phase at 60% life (70%), a third at 15% (30%). The Arch one still uses her daytime moves with normal damage.
- **Lunatic Cultist:** adds attacks at 85%, 70%, 55%, 40% and 25% life. With Scan the clones look faint.
- **Moon Lord:** each hand and eye you break sends out a True Eye, and what's left attacks harder.

**Also changed**

- **Assassinate** (throwing web): its +5% throwing damage now works on enemies above 75% life instead of 90%.
- All of our own moves on these bosses are gone, and so are the 20% and 30% speed boosts and chained attacks. Four settings went with them: Tempered boss speed, Arch Tempered boss speed, Tempered time between attacks, and Bosses chain attacks below this life.
- Tempered and Arch Tempered bosses have a limit on how hard their touch can hit, about 1,000 before defense in a Classic world.
- A Tempered Destroyer's Probes keep their 3 times health.
- Fixed: Arch Moon Lord could start with extra True Eyes, or throw an error, if a townsperson was in the world.

Code from the [Calamity Mod](https://github.com/CalamityTeam/CalamityModPublic), credit to Azafure, LLC. See [CREDITS.md](CREDITS.md).

## What's new in 0.2.126

**Calamity's boss moves, the first four.** Tempered and Arch Tempered bosses are moving over to the Calamity Mod's movesets. Tempered bosses fight as in its Revengeance Mode, Arch Tempered ones as in its Death Mode. You don't need Calamity installed. Normal bosses don't change. These replace all of our own moves on the first four:

- **King Slime:** jumps faster as he loses life and teleports ahead of where you're running. Below half life (75% for Arch) his Crown Jewel comes out and shoots at you. The Arch one can't be broken, and later turns reddish purple and charges.
- **Eye of Cthulhu:** changes form at 60% life (75% Arch), then again at 30% (40%) for chained dashes and level charges across the screen. It also spits blood.
- **Eater of Worlds:** 62 segments (57 Arch) with the same total health as before. The Arch one starts as four worms and its fire goes through blocks. It resists damage for its first 10 seconds.
- **Brain of Cthulhu:** 18 Creepers (27 Arch) guard it with swipes, swings, orbits and spirals until it's stunned. Then it teleports, rains ichor, throws scythes and hides among illusions. Hit a fake and it hits you back.
- **Spotting the real Brain:** with Scan it always glows gold among the illusions. Without Scan it glows for a moment every 3 seconds.
- These four no longer get the 20% and 30% speed boosts or chain attacks our way, because Calamity's moves have their own pace.

Code from the [Calamity Mod](https://github.com/CalamityTeam/CalamityModPublic), credit to Azafure, LLC. See [CREDITS.md](CREDITS.md).

## What's new in 0.2.125

- **Mixed Magazine** (3 AP): your shots take turns through every kind of ammo in your ammo slots that fits the weapon. Hitting an enemy with 2 kinds within 3 seconds gives +8% ranged damage against it, and 3 kinds give +12%.
- **Lancer** (3 AP): running with a spear or lance builds a charge, and your next hit spends it for up to +40% damage and double knockback.

## What's new in 0.2.124

- **Tamer** (3 AP): your pet and your light pet each give a small bonus. All 69 pets and 10 light pets have their own, and light pets are for utility. With it equipped, a pet's item shows what it gives.
- **Demolitionist** (3 AP): your explosives deal you 25% of their damage, have a 25% bigger blast and can't break blocks.
- **Brewmaster** (3 AP): your buff potions last 50% longer and are 25% stronger, but you can only have 4 at once.
- Fixed: with Thrifty Brewer or Hearty Meals, Quick Buff only made the last potion longer, and using the same potion or food again kept adding time.

## What's new in 0.2.123

- **Volatile Brew (4 AP):** right-click with a buff potion, weapon flask or healing potion to throw it (10 s cooldown). You and allies within 6 tiles get a buff or flask for half its time, and enemies get a matching debuff for 6 s. A thrown healing potion heals its full amount and gives Potion Sickness. Anyone already sick heals 1% of it, and is sick for 1 s longer.

## What's new in 0.2.122

- **Pincushion (3 AP):** thrown weapons stay stuck in an enemy, up to 8. Stop throwing for 1 s and they all rip out, each dealing 40% of its hit again. Explosives don't stick.
- **Payback (4 AP):** damage you take from enemies is stored, up to half your max life. Once it's full, your next melee hit releases a blast for 5 times that much within 15 tiles.
- **Spellweaver (3 AP):** hit with 3 different magic weapons within 6 s, and the third sets off a burst for 150% of its damage within 6 tiles (8 s cooldown).
- **Soul Link (3 AP, multiplayer only):** you take 30% of the damage your nearest ally within 40 tiles would take, and half of your life regeneration also heals them. It stops at 25% life.

## What's new in 0.2.121

- **Deflect (4 AP):** the first swing after you click with a melee weapon parries for 0.33 s, like the Brand of the Inferno. Hits from the front are blocked, attackers take double the damage back (up to 1,000), and shots fly back at the enemy. Lasers are only blocked. It's ready again 2 s after the parry ends, autoswing doesn't trigger it, and it gives no damage bonus.
- **Raise Dead (4 AP):** every 10 kills, the last enemy you killed rises as a ghost and fights for you for 10 s. Stronger enemies make stronger ghosts, and minion damage bonuses apply.

## What's new in 0.2.120
- **New ability: Outbreak** (3 AP). When an enemy dies, the debuffs you put on it jump to up to 3 enemies within 12 tiles, for half the time they had left. It doesn't matter who lands the kill. Whip marks and debuffs from things stuck in the enemy (such as Daybreak's spears) don't jump.
- **New ability: Blood Magic** (4 AP). When you don't have enough mana, magic weapons take the rest from your life: 1 life for every 2 mana, but never below 20% life. Those spells deal +10% damage. Paying with life also restarts your natural regeneration, like taking a hit.

## What's new in 0.2.119
- **New ability: Rescuer** (4 AP, multiplayer only). When a teammate dies, a glowing ring marks the spot. Stand in it for 3 s and they respawn there with 30% life and 2 s of invincibility.
  - Only teammates with Rescuer equipped see the ring, an arrow when it's off-screen, a map marker and a chat line. The fallen player sees who is reviving them and how far along it is.
  - If they died in lava, inside blocks or in mid-air, the ring moves to the nearest safe ground within 30 tiles. If there is none, they can't be revived that time.
  - Once per player per boss fight. Hardcore characters can't be revived, and the XP death penalty still applies.
  - Unlock: Devotion 15 and 50 bosses defeated with an ally nearby.

## What's new in 0.2.118
- **Eight playstyle abilities** (98 abilities in all):
  - **Quick Change** (3 AP): hitting with a different damage type than your last weapon gives +8% damage for 3 s. Each type can do this once every 6 s.
  - **Ambush** (3 AP): once every 18 s, your next weapon hit deals +40% damage. Getting hit makes it ready again at once. After 4 s without attacking or being hit, enemies are less likely to target you.
  - **Cavalier** (3 AP): +5% damage and +4 defense while riding, or half that on mounts that fly forever.
  - **Unburdened** (4 AP): each empty armor slot gives +4% damage and +7% movement speed.
  - **Solo Act** (3 AP): whips deal +20% damage while you have no minions or sentries out.
  - **Mixed Battery** (2 AP): sentries deal +3% damage for each different kind you have out, up to +12%.
  - **Hookshot** (2 AP): letting go of a grappling hook gives +20% movement speed for 2 s, and your first hit in that time deals +6% damage.
  - **Home Turf** (2 AP): within 60 tiles of your bed during invasions and events, +6 defense and +2 life per second.
- Their unlock counters start at zero for existing characters, except blocks placed and invasions defeated.

## What's new in 0.2.117
- **The normal Twins fight exactly as in vanilla again.** The 0.2.116 change is gone: they turn mechanical at 40% life, with the game's own attacks and speed. Only the Tempered and Arch Tempered Twins turn at 75%.

## What's new in 0.2.116
- **The normal Twins turn mechanical at 75% life too**, like the Tempered ones. From 75% to 40% life they keep their first-phase attacks, but 50% faster, with 25% faster dashes, 50% more contact damage and the mechanical form's extra defense. From 40% life the game's own mechanical attacks take over. Crossfire and Pincer Dash stay with the Tempered and Arch Tempered Twins.

## What's new in 0.2.115
- **Star Wrath no longer shoots faster with attack speed.** The other 15 swords still do.

## What's new in 0.2.114
- **The endgame weapon boost from 0.2.113 is gone**, along with its setting. Those weapons are back to their earlier damage. Swords that shoot still fire more often with attack speed.

## What's new in 0.2.113
- **Swords that shoot now shoot faster with attack speed.** Half of your attack speed bonus becomes more shots. Before, it only sped up the swing. It covers Light's Bane, Ice Blade, Enchanted Sword, Starfury, Frostbrand, Beam Sword, Ice Sickle, Death Sickle, Seedler, Chlorophyte Saber, Chlorophyte Claymore, Christmas Tree Sword, Influx Waver, Flying Dragon, Star Wrath and Meowmere (config: Attack speed for sword shots).
- **Endgame weapons hit harder after Moon Lord** (config: Endgame weapon boost). The Zenith and Star Wrath are not changed.
  - +50%: Terrarian, Meowmere, Daybreak, Solar Eruption, Terra Blade, S.D.M.G., Eventide, Phantasm, Vortex Beater, Celebration, Celebration Mk2.
  - +25%: Lunar Flare, Last Prism, Nebula Arcanum, Nebula Blaze.

## What's new in 0.2.112
- **Tempered and Arch Tempered Twins turn mechanical at 75% life** (was 40%). Until 40% life each keeps its first-phase attacks, but 50% faster (shots, and shorter waits before and between dashes), with 25% faster dashes, 50% more contact damage and the mechanical form's extra defense. From 40% life the game's own mechanical attacks take over, as before. Crossfire now comes every 12, 10 or 8 s and Pincer Dash every 10, 8 or 6 s: at first, once both are at 75% life, and once both are at 40%. No Crossfire or Pincer Dash starts while a Twin is changing. The normal Twins are unchanged.

## What's new in 0.2.111
- **The mod is now called Vanilla RPG Experience** (a working name). Its internal name is still `RPGLeveling`, so your characters, worlds, settings and the `/rpg` commands carry on as before, and the file is still `RPGLeveling.tmod`.

## What's new in 0.2.110
- **The twelve NPCs who drop an item when killed now give that item as their quest chain's reward**, instead of the one made for the mod. Rewards you already earned stay in your inventory and keep working. Their story lines changed to match.

## What's new in 0.2.109
- The Golfer's quest chain now also has a 10% chance of Golf Cart Keys.

## What's new in 0.2.108
- New lines for the Arms Dealer and the Dryad when their quest chains end.

## What's new in 0.2.107
- **Every quest chain now gives something extra.** The last nine: the Merchant pays more gold, and the Witch Doctor, the Golfer, the Zoologist, the Pirate, the Cyborg, Santa, the town pets and the town slimes each add something of their own. See [Quest chains](#quest-chains).

## What's new in 0.2.106
- **Quest chains also give the NPC's own item.** Twelve NPCs drop something when they're killed; finishing their chain now gives you that item too, on top of the chain's reward. The Nurse gives healing potions, the Wizard mana potions, the Demolitionist explosives, the Dryad Purification Powder, the Goblin Tinkerer gems and the Truffle something from his garden. See [Quest chains](#quest-chains).

## What's new in 0.2.105
- **Every quest-giver has a quest chain.** 24 more stories, for 28 in all: every NPC who gives quests, plus the town pets and the town slimes. Each ends in its own reward: accessories, weapons, a sentry, a pet, a dye and a painting. See [Quest chains](#quest-chains).
- The Stylist only asks for Spider Fangs in Hardmode now, because nothing drops them before that.

## What's new in 0.2.104
- **Mana Flow is now an ability** (Class, 1 AP) instead of something every player has. Unlock it with 5 Wisdom and 500 uses of magic weapons. The effect is the same: your mana comes back twice as fast for 2 seconds once it starts to refill after casting, and Mana Sickness is 25% shorter.

## What's new in 0.2.103
- **Quest chains.** The Merchant, the Dryad, the Demolitionist and the Wizard each have a three-step story that ends in a unique reward. The next step is offered at the dawn after you hand in the last one, and the Journal keeps the step and the story so far. See [Quest chains](#quest-chains).
- **Four new items:** The Merchant's Purse, The Dryad's Charm, the Powder Keg Hat and The Lost Tome.

## What's new in 0.2.102
- **The enemy holding your XP waits for you.** A normal enemy no longer disappears when you respawn far away. It stays where it is until someone comes near, and leaves only when it's killed or you die again. Bosses still leave as usual.

## What's new in 0.2.101
- **Dying costs XP, and your killer holds half of it.** You lose 7% of your progress toward the next level in Classic, 10% in Expert and 12% in Master. Kill the enemy that killed you and you get exactly half of the loss back; XP bonuses don't change it. Scan shows "Holding X XP" on that enemy. See [Dying](#dying). This replaces the old flat 5% loss, and Ascension progress is no longer touched.

## What's new in 0.2.100
- **Proficiency webs are symmetrical.** Every web is now an exact mirror image. In the weapon webs, each outer junction leads to the two keystones beside it, one per branch, and three bonus dots moved to a new link across the outer part of each branch. In Mining and Fishing, the three side links are now junctions shared by two branches. Effects, node costs and spent points are unchanged. The cheapest way to one keystone per branch, and so to the capstone, takes 1 point more (24 and 28), the same as its twin always did.

## What's new in 0.2.99
- **Proficiency webs, spacing:** nodes, bonus dots and rank pips no longer touch each other in any web, zoomed in or out. Nodes in the Mining and Fishing webs are about a quarter smaller to make room, and branch names no longer run off the edge of the box.

## What's new in 0.2.98
- **Proficiency webs, crossings:** wherever two links cross there is now a full-size node, always shown. It still costs 1 point and gives the same bonus, and spent points stay where they are. These junctions moved a little to get room around them, and in the Mining and Fishing webs three links now go around a node instead of through it.

## What's new in 0.2.97
- **Proficiency webs are cleaner when zoomed out.** In the default view and further out, the weapon webs show your path in gold, what you can take next, and keystones and capstones as landmarks. Locked nodes are small dots, locked links are thin and faint, and bonus dots you can't take yet are hidden. Zoom in a couple of steps to see everything.

## What's new in 0.2.96
- **Character panel:** the tabs are now in the order Stats, Proficiency, Abilities, Overview, Ascension, Banners, Journal. Ascension still appears with your first Ascension point.

## What's new in 0.2.95
- **Scan, boss bar:** it sits higher, so it no longer covers the "points to spend" line above the XP bar. The life numbers beside the hearts are gone; put the cursor on the bar to see them.

## What's new in 0.2.94
- **Hover text has a backdrop.** The mod's hover text (abilities, skill web, loadouts, banners, quests and Scan) sits on a dark box with a gold edge. Long lines wrap, and the box stays on screen.

## What's new in 0.2.93
- **Titles are kept.** Every title a character earns is saved for good. On the Overview tab, *Change* next to your title opens the list of titles you've earned, and you can wear any of them, whatever your build is now. *Automatic* goes back to the title that changes with your build. A build title is earned once you've had it for about 5 seconds.

## What's new in 0.2.92
- **King Slime, Royal Decree:** the gold slimes take only 10% of the knockback they used to.

## What's new in 0.2.91
Tempered and Arch Tempered bosses:

- **Fixed: King Slime and Queen Slime sank underground.** Their speed boost pushed them into the ground, and they started slightly inside it.
- **Fixed: King Slime and Queen Slime weren't 15% bigger** like the other bosses. Now they are.
- **The Destroyer, Laser Lattice:** the first beam comes 1.5 s later or more. 3 waves from 75% life, 4 from 50% and 5 from 25% (the third one diagonal), closer together each time.
- **The Destroyer, Probes:** all fight long it releases 2 Probes per player every 4 s, 3 from 35% life. It waits while 8 per player are already out (12 from 35% life, 30 in total).

## What's new in 0.2.90
- **Eye of Cthulhu, Stare Down:** one player at a time. The line follows them for about a second and fires almost as soon as it stops.
- **Eye of Cthulhu, Bloodshot Barrage:** the Arch Tempered Eye is stunned for 0.7 s and takes 5% more damage. Tempered stays at 1.2 s and 10%.
- **Eater of Worlds, Sky Coil:** a tighter, faster ring that moves along with you while it closes. The head stops to aim before it cuts through, so you can dodge from inside.
- **Brain of Cthulhu, Psychic Wave:** the four gaps fly straight out and stay the same size, and the wave crosses the whole screen.
- **Lunatic Cultist, Elemental Storm:** fire sets you alight, ice chills you, and lightning paralyses you, each for 5 s. Paralysis now and then stops everything you do for 0.2 s.
- **Skeletron and The Destroyer:** Grudge Skull and Probes have 3 times the health.

## What's new in 0.2.89

All for Tempered and Arch Tempered bosses:

- **Plantera, Hook Lunge:** a hook that hits you latches on and you can't move (you can still attack). She charges straight at you 0.6 s later, 40% faster than a normal lunge, and you can move again the moment she does, so a dash gets you out. One hook now always flies right through where you were standing.
- **Plantera, Overgrowth:** a tentacle with no ground to root in backs off, then flies at you firing petals, faster and faster. When it reaches you it latches on: poison, no life regen, and 5% of your life every 0.5 s until someone shoots it off (about 2 s of your own damage). Only one can be on you at a time.
- **Golem, Sun Pillars wave:** pillars run outward from him side by side, one every 0.3 s, each firing just after the last one is gone. The ground cracks and glows first. Step toward him into the spot that just went out. From half life a second wave follows 4 pillars behind. He never uses the wave twice in a row.
- **Duke Fishron, Bubble Prison:** the ring takes half a second to form and does little damage, but it throws you back inside; a bubble you touch pops.
  - **Still inside when it closes:** you're trapped in a bubble that shrinks around you. Your breath runs out 5 times faster than under water (4.7 s) and at zero you die. Breath gear works as usual. Break the bubble (about 3.5 s of your damage, half as much again per extra player, anyone can help), or if you can breathe it pops on you after 5.5 s. Other attacks do half damage to you in there.
  - **Got out:** the bubbles left merge into one that chases you for 8 s. It's slower than you, hits hard, stays out during his other attacks, and can be shot down. A second ring joins the same bubble.
- **Empress of Light, Last Light:** she can't die until it is over. Her life stops at 1, and if you'd kill her before she has used it, it is her next move.

## What's new in 0.2.88

The Destroyer, Tempered and Arch Tempered:

- **Laser Lattice rebuilt.** Drones line up in a grid over every player's whole screen and fire in waves, alternating vertical and horizontal. Lines are 8 tiles apart, and each wave's aiming lines show while the one before is still firing. 8 waves; 12 from 35% life, every third one diagonal. It only starts using it at 75% life.
- **Longer body:** about 65% more segments, sharing the same life. Some of the new ones carry no laser or Probe, so there is about as much fire as before.
- **Probes drop as bombs:** a Probe you shoot down falls through platforms, bounces, beeps, and explodes after 1.5 s (5 tiles).

## What's new in 0.2.87

All for Tempered and Arch Tempered bosses:

- **Eye of Cthulhu, Stare Down:** the red aiming line follows you for 2.5 s, locks and brightens for 0.4 s, then the laser fires along it.
- **Eater of Worlds:** twice as long (up to 140 segments), each with half the health, so it splits into many more worms. Only one worm per player lunges and one dives at a time, and each spits and leaves clouds less often when there are many. It stays a little shorter if the world is already full of NPCs.
- **Brain of Cthulhu, Psychic Wave:** 4 gaps instead of 2.
- **Queen Bee, Hive Mind:** 6 bee clouds (was 3) and 3 more per extra player. They ring you, then dart 3 at a time from three sides, and take 3 hits each.
- **Skeletron, Grudge Skull:** twice as fast. It explodes when shot down as well as on touch, and a ring of dust shows how far the blast reaches (5 tiles).

## What's new in 0.2.86

- **The Destroyer's Drone Ring** (Tempered and Arch Tempered): 12 drones circle one player 15 tiles out, stay on them, and fire in waves of 4 lasers, 6 waves in all (6 lasers and 8 waves from 35% life). Half the lasers aim at where you are, half at where you're heading, each with a faint line first. The drones can't be shot down; the worm keeps its distance until they're done.

## What's new in 0.2.85

- **Bosses chain their attacks from 45% life** (Tempered and Arch Tempered): 2 special attacks in a row, then 3 in a row from 20% life, 0.6 s apart shrinking to 0.3 s (a third longer for Tempered), then a short breather. Waits between attacks also shrink by up to another 20% below 45%. The Eater of Worlds keeps its own rule (more at once the more it splits), and Skeletron Prime's arms follow each other sooner instead. The 45% is a config setting.
- **Scan shows bosses in a big bar** at the bottom middle of the screen for as long as the boss is alive and in range, or being fought. Plain Scan shows only the boss meanwhile; Scan+ keeps showing other enemies in the usual spot.
- **Moon Lord:** fixed the screen flashing during his fight. He now keeps up with you during his attacks instead of falling behind and teleporting, and no attack starts while he teleports or dies. His True Eye Triangle shows a faint line just before each shot.

## What's new in 0.2.84

- **Every NPC gives their own quest.** Each NPC in the world, housed or not, offers one quest a day. A Quest button hangs under their chat window while they have something for you: it reads out the request, then becomes Accept, then Hand in.
- **The Guide passes some of them on.** He always has his own quest, plus a random pick of what the others are offering that day, one for each free quest slot. A quest taken in one place is gone from the other.
- **Hand in at either place:** the NPC who asked, or the Guide, wherever you picked it up.
- **Quest slots** (1, plus 1 for every 4 NPCs moved in, up to 4) now limit how many quests you can take on, not how many are offered.
- **The Travelling Merchant has 8 quests.** He leaves at dusk, but an accepted quest stays and the Guide takes it. An offer you didn't accept leaves with him.

## What's new in 0.2.83

- **Fewer gems, and themed ones:** enemies drop no gems until a boss has been beaten, and nothing a boss brings (its parts, segments, minions, or anything killed while it's alive) drops gems. The enemy chance is lower (0.6% + 0.008% per level, was 1% + 0.015%). Enemies favour gems that suit them, 5 times as likely: bats and vampires Lifesteal and Healing, skeletons and granite enemies Damage Reduction and Defense, slimes Life Regen and Max Life, and more (see the config).

## What's new in 0.2.82

- **More real lasers with aiming lines:** the Wall of Flesh's Eye Sweep, Retinazer's beam and Golem's Sun Gaze are now drawn as lasers, each with a faint aiming line while it charges.
- **Sweeps that cover the screen:** the Eye's Servant wall spans the whole screen height (one 3-row gap), Retinazer sweeps 45° each way (was 30°), Golem's Sun Gaze 70° (was 45°), Moon Lord's Crossing Deathrays 62° (was 45°).
- **Moon Lord's Gravity Well:** spheres fly out faster (24 / 28 tiles a second) and now reach past the screen edge, with longer gaps between waves (1.25 s / 0.92 s).

## What's new in 0.2.81

- **The Eater's worms surround you, Pac-Man style:** heads on the same player each fly to their own side of them, 10 tiles out and slowly turning, then dive in for 1.2 s and circle out again. In multiplayer they're shared out evenly, but for 8 s of every 25 s they all gang up on one player, taking turns.

## What's new in 0.2.80

- **Boss attacks come 10% sooner** (Tempered and Arch Tempered).
- **Real lasers:** the Eye's Stare now locks a red aiming line on you and fires a laser (Confused on hit), and its falling barrage is red lasers. Moon Lord's sweeping hand rays are drawn as lasers, with a faint aiming line while they charge.
- **Royal Decree's court slimes** are bigger, have 3% of King Slime's max life each, show a gold trail to the King, and each heals him 6% if left alive for 6 s.

## What's new in 0.2.79

- **Tempered bosses are tougher and faster:** 175% health (Arch too; the Eater keeps its own rule), and they move 20% faster (Arch Tempered 30%) outside their special attacks. All three are config settings.

## What's new in 0.2.78

- **Tempered and Arch Tempered bosses are 15% bigger**, picture and hitbox (config: Tempered boss size). The Wall of Flesh and Moon Lord keep their normal size.

## What's new in 0.2.77

- **Tempered Eater of Worlds body hits no longer one-shot.** Bodies and tails hit for 35% of a head (+30% at most as it shrinks), spit for less than half what it did, clouds about half. Heads are unchanged.

## What's new in 0.2.76

- **Tempered and Arch Tempered Eater of Worlds, second pass:** every worm now hunts the nearest player through the air as well as the ground. The more it has split, the more of its moveset comes at once: Lunge from 2 worms, Bloom Trail from 4, and Sky Coil 40% more often from 6. Every segment hits as hard as a head (x1.5 Tempered, x1.8 Arch), spit and clouds hurt more, and segments have 5 times the health (was 3).

## What's new in 0.2.75

- **Tempered and Arch Tempered Eater of Worlds is harder:** as it loses segments, its damage climbs to +60% and its heads get up to 40% faster. Spit Volley now comes every 3-5 s (1.5-2.5 s when it is short) and Sky Coil every 9 s (4.5 s).

## What's new in 0.2.74

- **Equipped abilities show a hover box** with their name, AP cost, effect and "Click to remove". The slots themselves now show only the AP cost.

## What's new in 0.2.73

- **Fixed the world thinking the surface is deep underground** after a boss rush (wrong background, depth reading underground on the surface). A world already affected repairs itself when it loads, and the real surface line is now saved with the world so a boss's turn can never leave it changed.

## What's new in 0.2.72

- **Damage reduction rule.** Damage reduction from gems, the Endurance stat and skill webs together now stops at 55%. Abilities, gear, potions and buffs can add more on top, up to the overall cap of 75%. Both caps grow with progression and can be changed in the config.
- **Natural Tempered bosses are really rare:** 2% after Golem, 4% after the Lunatic Cultist, and +1% for each Celestial Pillar destroyed (8% at most).

## What's new in 0.2.71

- **Tempered bosses are built for level 75.** Every Tempered boss is now level 75 and as strong as Moon Lord before its Tempered buffs, whatever your world has beaten. Below level 75 the usual underlevel penalties apply, so fighting one early is very hard. Tempered bosses no longer lose health when you're under the level cap.
- **Natural Tempered bosses** only appear once Golem has been beaten.
- **More XP:** a Tempered boss gives 120% of a level-75 level; an Arch Tempered boss gives 300% of a level-80 level (a normal boss gives 60% of a level at its own level).

## What's new in 0.2.70

- **Tempered and Arch Tempered Eater of Worlds:** every segment has 3 times the health. After Moon Lord a body segment has about 23,000 health when Tempered and about 65,000 when Arch Tempered.

## What's new in 0.2.69

- **Gauntlet fixes.** The world is now always put back after each Arch boss's turn, so the background can't get stuck underground while you're on the surface. If a rush boss can't find room to spawn the normal way, it is placed above you after 1 second instead of the rush stalling.

## What's new in 0.2.68

- **Tempered and Arch Tempered bosses hit harder.** Their damage was lifted to Moon Lord's touch; it now follows his Deathray instead, so after Moon Lord a Tempered boss hits for about 390 before your defense and an Arch Tempered one for about 650. Tempered damage can still be changed in the config ("Tempered damage percent").

## What's new in 0.2.67

- **Every Arch and Tempered boss chains its attacks faster as its life falls.** The gaps between its new attacks shrink steadily, down to 60% of their length at 25% life, on top of each attack's own speed-up.
- **King Slime:** Royal Decree comes every 14 s, down to 8 s at low life (was 20 s down to 12 s), and the first one comes 6 s in.
- **Eye of Cthulhu:** in phase 2 he calls 2 Servants every 5 s, rising to 3 every 3.5 s at low life, with up to 8 at once. His attacks come closer together in both phases.

## What's new in 0.2.66

- **Fixed: Arch and Tempered bosses skipped many of their new attacks.** When an attack was ready but had to wait (King Slime waits to land before calling his ninja, for example), every attack's timer started over, so some attacks almost never came. Every boss is affected, so expect them all to attack more often now.
- **Abilities tab:** hover an equipped ability to see what it does.

## What's new in 0.2.65

- **Tempered bosses scale up to your world.** A Tempered boss is now lifted to the strength of the strongest boss your world has beaten, then made tougher on top: after Moon Lord, a Tempered King Slime has Moon Lord's health and hits nearly as hard. It also takes the level of that strongest boss.
- **Arch Tempered bosses all match Moon Lord** in health and damage before their rush buffs, so the early bosses in the Gauntlet are no longer pushovers. Tempered bosses stay well below them: about a third of the health, and about two thirds of the damage.

## What's new in 0.2.64

- **Moon Lord, multiplayer:** when he adds a Phantasmal Barrage on top of another attack, every player now hears its roar first, as in single player.

## What's new in 0.2.63

- **Code sweep, no gameplay changes.** Boss attacks that aim at a player can no longer break if the boss is exactly on top of them. A multiplayer message is now only handled on the side it's meant for. Two build warnings were tidied.

## What's new in 0.2.62

- **Arch Tempered movesets, batch 5 (the last).** Lunatic Cultist: Elemental Storm (homing fireballs, an Ice Mist that bursts into shards, then a lightning orb above you, back to back), Wrong Answer (hitting a wrong clone in his ritual fires bolts at you and opens 2 Lunar Rifts; clones left after 6 s fire too) and Lunar Rift (below half life, Solar, Vortex and Nebula rifts open around you and fire for 4 s; they can be destroyed). Moon Lord: Phantasmal Barrage, Crossing Deathrays, Gravity Well (a pull toward him while rings of spheres spin outward; stronger below half life) and, below half life, the True Eye Triangle. Below half life he can also run two attacks at once, and almost always does in his last 10%. Once his hands are gone, his True Eyes fire the Barrage and the Deathrays. Every boss in the rush now has its Arch moveset.
- **The Cultist's ritual is harder to read without Scan,** in every fight: the clones look like him and only flicker now and then, and nobody shows a name or life when you hover over them.

## What's new in 0.2.61

- **Arch Tempered movesets, batch 4.** Plantera: Hook Lunge (3 hooks land around you, one always behind you, then she zooms along the one closest to you), Spore Bloom (spore clouds drift at you and burst into poison seeds; shoot them early) and Overgrowth (below half life, tentacles chase you, then root and fire thorns, or follow you and fire seeds if there's no ground nearby). Golem: Rapid Fists, Sun Pillars (columns under you, or a wave of columns running out from him, at random; the wave's rows erupt in each other's gaps, so time your steps) and Sun Gaze (his loose head sweeps a beam across you). Duke Fishron: Tidal Charge, Riptide (sharknadoes that drift in and pull you) and Bubble Prison (a shrinking ring with one gap; more rings and a closing gap in later phases). Empress of Light: Lance Rain, Twin Sun Dance, Mirror Image, Dawn Charge and Last Light (a final stand below 10% life). In the boss rush the Empress now uses her enraged (daytime) moves, but with her normal damage, so she no longer deals 9,999.
- **Wall of Flesh landing, tuned after testing:** the search now tries the last 300 tiles before the right edge at every level of safety before it looks further left, and checks that the spot isn't a sealed pocket. It starts 100 tiles in from the edge, so the Wall still has room to spawn.

## What's new in 0.2.60

- **Arch Tempered movesets, batch 3.** Queen Slime: Crystal Rain (she leaps away and crystals rain down twice around two moving safe columns, then she slams down on you), Royal Bounce (phase 1 only, 4 bounces at where you're heading, each throwing shards) and Heavenly Court (below half life, slimes line up above you and dive one by one, bursting into 6 shards unless you shoot them first). The Destroyer: Laser Lattice, Rail Charge and Severed Segments (from 35% life small worms break off, share its life, chase you for 8 s and explode; it can't die while one is left). The Twins: Crossfire, Pincer Dash and Vengeance (when one dies, the other heals a third of its life and borrows its twin's attack); they never get more than 50 tiles apart. Skeletron Prime: Arm Barrage (his arms come off one at a time and hunt you; in multiplayer one per player, never two on the same player) and Meltdown (below 30% life his head spins and fires 12 lasers a second). Tempered bosses use the same moves with more time between them.
- **Wall of Flesh in the boss rush:** nothing needs building any more. Players land on the safest spot the mod can find furthest right in the Underworld (a wide floor, open air above, no lava on or just under it). If there is no such spot, it clears a small room with an obsidian floor. The bridge warning is gone.
- **New ability, Slipstream** (3 AP, Defense): each critical hit you land adds 0.6% chance to dodge the next hit, up to 10 times (6%). Dodging resets it. Unlocks at level 25 after landing 2,000 critical hits.

## What's new in 0.2.59

- **Tempered summons.** After Plantera, elite enemies have a 15% chance to drop a **Tempering Gem**, a gem with no stats. Infuse any boss's normal summon with one at a Mythril or Orichalcum Anvil to make its Tempered summon, which calls that boss Tempered. There's one for every boss from King Slime to Moon Lord, craftable once you've beaten that boss, and each is used where and when the normal summon is. Bosses with no summon of their own use a stand-in: Guide Voodoo Doll (Wall of Flesh), Life Fruit (Plantera, underground Jungle), Lihzahrd Power Cell (Golem, Jungle Temple), Truffle Worm (Duke Fishron, ocean), Prismatic Lacewing (Empress, Hallow at night) and Ancient Cloth (Lunatic Cultist, Dungeon). Tempered summons glow with a dark aura and **aren't used up**. Config: "Tempering Gem drop chance from elites".
- **The Tempering Stone can't be made any more.** Stones you already have still work.
- **The Gauntlet Sigil** is now made from one of every Tempered summon plus 2 Tempering Gems, at the Ancient Manipulator. Tempered Trophies still drop as keepsakes.

## What's new in 0.2.58

- **Gauntlet Champion title.** Finishing the boss rush gives every player still alive the title *Gauntlet Champion*. It's kept per character and replaces your build title on the Overview, unless you've picked another title.
- **All seven tabs fit the character panel again** (Ascension was pushed off the edge).

## What's new in 0.2.57

**Arch Tempered bosses, part 2 of 5.** The next four bosses in the boss rush get their own moves.

- **Queen Bee:** *Royal Guard* (4 hornets, +2 per extra player, circle her and dive at you one by one; each takes 3 hits, and while any are alive her stingers come in threes), *Hive Mind* (6 bee clouds, +3 per extra player, ring you and dart 3 at a time; 3 hits pop one), *Beehive Barrage* (below 50% life: 3 waves of bees with a gap to slip through).
- **Skeletron:** *Hand Clap* (a hand pulls back, then both slam together where you stood; for 4 s after, he chases that player), *Skull Storm* (he spins and fires 5 fans of skulls, each turned a little from the last), *Grudge Skull* (a big skull follows each player and explodes on touch or when shot down: heavy damage, knockback and Broken Armor for 10 s; shoot it first).
- **Deerclops:** *Ice Line* (ice runs along the ground and at your height toward you), *Shadow Hands* (shadow dust gathers on you; stand within 4 tiles of a campfire or get hit and webbed), *Blizzard Roar* (from 50% life: 4 s of wind and ice chunks that push you along).
- **Wall of Flesh:** 20% faster, never slower than vanilla's top speed. *Hungry Tether* (a Hungry latches on: no life regen or life steal, a slow pull toward the wall. Kill it in time or after 8 s it drains 12% of your life every 0.5 s and heals itself; in multiplayer a death to it heals the wall 10%), *Flesh Surge* (from 50% life: 3 s at 1.5x speed with leeches), *Eye Sweep* (an eye swings a beam through an arc and stops short, so you dodge above or below; below 50% both eyes close in and leave a strip).
- **Tempered bosses** now use these same moves too, with 35% longer gaps between them, as practice before the rush. Config: "Tempered time between attacks (%)".

## What's new in 0.2.56

**Arch Tempered bosses, part 1 of 5.** In the Gauntlet Sigil boss rush, the first four bosses now fight with their own Arch Tempered moves. While one of these moves runs, the boss's normal attacks pause.

- **King Slime:** *Ninja's Escape* (from 75% life): the ninja jumps out, dashes and throws homing shuriken three times. In multiplayer every player gets a ninja, and only one is real: it shares King Slime's life and takes 25% more damage. A shadow clone pops after 6 hits. *Royal Decree*: his crown glows gold, he leaps out of sight, dark patches mark where his court will land, and he slams down on you with 4 gold slimes per player. Each slime still alive after 6 s heals him.
- **Eye of Cthulhu:** *Stare Down* (a red line follows you, then locks: step out before the laser fires or be Confused for 2 s), *Servant Swarm* (a wall of Servants sweeps across, find the gap), *Feint Charge* (3 Servants, half a charge, a stop, then the real charge at the nearest player). In phase 2: *Bloodshot Barrage* (6 falling blood tears, then 4 dashes, then it is dizzy and takes 10% more damage) and *Watchers* (3 Servants, +1 per extra player, circle it and fire slow lasers; each blocks 15% of damage, up to 45%).
- **Eater of Worlds:** *Sky Coil* (a head loops around you, leaves an open quarter, then cuts through at 1.6 times its speed), *Spit Volley* (3 globs that bend toward you and pass through blocks, Weak 2 s; at most 6 heads spit, +1 per extra player; it replaces the normal Expert spit), *Corrupt Bloom* (dying segments leave a cloud, at most 8).
- **Brain of Cthulhu:** *Mind Games* (it splits into copies around you and they charge 3 times; the copies can't be hit until the charges start, then pop in one hit), *Creeper Crush* (Creepers ring you with a gap on one side, then crush inward), *Psychic Wave* (a ring grows from the Brain through blocks, with four turning gaps; one starts pointing at the ground).
- **Spotting the real one:** with Scan you always see which ninja and which Brain is real. Without Scan the same clue only shows for a moment now and then. This also applies to the normal Brain of Cthulhu's Expert images.

## What's new in 0.2.55

- **Mana Flow (every player).** After you stop casting, once your mana starts coming back, it comes back twice as fast for 2 seconds. Mana regen gear and potions count as normal; this doubles whatever you'd regain.
- **Mana Sickness is 25% shorter**, so drinking a mana potion costs less magic damage.
- Config: Mana (extra regen %, how long, and how much shorter Mana Sickness is; 0 turns each off).

## What's new in 0.2.54

- **Bosses ease off if you're under the level cap.** A boss has 5% less health for each level the players fighting it are below the current level cap, up to 25% (the average of players within 250 tiles in multiplayer). Players at the cap see no change, so optimised players don't get faster kills; players a few levels behind get fights closer to vanilla length. Not for bosses in the boss rush. Config: Underlevel, "Boss health: % less per level the fighters are under the cap" and "Boss health: most it can drop".

## What's new in 0.2.53

- **Gems need two to fill a cap.** A tier X gem now gives at most 60% of its type's full cap, and the lower tiers scale down with it, so filling a cap takes two high-tier gems. For example, Precision tier X is +9% crit (was +12%) and Vigor tier X is +60 life (was +150). Cursed gems don't change. Config: *Top gem's share of a full cap*, 100 turns it off.
- **Hard Guide quests give 15% of a level** (was 20%).
- **Tempered bosses.** Craft a **Tempering Stone** (5 Souls of Night, 5 Souls of Light and any gem, at an anvil) and use it: the next boss summoned in the next 5 minutes is Tempered. In Hardmode, a King Slime, Eye of Cthulhu or mechanical boss that turns up on its own is Tempered half the time. A Tempered boss is tinted orange, has 1.3x health, 1.15x damage, +10 defense and 3 more levels, and gives 1.5x XP, gems two tiers better, a **Tempered Trophy**, and 1 in 5 an extra Treasure Bag (Expert and Master) or an extra gem (Classic). New moves are planned for later.
- **The boss rush (after Moon Lord).** Craft a **Gauntlet Sigil** (one of every Tempered summon and 2 Tempering Gems, at the Ancient Manipulator) and use it twice within 5 seconds. Every boss from King Slime to Moon Lord comes in order, 18 in all, each **Arch Tempered**: raised to Moon Lord strength, then 3x health, 1.6x damage and +30 defense, plus 20% more for the rush. Each gives 3x XP, a tier X gem and a 25% chance of a Cursed gem, on top of its normal loot. Every boss is announced by the shaking build-up that comes before Moon Lord, with 15 seconds between bosses. The rush starts anywhere and bosses come to you: night bosses fight as at night, the Empress uses her normal form, and Plantera, Golem, Duke Fishron and the evil bosses don't enrage outside their biome. For the Wall of Flesh, everyone is sent to the safest spot the rush can find at the far right of the Underworld (nothing needs building), gets a 5-second countdown, and returns to where they stood once it dies. Dying ends the rush in single player; in multiplayer it goes on while someone who started it is alive. A boss that despawns ends it too. Finishing gives the **Gauntlet Champion's Emblem** (+8% damage, +4% crit, +4 defense, +5% speed) and 5 Cursed gems. Config: Tempered bosses and boss rush.

## What's new in 0.2.52

- **People Person** (new ability, Support, 3 AP): each town NPC within 40 tiles, up to 5, gives +1% XP, +1% damage and +0.5 life regen per second. Pets and town slimes count. Unlock: complete 25 Guide quests.
- **Quest streaks (hidden).** Each NPC remembers how many days in a row you've finished one of their quests. Every day after the first raises that NPC's quest rewards (XP and coins) by 10%, up to +50% on the sixth day in a row. Missing a day starts it over. NPCs on a streak ask a bit more often, so a streak can be kept going. The game doesn't show the streak, only the bigger reward.

## What's new in 0.2.51

- **Pick quests up at the Guide.** New requests are offers, not quests. Press Quests at the Guide to hear each offer, then **Accept** to take it on, **Decline** to close the chat or **Next** for another one. Only accepted quests go in the Journal and count kills or places, from the moment you accept. Offers you skip stay on the board until dawn, then get replaced. Quests from 0.2.50 with progress stay accepted; the rest become offers.
- **Boss quests.** 16 new Hard quests to beat the next boss (King Slime, Eye of Cthulhu, Eater of Worlds or Brain of Cthulhu, Queen Bee, Deerclops, Skeletron, Wall of Flesh, each mechanical boss, Plantera, Golem, Duke Fishron, Empress of Light, Lunatic Cultist, Moon Lord). Each is offered only until your world has beaten that boss, and taking part in the kill counts. 145 quests in all.
- **Level gates.** Hard quests are only offered once you're within 4 levels of your stage's level cap, and boss quests within 2 (for example King Slime and the Eye at level 8, Skeletron at 22, the Wall of Flesh at 28, the mechanical bosses at 38). Easy quests have no level gate.
- The Guide's own quests are in his own words now (he no longer passes on a request from himself). Town pets' and town slimes' requests are described rather than quoted.

## What's new in 0.2.50

- **Guide quests.** The Guide's Help button is now **Quests**. Like the Angler, each press reads out a request in the voice of the town NPC who asked or hands in any quest you've finished. After the last request, Next gives one of the Guide's usual tips.
  - 129 requests from 27 NPCs at launch (the Angler keeps his own quests): Fetch, Kill and Explore. Each unlocks at a point in the boss order and is offered only while that NPC has moved in.
  - 1 quest slot to start, 1 more for every 4 NPCs moved in, up to 4. Finished and abandoned quests keep their slot until dawn, when new requests arrive. There's always at least one Easy quest.
  - Rewards: Easy quests give 10% of a level and coins; Hard quests give 15% of a level, double coins and one gem. The game shows the exact XP for your level. Coins grow with how late the quest unlocks.
  - Kill quests count kills you took part in from when the quest arrived. Some have a condition (at night, with a gun, with explosives, below half life, during a Party or Blood Moon, or without drinking a healing potion).
- **Journal tab** in the character panel (K): every quest with who asked, the reward, a progress bar (kills, or matching items in your bag), a tick box for places, and an **Abandon** button. A chat note tells you when a quest is ready.
- Config: "Guide quests" section in the world settings (on/off, slots, XP, coins, Hard gem). Dev command: `/rpg quests new|ready|list|clear`.

## What's new in 0.2.49

- **Weapon proficiency is slower early on.** Every weapon web level now also costs a flat 4,000 XP on top of the curve (config: Weapon proficiency flat XP per level). Filling tier 1 (the first 14 levels) takes about 3.3 times as long as before; maxing a web takes about 20% longer overall. Mining and Fishing are unchanged.

## What's new in 0.2.48

- **Scan+ shows buffs.** Party panels get a row of buff icons under each bar (up to 8, then "+N") with time left under each icon. A party member you clicked into the main Scan spot shows all of them, and so does a scanned enemy or boss (its debuffs, like Poisoned or On Fire, and any buffs). Debuffs have a red frame and always come last. Hover the icons for the full list with names and times. Pets, light pets and mounts are left out for players.
- **New ability: Field Medic** (3 AP, Support): Healing potions you drink also heal allies within 40 tiles for 65% of the potion's healing. Not you, and not Lifeline's emergency drink. Multiplayer only. Unlock: Devotion 15 + drink 150 healing potions.

## What's new in 0.2.47

- **New ability: Stagger** (4 AP, Defense, Hardmode): Hits you take drain your life over 4 seconds instead of all at once, for 110% of the damage. New hits add to the drain. Knockback, invincibility and the damage reduction cap work as normal. The drain can still kill you (Guts and Lifeline still trigger). If you take more than you can heal in those 4 seconds, you still die. Unlock: Beat the Wall of Flesh + Vitality 20 + take 50,000 damage.

## What's new in 0.2.46

- **Relentless** now counts only your own weapon hits. Minion and sentry hits don't build it or count toward its unlock.
- **Lucky Strike**'s second crit now doubles the hit (was +50%).

## What's new in 0.2.45

**Eight new abilities** (Damar's ideas, 22 Dec):

- **Blood Price** (3 AP, Hardmode): -20% max life, +8% damage (adds to your other damage bonuses). Unlock: Beat the Wall of Flesh + kill 300 enemies while below half life.
- **Overchannel** (3 AP): -30% max mana, +10% magic damage. Works against effects that grow with max mana. Unlock: Intelligence 20 + use magic weapons 5,000 times.
- **Adversity** (3 AP): Each harmful debuff on you: +4% attack speed and +3% crit chance, up to 3 debuffs. Potion/Mana Sickness, Tipsy, Chaos State, Shimmer, Burning, lava fire and candles don't count. Unlock: Beat Skeletron + be hit by 1,000 debuffs.
- **Relentless** (3 AP): Each weapon hit within 2 s of your last adds +1% damage, up to +8% (minions and sentries don't count). Getting hit resets it. Unlock: Level 20 + land 50 weapon hits in a row without being hit, 20 times.
- **Overkill** (3 AP): 40% of the damage past a kill splashes onto up to 2 enemies within 10 tiles (overflow capped at half the killed enemy's max life). The splash can't crit, lifesteal or splash again. Unlock: Beat the Eater of Worlds or Brain of Cthulhu + kill 1,000 enemies in one hit.
- **War Band** (2 AP, Hardmode): +2% damage for each ally within 40 tiles, up to 3. Multiplayer only. Unlock: Beat the Wall of Flesh + kill 300 enemies with an ally nearby.
- **Lucky Strike** (3 AP, Hardmode): 4% of your critical hits crit again for double damage. Unlock: Kill 100 Bone Lees.
- **Iron Will** (2 AP): After standing still for 1 second: +8 defense and +3% damage reduction (still within the damage reduction cap). Unlock: Endurance 10 + take 1,000 hits while standing still.

**Harp heals ease Potion Sickness:** whenever a Harp or Magical Harp party heal goes off, there's a 20% chance (rolled once per heal) that every player it heals loses 20 seconds of Potion Sickness. Works in multiplayer.

## What's new in 0.2.44

**Scan on split bosses shows one bar** (reported to Damar): bosses made of several parts now show a single life bar for the whole boss, with the main boss's portrait, name and level, whichever part you hit. Covered: Eater of Worlds (all segments), Brain of Cthulhu with its Creepers, Skeletron with its hands, the Twins, Skeletron Prime with its arms, Golem, Moon Lord, the Martian Saucer, and the Destroyer and modded worms through shared life. The bar adds up every living part and empties as parts die.

## What's new in 0.2.43

**Weapon proficiency levels much slower** (Damar): each weapon web level needs 80 x (level+1)^1.45 XP (was 40 x (level+1)^1.3). That is about 3.7 times the XP overall, so maxing a web takes roughly 100 hours of hitting instead of about 27, and the later levels slow down the most. Level 10 needs about 2,600 XP (was 900), level 40 about 17,400 (was 5,000). Mining and Fishing keep their old curve. Config: Weapon proficiency XP base / exponent.

**Proficiency reset:** on first load, every character's proficiency (all weapon webs, Mining and Fishing) goes back to level 0 with no points spent, and a chat message says so.

## What's new in 0.2.42

The Runed Socket Chisel (3rd socket) is now crafted after Moon Lord at an Ancient Manipulator from 8 Luminite Bars, 10 Ectoplasm and 1 Life Fruit, since only rarity 10+ gear can take a 3rd socket (Damar).

## What's new in 0.2.41

3 sockets on rarity 10 and 11 (Moon Lord gear); rarity 6 to 9 up to 2 (Damar). The setting was renamed again, so a saved 11 resets to 10.

## What's new in 0.2.40

3 sockets now need rarity 11 (Purple) only; rarity 6 to 10 gets up to 2 (Damar). The setting was renamed, so a saved 10 resets to 11.

## What's new in 0.2.39

**Sockets by rarity:** gear of rarity 0 to 5 (and grey) can have 1 socket, rarity 6 to 9 up to 2, rarity 10 and up 3. Expert and Master items (no rarity number) get up to 2. All three are in the config. Items that already had more sockets keep their gems, but sockets past the new limit close: a gem in one does nothing and comes out **free** in the Socketing window. A chisel on an item at its limit says how many sockets its rarity allows.

**Multiplayer:** your proficiency levels and ranks now sync to other players, so teammates' copies of you (Scan snapshots, stat sub nodes) show the right values. Gems in gear already synced.

The character panel key is now set to **K** out of the box, even for players whose saved controls had it unbound (the keybind was renamed to "Open Character Panel", so tModLoader picks up the default). You can still change it in Settings > Controls > Mod Controls.

## What's new in 0.2.38

**Gems are harder to get and to level up** (Damar). Everything is in the config:
- Gem drop chance 1% + 0.015% per enemy level (was 1.5% + 0.02%), so about a third fewer drops.
- Hardmode bosses drop 1 gem (was 2).
- Combining takes **3** gems of a tier (was 2), Cursed gems included.
- Every gem recipe's materials cost 1.5x (upgrades, Hardmode crafting, Cursed).

Together that is roughly 2 to 2.5 times the kills for a top-tier gem of one type. The drop chance setting was renamed, so an old saved 1.5% resets to the new default.

Ability slots now say "Opens after you beat King Slime" and so on (was "help beat").

## What's new in 0.2.37

**Optimised builds take about three quarters of a casual build's time** (Damar's target; was about half). All of it is in the config:
- **Gem caps halved** (Gem caps, 50%).
- **Stat soft cap:** points past half of a stat's current cap count half (Stat soft cap 50%, Power past it 50%).
- **Class tweaks:** Strength +0.5% true melee per point (was 1%), Finesse +0.5% melee damage per point (was 1%, its speed and crit are unchanged), Wisdom now also gives +0.5% magic attack speed per point.
- **Boss health lowered to match** (renamed to Boss health by boss, so old saved values reset): King Slime and Eye 1x, Eater/Brain 1.2x, Queen Bee 1.3x, Deerclops 1.35x, Skeletron 1.4x, Wall of Flesh 1.55x, Queen Slime 1.7x, Destroyer 1.75x, Twins 1.95x, Prime 2.05x, Plantera 2.2x, Golem 2.6x, Duke 2.7x, Empress 2.75x, Cultist 2.65x, Moon Lord 2.75x.

**Developer commands (single player only).** Type `/rpg help` or `/rpghelp` in chat for the list (`/help` already belongs to tModLoader). `/rpg help <command>` explains one.

| Command | What it does |
|---|---|
| `/rpg help [command]` | This list, or one command's details |
| `/rpg info` | Your level, XP, cap, stat points, AP, slots and world progress |
| `/rpg level <n>` | Set your level (XP to the next level is cleared) |
| `/rpg xp <amount>` | Gain XP the normal way (level ups, Ascension past 80) |
| `/rpg stat <stat> <points>` | Set a stat's points (Deftness = Throwing) |
| `/rpg resetstats` | Refund every stat point for free |
| `/rpg ascend <points>` | Add Ascension points to spend |
| `/rpg prof <web|all> <level>` | Set a proficiency web's level (webs: melee whips guns bows throwing magic summons mining fishing) |
| `/rpg profxp <web> <amount>` | Give a web proficiency XP |
| `/rpg profreset <web|all>` | Refund a web's points for free |
| `/rpg unlock <ability|all>` | Unlock an ability, or all of them |
| `/rpg lock all` | Lock and unequip every ability |
| `/rpg counter <key> <value>` | Set an ability unlock counter (see /rpg counters) |
| `/rpg counters` | List your ability counters |
| `/rpg credit <boss|all>` | Boss kill credit for ability slots and unlocks, without the fight |
| `/rpg boss <boss>` | Spawn a boss on you (king eye eow boc bee deer skeletron wof qs destroyer twins prime plantera golem duke eol cultist ml) |
| `/rpg spawn <npc name or id> [count]` | Spawn any NPC next to you |
| `/rpg killall` | Kill every hostile NPC |
| `/rpg beat <boss|all>` | Mark a boss beaten in this world (raises the level cap) |
| `/rpg unbeat all` | Mark every boss unbeaten and leave Hardmode |
| `/rpg hardmode <on|off>` | Turn Hardmode on (spreads Hallow) or off |
| `/rpg event <goblin|frost|pirates|martians|bloodmoon|eclipse|pumpkin|frostmoon|stop>` | Start or stop an event |
| `/rpg time <day|noon|night|midnight>` | Set the time |
| `/rpg gem <gem|all> <tier 1-11> [count]` | Give gems (tier 11 = Cursed) |
| `/rpg chisel [count]` | Give Socket Chisels and Runed Socket Chisels |
| `/rpg item <name or id> [count]` | Give any item |
| `/rpg banners <all|none>` | Earn every banner, or clear them |
| `/rpg heal` | Full life and mana, debuffs cleared |
| `/rpg god` | Toggle invulnerability |
| `/rpg ammo` | Toggle unlimited ammo |
| `/rpg world` | Same as /rpgtest world: every boss beaten |

## What's new in 0.2.36

- **Minions and Sentries are now one Summons web.** It has two sides: **Minions** on the left (keystones Swarm Tactics and Protective Pack, capstone Legion) and **Sentries** on the right (keystones Killzone and Fortify, capstone Architect). Each side has 10 nodes, and its sub nodes boost only that side's summons (brawler, shooter and growing minions, or turrets and traps and auras). Main nodes help every summon. One shared point pool (168), one weapon level trained by minion and sentry hits, and one capstone for the whole web. Characters keep the higher of their old Minions and Sentries levels, and get their points back free to spend again. Dropped from the old webs: Alpha Bond, Pack Leader, Martyr, Lifelink, Long Watch, Overclock, Turret Haste, Decoy, Overcharge and Kindred Life / Reinforced Frame.

## What's new in 0.2.35

Balance pass from the [balancing plan](https://claude.ai/artifact/4gyiRjNmkTZPXDntFAGpRD), plus the abilities update.

- **9 ability slots.** They open at level 5, after King Slime, at level 30 (the cap before the Wall of Flesh), after your first mechanical boss, after all three mechanical bosses, after Plantera, after Golem, at level 80 and after the Moon Lord. Each one counts on its own. The Abilities tab shows them in two rows.
- **More AP.** AP now rises evenly to 30 by level 80 (was 17 by level 70), so the extra slots can be filled. Aptitude still adds up to +5 on top.
- **Weapon proficiency levels faster.** Weapon webs use the gentler gathering curve (40 x (level+1)^1.3 XP per level), so level 84 takes about 27 hours of hitting instead of about 150, and capstones are reachable by the Moon Lord.
- **Strength:** +1% true melee damage per point (was 2%), and it now adds to your other melee damage bonuses instead of multiplying on top of them.
- **Ascension:** each point costs 5% more than the first (was 15%). 25 points take about 12,500 level-80 kills (was about 22,000).
- **Boss health retuned** to the new player power (% of vanilla at the boss's own level): King Slime 105, Eye of Cthulhu 110, Eater/Brain 130, Queen Bee 140, Deerclops 145, Skeletron 150, Wall of Flesh 170, Queen Slime and Destroyer 185, Twins 200, Prime 210, Plantera 240, Golem 275, Duke Fishron 290, Cultist 295, Empress and Moon Lord 300. Old saved values are dropped (config "Boss health table").
- **Some abilities are a little harder to earn:** Opening Strike 2,500 kills, Coup de Grâce 650 crit kills, Exploit Weakness and Aerial Ace 400, Lingering Venom 750, Counterbalance 400 yoyo kills, Bounty Hunter 30 Elites, Slayer 13 Hardmode bosses. Battle Trance also needs 300 goblin kills, Heroics and Attunement 3 mechanical boss kills, Air Step 300 airborne kills, Guts 500 hits taken. Anything you already unlocked stays unlocked.

## What's new in 0.2.34

- **Minion and sentry webs work while the summons are out.** Their "while holding" nodes, the per-minion keystones (Pack Leader, Protective Pack, Lifelink) and the sentry nodes (Turret Haste, Fortify, sentry defense and damage reduction) now count while that kind of summon is out, staff in hand or not. Sub nodes for a kind of minion (brawler, shooter, growing, turrets, traps and auras) count while one of that kind is out.
- **Gems in a summon staff work on its summons.** Precision, Ferocity, Edge, Might, Thirst and Impact socketed in a minion or sentry staff boost only that staff's minions or sentries, whether you hold the staff or not. They don't add to your own stats, and each stays within its gem cap on top of what your other gear gives. Edge on a summon scales with how often it hits, like weapon speed. A Cursed one keeps its curse while its summons are out.
- **Minions and sentries can crit.** They crit with your own crit chance (config: Minion crit chance, 100% of yours by default; the toggle turns it off) plus any Precision gems in their staff, and share your crit damage. Ferocity in the staff adds crit damage for its summons only.
- **Pitch Perfect** (the Bard ability) now needs Devotion 14 (was 10).

## What's new in 0.2.33

- Socketing window: long item names, gem names and effects (Cursed gems, removal costs) shrink to fit inside the window instead of running past its edge.

## What's new in 0.2.32

- **Socketing window fixed.** It is now solid instead of see-through, each socket shows its gem on one line and the effect and removal cost on a second, so nothing runs past the edge, and it can stay open with a chest: while a chest is open, the window moves to the right of the chest's buttons instead of covering its slots.
- **Party Scan life bar:** gold segments now mean Life Fruit only, one segment per fruit eaten, like the game's own bar. A teammate with 450 life from stats and no fruit shows an all-red bar. The bar still drains with current life, gold included (the gold segments are on the left, so they empty last, as in vanilla). The fruit count is sent with the level sync in multiplayer.

## What's new in 0.2.31

- **Cursed gems**, a tier above X. A Cursed gem gives 1.5x its tier X bonus and, while one is socketed, raises that gem's total cap by 20%. Every Cursed gem also carries a **curse** that always applies and adds up with each one you socket (Cursed Precision: +18% crit chance, -5% max life). Craft one from two tier X gems, 10 Lunar Bars, 15 Souls of Night and 5 Ectoplasm at an Ancient Manipulator after Moon Lord. After Plantera they also drop from enemies of level 50 and up, at half the normal gem drop chance. Stasis has no Cursed version. See **Cursed gems** under Socket gems. Config: Cursed gem power, cap raise, drop chance and lowest enemy level.
- **More proficiency points.** Each weapon proficiency level now gives **2 points** (Mining and Fishing still 1), and a weapon web holds up to **168 points** (was 90). That is one full branch to its capstone (92 points with the centre) plus about 87% of a second branch, and never enough to finish the second. Nothing in your web changes, you just get more points. Config: Weapon web point cap, Weapon web points per proficiency level.
- **New ability: Counterbalance** (2 AP, Combat): +1.5% yoyo damage for each kind of counterweight you have **equipped** as an accessory (the six colours, and the Yoyo Bag counts as one). Carried ones don't count. Unlock: kill 300 enemies with a yoyo.
- **Overview:** the Dmg / Crit / Speed heads in "By damage type" have their own line, so "Dmg" no longer sits on the title, and numbers shrink to fit when a label is long.
- **Gem rebalance.** Gem tiers now grow slowly at first (tier III is about 10% of the way to tier X, was 22%). **Edge** gives +20 at tier X (was 30, cap 40, was 60) and scales with weapon speed, so fast guns like the Minishark no longer get the full bonus on every bullet. **Renewal** gives 4 HP/s at tier X (was 6, cap 8, was 12). Other tier X values and caps are unchanged.
- **Caps open with progress.** Every gem cap and the 75% damage reduction cap start at 40% of their full value and rise with each boss, reaching 100% after Moon Lord.
- **Scan** now reads "Shows the portrait, level and life bar of enemies and allies".

## What's new in 0.2.30

- **No more crossing links.** Wherever two links in a weapon web crossed, they now meet at a shared junction sub node (either main node behind it opens it, and it leads on to both nodes ahead). Weapon webs have 106 nodes (40 main, 66 sub). Because the webs changed, every character gets its proficiency points back once to re-spend (free), with a chat note.

## What's new in 0.2.29

- **Debuffs remember who applied them.** Every debuff on an enemy now records the player who put it there: weapons, projectiles, whips, minions, sentries, accessories like the Magma Stone and gem effects all count. **Virulence** and **Lingering Venom** now only boost your own debuffs, so a teammate's poison doesn't count for you (and yours doesn't count for them). Works in multiplayer.

## What's new in 0.2.28

- **Two damage-over-time abilities.** **Virulence** (3 AP): your damage-over-time debuffs (poison, fire, bleeding...) deal 10% more damage. Unlock: kill 1,000 enemies that have a debuff, and reach level 20. **Lingering Venom** (2 AP): debuffs you inflict on enemies last 20% longer. Unlock: kill 600 enemies that have a debuff.
- **Bosses keep their own level.** A boss fought early keeps its full level and boosts, so an underlevelled player gets the underlevel penalties (Damar's call). The Skeletron level cap fix stays.

## What's new in 0.2.27

- **Boss balance by boss.** Every vanilla boss now has its own health, damage and defense multiplier (config tables). Health sits midway between an optimised and a casual build's damage, capped so a casual build is never much more than about 25% slower than vanilla: from 1.4x health at the Eye of Cthulhu to 5x at Moon Lord, damage 1.2x to 2.25x, defense 1.1x to 1.6x. An optimised build still wins clearly faster. Full table under "Boss levels".
- **Skeletron cap fix.** The level cap after the Eater of Worlds / Brain of Cthulhu is now 24 (was 22, below Skeletron's level 24).

## What's new in 0.2.26

- **Roomier skill webs.** The round weapon webs are spread out: nodes sit further apart, the web uses the full width of its box, sub-node dots slide along their links to the spot with the most room, and nodes are a little smaller. Zooming in now spreads the nodes apart faster than it grows them.
- **Mouse wheel zoom on the web.** Scrolling over the web zooms in and out around the cursor (the + / - buttons still work).
- **No scrolling behind the character panel.** While the cursor is over the panel, the wheel no longer scrolls the hotbar or the crafting list.

## What's new in 0.2.25

* **New skill webs for all ten weapon types:** round webs with three branches (Fury, Tempo, Guard), two keystones and one capstone per branch, and small 1-point **sub nodes** on every link that boost one weapon group (shortswords, spears, yoyos, shotguns, staves and so on). Two sub nodes per web give **+1 to a stat**. See [Weapon proficiency](#weapon-proficiency-skill-webs) for every node.
* **12 new keystones** (two per branch now), for example Blood Frenzy, Flow State and Unbreakable on Melee, Overheat and Recoil Step on Guns, Surge and Spellthief on Magic.
* **Point caps** are now 90 per weapon web and 50 for Mining and Fishing. You still can't fill a web, and still only one capstone per web.
* **Free proficiency respec** once for existing characters, because the old webs are gone.
* Axes and hammers train Melee, pickaxes and drills train Mining. Boomerangs and the Shadowflame Knife stay in Melee. Odd Melee weapons are called **special weapons**, odd guns **specialty weapons**.
* **Damage reduction cap:** total damage reduction, from this mod and the game together, can't go above **75%** after Moon Lord (config: Damage reduction cap); since 0.2.31 it opens with progress like the gem caps (30% at the start, 48% in Hardmode). The Overview tab shows your damage reduction against the cap.
* Config: *Proficiency max nodes* is replaced by *Proficiency max points* and *Proficiency gathering max points*.

## What's new in 0.2.20 to 0.2.24

* Looking at a teammate's profile is view-only: no + buttons, resets, equip or loadout buttons.
* The banner buff's enemy list no longer flickers.
* Menu cleanup: darker unselected filters, a small **Hide locked** checkbox, a padlock badge on locked abilities, level-locked web nodes drawn darker, square + buttons, tidy damage-type columns, and long text that shrinks or scrolls instead of being cut off.
* The hearts under the Scan bar are the game's Fancy hearts, each one shrinking as its part of the bar drains.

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
3. Start tModLoader, open **Workshop > Manage Mods**, enable **Vanilla RPG Experience**, and click **Reload Mods**.

**From source (if the quick way says the mod was built for a different tModLoader version)**
1. Put this repo's files in a folder called `RPGLeveling` inside the `ModSources` folder, which sits next to `Mods`, so you get `ModSources/RPGLeveling/build.txt`. You can download the repo as a zip from GitHub (**Code > Download ZIP**) and rename the unzipped folder, or clone it:
   * Windows: `git clone https://github.com/OnlineID463/RPG-LEVELING "%USERPROFILE%\Documents\My Games\Terraria\tModLoader\ModSources\RPGLeveling"`
   * Linux: `git clone https://github.com/OnlineID463/RPG-LEVELING ~/.local/share/Terraria/tModLoader/ModSources/RPGLeveling`
   * macOS: `git clone https://github.com/OnlineID463/RPG-LEVELING ~/Library/Application\ Support/Terraria/tModLoader/ModSources/RPGLeveling`
2. In tModLoader open **Workshop > Develop Mods**, find Vanilla RPG Experience and click **Build + Reload**. Building needs the .NET 8 SDK, which tModLoader offers to install the first time if it's missing.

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
| Eater of Worlds / Brain of Cthulhu | 24 | 15 |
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
| Strength | +1% melee dmg, +1% knockback, +1% true melee dmg | swords that hit directly |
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

XP after 80 fills a second bar, much slower than levels. Every XP source counts (kills, bosses, mining, Angler quests, event rewards). The first Ascension point costs two max-level level-ups (about 315 same-level kills) and each point after costs 5% more than the first: the 10th about 460 kills, the 20th about 610. The Ascension tab appears in the menu after your first point. Ascension points count double in respec costs. Max 25 per stat. (Config: Ascension point cost 2, Ascension cost growth 5%.)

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

Passive abilities you unlock through your own play and equip in the Abilities tab of the menu (K). 117 in all, including a Class ability for each class stat; many others also need points in a related stat. **Loadouts:** each character has 4 ability loadouts (buttons 1 to 4 at the top of the tab, or the **Next Ability Loadout** key, L by default). Loadout 1 is open from the start; 2 opens at level 11, 3 at level 33 and 4 at level 55 (config). The lit one is what you're wearing, and equipping or removing an ability changes it. Switching follows the normal rules (unlocked, enough AP and slots, not during a boss fight); anything that doesn't fit is left out and named in chat. Locked abilities are shaded with a padlock over their icon and their unlock requirements in amber; the **Hide locked** button hides them. Filter buttons above the list (All, Offense, Defense, Support, Mobility, Utility, Mining, Fishing, Building, Class, Events) narrow it down: pick one or more, and an ability shows if it fits any of them (many fit several, e.g. Guardian Aura is Defense, Support and Class).

* **AP (Kingdom Hearts style):** each ability costs Ability Points. You have 1 AP, rising evenly to 30 at level 80, about one more every 2.8 levels. The Aptitude Ascension stat adds 0.5 AP per point past that cap; only whole AP can be spent, so a half waits for the next point. Strong abilities cost 4 to 6 AP so no build can stack all of them. Config: AbilityBaseAP, AbilityMaxAPFromLevels, AbilityFullAPLevel.
* **Slots open one by one (9 max):** level 5, King Slime, level 30, your first mechanical boss, all three mechanical bosses, Plantera, Golem, level 80, Moon Lord.
* **No swapping in boss fights:** abilities can be changed any time, even mid-fight, except while a boss is alive.
* **Hidden until Hardmode:** Scan+, Riptide, Air Step, Deep Delver, Plunder, Harvest Moon, Frostbite, Eternia Ward, Sunspot, Long Arms, Blood Price, War Band, Lucky Strike and Stagger can only be earned in Hardmode, so they are left out of the list before then.
* **Unlocks are per player.** Kill, boss and event credit goes to everyone who took part (hit the enemy or was within XP share range), not only the player with the last hit. Mining, fishing, potions and similar count only your own actions.
* **Scan** shows a panel at the top of the screen, beside the hotbar, with the enemy's portrait, level and life bar. It moves right while your inventory is open. Hover the panel and click the small move icon in its top-right corner to drag it anywhere; click it again to lock it, or right-click it to put the panel back. The position is saved per character. Scan+ adds the enemy's defense and contact damage, and buff icons (see What's new in 0.2.48). An enemy 20 or more levels above you shows its level as a red **Lv ???** (client config: Scan hides levels this far above you); a grey **Lv ?** means its level hasn't reached you from the server yet.
* **Multiplayer Scan:** a player you hit in PvP shows in the Scan panel marked **Enemy** (it drops off 10 s after your last hit). With **Show party Scan** on (client config), up to 3 of your closest party members who would be on screen at the widest zoom show as smaller panels on the left, under the buffs, moving down while your inventory is open. Click a party member's portrait to open a read-only **snapshot** of their whole character panel as it was at that moment: Stats, Proficiency webs, Abilities, Banners and Overview. Nothing can be spent or changed; **Back to mine** or closing the menu returns to your own. The ribbon at the top of the character panel shows whose panel it is.

| Ability | Type | AP | Effect | Unlock |
|---|---|---|---|---|
| Scan | Combat | 1 | Shows the portrait, level and life bar of enemies and allies | Reach level 5 |
| Bloodrush | Combat | 4 | Your kills heal 0.8% of max life (once a second) | Kill 1,000 enemies + Devotion 10 + defeat the Eater of Worlds or Brain of Cthulhu 10 times |
| Coup de Grace | Combat | 3 | +8% damage to enemies below 15% life | Finish 500 enemies with a critical hit |
| Counterbalance | Combat | 2 | +1.5% yoyo damage for each kind of counterweight you have equipped (Yoyo Bag counts as one) | Kill 300 enemies with a yoyo |
| Blood Price | Combat | 3 | -20% max life, +8% damage (adds to your other damage bonuses) | Beat the Wall of Flesh + kill 300 enemies while below half life |
| Overchannel | Combat | 3 | -30% max mana, +10% magic damage. Works against effects that grow with max mana | Intelligence 20 + use magic weapons 5,000 times |
| Adversity | Combat | 3 | Each harmful debuff on you: +4% attack speed and +3% crit chance, up to 3 debuffs. Potion/Mana Sickness, Tipsy, Chaos State, Shimmer, Burning, lava fire and candles don't count | Beat Skeletron + be hit by 1,000 debuffs |
| Relentless | Combat | 3 | Each weapon hit within 2 s of your last adds +1% damage, up to +8% (minions and sentries don't count). Getting hit resets it | Level 20 + land 50 weapon hits in a row without being hit, 20 times |
| Overkill | Combat | 3 | 40% of the damage past a kill splashes onto up to 2 enemies within 10 tiles (overflow capped at half the killed enemy's max life). The splash can't crit, lifesteal or splash again | Beat the Eater of Worlds or Brain of Cthulhu + kill 1,000 enemies in one hit |
| War Band | Combat | 2 | +2% damage for each ally within 40 tiles, up to 3. Multiplayer only | Beat the Wall of Flesh + kill 300 enemies with an ally nearby |
| Lucky Strike | Combat | 3 | 4% of your critical hits crit again for double damage | Kill 100 Bone Lees |
| Iron Will | Defense | 2 | After standing still for 1 second: +8 defense and +3% damage reduction (still within the damage reduction cap) | Endurance 10 + take 1,000 hits while standing still |
| Stagger | Defense | 4 | Hits you take drain your life over 4 seconds instead of all at once, for 110% of the damage. New hits add to the drain. Knockback, invincibility and the damage reduction cap work as normal. The drain can still kill you (Guts and Lifeline still trigger) | Beat the Wall of Flesh + Vitality 20 + take 50,000 damage |
| Field Medic | Support | 3 | Healing potions you drink also heal allies within 40 tiles for 65% of the potion's healing. Not you, and not Lifeline's emergency drink. Multiplayer only | Devotion 15 + drink 150 healing potions |
| People Person | Support | 3 | Each town NPC within 40 tiles (pets and town slimes count, up to 5): +1% XP, +1% damage and +0.5 life regen per second | Complete 40 quests for any NPC, quest chain steps included (quests done before 0.2.52 count) |
| Last Stand | Combat | 3 | +6% damage while below 20% life | Beat a boss while below 20% life |
| Aerial Ace | Combat | 2 | +5% damage while in the air | Kill 300 enemies while airborne + Agility 10 |
| Battle Trance | Combat | 4 | 10 kills within 10 seconds gives +6% attack speed for 6 seconds | Defeat the Goblin Army + Agility 15 |
| Bounty Hunter | Combat | 2 | +25% XP from Elite enemies and +15% XP from bosses | Kill 25 Elite enemies |
| Giant Slayer | Combat | 3 | +6% damage to enemies 5 or more levels above you | Beat 5 bosses while 5+ levels below them |
| Opening Strike | Combat | 4 | +12% damage on your first hit against an enemy at full life | Kill 2,000 enemies |
| Quick Change | Combat | 3 | Hitting with a different damage type than your last weapon gives +8% damage for 3 s. Each type can do this once every 6 s. Whips count as summon; minions and sentries don't count | Kill 200 enemies with each of 3 damage types |
| Ambush | Combat | 3 | Once every 18 s, your next weapon hit deals +40% damage. Getting hit makes it ready again at once. After 4 s without attacking or being hit, enemies are less likely to target you | Agility 10 + kill 150 enemies from behind |
| Cavalier | Combat | 3 | +5% damage and +4 defense while riding a mount. Half of that on mounts that can fly forever, and nothing in minecarts | Kill 400 enemies while riding a mount |
| Unburdened | Combat | 4 | Each empty armor slot gives +4% damage and +7% movement speed. Vanity slots don't matter | Kill 500 enemies with an armor slot empty |
| Solo Act | Combat | 3 | Whips deal +20% damage while you have no minions or sentries out | Command 15 + kill 500 enemies with a whip |
| Mixed Battery | Combat | 2 | Sentries deal +3% damage for each different kind of sentry you have out, up to +12% | Command 12 + kill 300 enemies with sentries |
| Hookshot | Movement | 2 | Letting go of a grappling hook gives +20% movement speed for 2 s, and your first weapon hit in that time deals +6% damage | Agility 10 + grapple 1,000 times |
| Home Turf | Defense | 2 | During invasions and events, being within 60 tiles of your bed gives +6 defense and +2 life per second. Not while another boss is around | Place 10,000 blocks + defeat 3 invasions |
| Rescuer | Utility | 4 | When a teammate dies, a ring marks the spot. Stand in it for 3 s to bring them back there with 30% life. Once per player per boss fight, and not for Hardcore characters. Multiplayer only | Devotion 15 + defeat 50 bosses with an ally nearby |
| Outbreak | Combat | 3 | When an enemy dies, the debuffs you put on it jump to up to 3 enemies within 12 tiles, for half the time they had left | Kill 1,000 enemies that have a debuff + defeat Queen Bee |
| Blood Magic | Combat | 4 | When you don't have enough mana, magic weapons take the rest from your life instead: 1 life for every 2 mana, but never below 20% life. Those spells deal +10% damage | Intelligence 15 + use magic weapons 2,000 times |
| Deflect | Combat | 4 | The first swing after you click with a melee weapon parries for 0.33 s: hits from the front are blocked, attackers take double the damage back (up to 1,000) and shots fly back. Ready again 2 s after. Autoswing doesn't trigger it | Endurance 10 + kill 1,500 enemies with melee weapons |
| Raise Dead | Combat | 4 | Every 10 kills, the last enemy you killed rises as a ghost and fights for you for 10 s. Minion damage bonuses apply. Takes no minion slot. Bosses can't be raised | Spirit 15 + kill 1,000 enemies with minions |
| Pincushion | Combat | 3 | Thrown weapons stay stuck in an enemy, up to 8. Stop throwing for 1 s and they all rip out, each dealing 40% of its hit again. Explosives don't stick | Deftness 12 + kill 1,000 enemies with thrown weapons |
| Payback | Combat | 4 | Damage you take from enemies is stored, up to half your max life. Once it's full, your next melee hit releases a blast for 5 times that much within 15 tiles | Endurance 15 + take 20,000 damage |
| Spellweaver | Combat | 3 | Hit with 3 different magic weapons within 6 s, and the third sets off a burst for 150% of its damage within 6 tiles (8 s cooldown) | Intelligence 12 + use magic weapons 3,000 times |
| Soul Link | Utility | 3 | You take 30% of the damage your nearest ally within 40 tiles would take, and half of your life regeneration also heals them. Stops at 25% life or less. Multiplayer only | Devotion 12 + kill 300 enemies with an ally nearby |
| Volatile Brew | Utility | 4 | Right-click with a buff potion, flask or healing potion to throw it (10 s cooldown). You and allies within 6 tiles get a buff or flask for half its time, and enemies get a matching debuff for 6 s. A healing potion heals its full amount and gives Potion Sickness. Anyone already sick heals 1% of it, and is sick for 1 s longer | The first 2 steps of the Witch Doctor's quest chain + Wisdom 10 + drink 150 buff potions |
| Guard Dogs | Combat | 3 | When an enemy hits you, your minions all go for it for 4 s and deal +25% damage to it. Afterwards they go back to the target they had | Spirit 15 + kill 1,000 enemies with minions |
| Mana Ward | Defense | 4 | A quarter of the damage you take comes out of your mana instead, at 2 mana for each life saved. It stops working when you run out of mana. Dodged hits cost nothing | Wisdom 15 + take 500 hits from enemies while holding a magic weapon |
| Grudge | Combat | 2 | +8% damage to the last boss that killed you, until you beat it. Dying to a boss's minions or debuffs counts too. The chat tells you who you hold it against | Die to bosses 10 times |
| Tag Team | Combat | 2 | +2% damage to an enemy for each other player who hit it in the last 3 seconds, up to 3 players. Multiplayer only | Kill 300 enemies with an ally nearby |
| Tamer | Utility | 3 | Your pet and your light pet each give a small bonus. Every pet has its own, and light pets help with things like mining, building and fishing | Use 15 different pets or light pets |
| Demolitionist | Combat | 3 | Your explosives deal you 25% of their damage, have a 25% bigger blast and can't break blocks | Defeat Skeletron, and kill 300 enemies with explosives |
| Brewmaster | Utility | 3 | Your buff potions last 50% longer and are 25% stronger, but only 4 at once: a new one replaces the oldest. Food, flasks, healing and mana potions, songs and buffs from other players don't count | Craft 100 potions, and drink 300 buff potions |
| Mixed Magazine | Combat | 3 | Your shots take turns through every kind of ammo in your ammo slots that fits the weapon. Hitting an enemy with 2 kinds within 3 seconds gives +8% ranged damage against it, and 3 kinds give +12%. Uses up your expensive ammo too | Dexterity 12, and carry 4 kinds of arrows, bullets, rockets or darts at once |
| Lancer | Combat | 3 | Running with a spear or lance in hand builds a charge over 2 seconds. Your next hit with it spends the charge for up to +40% damage and double knockback. The charge fades 3 seconds after you stop running | Finesse 15, and kill 750 enemies with spears or lances |
| Scan+ | Combat | 2 | Scan also shows the enemy's defense and contact damage | Defeat Martian Madness |
| Heavy Blows | Class | 2 | +15% melee knockback and +3% true melee damage | Strength 20 |
| Momentum | Class | 2 | +5% melee speed while moving | Finesse 20 |
| Steady Aim | Class | 2 | +4% ranged damage while standing still | Dexterity 20 |
| Quick Hands | Class | 2 | +6% throwing speed | Deftness 20 |
| Arcane Focus | Class | 2 | +4% magic damage while above 50% mana | Intelligence 20 |
| Meditation | Class | 2 | +20% mana regeneration while not attacking | Wisdom 15 |
| Mana Flow | Class | 1 | Once you stop casting and your mana starts coming back, it comes back twice as fast for 2 s. Mana Sickness is 25% shorter | Wisdom 5 + use magic weapons 500 times |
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
| Pitch Perfect | Utility | 3 | Playing an instrument rolls a random song buff (30 s) for you and players within 50 tiles; 12 s cooldown per instrument. Bell: Shine/Lifeforce/Ironskin. Ivy: Titan/Regeneration/Water Walking. Rain Song: Thorns/Wrath/Swiftness. Stellar Tune: Rage/Endurance/Battle. The Axe: Thorns/Titan/Wrath. Drum Set: Heartreach/Gravitation/Featherfall for 3 min, 30 s cooldown. Harp and Magical Harp roll from 10 weighted buffs (Magical Harp leans a little more to strong ones) and heal the party 30 / 45 HP on use, every 40 s (each heal has a 20% chance to take 20 s off every healed player's Potion Sickness); each Magical Harp crit brings that heal back 5 s sooner. Hits with Magical Harp, The Axe or Stellar Tune have a 10% (40% on crit) chance to replay the song early, 8 s cooldown | Play instruments 200 times + Devotion 14 |
| Plunder | Events | 3 | +8% coins from enemies | Defeat the Pirate Invasion + Take part in a Flying Dutchman kill |
| Harvest Moon | Events | 3 | +5% damage at night | Reach wave 15 of the Pumpkin Moon |
| Frostbite | Events | 3 | Hits have a 6% chance to inflict Frostburn | Reach wave 15 of the Frost Moon |
| Eternia Ward | Events | 2 | Sentries deal 5% more damage | Win the Old One's Army at tier 3 + Command 15 |
| Sunspot | Events | 3 | +3% critical strike chance during the day | Kill 3 Mothrons |

## Overview tab

The Overview tab of the menu shows your totals with your current gear, held weapon and buffs: max life, life regen, defense and how much it blocks per hit, damage reduction, dodge, healing received, lifesteal, movement and run speed, luck, breath; for the held weapon its damage, crit chance, crit damage, attacks per second, knockback and armor penetration; max mana, mana cost, minion and sentry slots; and damage, crit and attack speed for each damage type, plus boss damage and whip range.

## Socket gems (21 types, tiers I to X, plus Cursed)

Taking a gem out of a socket costs 10 silver x tier squared (tier I 10s, tier V 2g 50s, tier X 10g; config Gem removal cost %, 0 = free). Stasis is free to remove. Stasis is a single-tier gem that never drops: craft it at a Work Bench from 1 Amethyst and 20 Stone Blocks. Gear that comes out of a boss Treasure Bag (Expert and Master) arrives with a random gem already in its first socket, rolled with the drop weights from the gems that fit it (config: Treasure Bag gear comes socketed). The gem can be taken out at a Tinkerer's Workshop.

Gems go into sockets on your gear. Right-click a **Tinkerer's Workshop** to open the Socketing window.

Every weapon, armor piece and accessory starts with **1 socket** and can be opened up to **3**, one item at a time. **How many depends on the item's rarity (0.2.39):** rarity 0 to 5 (and grey) 1 socket, 6 to 9 up to 2, 10 and 11 (Red, Purple: Moon Lord gear) 3; Expert and Master items up to 2 (config: Two sockets from rarity, Three sockets from rarity, Sockets on Expert and Master items):

| Opens | Item | Recipe (at a Demon or Crimson Altar) |
|---|---|---|
| Socket 2 | **Socket Chisel** | 8 Demonite/Crimtane Bars, 6 Shadow Scales/Tissue Samples, 3 Fallen Stars |
| Socket 3 | **Runed Socket Chisel** (after Moon Lord, Ancient Manipulator) | 8 Luminite Bars, 10 Ectoplasm, 1 Life Fruit |

To use one, hold it in the Socketing window and left-click any socket on the item. A gem already in that socket stays. Each gem only fits certain gear (config: Gems only fit some gear): weapon gems on weapons, tools and accessories, armor gems on armor and accessories, and a few on accessories only (see What's new). One gem of each type per item. Weapon gems work while the weapon is held, except in a minion or sentry staff: there Precision, Ferocity, Edge, Might, Thirst and Impact work on that staff's summons while they are out, held or not, and not on you (each still within its gem cap, on top of your other gear). Totals from all your gems are capped so stacking can't break the game.

| Gem | Fits | Tier I | Tier X | Cap (all gems, full) |
|---|---|---|---|---|
| Precision (crit chance) | Weapons | +1% | +9% | 15% |
| Ferocity (crit damage) | Weapons | +5% | +22.5% | 37.5% |
| Edge (flat damage, at a 20-tick weapon) | Weapons | +1 | +12 | 20 |
| Might (% damage) | Weapons, accessories | +1% | +9% | 15% |
| Resilience (damage reduction) | Armor | +1% | +7.5% | 12.5% |
| Fortitude (defense) | Armor | +1 | +12 | 20 |
| Haste (attack speed) | Weapons, accessories | +1% | +7.5% | 12.5% |
| Swiftness (move speed) | Armor, accessories | +2% | +12% | 20% |
| Vigor (max life) | Armor, accessories | +10 | +60 | 100 |
| Arcana (max mana) | Armor, accessories | +5 | +30 | 50 |
| Renewal (life regen) | Armor, accessories | +0.5/s | +2.4/s | 4/s |
| Thirst (lifesteal, weak) | Weapons | 0.3% | 1.5% | 2.5%, max 12 HP/s |
| Mending (healing received, not potions) | Armor, accessories | +2% | +12% | 20% |
| Brambles (thorns) | Armor | 5% | 30% | 50% |
| Insight (experience from kills and mining) | Accessories | +2% | +12% | 20% |
| Stasis (no experience at all) | All gear | one tier only | | |

**Top tier held to 60% of a cap (0.2.53):** one gem gives at most 60% of its type's full cap, so filling a cap takes two high-tier gems. The Tier X column above shows this (config: Top gem's share of a full cap; 100 turns it off). Cursed gems still use the old tier X values.

**Gem caps halved (0.2.37):** the full caps above are already at the new 50% setting (config: Gem caps, 50; 100 brings back the old caps). Optimised builds now reach about three quarters of the time a casual build needs, not half.

**Tier curve (0.2.31):** tiers grow slowly at first and faster near the top (config: Gem tier curve, 1.5; 1 = a straight line). Tier I and X are as listed. Edge, for example: I 1, II 1.4, III 2.2, IV 3.1, V 4.3, VI 5.6, VII 7, VIII 8.5, IX 10.2, X 12. Vigor: 10, 12, 15, 20, 25, 31, 37, 44, 52, 60.

**Edge and weapon speed:** Edge is listed for a weapon with a 20-tick use time. Faster weapons get less per hit and slower ones more (x0.25 to x2), so its damage per second is about the same on every weapon (config: Edge gem reference use time; 0 turns it off). A tier III Edge gives a Minishark about +0.9 per bullet.

**Caps open with progress (0.2.31):** every gem total cap, and the damage reduction cap, starts at 40% of its full value and rises evenly with each boss milestone: 40% at the start, 46% after the Eye, 52% after the evil boss, 58% after Skeletron, 64% in Hardmode, 70% / 76% after one / all mechanical bosses, 82% after Plantera, 88% after Golem, 94% after the Cultist and 100% after Moon Lord (config: Caps grow with progression, Caps at the start). Item tooltips show the cap right now.

### Cursed gems (a tier above X)

A Cursed gem is stronger than tier X but always costs you something. One Cursed gem gives **1.5x its tier X bonus**, and while at least one of a type is socketed, that type's total cap rises by **20%**. Every Cursed gem also carries a **curse** that always applies, even past the cap, and stacks: two Cursed gems give the curse twice. Max life loss is limited to 90% and never takes you below 20 life.

**Getting them:** craft one from **three tier X gems** of the same type, **15 Lunar Bars, 22 Souls of Night and 8 Ectoplasm** at an **Ancient Manipulator** after Moon Lord. After **Plantera** they also drop from enemies of **level 50 and up**, at **half** the normal gem drop chance (Elites and bosses: 50%), with the gem type rolled by the same drop weights. Cursed gems fit the same gear as their normal type. Stasis has no Cursed version. Config: Cursed gem power (150% of tier X), Cursed gem cap raise (20%), Cursed gem drop chance (50% of normal), Cursed gem lowest enemy level (50).

| Cursed gem | Bonus | Cap with one socketed | Curse (per gem) |
|---|---|---|---|
| Precision (crit chance) | +18% | 18% | -5% max life |
| Ferocity (crit damage) | +75% | 45% | +5% damage taken |
| Edge (flat damage) | +30 | 24 | -5% attack speed |
| Might (% damage) | +22.5% | 18% | -5% max life |
| Resilience (damage reduction) | +15% | 15% | -8% movement speed |
| Fortitude (defense) | +30 | 24 | -8% movement speed |
| Haste (attack speed) | +15% | 15% | -6 defense |
| Swiftness (move speed) | +30% | 24% | -6 defense |
| Vigor (max life) | +225 | 120 | -1 life regen per second |
| Arcana (max mana) | +90 | 60 | +5% mana cost |
| Renewal (life regen) | +6/s | 4.8/s | -5% max life |
| Thirst (lifesteal) | +4.5% | 3% | -1 life regen per second |
| Mending (healing received) | +37.5% | 24% | -5% damage |
| Brambles (thorns) | +75% | 60% | +5% damage taken |
| Insight (XP) | +30% | 24% | -5% damage |
| Impact (knockback) | +60% | 36% | -5% attack speed |
| Delving (mining speed) | +37.5% | 24% | -5% movement speed |
| Reach (tiles) | +6 | 3.6 | -4 defense |
| Lure (fishing power) | +30 | 18 | -4 defense |
| Fortune (luck) | +0.15 | 0.12 | -5% max life |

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

**Getting gems:** any enemy can drop one (1% + 0.015% per mob level), bosses always drop 1 (Hardmode bosses too, config: Gems per Hardmode boss). The tier that drops follows the enemy's level, but never reaches the top tier you can craft.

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

**Upgrading:** 3 gems of the same type and tier + materials at a Work Bench make the next tier (config: Gems to combine, Gem recipe material cost %; 2 and 100% were the old values):

| Make tier | Materials | Needs |
|---|---|---|
| II | 4 Fallen Stars, 15 Gel | start |
| III | 8 Gold/Platinum Bars, 8 Fallen Stars | start |
| IV | 12 Demonite/Crimtane Bars | Eye of Cthulhu or evil boss |
| V | 30 Bones, 8 Hellstone Bars | Skeletron |
| VI | 9 Souls of Light, 9 Souls of Night | Wall of Flesh |
| VII | 9 Hallowed Bars, 4 each Soul of Might/Sight/Fright | all mechanical bosses |
| VIII | 12 Ectoplasm, 6 Chlorophyte Bars | Plantera |
| IX | 9 Beetle Husks | Golem |
| X | 9 Luminite Bars | Moon Lord |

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

### Dying
Dying costs part of your **progress toward the next level**: 7% in Classic, 10% in Expert, 12% in Master. You never lose a level.

- **Winning it back:** the enemy that killed you holds half of what you lost, and killing it gives you exactly that amount. No XP bonus applies to it.
- **Finding it:** Scan shows "Holding X XP" on it. A shot counts for the enemy that fired it, and a boss's part or worm segment for the boss (for the Eater of Worlds, the segment that killed you).
- **No time limit:** a normal enemy waits where it is until you come back, for as long as you stay in the world. A boss still leaves as usual and takes the XP with it.
- **Lava, falls, traps, drowning and debuffs:** the XP is simply lost.
- **Dying again** replaces the old loss with the new one.
- **At level 80** nothing is lost, Ascension progress included.
- **Multiplayer:** a teammate can win it back for you if you are alive and within 50 tiles of them.

Config: on/off, the loss for each difficulty, the share returned and the teammate range.

### Quest chains
A few quests from the same NPC that tell a short story. Each step also pays the normal quest reward, and each chain can be finished once per character.

| Chain | Steps | Reward |
|---|---|---|
| **The Merchant's Lost Shipment** | 20 Silk; 30 kills in the Underground Desert; a treasure from a Water Chest | 10 gold, or 40 gold in Hardmode |
| **The Dryad's Corruption** (Hardmode) | 5 Cursed Flames or 5 Ichor; 100 kills in the Corruption or Crimson; a mechanical boss | 50 Purification Powder. While the Steampunker lives in your world, also a 1 in 3 chance of 50 Green Solution |
| **The Demolitionist's Big Bang** | 50 Gel and 20 Cobwebs; reach the Underworld (after the Eater of Worlds or Brain of Cthulhu); 50 kills with explosives | 30 Sticky Bombs, or 15 Sticky Dynamite in Hardmode |
| **The Wizard's Lost Tome** (after Plantera) | 10 Ectoplasm; 3 Necromancers; the Lunatic Cultist (after Golem) | 15 Greater Mana Potions |
| **The Guide's Bad Dream** (Guide) | Bring 5 Fallen Stars and 5 Moonglow (after evil boss); Bring a Guide Voodoo Doll (after evil boss); Defeat the Wall of Flesh (after Skeletron) | Green Cap (what they drop when killed) |
| **The Patient Who Got Up** (Nurse) | Defeat 15 Zombies; Defeat 20 enemies during a Blood Moon (after Eye of Cthulhu); Defeat 25 enemies without drinking a healing potion (after evil boss) | 3 Life Crystals, or a Medicated Bandage if you've used all 15 Life Crystals (400 life); 15 Healing Potions, or 15 Greater Healing Potions in Hardmode; 1 in 3 chance of a Band of Regeneration |
| **The Perfect Colour** (Dye Trader) | Bring 3 Red Husks or 3 Cyan Husks; Bring 3 Violet Husks or 3 Purple Mucus (after Eye of Cthulhu); Defeat 20 Pixies (Hardmode) | Exotic Scimitar (what they drop when killed) |
| **The Arms Dealer's Special** (Arms Dealer) | Bring 10 Iron or Lead Bars and 5 Demonite or Crimtane Bars (after Eye of Cthulhu); Defeat 40 enemies with a gun (after evil boss); Bring 30 Bones and 5 Hellstone Bars (after Skeletron) | A surprise |
| **The Missing Masterpiece** (Painter) | Bring 5 Blinkroot, 5 Waterleaf and 5 Daybloom; Visit a Marble Cave, a Granite Cave and a Glowing Mushroom biome; Defeat 30 enemies in the Dungeon (after Skeletron) | Paintball Gun (what they drop when killed) and a Golden Key |
| **The Perfect Round** (Golfer) | Defeat 15 enemies in the Snow biome; Defeat 25 enemies in the Jungle; Reach Space and the Underworld (after evil boss) | 5 Luck Potions, and a 10% chance of Golf Cart Keys |
| **The Fallen Owlet** (Zoologist) | Bring 5 worms or grubs; Defeat 25 enemies on the surface at night; Bring 10 Feathers and 20 Hay (after Eye of Cthulhu) | 2 each of 3 random critters, and a gold critter 1 time in 4 |
| **The Last Cask of Etheria** (Tavernkeep) | Bring 5 Cooked Fish or 5 Bowls of Soup (after evil boss); Defeat 40 of the Old One's Army (after evil boss); Defeat an Ogre of the Old One's Army (after a mechanical boss) | Ale Tosser (what they drop when killed) |
| **The Tinkerer's Last Reforge** (Goblin Tinkerer) | Bring 20 Iron or Lead Bars (after Goblin Army); Defeat 60 goblins (after Goblin Army); Defeat a Goblin Warlock (Hardmode) | 3 random gems of the tier a hard quest gives at your level |
| **The Silent Totem** (Witch Doctor) | Bring 10 Jungle Spores and 5 Vines (after Queen Bee); Defeat 40 enemies in the Underground Jungle (after Queen Bee); Defeat 25 enemies in the Jungle Temple (after Plantera) | 20 flasks of one random kind. Hardmode and Plantera add stronger kinds |
| **The Unfinished Machine** (Mechanic) | Bring 10 Copper or Tin Bars and 5 Meteorite Bars (after Skeletron); Defeat 30 enemies in the Dungeon (after Skeletron); Bring 15 Souls of Might, Sight or Fright (after a mechanical boss) | Combat Wrench (what they drop when killed) |
| **The Old Man's Curse** (Clothier) | Bring 10 Silk and 30 Cobwebs (after Skeletron); Defeat 5 Dark Casters (after Skeletron); Bring 50 Bones (after Skeletron) | Red Hat (what they drop when killed) and a Golden Key |
| **A Cut Above** (Stylist) | Bring 20 Cobwebs; Defeat 15 spiders in their caves (after Eye of Cthulhu); Bring 10 Spider Fangs (Hardmode) | Stylish Scissors (what they drop when killed) |
| **The Party of the Century** (Party Girl) | Bring 10 Fallen Stars and 20 Gel; Defeat 30 enemies at night (after Eye of Cthulhu); Defeat 15 enemies during a Party (after evil boss; picking it up starts a party that day, or the next morning if it's night) | 40 Happy Grenades (what they drop when killed) |
| **The Unpaid Bill** (Tax Collector) | Bring 1 Gold Coin (Hardmode); Defeat 40 enemies in the Underworld (Hardmode); Bring 2 Gold Coins (after a mechanical boss) | Classy Cane (what they drop when killed) and +100% taxes for a day (+75% for each of the first two steps) |
| **The Captain's Lost Medal** (Pirate) | Bring 10 Coral and 50 Rope (after Pirates); Defeat 40 Pirate Invasion enemies (after Pirates); Defeat the Flying Dutchman (after Pirates) | 100 Cannonballs, and a 15% chance of a Pirate Map |
| **The First Clockwork Flight** (Steampunker) | Bring 20 Cogs (after a mechanical boss); Defeat 15 Harpies or Wyverns (after a mechanical boss); Bring 20 Souls of Flight and 5 Hallowed Bars (after Plantera) | Ivy (what they drop when killed) |
| **The Truffle's Secret Garden** (Truffle) | Bring 50 Glowing Mushrooms (Hardmode); Defeat 40 enemies in a Glowing Mushroom biome (Hardmode); Bring 10 Mushroom Grass Seeds and 1 Glowing Snail (after a mechanical boss) | An Autohammer. After Plantera, also a 15% chance of 8 Shroomite Bars |
| **Signal Lost** (Cyborg) | Bring 10 Chlorophyte Bars (after Plantera); Defeat 30 Martian enemies (after Golem); Defeat the Martian Saucer (after Golem) | 100 Rocket IIIs |
| **The Naughty List** (Santa Claus) | Bring 10 Silk and 50 Wood (after Frost Legion); Defeat 40 enemies in the Snow biome (after Frost Legion); Defeat Everscream, Santa-NK1 or the Ice Queen (after Plantera) | 10 Presents |
| **The Royal Garden Party** (Princess) | Bring 10 Sunflowers and 1 Jungle Rose (after Plantera); Defeat 40 enemies in the Hallow (after Plantera); Defeat the Empress of Light (after Plantera) | Resonance Scepter (what they drop when killed) |
| **The Long Road Home** (Travelling Merchant) | Bring 5 Leather and 50 Rope; Reach a Floating Island; Bring a Compass and a Depth Meter (after Skeletron) | Peddler's Hat (what they drop when killed) |
| **The Buried Treasure** (Town pets) | Bring 5 fish of any kind; Reach the Cavern layer; Bring 25 Bones (after Skeletron) | 8 of a random gem or 30 of a random ore. Hardmode ores join as your world gets there |
| **The Slime Who Would Be King** (Town slimes) | Bring 99 Gel; Defeat King Slime (after Eye of Cthulhu); Defeat Queen Slime (Hardmode) | 100 Gel and 25 Pink Gel |

- **Starting one:** on about half of all days, an NPC with a chain offers its first step instead of an ordinary quest.
- **Going on:** the next step comes at the dawn after a hand-in, once you've reached its boss and level. Hard steps need a level, like other Hard quests.
- **Abandoning** a step only puts it back: it's offered again the next dawn.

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

Each vanilla boss has its own health, damage (contact and projectiles) and defense multiplier, all in the config (Boss health %, Boss damage %, Boss defense %). Health is set midway between what an optimised and a casual build deal at that boss's level, but never so high that a casual build (spread stats, gems a couple of tiers low, a few levels under the cap) takes much more than about 25% longer than vanilla. An optimised build kills bosses in roughly 45% to 75% of the vanilla time. A boss always keeps its own level: fight one early (Skeletron Prime as your first mech, Empress before Golem) and the underlevel penalties apply. Modded bosses spawn at the current level cap and use the older level-based boss settings. Boss parts (EoW segments, Skeletron hands, Prime arms, Golem fists, Moon Lord eyes...) share the boss's level and multipliers.

| Boss | Level | Health | Damage | Defense |
|---|---|---|---|---|
| King Slime | 8 | 1.30x | 1.15x | 1.10x |
| Eye of Cthulhu | 10 | 1.40x | 1.20x | 1.10x |
| Eater of Worlds | 15 | 1.50x | 1.20x | 1.10x |
| Brain of Cthulhu | 15 | 1.50x | 1.20x | 1.10x |
| Queen Bee | 20 | 1.60x | 1.25x | 1.10x |
| Deerclops | 22 | 1.65x | 1.30x | 1.15x |
| Skeletron | 24 | 1.70x | 1.30x | 1.15x |
| Wall of Flesh | 30 | 2.10x | 1.45x | 1.25x |
| Queen Slime | 36 | 2.35x | 1.55x | 1.25x |
| The Destroyer | 40 | 2.50x | 1.60x | 1.30x |
| The Twins | 43 | 2.60x | 1.60x | 1.30x |
| Skeletron Prime | 46 | 2.75x | 1.65x | 1.30x |
| Plantera | 54 | 3.50x | 1.85x | 1.40x |
| Golem | 62 | 4.00x | 2.00x | 1.50x |
| Duke Fishron | 66 | 4.30x | 2.05x | 1.50x |
| Empress of Light | 70 | 4.60x | 2.15x | 1.60x |
| Lunatic Cultist | 72 | 4.75x | 2.20x | 1.60x |
| Moon Lord | 80 | 5.00x | 2.25x | 1.60x |

## Weapon proficiency (skill webs)

**Moving around the web:** drag the web with the mouse to pan it, and use the **+** and **-** buttons in its top-right corner to zoom in and out. **Reset view** fits the whole web back in the box. A drag never ranks up the node it started on.

Landing hits on enemies with a weapon type trains that type. XP depends on the weapon's speed, not its damage: slow weapons earn more per hit, fast ones less, so every weapon trains at about the same rate (see What's new in 0.2.15). Damage over time, target dummies and statue mobs give none. Each weapon proficiency level gives **2 points** for that type's web (config: Weapon web points per proficiency level); Mining and Fishing give 1.

**Shape (since 0.2.25):** every web is round. A centre node opens three branches, and each branch grows outwards in tiers to **two keystones** and **one capstone**:

* **Fury**: damage. **Tempo**: speed and movement. **Guard**: defense and sustain. (Mining uses Delve, Haste and Grit; Fishing uses Luck, Patience and Calm.)
* Weapon webs: 40 main nodes (centre, 10 nodes per branch, 2 keystones and 1 capstone per branch) and 66 sub nodes, in 6 tiers. Mining and Fishing: 13 main nodes (each branch 3 nodes and a capstone) and 18 sub nodes, in 4 tiers.
* Neighbouring branches are linked near their tips, so you can cross from one branch into the next. Links never cross: where two would, they meet at a shared **junction** sub node, which either side can open and which leads on to both.

**Sub nodes:** a small dot sits on every link between two main nodes. It costs 1 point, has 1 rank and has to be taken to walk that link. Most give a tiny bonus that only works with one **weapon group** of that web (for example +0.5% attack speed with spears). About 1 in 5 carries a bonus from another branch's theme, so every path mixes a little. Two sub nodes in each web give **+1 to a stat** that fits the web (Melee: Strength and Finesse). These stat points don't count against the stat cap.

**Main nodes** have up to 5 ranks (config: Proficiency ranks per node). A main node opens once 3 ranks are in a main node it links from, through the sub node between them. **Keystones** need **all** their links. A **capstone** opens from either keystone of its branch, and gives 1.5x a normal node.

**Weapon groups:** the game's own item data decides most groups (yoyos, spears, flails, boomerangs, swing or stab use style, whether it shoots). Axes and hammers are Melee groups (hamaxes count as hammers); pickaxes and drills train Mining. Boomerangs are their own Melee group, and the Shadowflame Knife is a Melee special weapon. Odd Melee weapons (Zenith, Vampire Knives, Daybreak and the like) are **special weapons**; guns that don't fire bullets are **specialty weapons**.

**Tiers:** tier 2 of a web needs player level 15, tier 3 level 30, tier 4 level 45, tier 5 level 60 and tier 6 (keystones and capstones) level 75 (config: Proficiency tier N level). Mining and Fishing use the first four. Each open tier also opens a share of the web's points: a weapon web holds 28 points at tier 1, then 56, 84, 112, 140 and all 168 at level 75. Mining and Fishing hold 13, 25, 38 and all 50 at level 45. A web at its cap earns no XP until your level opens the next tier.

**Point cap:** a weapon web can earn at most **168 points**, Mining and Fishing **50** (config: Weapon web point cap, Proficiency gathering max points). A full branch to its capstone costs **92 points** with the centre, and a second branch costs 87 more (82 without its capstone, which you can't take anyway). So 168 buys one full branch plus about 87% of a second, never two full branches, and nothing for the third. On a gathering web a full branch is 31 points and 50 leaves 19 for a second. **Only one capstone per web:** putting a rank in one locks the other two until you reset the web.

**Free respec:** characters made before 0.2.25 get every proficiency point back once, with a chat message, because the old 16-node webs are gone.

**Minion and sentry webs work while that kind of summon is out**, staff held or not. The Whips web's Ringmaster still needs a summon weapon or whip in hand.

Values below are per rank (x5 at max rank for main nodes).

### Melee

Branches: **Fury**, **Tempo**, **Guard**. Weapon groups: shortswords, broadswords, projectile swords, claws, spears, lances, yoyos, flails, boomerangs, axes, hammers, special weapons.

| Branch | Tier | Node | Effect per rank | Opens from |
|---|---|---|---|---|
| Centre | 1 | **Melee Training** | +1% melee damage |  |
| Fury | 2 | **Whetstone** | +1 melee damage | Melee Training |
| Fury | 2 | **Crushing Blows** | +1 armor penetration with a melee weapon | Melee Training |
| Fury | 3 | **Killer Instinct** | +1% melee crit chance | Whetstone |
| Fury | 3 | **Shatter** | +1% melee damage to bosses | Whetstone or Crushing Blows |
| Fury | 3 | **Deep Cuts** | +2% melee damage to enemies below 25% life | Crushing Blows |
| Fury | 4 | **Bleeding Edge** | +1% melee damage for 4s after a kill | Killer Instinct or Staggering Swings |
| Fury | 4 | **Cleave** | +0.4% melee damage per enemy within 12 tiles (up to 3) | Shatter or Killer Instinct or Deep Cuts |
| Fury | 4 | **Bulwark Breaker** | +2% melee damage to enemies with 20+ defense | Deep Cuts or Momentum |
| Fury | 5 | **Honed Grip** | heal 1 life on a melee crit (once a second) | Bleeding Edge or Cleave |
| Fury | 5 | **Whirlwind** | heal 1 life when a melee attack kills an enemy | Cleave or Bulwark Breaker or Quick Feet |
| Fury | 6 | ★ keystone **Berserker** | +2% melee damage below 30% life, up to 3x near death | all of: Bleeding Edge and Honed Grip |
| Fury | 6 | ★ keystone **Blood Frenzy** | +1% melee damage per kill in the last 5s, up to 5 stacks | all of: Whirlwind and Bulwark Breaker and Quick Feet |
| Fury | 6 | ◆ capstone **Executioner** | +9% melee crit damage | Berserker or Blood Frenzy |
| Tempo | 2 | **Rapid Strikes** | +1% melee speed | Melee Training |
| Tempo | 2 | **Footwork** | +2% move speed while holding a melee weapon | Melee Training |
| Tempo | 3 | **Momentum** | +1.2% melee speed and move speed for 3s after a kill | Rapid Strikes |
| Tempo | 3 | **Combat Rhythm** | +0.3% melee speed per hit in a row, up to 5 | Rapid Strikes or Footwork |
| Tempo | 3 | **Sidestep** | 0.3% chance to dodge a hit while holding a melee weapon | Footwork |
| Tempo | 4 | **Quick Feet** | +0.2 jump speed while holding a melee weapon | Momentum or Deep Cuts |
| Tempo | 4 | **Battle Trance** | +1.5% move speed | Combat Rhythm or Momentum or Sidestep |
| Tempo | 4 | **Quick Start** | +5% acceleration while holding a melee weapon | Sidestep or Second Wind |
| Tempo | 5 | **Long Arm** | +4% melee projectile speed | Quick Feet or Battle Trance |
| Tempo | 5 | **Catch Your Breath** | +0.3 HP/s life regen | Battle Trance or Quick Start or Last Stand |
| Tempo | 6 | ★ keystone **Riposte** | +4% melee crit chance for 4s after a dodge | all of: Quick Feet and Long Arm |
| Tempo | 6 | ★ keystone **Flow State** | +0.6% melee speed per hit in a row (up to 5), lost after 1.5s without a hit | all of: Catch Your Breath and Quick Start and Last Stand |
| Tempo | 6 | ◆ capstone **Extended Reach** | +9% melee weapon size | Riposte or Flow State |
| Guard | 2 | **Parry Stance** | +0.5% damage reduction while holding a melee weapon | Melee Training |
| Guard | 2 | **Iron Skin** | +1 defense while holding a melee weapon | Melee Training |
| Guard | 3 | **Second Wind** | +0.5 HP/s life regen while holding a melee weapon | Parry Stance |
| Guard | 3 | **Stout Heart** | +5 max life while holding a melee weapon | Parry Stance or Iron Skin |
| Guard | 3 | **Staggering Swings** | +4% melee knockback | Iron Skin |
| Guard | 4 | **Last Stand** | +1% damage reduction below 35% life | Second Wind or Sidestep |
| Guard | 4 | **Guard Break** | attackers take 5% of their contact damage while you hold a melee weapon | Stout Heart or Second Wind or Staggering Swings |
| Guard | 4 | **Iron Will** | +2 defense for 3s after you are hit | Staggering Swings or Killer Instinct |
| Guard | 5 | **Steady Guard** | +1 defense | Last Stand or Guard Break |
| Guard | 5 | **Counterweight** | +5 max life | Guard Break or Iron Will or Bleeding Edge |
| Guard | 6 | ★ keystone **Composure** | up to +1.5% melee damage above 75% life, x1.5 at full life | all of: Last Stand and Steady Guard |
| Guard | 6 | ★ keystone **Unbreakable** | no knockback and +1 defense while holding a melee weapon | all of: Counterweight and Iron Will and Bleeding Edge |
| Guard | 6 | ◆ capstone **Bastion** | +2.2% damage reduction while standing still with a melee weapon | Composure or Unbreakable |

**Sub nodes** (66, 1 point and 1 rank each, no icon): **+1 Strength**, **+1 Finesse**, plus small weapon bonuses that only work with their group. Totals if you took every sub node of that group:

* **Shortswords** (5): +0.5% crit chance with shortswords; +0.5% damage to bosses with shortswords; +1% projectile speed with shortswords; +0.2 HP/s life regen while holding shortswords; +0.5% damage with shortswords
* **Broadswords** (5): +0.5% damage to bosses with broadswords; +0.5% damage with broadswords; +1% projectile speed with broadswords; +1 defense while holding broadswords; +0.5% move speed while holding broadswords
* **Projectile swords** (5): +1% crit damage with projectile swords; +0.5% damage with projectile swords; +0.5% attack speed with projectile swords; +0.2 HP/s life regen while holding projectile swords; +0.3% damage reduction while holding projectile swords
* **Claws** (6): +0.5% damage with claws; +1% crit damage with claws; +1% size with claws; +0.5% move speed while holding claws; +2% knockback with claws; +0.3% damage reduction while holding claws
* **Spears** (5): +0.5 armor penetration with spears; +1% projectile speed with spears; +0.5% damage to bosses with spears; +1% crit damage with spears; +0.2 HP/s life regen while holding spears
* **Lances** (5): +0.5% damage with lances; +1% size with lances; +0.5% move speed while holding lances; +2% knockback with lances; +1 defense while holding lances
* **Yoyos** (6): +0.5% damage to bosses with yoyos; +2% knockback with yoyos; +0.5% attack speed with yoyos; +0.5% crit chance with yoyos; +0.5% move speed while holding yoyos; +1% projectile speed with yoyos
* **Flails** (6): +1% crit damage with flails; +0.5% damage to bosses with flails; +2% knockback with flails; +1% projectile speed with flails; +0.2 HP/s life regen while holding flails; +1 defense while holding flails
* **Boomerangs** (5): +1% crit damage with boomerangs; +0.5% attack speed with boomerangs; +1% size with boomerangs; +1 defense while holding boomerangs; +0.2 HP/s life regen while holding boomerangs
* **Axes** (6): +0.2 HP/s life regen while holding axes; +0.3% damage reduction while holding axes; +1% size with axes; +1 defense while holding axes; +2% knockback with axes; +1% crit damage with axes
* **Hammers** (5): +1% crit damage with hammers; +0.5% crit chance with hammers; +1% size with hammers; +0.5% attack speed with hammers; +1 defense while holding hammers
* **Special weapons** (5): +0.5% damage to bosses with special weapons; +0.5% attack speed with special weapons; +1% projectile speed with special weapons; +0.2 HP/s life regen while holding special weapons; +0.3% damage reduction while holding special weapons

### Whips

Branches: **Fury**, **Tempo**, **Guard**. Weapon groups: tag whips, effect whips.

| Branch | Tier | Node | Effect per rank | Opens from |
|---|---|---|---|---|
| Centre | 1 | **Whip Training** | +1% whip damage |  |
| Fury | 2 | **Spiked Cord** | +1 whip damage | Whip Training |
| Fury | 2 | **Flesh Ripper** | +1 armor penetration with a whip | Whip Training |
| Fury | 3 | **Cruel Tip** | +1% whip crit chance | Spiked Cord |
| Fury | 3 | **Giant Slayer** | +1% whip damage to bosses | Spiked Cord or Flesh Ripper |
| Fury | 3 | **Coup de Grace** | +2% whip damage to enemies below 25% life | Flesh Ripper |
| Fury | 4 | **Bloodlust** | +1% whip damage for 4s after a kill | Cruel Tip or Knockdown |
| Fury | 4 | **Into the Fray** | +0.4% whip damage per enemy within 12 tiles (up to 3) | Giant Slayer or Cruel Tip or Coup de Grace |
| Fury | 4 | **Shell Cracker** | +2% whip damage to enemies with 20+ defense | Coup de Grace or Adrenaline Rush |
| Fury | 5 | **Crimson Strike** | heal 1 life on a whip crit (once a second) | Bloodlust or Into the Fray |
| Fury | 5 | **Reaping** | heal 1 life when a whip attack kills an enemy | Into the Fray or Shell Cracker or Spring Step |
| Fury | 6 | ★ keystone **Flay Alive** | +3% whip damage to enemies below 50% life | all of: Bloodlust and Crimson Strike |
| Fury | 6 | ★ keystone **Bloodlash** | whip hits heal 1 life (once a second) | all of: Reaping and Shell Cracker and Spring Step |
| Fury | 6 | ◆ capstone **Barbs** | +9% whip crit damage | Flay Alive or Bloodlash |
| Tempo | 2 | **Crack** | +1% whip speed | Whip Training |
| Tempo | 2 | **Whirling Step** | +2% move speed while holding a whip | Whip Training |
| Tempo | 3 | **Adrenaline Rush** | +1.2% whip speed and move speed for 3s after a kill | Crack |
| Tempo | 3 | **Rhythm** | +0.3% whip speed per hit in a row, up to 5 | Crack or Whirling Step |
| Tempo | 3 | **Evasion** | 0.3% chance to dodge a hit while holding a whip | Whirling Step |
| Tempo | 4 | **Spring Step** | +0.2 jump speed while holding a whip | Adrenaline Rush or Coup de Grace |
| Tempo | 4 | **Fleet Foot** | +1.5% move speed | Rhythm or Adrenaline Rush or Evasion |
| Tempo | 4 | **Quick Start** | +5% acceleration while holding a whip | Evasion or Second Breath |
| Tempo | 5 | **Handler** | +2% summon damage | Spring Step or Fleet Foot |
| Tempo | 5 | **Steady Breath** | +0.3 HP/s life regen | Fleet Foot or Quick Start or Last Stand |
| Tempo | 6 | ★ keystone **Rally Cry** | whip hits give your minions +3% damage for 3s | all of: Spring Step and Handler |
| Tempo | 6 | ★ keystone **Whip Haste** | +2% move speed for 2s after a whip hit | all of: Steady Breath and Quick Start and Last Stand |
| Tempo | 6 | ◆ capstone **Far Lash** | +9% whip range | Rally Cry or Whip Haste |
| Guard | 2 | **Coiled Guard** | +0.5% damage reduction while holding a whip | Whip Training |
| Guard | 2 | **Tough Hide** | +1 defense while holding a whip | Whip Training |
| Guard | 3 | **Second Breath** | +0.5 HP/s life regen while holding a whip | Coiled Guard |
| Guard | 3 | **Stout Heart** | +5 max life while holding a whip | Coiled Guard or Tough Hide |
| Guard | 3 | **Knockdown** | +4% whip knockback | Tough Hide |
| Guard | 4 | **Last Stand** | +1% damage reduction below 35% life | Second Breath or Evasion |
| Guard | 4 | **Spiked Guard** | attackers take 5% of their contact damage while you hold a whip | Stout Heart or Second Breath or Knockdown |
| Guard | 4 | **Grit** | +2 defense for 3s after you are hit | Knockdown or Cruel Tip |
| Guard | 5 | **Hardened** | +1 defense | Last Stand or Spiked Guard |
| Guard | 5 | **Toughness** | +0.5% damage reduction | Spiked Guard or Grit or Bloodlust |
| Guard | 6 | ★ keystone **Ringmaster** | +1% damage reduction while you have a minion out and hold a summon weapon or whip | all of: Last Stand and Hardened |
| Guard | 6 | ★ keystone **Whip Ward** | +0.5% damage reduction for 3s after a whip hit | all of: Toughness and Grit and Bloodlust |
| Guard | 6 | ◆ capstone **Iron Ring** | +7.5 max life | Ringmaster or Whip Ward |

**Sub nodes** (66, 1 point and 1 rank each, no icon): **+1 Command**, **+1 Spirit**, plus small weapon bonuses that only work with their group. Totals if you took every sub node of that group:

* **Tag whips** (32): +3% crit damage with tag whips (3 nodes); +0.5% crit chance with tag whips; +1.5 armor penetration with tag whips (3 nodes); +0.5% damage with tag whips; +1% damage to bosses with tag whips (2 nodes); +2% move speed while holding tag whips (4 nodes); +1.5% attack speed with tag whips (3 nodes); +4% range with tag whips (4 nodes); +0.4 HP/s life regen while holding tag whips (2 nodes); +6% knockback with tag whips (3 nodes); +2 defense while holding tag whips (2 nodes); +1.2% damage reduction while holding tag whips (4 nodes)
* **Effect whips** (32): +1% crit chance with effect whips (2 nodes); +1% damage with effect whips (2 nodes); +1% damage to bosses with effect whips (2 nodes); +4% crit damage with effect whips (4 nodes); +2 armor penetration with effect whips (4 nodes); +4% range with effect whips (4 nodes); +0.5% move speed while holding effect whips; +2% attack speed with effect whips (4 nodes); +0.6% damage reduction while holding effect whips (2 nodes); +0.8 HP/s life regen while holding effect whips (4 nodes); +4% knockback with effect whips (2 nodes); +1 defense while holding effect whips

### Guns

Branches: **Fury**, **Tempo**, **Guard**. Weapon groups: precision guns, shotguns, automatics, launchers, specialty weapons.

| Branch | Tier | Node | Effect per rank | Opens from |
|---|---|---|---|---|
| Centre | 1 | **Gun Training** | +1% gun damage |  |
| Fury | 2 | **Hot Loads** | +1 gun damage | Gun Training |
| Fury | 2 | **AP Rounds** | +1 armor penetration with a gun | Gun Training |
| Fury | 3 | **Marksman** | +1% gun crit chance | Hot Loads |
| Fury | 3 | **Giant Slayer** | +1% gun damage to bosses | Hot Loads or AP Rounds |
| Fury | 3 | **Coup de Grace** | +2% gun damage to enemies below 25% life | AP Rounds |
| Fury | 4 | **Bloodlust** | +1% gun damage for 4s after a kill | Marksman or Stopping Power |
| Fury | 4 | **Into the Fray** | +0.4% gun damage per enemy within 12 tiles (up to 3) | Giant Slayer or Marksman or Coup de Grace |
| Fury | 4 | **Shell Cracker** | +2% gun damage to enemies with 20+ defense | Coup de Grace or Adrenaline Rush |
| Fury | 5 | **Crimson Strike** | heal 1 life on a gun crit (once a second) | Bloodlust or Into the Fray |
| Fury | 5 | **Reaping** | heal 1 life when a gun attack kills an enemy | Into the Fray or Shell Cracker or Spring Step |
| Fury | 6 | ★ keystone **Point Blank** | +3% gun damage to enemies within 14 tiles | all of: Bloodlust and Crimson Strike |
| Fury | 6 | ★ keystone **Overheat** | +0.5% gun damage per second of nonstop firing, up to 4s | all of: Reaping and Shell Cracker and Spring Step |
| Fury | 6 | ◆ capstone **Hollow Points** | +9% gun crit damage | Point Blank or Overheat |
| Tempo | 2 | **Quickdraw** | +1% gun speed | Gun Training |
| Tempo | 2 | **Run and Gun** | +2% move speed while holding a gun | Gun Training |
| Tempo | 3 | **Adrenaline Rush** | +1.2% gun speed and move speed for 3s after a kill | Quickdraw |
| Tempo | 3 | **Rhythm** | +0.3% gun speed per hit in a row, up to 5 | Quickdraw or Run and Gun |
| Tempo | 3 | **Evasion** | 0.3% chance to dodge a hit while holding a gun | Run and Gun |
| Tempo | 4 | **Spring Step** | +0.2 jump speed while holding a gun | Adrenaline Rush or Coup de Grace |
| Tempo | 4 | **Fleet Foot** | +1.5% move speed | Rhythm or Adrenaline Rush or Evasion |
| Tempo | 4 | **Quick Start** | +5% acceleration while holding a gun | Evasion or Field Dressing |
| Tempo | 5 | **Ammo Discipline** | 2% chance not to use ammo with a gun | Spring Step or Fleet Foot |
| Tempo | 5 | **Steady Breath** | +0.3 HP/s life regen | Fleet Foot or Quick Start or Last Stand |
| Tempo | 6 | ★ keystone **Hair Trigger** | each shot in a row adds +0.6% fire rate, up to 5 stacks (max +7%) | all of: Spring Step and Ammo Discipline |
| Tempo | 6 | ★ keystone **Recoil Step** | +1.5% move speed for 1s after you fire a gun | all of: Steady Breath and Quick Start and Last Stand |
| Tempo | 6 | ◆ capstone **Muzzle Velocity** | +6% gun projectile speed | Hair Trigger or Recoil Step |
| Guard | 2 | **Bulletproof Vest** | +0.5% damage reduction while holding a gun | Gun Training |
| Guard | 2 | **Ballistic Plate** | +1 defense while holding a gun | Gun Training |
| Guard | 3 | **Field Dressing** | +0.5 HP/s life regen while holding a gun | Bulletproof Vest |
| Guard | 3 | **Stout Heart** | +5 max life while holding a gun | Bulletproof Vest or Ballistic Plate |
| Guard | 3 | **Stopping Power** | +4% gun knockback | Ballistic Plate |
| Guard | 4 | **Last Stand** | +1% damage reduction below 35% life | Field Dressing or Evasion |
| Guard | 4 | **Spiked Guard** | attackers take 5% of their contact damage while you hold a gun | Stout Heart or Field Dressing or Stopping Power |
| Guard | 4 | **Grit** | +2 defense for 3s after you are hit | Stopping Power or Marksman |
| Guard | 5 | **Hardened** | +1 defense | Last Stand or Spiked Guard |
| Guard | 5 | **Vigor** | +5 max life | Spiked Guard or Grit or Bloodlust |
| Guard | 6 | ★ keystone **Suppressing Fire** | enemies you shoot deal 2.7% less damage to you for 2s (max 8%) | all of: Last Stand and Hardened |
| Guard | 6 | ★ keystone **Gunsmoke** | +1% damage reduction for 2s after a gun kill | all of: Vigor and Grit and Bloodlust |
| Guard | 6 | ◆ capstone **Flak Jacket** | +0.8% damage reduction | Suppressing Fire or Gunsmoke |

**Sub nodes** (66, 1 point and 1 rank each, no icon): **+1 Dexterity**, **+1 Agility**, plus small weapon bonuses that only work with their group. Totals if you took every sub node of that group:

* **Precision guns** (12): +1% crit damage with precision guns; +0.5% damage with precision guns; 1% chance not to use ammo with precision guns; +0.5 armor penetration with precision guns; +1% move speed while holding precision guns (2 nodes); +0.5% attack speed with precision guns; +1% projectile speed with precision guns; +1 defense while holding precision guns; +0.2 HP/s life regen while holding precision guns; +0.5% crit chance with precision guns; +2% knockback with precision guns
* **Shotguns** (13): +0.5 armor penetration with shotguns; +0.5% damage to bosses with shotguns; +1% crit damage with shotguns; +0.5% damage with shotguns; +0.5% attack speed with shotguns; +2% projectile speed with shotguns (2 nodes); 1% chance not to use ammo with shotguns; +0.5% crit chance with shotguns; +1 defense while holding shotguns; +0.3% damage reduction while holding shotguns; +2% knockback with shotguns; +0.5% move speed while holding shotguns
* **Automatics** (13): +0.5% attack speed with automatics; +1% crit damage with automatics; +0.5 armor penetration with automatics; +0.5% damage to bosses with automatics; 1% chance not to use ammo with automatics; +0.5% move speed while holding automatics; +1% projectile speed with automatics; +0.5% damage with automatics; +0.2 HP/s life regen while holding automatics; +2% knockback with automatics; +0.3% damage reduction while holding automatics; +2 defense while holding automatics (2 nodes)
* **Launchers** (13): +0.5% crit chance with launchers; +0.5% damage with launchers; +1% crit damage with launchers; +0.5 armor penetration with launchers; +0.5% attack speed with launchers; +0.5% move speed while holding launchers; +1 defense while holding launchers; +1% projectile speed with launchers; +0.2 HP/s life regen while holding launchers; +2% knockback with launchers; +0.6% damage reduction while holding launchers (2 nodes); +0.5% damage to bosses with launchers
* **Specialty weapons** (13): +0.5 armor penetration with specialty weapons; +0.5% damage with specialty weapons; +2 defense while holding specialty weapons (2 nodes); +1% projectile speed with specialty weapons; 1% chance not to use ammo with specialty weapons; +0.3% damage reduction while holding specialty weapons; +0.5% attack speed with specialty weapons; +4% knockback with specialty weapons (2 nodes); +0.2 HP/s life regen while holding specialty weapons; +0.5% crit chance with specialty weapons; +1% crit damage with specialty weapons

### Bows

Branches: **Fury**, **Tempo**, **Guard**. Weapon groups: shortbows, trick bows, volley bows, repeaters.

| Branch | Tier | Node | Effect per rank | Opens from |
|---|---|---|---|---|
| Centre | 1 | **Archery Training** | +1% bow damage |  |
| Fury | 2 | **Broadheads** | +1 bow damage | Archery Training |
| Fury | 2 | **Bodkin Arrows** | +1 armor penetration with a bow | Archery Training |
| Fury | 3 | **Eagle Eye** | +1% bow crit chance | Broadheads |
| Fury | 3 | **Giant Slayer** | +1% bow damage to bosses | Broadheads or Bodkin Arrows |
| Fury | 3 | **Coup de Grace** | +2% bow damage to enemies below 25% life | Bodkin Arrows |
| Fury | 4 | **Bloodlust** | +1% bow damage for 4s after a kill | Eagle Eye or Bowstring Snap |
| Fury | 4 | **Into the Fray** | +0.4% bow damage per enemy within 12 tiles (up to 3) | Giant Slayer or Eagle Eye or Coup de Grace |
| Fury | 4 | **Shell Cracker** | +2% bow damage to enemies with 20+ defense | Coup de Grace or Adrenaline Rush |
| Fury | 5 | **Crimson Strike** | heal 1 life on a bow crit (once a second) | Bloodlust or Into the Fray |
| Fury | 5 | **Reaping** | heal 1 life when a bow attack kills an enemy | Into the Fray or Shell Cracker or Spring Step |
| Fury | 6 | ★ keystone **Long Shot** | +3% bow damage to enemies over 30 tiles away | all of: Bloodlust and Crimson Strike |
| Fury | 6 | ★ keystone **Windrunner** | +1.5% bow damage while in the air | all of: Reaping and Shell Cracker and Spring Step |
| Fury | 6 | ◆ capstone **Heartseeker** | +9% bow crit damage | Long Shot or Windrunner |
| Tempo | 2 | **Draw Speed** | +1% bow speed | Archery Training |
| Tempo | 2 | **Skirmisher** | +2% move speed while holding a bow | Archery Training |
| Tempo | 3 | **Adrenaline Rush** | +1.2% bow speed and move speed for 3s after a kill | Draw Speed |
| Tempo | 3 | **Rhythm** | +0.3% bow speed per hit in a row, up to 5 | Draw Speed or Skirmisher |
| Tempo | 3 | **Evasion** | 0.3% chance to dodge a hit while holding a bow | Skirmisher |
| Tempo | 4 | **Spring Step** | +0.2 jump speed while holding a bow | Adrenaline Rush or Coup de Grace |
| Tempo | 4 | **Fleet Foot** | +1.5% move speed | Rhythm or Adrenaline Rush or Evasion |
| Tempo | 4 | **Quick Start** | +5% acceleration while holding a bow | Evasion or Campfire Calm |
| Tempo | 5 | **Arrow Recovery** | 2% chance not to use ammo with a bow | Spring Step or Fleet Foot |
| Tempo | 5 | **Steady Breath** | +0.3 HP/s life regen | Fleet Foot or Quick Start or Last Stand |
| Tempo | 6 | ★ keystone **Hunter's Mark** | +0.6% bow damage per hit in a row on the same enemy, up to 5 (max +4%) | all of: Spring Step and Arrow Recovery |
| Tempo | 6 | ★ keystone **Steady Draw** | +2% bow crit chance while standing still | all of: Steady Breath and Quick Start and Last Stand |
| Tempo | 6 | ◆ capstone **Taut String** | +6% bow projectile speed | Hunter's Mark or Steady Draw |
| Guard | 2 | **Ranger's Cloak** | +0.5% damage reduction while holding a bow | Archery Training |
| Guard | 2 | **Leather Bracer** | +1 defense while holding a bow | Archery Training |
| Guard | 3 | **Campfire Calm** | +0.5 HP/s life regen while holding a bow | Ranger's Cloak |
| Guard | 3 | **Stout Heart** | +5 max life while holding a bow | Ranger's Cloak or Leather Bracer |
| Guard | 3 | **Bowstring Snap** | +4% bow knockback | Leather Bracer |
| Guard | 4 | **Last Stand** | +1% damage reduction below 35% life | Campfire Calm or Evasion |
| Guard | 4 | **Spiked Guard** | attackers take 5% of their contact damage while you hold a bow | Stout Heart or Campfire Calm or Bowstring Snap |
| Guard | 4 | **Grit** | +2 defense for 3s after you are hit | Bowstring Snap or Eagle Eye |
| Guard | 5 | **Hardened** | +1 defense | Last Stand or Spiked Guard |
| Guard | 5 | **Vigor** | +5 max life | Spiked Guard or Grit or Bloodlust |
| Guard | 6 | ★ keystone **Keep Your Distance** | +2% damage reduction while no enemy is within 10 tiles | all of: Last Stand and Hardened |
| Guard | 6 | ★ keystone **Camouflage** | enemies notice you less while you hold a bow (-80 aggro) | all of: Vigor and Grit and Bloodlust |
| Guard | 6 | ◆ capstone **Hunter's Hide** | +0.8% damage reduction | Keep Your Distance or Camouflage |

**Sub nodes** (66, 1 point and 1 rank each, no icon): **+1 Dexterity**, **+1 Agility**, plus small weapon bonuses that only work with their group. Totals if you took every sub node of that group:

* **Shortbows** (16): +0.5% damage with shortbows; +1.5% attack speed with shortbows (3 nodes); +0.5% damage to bosses with shortbows; +0.5 armor penetration with shortbows; 1% chance not to use ammo with shortbows; +0.5% move speed while holding shortbows; +2% projectile speed with shortbows (2 nodes); +0.2 HP/s life regen while holding shortbows; +2% knockback with shortbows; +0.6% damage reduction while holding shortbows (2 nodes); +2 defense while holding shortbows (2 nodes)
* **Trick bows** (16): +0.5% damage to bosses with trick bows; +1.5% crit chance with trick bows (3 nodes); +0.5% damage with trick bows; +0.5 armor penetration with trick bows; 2% chance not to use ammo with trick bows (2 nodes); +1% attack speed with trick bows (2 nodes); +0.5% move speed while holding trick bows; +1% projectile speed with trick bows; +2% crit damage with trick bows (2 nodes); +0.2 HP/s life regen while holding trick bows; +2% knockback with trick bows
* **Volley bows** (16): +0.5% crit chance with volley bows; +0.5% damage with volley bows; +0.5 armor penetration with volley bows; +0.5% damage to bosses with volley bows; +0.5% attack speed with volley bows; +1% projectile speed with volley bows; 1% chance not to use ammo with volley bows; +0.4 HP/s life regen while holding volley bows (2 nodes); +1% move speed while holding volley bows (2 nodes); +2 defense while holding volley bows (2 nodes); +2% knockback with volley bows; +0.6% damage reduction while holding volley bows (2 nodes)
* **Repeaters** (16): +0.5% damage with repeaters; +0.5 armor penetration with repeaters; +1% crit damage with repeaters; +0.5% damage to bosses with repeaters; +0.5% crit chance with repeaters; +0.5% attack speed with repeaters; 1% chance not to use ammo with repeaters; +1% projectile speed with repeaters; +4% knockback with repeaters (2 nodes); +0.6% damage reduction while holding repeaters (2 nodes); +1 defense while holding repeaters; +0.4 HP/s life regen while holding repeaters (2 nodes); +0.5% move speed while holding repeaters

### Throwing

Branches: **Fury**, **Tempo**, **Guard**. Weapon groups: knives and stars, javelins and bones, explosives.

| Branch | Tier | Node | Effect per rank | Opens from |
|---|---|---|---|---|
| Centre | 1 | **Throwing Training** | +1% throwing damage |  |
| Fury | 2 | **Weighted** | +1 throwing damage | Throwing Training |
| Fury | 2 | **Hardened Steel** | +1 armor penetration with a thrown weapon | Throwing Training |
| Fury | 3 | **Deadeye** | +1% throwing crit chance | Weighted |
| Fury | 3 | **Giant Slayer** | +1% throwing damage to bosses | Weighted or Hardened Steel |
| Fury | 3 | **Coup de Grace** | +2% throwing damage to enemies below 25% life | Hardened Steel |
| Fury | 4 | **Bloodlust** | +1% throwing damage for 4s after a kill | Deadeye or Heavy Hand |
| Fury | 4 | **Into the Fray** | +0.4% throwing damage per enemy within 12 tiles (up to 3) | Giant Slayer or Deadeye or Coup de Grace |
| Fury | 4 | **Shell Cracker** | +2% throwing damage to enemies with 20+ defense | Coup de Grace or Adrenaline Rush |
| Fury | 5 | **Crimson Strike** | heal 1 life on a throwing crit (once a second) | Bloodlust or Into the Fray |
| Fury | 5 | **Reaping** | heal 1 life when a throwing attack kills an enemy | Into the Fray or Shell Cracker or Spring Step |
| Fury | 6 | ★ keystone **Assassinate** | +5% throwing damage to enemies above 75% life | all of: Bloodlust and Crimson Strike |
| Fury | 6 | ★ keystone **Skyfall** | +2% throwing crit chance while in the air | all of: Reaping and Shell Cracker and Spring Step |
| Fury | 6 | ◆ capstone **Vital Spots** | +9% throwing crit damage | Assassinate or Skyfall |
| Tempo | 2 | **Flick of the Wrist** | +1% throwing speed | Throwing Training |
| Tempo | 2 | **Light Feet** | +2% move speed while holding a thrown weapon | Throwing Training |
| Tempo | 3 | **Adrenaline Rush** | +1.2% throwing speed and move speed for 3s after a kill | Flick of the Wrist |
| Tempo | 3 | **Rhythm** | +0.3% throwing speed per hit in a row, up to 5 | Flick of the Wrist or Light Feet |
| Tempo | 3 | **Evasion** | 0.3% chance to dodge a hit while holding a thrown weapon | Light Feet |
| Tempo | 4 | **Spring Step** | +0.2 jump speed while holding a thrown weapon | Adrenaline Rush or Coup de Grace |
| Tempo | 4 | **Fleet Foot** | +1.5% move speed | Rhythm or Adrenaline Rush or Evasion |
| Tempo | 4 | **Quick Start** | +5% acceleration while holding a thrown weapon | Evasion or Catch Breath |
| Tempo | 5 | **Retrieval** | 3% chance not to use up a thrown weapon | Spring Step or Fleet Foot |
| Tempo | 5 | **Steady Breath** | +0.3 HP/s life regen | Fleet Foot or Quick Start or Last Stand |
| Tempo | 6 | ★ keystone **Strike and Fade** | +2% throwing damage while moving fast | all of: Spring Step and Retrieval |
| Tempo | 6 | ★ keystone **Quickhands** | +1% throwing speed while moving fast | all of: Steady Breath and Quick Start and Last Stand |
| Tempo | 6 | ◆ capstone **Momentum** | +6% throwing projectile speed | Strike and Fade or Quickhands |
| Guard | 2 | **Braced** | +0.5% damage reduction while holding a thrown weapon | Throwing Training |
| Guard | 2 | **Padded Jerkin** | +1 defense while holding a thrown weapon | Throwing Training |
| Guard | 3 | **Catch Breath** | +0.5 HP/s life regen while holding a thrown weapon | Braced |
| Guard | 3 | **Stout Heart** | +5 max life while holding a thrown weapon | Braced or Padded Jerkin |
| Guard | 3 | **Heavy Hand** | +4% throwing knockback | Padded Jerkin |
| Guard | 4 | **Last Stand** | +1% damage reduction below 35% life | Catch Breath or Evasion |
| Guard | 4 | **Spiked Guard** | attackers take 5% of their contact damage while you hold a thrown weapon | Stout Heart or Catch Breath or Heavy Hand |
| Guard | 4 | **Grit** | +2 defense for 3s after you are hit | Heavy Hand or Deadeye |
| Guard | 5 | **Hardened** | +1 defense | Last Stand or Spiked Guard |
| Guard | 5 | **Vigor** | +5 max life | Spiked Guard or Grit or Bloodlust |
| Guard | 6 | ★ keystone **Vengeful Toss** | +4% throwing damage for 3s after you are hit | all of: Last Stand and Hardened |
| Guard | 6 | ★ keystone **Shadowstep** | 4% chance to dodge a hit for 2s after a throwing kill | all of: Vigor and Grit and Bloodlust |
| Guard | 6 | ◆ capstone **Smoke Screen** | +0.8% damage reduction | Vengeful Toss or Shadowstep |

**Sub nodes** (66, 1 point and 1 rank each, no icon): **+1 Deftness**, **+1 Agility**, plus small weapon bonuses that only work with their group. Totals if you took every sub node of that group:

* **Knives and stars** (21): +2% crit damage with knives and stars (2 nodes); +0.5 armor penetration with knives and stars; 2% chance not to use up knives and stars (2 nodes); +0.5% crit chance with knives and stars; +0.2 HP/s life regen while holding knives and stars; +0.5% damage to bosses with knives and stars; +2.5% attack speed with knives and stars (5 nodes); +1% projectile speed with knives and stars; +1% move speed while holding knives and stars (2 nodes); +0.5% damage with knives and stars; +0.3% damage reduction while holding knives and stars; +2 defense while holding knives and stars (2 nodes); +2% knockback with knives and stars
* **Javelins and bones** (22): +1% damage with javelins and bones (2 nodes); +2% crit damage with javelins and bones (2 nodes); +1% crit chance with javelins and bones (2 nodes); +0.5 armor penetration with javelins and bones; +1% move speed while holding javelins and bones (2 nodes); +0.5% attack speed with javelins and bones; +0.5% damage to bosses with javelins and bones; +1% projectile speed with javelins and bones; 3% chance not to use up javelins and bones (3 nodes); +2% knockback with javelins and bones; +0.3% damage reduction while holding javelins and bones; +0.6 HP/s life regen while holding javelins and bones (3 nodes); +2 defense while holding javelins and bones (2 nodes)
* **Explosives** (21): +0.6 HP/s life regen while holding explosives (3 nodes); +0.5% crit chance with explosives; +0.5% attack speed with explosives; +1% damage with explosives (2 nodes); +1% crit damage with explosives; +0.5 armor penetration with explosives; +2% knockback with explosives; 1% chance not to use up explosives; +0.5% damage to bosses with explosives; +2% projectile speed with explosives (2 nodes); +2% move speed while holding explosives (4 nodes); +2 defense while holding explosives (2 nodes); +0.3% damage reduction while holding explosives

### Magic

Branches: **Fury**, **Tempo**, **Guard**. Weapon groups: staves, spell tomes, magic guns, magic relics.

| Branch | Tier | Node | Effect per rank | Opens from |
|---|---|---|---|---|
| Centre | 1 | **Spell Training** | +1% magic damage |  |
| Fury | 2 | **Potency** | +1 magic damage | Spell Training |
| Fury | 2 | **Piercing Hex** | +1 armor penetration with a magic weapon | Spell Training |
| Fury | 3 | **Pinpoint** | +1% magic crit chance | Potency |
| Fury | 3 | **Giant Slayer** | +1% magic damage to bosses | Potency or Piercing Hex |
| Fury | 3 | **Coup de Grace** | +2% magic damage to enemies below 25% life | Piercing Hex |
| Fury | 4 | **Bloodlust** | +1% magic damage for 4s after a kill | Pinpoint or Last Stand |
| Fury | 4 | **Into the Fray** | +0.4% magic damage per enemy within 12 tiles (up to 3) | Giant Slayer or Pinpoint or Coup de Grace |
| Fury | 4 | **Shell Cracker** | +2% magic damage to enemies with 20+ defense | Coup de Grace or Adrenaline Rush |
| Fury | 5 | **Crimson Strike** | heal 1 life on a magic crit (once a second) | Bloodlust or Into the Fray |
| Fury | 5 | **Reaping** | heal 1 life when a magic attack kills an enemy | Into the Fray or Shell Cracker or Spring Step |
| Fury | 6 | ★ keystone **Full Reservoir** | up to +3% magic damage, scaling with how full your mana is | all of: Bloodlust and Crimson Strike |
| Fury | 6 | ★ keystone **Surge** | +2% magic crit chance for 3s after a magic crit | all of: Reaping and Shell Cracker and Spring Step |
| Fury | 6 | ◆ capstone **Overload** | +9% magic crit damage | Full Reservoir or Surge |
| Tempo | 2 | **Quick Incantation** | +1% magic speed | Spell Training |
| Tempo | 2 | **Fleet Caster** | +2% move speed while holding a magic weapon | Spell Training |
| Tempo | 3 | **Adrenaline Rush** | +1.2% magic speed and move speed for 3s after a kill | Quick Incantation |
| Tempo | 3 | **Rhythm** | +0.3% magic speed per hit in a row, up to 5 | Quick Incantation or Fleet Caster |
| Tempo | 3 | **Evasion** | 0.3% chance to dodge a hit while holding a magic weapon | Fleet Caster |
| Tempo | 4 | **Spring Step** | +0.2 jump speed while holding a magic weapon | Adrenaline Rush or Coup de Grace |
| Tempo | 4 | **Fleet Foot** | +1.5% move speed | Rhythm or Adrenaline Rush or Evasion |
| Tempo | 4 | **Quick Start** | +5% acceleration while holding a magic weapon | Evasion or Stout Heart |
| Tempo | 5 | **Efficiency** | -1% mana cost while holding a magic weapon | Spring Step or Fleet Foot |
| Tempo | 5 | **Tranquility** | +2 mana regeneration | Fleet Foot or Quick Start or Spiked Guard |
| Tempo | 6 | ★ keystone **Chain Casting** | each cast in a row cuts mana cost by 0.6%, up to 5 stacks | all of: Spring Step and Efficiency |
| Tempo | 6 | ★ keystone **Ley Line** | +3 mana regeneration while standing still | all of: Tranquility and Quick Start and Spiked Guard |
| Tempo | 6 | ◆ capstone **Wellspring** | +9 max mana | Chain Casting or Ley Line |
| Guard | 2 | **Mana Shield** | +0.5% damage reduction while holding a magic weapon | Spell Training |
| Guard | 2 | **Meditation** | +0.5 HP/s life regen while holding a magic weapon | Spell Training |
| Guard | 3 | **Stout Heart** | +5 max life while holding a magic weapon | Mana Shield |
| Guard | 3 | **Arcane Push** | +4% magic knockback | Mana Shield or Meditation |
| Guard | 3 | **Last Stand** | +1% damage reduction below 35% life | Meditation |
| Guard | 4 | **Spiked Guard** | attackers take 5% of their contact damage while you hold a magic weapon | Stout Heart or Evasion |
| Guard | 4 | **Grit** | +2 defense for 3s after you are hit | Arcane Push or Stout Heart or Last Stand |
| Guard | 4 | **Hardened** | +1 defense | Last Stand or Pinpoint |
| Guard | 5 | **Vigor** | +5 max life | Spiked Guard or Grit |
| Guard | 5 | **Toughness** | +0.5% damage reduction | Grit or Hardened or Bloodlust |
| Guard | 6 | ★ keystone **Aegis of Mind** | +1.5% damage reduction while above 50% mana | all of: Spiked Guard and Vigor |
| Guard | 6 | ★ keystone **Spellthief** | restore 5 mana when magic kills an enemy | all of: Toughness and Hardened and Bloodlust |
| Guard | 6 | ◆ capstone **Spellweave Robes** | +1.5 defense while holding a magic weapon | Aegis of Mind or Spellthief |

**Sub nodes** (66, 1 point and 1 rank each, no icon): **+1 Intelligence**, **+1 Wisdom**, plus small weapon bonuses that only work with their group. Totals if you took every sub node of that group:

* **Staves** (16): +0.5% damage to bosses with staves; +0.5 armor penetration with staves; +1% crit damage with staves; +0.5% damage with staves; +0.2 HP/s life regen while holding staves; +0.5% move speed while holding staves; +2% projectile speed with staves (2 nodes); +0.5% attack speed with staves; -1% mana cost with staves (2 nodes); +2% knockback with staves; +0.9% damage reduction while holding staves (3 nodes); +1 defense while holding staves
* **Spell tomes** (16): +1% crit damage with spell tomes; +2 defense while holding spell tomes (2 nodes); +0.5% attack speed with spell tomes; +0.5% damage to bosses with spell tomes; +0.5% crit chance with spell tomes; +1% projectile speed with spell tomes; +0.9% damage reduction while holding spell tomes (3 nodes); +0.5 armor penetration with spell tomes; +6% knockback with spell tomes (3 nodes); +0.2 HP/s life regen while holding spell tomes; +0.5% damage with spell tomes
* **Magic guns** (16): +0.5 armor penetration with magic guns; +0.5% damage with magic guns; +0.4 HP/s life regen while holding magic guns (2 nodes); +0.3% damage reduction while holding magic guns; +0.5% move speed while holding magic guns; +1% projectile speed with magic guns; -2% mana cost with magic guns (4 nodes); +0.5% attack speed with magic guns; +1 defense while holding magic guns; +2% knockback with magic guns; +0.5% crit chance with magic guns; +0.5% damage to bosses with magic guns
* **Magic relics** (16): +0.5% damage to bosses with magic relics; +0.5 armor penetration with magic relics; +0.5% crit chance with magic relics; +1% crit damage with magic relics; +1 defense while holding magic relics; +1% projectile speed with magic relics; +0.6 HP/s life regen while holding magic relics (3 nodes); +0.5% attack speed with magic relics; +6% knockback with magic relics (3 nodes); +0.6% damage reduction while holding magic relics (2 nodes); +0.5% damage with magic relics

### Summons

Branches: **Minions**, **Sentries**. Weapon groups: brawler minions, shooter minions, growing minions, turrets, traps and auras.

| Branch | Tier | Node | Effect per rank | Opens from |
|---|---|---|---|---|
| Centre | 1 | **Summon Training** | +1% summon damage |  |
| Minions | 2 | **Sharp Fangs** | +1 summon damage | Summon Training |
| Minions | 2 | **Rending Bites** | +1 armor penetration for your summons | Summon Training |
| Minions | 3 | **Bloodlust** | +1% summon damage for 4s after a kill | Sharp Fangs |
| Minions | 3 | **Into the Fray** | +0.4% summon damage per enemy within 12 tiles (up to 3) | Sharp Fangs or Rending Bites |
| Minions | 3 | **Pounce** | +3% summon knockback | Rending Bites |
| Minions | 4 | **Night Hunter** | +1% summon damage at night | Bloodlust |
| Minions | 4 | **Soul Feast** | heal 1 life when a summon attack kills an enemy | Into the Fray or Bloodlust or Pounce |
| Minions | 4 | **Skittish** | 0.3% chance to dodge a hit while you have a minion or sentry out | Pounce |
| Minions | 5 | **Nimble Stride** | +1.5% move speed | Night Hunter or Soul Feast |
| Minions | 5 | **Soothing Presence** | +0.3 HP/s life regen | Soul Feast or Skittish |
| Minions | 6 | ★ keystone **Swarm Tactics** | +0.6% minion damage per active minion (up to 10) | all of: Night Hunter and Nimble Stride |
| Minions | 6 | ★ keystone **Protective Pack** | +0.2% damage reduction per active minion (up to 5) | all of: Skittish and Soothing Presence |
| Minions | 6 | ◆ capstone **Legion** | +0.3 minion slots (whole slots only) | Swarm Tactics or Protective Pack |
| Sentries | 2 | **Giant Slayer** | +1% summon damage to bosses | Summon Training |
| Sentries | 2 | **Plate Splitter** | +2% summon damage to enemies with 20+ defense | Summon Training |
| Sentries | 3 | **Coup de Grace** | +2% summon damage to enemies below 25% life | Giant Slayer |
| Sentries | 3 | **Armored Casing** | +1 defense | Giant Slayer or Plate Splitter |
| Sentries | 3 | **Sunlit Fury** | +1% summon damage during the day | Plate Splitter |
| Sentries | 4 | **Bulkhead** | +0.5% damage reduction | Coup de Grace |
| Sentries | 4 | **Brace** | +2 defense for 3s after you are hit | Armored Casing or Coup de Grace or Sunlit Fury |
| Sentries | 4 | **Last Stand** | +1% damage reduction below 35% life | Sunlit Fury |
| Sentries | 5 | **Spiked Barricade** | attackers take 5% of their contact damage while you have a minion or sentry out | Bulkhead or Brace |
| Sentries | 5 | **Spare Battery** | +6 max mana | Brace or Last Stand |
| Sentries | 6 | ★ keystone **Killzone** | +3% sentry damage to enemies within 15 tiles of you | all of: Bulkhead and Spiked Barricade |
| Sentries | 6 | ★ keystone **Fortify** | +1% damage reduction within 15 tiles of your sentry | all of: Last Stand and Spare Battery |
| Sentries | 6 | ◆ capstone **Architect** | +0.3 sentry slots (whole slots only) | Killzone or Fortify |

**Sub nodes** (42, 1 point and 1 rank each, no icon): **+1 Spirit**, **+1 Command**, plus small weapon bonuses that only work with their group. Totals if you took every sub node of that group:

* **Brawler minions** (9): +0.5 armor penetration with brawler minions; +0.2 HP/s life regen while you have brawler minions out; +2% knockback with brawler minions; +0.5 damage with brawler minions; +0.3% damage reduction while you have brawler minions out; +2 defense while you have brawler minions out (2 nodes); +0.5% damage with brawler minions; +0.5% damage to bosses with brawler minions
* **Shooter minions** (4): +2% knockback with shooter minions; +0.5% move speed while you have shooter minions out; +0.5% damage with shooter minions; +0.5% damage to bosses with shooter minions
* **Growing minions** (7): +0.5 armor penetration with growing minions; +1 defense while you have growing minions out; +0.5% damage with growing minions; +0.2 HP/s life regen while you have growing minions out; +0.3% damage reduction while you have growing minions out; +0.5% damage to bosses with growing minions; +0.5 damage with growing minions
* **Turrets** (9): +0.5 damage with turrets; +0.5 armor penetration with turrets; +1% move speed while you have turrets out (2 nodes); +1 defense while you have turrets out; +4% knockback with turrets (2 nodes); +0.5% damage with turrets; +0.5% damage to bosses with turrets
* **Traps and auras** (11): +6% knockback with traps and auras (3 nodes); +0.4 HP/s life regen while you have traps and auras out (2 nodes); +0.5% damage with traps and auras; +0.6% damage reduction while you have traps and auras out (2 nodes); +1 defense while you have traps and auras out; +1% move speed while you have traps and auras out (2 nodes)

### Mining

Branches: **Delve**, **Haste**, **Grit**. Weapon groups: pickaxes, drills.

| Branch | Tier | Node | Effect per rank | Opens from |
|---|---|---|---|---|
| Centre | 1 | **Miner's Grip** | +2% mining speed |  |
| Delve | 2 | **Rich Vein** | 2% chance for mined ore to drop an extra ore | Miner's Grip |
| Delve | 2 | **Pick Fighter** | +2% damage with pickaxes and drills | Miner's Grip |
| Delve | 3 | **Rock Study** | +3% XP from mining | Rich Vein or Pick Fighter or Hardy Lungs |
| Delve | 4 | ◆ capstone **Glittering Stone** | 0.4% chance for mined stone to drop a random gem | Rock Study |
| Haste | 2 | **Tunnel Runner** | +2% move speed underground | Miner's Grip |
| Haste | 2 | **Long Reach** | +1 tile mining reach | Miner's Grip |
| Haste | 3 | **Night Owl** | night vision underground; +1 breath | Tunnel Runner or Long Reach or Pick Fighter |
| Haste | 4 | ◆ capstone **Deep Vision** | ore and treasure glow underground; +2% mining speed | Night Owl |
| Grit | 2 | **Stone Skin** | +1 defense underground | Miner's Grip |
| Grit | 2 | **Hardy Lungs** | +10 breath | Miner's Grip |
| Grit | 3 | **Danger Sense** | see traps underground; +1 defense underground | Stone Skin or Hardy Lungs or Long Reach |
| Grit | 4 | ◆ capstone **Cave Dweller** | +1% damage reduction underground | Danger Sense |

**Sub nodes** (18, 1 point and 1 rank each, no icon): **+1 Endurance**, **+1 Vitality**, plus small weapon bonuses that only work with their group. Totals if you took every sub node of that group:

* **Pickaxes** (8): +2 defense while holding pickaxes (2 nodes); +0.5% damage with pickaxes; +1% move speed underground while holding pickaxes; +1% mining speed with pickaxes; +0.6% damage reduction while holding pickaxes (2 nodes); 0.5% chance for extra ore with pickaxes
* **Drills** (8): +2 defense while holding drills (2 nodes); +1% mining speed with drills; 0.5% chance for extra ore with drills; +1% move speed underground while holding drills; +0.9% damage reduction while holding drills (3 nodes)

### Fishing

Branches: **Luck**, **Patience**, **Calm**. Weapon groups: fishing rods.

| Branch | Tier | Node | Effect per rank | Opens from |
|---|---|---|---|---|
| Centre | 1 | **Steady Line** | +2 fishing power |  |
| Luck | 2 | **Lucky Lure** | 2% chance for a catch to roll one rarity higher | Steady Line |
| Luck | 2 | **Twin Hook** | 2% chance to catch double (not quest fish) | Steady Line |
| Luck | 3 | **Logbook** | +5% XP from fishing and Angler quests | Lucky Lure or Twin Hook or Waders |
| Luck | 4 | ◆ capstone **Treasure Diver** | +3% chance to fish up a crate | Logbook |
| Patience | 2 | **Bait Saver** | 5% chance not to use bait | Steady Line |
| Patience | 2 | **High Test Line** | your line never breaks; +1 fishing power | Steady Line |
| Patience | 3 | **Lava Angler** | fish in lava; +1 fishing power | Bait Saver or High Test Line or Twin Hook |
| Patience | 4 | ◆ capstone **Sonar Sense** | see what's on the hook; +2 fishing power | Lava Angler |
| Calm | 2 | **Calm Waters** | +0.4 HP/s life regen while holding a fishing rod | Steady Line |
| Calm | 2 | **Waders** | +1 defense while holding a fishing rod | Steady Line |
| Calm | 3 | **Shore Stroll** | +2% move speed while holding a fishing rod | Calm Waters or Waders or High Test Line |
| Calm | 4 | ◆ capstone **Fish Finder** | shows weather, moon and fishing power; +2 fishing power | Shore Stroll |

**Sub nodes** (18, 1 point and 1 rank each, no icon): **+1 Wisdom**, **+1 Vitality**, plus small weapon bonuses that only work with their group. Totals if you took every sub node of that group:

* **Fishing rods** (16): +0.4 HP/s life regen while holding fishing rods (4 nodes); 1% chance to catch double with fishing rods (2 nodes); 0.5% chance for a rarer catch with fishing rods; +0.5% crate chance with fishing rods; +6 fishing power with fishing rods (6 nodes); 2% chance not to use bait with fishing rods (2 nodes)

### Mana balance

Wisdom, Mana Efficiency and the Magic web together can cut mana cost by at most **30%** (config: Max mana cost reduction). Vanilla gear such as the Mana Flower is not counted. The most max mana the mod adds is about **+250** (Intelligence +100 at the stat cap, Arcana gems +100, proficiency nodes +60). This keeps mages balanced on today's tModLoader, which still runs Terraria 1.4.4. It also leaves room for the 1.4.5 mana rework, where regen grows with max mana and drops to 5% while casting.

## Example builds

Nothing is locked to a class, so these are only starting points. The deck has 36 builds with stat bars; these are a few older ones.

* **Juggernaut knight**: Vitality, Strength, Endurance. Fortitude, Resilience and Brambles gems. Melee web: Guard area (Parry Stance, Iron Skin, Stout Heart). Ascension: Lifesteal, Dodge.
* **Glass-cannon mage**: Intelligence, Wisdom, Agility. Precision, Ferocity and Arcana gems. Magic web: Fury area up to Full Reservoir (keep your mana topped up). Ascension: Crit Damage.
* **Gunslinger**: Dexterity, Agility, Finesse for speed overlap. Haste and Edge gems. Guns web: Ammo Discipline and Hot Loads. Ascension: Ammo Saving.
* **Ninja**: Deftness, Agility, Dexterity. Swiftness and Precision gems. Throwing web: Tempo area up to Strike and Fade (keep moving).
* **Beastmaster**: Spirit, Vitality, Endurance. Edge, Might and Vigor gems Summons web: Minions side up to Protective Pack. Ascension: Boss Slayer.
* **Warlord (whip + minions)**: Command, Spirit, Agility. Haste and Thirst gems. Whips web: Tempo area up to Rally Cry (whip to power up your minions), Far Lash capstone.
* **Fortress engineer**: Command, Endurance, Vitality. Fortitude and Resilience gems. Summons web: Sentries side up to Fortify.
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
| | 168 points (a full weapon web) | about 19 platinum (38 in Hardmode) |

## Multiplayer

Supported. The server decides enemy levels and XP and sends it to players; stats and Ascension sync to other players (Devotion's aura needs that). Players keep their own levels in their character file. With Multiplayer level sync on, characters above the world's level cap play at the cap until bosses raise it.

## Not in this version

No runtime playtest yet (it compiles and loads cleanly in a tModLoader server). Expect to tune XP speed, gem drop rates and the level penalties after a few hours of play.
