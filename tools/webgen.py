# Generates Common/Proficiency/ProficiencyWebs.cs: the radial proficiency webs (Damar, 19 Dec 2026).
# Every web: a centre node and 3 themed branches (Fury, Tempo, Guard). Each branch has 10 nodes, 2 keystones and
# 1 capstone (gathering webs: 4 nodes per branch, the last a capstone). Every link carries a 1-rank sub node with a tiny
# bonus that only works with one weapon bucket. Two sub nodes per web give +1 to a stat.
# Run: python3 webgen.py <out.cs>
import math, random, sys

OUT = sys.argv[1]

# ---------------- Layouts ----------------
BRANCH_ANGLE = [-150.0, -30.0, 90.0]  # Fury up-left, Tempo up-right, Guard down (screen angles, y down)

def big_layout():
    shape = [  # name, radius, angle offset, row
        ('a0', .20, -20, 1), ('a1', .20, 20, 1),
        ('b0', .40, -38, 2), ('b1', .40, 0, 2), ('b2', .40, 38, 2),
        ('c0', .60, -44, 3), ('c1', .60, 0, 3), ('c2', .60, 44, 3),
        ('d0', .77, -24, 4), ('d1', .77, 24, 4),
        ('k0', .90, -48, 5), ('k1', .90, 48, 5),
        ('C', 1.0, 0, 5)]
    edges = [('o', 'a0'), ('o', 'a1'), ('a0', 'b0'), ('a0', 'b1'), ('a1', 'b1'), ('a1', 'b2'),
             ('b0', 'c0'), ('b1', 'c1'), ('b2', 'c2'), ('b0', 'c1'), ('b2', 'c1'),
             ('c0', 'd0'), ('c1', 'd0'), ('c1', 'd1'), ('c2', 'd1'),
             ('c0', 'k0'), ('d0', 'k0'), ('c2', 'k1'), ('d1', 'k1'), ('k0', 'C'), ('k1', 'C')]
    cross = [('b2', 'c0'), ('b0', 'c2', True), ('c0', 'd1', True)]  # (from in i, to in j) or reversed (from j to i)
    requireAll = {'k0', 'k1'}
    keystones = {'k0', 'k1'}
    statEdges = {0: ('c1', 'd0'), 1: ('c1', 'd1')}
    return build(shape, edges, cross, requireAll, keystones, statEdges)

def small_layout():
    shape = [('a0', .30, -26, 1), ('a1', .30, 26, 1), ('b', .62, 0, 2), ('C', 1.0, 0, 3)]
    edges = [('o', 'a0'), ('o', 'a1'), ('a0', 'b'), ('a1', 'b'), ('b', 'C')]
    cross = [('a1', 'b')]
    statEdges = {0: ('a0', 'b'), 1: ('a1', 'b')}
    return build(shape, edges, cross, set(), set(), statEdges)

def build(shape, edges, cross, requireAll, keystones, statEdges):
    nodes = [dict(key=('o', -1), pos=(0.0, 0.0), row=0, kind='main', branch=-1, parents=[], all=False)]
    index = {('o', -1): 0}
    for b in range(3):
        for name, r, off, row in shape:
            a = math.radians(BRANCH_ANGLE[b] + off)
            kind = 'cap' if name == 'C' else 'key' if name in keystones else 'main'
            index[(name, b)] = len(nodes)
            nodes.append(dict(key=(name, b), pos=(r * math.cos(a), r * math.sin(a)), row=row, kind=kind, branch=b,
                              parents=[], all=name in requireAll))
    links = []  # (from index, to index, branch of child, is stat edge index or None)
    for b in range(3):
        for f, t in edges:
            fi = index[('o', -1)] if f == 'o' else index[(f, b)]
            stat = None
            for s, e in statEdges.items():
                if e == (f, t) and s == b:
                    stat = s
            links.append((fi, index[(t, b)], b, stat))
    for b in range(3):
        j = (b + 1) % 3
        for c in cross:
            if len(c) == 3:  # from branch j to branch b
                links.append((index[(c[0], j)], index[(c[1], b)], b, None))
            else:
                links.append((index[(c[0], b)], index[(c[1], j)], j, None))
    mains = len(nodes)
    for fi, ti, br, stat in links:
        p, q = nodes[fi]['pos'], nodes[ti]['pos']
        si = len(nodes)
        nodes.append(dict(key=('s', si), pos=((p[0] + q[0]) / 2, (p[1] + q[1]) / 2), row=nodes[ti]['row'],
                          kind='stat' if stat is not None else 'sub', stat=stat, branch=br, parents=[fi], all=False))
        nodes[ti]['parents'].append(si)
    return nodes, mains

BIG, BIG_MAIN = big_layout()
SMALL, SMALL_MAIN = small_layout()

