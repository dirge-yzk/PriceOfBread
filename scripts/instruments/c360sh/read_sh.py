# (2308) 線 c360sh（州が 1 つの国でも支配の 4 区分を動かす）の読み。枝 arms14/share1 の読み手 arms14_share1_read.py の写しに、門 W1・W2（母集合 K）と終了の値を足した物。
# python -I -X utf8 read_sh.py <基線の表> <腕の表> [種の頭=1] [種の数=10] [報告の本文 または 数だけ]（どちらも無ければ〈線 A 未読〉で赤）
# 要る表：rule_s・reform_s。空洞化は scripts/instruments/hol/an_h2.py で別に読む。門と予言の字は measurements/m2308_20261226_prereg_sh.txt（ここでは動かさない）。
# 終了の値：1＝門 W1・W2 か止める線 A・D の破れ。線 B は合わせた木では記録だけ（止める線としては線だけの木で first_quarter.py が読む）。F・G は確かめ待ち。
import sys,re,statistics as st,collections as C,math
A,B=sys.argv[1:3]; S0=int(sys.argv[3]) if len(sys.argv)>3 else 1; N=int(sys.argv[4]) if len(sys.argv)>4 else 10; X=sys.argv[5] if len(sys.argv)>5 else ''
SS=range(S0,S0+N); JUDGE=X!='数だけ'; RED=[]
N8='イギリス フランス オーストリア プロイセン ロシア オスマン 日本 アメリカ'.split()
R4=('ruleStateShare','ruleLocalShare','ruleForeignShare','ruleUngovShare'); YS=(1783,1800,1825,1850,1912,1949); Q=lambda y:(y-1783)*4+3   # 年の末の四半期
med=st.median
def rows(d,t,s):
    with open(f'{d}/{t}_s{s}.tsv',encoding='utf-8-sig') as f:
        ix={c:i for i,c in enumerate(f.readline().rstrip('\n').split('\t'))}
        for l in f: yield ix,l.rstrip('\n').split('\t')
def read(d,s):
    r=C.defaultdict(dict); bad=0
    for ix,x in rows(d,'rule',s):
        v=[float(x[ix[k]]) for k in R4]
        if not abs(sum(v)-1)<1e-6: bad+=1
        e=r[int(x[0])].setdefault(x[2],dict(reg={},rp={},pop=0.0,gdp=float(x[ix['gdpPerMonth']]),rev=float(x[ix['revenuePerMonth']]),dl=float(x[ix['nowRuleDelivery']])))
        e['reg'][x[3]]=(v,tuple(x[ix[k]] for k in R4)); e['rp'][x[3]]=float(x[ix['popK']]); e['pop']+=e['rp'][x[3]]
    lit={}
    for ix,x in rows(d,'reform',s): lit[int(x[0]),x[2]]=float(x[ix['literacyShare']])
    return r,bad,lit
def mark(ok,s,gate=''):
    if gate and not ok: RED.append(gate)
    print(('  ○ ' if ok else '  ★ ')+s if JUDGE else '  ・ '+s)
