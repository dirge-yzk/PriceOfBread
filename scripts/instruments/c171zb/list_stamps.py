import sys,re
t=open(sys.argv[1],'rb').read().decode('utf-8')
for i,l in enumerate(t.split('\n'),1):
    if not re.match(r'^\| S\d\d-', l): continue
    cells=[c.strip() for c in l.strip().strip('|').split('|')]
    if len(cells) not in (11,12): continue
    for a in cells[4].split(';'):
        a=a.strip()
        if not (a.startswith('—（') and ('は消した＝' in a or 'は消えた＝' in a)): continue
        m=re.match(r'^—（(.+?) ?は消した＝.*・([0-9a-f]{7,40})）$', a)
        names=[x.strip() for x in m.group(1).split('・')] if m else []
        ok= m and all(re.match(r'^[A-Za-z_][A-Za-z0-9_]*$', x) for x in names)
        if not ok: print(i,cells[0],a[:230],sep='\t')