# ---------------- Effects ----------------
# Text templates. {w} = weapon word ("melee"), {h} = "a melee weapon", {b} = bucket ("spears")
T = {
    'HitDamagePct': '+{0:P0} {w} damage', 'FlatDamage': '+{0} {w} damage', 'ArmorPen': '+{0} armor penetration with {h}',
    'Crit': '+{0}% {w} crit chance', 'CritDamage': '+{0:P0} {w} crit damage', 'BossDamage': '+{0:P0} {w} damage to bosses',
    'FinisherDamage': '+{0:P0} {w} damage to enemies below 25% life', 'KillRushDamage': '+{0:P0} {w} damage for 4s after a kill',
    'CrowdDamage': '+{0:P1} {w} damage per enemy within 12 tiles (up to 3)', 'ArmoredDamage': '+{0:P0} {w} damage to enemies with 20+ defense',
    'LifeOnCrit': 'heal {0} life on a {w} crit (once a second)', 'LifeOnKill': 'heal {0} life when a {w} attack kills an enemy',
    'NightDamage': '+{0:P0} {w} damage at night', 'DayDamage': '+{0:P0} {w} damage during the day',
    'UseSpeed': '+{0:P0} {w} speed', 'Velocity': '+{0:P0} {w} projectile speed', 'MoveSpeedHeld': '+{0:P0} move speed while holding {h}',
    'KillRushSpeed': '+{0:P1} {w} speed and move speed for 3s after a kill', 'HitStreakSpeed': '+{0:P1} {w} speed per hit in a row, up to 5',
    'HeldDodge': '{0:P1} chance to dodge a hit while holding {h}', 'JumpHeld': '+{0:0.#} jump speed while holding {h}',
    'MoveSpeed': '+{0:P1} move speed', 'AccelHeld': '+{0:P0} acceleration while holding {h}', 'ItemScale': '+{0:P0} melee weapon size',
    'WhipRange': '+{0:P0} whip range', 'AmmoSave': '{0:P0} chance not to use ammo with {h}', 'ConsumeSave': '{0:P0} chance not to use up a thrown weapon',
    'ManaCostHeld': '-{0:P0} mana cost while holding {h}', 'ManaRegen': '+{0} mana regeneration', 'MaxMana': '+{0} max mana',
    'MinionSlots': '+{0:0.#} minion slots (whole slots only)', 'SentrySlots': '+{0:0.#} sentry slots (whole slots only)',
    'SummonKnockback': '+{0:P0} summon knockback', 'SummonDamage': '+{0:P0} summon damage', 'LifeRegen': '+{0:0.#} HP/s life regen',
    'HeldDR': '+{0:P1} damage reduction while holding {h}', 'HeldDefense': '+{0} defense while holding {h}',
    'LifeRegenHeld': '+{0:0.#} HP/s life regen while holding {h}', 'MaxLifeHeld': '+{0} max life while holding {h}',
    'Knockback': '+{0:P0} {w} knockback', 'LowHpDR': '+{0:P0} damage reduction below 35% life',
    'ThornsHeld': 'attackers take {0:P0} of their contact damage while you hold {h}', 'HurtDefense': '+{0} defense for 3s after you are hit',
    'Defense': '+{0} defense', 'MaxLife': '+{0} max life', 'DamageReduction': '+{0:P1} damage reduction',
    'BastionDR': '+{0:P1} damage reduction while standing still with {h}',
}
# Per rank values for main nodes (5 ranks each by default).
V = {
    'HitDamagePct': .01, 'FlatDamage': 1, 'ArmorPen': 1, 'Crit': 1, 'CritDamage': .06, 'BossDamage': .01, 'FinisherDamage': .02,
    'KillRushDamage': .012, 'CrowdDamage': .004, 'ArmoredDamage': .015, 'LifeOnCrit': 1, 'LifeOnKill': 1, 'NightDamage': .01,
    'DayDamage': .01, 'UseSpeed': .01, 'Velocity': .04, 'MoveSpeedHeld': .02, 'KillRushSpeed': .012, 'HitStreakSpeed': .003,
    'HeldDodge': .003, 'JumpHeld': .2, 'MoveSpeed': .015, 'AccelHeld': .05, 'ItemScale': .06, 'WhipRange': .06, 'AmmoSave': .02,
    'ConsumeSave': .03, 'ManaCostHeld': .01, 'ManaRegen': 2, 'MaxMana': 6, 'MinionSlots': .2, 'SentrySlots': .2, 'SummonKnockback': .03,
    'SummonDamage': .02, 'LifeRegen': .3, 'HeldDR': .005, 'HeldDefense': 1, 'LifeRegenHeld': .5, 'MaxLifeHeld': 5, 'Knockback': .04,
    'LowHpDR': .01, 'ThornsHeld': .05, 'HurtDefense': 2, 'Defense': 1, 'MaxLife': 5, 'DamageReduction': .005, 'BastionDR': .015,
}
GEN_NAMES = {
    'BossDamage': 'Giant Slayer', 'FinisherDamage': 'Coup de Grace', 'KillRushDamage': 'Bloodlust', 'CrowdDamage': 'Into the Fray',
    'ArmoredDamage': 'Shell Cracker', 'LifeOnCrit': 'Crimson Strike', 'LifeOnKill': 'Reaping', 'NightDamage': 'Night Hunter',
    'DayDamage': 'Sunlit Fury', 'KillRushSpeed': 'Adrenaline Rush', 'HitStreakSpeed': 'Rhythm', 'HeldDodge': 'Evasion',
    'JumpHeld': 'Spring Step', 'MoveSpeed': 'Fleet Foot', 'AccelHeld': 'Quick Start', 'LifeRegen': 'Steady Breath',
    'LowHpDR': 'Last Stand', 'ThornsHeld': 'Spiked Guard', 'HurtDefense': 'Grit', 'Defense': 'Hardened', 'MaxLife': 'Vigor',
    'DamageReduction': 'Toughness', 'MaxLifeHeld': 'Stout Heart', 'ManaRegen': 'Tranquility', 'MaxMana': 'Deep Reserves',
    'SummonKnockback': 'Pounce', 'LifeRegenHeld': 'Second Breath', 'HeldDR': 'Guarded Stance', 'HeldDefense': 'Plated Grip',
    'Knockback': 'Heavy Blows', 'Crit': 'Keen Eye', 'UseSpeed': 'Swiftness', 'Velocity': 'Long Arm', 'MoveSpeedHeld': 'Light Step',
    'FlatDamage': 'Honed', 'ArmorPen': 'Piercer', 'CritDamage': 'Vital Strike', 'AmmoSave': 'Thrift', 'ManaCostHeld': 'Efficiency',
    'ConsumeSave': 'Retrieval', 'ItemScale': 'Extended Reach', 'WhipRange': 'Far Lash', 'SummonDamage': 'Overseer', 'MinionSlots': 'Legion', 'SentrySlots': 'Architect',
}

