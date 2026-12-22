"""(2212) m2207/world.py の写し＝種の起点を引数 3 で受ける（既定 1）。世界の数（種ごとの和・10 種の平均の差と両側 5% の幅）。記録だけ＝腕の後に選んだ量なので門にも効きの証拠にも使わない。"""
import sys,math
SB=int(sys.argv[3]) if len(sys.argv)>3 else 1
from collections import defaultdict
def load(d):
    R=defaultdict(dict)
    for s in range(SB,SB+10):
        with open(f'{d}/nation_s{s}.tsv',encoding='utf-8-sig') as f:
            h=f.readline().rstrip('\r\n').split('\t');I={k:n for n,k in enumerate(h)}
            A=defaultdict(float);lasty=defaultdict(int);pol={}
            for l in f:
                v=l.rstrip('\r\n').split('\t');y=int(v[I['year']]);q=int(v[I['quarter']])
                if y in(1850,1900,1949) and q%4==0:
                    A[f'人口 {y}（百万）']+=float(v[I['populationK']])/1000; g=float(v[I['realGdpPerYear']] or 0)
                    A[f'実質GDP {y}']+=g
                    A[f'国債÷名目GDP の分子 {y}']+=float(v[I['govDebtStock']]or 0);A[f'名目GDP {y}']+=float(v[I['nominalGdpPerYear']]or 0)
                    A[f'政体コード {v[I["polityCode"]]} の国の数 {y}']+=1
            for k,x in A.items(): R[k][s]=x
    return R
a,b=load(sys.argv[2]),load(sys.argv[1])
def st(d): v=[d.get(s,0.0) for s in range(SB,SB+10)];m=sum(v)/10;return m,sum((x-m)**2 for x in v)/9
print('量\t基線\t腕\t差%\t幅%')
for k in sorted(set(a)|set(b)):
    ma,va=st(a[k]);mb,vb=st(b[k]);w=2.101*math.sqrt((va+vb)/10)
    if mb: print(f"{'*' if abs(ma-mb)>w else ' '}{k}\t{mb:.5g}\t{ma:.5g}\t{(ma/mb-1)*100:+.1f}\t{w/mb*100:.1f}")
