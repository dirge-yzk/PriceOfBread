# (2345) c368rc 税の鎖の試験の記録の行（dotnet test の出力の〈貯蓄の相対の差の和…〉）から、比・助走ごとの平均・種と助走の散らばりの分け前を出す。使い方：python -I -X utf8 clust.py <ログ>…
import re,sys,statistics as S
for t in sys.argv[1:]:
    b=open(t,encoding='utf-8',errors='replace').read()
    l=[x for x in b.split('\n') if '貯蓄の相対の差の和' in x]
    if not l: print(t,'なし'); continue
    v=[(int(a),float(g)) for a,g in re.findall(r'助走(\d+): 不満度の差の差 (\S+)',l[0])]
    g=[x for _,x in v]; n=len(g); se=S.stdev(g)/n**.5
    d={}
    for a,x in v: d.setdefault(a,[]).append(x)
    m={a:S.mean(x) for a,x in d.items()}
    out=f'{t} n={n} 平均{S.mean(g):.3e} 標準誤差{se:.3e} 比{S.mean(g)/se:.2f}'
    if all(len(x)>1 for x in d.values()):
        w=S.mean(S.variance(x) for x in d.values()); sb=S.stdev(m.values())/len(m)**.5
        out+=f' | 助走ごとの平均で数えた標準誤差{sb:.3e} 比{S.mean(m.values())/sb:.2f} | 助走の中(種の差)の標準偏差{w**.5:.2e} 種だけの標準誤差{(w/n)**.5:.2e} 助走の間の分け前{1-w/S.variance(g):.2f}'
        for q in range(3): 
            h=[x[q] for x in d.values()]; out+=f' 巡{q+1}:{S.mean(h)/(S.stdev(h)/len(h)**.5):.2f}'
    print(out); print('   ',{a:f'{x:.2e}' for a,x in m.items()})
