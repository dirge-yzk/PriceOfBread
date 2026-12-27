# (2330) 1 つの国の軍の枠・席・兵（conscripttgt_s・20 年ごとの平均・記録だけ・腕の後に選んだ読み）：python -I -X utf8 army_nation.py <国の名> <生>:<種の起点>:<種の数> …
import sys,collections
F=lambda x: float(x) if x not in('','nan','NaN') else 0.
C=('lawCode','natManpowerK','envelopePerMonth','perSoldierCostPerMonth','econLimitK','seatsK','soldierK','atWarFlag')
print('生','年代',*C,sep='\t')
for g in sys.argv[2:]:
    d,b,n=g.rsplit(':',2);A=collections.defaultdict(collections.Counter)
    for s in range(int(b),int(b)+int(n)):
        with open(f'{d}/conscripttgt_s{s}.tsv',encoding='utf-8-sig') as f:
            h=f.readline().rstrip('\r\n').split('\t');I=[h.index(c) for c in C];iy=h.index('year');inn=h.index('nation')
            for l in f:
                v=l.rstrip('\r\n').split('\t')
                if v[inn]==sys.argv[1]:
                    a=A[int(v[iy])//20*20];a['n']+=1
                    for c,i in zip(C,I): a[c]+=F(v[i])
    for y in sorted(A): print('/'.join(d.split('/')[-2:]),y,*(f'{A[y][c]/A[y]["n"]:.4g}' for c in C),sep='\t')
