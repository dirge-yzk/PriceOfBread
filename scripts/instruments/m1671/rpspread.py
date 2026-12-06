# (1671) 合流：rp の P1 の外れの中身を読む（記録）。国×四半期で州の物価 regionPriceLevel が多数と違う州が、前の四半期に別の国の州だったか・行が無かったかを数える。python -I -X utf8 rpspread.py <生> <種 1,2,…>
import sys, collections
d=sys.argv[1]; seeds=[int(x) for x in sys.argv[2].split(',')]
tot=moved=grp=0; ex=[]; kinds=collections.Counter(); nsp=collections.Counter()
for sd in seeds:
    L=open(f'{d}/cearn_s{sd}.tsv','rb').read().decode('utf-8').splitlines()
    h=L[0].split('\t'); ix={n:i for i,n in enumerate(h)}
    byq=collections.defaultdict(lambda: collections.defaultdict(list)); owner={}
    rows=[l.split('\t') for l in L[1:] if l]
    for a in rows:
        byq[a[ix['quarter']]][a[ix['nation']]].append(a)
    prev={}
    for qk in sorted(byq, key=int):
        cur={}
        for n,g in byq[qk].items():
            g2=[a for a in g if float(a[ix['popK']])>0]
            for a in g: cur[a[ix['region']]]=n
            if len(g2)<2: continue
            vals=collections.Counter(a[ix['regionPriceLevel']] for a in g2)
            if len(vals)>1:
                grp+=1; nsp[n]+=1
                maj=vals.most_common(1)[0][0]
                for a in g2:
                    if a[ix['regionPriceLevel']]!=maj:
                        tot+=1; r=a[ix['region']]
                        po=prev.get(r)
                        if po is not None and po!=n: moved+=1; kinds['前の四半期は別の国']+=1
                        elif po is None: kinds['前の四半期に行が無い']+=1
                        else:
                            kinds['同じ国のまま']+=1
                            if len(ex)<6: ex.append((sd,qk,n,r,a[ix['tier']],a[ix['regionPriceLevel']],maj))
        prev=cur
print('spread groups',grp,'minority rows',tot,dict(kinds)); print(nsp.most_common(8)); print(ex)
