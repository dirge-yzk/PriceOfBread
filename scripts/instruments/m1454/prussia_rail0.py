# (1454) 合流の記録（★(1446) の〈0 の種の数を並べる〉）：普の 1913 年の線路（trrail_s の railTrackEnd の州の和）が 0 の種の数。
#   使い方: python prussia_rail0.py <生>@<種の起点> ...
import sys,collections
for d,sb in [(a.rsplit('@',1)[0],int(a.rsplit('@',1)[1])) for a in sys.argv[1:]]:
    z=0;n=0
    for s in range(sb,sb+10):
        try: f=open(f'{d}/trrail_s{s}.tsv',encoding='utf-8')
        except FileNotFoundError: continue
        h=f.readline().rstrip('\n').split('\t'); ix={k:i for i,k in enumerate(h)}; t=0.0; seen=False
        for l in f:
            a=l.rstrip('\n').split('\t')
            if a[ix['year']]=='1913' and a[ix['nation']]=='プロイセン': t+=float(a[ix['railTrackEnd']]); seen=True
        n+=1; z+= (t<=0)
    print(d, '普の 1913 年の線路 0 の種', f'{z}/{n}')