FURY = ['FlatDamage', 'ArmorPen', 'Crit', 'BossDamage', 'FinisherDamage', 'KillRushDamage', 'CrowdDamage', 'ArmoredDamage',
        'LifeOnCrit', 'LifeOnKill', 'NightDamage', 'DayDamage', 'CritDamage', 'SummonDamage']
TEMPO = ['UseSpeed', 'MoveSpeedHeld', 'KillRushSpeed', 'HitStreakSpeed', 'HeldDodge', 'JumpHeld', 'MoveSpeed', 'AccelHeld',
         'Velocity', 'LifeRegen', 'ManaRegen', 'MaxMana', 'SummonKnockback', 'DamageReduction']
GUARD = ['HeldDR', 'HeldDefense', 'LifeRegenHeld', 'MaxLifeHeld', 'Knockback', 'LowHpDR', 'ThornsHeld', 'HurtDefense',
         'Defense', 'MaxLife', 'DamageReduction', 'LifeRegen']

# Sub node bonuses (1 rank, tiny), by branch theme. Value and text with {b} = bucket.
SUB = {
    'HitDamagePct': (.005, '+{0:P1} damage with {b}'), 'Crit': (.5, '+{0:0.#}% crit chance with {b}'),
    'ArmorPen': (.5, '+{0:0.#} armor penetration with {b}'), 'CritDamage': (.01, '+{0:P0} crit damage with {b}'),
    'BossDamage': (.005, '+{0:P1} damage to bosses with {b}'), 'FlatDamage': (.5, '+{0:0.#} damage with {b}'),
    'UseSpeed': (.005, '+{0:P1} attack speed with {b}'), 'Velocity': (.01, '+{0:P0} projectile speed with {b}'),
    'ItemScale': (.01, '+{0:P0} size with {b}'), 'WhipRange': (.01, '+{0:P0} range with {b}'),
    'MoveSpeedHeld': (.005, '+{0:P1} move speed while holding {b}'), 'AmmoSave': (.01, '{0:P0} chance not to use ammo with {b}'),
    'ConsumeSave': (.01, '{0:P0} chance not to use up {b}'), 'ManaCostHeld': (.005, '-{0:P1} mana cost with {b}'),
    'Knockback': (.02, '+{0:P0} knockback with {b}'), 'HeldDefense': (1, '+{0} defense while holding {b}'),
    'HeldDR': (.003, '+{0:P1} damage reduction while holding {b}'), 'LifeRegenHeld': (.2, '+{0:0.#} HP/s life regen while holding {b}'),
    'MiningSpeed': (.01, '+{0:P0} mining speed with {b}'), 'DoubleOre': (.005, '{0:P1} chance for extra ore with {b}'),
    'UndergroundMoveSpeed': (.01, '+{0:P0} move speed underground while holding {b}'),
    'FishingPower': (1, '+{0} fishing power with {b}'), 'BaitSave': (.01, '{0:P0} chance not to use bait with {b}'),
    'RarityUp': (.005, '{0:P1} chance for a rarer catch with {b}'), 'DoubleCatch': (.005, '{0:P1} chance to catch double with {b}'),
    'CrateChance': (.005, '+{0:P1} crate chance with {b}'), 'LifeRegenRod': (.1, '+{0:0.#} HP/s life regen while holding {b}'),
}
SUB_ITEM = {'fury': ['HitDamagePct', 'Crit', 'ArmorPen', 'CritDamage', 'BossDamage'],
            'tempo': ['UseSpeed', 'Velocity', 'MoveSpeedHeld'],
            'guard': ['Knockback', 'HeldDefense', 'HeldDR', 'LifeRegenHeld']}
SUB_SUMMON = {'fury': ['HitDamagePct', 'ArmorPen', 'BossDamage', 'FlatDamage'],
              'tempo': ['MoveSpeedHeld', 'Knockback'],
              'guard': ['HeldDefense', 'HeldDR', 'LifeRegenHeld']}

# ---------------- Webs ----------------
# Each web: word, held, buckets, branch names, keystones [(branch, name, effect, perRank, text)], capstones per branch
# (name, effect, perRank or None for default x2), keep names for effects, tempo extras, stat subs, sub pools.
def key(n, e, v, t): return (n, e, v, t)

