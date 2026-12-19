import re, html, sys
sys.path.insert(0,'/tmp/readmegen')
src = open('/tmp/ModSources/RPGLeveling/Common/Proficiency/ProficiencyWebs.cs').read()
exec(open("/tmp/readmegen/gen.py").read().split("for wi, w in enumerate(webs):")[0])  # layout(), BIG, SMALL, BUCKETS, BRANCHES, webs, fmt
OUT='/home/user/rpg-leveling/deck/slides/'
E=html.escape
def parse(w):
    return [dict(name=m[1], eff=m[2], v=float(m[3]), text=m[4], b=m[5]) for m in re.finditer(r'new\("((?:[^"\\]|\\.)*)", NodeEffect\.(\w+), ([-\d.]+)f, "((?:[^"\\]|\\.)*)"(?:, (?:\(int\)StatType\.)?(\w+))?\)', w)]
WEBS=[]
for wi,w in enumerate(webs):
    WEBS.append((w.split('\n')[0].strip(), parse(w), wi))
SLUG={'Melee':'melee','Whips':'whips','Guns':'guns','Bows':'bows','Throwing':'throwing','Magic':'magic','Minions':'minions','Sentries':'sentries','Mining':'mining','Fishing':'fishing'}
def at5(n, kind):
    r = 1 if kind==3 else 5
    return fmt(n['text'], n['v']*r)
def web_slide(idx, title, nodes, wi):
    lay = BIG if len(nodes)==len(BIG) else SMALL
    big = lay is BIG
    br = BRANCHES[wi]; bk = BUCKETS[wi]
    cap = 90 if big else 50
    centre = nodes[0]
    cols=[]
    for b in range(3):
        ids=[i for i,L in enumerate(lay) if L['br']==b and L['kind']!=3]
        ids.sort(key=lambda i:(lay[i]['kind'],lay[i]['row'],i))
        items=[]
        for i in ids:
            k=lay[i]['kind']; n=nodes[i]
            cls={0:'',1:' key',2:' cap'}[k]
            mark={0:'',1:'★ ',2:'◆ '}[k]
            items.append(f'<div class="wn{cls}"><p><b>{mark}{E(n["name"])}</b> {E(at5(n,k))}</p></div>')
        cols.append(f'<div class="wcol"><p class="area">{E(br[b])}</p>{"".join(items)}</div>')
    subs=[nodes[i] for i,L in enumerate(lay) if L['kind']==3]
    stats=[s['name'] for s in subs if s['eff']=='StatPoint']
    nsub=len(subs)-len(stats)
    groups=', '.join(bk)
    tiers = '6 tiers (levels 1, 15, 30, 45, 60, 75)' if big else '4 tiers (levels 1, 15, 30, 45)'
    extra=''
    if not big:
        by={}
        for i,L in enumerate(lay):
            if L['kind']!=3 or nodes[i]['eff']=='StatPoint': continue
            d=by.setdefault(int(nodes[i]['b']),{}); d.setdefault(nodes[i]['text'],[0.0,0]); d[nodes[i]['text']][0]+=nodes[i]['v']; d[nodes[i]['text']][1]+=1
        cards=''.join(f'<div class="wn"><p><b>{E(bk[b].capitalize())}</b> ' + E('; '.join(fmt(t,v) for t,(v,c) in by[b].items())) + '</p></div>' for b in sorted(by))
        extra=f'<p class="area" style="margin-top:12px;">Sub node bonuses, all taken</p><div class="wcols" style="grid-template-columns:repeat({len(by)},1fr);">{cards}</div>'
    return f'''<section id="web-{SLUG[title]}" class="light web web2{'' if big else ' small'}">
<div class="top"><div class="head">
<p class="eyebrow">Skill web {idx} of 10 · {cap} points max · one capstone</p>
<h2>{E(title)}</h2>
</div><div class="wn start2"><p><b>{E(centre["name"])}</b> (centre) {E(at5(centre,0))}</p></div></div>
<div class="wcols">{"".join(cols)}</div>
{extra}
<p class="subs"><b>Sub nodes:</b> {E(stats[0])}, {E(stats[1])}, and {nsub} one-point weapon bonuses for {E(groups)}. {tiers}. Main nodes shown at 5 ranks; {'★ keystone, ' if big else ''}◆ capstone (1.5x a node).</p>
</section>
'''
for i,(t,nodes,wi) in enumerate(WEBS):
    open(OUT+f'web-{SLUG[t]}.html','w').write(web_slide(i+1,t,nodes,wi))
