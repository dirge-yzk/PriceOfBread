# 国の無い土地の侵略の門（設計 D:/PoB_work/spare_1205/root1227_emptyland3.md 3 章・W1〜W4 の字は root1226_emptyland.md 版 4 の V5）：python -I -X utf8 emptyland2.py <生> <種の起点> [種の数] [v0｜count]
#   末尾の count ＝v0 の腕を回す前に、線なしの木の表で〈読める見込みが在るか〉を数えるだけ（門は読まない・land の列は要らない）。
#   末尾の v0 ＝損得の条件だけを外した腕（枝 fx/emptyland3_v0・種 1〜10 と 11〜20・348 四半期＝1783〜1870 年）の生。止める門は、本物の腕が W1〜W4、v0 の腕が W5′ と W4′。ほかは記録だけ（W5 は本物の腕でも記録）。
#   W5′＝見込みの正負が、5 年後の実の得の土地と損の土地を分けるか：J＝（実が得の行のうち見込みが正の割り）＋（実が損の行のうち見込みが正でない割り）−1 が 0.5 以上。いつも取る・いつも断る・でたらめは 0、完全なら 1。得と損の行の片方でも 20 に届かなければ〈読めない〉。
#   W4′＝同じ行で、W4 と同じ線（見込み÷実の中央が 税 0.70〜1.30・船 0.60〜1.40）。
#   読む物は invade_s と warentry_s だけ（S11 も書く）。門の字と幅は走りの前に事前登録で固定する（狭めた形は m2317_20261227_prereg_el.txt の [13]・今の木では m2331_20261227_prereg_el.txt）。終わりの符号 0＝止める門が全部通った・1＝どれかの門が破れた（列の無い表も破れ）・2＝破れは無いが〈読めない〉門が在る（count では、読めない腕）。
import csv,sys,collections as C,statistics as st
F=lambda v:float(v) if v not in('','nan','-',None) else float('nan')
NEED=[f'land{k}' for k in('TaxPerMonth','ShipPerMonth','ShipBurdenIndex','EngineNetPerMonth','ShipBurdenAddedIndex','Count','ShipBurdenAddedLandCount')]+[f'land{y}y{k}' for y in(5,20) for k in('HeldCount','TaxPerMonth','MonopolyPerMonth','AdminPerMonth','ShipPerMonth','PublicPerMonth','BuildPerMonth','StateFactoryPerMonth','ArmyPerMonth')]
BROKEN=[];UNREAD=[]
STOP=set()   # この腕で止める門（ほかは記録）
def verdict(g,t,*x):
    if g not in STOP: print(g,'記録:',t,*x);return
    print(g,'判定:',t,*x)
    if t=='破れた': BROKEN.append(g)
    if t.startswith('読めない'): UNREAD.append(g)
EI=('Tax','Ship')   # 見込みの項
def count(d,b,n):   # 5 年後の 1 年が 1870 年までに終わる取り（1864 年まで）の屈服の数＝W5′ の〈得 20・損 20〉の和 40 の上の端
    t,p=C.Counter(),C.Counter()
    for s in range(b,b+n):
        for r in csv.DictReader(open(f'{d}/invade_s{s}.tsv',encoding='utf-8-sig'),delimiter='\t'):
            if r['targetIsNation']=='0' and r['submitted']=='1' and int(r['year'])<=1864: t[r['invader']]+=1;p[s]+=1
    k=sum(t.values());print(f'国の無い標的の屈服（1864 年まで）{k} 行',t.most_common(),'種ごと',[p[s] for s in range(b,b+n)],'・v0 の腕の W5′ は','読めない（40 行未満＝得 20 と損 20 に届きようが無い）' if k<40 else '読める見込みが在る（損が 20 行在るかは別）');return 2 if k<40 else 0
