# (2328) 基M＝keep_2330/base_ins・基S11＝keep_2330/a11（今の基線）。腕の 2 つの引数は必須で、基線と同じ道なら終了 2。
import statistics as st,math,collections
W='D:/PoB_work/'
def _need(a,base):   # (2328) 腕の 2 つの引数（M の生・S11 の生）は必須。無いか基線と同じ道なら終了 2（自分どうしの比べにしない）
    import sys
    n=[x.replace('\\','/').replace('D:/PoB_work/','').rstrip('/') for x in a[:2]]
    if len(n)<2 or any(x==b for x,b in zip(n,base)):
        print('使い方：<腕の M の生> <腕の S11 の生>（基線 keep_2330/base_ins・keep_2330/a11 と違う道を 2 つとも）',file=sys.stderr); sys.exit(2)
    return n
M,S11=[W+x for x in _need(__import__('sys').argv[1:],('keep_2330/base_ins','keep_2330/a11'))]
WORK=(__import__('sys').argv[3] if len(__import__('sys').argv)>3 else W+'m2330_work').rstrip('/')+'/'   # (2328) low10.py の出力先（引数 3・既定 D:/PoB_work/m2330_work）
A=[('基M',W+'keep_2330/base_ins',range(1,11)),('腕M',M,range(1,11)),('基S11',W+'keep_2330/a11',range(11,21)),('腕S11',S11,range(11,21))]   # 引数 1＝M の生・2＝S11 の生
R={}
for nm,d,S in A:
    ext=[];wars=[];who=collections.Counter()
    for s in S:
        seen={};lastq=0
        with open(f'{d}/nation_s{s}.tsv',encoding='utf-8-sig') as f:
            h=f.readline().rstrip('\n').split('\t');iq,iu,inn,iy=[h.index(c) for c in('quarter','nationUid','nation','year')]
            for l in f:
                c=l.split('\t',max(iq,iu,inn,iy)+1);q=int(c[iq]);seen[c[iu]]=(q,c[inn],int(c[iy]));lastq=max(lastq,q)
        g=[v for v in seen.values() if v[0]<lastq]; ext.append(len(g)); who.update(v[1] for v in g)
        with open(f'{d}/wars_s{s}.tsv',encoding='utf-8-sig') as f: wars.append(sum(1 for _ in f)-1)
    try: low=collections.Counter(l.split('\t')[0] for l in open(WORK+f'low10_{nm.replace("基","基準").replace("S","S")}.txt',encoding='utf-8'))
    except Exception as e: low={}
    R[nm]=(ext,wars,[low.get(str(s),0) for s in S]); print(nm,'消えた国',ext,st.mean(ext),'戦争の行',st.mean(wars),'労働者1/10',R[nm][2],who.most_common(14))
for i,k in enumerate(('消えた国','戦争','労働者1/10')):
    b=R['基M'][i];a=R['腕M'][i];se=math.sqrt((st.variance(a)+st.variance(b))/10)
    print(k,f'{st.mean(b):.2f}→{st.mean(a):.2f} 差 {st.mean(a)-st.mean(b):+.2f} ± {2.10*se:.2f}（両側 5%・10 対 10）')
