# (1621) c188vb 事前登録 §0：3 の㉒〈GDP の根〉の頭の読み（腕なし・読むだけ・採否に使わない）。
#   2 つの生（今の基線と vb の前の世界）で、民間の建設（consf_s の desired・budget・planned・paid・built）・国営の着工（aib_s の startedOutlayPerMonth）・
#   州の工業化度（cons_s の industrializationIndex の人口の重みの平均・factoryScale の和）・世界の実質と名目の GDP（nation_s）を 10 年ごとに並べる（種の中央値）。
#   お金の量は名目 GDP の比でも出す（物価の水準の違いを外す）。
#   使い方: python -I -X utf8 head22.py <生A> <生B> <種の起点> <種の終わり>
import sys, csv, statistics
A, B, sb, se = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
YEARS = list(range(1790, 1951, 10))
def firstq(path, keyfn, cols, years=YEARS):
    out = {y: {c: 0.0 for c in cols} for y in years}; q0 = {}
    with open(path, encoding='utf-8', newline='') as f:
        for r in csv.DictReader(f, delimiter='\t'):
            y = int(r['year'])
            if y not in out: continue
            q = r['quarter']; q0.setdefault(y, q)
            if q != q0[y]: continue
            keyfn(out[y], r)
    return out
def num(r, c):
    try: v = float(r[c])
    except (ValueError, KeyError): return 0.0
    return v if v == v else 0.0
CF = ['desiredMoneySum', 'budgetMoneySum', 'plannedMoneySum', 'paidMoneySum', 'builtUnitsSum']
def seed(ins, s):
    def fcf(acc, r):
        for c in CF: acc[c] += num(r, c)
    cf = firstq(f'{ins}/consf_s{s}.tsv', fcf, CF)
    def fn(acc, r):
        acc['realGdp'] += num(r, 'realGdpPerYear'); acc['nomGdp'] += num(r, 'nominalGdpPerYear')
    na = firstq(f'{ins}/nation_s{s}.tsv', fn, ['realGdp', 'nomGdp'])
    def fa(acc, r): acc['stateStarted'] += num(r, 'startedOutlayPerMonth')
    ai = firstq(f'{ins}/aib_s{s}.tsv', fa, ['stateStarted'])
    def fc(acc, r):
        p = num(r, 'populationK'); acc['popK'] += p; acc['indW'] += p * num(r, 'industrializationIndex'); acc['facScale'] += num(r, 'factoryScale')
    cs = firstq(f'{ins}/cons_s{s}.tsv', fc, ['popK', 'indW', 'facScale'])
    rows = {}
    for y in YEARS:
        d = dict(cf[y]); d.update(na[y]); d.update(ai[y])
        d['ind'] = cs[y]['indW'] / cs[y]['popK'] if cs[y]['popK'] > 0 else float('nan'); d['facScale'] = cs[y]['facScale']
        g = d['nomGdp'] / 12.0
        d['paid/gdp'] = d['paidMoneySum'] / g if g > 0 else float('nan')   # 民間の建設の支出（月）÷名目 GDP（月）
        d['desired/gdp'] = d['desiredMoneySum'] / g if g > 0 else float('nan')
        d['state/gdp'] = d['stateStarted'] / g if g > 0 else float('nan')
        rows[y] = d
    return rows
COLS = ['realGdp', 'paid/gdp', 'desired/gdp', 'budgetMoneySum', 'plannedMoneySum', 'paidMoneySum', 'builtUnitsSum', 'state/gdp', 'ind', 'facScale']
def med(xs):
    xs = [x for x in xs if x == x]
    return statistics.median(xs) if xs else float('nan')
res = {}
for name, ins in (('A', A), ('B', B)):
    per = [seed(ins, s) for s in range(sb, se + 1)]
    res[name] = {y: {c: med([p[y][c] for p in per]) for c in COLS} for y in YEARS}
print('# 種の中央値・A=' + A + '・B=' + B)
print('year\t' + '\t'.join(f'{c}:A\t{c}:B\tA/B' for c in COLS))
for y in YEARS:
    cells = []
    for c in COLS:
        a, b = res['A'][y][c], res['B'][y][c]
        cells += [f'{a:.4g}', f'{b:.4g}', f'{a / b:.3f}' if b else 'nan']
    print(f'{y}\t' + '\t'.join(cells))
