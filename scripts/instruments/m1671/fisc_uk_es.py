# (1671) 合流：反証役 rp の v2 の記録の読み。英と西の nation_s の interestAtLimitMonthsCount の和と revenueBaseMeanPerMonth の中央を腕と基準で並べる。python -I -X utf8 fisc_uk_es.py <腕の生> <基準の生> <種 1,2,…>
import sys
def run(d, seeds):
    out={}
    for n in ('イギリス','スペイン'):
        lim=0; rev=[]; 
        for sd in seeds:
            L=open(f'{d}/nation_s{sd}.tsv','rb').read().decode('utf-8').splitlines(); h=L[0].split('\t'); ix={k:i for i,k in enumerate(h)}
            for l in L[1:]:
                a=l.split('\t')
                if len(a)<len(h) or a[ix['nation']]!=n: continue
                try: lim+=float(a[ix['interestAtLimitMonthsCount']]); rev.append(float(a[ix['revenueBaseMeanPerMonth']]))
                except: pass
        rev.sort(); out[n]=(int(lim), rev[len(rev)//2] if rev else float('nan'))
    return out
for lab,d,s in (('arm',sys.argv[1],sys.argv[3]),('base',sys.argv[2],sys.argv[3])):
    print(lab, run(d,[int(x) for x in s.split(',')]))
