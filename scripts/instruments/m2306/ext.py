# (2306) 採った木で S11 は回していない＝腕S11 の既定も m2301 の a11（基S11 と同じ数が出るのが正しい）。
import statistics as st,math,collections
W='D:/PoB_work/'
_a=__import__('sys').argv[1:]; M=_a[0] if _a else W+'keep_2306/base_ins'; S11=_a[1] if len(_a)>1 else W+'keep_2301/a11'
A=[('基M',W+'keep_2301/base_ins',range(1,11)),('腕M',M,range(1,11)),('基S11',W+'keep_2301/a11',range(11,21)),('腕S11',S11,range(11,21))]   # (2306) M と S11。基S11 は基線 m2301 の a11（M と同じ木）。引数 1＝M の生・2＝S11 の生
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
    try: low=collections.Counter(l.split('\t')[0] for l in open(W+f'm2306_work/low10_{nm.replace("基","基準").replace("S","S")}.txt',encoding='utf-8'))
    except Exception as e: low={}
    R[nm]=(ext,wars,[low.get(str(s),0) for s in S]); print(nm,'消えた国',ext,st.mean(ext),'戦争の行',st.mean(wars),'労働者1/10',R[nm][2],who.most_common(14))
for i,k in enumerate(('消えた国','戦争','労働者1/10')):
    b=R['基M'][i];a=R['腕M'][i];se=math.sqrt((st.variance(a)+st.variance(b))/10)
    print(k,f'{st.mean(b):.2f}→{st.mean(a):.2f} 差 {st.mean(a)-st.mean(b):+.2f} ± {2.10*se:.2f}（両側 5%・10 対 10）')
