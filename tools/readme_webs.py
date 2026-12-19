import re, sys
src = open('/tmp/ModSources/RPGLeveling/Common/Proficiency/ProficiencyWebs.cs').read()
def layout(name):
    blk = src.split(f'WebNode[] {name} =')[1].split('};')[0]
    out = []
    for m in re.finditer(r'new\(([-\d.]+)f, ([-\d.]+)f, (\d+), (\d+), (-?\d+), new int\[\] \{([^}]*)\}, (true|false)\)', blk):
        out.append(dict(x=float(m[1]), y=float(m[2]), row=int(m[3]), kind=int(m[4]), br=int(m[5]), par=[int(x) for x in m[6].split(',') if x.strip()], all=m[7]=='true'))
    return out
BIG, SMALL = layout('BigLayout'), layout('SmallLayout')
def strarr(name):
    blk = src.split(f'string[][] {name} =')[1].split('};')[0]
    return [re.findall(r'"([^"]*)"', l) for l in re.findall(r'new\[\] \{([^}]*)\}', blk)]
BUCKETS, BRANCHES = strarr('BucketNames'), strarr('BranchNames')
treesblk = src.split('Node[][] Trees =')[1]
webs = re.split(r'\n\t\t\t// ', treesblk)[1:]
STAT = ['Vitality','Strength','Finesse','Dexterity','Deftness','Intelligence','Wisdom','Spirit','Command','Endurance','Agility','Devotion']
def fmt(t, v):
    def rep(m):
        f = m[1]
        if f == 'P0': return f"{v*100:.0f}%"
        if f == 'P1': return f"{v*100:.1f}%".replace('.0%','%')
        if f == '0.#': return f"{v:.1f}".rstrip('0').rstrip('.')
        if f == '0.##': return f"{v:.2f}".rstrip('0').rstrip('.')
        return f"{v:g}"
    return re.sub(r'\{0(?::([^}]*))?\}', rep, t)
out = []
for wi, w in enumerate(webs):
    title = w.split('\n')[0].strip()
    nodes = []
    for m in re.finditer(r'new\("((?:[^"\\]|\\.)*)", NodeEffect\.(\w+), ([-\d.]+)f, "((?:[^"\\]|\\.)*)"(?:, (?:\(int\)StatType\.)?(\w+))?\)', w):
        nodes.append(dict(name=m[1], eff=m[2], v=float(m[3]), text=m[4], b=m[5]))
    lay = BIG if len(nodes) == len(BIG) else SMALL
    assert len(nodes) == len(lay), (title, len(nodes))
    br = BRANCHES[wi]; bk = BUCKETS[wi]
    def src_names(i):
        names = []
        for p in lay[i]['par']:
            q = lay[p]
            names += [nodes[x]['name'] for x in q['par']] if q['kind'] == 3 else [nodes[p]['name']]
        return names
    out.append(f"### {title}\n")
    out.append(f"Branches: **{br[0]}**, **{br[1]}**, **{br[2]}**. Weapon groups: {', '.join(bk)}.\n")
    out.append("| Branch | Tier | Node | Effect per rank | Opens from |\n|---|---|---|---|---|")
    order = sorted([i for i,n in enumerate(lay) if n['kind'] != 3], key=lambda i: (lay[i]['br'], lay[i]['row'], lay[i]['kind'], i))
    for i in order:
        n, L = nodes[i], lay[i]
        kind = {1: '★ keystone ', 2: '◆ capstone ', 0: ''}[L['kind']]
        bname = 'Centre' if L['br'] < 0 else br[L['br']]
        need = src_names(i)
        needs = '' if not need else ((' and ' if L['all'] else ' or ').join(dict.fromkeys(need)))
        if L['all'] and len(set(need)) > 1: needs = 'all of: ' + needs
        eff = fmt(n['text'], n['v'])
        out.append(f"| {bname} | {L['row']+1} | {kind}**{n['name']}** | {eff} | {needs} |")
    # sub nodes by bucket
    subs = [i for i,n in enumerate(lay) if n['kind'] == 3]
    stat = [nodes[i] for i in subs if nodes[i]['eff'] == 'StatPoint']
    by = {}
    for i in subs:
        n = nodes[i]
        if n['eff'] == 'StatPoint': continue
        d = by.setdefault(int(n['b']), {})
        d.setdefault(n['text'], [0.0, 0])
        d[n['text']][0] += n['v']; d[n['text']][1] += 1
    out.append(f"\n**Sub nodes** ({len(subs)}, 1 point and 1 rank each, no icon): {', '.join('**'+s['name']+'**' for s in stat)}, plus small weapon bonuses that only work with their group. Totals if you took every sub node of that group:\n")
    for b in sorted(by):
        cnt = sum(c for _, c in by[b].values())
        out.append(f"* **{bk[b].capitalize()}** ({cnt}): " + '; '.join(fmt(t, v) + (f' ({c} nodes)' if c > 1 else '') for t, (v, c) in by[b].items()))
    out.append('')
open('/tmp/readmegen/webs.md','w').write('\n'.join(out))
print(len(out))
