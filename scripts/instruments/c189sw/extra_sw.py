# (1625) c189sw 腕の前の反証役の中 1・中 2 の記録の行（採否に使わない・門にしない）。エンジンの関数を呼ばない。既にある表だけを読む。
#   R1 目標ごとの国営の工場の数の見本：inheritintent_s の事象の行（scope≠Q＝州が移った時の StateTarget＞0 の生産者）の stateTargetOld の分布
#      （目標 1 の割合）。切り上げの棟の数えでは目標 1 の工場は建て直さない＝P1・P5 の外れがこの段差のせいかを読み分ける。見本は移った州だけ＝偏りあり。
#   R2 傷みで生まれる〈目標＞棟〉の待ち：inheritintent_s の Q の行（年の最後の四半期・国ごと）の pendingWillCount・pendingWillSum・builtSum の世界の和。
#   R3 待ちが AI の着工を止める道：aib_s の calls・returnFundingCount・startedCount の 20 年ごとの和。
#   R4 国庫の国営の建設の支出：fiscal_s の ledgerFactoryBuildPerMonth の 20 年ごとの和（statefac の ledgerStateFactory は国営持分の損益で建設ではない）。
#   各量は種ごとに出して種の中央（最小〜最大）・腕÷基線は中央どうしの比。
# 使い方: python -I -X utf8 extra_sw.py base=<ins> arm=<ins> <種の起点> <種の終わり>
import sys, csv, statistics
kw = dict(a.split('=', 1) for a in sys.argv[1:] if '=' in a)
pos = [a for a in sys.argv[1:] if '=' not in a]
SEEDS = range(int(pos[0]), int(pos[1]) + 1)
YEARS = (1830, 1850, 1870, 1900, 1930, 1950)
PERIODS = ((1820, 1859), (1860, 1899), (1900, 1929), (1930, 1950))

def fl(x):
    try:
        v = float(x)
        return v if v == v else 0.0
    except ValueError:
        return 0.0

def rd(path):
    with open(path, encoding='utf-8', newline='') as f:
        yield from csv.DictReader(f, delimiter='\t')

def one(ins, s):
    t1 = [0, 0]; q = {}; aib = {}; fis = {}
    for r in rd(f'{ins}/inheritintent_s{s}.tsv'):
        y = int(fl(r['year']))
        if r['scope'] == 'Q':
            if y in YEARS:
                a = q.setdefault(y, [0.0, 0.0, 0.0])
                a[0] += fl(r['pendingWillCount']); a[1] += fl(r['pendingWillSum']); a[2] += fl(r['builtSum'])
        elif r['stateTargetOld'] != '':
            t1[1] += 1
            if fl(r['stateTargetOld']) == 1: t1[0] += 1
    for r in rd(f'{ins}/aib_s{s}.tsv'):
        y = int(fl(r['year']))
        for p in PERIODS:
            if p[0] <= y <= p[1]:
                a = aib.setdefault(p, [0.0, 0.0, 0.0])
                a[0] += fl(r['calls']); a[1] += fl(r['returnFundingCount']); a[2] += fl(r['startedCount'])
    for r in rd(f'{ins}/fiscal_s{s}.tsv'):
        y = int(fl(r['year']))
        for p in PERIODS:
            if p[0] <= y <= p[1]:
                fis[p] = fis.get(p, 0.0) + fl(r['ledgerFactoryBuildPerMonth'])
    return t1, q, aib, fis

def st(xs):
    xs = [x for x in xs if x == x]
    if not xs: return float('nan'), '（無し）'
    m = statistics.median(xs)
    return m, f'中央 {m:.4g}（{min(xs):.4g}〜{max(xs):.4g}）'

res = {}
for side in ('base', 'arm'):
    res[side] = [one(kw[side], s) for s in SEEDS]
    print(f'# {side} {kw[side]} 種 {SEEDS.start}〜{SEEDS.stop - 1}')

def ratio(a, b):
    return f'{a / b:.3g}' if b else 'nan'

n1 = {sd: sum(x[0][0] for x in res[sd]) for sd in res}; nn = {sd: sum(x[0][1] for x in res[sd]) for sd in res}
for sd in ('base', 'arm'):
    print(f'R1\t{sd}\t目標 1 の割合（移った州の国営の工場・全ての種の和）\t{n1[sd]}/{nn[sd]}\t{(n1[sd] / nn[sd]) if nn[sd] else float("nan"):.3g}')
for y in YEARS:
    for k, nm in ((0, 'pendingWillCount'), (1, 'pendingWillSum'), (2, 'builtSum')):
        mb, sb = st([x[1].get(y, [float('nan')] * 3)[k] for x in res['base']])
        ma, sa = st([x[1].get(y, [float('nan')] * 3)[k] for x in res['arm']])
        print(f'R2\t{y}\t{nm}\t基線 {sb}\t腕 {sa}\t腕÷基線 {ratio(ma, mb)}')
for p in PERIODS:
    for k, nm in ((0, 'calls'), (1, 'returnFundingCount'), (2, 'startedCount')):
        mb, sb = st([x[2].get(p, [float('nan')] * 3)[k] for x in res['base']])
        ma, sa = st([x[2].get(p, [float('nan')] * 3)[k] for x in res['arm']])
        print(f'R3\t{p[0]}〜{p[1]}\t{nm}\t基線 {sb}\t腕 {sa}\t腕÷基線 {ratio(ma, mb)}')
    mb, sb = st([x[3].get(p, float('nan')) for x in res['base']])
    ma, sa = st([x[3].get(p, float('nan')) for x in res['arm']])
    print(f'R4\t{p[0]}〜{p[1]}\tledgerFactoryBuildPerMonth の和\t基線 {sb}\t腕 {sa}\t腕÷基線 {ratio(ma, mb)}')
