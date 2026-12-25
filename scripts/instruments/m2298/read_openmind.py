# (2298) c358opm 開幕の政治意識：門と記録の読み（crownpc_s と nation_s）。python -I -X utf8 read_openmind.py [--paper] <生>:<種の起点> …
#   世界の数の門＝1800 年まで（四半期 68 より前）に政体が変わった国が 19 以上の種が 1 つでもあれば破れ。破れたら記録の先頭に書いて採る（事前登録の追記 3）。母集合＝四半期 0 に在る国。
#   --paper＝基線の生から、置いた後の値の見込みを出す：力(q)＋力(0)/k×(1−k)^(q+1)（k＝0.015。基線の四半期 0 は 0 から 1 歩だけ寄った値＝k×目標）。便乗の戻りと政体の変化は数えない。
import sys,csv,collections,statistics as st
from concurrent.futures import ProcessPoolExecutor
K=0.015; Q=(0,20,40,80,148); Y={68:1800,148:1820,268:1850,520:1913}
PUB=('イギリス','アメリカ','プロイセン','ネーデルラント','ザクセン')
POL={}
def rows(p,cols,mq=None):
    with open(p,encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\n').split('\t'); ix=[h.index(c) for c in cols]
        for l in f:
            c=l.rstrip('\n').split('\t')
            if len(c)<len(h): break
            if mq is not None and int(c[0])>mq: break
            yield [c[i] for i in ix]
def one(a):
    d,s,paper=a; P=collections.defaultdict(float); R=collections.defaultdict(dict); pol={}; first={}; m0={}; n0=set()
    typ=collections.defaultdict(collections.Counter); ch=collections.Counter(); chE=collections.Counter(); last={}
    for q,n,pc,m,e in rows(f'{d}/crownpc_s{s}.tsv',('quarter','nation','polityCode','mobilizationIndex','effectiveCoerceIndex')):
        q=int(q); last[n]=q
        if q==0: n0.add(n); m0[n]=float(m)
        if q in Q:
            v=float(m)+(m0.get(n,0)/K*(1-K)**(q+1) if paper else 0)
            P[q]+=v; R[q][n]=v/max(1,float(e))
        if n in pol and pol[n]!=pc:
            ch[n]+=1; chE[n]+=q<148
            if n in n0 and n not in first: first[n]=(q,pol[n],pc)
        pol[n]=pc
        if q in Y: typ[q][pc]+=1
    cap=[]; over=0
    for q,sp,mx in rows(f'{d}/nation_s{s}.tsv',('quarter','politicalCapitalSpentIndex','politicalCapitalMaxIndex'),3):
        if q=='0': cap.append(float(mx))
        if q=='3': over+=float(sp)>float(mx)
    return s,dict(P),{q:dict(v) for q,v in R.items()},first,{q:dict(v) for q,v in typ.items()},ch,chE,last,cap,over,n0
def main():
    a=sys.argv[1:]; paper='--paper' in a; a=[x for x in a if x!='--paper']
    with ProcessPoolExecutor(6) as ex:
        for g in a:
            d,b=g.rsplit(':',1); T=list(ex.map(one,[(d,s,paper) for s in range(int(b),int(b)+10)]))
            print('##',g,'（紙の見込み）' if paper else '')
            print('種','国','1800年まで','1820年まで','力 '+'/'.join(map(str,Q)),'力÷強制力の中央','上限(四半期0)の最小〜最大・違う値の数','使い過ぎ(四半期3)',sep='\t')
            for s,P,R,f,typ,ch,chE,last,cap,over,n0 in T:
                e=sum(v[0]<68 for v in f.values()); l=sum(v[0]<148 for v in f.values())
                print(s,len(n0),e,l,'/'.join(f'{P[q]:.0f}' for q in Q),'/'.join(f'{st.median(R[q].values()):.3f}' for q in Q),f'{min(cap):.4f}〜{max(cap):.4f}・{len({round(x,6) for x in cap})}',over,sep='\t')
            w=max(sum(v[0]<68 for v in t[3].values()) for t in T)
            print('世界の数の門（1800 年まで・種の最大）',w,'→','破れ（19 以上）＝記録の先頭に書いて採る' if w>=19 else '通る（19 未満）')
            print('1800 年までに変わった国（国:種の数・四半期）',' '.join(f'{n}:{len(v)}({min(v)}〜{max(v)})' for n,v in sorted(((n,[t[3][n][0] for t in T if n in t[3] and t[3][n][0]<68]) for n in {n for t in T for n in t[3]}),key=lambda x:-len(x[1])) if v))
            print('政体の種類ごとの国の数（種の平均・番号は polityCode）')
            codes=sorted({c for t in T for v in t[4].values() for c in v},key=int)
            for q,y in Y.items(): print(y,*(f'{c}:{st.mean(t[4].get(q,{}).get(c,0) for t in T):.1f}' for c in codes),'計 %.1f'%st.mean(sum(t[4].get(q,{}).values()) for t in T),sep='\t')
            print('国の組（初めから公教育の 5 か国と残り）：政体の変化の回数 1820 年まで／全期間（種の平均・1 国あたり）と最後に居た四半期')
            for n in PUB: print(n,f'{st.mean(t[6][n] for t in T):.1f}/{st.mean(t[5][n] for t in T):.1f}','力÷強制力 '+'/'.join(f'{st.mean([t[2][q][n] for t in T if n in t[2].get(q,{})] or [float("nan")]):.3f}' for q in Q),'最後 '+' '.join(str(t[7].get(n)) for t in T),'最初の変化 '+' '.join(str(t[3][n][0]) if n in t[3] else '-' for t in T),sep='\t')
            rest=[n for n in T[0][10] if n not in PUB]
            print('残り',f'{st.mean(t[6][n] for t in T for n in rest):.2f}/{st.mean(t[5][n] for t in T for n in rest):.2f}','667 まで居た国の数 '+' '.join(str(sum(t[7].get(n)==max(t[7].values()) for n in rest)) for t in T),sep='\t')
            print('清：力÷強制力',' '.join(f'{q}:{st.mean(t[2][q].get("清",float("nan")) for t in T):.3f}' for q in Q),'最初の変化',' '.join(str(t[3]['清'][0]) if '清' in t[3] else '-' for t in T),sep='\t')
if __name__=='__main__': main()