# keystones overview
rows=[]
for t,nodes,wi in WEBS:
    lay = BIG if len(nodes)==len(BIG) else SMALL
    cells=[]
    for b in range(3):
        ks=[nodes[i]['name'] for i,L in enumerate(lay) if L['br']==b and L['kind']==1]
        cp=[nodes[i]['name'] for i,L in enumerate(lay) if L['br']==b and L['kind']==2]
        txt=(' · '.join(E(k) for k in ks)+'<br>' if ks else '')+f'<span class="cp">◆ {E(cp[0])}</span>'
        cells.append(f'<td>{txt}</td>')
    br=BRANCHES[wi]
    rows.append(f'<tr><td class="wn1">{E(t)}</td>{"".join(cells)}</tr>')
open(OUT+'keystones.html','w').write(f'''<section class="light" id="keystones">
<div class="head">
<p class="eyebrow">Weapon proficiency · keystones and capstones</p>
<h2>48 keystones and 30 capstones, each built for its weapon</h2>
</div>
<table class="ks">
<tr><th style="width:14%">Web</th><th>Fury (Mining: Delve · Fishing: Luck)</th><th>Tempo (Haste · Patience)</th><th>Guard (Grit · Calm)</th></tr>
{"".join(rows)}
</table>
<p class="note" style="font-size:22px;">Keystones (★, two per branch) need every link into them. A capstone (◆) opens from either keystone of its branch, and only one capstone per web.</p>
</section>
''')
# proficiency overview with radial diagram
S=720; R=S/2-30; c=S/2
P=lambda L:(c+float(L['x'])*R, c+float(L['y'])*R)
lines=[]; dots=[]
for i,L in enumerate(BIG):
    for p in L['par']:
        x1,y1=P(BIG[p]); x2,y2=P(L)
        lines.append(f'<line x1="{x1:.1f}" y1="{y1:.1f}" x2="{x2:.1f}" y2="{y2:.1f}" stroke="#8A5E0C" stroke-width="2.5"/>')
web0=WEBS[0][1]
for i,L in enumerate(BIG):
    x,y=P(L); k=L['kind']
    if k==3:
        stat = web0[i]['eff']=='StatPoint'
        dots.append(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{7 if stat else 5}" fill="{"#3E9E5A" if stat else "#C9B27A"}" stroke="#1B2238" stroke-width="1.5"/>')
    else:
        r={0:15,1:19,2:24}[k] if L['row']>0 else 22
        fill={0:'#FBF8F1',1:'#3A4A7A',2:'#E8B54A'}[k]
        stroke='#E8B54A' if k==1 else '#8A5E0C'
        dots.append(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{r}" fill="{fill}" stroke="{stroke}" stroke-width="3"/>')
svg=f'<svg width="{S}" height="{S}" viewBox="0 0 {S} {S}" aria-label="A round skill web: a centre node, three branches growing outwards to two keystones and a capstone each, with small sub node dots on every link" style="position:absolute;left:0;top:0;">{"".join(lines)}{"".join(dots)}</svg>'
# branch labels near the capstones
labs=[]
for b,name in enumerate(['Fury','Tempo','Guard']):
    capi=[i for i,L in enumerate(BIG) if L['br']==b and L['kind']==2][0]
    x,y=P(BIG[capi])
    dx = -150 if b==0 else (20 if b==1 else -40)
    dy = -48 if b<2 else 26
    left = x+dx; top = y+dy
    if b<2: left, top = x-48, y-78
    labs.append(f'<p class="wlab" style="left:{left:.0f}px;top:{top:.0f}px;">{name}</p>')
open(OUT+'proficiency.html','w').write(f'''<section id="proficiency">
<div class="head">
<p class="eyebrow">Weapon proficiency · how the webs work</p>
<h2>A round web for every weapon type</h2>
</div>
<div class="row" style="gap:56px;align-items:flex-start;">
<div style="position:relative;width:{S}px;height:{S}px;flex:none;margin-top:-20px;">
{svg}
{"".join(labs)}
</div>
<div class="grow" style="display:flex;flex-direction:column;gap:18px;">
<p>Hits with a weapon type earn that web points, by weapon speed rather than damage. A centre node opens <b>three branches</b>: <b>Fury</b> (damage), <b>Tempo</b> (speed and movement), <b>Guard</b> (defense and sustain). Each grows out to <b>two keystones</b> (blue) and <b>one capstone</b> (gold).</p>
<p><b>Sub nodes</b> (small dots) sit on every link: 1 point, 1 rank, a tiny bonus for one weapon group, like +0.5% attack speed with spears. Two per web (green) give <b>+1 to a stat</b>.</p>
<p>Main nodes have 5 ranks and open from 3 ranks in a linked node. Keystones need all their links. <b>Tiers</b> open at levels 15, 30, 45, 60 and 75.</p>
<p><b>90 points per web</b> (Mining and Fishing: 50). A capstone takes about 65, so you never fill a web, and <b>only one capstone</b> per web.</p>
<p>Old characters get their proficiency points back once, free, for the new webs.</p>
</div>
</div>
</section>
''')
print('ok')
