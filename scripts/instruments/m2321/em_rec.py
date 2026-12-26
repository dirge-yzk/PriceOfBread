# (2321) 線 em の記録の足し（反証の中 3 件への答え・腕の前に決めた読み・門でない・M だけ＝cpop_s が要る）：python -I -X utf8 em_rec.py <生>:<種の起点> …
# ① 商人 0 の州の兵士の人数（四半期の平均・千人） ② 層ごとの荷の払いの割りと人数の割り（州×四半期ごとの割りの平均＝国をまたぐ通貨を足さない）
# ③ 商人 0 の州の工場労働者のうち四半期の決済の稼ぎが 0 以下の人の割り ④ 借りの在る層の飢え（充足 0.6 未満）を、四半期の荷の払い 0／正に分けた割り
# ⑤ 固定の 57 州の全ての四半期で輸入の払いが 0 の割りと、商人の居る四半期の清算のうち返し残し（billBlockedClearings）の割り
import sys,os,collections,statistics as st
from concurrent.futures import ProcessPoolExecutor
H=os.path.dirname(os.path.abspath(__file__))
PER=(('1783',1783,1783),('1784〜99',1784,1799),('1800〜15',1800,1815),('1816〜49',1816,1849),('1850〜1913',1850,1913),('1914〜49',1914,1949)); YP={y:k for k,a,b in PER for y in range(a,b+1)}
def rows(p,need):
    with open(p,encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\r\n').split('\t'); ix=[h.index(c) for c in need]; m=max(ix)+1
        for l in f:
            v=l.rstrip('\r\n').split('\t',m); yield [v[i] for i in ix]
def one(a):
    d,s=a; R={l.split('\t')[0] for l in open(H+'/../c362em/empty0_m2316.txt',encoding='utf-8') if l.strip() and l[0]!='#'}; O=collections.defaultdict(float); K=set(); Q=collections.defaultdict(set)
    for q,y,r,p,e in rows(f'{d}/merch_s{s}.tsv',('quarter','year','region','popK','merchantEmpty')):
        if int(y) in YP: Q[YP[int(y)]].add(q); (e=='1' and float(p)>1e-9) and K.add((q,r))
    G={}
    for q,y,r,c,p,o,e,f,db in rows(f'{d}/cpop_s{s}.tsv',('quarter','year','region','className','popK','outImportPerQuarter','earnedSettlePerQuarter','foodFill','debt')):
        if (q,r) not in K or int(y) not in YP: continue
        p=float(p); k=YP[int(y)]
        if not p>1e-12: continue
        o=max(0.0,float(o)); g=G.setdefault((q,r,k),{}); a=g.setdefault(c,[0.0,0.0]); a[0]+=p; a[1]+=o
        if c=='兵士': O['兵士',k]+=p
        if c=='工場労働者': O['労n',k]+=p; O['労0',k]+=p*(float(e)<=0)
        if float(db)>1e-9: z='荷 0' if o==0 else '荷 正'; O['借n'+z,k]+=p; O['借f'+z,k]+=p*(float(f)<.6)
    X=collections.defaultdict(lambda:[0.0,0.0]); N=collections.Counter()
    for (q,r,k),g in G.items():
        tp=sum(a[0] for a in g.values()); to=sum(a[1] for a in g.values())
        if not to>0: continue
        N[k]+=1
        for c,(p,o) in g.items(): X[k,c][0]+=p/tp; X[k,c][1]+=o/to
    for (k,c),(p,o) in X.items(): O[f'払う人の割り {c}',k]=p/N[k]; O[f'払いの割り {c}',k]=o/N[k]
    for q,y,r,p,kd,paid,bb in rows(f'{d}/cearn_s{s}.tsv',('quarter','year','region','popK','importPayerKind','importPaidPerQuarter','billBlockedClearings')):
        if r not in R or int(y) not in YP or not float(p)>1e-9: continue
        k=YP[int(y)]; O['固n',k]+=1; O['固0',k]+=not float(paid)>0
        if kd=='1': O['固m',k]+=3; O['固b',k]+=float(bb)
    for k in Q: O['兵士',k]/=len(Q[k])
    return dict(O)
if __name__=='__main__':
    out={}
    for t in sys.argv[1:]:
        d,b=t.rsplit(':',1)
        with ProcessPoolExecutor(5) as px: out[t]=list(px.map(one,[(d,s) for s in range(int(b),int(b)+10)]))
    pc=lambda x,y:x/y if y else float('nan')
    for t,L in out.items():
        print('##',t); S=lambda n,k:sum(o.get((n,k),0.0) for o in L)
        print('期間\t兵士（千人・種の平均）\t工場労働者の稼ぎ 0 以下%\t借りの在る層の飢え% 荷 0（人数）\t荷 正（人数）\t固定の州 輸入 0%\t商人の居る四半期の返し残し%（種の最小〜最大）')
        for k,_,_ in PER:
            sd=[100*pc(o.get(('固b',k),0),o.get(('固m',k),0)) for o in L if o.get(('固m',k),0)]
            print(f"{k}\t{S('兵士',k)/len(L):.2f}\t{100*pc(S('労0',k),S('労n',k)):.2f}\t{100*pc(S('借f荷 0',k),S('借n荷 0',k)):.2f}（{S('借n荷 0',k):.0f}）\t{100*pc(S('借f荷 正',k),S('借n荷 正',k)):.2f}（{S('借n荷 正',k):.0f}）\t{100*pc(S('固0',k),S('固n',k)):.2f}\t{100*pc(S('固b',k),S('固m',k)):.2f}"+(f"（{min(sd):.1f}〜{max(sd):.1f}）" if sd else ''))
        cs=sorted({n.split(' ',1)[1] for o in L for (n,_) in o if n.startswith('払いの割り')})
        print('層（人数の割り%→払いの割り%・州×四半期の平均の、種の平均）\t'+'\t'.join(k for k,_,_ in PER))
        for c in cs: print(c+'\t'+'\t'.join(f"{100*st.mean([o.get(('払う人の割り '+c,k),0) for o in L]):.1f}→{100*st.mean([o.get(('払いの割り '+c,k),0) for o in L]):.1f}" for k,_,_ in PER))
