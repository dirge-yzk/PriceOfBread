# (2178) 合流の記録：coupgate_s の route ごとの 10 種の和（lg v2 の求め・上からの改革＝route 4）。使い方: route4.py <生> <種の起点>
import sys,csv,collections
d,s0=sys.argv[1],int(sys.argv[2])
c=collections.Counter()
for k in range(s0,s0+10):
    with open(f'{d}/coupgate_s{k}.tsv',encoding='utf-8') as f:
        r=csv.DictReader(f,delimiter='\t')
        for row in r: c[row['route']]+=1
print(d, dict(sorted(c.items())))