WEBS = [
 dict(t='Melee', w='melee', h='a melee weapon', branches=['Fury', 'Tempo', 'Guard'],
  buckets=['shortswords', 'broadswords', 'projectile swords', 'claws', 'spears', 'lances', 'yoyos', 'flails', 'boomerangs',
           'axes', 'hammers', 'special weapons'],
  centre=('Melee Training', 'HitDamagePct'),
  keys=[[key('Berserker', 'LowHpDamage', .02, '+{0:P0} melee damage below 30% life, up to 3x near death'),
         key('Blood Frenzy', 'KillFrenzy', .01, '+{0:P0} melee damage per kill in the last 5s, up to 5 stacks')],
        [key('Riposte', 'DodgeCrit', 4, '+{0}% melee crit chance for 4s after a dodge'),
         key('Flow State', 'FlowStack', .006, '+{0:P1} melee speed per hit in a row (up to 5), lost after 1.5s without a hit')],
        [key('Composure', 'HighHpDamage', .015, 'up to +{0:P1} melee damage above 75% life, x1.5 at full life'),
         key('Unbreakable', 'Unbreakable', 1, 'no knockback and +{0} defense while holding a melee weapon')]],
  caps=[('Executioner', 'CritDamage'), ('Extended Reach', 'ItemScale'), ('Bastion', 'BastionDR')],
  extra_tempo=['LifeRegen'], stats=['Strength', 'Finesse'], subs=dict(SUB_ITEM, tempo=['UseSpeed', 'Velocity', 'ItemScale', 'MoveSpeedHeld']),
  names={'FlatDamage': 'Whetstone', 'ArmorPen': 'Crushing Blows', 'Crit': 'Killer Instinct', 'UseSpeed': 'Rapid Strikes',
         'HeldDR': 'Parry Stance', 'HeldDefense': 'Iron Skin', 'LifeRegenHeld': 'Second Wind', 'Knockback': 'Staggering Swings',
         'MaxLifeHeld': 'Stout Heart', 'MoveSpeedHeld': 'Footwork', 'Velocity': 'Long Arm', 'BossDamage': 'Shatter',
         'CrowdDamage': 'Cleave', 'KillRushDamage': 'Bleeding Edge', 'FinisherDamage': 'Deep Cuts', 'LifeOnCrit': 'Honed Grip',
         'LifeOnKill': 'Whirlwind', 'HitStreakSpeed': 'Combat Rhythm', 'KillRushSpeed': 'Momentum', 'HeldDodge': 'Sidestep',
         'JumpHeld': 'Quick Feet', 'MoveSpeed': 'Battle Trance', 'LifeRegen': 'Catch Your Breath', 'Velocity': 'Long Arm',
         'LowHpDR': 'Last Stand', 'ThornsHeld': 'Guard Break', 'HurtDefense': 'Iron Will', 'Defense': 'Steady Guard',
         'MaxLife': 'Counterweight', 'ArmoredDamage': 'Bulwark Breaker'}),
 dict(t='Whips', w='whip', h='a whip', branches=['Fury', 'Tempo', 'Guard'], buckets=['tag whips', 'effect whips'],
  centre=('Whip Training', 'HitDamagePct'),
  keys=[[key('Flay Alive', 'ExecuteDamage', .03, '+{0:P0} whip damage to enemies below 50% life'),
         key('Bloodlash', 'WhipHeal', 1, 'whip hits heal {0} life (once a second)')],
        [key('Rally Cry', 'WhipRally', .03, 'whip hits give your minions +{0:P0} damage for 3s'),
         key('Whip Haste', 'WhipHaste', .02, '+{0:P0} move speed for 2s after a whip hit')],
        [key('Ringmaster', 'MinionsOutDR', .01, '+{0:P0} damage reduction while you have a minion out and hold a summon weapon or whip'),
         key('Whip Ward', 'WhipWard', .005, '+{0:P1} damage reduction for 3s after a whip hit')]],
  caps=[('Barbs', 'CritDamage'), ('Far Lash', 'WhipRange'), ('Iron Ring', 'MaxLife')],
  extra_tempo=['SummonDamage', 'LifeRegen'], stats=['Command', 'Spirit'],
  subs=dict(SUB_ITEM, tempo=['UseSpeed', 'WhipRange', 'MoveSpeedHeld']),
  names={'FlatDamage': 'Spiked Cord', 'HeldDR': 'Coiled Guard', 'UseSpeed': 'Crack', 'ArmorPen': 'Flesh Ripper',
         'HeldDefense': 'Tough Hide', 'SummonDamage': 'Handler', 'Crit': 'Cruel Tip', 'Knockback': 'Knockdown',
         'MoveSpeedHeld': 'Whirling Step'}),
 dict(t='Guns', w='gun', h='a gun', branches=['Fury', 'Tempo', 'Guard'],
  buckets=['precision guns', 'shotguns', 'automatics', 'launchers', 'specialty weapons'],
  centre=('Gun Training', 'HitDamagePct'),
  keys=[[key('Point Blank', 'CloseRangeDamage', .03, '+{0:P0} gun damage to enemies within 14 tiles'),
         key('Overheat', 'SustainedFire', .005, '+{0:P1} gun damage per second of nonstop firing, up to 4s')],
        [key('Hair Trigger', 'FireRateStack', .006, 'each shot in a row adds +{0:P1} fire rate, up to 5 stacks (max +7%)'),
         key('Recoil Step', 'ShootMoveSpeed', .015, '+{0:P1} move speed for 1s after you fire a gun')],
        [key('Suppressing Fire', 'Suppress', .027, 'enemies you shoot deal {0:P1} less damage to you for 2s (max 8%)'),
         key('Gunsmoke', 'KillDR', .01, '+{0:P0} damage reduction for 2s after a gun kill')]],
  caps=[('Hollow Points', 'CritDamage'), ('Muzzle Velocity', 'Velocity'), ('Flak Jacket', 'DamageReduction')],
  extra_tempo=['AmmoSave', 'LifeRegen'], stats=['Dexterity', 'Agility'], subs=dict(SUB_ITEM, tempo=['UseSpeed', 'Velocity', 'AmmoSave', 'MoveSpeedHeld']),
  names={'FlatDamage': 'Hot Loads', 'AmmoSave': 'Ammo Discipline', 'UseSpeed': 'Quickdraw', 'ArmorPen': 'AP Rounds',
         'HeldDefense': 'Ballistic Plate', 'LifeRegenHeld': 'Field Dressing', 'Crit': 'Marksman', 'Knockback': 'Stopping Power',
         'HeldDR': 'Bulletproof Vest', 'MoveSpeedHeld': 'Run and Gun'}),
 dict(t='Bows', w='bow', h='a bow', branches=['Fury', 'Tempo', 'Guard'],
  buckets=['shortbows', 'trick bows', 'volley bows', 'repeaters'], centre=('Archery Training', 'HitDamagePct'),
  keys=[[key('Long Shot', 'LongRangeDamage', .03, '+{0:P0} bow damage to enemies over 30 tiles away'),
         key('Windrunner', 'AirborneDamage', .015, '+{0:P1} bow damage while in the air')],
        [key("Hunter's Mark", 'FocusStack', .006, '+{0:P1} bow damage per hit in a row on the same enemy, up to 5 (max +4%)'),
         key('Steady Draw', 'StillCrit', 2, '+{0}% bow crit chance while standing still')],
        [key('Keep Your Distance', 'NoNearbyDR', .02, '+{0:P0} damage reduction while no enemy is within 10 tiles'),
         key('Camouflage', 'LowAggroHeld', 80, 'enemies notice you less while you hold a bow (-{0} aggro)')]],
  caps=[('Heartseeker', 'CritDamage'), ('Taut String', 'Velocity'), ("Hunter's Hide", 'DamageReduction')],
  extra_tempo=['AmmoSave', 'LifeRegen'], stats=['Dexterity', 'Agility'], subs=dict(SUB_ITEM, tempo=['UseSpeed', 'Velocity', 'AmmoSave', 'MoveSpeedHeld']),
  names={'FlatDamage': 'Broadheads', 'AmmoSave': 'Arrow Recovery', 'UseSpeed': 'Draw Speed', 'ArmorPen': 'Bodkin Arrows',
         'HeldDefense': 'Leather Bracer', 'LifeRegenHeld': 'Campfire Calm', 'Crit': 'Eagle Eye', 'Knockback': 'Bowstring Snap',
         'HeldDR': "Ranger's Cloak", 'MoveSpeedHeld': 'Skirmisher'}),
 dict(t='Throwing', w='throwing', h='a thrown weapon', branches=['Fury', 'Tempo', 'Guard'],
  buckets=['knives and stars', 'javelins and bones', 'explosives'], centre=('Throwing Training', 'HitDamagePct'),
  keys=[[key('Assassinate', 'OpenerDamage', .05, '+{0:P0} throwing damage to enemies above 90% life'),
         key('Skyfall', 'AirborneCrit', 2, '+{0}% throwing crit chance while in the air')],
        [key('Strike and Fade', 'MovingDamage', .02, '+{0:P0} throwing damage while moving fast'),
         key('Quickhands', 'MovingSpeed', .01, '+{0:P0} throwing speed while moving fast')],
        [key('Vengeful Toss', 'HurtDamage', .04, '+{0:P0} throwing damage for 3s after you are hit'),
         key('Shadowstep', 'KillDodge', .04, '{0:P0} chance to dodge a hit for 2s after a throwing kill')]],
  caps=[('Vital Spots', 'CritDamage'), ('Momentum', 'Velocity'), ('Smoke Screen', 'DamageReduction')],
  extra_tempo=['ConsumeSave', 'LifeRegen'], stats=['Throwing', 'Agility'], subs=dict(SUB_ITEM, tempo=['UseSpeed', 'Velocity', 'ConsumeSave', 'MoveSpeedHeld']),
  names={'FlatDamage': 'Weighted', 'ConsumeSave': 'Retrieval', 'UseSpeed': 'Flick of the Wrist', 'ArmorPen': 'Hardened Steel',
         'HeldDefense': 'Padded Jerkin', 'LifeRegenHeld': 'Catch Breath', 'Crit': 'Deadeye', 'Knockback': 'Heavy Hand',
         'HeldDR': 'Braced', 'MoveSpeedHeld': 'Light Feet'}),
 dict(t='Magic', w='magic', h='a magic weapon', branches=['Fury', 'Tempo', 'Guard'],
  buckets=['staves', 'spell tomes', 'magic guns', 'magic relics'], centre=('Spell Training', 'HitDamagePct'),
  keys=[[key('Full Reservoir', 'ManaFractionDamage', .03, 'up to +{0:P0} magic damage, scaling with how full your mana is'),
         key('Surge', 'CritChain', 2, '+{0}% magic crit chance for 3s after a magic crit')],
        [key('Chain Casting', 'CastStack', .006, 'each cast in a row cuts mana cost by {0:P1}, up to 5 stacks'),
         key('Ley Line', 'StillManaRegen', 3, '+{0} mana regeneration while standing still')],
        [key('Aegis of Mind', 'HighManaDR', .015, '+{0:P1} damage reduction while above 50% mana'),
         key('Spellthief', 'ManaOnKill', 5, 'restore {0} mana when magic kills an enemy')]],
  caps=[('Overload', 'CritDamage'), ('Wellspring', 'MaxMana'), ('Spellweave Robes', 'HeldDefense')],
  extra_tempo=['ManaCostHeld', 'ManaRegen'], stats=['Intelligence', 'Wisdom'],
  subs=dict(SUB_ITEM, tempo=['UseSpeed', 'Velocity', 'ManaCostHeld', 'MoveSpeedHeld']),
  names={'FlatDamage': 'Potency', 'ManaCostHeld': 'Efficiency', 'UseSpeed': 'Quick Incantation', 'ArmorPen': 'Piercing Hex',
         'ManaRegen': 'Tranquility', 'HeldDR': 'Mana Shield', 'Crit': 'Pinpoint', 'LifeRegenHeld': 'Meditation',
         'MoveSpeedHeld': 'Fleet Caster', 'Knockback': 'Arcane Push'}),
 dict(t='Minions', w='minion', h='a summon weapon', branches=['Fury', 'Tempo', 'Guard'], summon=True,
  buckets=['brawler minions', 'shooter minions', 'growing minions'], centre=('Minion Training', 'HitDamagePct'),
  keys=[[key('Swarm Tactics', 'PerMinionDamage', .006, '+{0:P1} minion damage per active minion (up to 10)'),
         key('Alpha Bond', 'UnusedSlotDamage', .02, '+{0:P0} minion damage per unused minion slot (up to 5)')],
        [key('Pack Leader', 'PerMinionMove', .005, '+{0:P1} move speed per active minion (up to 5) while holding a summon weapon or whip'),
         key('Martyr', 'HurtMinionDamage', .02, '+{0:P0} minion damage for 3s after you are hit')],
        [key('Protective Pack', 'PerMinionDR', .002, '+{0:P1} damage reduction per active minion (up to 5) while holding a summon weapon or whip'),
         key('Lifelink', 'PerMinionRegen', .1, '+{0:0.#} HP/s life regen per active minion (up to 5) while holding a summon weapon or whip')]],
  caps=[('Overseer', 'SummonDamage'), ('Legion', 'MinionSlots'), ('Kindred Life', 'MaxLife')],
  extra_tempo=[], stats=['Spirit', 'Command'], subs=SUB_SUMMON,
  names={'FlatDamage': 'Sharp Fangs', 'Defense': 'Guardian Familiar', 'MoveSpeed': 'Nimble Stride', 'ArmorPen': 'Rending Bites',
         'DamageReduction': 'Huddle', 'LifeRegen': 'Soothing Presence', 'MaxMana': 'Deep Reserves', 'SummonKnockback': 'Pounce',
         'LifeOnKill': 'Soul Feast'}),
 dict(t='Sentries', w='sentry', h='a summon weapon', branches=['Fury', 'Tempo', 'Guard'], summon=True,
  buckets=['turrets', 'traps and auras'], centre=('Sentry Training', 'HitDamagePct'),
  keys=[[key('Killzone', 'NearYouDamage', .03, '+{0:P0} sentry damage to enemies within 15 tiles of you'),
         key('Long Watch', 'FarSentryDamage', .02, '+{0:P0} sentry damage to enemies over 20 tiles from you')],
        [key('Overclock', 'PlaceRush', .04, '+{0:P0} sentry damage for 5s after you place a sentry'),
         key('Turret Haste', 'SentryMoveSpeed', .015, '+{0:P1} move speed while you have a sentry out and hold a summon weapon or whip')],
        [key('Decoy', 'DecoyDR', .03, 'enemies near your sentries deal {0:P0} less damage to you'),
         key('Fortify', 'NearSentryDR', .01, '+{0:P0} damage reduction within 15 tiles of your sentry while holding a summon weapon or whip')]],
  caps=[('Overcharge', 'SummonDamage'), ('Architect', 'SentrySlots'), ('Reinforced Frame', 'MaxLife')],
  extra_tempo=[], stats=['Command', 'Endurance'], subs=SUB_SUMMON,
  names={'FlatDamage': 'Bigger Payload', 'MoveSpeed': 'Mobile Engineer', 'ArmorPen': 'Armor Breaker', 'LifeRegen': 'Repair Kit',
         'MaxMana': 'Spare Battery', 'SummonKnockback': 'Impact Charges', 'LifeOnKill': 'Scrap Salvage', 'Defense': 'Armored Casing',
         'ArmoredDamage': 'Plate Splitter'}),
]
SUMMON_FURY = ['FlatDamage', 'ArmorPen', 'BossDamage', 'FinisherDamage', 'KillRushDamage', 'CrowdDamage', 'ArmoredDamage',
               'LifeOnKill', 'NightDamage', 'DayDamage', 'SummonDamage']