one=lambda e:len(e['reg'])==1
V=lambda e:next(iter(e['reg'].values()))[0]
acc=C.defaultdict(lambda:C.defaultdict(list)); flow=C.defaultdict(list); keep=C.defaultdict(list); q0bad=[]; q0n=0; badsum=0; still=[0,0]; still0=[0,0]; cnt=C.defaultdict(list); last=10**9; G5=C.defaultdict(list); newn=C.defaultdict(list); raw=C.defaultdict(list)
for s in SS:
    a,_,la=read(A,s); b,bd,lb=read(B,s); badsum+=bd; q0=min(b); last=min(last,max(b))
    for n,e in a[q0].items():
        if len(e['reg'])<2: continue
        for g,(v,t) in e['reg'].items():
            q0n+=1
            if n not in b[q0] or b[q0][n]['reg'].get(g,(0,0))[1]!=t: q0bad.append((s,n,g))
    for r,z in((a,still0),(b,still)):
        prev={}
        for q in sorted(r):
            for n,e in r[q].items():
                if one(e):
                    k=next(iter(e['reg'])); v=V(e)
                    if n in prev and prev[n][0]==k and prev[n][2]!=q: z[0]+=1; z[1]+=max(abs(p-c) for p,c in zip(prev[n][1],v))<1e-9
                    prev[n]=(k,v,q)
                else: prev.pop(n,None)
    for r,z in((a,'基線'),(b,'腕')):
        y5=r.get(Q(1850),{}); k5=[n for n,e in y5.items() if one(e)]
        fix=lambda n:all(n in r.get(Q(y),{}) and one(r[Q(y)][n]) and set(r[Q(y)][n]['reg'])==set(y5[n]['reg']) for y in range(1830,1851))
        K=[n for n in k5 if fix(n)]; NEW=[n for n in k5 if n not in K]
        for nm,L in(('K',K),('A',k5)):
            G5[z,nm,'n'].append(len(L)); G5[z,nm,'s'].append(med(V(y5[n])[0] for n in L) if L else float('nan')); G5[z,nm,'u'].append(st.mean(V(y5[n])[3] for n in L) if L else float('nan'))
        newn[z]+=[(s,n,*(round(x,3) for x in V(y5[n]))) for n in NEW]
    first={n for n,e in a.get(Q(1783),{}).items() if one(e)}; home={next(iter(e['reg'])):n for n,e in a.get(Q(1783),{}).items() if one(e)}   # 開幕の州→国
    for y in YS:
        q=Q(y)
        if q not in a or q not in b: continue
        oa=[e for e in a[q].values() if one(e)]; ob=[e for e in b[q].values() if one(e)]; t=acc[y]
        cnt[y].append((len(oa),len(ob)))
        if ob and oa:
            t['s0'].append(med(V(e)[0] for e in oa)); t['s1'].append(med(V(e)[0] for e in ob)); t['u0'].append(st.mean(V(e)[3] for e in oa)); t['u1'].append(st.mean(V(e)[3] for e in ob))
        both=[n for n in a[q] if n in b[q] and one(a[q][n]) and one(b[q][n]) and set(a[q][n]['reg'])==set(b[q][n]['reg'])]
        if both:
            t['d'].append(med(b[q][n]['dl']/a[q][n]['dl'] for n in both if a[q][n]['dl']>0)); rv=[b[q][n]['rev']/a[q][n]['rev'] for n in both if a[q][n]['rev']>0]
            if rv: t['rev'].append(med(rv))
            li=[lb[q,n]-la[q,n] for n in both if (q,n) in la and (q,n) in lb]
            if li: t['lit'].append(med(li))
        def H(r):   # 開幕に 1 州の国の州：人口の和（持ち主を問わない）と、国が残る州の数（元の名の国がまだ持つか、持ち主がその州だけの国＝変名）
            pp=0.0; k=0
            for n,e in r[q].items():
                for g,v in e['rp'].items():
                    if g in home: pp+=v; k+=n==home[g] or one(e)
            return pp,k
        if home:
            (p0,k0),(p1,k1)=H(a),H(b); keep[y].append((k0,k1))
            if p0>0: flow[y,'開幕に1州の国の州','pop'].append(p1/p0-1)
        G={'清':lambda n:n=='清','8国':lambda n:n in N8,'開幕に1州の国':lambda n:n in first,'世界':lambda n:True}
        for g,f in G.items():
            for k in('gdp','pop'):
                x=sum(e[k] for n,e in a[q].items() if f(n)); z=sum(e[k] for n,e in b[q].items() if f(n))
                if x>0: flow[y,g,k].append(z/x-1); raw[y,g,k].append((x,z))
for z in('基線','腕'):
    for nm in('K','A'):
        print(f'1850 年の末 {z} 母集合 {nm}：国の数',*G5[z,nm,'n'],'｜国家の割合の中央',*(f'{x:.3f}' for x in G5[z,nm,'s']),'｜無統治の平均',*(f'{x:.4f}' for x in G5[z,nm,'u']))
    print(f'  {z} 別に数える国（直前の 20 年に 1 州になった・名が変わった）{len(newn[z])} 件',newn[z][:12])
w1,w2=med(G5['腕','K','s']),med(G5['腕','K','u']); full=all(n>0 for n in G5['腕','K','n'])
mark(full and w1>=.40,f'門 W1 1850 年の末・母集合 K・国家の割合の中央の種の中央 {w1:.4f}（0.40 以上）','W1')
mark(full and w2<=.02,f'門 W2 1850 年の末・母集合 K・無統治の平均の種の中央 {w2:.4f}（0.02 以下）','W2')
print(f'種 {S0}〜{S0+N-1}・最後の四半期 {last}')
if X and X!='数だけ':
    t=open(X,encoding='utf-8').read(); m=re.search(r'破綻（未完走）: (\d+)/(\d+)',t); w=re.search(r'異常総数: (\d+)',t)
    kd=re.findall(r'^異常の行 .*$',t,re.M); wn=int(w[1]) if w else -1; own=[l for l in kd if re.search(r'保存|NaN|∞|非有限|無限',l)]
    print('  報告の本文：',m and m[0],w and w[0],*kd[:5],sep='\n    ' if kd else ' ')
    okm=bool(m) and m[1]=='0' and int(m[2])==N   # 異常の行は無料の Linux の報告にだけ在る（設定が足す）。種類の行が足りなければ、種類の分からない異常も線 A に数える
    mark(okm and (wn==0 or (wn>0 and len(kd)>=wn and not own)),f'線 A 破綻 0・保存則と非有限の異常 0（異常総数 {wn}・種類の行 {len(kd)}・うち保存則と非有限 {len(own)}）','A')
    if wn>0 and len(kd)>=wn and not own: print('    異常は線 A の外の種類だけ＝中身を読む')
