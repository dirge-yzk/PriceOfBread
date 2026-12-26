# 偽の表で読み手を確かめる：線のすぐ内と外・決められない形。引数＝作業の置き場（最後に消す）
import contextlib,io,os,random,shutil,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); import read_bs as R
W=sys.argv[1]; os.makedirs(W,exist_ok=True); NA=('イギリス','清','プロイセン'); CL={'2':('工場労働者',300.),'5':('兵士',30.),'8':('官僚',20.),'10':('商人',40.),'11':('職人',30.),'12':('使用人',50.)}
RATE={'工場労働者':.004,'兵士':.0002,'官僚':.001,'商人':.0004,'職人':.004,'使用人':.003}
def write(d,s,arm,**k):
    """k：倍率と差。無い鍵は〈よい腕〉の値（相手は全部 1）"""
    os.makedirs(d,exist_ok=True); r=random.Random(s*7+arm); g=lambda n,v: k.get(n,v) if arm else 1.; j=lambda: 1+r.uniform(-.001,.001)
    y=lambda q:1783+(q+1)//4; P=lambda y:next(i for i,(_n,a,b) in enumerate(R.P4) if a<=min(y,1949)<b)
    F={t:open(f'{d}/{t}_s{s}.tsv','w',encoding='utf-8',newline='\n') for t in R.NEED if arm or t!='mbill'}
    for t,f in F.items(): f.write('\t'.join(R.NEED[t])+'\n')
    out=lambda t,*v:F[t].write('\t'.join(x if isinstance(x,str) else repr(x) for x in v)+'\n')
    for q in range(0,668):
        Y=y(q); cut=q%4==3
        for n in NA:
            pop=0.
            for c,(nm,z) in CL.items():
                m=1.
                if nm=='使用人' and Y>=1784: m=g(f'serv{P(Y)}',.7)
                if nm=='商人': m=g('merch',2.)
                z=z*m*j(); pop+=z; fam=z*RATE[nm]/4*(1. if not arm else g('fam商人',.1) if nm=='商人' else g(f'famS{P(Y)}' if Y>=1784 else 'x',.2) if nm=='使用人' else g('famR',.2))*j()
                out('clsflow','2',str(q),str(Y),n,nm,z,fam)
                if cut: out('class',f'q{q}',str(Y),nm,z)
            out('nation',str(q),str(Y),n,pop,pop*10*g('gdp',2.))
            if cut: (out('factory',str(q),str(Y),50.*g('need',2.),225.*g(f'slot{Y}',4.)),out('labor',str(q),str(Y),100*(g('sold50',3.) if Y<1900 else g('sold40',4.) if Y>=1940 else g('sold19',3.))*j(),.5*g('real',1.)))
    pops={(n,Y):0 for n in NA for Y in range(1783,1950)}
    for Y in range(1790,1950,10):
        for Z in ((Y,1913) if Y==1910 else (Y,)):
            for n in NA:
                for a,(gd,ti) in enumerate((('パン','Staple'),('衣料','Daily'),('時計','Luxury'),('紙','Daily'),('行政','Service'))):
                    dl=100.*(g(f'cons{Z}',2.) if ti!='Service' else .8)*(9. if gd=='紙' and arm else 1.)*j(); out('nationgood',str(Z),n,gd,ti,dl/.9,dl/.9-dl,1.+a)
    for Y in range(1783,1950):
        for n in NA:
            for ti in ('Core','Colonial'):
                if n!='イギリス' and ti=='Colonial': continue
                gr='植民地格' if ti=='Colonial' else '清' if n=='清' else 'ほかの本国格'; i=P(max(Y,1784)); fl=.99+(k.get('fill',{}).get((gr,i),0.) if arm else 0.); w=.5 if n=='イギリス' else 1.
                out('marryin',str(Y),n,ti,'5','12',30.*12*w,12*fl); out('marryin',str(Y),n,ti,'2','12',300.*12*w,12.)
                if arm: out('mbill',str(Y),n,ti,'12',g('leftM','3'),100.,30.*g('debt',1.),30.*g('debt',1.)*g('unc',.08),1.,300.*12*w)
    for f in F.values(): f.close()
_fold=R.fold; MEMO={}
def memo(d,s,arm):   # 同じ中身の生は 1 度だけ畳む（鍵＝その種の全ての表の名・時刻・大きさ）
    k=arm,s,tuple(sorted((e.name,e.stat().st_mtime_ns,e.stat().st_size) for e in os.scandir(d) if e.name.endswith(f'_s{s}.tsv')))
    if k not in MEMO: MEMO[k]=_fold(d,s,arm)
    return MEMO[k]
R.fold=memo
def run(a,b,*x):
    o=io.StringIO()
    with contextlib.redirect_stdout(o): rc=R.main([a,b,*(x or ('1','10'))])
    return rc,o.getvalue()