SUMMON_TEMPO = ['MoveSpeed', 'MoveSpeedHeld', 'JumpHeld', 'HeldDodge', 'KillRushSpeed', 'HitStreakSpeed', 'SummonKnockback',
                'MaxMana', 'ManaRegen', 'LifeRegen', 'AccelHeld', 'MinionSlots', 'SentrySlots']
SUMMON_GUARD = ['HeldDR', 'HeldDefense', 'LifeRegenHeld', 'MaxLifeHeld', 'LowHpDR', 'ThornsHeld', 'HurtDefense', 'Defense',
                'DamageReduction', 'Knockback', 'MaxLife']

GATHER = [
 dict(t='Mining', branches=['Delve', 'Haste', 'Grit'], buckets=['pickaxes', 'drills'],
  centre=('Miner\'s Grip', 'MiningSpeed', .02, '+{0:P0} mining speed'),
  nodes=[[('Rich Vein', 'DoubleOre', .02, '{0:P0} chance for mined ore to drop an extra ore'),
          ('Pick Fighter', 'HitDamagePct', .02, '+{0:P0} damage with pickaxes and drills'),
          ('Rock Study', 'MiningXPPct', .03, '+{0:P0} XP from mining')],
         [('Tunnel Runner', 'UndergroundMoveSpeed', .02, '+{0:P0} move speed underground'),
          ('Long Reach', 'TileReach', 1, '+{0} tile mining reach'),
          ('Night Owl', 'NightVisionUnder', 1, 'night vision underground; +{0} breath x10'.replace(' x10', ''))],
         [('Stone Skin', 'UndergroundDefense', 1, '+{0} defense underground'),
          ('Hardy Lungs', 'BreathMax', 10, '+{0} breath'),
          ('Danger Sense', 'DangerSense', 1, 'see traps underground; +{0} defense underground')]],
  caps=[('Glittering Stone', 'StoneGem', .004, '{0:P1} chance for mined stone to drop a random gem'),
        ('Deep Vision', 'SpelunkerSight', .02, 'ore and treasure glow underground; +{0:P0} mining speed'),
        ('Cave Dweller', 'UndergroundDR', .01, '+{0:P0} damage reduction underground')],
  subs={'fury': ['MiningSpeed', 'DoubleOre', 'HitDamagePct'], 'tempo': ['MiningSpeed', 'UndergroundMoveSpeed'],
        'guard': ['HeldDefense', 'HeldDR']},
  stats=['Endurance', 'Vitality'], h='a pickaxe or drill'),
 dict(t='Fishing', branches=['Luck', 'Patience', 'Calm'], buckets=['fishing rods'],
  centre=('Steady Line', 'FishingPower', 2, '+{0} fishing power'),
  nodes=[[('Lucky Lure', 'RarityUp', .02, '{0:P0} chance for a catch to roll one rarity higher'),
          ('Twin Hook', 'DoubleCatch', .02, '{0:P0} chance to catch double (not quest fish)'),
          ('Logbook', 'FishingXPPct', .05, '+{0:P0} XP from fishing and Angler quests')],
         [('Bait Saver', 'BaitSave', .05, '{0:P0} chance not to use bait'),
          ('High Test Line', 'FishingLineSafe', 1, 'your line never breaks; +{0} fishing power'),
          ('Lava Angler', 'LavaFishing', 1, 'fish in lava; +{0} fishing power')],
         [('Calm Waters', 'LifeRegenRod', .4, '+{0:0.#} HP/s life regen while holding a fishing rod'),
          ('Waders', 'RodDefense', 1, '+{0} defense while holding a fishing rod'),
          ('Shore Stroll', 'RodMoveSpeed', .02, '+{0:P0} move speed while holding a fishing rod')]],
  caps=[('Treasure Diver', 'CrateChance', .03, '+{0:P0} chance to fish up a crate'),
        ('Sonar Sense', 'SonarSight', 2, "see what's on the hook; +{0} fishing power"),
        ('Fish Finder', 'FishFinder', 2, 'shows weather, moon and fishing power; +{0} fishing power')],
  subs={'fury': ['RarityUp', 'DoubleCatch', 'CrateChance'], 'tempo': ['FishingPower', 'BaitSave'], 'guard': ['LifeRegenRod', 'FishingPower']},
  stats=['Wisdom', 'Vitality'], h='a fishing rod'),
]
STAT_NAMES = {'Throwing': 'Deftness'}
STAT_ENUM = ['Vitality', 'Strength', 'Finesse', 'Dexterity', 'Throwing', 'Intelligence', 'Wisdom', 'Spirit', 'Command',
             'Endurance', 'Agility', 'Devotion']

