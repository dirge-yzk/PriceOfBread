# (2283) c355il の世界の予言の読み手（事前登録 [4] の表・記録だけ＝門を持たない）
# python -I -X utf8 read_il_world.py <生> <種の始> <種の終>     腕と基線で 1 回ずつ回して並べる（無い表の行は〈表なし〉）
#   港の無い国＝その年の末に、沿岸の札（landmass.json の state・colony の coastal）を持つ州が 1 つも無い国
import csv,sys,os,json,collections,statistics as st
root,s0,s1=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); SEEDS=range(s0,s1+1); Y=(1820,1850,1900,1940)
N8=('イギリス','フランス','プロイセン','オーストリア','ロシア','アメリカ','日本')
W=('中央メキシコ','ヌエバ・エスパーニャ銀地帯','ヌエバ・グラナダ')
PORT={p['name'] for p in json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../../PriceOfBread.SimCore/landmass.json'),encoding='utf-8-sig')) if p['kind'] in('state','colony') and p['coastal']}
def f(x):
    try: return float(x)
    except (TypeError,ValueError): return 0.0
def rows(t,s):
    p=f'{root}/{t}_s{s}.tsv'
    if not os.path.exists(p): return None
    return csv.reader(open(p,encoding='utf-8-sig'),delimiter='\t',quoting=csv.QUOTE_NONE)
C=collections.OrderedDict()
def put(k,v): C.setdefault(k,[]).append(v)
for s in SEEDS:
    own=collections.defaultdict(lambda:collections.defaultdict(bool)); it=rows('region',s); h=next(it); iy,iq,ir,inn,ip,iff=(h.index(k) for k in('year','quarter','region','nation','populationK','foodFillShare'))
    low=collections.Counter()
    for a in it:
        if int(a[iq])%4!=3: continue
        y=int(a[iy]); own[y][a[inn]]|=a[ir] in PORT; low[y]+=f(a[iff])<0.9
        if a[ir] in W and y==1900: put(f'人口 1900 年（千人） {a[ir]}',f(a[ip]))
    for y in Y: put(f'食の充足 0.9 未満の州の数 {y} 年',low[y])
    it=rows('portch',s); used=collections.defaultdict(collections.Counter)
    if it is None: put('港の表 portch','表なし'); it=iter([['region','portUsed']])
    h=next(it); ur,ig=h.index('portUsed'),h.index('region')
    for a in it:
        if a[ig] in('トリノ','ノヴァーラ'): used[a[ig]][a[ur]]+=1
    for r in('トリノ','ノヴァーラ'): put(f'使う港（年の数） {r}',dict(used[r].most_common(3)))
    it=rows('disc',s); h=next(it); k,iy,inn,rw,rp,co=(h.index(x) for x in('kind','year','nation','row','replaced','cost')); T=collections.defaultdict(dict); E={}
    for a in it:
        if a[rw]!='機関車': continue
        if a[k]=='T': T[int(a[iy])][a[inn]]=(f(a[rp]),f(a[co]) if a[co] else -1.0)
        elif a[k]=='E': E.setdefault(a[inn],int(a[iy]))
    no={y:[n for n,v in T[y].items() if not v[1]>=0] for y in(1800,1840)}; inland=lambda y,n: n in own[y] and not own[y][n]
    put('機関車の費用が立たない国 1800 年',len(no[1800])); put('  うち港の無い国',sum(inland(1800,n) for n in no[1800])); put('  国の数 1800 年',len(T[1800]))
    late=[n for n in no[1840] if T[1840][n][0]>1.0001]
    put('1840 年に費用が立たず陸の運賃が 1 を超えた国',len(late)); put('  うち後に解禁した国',sum(n in E for n in late))
    il=[n for n in T[1840] if inland(1840,n)]; ie=[E[n] for n in il if n in E]
    put('1840 年末に港の無い国',len(il)); put('  うち解禁した国（1950 年まで）',len(ie)); put('  その最初の年',min(ie,default='無し'))
    put('全ての国の機関車の最初の年',min(E.values(),default='無し')); put('解禁した国の数',len(E))
    it=rows('trroute',s)
    if it is None: put('取引の表 trroute','表なし')
    else:
        h=next(it); iy,sr,br,sn,bn,v,fr=(h.index(x) for x in('year','sellerRegion','buyerRegion','sellerNation','buyerNation','valueGoldPerYear','freightGoldPerYear')); acc=collections.defaultdict(lambda:[0.0,0.0]); cross=collections.Counter()
        for a in it:
            y=int(a[iy])
            if y not in Y: continue
            x,z=f(a[v]),f(a[fr])
            if a[sn]!=a[bn]: cross[y]+=x
            for r in {a[sr],a[br]}:
                if r in W: acc[r,y][0]+=x; acc[r,y][1]+=z
        for y in Y:
            put(f'国をまたぐ取引の額 {y} 年',cross[y])
            for r in W: put(f'取引の額 {r} {y} 年',acc[r,y][0])
            for r in W:
                if acc[r,y][0]>0: put(f'運賃÷額 {r} {y} 年',acc[r,y][1]/acc[r,y][0])
    it=rows('nation',s); h=next(it); iy,iq,inn,iw,ig=(h.index(x) for x in('year','quarter','nation','atWarMonths','realGdpPerYear')); war=collections.Counter(); m=collections.Counter(); g=collections.Counter(); n=collections.Counter()
    for a in it:
        y=int(a[iy]); q=int(a[iq]); w='清' if a[inn]=='清' else '8 国' if a[inn] in N8 or a[inn].startswith('オスマン') else '他'
        war[w]+=f(a[iw]); m[w]+=3
        if q%4==3 and y in Y:
            n[y]+=1; g[w,y]+=f(a[ig])
            if a[inn]=='イギリス': g['イギリス',y]+=f(a[ig])
    for y in Y:
        put(f'国の数 {y} 年',n[y])
        for w in('清','8 国','イギリス'): put(f'実質の産出 {w} {y} 年',g[w,y])
    for w in('清','8 国'): put(f'戦争の月の割合 {w}',war[w]/max(1,m[w]))
print('生',root,'種',s0,'〜',s1)
for k,v in C.items():
    num=[x for x in v if isinstance(x,(int,float))]
    if num: print(f'{k}｜中央 {st.median(num):.4g}（{min(num):.4g}〜{max(num):.4g}）｜0 でない種 {sum(x!=0 for x in num)}/{len(v)}｜種ごと',' '.join(f'{x:.4g}' if isinstance(x,float) else str(x) for x in v))
    else: print(f'{k}｜',' ／ '.join(map(str,v)))
