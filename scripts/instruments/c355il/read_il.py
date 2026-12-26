# (2283) c355il の門と止める線の読み手（計器の表だけを読む・エンジンの関数を呼ばない）
# python -I -X utf8 read_il.py <腕の生> <基線の生> <種の始> <種の終> [gate]
#   gate＝W1 が破れる・外国の港を借りる州の年が 0・表が読めない、のどれかで終了 1。
#   止1・止3・止4 は世界の数＝破れても終了 0 で、最後に〈記録の先頭へ書く〉と印字する（事前登録 [8]）。止1 と 止4 は〈種 1〜10 の M〉だけを数え、11〜20 は並べるだけ
import sys,csv,collections,statistics as st
A,B,s0,s1=sys.argv[1],sys.argv[2],int(sys.argv[3]),int(sys.argv[4]); GATE='gate' in sys.argv[5:]; M=s1<=10
SEEDS=range(s0,s1+1); Y=(1820,1850,1900,1940); W=('中央メキシコ','ヌエバ・エスパーニャ銀地帯','ヌエバ・グラナダ')
bad=[]; top=[]
def head(fh): return {k:i for i,k in enumerate(fh.readline().rstrip('\n').split('\t'))}
def region(root,s):
    o={}; span=[0,0]
    with open(f'{root}/region_s{s}.tsv',encoding='utf-8-sig') as fh:
        h=head(fh); iy,iq,ir,inn,ip,iff=(h[k] for k in('year','quarter','region','nation','populationK','foodFillShare'))
        for l in fh:
            a=l.rstrip('\n').split('\t'); y=int(a[iy]); low=float(a[iff] or 0)<0.9
            if 1803<=y<=1822: span[0]+=low; span[1]+=1
            if int(a[iq])%4==3: o[y,a[ir]]=(a[inn],low,float(a[ip]))
    return o,span
def firsts(root,s):
    E={}
    with open(f'{root}/disc_s{s}.tsv',encoding='utf-8-sig') as fh:
        h=head(fh)
        for l in fh:
            a=l.rstrip('\n').split('\t')
            if a[h['row']]=='機関車' and a[h['kind']]=='E': E.setdefault(a[h['nation']],int(a[h['year']]))
    return E
low={'腕':collections.defaultdict(list),'基線':collections.defaultdict(list)}; span={'腕':[],'基線':[]}
w1=0; rows=0; here=collections.Counter(); brk2=0; brk3=[]; fa=[]; fb=[]; T=[0,0,0]; P=[0.0,0.0]; per=collections.defaultdict(lambda:[0,0,0])
for s in SEEDS:
    ra,sa=region(A,s); rb,sb=region(B,s)
    for k,r,sp in(('腕',ra,sa),('基線',rb,sb)):
        for y in Y: low[k][y].append(sum(v[1] for (yy,_),v in r.items() if yy==y))
        span[k].append(100*sp[0]/max(1,sp[1]))
    t=[0,0,0]; km=[]
    for w in W: here[w]+=any(k[1]==w for k in ra)
    for r in csv.DictReader(open(f'{A}/portch_s{s}.tsv',encoding='utf-8-sig'),delimiter='\t'):
        rows+=1; y=int(r['year']); k=(y,r['region']); w1+=r['region'] in W; p=ra.get((y,r['portUsed']))
        if p is None or p[0]==r['nation']: continue      # 自国の港
        km.append(float(r['landKmNew'])); brk2+=float(r['landKmNew'])>float(r['gcKm'])
        if k not in ra or k not in rb: continue
        t[0]+=1; t[1]+=ra[k][1]; t[2]+=rb[k][1]; P[0]+=ra[k][2]; P[1]+=rb[k][2]
        e=per[r['region']]; e[0]+=1; e[1]+=ra[k][1]; e[2]+=rb[k][1]
    for i in range(3): T[i]+=t[i]
    ea,eb=firsts(A,s),firsts(B,s); ma,mb=min(ea.values(),default=9999),min(eb.values(),default=9999); fa.append(ma); fb.append(mb)
    if ma<1843: brk3.append(s)
    print(f'種 {s}｜外国の港を借りる州の年 {len(km)}（陸の距離の平均 {st.mean(km) if km else 0:.0f} km）・食 0.9 未満 腕 {t[1]} 基線 {t[2]}（{t[0]} 州の年）｜機関車の最初の年 腕 {ma} 基線 {mb}・開いた国 {len(ea)}・{len(eb)}｜国の数 1820・1900 腕 {[len({v[0] for (yy,_),v in ra.items() if yy==y}) for y in(1820,1900)]} 基線 {[len({v[0] for (yy,_),v in rb.items() if yy==y}) for y in(1820,1900)]}',flush=True)
