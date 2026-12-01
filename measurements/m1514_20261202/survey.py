import sys,re,collections,subprocess
t=open('docs/機能の台帳.md','rb').read().decode('utf-8')
n=0;c=collections.Counter();ex=collections.defaultdict(list);shas=set()
for l in t.split('\n'):
    if not re.match(r'^\| S\d\d-',l): continue
    cells=[x.strip() for x in l.strip().strip('|').split('|')]
    if len(cells) not in (11,12): continue
    for a in cells[4].split(';'):
        a=a.strip()
        if not a or a=='—': continue
        if re.match(r'^([^:]+):(\d+):(.+)$',a):
            if a.startswith('—'): c['印の形で錨の形にも合う']+=1; ex['x'].append(cells[0]+' '+a)
            continue
        n+=1
        st=a.startswith('—（'); k1='は消した＝' in a; k2='は消えた＝' in a; end=a.endswith('）')
        m=re.search(r'・([0-9a-f]{7,40})）$',a)
        key=(st,k1,k2,end,bool(m))
        c[key]+=1
        if len(ex[key])<4: ex[key].append(cells[0]+' '+a)
        if m: shas.add(m.group(1))
        tail=a.split('＝')[-1]
        c['tail:'+re.sub(r'[0-9a-f]{7,40}','SHA',re.sub(r'\d','9',tail))]+=0
print(n); 
for k,v in c.items(): print(k,v)
for k,v in ex.items():
    for e in v: print(' ',k,e)
bad=[s for s in sorted(shas) if subprocess.run(['git','cat-file','-e',s+'^{commit}'],capture_output=True).returncode]
print('sha',len(shas),'bad',bad)
