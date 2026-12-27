# (2330) 植民地格の州の兵（marryin_s・class 5・千人）を持ち主の国ごとに：1910〜49 年の平均と州の数（記録だけ・腕の後に選んだ読み）：python -I -X utf8 col_soldiers.py <生>:<種の起点>:<種の数> …
import sys,collections
from concurrent.futures import ProcessPoolExecutor
def one(a):
    d,s=a;A=collections.Counter();R=collections.defaultdict(set)
    with open(f'{d}/marryin_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\r\n').split('\t');I=[h.index(c) for c in('year','nation','province','tier','class','popSumK','months')]
        for l in f:
            v=l.split('\t',12)
            if v[4]!='5' or not 1910<=int(v[0])<1950: continue
            k=float(v[I[5]])/12
            if v[3]=='Colonial':
                A[v[1]]+=k/40;A['全部']+=k/40
                if k>0: R[v[1]].add(v[2])
            else: A['本国格']+=k/40
    return A,{n:len(x) for n,x in R.items()}
if __name__=='__main__':
    with ProcessPoolExecutor(4) as ex:
        for g in sys.argv[1:]:
            d,b,n=g.rsplit(':',2);b=int(b);n=int(n);r=list(ex.map(one,[(d,s) for s in range(b,b+n)]));A=collections.Counter()
            for x,_ in r: A.update(x)
            print('##',g);print(' '.join(f'{k}={v/n:.1f}〔州 {sum(y.get(k,0) for _,y in r)/n:.0f}〕' for k,v in A.most_common(14)))