def cs(s): return '"' + s.replace('\\', '\\\\').replace('"', '\\"') + '"'
def num(v): return (repr(float(v)) + 'f').replace('.0f', 'f') if float(v) != int(v) else f'{int(v)}f'

out = []
all_new_effects = set()

def subs_for(layout, nmain, web, rnd, pools, value):
    nodes = []
    buckets = web['buckets']
    order = []
    while len(order) < len(layout) - nmain:
        b = list(range(len(buckets))); rnd.shuffle(b); order += b
    k = 0
    used = set()
    for i in range(nmain, len(layout)):
        n = layout[i]
        if n['kind'] == 'stat':
            st = web['stats'][n['stat']]
            nodes.append(f'new("+1 {STAT_NAMES.get(st, st)}", NodeEffect.StatPoint, 1f, "+{{0}} {STAT_NAMES.get(st, st)}", (int)StatType.{st})')
            continue
        theme = ['fury', 'tempo', 'guard'][n['branch']]
        if rnd.random() < 0.2:
            theme = rnd.choice([x for x in ['fury', 'tempo', 'guard'] if x != theme])
        b = order[k]; k += 1
        choices = [e for e in pools[theme] if (e, b) not in used] or pools[theme]
        e = rnd.choice(choices)
        used.add((e, b))
        v, txt = SUB[e]
        txt = txt.replace('{b}', buckets[b])
        nodes.append(f'new({cs(buckets[b][:1].upper() + buckets[b][1:])}, NodeEffect.{e}, {num(v)}, {cs(txt)}, {b})')
    return nodes

