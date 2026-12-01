# 使い捨て：§3 の S23 の重複 38 行を畳む（先に §2e の行へ写す）
import re,sys
p='docs/機能の台帳.md'
L=open(p,'rb').read().decode('utf-8').split('\n')
def cells(l): return [x.strip() for x in l.strip().strip('|').split('|')]
i3=next(i for i,l in enumerate(L) if l.startswith('### S23 '))
i3e=next(i for i in range(i3+1,len(L)) if L[i].startswith('### '))
first={}
for i,l in enumerate(L[:i3]):
    if re.match(r'^\| S23-',l): first[cells(l)[0]]=i
log=[]; drop=[]
for i in range(i3,i3e):
    l=L[i]
    if not re.match(r'^\| S23-',l): continue
    c=cells(l); rid=c[0]
    if rid not in first: log.append(f'残す\t{rid}\t§3 だけにある行（ID が重ならない）'); continue
    j=first[rid]; raw=L[j].split('|'); fc=cells(L[j])
    assert len(raw)==14 and len(c)==12 and len(fc)==12
    a2=[a.strip() for a in c[4].split(';') if a.strip() and a.strip()!='—']
    a1=[a.strip() for a in fc[4].split(';')]
    assert all(a in a1 for a in a2),(rid,a2)
    copied=[]
    segs=[s for s in c[9].split('；') if s.startswith('消えた係数 ')]
    for s in segs:
        names=[n for n in re.split('・',re.sub(r'（.*$','',s[len('消えた係数 '):]))]
        if any(n not in L[j] for n in names):
            raw[10]=raw[10].rstrip()+f'〔(1522) §3 の行から写した：{s}〕 '
            copied.append('根拠←'+s)
    if c[11] not in ('—','') and c[11]!=fc[11]:
        note=c[11].lstrip('—')
        key=re.search(r'\(\d+\)',note)
        if not (key and key.group(0) in fc[11]):
            raw[12]=raw[12].rstrip()+f'〔(1522) §3 の行から写した：{note}〕 '
            copied.append('12 列目←'+note)
        else: copied.append('12 列目は写さない（§2e の行に同じ番号 '+key.group(0)+' がある）')
    L[j]='|'.join(raw)
    drop.append(i)
    log.append(f'消した\t{rid}\t§3 の {i+1} 行目・残した行は {j+1} 行目\t'+('；'.join(copied) if copied else '写した物 0'))
for i in sorted(drop,reverse=True): del L[i]
open(p,'wb').write('\n'.join(L).encode('utf-8'))
open(sys.argv[1],'wb').write(('\n'.join(['# (1522) c169zg 門 8：§3 の S23 の重複の畳み（行の番号は畳む前の 96f392c3d の台帳）',f'# 消した {len(drop)} 行・残した {sum(1 for x in log if x.startswith("残す"))} 行']+log)+'\n').encode('utf-8'))
print(len(drop))
