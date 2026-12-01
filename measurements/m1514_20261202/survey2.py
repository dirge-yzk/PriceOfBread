import re,subprocess
t=open('docs/機能の台帳.md','rb').read().decode('utf-8')
shas=set()
for l in t.split('\n'):
    if not re.match(r'^\| S\d\d-',l): continue
    cells=[x.strip() for x in l.strip().strip('|').split('|')]
    if len(cells) not in (11,12): continue
    for a in cells[4].split(';'):
        a=a.strip()
        if not a.startswith('—（'): continue
        m=re.search(r'・([0-9a-f]{7,40})）$',a)
        if m: shas.add(m.group(1))
        else: print(cells[0],a, '| hex:',re.findall(r'[0-9a-f]{7,40}',a))
na=[s for s in sorted(shas) if subprocess.run(['git','merge-base','--is-ancestor',s,'d71f08e97']).returncode]
print('ancestor でない',na, 'len', sorted(set(len(s) for s in shas)))