def main_block(web, layout, nmain):
    w, h = web['w'], web['h']
    summon = web.get('summon')
    names = dict(GEN_NAMES); names.update(web['names'])
    used = {web['centre'][1]}
    for br in web['keys']:
        for k in br: used.add(k[1])
    for c in web['caps']: used.add(c[1])
    pools = [SUMMON_FURY if summon else FURY, SUMMON_TEMPO if summon else TEMPO + web['extra_tempo'], SUMMON_GUARD if summon else GUARD]
    picks = []
    for b in range(3):
        avail = [e for e in pools[b] if e not in used]
        # web-specific tempo extras go first so they are always in
        if b == 1:
            core = [e for e in avail if e not in web['extra_tempo']]
            extra = [e for e in web['extra_tempo'] if e not in used]
            avail = core[:10 - len(extra)] + extra  # true tempo effects take the early slots, web extras the last ones
        sel = avail[:10]
        assert len(sel) == 10, (web['t'], b, avail)
        used.update(sel)
        picks.append(sel)
    def text(e):
        return T[e].replace('{w}', w).replace('{h}', h)
    nodes = [f'new({cs(web["centre"][0])}, NodeEffect.HitDamagePct, {num(V["HitDamagePct"])}, {cs(text("HitDamagePct"))})']
    effects = ['HitDamagePct']
    for b in range(3):
        regs = picks[b]
        seq = regs[:10]
        for slot in ['a0', 'a1', 'b0', 'b1', 'b2', 'c0', 'c1', 'c2', 'd0', 'd1']:
            e = seq.pop(0)
            nodes.append(f'new({cs(names[e])}, NodeEffect.{e}, {num(V[e])}, {cs(text(e))})'); effects.append(e)
        for k in web['keys'][b]:
            nodes.append(f'new({cs(k[0])}, NodeEffect.{k[1]}, {num(k[2])}, {cs(k[3])})'); effects.append(k[1]); all_new_effects.add(k[1])
        cn, ce = web['caps'][b]
        nodes.append(f'new({cs(cn)}, NodeEffect.{ce}, {num(V[ce] * 1.5)}, {cs(text(ce))})'); effects.append(ce)
    assert len(set(effects)) == len(effects), (web['t'], [e for e in effects if effects.count(e) > 1])
    nm = [n.split('"')[1] for n in nodes]
    assert len(set(nm)) == len(nm), (web['t'], [x for x in nm if nm.count(x) > 1])
    for e in effects: all_new_effects.add(e)
    return nodes