def main():
    if sys.argv[-1]=='count': return count(sys.argv[1],int(sys.argv[2]),int(sys.argv[3]) if len(sys.argv)>4 else 10)
    v0=sys.argv[-1]=='v0';arg=sys.argv[1:-1] if v0 else sys.argv[1:];STOP.update(("W5′","W4′") if v0 else ('W1','W2','W3','W4'))
    d,b=arg[0],int(arg[1]);n=int(arg[2]) if len(arg)>2 else 10;rows=[];state=C.Counter();cap={};opened=[];tried=set()
    for s in range(b,b+n):
        lack=[k for k in NEED if k not in open(f'{d}/invade_s{s}.tsv',encoding='utf-8-sig').readline().rstrip('\r\n').split('\t')]
        if lack: print(f'種 {s} の invade_s に列が無い {len(lack)} 本',*lack[:4]);[verdict(g,'破れた') for g in sorted(STOP)];return 1
        for r in csv.DictReader(open(f'{d}/invade_s{s}.tsv',encoding='utf-8-sig'),delimiter='\t'):
            tried.add((s,r['invader'],r['q']))
            if r['targetIsNation']!='0': state[r['invader']]+=1
            else: rows.append((s,r))
        for r in csv.DictReader(open(f'{d}/warentry_s{s}.tsv',encoding='utf-8-sig'),delimiter='\t'): cap[s,r['nation'],r['quarter']]=F(r['r_maxDep'])>0;F(r['r_ok'])>0 and opened.append((s,r['nation'],r['quarter']))
    sub=[x for x in rows if x[1]['submitted']=='1']
    # W1 船の負担の式：母集合＝屈服し、取った後の最初の月の歩の時に標的の土地の全部を持っていた行
    seen=[x for x in sub if F(x[1]['landShipBurdenAddedLandCount'])==F(x[1]['landCount'])>0];out=len(sub)-len(seen)
    bad=[];rat=[]
    for s,r in seen:
        p,a=F(r['landShipBurdenIndex']),F(r['landShipBurdenAddedIndex']);rat.append(a/p if p>0 else 1.0 if a==0 else float('inf'))
        if not 0.9*p<=a<=1.1*p: bad.append((s,r['year'],r['invader'],r['target'],p,a))
    print(f'W1 屈服 {len(sub)} 行・母集合 {len(seen)} 行・除いた行 {out}（取った直後に土地が渡った・試合の終わり）・外れ {len(bad)} 行'+(f'・比 {min(rat):.4f}〜{max(rat):.4f}' if rat else ''))
    for x in bad: print('  外れ',*x)
    verdict('W1','読めない（母集合 0）' if not sub else '通った' if seen and not bad and out<=0.05*len(sub) else '破れた')
    neg=[]   # 本体の見込みの損得が正で、計器が自分で組んだ〈税−船〉と合う（大きさの和の 1e-5 倍＝表の桁まで）
    for s,r in rows:
        v=[F(r[f'land{k}PerMonth']) for k in EI];u=F(r['landEngineNetPerMonth'])
        if not(u>0 and abs(v[0]-v[1]-u)<=1e-5*sum(map(abs,v))): neg.append((s,r['year'],r['invader'],r['target'],*('%.4g'%x for x in(*v,u))))
    print(f'W2 国の無い標的 {len(rows)} 行・本体の見込みが正でないか計器と合わない {len(neg)} 行');[print('  外れ',*x) for x in neg[:20]]
    verdict('W2','読めない（母集合 0）' if not rows else '破れた' if neg else '通った')
    for y in(5,20):
        q=[x for x in sub if F(x[1][f'land{y}yHeldCount'])==F(x[1]['landCount'])>0]
        if not q:
            print(f'{y} 年後 読める行が無い')
            if y==5: [verdict(g,'読めない（母集合 0）') for g in(("W5′","W4′") if v0 else ('W3','W4'))]
            continue
        v=lambda r,k:F(r[f'land{y}y{k}PerMonth'])
        net=lambda r:v(r,'Tax')+v(r,'Monopoly')-v(r,'Admin')-v(r,'Public')-v(r,'Ship')   # 社会保障・兵の給与・工事の材料・国営工場の損益は入れない（訳は設計 V0）
        full=[x for x in q if not net(x[1])-v(x[1],'Army')-v(x[1],'Build')-v(x[1],'StateFactory')>0]
        loss=[x for x in q if not net(x[1])>0]
        nogo=[x for x in loss if not v(x[1],'Tax')>v(x[1],'Ship')];army=[x for x in q if not net(x[1])-v(x[1],'Army')>0]
        print(f'{y} 年後 読める行 {len(q)}/{len(sub)}（1 年の間、土地の全部を持っていた行）・実の損得（税＋専売−行政−ほかの払い−船）が正でない {len(loss)} 行（{100*len(loss)/len(q):.0f}%）・その内 税が船に負ける {len(nogo)} 行・記録：土地の兵の給与まで引くと {len(army)} 行・さらに工事の材料・国営工場の損益まで入れると {len(full)} 行')
        e=[(F(r['landTaxPerMonth'])-F(r['landShipPerMonth']))/net(r) if net(r)>0 else float('inf') for _,r in q];z=sum(.5<=x<=2 for x in e)/len(e)   # 実が正でない行は無限大＝外れに数える
        print(f'{y} 年後 見込みの損得が実の 0.5〜2 倍に入る行の割り {z:.0%}・比の中央 {st.median(e):.2f}')
        if y==5: verdict('W3','読めない（20 行未満）' if len(q)<20 else '通った' if len(loss)<=.15*len(q) else '破れた');verdict('W5','読めない（20 行未満）' if len(q)<20 else '通った' if z>=.5 else '破れた')
        if y==5: t,h=[st.median(F(r[f'land{k}PerMonth'])/v(r,k) if v(r,k)>0 else 1.0 if F(r[f'land{k}PerMonth'])<=0 else float('inf') for _,r in q) for k in('Tax','Ship')];verdict("W4′" if v0 else 'W4','読めない（20 行未満）' if len(q)<20 else '通った' if .7<=t<=1.3 and .6<=h<=1.4 else '破れた',f'税 {t:.2f}・船 {h:.2f}')
        if y==5:   # W5′：数え方は本物の腕でも印字する（取った土地しか無い＝見込みが正でない行は 0 なので、読むのは v0 の腕だけ）
            go=lambda r:F(r['landEngineNetPerMonth'])>0;J=lambda m:(sum(net(r)>0 and go(r) for _,r in m),sum(net(r)>0 for _,r in m),sum(not net(r)>0 and not go(r) for _,r in m),sum(not net(r)>0 for _,r in m))
            a,g1,e0,l1=J(q);j=a/g1+e0/l1-1 if g1 and l1 else float('nan')
            print(f'W5′ 実が得 {g1} 行のうち見込みが正 {a}・実が損 {l1} 行のうち見込みが正でない {e0}・J {j:.2f}・清だけ {J([x for x in q if x[1]["invader"]=="清"])}・清のほか {J([x for x in q if x[1]["invader"]!="清"])}（得の当たり・得・損の当たり・損）')
            verdict("W5′",'読めない（得か損の行が 20 未満）' if min(g1,l1)<20 else '通った' if j>=.5 else '破れた',f'J {j:.2f}')
        # 国をまたぐ和は通貨が違う＝全ての国の行は、行の中の比の中央値だけを出す
        for lab in['（全ての国）']+[k for k,_ in C.Counter(r['invader'] for _,r in q).most_common()]:
            m=[r for _,r in q if lab=='（全ての国）' or r['invader']==lab];g=lambda r,k:F(r[f'land{y}y{k}PerMonth']);o=[lab,len(m),f"損 {sum(not net(r)>0 for r in m)}"]
            for k in EI:
                e,a=[F(r[f'land{k}PerMonth']) for r in m],[g(r,k) for r in m]
                o.append(f'{k} 見込み÷実の中央 {st.median(x/z if z>0 else 1.0 if x<=0 else float("inf") for x,z in zip(e,a)):.2f}')
            tax=[g(r,'Tax') for r in m]
            o.append(f"見込みに無い項 専売÷税の中央 {st.median(g(r,'Monopoly')/t if t>0 else 0 for r,t in zip(m,tax)):.2f}・払った行政÷税の中央 {st.median(g(r,'Admin')/t if t>0 else 0 for r,t in zip(m,tax)):.2f}"+''.join(f"・{n}÷税の中央 {st.median(g(r,k)/t if t>0 else 0 for r,t in zip(m,tax)):.2f}" for k,n in(('Public','ほかの払い'),('Army','兵の給与'),('Build','工事の材料'),('StateFactory','国営工場の損'))))
            o.append(f"兵の給与÷税の最大 {max((g(r,'Army')/t if t>0 else float('inf')) for r,t in zip(m,tax)):.2f}・税を超える {sum(g(r,'Army')>t for r,t in zip(m,tax))} 行・船の見込み÷実が 0.6 未満 {sum(F(r['landShipPerMonth'])<.6*g(r,'Ship') for r in m)} 行")
            print('  ',*o,sep=' ｜ ')
    for lab,y1 in(('1850 年まで',1850),('全期間',9999)):
        k=C.Counter(r['invader'] for _,r in rows if int(r['year'])<=y1);u=C.Counter(r['invader'] for _,r in sub if int(r['year'])<=y1)
        print(lab,'国の無い土地への侵略',sum(k.values()),'（うち屈服',sum(u.values()),'）',[(c,v,u[c]) for c,v in k.most_common()])
    w=[(s,r) for s,r in sub if cap.get((s,r['invader'],r['q']))];print('屈服のうち、同じ四半期に国のある標的が〈属国が上限〉で断られていた行',len(w),'/',len(sub),C.Counter(r['invader'] for _,r in w).most_common(6))
    print('国のある標的への侵略',sum(state.values()),state.most_common(6))
    for c in('清','マラータ同盟','フランス'): print(c,'種ごと（1850 年まで・仕掛け）',[sum(q==s and r['invader']==c and int(r['year'])<=1850 for q,r in rows) for s in range(b,b+n)])
    stop=[x for x in opened if x not in tried]   # 記録だけ（W6）：門が開いた標的が在るのに仕掛けが無い国四半期＝全ての候補を損得が断った（損得の条件の無い木では 0）
    print('式が断った国四半期（門が開いた標的が在り、仕掛けが無い）',len(stop),'/',len(opened),[(c,v,[sum(q==s and k==c for q,k,_ in stop) for s in range(b,b+n)]) for c,v in C.Counter(k for _,k,_ in stop).most_common()])
    print('読めない門',UNREAD or '無し');print('破れた門',BROKEN or '無し');return 1 if BROKEN else 2 if UNREAD else 0
if __name__=='__main__': sys.exit(main())
