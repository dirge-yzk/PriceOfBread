"""(2248) c348sc 世界の数の読み手（記録だけ・門ではない）。
使い方：python -I -X utf8 read_sc.py <生のフォルダ> <種の始め> <種の終わり>
表：invfin（為替・call 1＝助走の初回の締め・call 2＝その次の四半期・call 20＝助走の終わり）・pinit・fiscal・flow・paysale2。S11 に invfin・pinit・flow は無い＝その値は空。
merchFromSales＝輸出の代金のうち商人の層が受けた額の和（清算の PaySales の行）。作り手が作らなかった在庫の分も含む＝国営の誤りの分の上界。"""
import collections as C, glob, math, os, re, statistics as st, sys
from concurrent.futures import ProcessPoolExecutor as P
B, S0, S1 = sys.argv[1].rstrip('/') + '/', int(sys.argv[2]), int(sys.argv[3])
fl = lambda x: float(x) if x not in ('', 'nan') else float('nan')
def rd(t, s, cols):
    p = f'{B}{t}_s{s}.tsv'
    if not os.path.exists(p): return
    with open(p, encoding='utf8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = [h.index(c) for c in cols]
        for l in f:
            v = l.rstrip('\n').split('\t'); yield [v[i] for i in ix]
CALLS = (2, 3, 5, 20, 21, 25, 41)
def go(s):
    o = {}; fx = C.defaultdict(dict)
    for k, na, e in rd('invfin', s, ['call', 'nation', 'fxRate']): fx[na][int(k)] = fl(e)
    for k in CALLS:
        v = [math.log(d[k]) for d in fx.values() if k in d]; o[f'平均ln為替_call{k}'] = round(st.mean(v), 6) if v else None
    b = [[d[k] for k in range(min(d), min(d) + 5) if k in d] for d in fx.values() if min(d) > 1]
    o['途中で現れた国'] = len(b) if fx else None
    v = [abs(math.log(x[1] / x[0])) for x in b if len(x) > 1]; o['現れた次の四半期の為替の動き'] = round(st.mean(v), 5) if v else None
    o['国営工場の収入'] = round(sum(fl(x) for x, in rd('fiscal', s, ['ledgerStateFactoryPerMonth'])))
    m = sum(fl(v[4]) for v in rd('flow', s, ['classId', 'kind', 'sourceFile', 'counterpartySide', 'amountPerMonth', 'sourceLine']) if v[0] == '10' and v[1] == 'giveIncome' and v[2] == 'BilateralMarket.cs' and v[5] == SALES)
    e = sum(fl(x) for x, in rd('paysale2', s, ['payExport']))
    o['merchFromSales'] = round(m) if fx else None; o['輸出の代金'] = round(e); o['商人の割合_%'] = round(100 * m / e, 5) if fx and e else None
    return s, o, {na: d.get(2) for na, d in fx.items()}
SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../PriceOfBread.SimCore/BilateralMarket.cs')
SALES = str(next(i for i, l in enumerate(open(SRC, encoding='utf-8-sig'), 1) if 'PaySales((null, null), rS, g,' in l))   # 清算の払いの行＝flow_s の鍵（この木の行。生と木が違う時は読めない）
if __name__ == '__main__':
    with P(5) as p: R = list(p.map(go, range(S0, S1 + 1)))
    ks = list(R[0][1]); print('種\t' + '\t'.join(ks))
    for s, o, _ in R: print(s, *['' if o[k] is None else o[k] for k in ks], sep='\t')
    for k in ks:
        v = [o[k] for _, o, _ in R if o[k] is not None]
        if len(v) > 2: print(f'# {k}\t種の数 {len(v)}\t平均 {st.mean(v):.6g}\t標準偏差 {st.stdev(v):.4g}\t見分けられる最小の変化（同じ数の組） {(2.878 if len(v) < 6 else 2.9628) * st.stdev(v) * math.sqrt(2 / len(v)):.4g}')
    a = R[0][2]
    if a:
        d = [abs(r[2][n] - a[n]) for r in R for n in a if a[n] and r[2].get(n)]
        print(f'# call 2 の為替の種の間の差の最大\t{max(d):.6g}')
        print('# call 2 の為替（先頭の種・国ごと）\t' + ' '.join(f'{n}:{v:.5f}' for n, v in a.items() if v))