if rows==0: bad.append('portch の行が 0')
print('W1（狙いの量）3 州が portch_s に出る行',w1,'＝',('通る' if w1==0 else '★破れ'))
if w1: bad.append('W1')
print('  3 州が region_s に在る種の数（配線の確かめの前提・取引の額は read_il_world.py）',dict(here),'／',len(SEEDS))
if any(here[w]==0 for w in W): bad.append('W1 の州がどの種にも無い（空読み）')
over=0
for y in Y:
    a,b=st.median(low['腕'][y]),st.median(low['基線'][y]); o=a>1.5*b; over+=o
    print(f'止1 {y} 年末の食 0.9 未満の州の数 腕 {a} 基線 {b}（線 {1.5*b}）{"★超え" if o else ""} 種ごと 腕 {low["腕"][y]} 基線 {low["基線"][y]}')
print('止1 超えた年',over,'＝',('★破れ' if over>=2 else '通る'),'' if M else '（記録だけ）')
if over>=2 and M: top.append('止1')
print('記録（旧の止2）借りる港への陸の距離が、自国の港への大圏の距離より長い行',brk2,'＝配線は陸で届く自国の港とは陸路の距離で比べるので、0 でなくても誤りと読まない')
print('止3 字のまま：1843 年より前に開く種',brk3,f'／取り直した線：基線の同じ 10 種の最初の年 {min(fb)} より前に開く種',[s for s,m in zip(SEEDS,fa) if m<min(fb)])
if any(m<min(fb) for m in fa): top.append('止3（取り直した線）')
if brk3: top.append('止3（字のまま・基線でも全ての種で破れる）')
qa,qb=100*T[1]/max(1,T[0]),100*T[2]/max(1,T[0]); o4=qa>1.5*qb and qa-qb>2
print(f'止4 借りた州の年 {T[0]} 食 0.9 未満の割合 腕 {qa:.2f}% 基線 {qb:.2f}%＝',('★破れ' if o4 else '通る'),'' if M else '（記録だけ）',f'人口の和の比 {P[0]/max(1e-9,P[1]):.3f}')
if o4 and M: top.append('止4')
print('  止4 の〈借りた州の年〉は候補の 1 つ目を数えた物（港の持ち主と交戦中で実際は借りていない年も入る）。効きが無い時に破れる割合は 0.8〜1.5%（反証役の紙・事前登録 [8]）')
if T[0]==0: bad.append('外国の港を借りる州の年が 0（止4 が空読み）')
print('  州ごと（州の年・腕・基線）',{k:v for k,v in sorted(per.items(),key=lambda x:-x[1][0])[:12]})
print('記録 1803〜1822 年の食 0.9 未満の割合% 腕',[round(x,2) for x in span['腕']],'基線',[round(x,2) for x in span['基線']])
print('記録の先頭へ書く（世界の数・採否は動かさない）:','・'.join(top) if top else '無し')
print('判定:',('★'+'・'.join(bad)) if bad else '通る')
sys.exit(1 if GATE and bad else 0)
