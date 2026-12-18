# Generates the builds slides and the /rpgtest presets from one list.
# Ratings: dmg, def, move, sup, diff (1-5).
B = {
"warrior": ("Warrior · melee", "Getting stuck in", "More ways to swing", [
 ("Tank · broadsword","Juggernaut knight","You walk into the crowd and just don't fall over. Enmity pulls everything onto you and Brambles hurts whatever hits you.",
  "Vitality, Endurance, Strength","Fortitude, Resilience, Brambles","Melee: Composure (Guard)","Guts, Enmity, Heroics","Lifesteal, Dodge","Crowds, events, contact damage","Fast fliers and kiting enemies",(2,5,1,2,1)),
 ("Bruiser · lifesteal","Berserker","The lower your life, the harder you hit. Dive in, drop under 30%, then steal it all back before things go wrong.",
  "Strength, Vitality, Finesse","Thirst, Ferocity, Mending","Melee: Berserker (Fury)","Last Stand, Bloodrush, Heroics","Lifesteal, Crit Damage","Long boss fights with steady hits","Burst damage that skips low life",(4,3,2,1,4)),
 ("Skirmisher · yoyo","Duelist","Dodge, then punish. Every dodge opens a crit window, so you play quick and slippery instead of tanky.",
  "Finesse, Agility, Strength","Precision, Haste, Swiftness","Melee: Riposte (Tempo)","Battle Trance, Sprinter, Exploit Weakness","Dodge, Crit Damage","Single bosses with readable attacks","Swarms where the dodges run out",(4,2,4,1,4)),
 ("Tank bard · The Axe","Skald","Plays the Drum Set and The Axe, then stands up front. Devotion and Enmity both pull aggro, so the boss chases you while your team does the damage.",
  "Endurance, Devotion, Vitality","Fortitude, Resilience, Mending","Melee: Composure (Guard)","Pitch Perfect, Enmity, Steadfast","Dodge, Lifesteal","Bosses that chase one target","Solo play, slow kills",(2,5,1,4,3)),
 ("Finisher · heavy weapons","Executioner","Slow, heavy swings that end fights. Big hits on big targets, then Coup de Grace cleans up whatever's left on low life.",
  "Strength, Finesse, Vitality","Ferocity, Edge, Impact","Melee: Berserker (Fury)","Heavy Blows, Coup de Grace, Slayer","Crit Damage, Armor Pen.","Bosses and armored enemies","Fast swarms, slow to turn",(5,3,1,1,3)),
 ("Aerial · spears","Skylancer","You fight from the air. Air Step keeps you off the ground, Aerial Ace buffs hits while you're airborne and dodges feed Riposte.",
  "Finesse, Agility, Strength","Haste, Precision, Swiftness","Melee: Riposte (Tempo)","Aerial Ace, Air Step, Safe Landing","Dodge, Crit Damage","Ground bosses, open arenas","Tight caves and flying bosses",(4,2,5,1,5)),
]),
"marksman": ("Marksman · ranged", "Keeping your distance", "More ways to shoot", [
 ("Close-range gunner","Gunslinger","Mid range, and you win the trade with fire rate. Holding the trigger speeds you up, so stay on target.",
  "Dexterity, Agility, Finesse","Haste, Edge, Precision","Guns: Hair Trigger (Tempo)","Steady Aim, Opening Strike, Sprinter","Ammo Saving, Crit Damage","Mid-range bosses, steady targets","Ammo costs, fights that make you retreat",(4,2,3,1,2)),
 ("Sniper · bow","Deadeye","Hits hardest from over 30 tiles away. Play high ground and big arenas so you can keep that distance.",
  "Dexterity, Agility, Vitality","Ferocity, Precision, Swiftness","Bows: Long Shot (Fury)","Steady Aim, Giant Slayer, Watchful Eye","Crit Damage, Armor Pen.","Big arenas, slow bosses","Cramped caves and close swarms",(5,1,3,1,4)),
 ("Defensive gunner","Suppressor","Shoot enemies to weaken their hits. Less damage, but you can hold a corridor or cover a friend for ages.",
  "Dexterity, Endurance, Vitality","Might, Resilience, Vigor","Guns: Suppressing Fire (Guard)","Thick Skin, Steadfast, Stoneskin","Boss Slayer, Ammo Saving","Holding a corridor, protecting friends","Racing a timer",(3,4,2,3,2)),
 ("Tracker · bow","Hunter","Pick one target and never let go. Hunter's Mark stacks on repeat hits and Scan+ shows exactly how much life it has left.",
  "Dexterity, Finesse, Agility","Precision, Ferocity, Haste","Bows: Hunter's Mark (Tempo)","Scan+, Bounty Hunter, Exploit Weakness","Crit Damage, Boss Slayer","Single bosses, elites","Crowds that split your fire",(5,2,3,1,3)),
 ("Kiter · bow","Ranger","Nothing gets close. Keep Your Distance pays you for space and the movement abilities make sure you keep it.",
  "Dexterity, Agility, Vitality","Swiftness, Fortitude, Impact","Bows: Keep Your Distance (Guard)","Sprinter, Air Step, Low Profile","Dodge, Ammo Saving","Slow bosses, open maps","Fast chasers and tight spaces",(3,2,5,1,3)),
 ("Brawler · shotgun","Shotgunner","A gun played like a melee weapon. Point Blank pays off up close and you carry enough life and lifesteal to stand there.",
  "Dexterity, Vitality, Endurance","Thirst, Edge, Resilience","Guns: Point Blank (Fury)","Bloodrush, Rebound, Heroics","Lifesteal, Ammo Saving","Close bosses, swarms","Anything that keeps its distance",(4,4,2,1,3)),
]),
"rogue": ("Rogue · throwing", "Hit hard, keep moving", "More ways to throw", [
 ("Hit and run","Ninja","Never stop moving. Your damage stays up while you run, so circle the boss and throw on the move.",
  "Deftness, Agility, Dexterity","Swiftness, Precision, Haste","Throwing: Strike and Fade (Tempo)","Quick Hands, Sprinter, Aerial Ace","Dodge, Crit Damage","Bosses you can circle","Tight spaces where you have to stand still",(4,1,5,1,4)),
 ("Opener · burst","Assassin","Deletes fresh targets. Big bonuses on full-life enemies, so you clear waves one target at a time.",
  "Deftness, Finesse, Agility","Ferocity, Edge, Might","Throwing: Assassinate (Fury)","Opening Strike, Coup de Grace, Exploit Weakness","Crit Damage, Armor Pen.","Waves of fresh enemies","Long single-target fights",(5,1,4,1,3)),
 ("Brawler · javelins","Avenger","Take a hit, hit back harder. Tankier stats so you can stand still and punish anything that touches you.",
  "Deftness, Vitality, Endurance","Fortitude, Thirst, Brambles","Throwing: Vengeful Toss (Guard)","Rebound, Thick Skin, Last Stand","Lifesteal, Boss Slayer","Brawls where you get hit anyway","Enemies that never reach you",(3,4,2,1,2)),
 ("Farmer · loot","Treasure thief","Kill fast and walk away richer. More money, better chest luck and better drops, and Strike and Fade keeps you moving.",
  "Deftness, Agility, Vitality","Swiftness, Fortune, Insight","Throwing: Strike and Fade (Tempo)","Plunder, Bounty Hunter, Lucky Find","Luck, Ammo Saving","Farming, events, gold","Hard bosses",(3,2,4,1,2)),
 ("Explosives · grenades","Demolitionist","Clears crowds from range with grenades and bombs. Assassinate makes your first throw into a fresh pack hit hard.",
  "Deftness, Endurance, Vitality","Might, Edge, Impact","Throwing: Assassinate (Fury)","Quick Hands, Steadfast, Heavy Blows","Armor Pen., Ammo Saving","Invasions and packed caves","Single bosses after the first throw",(4,3,2,1,2)),
 ("Roaming bard · throwing","Troubadour","Never stops moving. Throws knives between songs and rolls Swiftness for the team with Rain Song, so it's great for chases and exploring.",
  "Deftness, Devotion, Agility","Swiftness, Haste, Mending","Throwing: Strike and Fade (Tempo)","Pitch Perfect, Antidote, Aerial Ace","Dodge, Crit Damage","Flying bosses, chases, exploring","Tanky bosses, low defense",(3,1,5,4,3)),
]),
"mage": ("Mage · magic", "Living off your mana", "Bard and more ways to cast", [
 ("Burst caster","Glass cannon","Keep your mana near full for top damage, then dump one huge volley. You fold if something catches you, so stay way back.",
  "Intelligence, Wisdom, Agility","Precision, Ferocity, Arcana","Magic: Full Reservoir (Fury)","Arcane Focus, Meditation, Scan","Crit Damage, Mana Efficiency","Bursting bosses from range","Getting caught",(5,1,3,1,4)),
 ("Front-line caster","Battlemage","Spare mana works as armor. Stay above half mana to take less damage and fight up close with short-range spells.",
  "Intelligence, Endurance, Vitality","Arcana, Resilience, Renewal","Magic: Aegis of Mind (Guard)","Arcane Focus, Thick Skin, Guts","Mana Efficiency, Dodge","Close fights with steady mana","Running dry",(3,4,2,1,3)),
 ("Sustained fire","Chain caster","Never stop casting. Every spell in a row costs less, so it suits rapid-fire weapons and long boss fights.",
  "Intelligence, Wisdom, Agility","Haste, Might, Renewal","Magic: Chain Casting (Tempo)","Meditation, Battle Trance, Sprinter","Mana Efficiency, Boss Slayer","Long fights, rapid-fire weapons","Stop-and-go fights that reset the chain",(4,2,3,1,2)),
 ("Mage subclass · instruments","Bard","Pitch Perfect turns your instruments into team buffs and heals. Devotion boosts the healing, and crits can replay a song or cut the harp heal cooldown.",
  "Intelligence, Devotion, Wisdom","Precision, Ferocity, Mending","Magic: Aegis of Mind (Guard)","Pitch Perfect, Guardian Aura, Meditation","Crit Damage, Mana Efficiency","Multiplayer, long fights","Solo damage races",(3,2,2,5,3)),
 ("One big hit","Spellsniper","Fill your mana, then open with the biggest spell you've got. Full Reservoir and Opening Strike make that first cast count.",
  "Intelligence, Wisdom, Dexterity","Ferocity, Precision, Arcana","Magic: Full Reservoir (Fury)","Opening Strike, Giant Slayer, Slayer","Crit Damage, Boss Slayer","Bosses with clear openings","Swarms",(5,1,2,1,4)),
 ("Seasonal · events","Stormcaller","Built to win invasions. Event abilities hit harder during moons and eclipses and Chain Casting keeps the spells coming.",
  "Intelligence, Wisdom, Agility","Arcana, Renewal, Haste","Magic: Chain Casting (Tempo)","Frostbite, Sunspot, Harvest Moon","Mana Efficiency, Armor Pen.","Moons, eclipses, invasions","Normal days",(4,2,3,1,3)),
]),
"summoner": ("Summoner · minions, whips, sentries", "Letting others fight", "More ways to command", [
 ("Minion tank","Beastmaster","Every minion out makes you tougher. Stay in the fight with your pack and shrug off hits while they work.",
  "Spirit, Vitality, Endurance","Might, Vigor, Fortitude","Minions: Protective Pack (Guard)","Pack Leader, Thick Skin, Guts","Boss Slayer, Dodge","Staying alive while minions work","Bosses that out-damage your pack",(3,4,2,1,1)),
 ("Whip commander","Warlord","Whip the target to power up your minions. Fight at whip range and keep hitting so the buff never drops.",
  "Command, Spirit, Agility","Haste, Thirst, Swiftness","Whips: Rally Cry (Tempo)","Drill Sergeant, Pack Leader, Sprinter","Lifesteal, Crit Damage","Mobile fights at whip range","Long-range enemies you can't whip",(4,2,4,2,3)),
 ("Summoner bard · sentries","Conductor","Sentries and minions do the fighting, so your hands are free for instruments. Plays every song in turn and keeps the whole party buffed.",
  "Devotion, Spirit, Command","Mending, Renewal, Vigor","Sentries: Decoy (Guard)","Pitch Perfect, Guardian Aura, Pack Leader","Dodge, Luck","Arena bosses, events","Moving fights, sentries stay behind",(2,2,2,5,2)),
 ("One strong minion","Lone wolf","Leave your minion slots empty on purpose. Alpha Bond turns every empty slot into damage for the one minion you keep.",
  "Spirit, Vitality, Agility","Might, Precision, Vigor","Minions: Alpha Bond (Fury)","Pack Leader, Giant Slayer, Sprinter","Boss Slayer, Crit Damage","Single bosses and elites","Crowds",(4,2,3,1,3)),
 ("Swarm","Swarm lord","The opposite of the lone wolf. Fill every slot and Swarm Tactics adds damage for each minion out.",
  "Spirit, Command, Vitality","Might, Vigor, Fortitude","Minions: Swarm Tactics (Tempo)","Pack Leader, Drill Sergeant, Thick Skin","Boss Slayer, Dodge","Crowds and events","Armored bosses",(4,3,2,1,2)),
 ("Turret rush","Engineer","Drop sentries right where the fight is. Overclock powers up every sentry you place, so you keep rebuilding mid-fight.",
  "Command, Endurance, Vitality","Might, Fortitude, Resilience","Sentries: Overclock (Tempo)","Drill Sergeant, Steadfast, Eternia Ward","Boss Slayer, Armor Pen.","Arena bosses, Old One's Army","Bosses that drag the fight away",(4,3,1,1,2)),
]),
"hybrid": ("Hybrids · two classes in one", "Bending the rules", "More mixes", [
 ("Multiplayer support","Battle medic","Keeps the team standing. Allies near you take less damage and get extra defense, and you heal more from everything.",
  "Devotion, Vitality, Endurance","Mending, Renewal, Vigor","Any weapon web (Guard keystone)","Guardian Aura, Antidote, Lifeline","Lifesteal, Dodge","Multiplayer teams","Solo play, low damage",(1,4,2,5,2)),
 ("Melee and magic","Spellblade","Swords up close, staffs at range. Finesse and Intelligence both add damage, so you swap weapons as the fight changes.",
  "Finesse, Intelligence, Agility","Might, Haste, Arcana","Melee or Magic web, one keystone","Momentum, Arcane Focus, Sprinter","Crit Damage, Mana Efficiency","Changing fights, mixed enemies","Points spread thin",(4,2,3,1,4)),
 ("Mining, fishing, building","Explorer","Levels through the world, not just fights. Mining and fishing XP plus the utility abilities make it the best world builder.",
  "Agility, Vitality, Strength","Delving, Reach, Lure","Mining and Fishing webs","Borer, Attunement, Builder","Luck, Dodge","Levelling from mining, fishing, building","Hard boss fights",(1,2,4,2,1)),
 ("Melee and summon","Whip knight","Swing a whip up close and let the minions finish things. Flay Alive punishes anything already low.",
  "Command, Strength, Vitality","Might, Haste, Fortitude","Whips: Flay Alive (Fury)","Drill Sergeant, Coup de Grace, Thick Skin","Lifesteal, Boss Slayer","Mid-range bosses","Points spread thin",(4,3,2,1,3)),
 ("Ranged and magic","Gunmage","Guns for steady damage, spells for bursts. Swap to magic when the ammo starts running low.",
  "Dexterity, Intelligence, Wisdom","Precision, Arcana, Haste","Guns: Hair Trigger (Tempo)","Steady Aim, Arcane Focus, Sprinter","Crit Damage, Ammo Saving","Anything at range","Close fights, low defense",(4,1,3,1,4)),
 ("Fishing and support","Angler bard","A chill helper for co-op. Fishes up crates and potions, then plays songs to keep everyone buffed.",
  "Devotion, Agility, Vitality","Lure, Fortune, Insight","Fishing web","Pitch Perfect, Master Angler, Tidecaller","Luck, Dodge","Co-op worlds, long sessions","Fighting on your own",(1,2,3,4,1)),
]),
}
import html, json, os, sys
H = lambda s: html.escape(s, quote=False)
LBL = ("Damage","Defense","Mobility","Support","Difficulty")
CAT = {"Strength":"Damage","Finesse":"Damage","Dexterity":"Damage","Deftness":"Damage","Intelligence":"Damage",
       "Wisdom":"Damage","Spirit":"Damage","Command":"Damage","Vitality":"Defense","Endurance":"Defense",
       "Agility":"Mobility","Devotion":"Support"}
