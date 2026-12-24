import math,collections
B='D:/PoB_work/keep_2246/base_ins/'; A='D:/PoB_work/c348al_work/short/ins/'
def rows(d,t,s,cols,ys):
    with open(f'{d}{t}_s{s}.tsv',encoding='utf-8') as f:
        h=f.readline().rstrip('\n').split('\t'); ix=[h.index(c) for c in cols]; iy=h.index('year')
        for l in f:
            v=l.rstrip('\n').split('\t'); y=int(v[iy])
            if y>max(ys): break
            if y in ys: yield [v[i] for i in ix]
def q(x):
    try: v=float(x)
    except ValueError: return 0.0
    return v if math.isfinite(v) else 0.0
runs=[(f'基{s}',B,s) for s in range(1,6)]+[('腕1',A,1),('腕2',A,2)]
for g in ('行政','医療','教育','紙'):
  for y in (1784,1790,1800):
    out=[]
    for n,d,s in runs:
        c=o=w=pf=inf=mc=lr=0;k=0
        for gg,cap,ou,mcc,pr,fi in rows(d,'prodcap',s,('good','capacity','output','marginalCost','profitFactor','lastInputFill'),(y,)):
            if gg!=g: continue
            cap=q(cap); c+=cap;o+=q(ou);pf+=cap*q(pr);inf+=cap*q(fi);mc+=cap*q(mcc);k+=1
        out.append(f'{n} 能{c:.4g} 産{o:.4g} 利{pf/c if c else 0:.3f} 投{inf/c if c else 0:.3f} 費{mc/c if c else 0:.3f} 行{k}')
    print(g,y,' | '.join(out))
for y in (1784,1790,1800):
    out=[]
    for n,d,s in runs:
        z=collections.defaultdict(float);e=collections.defaultdict(float)
        for c,sz,er in rows(d,'class',s,('className','sizeK','earnedPerMonth'),(y,)): z[c]+=q(sz)/4; e[c]+=q(er)/4
        out.append(f'{n} '+' '.join(f'{c}{z[c]:.5g}({e[c]/z[c]:.3f})' for c in ('官僚','医者','教師','農民','工場労働者')))
    print('人（千人・1人の月の稼ぎ）',y,' | '.join(out))