def gather_block(web):
    c = web['centre']
    nodes = [f'new({cs(c[0])}, NodeEffect.{c[1]}, {num(c[2])}, {cs(c[3])})']
    for b in range(3):
        for n in web['nodes'][b]:
            nodes.append(f'new({cs(n[0])}, NodeEffect.{n[1]}, {num(n[2])}, {cs(n[3])})')
        cp = web['caps'][b]
        nodes.append(f'new({cs(cp[0])}, NodeEffect.{cp[1]}, {num(cp[2])}, {cs(cp[3])})')
    return nodes

def name_sub(nodes):
    # Sub node names: the bucket and the kind of bonus, e.g. "Spears: speed".
    return nodes

trees = []
for i, web in enumerate(WEBS):
    rnd = random.Random(1900 + i)
    main = main_block(web, BIG, BIG_MAIN)
    sub = subs_for(BIG, BIG_MAIN, web, rnd, web['subs'], V)
    trees.append((web['t'], main + sub, web))
for i, web in enumerate(GATHER):
    rnd = random.Random(2900 + i)
    main = gather_block(web)
    sub = subs_for(SMALL, SMALL_MAIN, web, rnd, web['subs'], V)
    trees.append((web['t'], main + sub, web))

def fix_sub_names(lines, web):
    res = []
    for ln in lines:
        if ', NodeEffect.' in ln and ln.count('"') >= 4 and ln.startswith('new("') and not ln.startswith('new("+1'):
            pass
        res.append(ln)
    return res

def layout_cs(name, layout):
    lines = []
    for n in layout:
        kind = {'main': 0, 'key': 1, 'cap': 2, 'sub': 3, 'stat': 3}[n['kind']]
        parents = ', '.join(str(p) for p in n['parents'])
        lines.append(f'\t\t\tnew({n["pos"][0]:.4f}f, {n["pos"][1]:.4f}f, {n["row"]}, {kind}, {n["branch"]}, new int[] {{ {parents} }}, {"true" if n["all"] else "false"}),')
    return f'\t\tpublic static readonly WebNode[] {name} =\n\t\t{{\n' + '\n'.join(lines) + '\n\t\t};\n'

with open(OUT, 'w') as f:
    f.write('// Generated by terraria-leveling/tools/webgen.py. Edit the script, not this file.\n')
    f.write('using RPGLeveling.Common.Players;\n\nnamespace RPGLeveling.Common.Proficiency\n{\n')
    f.write('\t/// <summary>Where a node sits (X, Y from -1 to 1 around the centre), its tier (Row), what it is (Kind: 0 node,\n'
            '\t/// 1 keystone, 2 capstone, 3 sub node), its branch (0-2, -1 for the centre), the nodes that open it and whether it needs all of them.</summary>\n')
    f.write('\tpublic readonly record struct WebNode(float X, float Y, int Row, int Kind, int Branch, int[] Parents, bool RequireAll);\n\n')
    f.write('\tpublic static partial class ProficiencyData\n\t{\n')
    f.write(layout_cs('BigLayout', BIG))
    f.write(layout_cs('SmallLayout', SMALL))
    f.write('\t\tpublic static readonly string[][] BucketNames =\n\t\t{\n')
    for t, _, web in trees:
        f.write('\t\t\tnew[] { ' + ', '.join(cs(b) for b in web['buckets']) + ' },\n')
    f.write('\t\t};\n\n\t\tpublic static readonly string[][] BranchNames =\n\t\t{\n')
    for t, _, web in trees:
        f.write('\t\t\tnew[] { ' + ', '.join(cs(b) for b in web['branches']) + ' },\n')
    f.write('\t\t};\n\n\t\t// Listed in layout order: centre, each branch (nodes, keystones, capstone), then the sub nodes.\n')
    f.write('\t\tpublic static readonly Node[][] Trees =\n\t\t{\n')
    for t, nodes, web in trees:
        f.write(f'\t\t\t// {t}\n\t\t\tnew Node[]\n\t\t\t{{\n')
        for n in nodes:
            f.write('\t\t\t\t' + n + ',\n')
        f.write('\t\t\t},\n')
    f.write('\t\t};\n\t}\n}\n')
print('big', len(BIG), BIG_MAIN, 'small', len(SMALL), SMALL_MAIN)
print('effects', sorted(all_new_effects))
