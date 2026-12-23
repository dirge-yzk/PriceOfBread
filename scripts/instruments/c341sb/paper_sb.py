# (2213) c341sb 紙：基線の生から教育の値段÷費用・教師と聖職者の人数を数え、教育の市場（値段の日ごとの帯・役務）を国 1 つの盤で解く
import csv,sys,math,collections
D=sys.argv[1]; SEEDS=[int(x) for x in sys.argv[2].split(',')]
N=['イギリス','フランス','オーストリア','プロイセン','ロシア','オスマン','日本','清']
Y=[1790,1800,1820,1850]
EPS=0.8; LC=math.log(3.0); K=8.0; ADJ=0.48/30; SL=0.5
LF=-math.log(float(sys.argv[3])) if len(sys.argv)>3 else -math.log(0.5)
csv.field_size_limit(10**8)
def rd(f):
    with open(f,encoding='utf-8-sig',newline='') as h:
        r=csv.reader(h,delimiter='\t',quoting=csv.QUOTE_NONE); hd=next(r); ix={k:i for i,k in enumerate(hd)}
        for x in r: yield ix,x
def fl(s):
    try:return float(s)
    except:return float('nan')
def soft(P,r):
    u=math.log(P/r); L=LC if u>=0 else LF; t=u/L
    return r*math.exp(L*t/(1+abs(t)**K)**(1/K))
def pf(P,mc): return 0.0 if P<=mc else min(1.0,(P-mc)/(mc*SL))
def solve(P0,Q0,wrp,rows):   # rows=(能力,費用,届き)。月ごとに供給を寄せ、日ごとに値段。終わりの 10 年の平均
    P=P0; out=[c*f*pf(P0,m) for c,m,f in rows]; ps=[];os=[]
    for mo in range(600):
        for i,(c,m,f) in enumerate(rows): out[i]+=0.15*(c*f*pf(P,m)-out[i])
        S=sum(o*f for o,(c,m,f) in zip(out,rows)); D=Q0*(P/P0)**(-EPS)
        a=ADJ*(D-S)/(D+S+1e-9)
        for d in range(30): P=soft(P*(1+a),wrp)
        if mo>=480: ps.append(P); os.append([o*f for o,(c,m,f) in zip(out,rows)])
    n=len(ps); return sum(ps)/n,[sum(o[i] for o in os)/n for i in range(len(rows))],(max(ps)-min(ps))/(sum(ps)/n)
R=collections.defaultdict(list)
# 追記 3：助走 20 四半期の教師の減り（組立−開幕・千人・種の平均）。表 opening は種 1〜10 の生だけにある＝引数 4 にその道を渡す（種 11〜20 も同じ減りを使う）
OP=collections.defaultdict(lambda:collections.defaultdict(list))
if len(sys.argv)>4:
    for s in range(1,11):
        for ix,x in rd(f'{sys.argv[4]}/opening_s{s}.tsv'):
            if x[2] in N: OP[x[2]][x[0]].append(fl(x[ix['classK7']]))
GAP={n:0.0 for n in N}
for n in OP: 
    t=list(OP[n]); a,b=(sum(OP[n][k])/len(OP[n][k]) for k in (t[0],t[-1])); GAP[n]=max(0.0,a-b); print(n,'教師 千人',' '.join(f'{k} {sum(v)/len(v):.1f}' for k,v in OP[n].items()))