def make(n,**k):
    for s in range(1,11): write(f'{W}/{n}',s,1,**k)
    return f'{W}/{n}'
ok=bad=0
def want(nm,got,rc,broke=None):
    global ok,bad
    l=[x for x in got[1].split('\n') if x.startswith('== 門のまとめ')]; b=set(l[0].split('★破れ ')[1].split('・')) if l and '★' in l[0] else set(); good=got[0]==rc and (broke is None or b==set(broke)); ok+=good; bad+=not good
    print('合う' if good else '★違う',nm,'→',got[0],'・'.join(sorted(b)) or (got[1].split('\n')+['']*3)[2][:90]*(got[0]==2))
try:
    B=f'{W}/base'; [write(B,s,0) for s in range(1,11)]; A=make('good'); G=run(A,B); want('よい腕',G,0,()); 
    if G[0]!=0: print(G[1])
    # 線のすぐ内と外（1 本だけ破れる）
    for nm,k,br in (('売れた町の労働 1850 年 1.32 倍',{'sold50':1.32,'real':3.},()),('同 1.28 倍',{'sold50':1.28,'real':3.},('W1',)),('1940〜49 年 1.02 倍',{'sold40':1.02},()),('同 0.98 倍',{'sold40':.98},('W1',)),('労賃 1.02 倍',{'real':.34},()),('同 0.98 倍',{'real':.3266},('W2',)),
        ('全ての層の飢えの死の減りが 0.55',{'famR':'A55'},()),('同 0.45',{'famR':'A45'},('W4',)),('商人の飢えの死の減りが 0.55',{'fam商人':'C55'},()),('同 0.45',{'fam商人':'C45'},('W5',)),
        ('使用人の飢えの死 1810〜49 年が 1.05 倍',{'famS1':1.05},('W6',)),('同 0.95 倍',{'famS1':.95},()),('覆えない分 9.9%',{'unc':.099},()),('同 10.1%',{'unc':.101},('T1',)),
        ('兵の食 植民地格 1784〜1809 年 −0.019',{'fill':{('植民地格',0):-.019}},()),('同 −0.021',{'fill':{('植民地格',0):-.021}},('T2',)),('同 清 1900〜49 年 −0.021',{'fill':{('清',3):-.021}},('T2',)),('使用人の人数 1810〜49 年 0.51 倍',{'serv1':.51},()),('同 0.49 倍',{'serv1':.49},('T3',))):
        k=dict(k)
        for q,v in k.items():
            if isinstance(v,str):   # 飢えの死の減りが、32 回目の得のちょうど 0.55／0.45 になる倍率を、相手の率から解く
                c,p,z=(('全ての層','1851〜1913','famR') if v[0]=='A' else ('商人','1784〜1913','fam商人')); f=float(v[1:])/100; N=lambda d,s:(lambda o:400*o[f'fam {c} {p}']/o[f'size {c} {p}'])(_fold(d,s,d!=B)['o']); goal=f*R.GAIN32[c][1]/10; b0=N(B,1)
                lo,hi=0.,3.
                for _ in range(12):
                    m=(lo+hi)/2; write(f'{W}/t',1,1,**{z:m}); lo,hi=(m,hi) if b0-N(f'{W}/t',1)>goal else (lo,m)
                k[q]=(lo+hi)/2
        want(nm,run(make('x',**k),B),1 if br else 0,br)
    popk=lambda v:{'cons1900':v,'cons1913':v}   # 人口は腕で動く（商人 2 倍・使用人 0.7 倍）ので、1 人あたりの線をまたぐ倍率は人口の比から出す
    o1,o0=R.fold(A,1,True)['o'],R.fold(B,1,False)['o']; pr=o1['popY 1900']/o0['popY 1900']
    want('1 人あたりの消費 1.02 倍（材料にもなる紙は 9 倍でも数えない）',run(make('x',**popk(1.02*pr)),B),0,()); want('同 0.98 倍',run(make('x',**popk(.98*pr)),B),1,('W3',)); want('同 1913 年だけ 0.98 倍',run(make('x',cons1913=.98*pr),B),1,('W3',))
    for nm,k in (('スロット÷工場労働者 1949 年が 4 を超える',{'slot1949':5.6}),('埋まりが 0.8 倍',{'need':3.75}),('残りの借りが 6 か月分を超える',{'debt':22.}),('12 か月とも返し残す',{'leftM':'12'})):
        G=run(make('x',**k),B); want('前の回の線：'+nm+'（★は付くが終了 0）',G,0,()); l=[x for x in G[1].split('\n') if x.startswith('  ★')]; ok+=len(l)==1; bad+=len(l)!=1; print('   ',[x[:30] for x in l])
    n=run(make('x',**{f'serv{i}':1. for i in range(4)},**{f'famS{i}':1. for i in range(4)},merch=1.,**{'fam商人':1.},famR=1.,sold50=1.,sold40=1.,sold19=1.,need=1.,slot1949=1.,cons1900=1.,cons1913=1.),B); want('何も起きない腕',n,1); print('   ',[x for x in n[1].split('\n') if '門のまとめ' in x])
    # 決められない形
    def spoil(nm,f,side='x',arg=()):
        A2,B2=A,B; shutil.rmtree(f'{W}/z',ignore_errors=True); shutil.copytree(A if side=='x' else B,f'{W}/z')
        if side=='x': A2=f'{W}/z'
        else: B2=f'{W}/z'
        f(f'{W}/z'); want(nm,run(A2,B2,*arg),2)
    def edit(t,s,fn): 
        def h(d):
            p=f'{d}/{t}_s{s}.tsv'; L=open(p,encoding='utf-8').read().split('\n'); L=fn(L); open(p,'w',encoding='utf-8',newline='\n').write('\n'.join(L))
        return h
    col=lambda c,v:lambda L:[L[0]]+['\t'.join(v if i==L[0].split('\t').index(c) else x for i,x in enumerate(l.split('\t'))) if l else l for l in L[1:]]
    drop=lambda c:lambda L:['\t'.join(x for i,x in enumerate(l.split('\t')) if i!=L[0].split('\t').index(c)) for l in L]
    only=lambda c,v,nm:lambda L:[L[0]]+['\t'.join(v if i==L[0].split('\t').index(c) else x for i,x in enumerate(l.split('\t'))) if l and nm in l.split('\t') else l for l in L[1:]]
    for t in R.NEED: spoil(f'腕の {t}_s が無い（種 3）',lambda d,t=t:os.remove(f'{d}/{t}_s3.tsv'))
    spoil('相手の clsflow_s が無い（種 10）',lambda d:os.remove(f'{d}/clsflow_s10.tsv'),'b')
    for t,c in (('mbill','uncoverF'),('labor','plainRealPriceIndex'),('marryin','foodFillSum'),('nationgood','shortageQty')): spoil(f'列 {t}.{c} が無い',edit(t,2,drop(c)))
    for t,c in (('mbill','uncoverF'),('mbill','leftF'),('labor','plainSoldPerMonth'),('factory','operatingScaleSum'),('clsflow','deathsFamineK'),('marryin','foodFillSum'),('nation','populationK')): spoil(f'列 {t}.{c} が全部 0',edit(t,2,col(c,'0')))
    spoil('相手の商人の飢えの死だけ 0',edit('clsflow',4,only('deathsFamineK','0','商人')),'b'); spoil('腕の使用人の飢えの死だけ 0',edit('clsflow',4,only('deathsFamineK','0','使用人')))
    spoil('数でない値 nan',edit('clsflow',5,lambda L:L[:9000]+[L[9000].rsplit('\t',1)[0]+'\tnan']+L[9001:])); spoil('数でない値 inf',edit('marryin',5,col('popSumK','inf')))
    spoil('行が途中で切れる',edit('nationgood',6,lambda L:L[:-2]+[L[-2][:12]])); spoil('走りが途中で終わる（後ろの行が無い）',edit('nation',7,lambda L:L[:-40]+['']))
    spoil('階級の表の後ろが無い',edit('clsflow',7,lambda L:L[:-60]+[''])); spoil('借りの表の後ろの 30 年が無い',edit('mbill',7,lambda L:L[:-120]+['']))
    spoil('母集合が空（借りの表が見出しだけ）',edit('mbill',8,lambda L:[L[0],''])); spoil('兵の人数が 2 つの表で合わない',edit('marryin',9,col('popSumK','9000')))
    want('腕と相手が同じ置き場',run(B,B),2); want('腕と相手の取り違え',run(B,A),2); shutil.rmtree(f'{W}/b2',ignore_errors=True); shutil.copytree(B,f'{W}/b2'); [shutil.copy(f'{A}/mbill_s{s}.tsv',f'{W}/b2') for s in range(1,11)]; want('線の入っていない木を腕に渡す（借りの表だけ在る）',run(f'{W}/b2',B),2); want('種 5〜14',run(A,B,'5','14'),2)
    p=f'{W}/names.txt'; open(p,'w',encoding='utf-8').write('labor_s,class_s,clsflow_s,nation_s,nationgood_s,marryin_s,factory_s'); want('名簿に mbill_s が無い',(R.main(['tables',p]),'\n\n\n'),2); open(p,'a',encoding='utf-8').write(',mbill_s'); want('名簿がそろう',(R.main(['tables',p]),''),0)
finally: shutil.rmtree(W,ignore_errors=True)
print(f'合う {ok}・違う {bad}'); sys.exit(bad>0)
