"""(2218) c342gf 国内の資本の逃避を消す線の読み手（記録だけ）。使い方：python -I -X utf8 read_gf.py <生のフォルダ> [種の起点 既定 1]
読む表：invfin_s（消える 8 列は読まない）・divhost_s・nation_s・fiscal_s・popclose は読まない。計器つきの種 1〜10 の生だけ（S11 の生には invfin_s と divhost_s が無い＝その列は - と書く）。
列の定義（事前登録 [6] と同じ）：
 最大80・最大の国＝1880 年の終わりの四半期の、投資家の正の貯金×為替の国ごとの割りの最大／山＝年の終わりの四半期での割りの全期間の最大
 外資80・外資13＝その年の頭の配当の行の外資の残高×為替の和 ÷ 世界の年の名目 GDP（×為替）
 9割＝1880〜99 年の国×四半期（配当の前の貯金が 1 を超える行）のうち、配当で貯金の 9 割を超えて減った割り
 切下月・切下÷税・枠不足月＝fiscal_s の国（詳しい計器の付く国だけ）の月の数と、切り下げの額の和÷直接税の和
 国債／GDP 50・00・49＝世界の国債の残高の和÷年の名目 GDP の和（為替を掛けない＝world.py と同じ）／利払い÷歳入＝fiscal_s の国の和の比／不履行＝fiscal_s の国の defaultCount の終わりの和
 立憲50＝1850 年の政体コード 3 の国の数／実50・実00・実13＝世界の実質の産出（百万）"""
import sys,os,collections
B=sys.argv[1]; SB=int(sys.argv[2]) if len(sys.argv)>2 else 1
def rd(n):
    p=f'{B}/{n}'
    if not os.path.exists(p): return
    with open(p,encoding='utf-8-sig') as f:
        h={k:i for i,k in enumerate(f.readline().rstrip('\r\n').split('\t'))}
        yield h
        for l in f: yield l.rstrip('\r\n').split('\t')
def fl(x):
    try: v=float(x)
    except ValueError: return 0.0
    return v if v==v else 0.0
H=['種','最大80','最大の国','山','外資80','外資13','9割','切下月','切下÷税','枠不足月','国債/GDP50','国債/GDP00','国債/GDP49','利払い÷歳入','不履行','立憲50','実50','実00','実13']
print('\t'.join(H)); rows=[]
for s in range(SB,SB+10):
    fx={}; sav=collections.defaultdict(dict); yq={}
    it=rd(f'invfin_s{s}.tsv'); h=next(it,None)
    if h:
        for v in it:
            q=int(v[h['quarter']]); n=v[h['nation']]; e=fl(v[h['fxRate']]); fx[q,n]=e; yq[q]=int(v[h['year']])
            sav[q][n]=fl(v[h['invSavPosEndStock']])*e
    top=pk=0.0; tn='-'
    last={}
    for q,y in yq.items(): last[y]=max(q,last.get(y,-1))
    for y,q in last.items():
        t=sum(sav[q].values()) or 1; n=max(sav[q],key=sav[q].get); r=sav[q][n]/t; pk=max(pk,r)
        if y==1880: top,tn=r,n
    F=collections.defaultdict(float); hit=tot=0
    it=rd(f'divhost_s{s}.tsv'); hd=next(it,None); first={}
    if hd:
        for v in it:
            y=int(v[hd['year']]); q=int(v[hd['quarter']]); a=fl(v[hd['invSav']]); b=fl(v[hd['invSavAfter']])
            if 1880<=y<=1899 and a>1: tot+=1; hit+=(a-b)>0.9*a
            if y in(1880,1913) and first.setdefault(y,q)==q: F[y]+=fl(v[hd['fci']])*fl(v[hd['fxRate']])
    G=collections.defaultdict(float); R=collections.defaultdict(float); D=collections.defaultdict(float); N=collections.defaultdict(float); pol=0
    it=rd(f'nation_s{s}.tsv'); hn=next(it)
    seen=collections.defaultdict(int); buf={}
    for v in it:
        y=int(v[hn['year']])
        if y not in(1850,1880,1900,1913,1949): continue
        q=int(v[hn['quarter']]); buf.setdefault(y,collections.defaultdict(list))[q].append(v)
    for y,Q in buf.items():
        q=min(Q)
        for v in Q[q]:
            g=fl(v[hn['nominalGdpPerYear']]); N[y]+=g; R[y]+=fl(v[hn['realGdpPerYear']]); D[y]+=fl(v[hn['govDebtStock']]); G[y]+=g*fx.get((q,v[hn['nation']]),0.0)
            if y==1850 and v[hn['polityCode']]=='3': pol+=1
    dm=pm=0; dv=tx=it_=rv=0.0; df={}
    it=rd(f'fiscal_s{s}.tsv'); hf=next(it)
    for v in it:
        x=fl(v[hf['devaluedPerMonth']]); dm+=x>0; dv+=x; tx+=fl(v[hf['directTaxNetPerMonth']]); pm+=v[hf['borrowBinder']]=='pool'
        it_+=fl(v[hf['claimInterestPerMonth']]); rv+=fl(v[hf['revenueBasePerMonth']]); df[v[hf['nation']]]=fl(v[hf['defaultCount']])
    r=[s,top if h else None,tn,pk if h else None,F[1880]/G[1880] if hd and G[1880] else None,F[1913]/G[1913] if hd and G[1913] else None,hit/tot if tot else None,dm,dv/tx if tx else None,pm,
       D[1850]/N[1850],D[1900]/N[1900],D[1949]/N[1949],it_/rv if rv else None,sum(df.values()),pol,R[1850]/1e6,R[1900]/1e6,R[1913]/1e6]
    rows.append(r); print('\t'.join('-' if x is None else (f'{x:.4g}' if isinstance(x,float) else str(x)) for x in r),flush=True)
m=['平均']
for k in range(1,len(H)):
    c=[r[k] for r in rows if isinstance(r[k],(int,float))]; m.append(f'{sum(c)/len(c):.4g}' if c else '-')
print('\t'.join(m)); print('READ_GF_DONE')
