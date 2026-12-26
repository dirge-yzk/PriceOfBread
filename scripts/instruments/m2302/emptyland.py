# (2302) c359el 国の無い土地の侵略（事前登録 m2302_20261226_prereg_el.txt の W1 と記録）：python -I -X utf8 emptyland.py <生> <種の起点> [cearn]
#   W1（狙いの量・止める線）＝国の無い標的・屈服の行で、侵略を決めた時の船の負担の見込みと、取った直後の月の歩で実際に付いた負担の比が全て 0.90〜1.10・実が nan の行は 5% 以下。
#   W2（狙いの量・止める線）＝国の無い標的の全ての行（屈服も拒まれた行も）で、計器の見込みの〈税＋専売−行政−船〉が正。表は 10 桁の丸め＝4 項の大きさの和の 1e-6 倍より内の負は 0 と読む。
#   記録＝国ごとの件数・種ごとの清の件数・見込みの 4 項・属国の上限の断りの数。cearn を付けると（種 1〜10 だけ・1 種 160 MB）5 年後と 20 年後の 1 年の実の値を 1 件ずつ並べる。
import csv,sys,collections as C,statistics as st
F=lambda v:float(v) if v not in('','nan','-',None) else float('nan')
def main():
    d,b=sys.argv[1],int(sys.argv[2]);seeds=range(b,b+10);rows=[];nat=C.Counter();war=C.Counter()
    for s in seeds:
        for r in csv.DictReader(open(f'{d}/invade_s{s}.tsv',encoding='utf-8-sig'),delimiter='\t'):
            if r['targetIsNation']!='0': nat[r['invader']]+=1;continue
            if r['submitted']!='1': war[r['invader']]+=1
            rows.append((s,r))
    done=[(s,r,F(r['landShipBurdenIndex']),F(r['landShipBurdenAddedIndex'])) for s,r in rows if r['submitted']=='1']
    nan=[x for x in done if x[3]!=x[3]];ok=[x for x in done if x[3]==x[3]]
    rat=sorted((a/p if p>0 else (1.0 if a==0 else float('inf'))) for _,_,p,a in ok)
    bad=[(s,r['year'],r['invader'],r['target'],p,a) for s,r,p,a in ok if not (0.9*p<=a<=1.1*p)]
    print(f'W1 屈服 {len(done)} 行・実が nan {len(nan)} 行・比の最小 {rat[0]:.4f}・中央 {st.median(rat):.4f}・最大 {rat[-1]:.4f}・外れ {len(bad)} 行' if rat else f'W1 屈服 {len(done)} 行・読める行が無い')
    for x in bad: print('  外れ',*x)
    print('W1 判定:','読めない（母集合 0）' if not done else '通った' if ok and not bad and len(nan)<=0.05*len(done) else '破れた')
    neg=[]
    for s,r in rows:
        t,m,a,h=(F(r[c]) for c in('landTaxPerMonth','landMonopolyPerMonth','landAdminPerMonth','landShipPerMonth'));net=t+m-a-h
        if not net>-1e-6*(abs(t)+abs(m)+abs(a)+abs(h)): neg.append((s,r['year'],r['invader'],r['target'],'%.4g %.4g %.4g %.4g'%(t,m,a,h)))
    print(f'W2 国の無い標的 {len(rows)} 行・見込みが正でない {len(neg)} 行')
    for x in neg[:40]: print('  外れ',*x)
    print('W2 判定:','読めない（母集合 0）' if not rows else '破れた' if neg else '通った')
    for lab,y1 in(('1850 年まで',1850),('全期間',9999)):
        k=C.Counter(r['invader'] for _,r in rows if int(r['year'])<=y1);print(lab,'国の無い土地への侵略',sum(k.values()),dict(k.most_common()))
    print('拒まれて戦争へ',dict(war),'｜国のある標的への侵略',sum(nat.values()),nat.most_common(8))
    print('清の種ごとの件数（1850 年まで）',[sum(1 for q,r in rows if q==s and r['invader']=='清' and int(r['year'])<=1850) for s in seeds])
    cap=C.Counter()
    for s in seeds:
        with open(f'{d}/warentry_s{s}.tsv',encoding='utf-8-sig') as f:
            h=f.readline().rstrip('\n').split('\t');i=h.index('r_maxDep')
            for l in f:
                c=l.split('\t',i+1)
                if c[i] not in('0','nan'): cap[c[2]]+=float(c[i])
    print('属国の上限の断り',sum(cap.values()),cap.most_common(6))
    real={}
    if 'cearn' in sys.argv[3:]:
        lands={(s,r['invader']) for s,r in rows};want=C.defaultdict(set)
        for s,r in rows: want[s].add(int(r['year'])+5);want[s].add(int(r['year'])+20)
        import json,pathlib
        W=json.loads((pathlib.Path(__file__).resolve().parents[3]/'PriceOfBread.SimCore/world.json').read_text(encoding='utf-8-sig'));T={t['name']:{c['name']:c['popK'] for c in t['colonies']} for t in W['abstractTargets']}
        names={n for t in T.values() for n in t}
        for s in seeds:
            with open(f'{d}/cearn_s{s}.tsv',encoding='utf-8-sig') as f:
                h=f.readline().rstrip('\n').split('\t');ix=[h.index(c) for c in('popK','outTaxPerQuarter','stateMarketTakePerQuarter','stateMarketSpendPerQuarter')]
                for l in f:
                    c=l.split('\t',max(ix)+1)
                    if c[3] in names and int(c[1]) in want[s]:
                        v=real.setdefault((s,int(c[1]),c[2],c[3]),[0]*5);v[4]+=1
                        for k,i in enumerate(ix): v[k]+=F(c[i]) if F(c[i])==F(c[i]) else 0
    print('種','年','国','標的','屈服','｜見込み（月）税','専売','行政','船','負担','｜実 5 年後 税','国の取り','国の買い','負担（住民に比例）','｜20 年後 税','国の取り','国の買い','負担',sep='\t')
    for s,r in rows:
        o=[s,r['year'],r['invader'],r['target'],r['submitted'],*('%.4g'%F(r[c]) for c in('landTaxPerMonth','landMonopolyPerMonth','landAdminPerMonth','landShipPerMonth','landShipBurdenIndex'))]
        if real or 'cearn' in sys.argv[3:]:
            t=T[r['target']];p0=sum(t.values())
            for dy in(5,20):
                v=[real.get((s,int(r['year'])+dy,r['invader'],n)) for n in t];v=[x for x in v if x]
                if v: o+=['%.4g'%sum(x[k]/x[4]/3 for x in v) for k in(1,2,3)]+['%.4g'%(F(r['landShipBurdenIndex'])*sum(x[0]/x[4] for x in v)/p0)]
                else: o+=['-']*4
        print(*o,sep='\t')
if __name__=='__main__': main()
