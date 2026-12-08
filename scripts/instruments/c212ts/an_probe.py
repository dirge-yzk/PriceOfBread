import sys, statistics as st
NAT=["イギリス","フランス","清","日本","ロシア","オーストリア","プロイセン"]
def load(p):
    L=open(p,'rb').read().decode('utf-8').replace('\r','').split('\n'); h=L[0].split('\t')
    return [dict(zip(h,l.split('\t'))) for l in L[1:] if l]
def f(x):
    try: return float(x)
    except: return float('nan')
def g(v): return 'nan' if v!=v else f'{v:.3g}'
B=load(sys.argv[1]); S=load(sys.argv[2])
def get(R,ph,q,n,k):
    for x in R:
        if x['phase']==ph and x['q']==str(q) and x['nation']==n: return f(x[k])
    return float('nan')
pts=[('warm_pre_solve',0),('warm',0),('warm',19),('open',0),('open',8),('open',40)]
print('[A] 船の容量÷目標（基準 | 解き）  時点: q0解く前・q0後・助走末・開幕・2年・10年')
for n in NAT+['(61国中央)']:
    out=[]
    for R in (B,S):
        v=[]
        for ph,q in pts:
            if n.startswith('('):
                xs=[f(x['shipCap'])/f(x['target']) for x in R if x['phase']==ph and x['q']==str(q) and f(x['target'])>0]
                v.append(st.median(xs) if xs else float('nan'))
            else:
                t=get(R,ph,q,n,'target'); v.append(get(R,ph,q,n,'shipCap')/t if t>0 else float('nan'))
        out.append('/'.join(g(a) for a in v))
    print(f'  {n}: {out[0]} | {out[1]}')
print('[B] 解いた値（q0・解く前の目標から）÷名目GDP年、目標、投資家の居る州、鉄道の門（q0）')
for n in NAT:
    print(f"  {n}: 目標 {g(get(B,'warm_pre_solve',0,n,'target'))}・解いた値 {g(get(B,'warm_pre_solve',0,n,'solvedPred'))}・q0の今の値 {g(get(B,'warm_pre_solve',0,n,'shipCap'))}・助走末の今 {g(get(B,'open',0,n,'shipCap'))}・10年の今 {g(get(B,'open',40,n,'shipCap'))}・投資家州 {g(get(B,'warm_pre_solve',0,n,'investorRegions'))}")
z=[x for x in B if x['phase']=='warm_pre_solve']
print(f"  61国: 鉄道の門の開いた国 q0 {sum(int(x['railGate']) for x in z)}・助走末 {sum(int(x['railGate']) for x in B if x['phase']=='open' and x['q']=='0')}・10年 {sum(int(x['railGate']) for x in B if x['phase']=='open' and x['q']=='40')}・線路の和>0 の国 10年 {sum(1 for x in B if x['phase']=='open' and x['q']=='40' and f(x['railTrackSum'])>0)}")
print(f"  解いた値が0の国 {sum(1 for x in z if not f(x['solvedPred'])>0)}・目標0 {sum(1 for x in z if not f(x['target'])>0)}・投資家の州0 {sum(1 for x in z if x['investorRegions']=='0')}・汽船の割合>0 {sum(1 for x in z if f(x['steamShare'])>0)}")
print('[C] 首都の船の在庫 InvShipStock・帆船の値段・帆船の需要の和（基準 | 解き） 時点 助走末・2年・10年')
for n in NAT:
    a=[];
    for R in (B,S):
        a.append(' '.join(f"{g(get(R,ph,q,n,'invShipStock'))}/{g(get(R,ph,q,n,'sailPriceCap'))}/{g(get(R,ph,q,n,'sailLastDemandSum'))}" for ph,q in [('open',0),('open',8),('open',40)]))
    print(f'  {n}: {a[0]} | {a[1]}')
for ph,q in [('open',0),('open',8),('open',40)]:
    r=[get(S,ph,q,x['nation'],'invShipStock')/get(B,ph,q,x['nation'],'invShipStock') for x in z if get(B,ph,q,x['nation'],'invShipStock')>0]
    th=[get(S,ph,q,x['nation'],'meanThrottle')-get(B,ph,q,x['nation'],'meanThrottle') for x in z]
    print(f'  61国 {ph}{q}: 首都の船の在庫 解き÷基準 中央 {g(st.median(r))}・下がった国 {sum(1 for v in r if v<1)}/{len(r)}・律速の平均の差 中央 {g(st.median([v for v in th if v==v]))}')
print('[D] 工場の席（基準・助走の最後の四半期の後＝席の置きの直前）')
w=[x for x in B if x['phase']=='warm' and x['q']=='19']
for n in NAT:
    x=[y for y in w if y['nation']==n][0]; h,s=f(x['facSeatsHeads']),f(x['facSeatsSleep'])
    print(f"  {n}: 頭数の席 {g(h)}・眠る席 {g(s)}（{g(s/(h+s)) if h+s>0 else 'nan'}）・0.05のまま {x['facSleepAt005']}")
hs=[f(x['facSeatsHeads']) for x in w]; ss=[f(x['facSeatsSleep']) for x in w]
fr=[s/(h+s) for h,s in zip(hs,ss) if h+s>0]
print(f"  61国: 眠る席の割合 全体 {g(sum(ss)/(sum(hs)+sum(ss)))}・国の中央 {g(st.median(fr))}・最大 {g(max(fr))}・0.05のままの眠る工場 {sum(int(x['facSleepAt005']) for x in w)}")
d=0.003
for n in NAT:
    s0=get(B,'open',0,n,'facScaleSum'); s4=get(B,'open',4,n,'facScaleSum'); s8=get(B,'open',8,n,'facScaleSum'); s12=get(B,'open',12,n,'facScaleSum')
    k=(1-d)**12; den=(1-k)/d
    i1=(s8-s4*k)/den; i2=(s12-s8*k)/den
    print(f"  {n}: 席の和 開幕 {g(s0)}・入り÷0.003 {g(i1/d)}〜{g(i2/d)}・席÷それ {g(s0/(i1/d)) if i1>0 else 'nan'}〜{g(s0/(i2/d)) if i2>0 else 'nan'}")