SHARE = (0.45, 0.33, 0.22)  # how a build spreads its points over its three stats, most invested first
def bars_from_stats(stats):
    """Damar (18 Dec): the bars show where the build's stat points go, not a guess."""
    tot = {"Damage":0.0,"Defense":0.0,"Mobility":0.0,"Support":0.0}
    for st,sh in zip([x.strip() for x in stats.split(",")], SHARE):
        tot[CAT[st]] += sh
    return [tot[k] for k in ("Damage","Defense","Mobility","Support")]
def card(b):
    tag,name,how,stats,gems,key,ab,asc,good,bad,r = b
    def _track(v):
        parts = (f'<div class="fill" style="flex:{v}"></div>' if v else '') + (f'<div class="rest" style="flex:{5-v}"></div>' if v < 5 else '')
        return f'<div class="track">{parts}</div>'
    bars = "".join(f'<div class="bar{" diff" if i==4 else ""}"><p class="lbl">{LBL[i]}</p>{_track(v)}<p class="val">{v}/5</p></div>' for i,v in enumerate(r))
    return (f'<div class="card"><p class="tag">{H(tag)}</p><h3>{H(name)}</h3><p class="how">{H(how)}</p>'
            + '<div class="kv">' + "".join(f'<p class="k">{k}</p><p class="v">{H(v)}</p>' for k,v in (("Stats",stats),("Gems",gems),("Keystone",key),("Abilities",ab),("Ascension",asc),("Good at",good),("Bad at",bad))) + '</div>'
            f'<div class="bars">{bars}</div></div>')
out = sys.argv[1]
for key,(eb,t1,t2,bs) in B.items():
    for part,(title,chunk) in enumerate([(t1,bs[:3]),(t2,bs[3:])]):
        sid = f"builds-{key}" + ("-2" if part else "")
        open(os.path.join(out, sid+".html"),"w").write(
            f'<section id="{sid}" class="light" style="gap:24px;">\n<div class="head"><p class="eyebrow">Example builds · {H(eb)}{" · 2" if part else ""}</p><h2>{H(title)}</h2></div>\n'
            f'<div class="grid3 bld">\n' + "\n".join(card(b) for b in chunk) + '\n</div>\n</section>\n')
# presets for /rpgtest
with open(sys.argv[2],"w") as f:
    for key,(_,_,_,bs) in B.items():
        for b in bs:
            f.write(f'\t\t\t"{b[1]}|{b[3]}|{b[6]}|{b[4]}",\n')
