# (2307) c360mr 商人の在庫の線の読み手。引数＝腕の生 基線の生 種の始 種の終 [gate]。gate なら止める線 B の当たりで終了 1。
# 止める線 B：手形の返し残しの割り＝和(billLeftMonthSum×為替)÷和((billRepaid＋billLeftMonthSum)×為替)（lux_s の商人の行・1851〜82 年。全部＝表に在る国の和で、lux_s は 9 か国の名の国だけを書く）。同じ種の対の差（腕−基線）の平均が正で、標準誤差の 2 倍を超えたら当たり。
# ほかの行は記録だけ：組どうし（対にしない）で両側 5% の幅を並べる。cearn_s の列 merchantStockSalesPerQuarter は腕だけに在る（基線は欠け）。種 11〜20 に cearn_s は無い（表の名簿に無い）＝その行は欠け。
import sys, os, math, collections, statistics as st
from concurrent.futures import ProcessPoolExecutor
NINE = 'イギリス 清 フランス オーストリア プロイセン ロシア オスマン 日本 アメリカ'.split()
Y0, Y1 = 1851, 1882
def rows(p, cols):
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = [h.index(c) if c in h else -1 for c in cols]
        for l in f:
            c = l.rstrip('\n').split('\t'); yield [c[i] if i >= 0 else None for i in ix]
def num(x):
    try: v = float(x)
    except (TypeError, ValueError): return 0.0
    return v if math.isfinite(v) else 0.0
def one(a):
    d, s = a; o = {}; fx = {}; G = collections.defaultdict(float)
    for y, q, n, g, f in rows(f'{d}/nation_s{s}.tsv', ('year', 'quarter', 'nation', 'realGdpPerYear', 'fxRate')):
        if Y0 <= int(y) <= Y1:
            fx[q, n] = num(f); G['産出 世界'] += num(g) / 128
            k = '清' if n == '清' else '残り 8 国' if n in NINE else None
            if k: G['産出 ' + k] += num(g) / 128
            if n in NINE: G['産出 ' + n] += num(g) / 128
    o.update(G); L = collections.defaultdict(float); per = []
    for y, q, n, c, back, left in rows(f'{d}/lux_s{s}.tsv', ('year', 'quarter', 'nation', 'className', 'billRepaid', 'billLeftMonthSum')):
        if c != '商人' or not Y0 <= int(y) <= Y1: continue
        b, l, e = num(back), num(left), fx.get((q, n), 0.0)
        for k in ('全部', '清' if n == '清' else '残り'): L[k, 0] += b * e; L[k, 1] += l * e
        if b + l > 0: per.append(l / (b + l))
    for k in ('全部', '清', '残り'): o['返し残しの割り ' + k] = L[k, 1] / (L[k, 0] + L[k, 1]) if L[k, 0] + L[k, 1] > 0 else math.nan
    o['返し残しの割り 国×四半期の単純な平均'] = st.mean(per); o['返し残しの残高（月の和・共通の通貨）'] = L['全部', 1]
    S = collections.defaultdict(float)
    for y, c, z, f in rows(f'{d}/clsflow_s{s}.tsv', ('year', 'className', 'sizeK', 'deathsFamineK')):
        if Y0 <= int(y) <= Y1: 
            for k in ('全ての層', c): S[k, 0] += num(z); S[k, 1] += num(f)
    for k in ('全ての層', '商人', '農民', '工場労働者', '職人'): o['飢えの死の率（年）' + k] = 4 * S[k, 1] / S[k, 0]
    o['商人の人数（千人）'] = S['商人', 0] / 128
    p = f'{d}/cearn_s{s}.tsv'
    if os.path.exists(p):
        T = [0.0] * 3
        for y, q, n, i, m, mo in rows(p, ('year', 'quarter', 'nation', 'importPaidPerQuarter', 'merchantStockSalesPerQuarter', 'inOtherPerQuarter')):
            if Y0 <= int(y) <= Y1:
                e = fx.get((q, n), 0.0); T[0] += num(i) * e; T[1] += num(m) * e; T[2] += m is not None
        o['荷の払い（共通の通貨・年）'] = T[0] / 32
        if T[2]: o['商人へ渡した売り上げ（共通の通貨・年）'] = T[1] / 32; o['渡した売り上げ÷荷の払い'] = T[1] / T[0]
    return o
if __name__ == '__main__':
    A, B, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]); gate = sys.argv[5:] == ['gate']; R = range(s0, s1 + 1)
    with ProcessPoolExecutor(4) as ex: a, b = (list(ex.map(one, [(d, s) for s in R])) for d in (A, B))
    k = '返し残しの割り 全部'; d = [x[k] - y[k] for x, y in zip(a, b)]; m = st.mean(d); se = st.stdev(d) / math.sqrt(len(d)); hit = m > 0 and m > 2 * se
    print(f'腕 {A}・基線 {B}・種 {s0}〜{s1}・{Y0}〜{Y1} 年')
    print(f'止める線 B：{k}・同じ種の対の差の平均 {m:+.5f}・標準誤差 {se:.5f}・' + ('★当たり＝止めて読む' if hit else '当たらない'))
    print('  種ごと 基線 ' + ' '.join(f'{y[k]:.4f}' for y in b)); print('  種ごと 腕　 ' + ' '.join(f'{x[k]:.4f}' for x in a))
    print('記録（組どうし・対にしない）\t基線の平均\t種の標準偏差\t腕の平均\t腕÷基線\t両側 5% の幅（基線との比）')
    for k in list(dict.fromkeys([*b[0], *a[0]])):
        x, y = [r[k] for r in a if k in r], [r[k] for r in b if k in r]
        if len(y) < 2: print(k, '欠け', '欠け', f'{st.mean(x):.6g}', '-', '-', sep='\t'); continue
        if len(x) < 2: print(k, f'{st.mean(y):.6g}', f'{st.stdev(y):.3g}', '欠け', '-', '-', sep='\t'); continue
        n = len(y); w = 2.101 * math.sqrt((st.variance(x) + st.variance(y)) / n); my = st.mean(y); r = st.mean(x) / my if my else math.nan
        print(k, f'{my:.6g}', f'{st.stdev(y):.3g}', f'{st.mean(x):.6g}', f'{r:.4f}' + ('*' if abs(st.mean(x) - my) > w else ''), f'{w / my:.3f}' if my else '-', sep='\t')
    sys.exit(1 if gate and hit else 0)