for s in SEEDS:
    pc={};cl={};fi=collections.defaultdict(lambda:[0,0]); law={}
    for ix,x in rd(f'{D}/pcost_s{s}.tsv'):
        if x[1] in N and x[0].isdigit() and int(x[0]) in Y and x[2] in('教育','紙','書籍'):
            pc[x[1],int(x[0]),x[2]]=[fl(x[ix[k]]) for k in('demandQty','srcProdQty','priceDemW','refTimesPlDemW','selfPartCapW','unitCostCapW')]
    for ix,x in rd(f'{D}/class_s{s}.tsv'):
        if x[1] in N and x[2].isdigit() and int(x[2]) in Y and x[0]!='open' and x[4] in('聖職者','教師'):
            cl[x[1],int(x[2]),x[4]]=(fl(x[5]),fl(x[8]))
    for ix,x in rd(f'{D}/prodcap_s{s}.tsv'):
        if x[4]=='教育' and x[3] in N and x[0].isdigit() and int(x[0]) in Y:
            c=fl(x[ix['capacity']]);f=fl(x[ix['lastInputFill']])
            if f==f: t=fi[x[3],int(x[0])]; t[0]+=c;t[1]+=c*f
    for n in N:
        for y in Y:
            e=pc.get((n,y,'教育')); p=pc.get((n,y,'紙'))
            if not e or not p or (n,y,'教師') not in cl: continue
            T=cl[n,y,'教師'][0];C=cl.get((n,y,'聖職者'),(0,0))[0]
            lvl=e[4]/0.4; cc=lvl*1.0+0.05*p[2]; tc=e[5]; ft=fi[n,y][1]/fi[n,y][0] if fi[n,y][0]>0 else .9
            r=dict(P=e[2],PL=lvl,ratio=e[2]/cc,rt=e[2]/tc,T=T,C=C,Q=e[1],D=e[0],ft=ft,paper=p[2])
            if e[2]==e[2] and cc>0:
                P1,o1,w1=solve(e[2],e[0],e[3],[(5*T,tc,ft)]); r['mP']=P1/e[2]; r['mQ']=o1[0]
                r['kn']=1+GAP[n]/T if T>0 else 1.0
                for tag,k in(('a',1.0),('h',0.5),('b',1.5),('c',2.0),('d',3.0),('n',r['kn'])):
                    P2,o2,w2=solve(e[2],e[0],e[3],[(5*T*k,tc,ft),(2*C,cc,.95)])
                    r['P2'+tag]=P2/e[2]; r['Qt'+tag]=o2[0]; r['Qc'+tag]=o2[1]; r['sh'+tag]=o2[1]/max(1e-9,2*C*.95*.95); r['w'+tag]=w2
            R[n,y].append(r)
def m(v):
    v=[z for z in v if z==z]; return sum(v)/len(v) if v else float('nan')
def rng(v):
    v=sorted(z for z in v if z==z); return f'{v[0]:.2f}..{v[-1]:.2f}' if v else '-'
print('種',SEEDS,'生',D)
print('国 年 種の数 | 値 値÷聖職者の費用(最小..最大) 値÷教師の費用 | 教師 聖職者（千人） | 測 作った量・注文・届き | 模型の今 値の比・量 | 版3 教師同じ：値の比 教師の量 聖職者の量 聖職者の教える割合(最小..最大) | 教師半分：同 | 振れ')
for n in N:
    for y in Y:
        L=R.get((n,y))
        if not L: continue
        g=lambda k:m([r.get(k,float('nan')) for r in L]); q=lambda k:rng([r.get(k,float('nan')) for r in L])
        print(f"{n} {y} {len(L)} | {g('P'):.2f} {g('ratio'):.2f}({q('ratio')}) {g('rt'):.2f} | {g('T'):.0f} {g('C'):.0f} | {g('Q'):.0f} {g('D'):.0f} {g('ft'):.2f} | {g('mP'):.2f} {g('mQ'):.0f} | {g('P2a'):.2f} {g('Qta'):.0f} {g('Qca'):.0f} {g('sha'):.2f}({q('sha')}) | {g('P2h'):.2f} {g('Qth'):.0f} {g('Qch'):.0f} {g('shh'):.2f}({q('shh')}) | {max(g('wa'),g('wh')):.3f}")
if len(sys.argv)>4:
    print('追記 3：助走の減りが無い時（教師の倍率 n＝1+減り÷1790 年の教師）と 1.5・2・3 倍。割合は計器の読み（届きを 1 回含む＝×0.95）。稼ぎ＝値×教師の量÷教師の人数の、今の模型に対する比')
    for n in N:
        for y in (1790,1800):
            L=R.get((n,y))
            if not L: continue
            o=[]
            for t,k in (('a','1'),('b','1.5'),('c','2'),('d','3'),('n',f"n={m([r['kn'] for r in L]):.2f}")):
                o.append(f"×{k}: 割合 {m([r['sh'+t]*.95 for r in L]):.3f}({rng([r['sh'+t]*.95 for r in L])}) 量 {m([r['Qt'+t]+r['Qc'+t] for r in L]):.0f} 値の比 {m([r['P2'+t] for r in L]):.2f} 稼ぎ {m([r['P2'+t]*r['Qt'+t]/{'a':1,'b':1.5,'c':2,'d':3,'n':r['kn']}[t]/(r['mP']*r['mQ']) for r in L]):.2f}")
            print(n,y,'今の量',f"{m([r['mQ'] for r in L]):.0f}",' | '.join(o))
