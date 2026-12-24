import math,collections
B='D:/PoB_work/keep_2246/base_ins/'; A='D:/PoB_work/c348al_work/short/ins/'
def q(x):
    try: v=float(x)
    except ValueError: return 0.0
    return v if math.isfinite(v) else 0.0
for n,d,s in [('基1',B,1),('基2',B,2),('腕1',A,1),('腕2',A,2)]:
    z=collections.defaultdict(lambda:collections.defaultdict(float))
    with open(f'{d}class_s{s}.tsv',encoding='utf-8') as f:
        h=f.readline().rstrip('\n').split('\t'); I=[h.index(c) for c in('time','year','className','sizeK','earnedPerMonth')]
        for l in f:
            v=l.rstrip('\n').split('\t')
            if int(v[I[1]])>1786: break
            z[v[I[0]]][v[I[2]]]+=q(v[I[3]]); z[v[I[0]]]['e'+v[I[2]]]+=q(v[I[4]])
    for t in list(z)[:12]: print(n,t,' '.join(f"{c}{z[t][c]:.5g}({z[t]['e'+c]/max(z[t][c],1e-9):.3f})" for c in('官僚','医者','教師','技師','農民','工場労働者','職人','使用人')))
