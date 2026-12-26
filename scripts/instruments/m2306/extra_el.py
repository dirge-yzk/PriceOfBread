# (2306) el の記録（反証の中への答え・腕の前に決めた読み）：国の無い土地への侵略を国ごとに、上限の外で取った件数・候補（r_ok）の数・国のある標的への侵略と並べる。python -I -X utf8 extra_el.py <生>:<種の起点> …
# 上限の外＝その国の同じ四半期の warentry_s で r_maxDep（属国の上限の断り）が正の行（従属が 8 以上の印）。r_ok は門 CanInvade を通った標的の数（国のある標的も含む・四半期ごとの和）。
import sys,csv,collections as C
from concurrent.futures import ProcessPoolExecutor
def one(a):
    d,s=a; cap={}; ok=C.Counter()
    with open(f'{d}/warentry_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\n').split('\t'); iq,iy,inn,io,im=[h.index(c) for c in('quarter','year','nation','r_ok','r_maxDep')]
        for l in f:
            c=l.split('\t',im+1); m=float(c[im] or 0); o=float(c[io] or 0)
            cap[c[inn],int(c[iq])]=m==m and m>0
            if int(c[iy])<=1850 and o==o: ok[c[inn]]+=o
    R=[]
    for r in csv.DictReader(open(f'{d}/invade_s{s}.tsv',encoding='utf-8-sig'),delimiter='\t'):
        R.append((s,int(r['year']),r['invader'],r['targetIsNation']!='0',r['submitted']=='1',cap.get((r['invader'],int(r['q'])),False)))
    return R,ok
if __name__=='__main__':
    with ProcessPoolExecutor(5) as ex:
        for g in sys.argv[1:]:
            d,b=g.rsplit(':',1); b=int(b); X=list(ex.map(one,[(d,s) for s in range(b,b+10)])); print('##',g)
            R=[r for x,_ in X for r in x]; ok=C.Counter()
            for _,o in X: ok.update(o)
            print('国','国の無い土地（1850 年まで）','うち上限の外','屈服','種ごと','全期間','うち上限の外','国のある標的（1850 年まで）','全期間','r_ok の和（1850 年まで）',sep='\t')
            E=C.Counter(r[2] for r in R if not r[3]); names=[n for n,_ in E.most_common()]+[n for n,_ in ok.most_common(12) if n not in E]
            for n in ['計']+names:
                q=[r for r in R if n in('計',r[2])]; e=[r for r in q if not r[3]]; e5=[r for r in e if r[1]<=1850]; t=[r for r in q if r[3]]
                print(n,len(e5),sum(r[5] for r in e5),sum(r[4] for r in e5),' '.join(str(sum(r[0]==s for r in e5)) for s in range(b,b+10)),len(e),sum(r[5] for r in e),sum(r[1]<=1850 for r in t),len(t),f'{sum(ok.values()) if n=="計" else ok[n]:.0f}',sep='\t')
            z=[n for n in ok if ok[n]>0 and not any(r[2]==n and not r[3] and r[1]<=1850 for r in R)]; print('r_ok が在るのに国の無い土地 0 件の国（1850 年まで）',len(z),sorted(z,key=lambda n:-ok[n])[:15])
