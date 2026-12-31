#!/usr/bin/env python
# (2426) c387oh 建設の量の読み（世界の数・記録だけ・門ではない）。合流の腕の前に読む列・年・数え方を決めた台本。
#   python -I -X utf8 read_con.py <基準の生>:<種の頭>-<種の尻> [<新しい生>:<種の頭>-<種の尻>]
# 読む表＝nation_s<種>.tsv。年ごと（1793・1850・1913 年の 4 四半期の平均）に、国を足した量を種ごとに 1 つ作る。
#   発注＝constructionPlannedUnitsPerMonth・出来高＝constructionBuiltUnitsPerMonth・望み＝constructionDesiredUnitsPerMonth（束／月・全ての国の和）
#   予算の足り＝国×四半期の constructionBudgetMoneyPerMonth÷constructionDesiredMoneyPerMonth の中央（貨幣は国ごとに違うので和にしない）
# 比べ方：種を対にしない。平均の差が、両側 5% の幅（まとめた標準偏差×t×√(1/n1＋1/n2)）の外なら〈動いた〉。
# 起票の線：同じ年に発注と出来高がともに幅を超えて減ったら、訳を読む件として 00一覧へ起票する。採否は変えない。
import math, os, statistics as st, sys
YEARS = (1793, 1850, 1913)
T975 = {8: 2.306, 18: 2.101, 28: 2.048, 38: 2.024}
C = ['year', 'constructionPlannedUnitsPerMonth', 'constructionBuiltUnitsPerMonth', 'constructionDesiredUnitsPerMonth',
     'constructionBudgetMoneyPerMonth', 'constructionDesiredMoneyPerMonth']
NAMES = ['発注（束／月）', '出来高（束／月）', '望み（束／月）', '予算の足り（中央）']


def seed(path):
    acc = {y: [0.0, 0.0, 0.0, [], set()] for y in YEARS}
    with open(path, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t')
        ix = [h.index(c) for c in C]
        iq = h.index('quarter')
        for line in f:
            v = line.rstrip('\r\n').split('\t')
            y = int(float(v[ix[0]]))
            if y not in acc:
                continue
            a = acc[y]
            a[4].add(v[iq])
            for k in range(3):
                a[k] += float(v[ix[k + 1]] or 0)
            b, d = float(v[ix[4]] or 0), float(v[ix[5]] or 0)
            if d > 0:
                a[3].append(b / d)
    out = {}
    for y, a in acc.items():
        n = len(a[4])
        assert n == 4, f'{path} の {y} 年の四半期が {n}'
        out[y] = [a[0] / n, a[1] / n, a[2] / n, st.median(a[3]) if a[3] else float('nan')]
    return out


def arm(spec):
    d, r = spec.rsplit(':', 1)
    lo, hi = map(int, r.split('-'))
    return [seed(os.path.join(d, f'nation_s{s}.tsv')) for s in range(lo, hi + 1)]


arms = [arm(a) for a in sys.argv[1:3]]
for y in YEARS:
    moved = []
    for k, name in enumerate(NAMES):
        col = [[s[y][k] for s in a] for a in arms]
        for a, tag in zip(col, ('基準', '新')):
            print(f'{y}\t{name}\t{tag}\t平均 {st.mean(a):.5g}\t標準偏差 {st.stdev(a):.3g}\t種ごと ' + ' '.join(f'{x:.4g}' for x in a))
        if len(col) == 2:
            n1, n2 = map(len, col)
            sp = math.sqrt(((n1 - 1) * st.variance(col[0]) + (n2 - 1) * st.variance(col[1])) / (n1 + n2 - 2))
            w = T975[n1 + n2 - 2] * sp * math.sqrt(1 / n1 + 1 / n2)
            diff = st.mean(col[1]) - st.mean(col[0])
            word = '幅の内' if abs(diff) <= w else ('増えた' if diff > 0 else '減った')
            moved.append(word)
            print(f'{y}\t{name}\t差 {diff:.5g}（{diff / st.mean(col[0]):+.1%}）\t両側 5% の幅 ±{w:.4g}\t{word}')
    if moved:
        print(f'{y}\t〈起票の線〉\t' + ('起票する（発注と出来高がともに減った）' if moved[0] == moved[1] == '減った' else '起票しない'))