if not X: mark(False,'線 A 未読：報告の本文（5 つ目の引数）が無い＝破綻と異常を見ていない','A')
print(f'  ・ 線 B（合わせた木では記録だけ）最初の四半期に 2 州以上の国の支配の割合が違う州 {len(q0bad)}/{q0n} {q0bad[:3]}')
mark(badsum==0,f'線 D 4 区分の和が 1 でない行 {badsum}','D')
f=lambda v:f'{med(v):.3f}〔{min(v):.3f}..{max(v):.3f}〕' if v else '—'
P1={1800:(.38,.45),1825:(.43,.51),1850:(.44,.52),1912:(.45,.56)}; P2={1800:.03,1825:.01,1850:.005}; P3={1800:(1.07,1.15),1850:(1.13,1.25),1912:(1.15,1.27)}
for y in YS:
    t=acc[y]
    if not t['s1']: continue
    print(f'{y} 年の末　1 州の国の数 {med(c[0] for c in cnt[y])}→{med(c[1] for c in cnt[y])}・国家の割合の中央 {f(t["s0"])}→{f(t["s1"])}・無統治の平均 {f(t["u0"])}→{f(t["u1"])}・届きの比 {f(t["d"])}・税収の比 {f(t["rev"])}・識字の差 {f(t["lit"])}')
    if y in P1: mark(P1[y][0]<=med(t['s1'])<=P1[y][1],f'P1 {y} 国家の割合の中央 {med(t["s1"]):.3f}（{P1[y][0]}〜{P1[y][1]}）')
    if y in P2: mark(med(t['u1'])<=P2[y],f'P2 {y} 無統治の平均 {med(t["u1"]):.4f}（{P2[y]} 以下）')
    if y in P3: mark(P3[y][0]<=med(t['d'])<=P3[y][1],f'P3 {y} 税の届きの比 {med(t["d"]):.3f}（{P3[y][0]}〜{P3[y][1]}）')
z=still[1]/max(1,still[0]); mark(.08<=z<=.24,f'P4 1 州の隣り合う記録の組のうち不変の割合 {still0[1]/max(1,still0[0]):.3f}→{z:.3f}（0.08〜0.24）')
for (y,g,k),v in flow.items():
    if y not in(1825,1850,1912): continue
    m=st.mean(v); se=st.stdev(v)/math.sqrt(len(v)) if len(v)>1 else float('nan'); lim=.03 if k=='gdp' else .01
    own=g.startswith('開幕に1州の国'); hit=abs(m)>=lim and abs(m)>2*se
    print((f'  ★ 線 {"G" if own else "F"} 確かめ待ち ' if hit and JUDGE else '    ')+f'{y} {g} {"実質 GDP" if k=="gdp" else "人口"} {100*m:+.1f}% ±{100*se:.1f}（±{100*max(lim,2*se):.1f}% より小さい差は線に掛からない）')
for y in(1825,1850,1912):
    if not keep[y]: continue
    v=[j-i for i,j in keep[y]]; m=st.mean(v); se=st.stdev(v)/math.sqrt(len(v)) if len(v)>1 else float('nan')
    print(('  ★ 線 G 確かめ待ち ' if abs(m)>=1 and abs(m)>2*se and JUDGE else '    ')+f'{y} 開幕に1州の国のうち残る国 {st.mean(i for i,_ in keep[y]):.1f}→{st.mean(j for _,j in keep[y]):.1f}（差 {m:+.1f} ±{se:.1f}）')
print('種ごとの値（基線→腕・中央。総生産は実質・月）')
for (y,g,k),v in raw.items():
    if y in(1825,1850,1912): print(f'    {y} {g} {k} 中央 {med(x for x,_ in v):.0f}→{med(z for _,z in v):.0f}｜基線',*(f'{x:.0f}' for x,_ in v),'｜腕',*(f'{z:.0f}' for _,z in v))
for y in(1825,1850,1912): print(f'    {y} 残る国 種ごと 基線',*(i for i,_ in keep[y]),'｜腕',*(j for _,j in keep[y]))
print('終わり：','赤 '+'・'.join(RED) if RED else '門と止める線の破れ 0'); sys.exit(1 if RED and JUDGE else 0)
