# (1445) 問い2・3 の国の層：資本家（classId 3＝投資家の POP〈region.InvestorPopIndex 3〉の階級）の人数・貯蓄・負の貯蓄・所得・支払い（class_s）と
# 銀行の与信の門（nation_s の creditJudgedDays・creditRepayableBoundDays・creditReserveCapMean・creditRepayableCapMean）を年ごとに並べる。
# 引数：<raw> <out> <種の始め> <種の終わり> [国の名をカンマで]
# 出力：<out>/q1_cls.tsv（種×国×年・各年の最後の四半期）・<out>/q1_cls_sum.txt
import sys, collections
raw, out, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
YRS = [1790, 1800, 1820, 1850, 1870, 1880, 1890, 1900, 1910, 1920, 1930, 1940, 1949]
def fl(x):
    try: v = float(x); return v if v == v else float('nan')
    except Exception: return float('nan')
rows = []
for s in range(s0, s1 + 1):
    cls = {}
    with open(f"{raw}/class_s{s}.tsv", encoding='utf-8') as f:
        next(f)
        for ln in f:
            c = ln.rstrip('\n').split('\t')
            if c[3] != '3': continue
            y = int(c[2])
            if y not in YRS: continue
            cls[(c[1], y)] = (fl(c[5]), fl(c[6]), fl(c[7]), fl(c[8]), fl(c[9]))   # 最後の四半期が残る
    cr = collections.defaultdict(lambda: [0, 0, 0.0, 0.0, 0])
    with open(f"{raw}/nation_s{s}.tsv", encoding='utf-8') as f:
        h = next(f).rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for ln in f:
            c = ln.rstrip('\n').split('\t')
            y = int(c[ix['year']])
            if y not in YRS: continue
            a = cr[(c[ix['nation']], y)]
            a[0] += fl(c[ix['creditJudgedDaysCount']]) or 0; a[1] += fl(c[ix['creditRepayableBoundDaysCount']]) or 0
            a[2] += fl(c[ix['creditReserveCapMeanStock']]); a[3] += fl(c[ix['creditRepayableCapMeanStock']]); a[4] += 1
    for (n, y), v in cls.items():
        a = cr.get((n, y), [0, 0, float('nan'), float('nan'), 1])
        rows.append((s, n, y) + v + (a[0], a[1], a[2] / max(a[4], 1), a[3] / max(a[4], 1)))
with open(f"{out}/q1_cls.tsv", 'w', encoding='utf-8', newline='') as fo:
    fo.write("seed\tnation\tyear\tcapK\tcapSav\tcapNegSav\tcapEarnedPerMonth\tcapPaidPerMonth\tcreditJudgedDays\tcreditRepayBoundDays\treserveCapMean\trepayCapMean\n")
    for r in rows: fo.write('\t'.join(str(x) if not isinstance(x, float) else f"{x:.6g}" for x in r) + '\n')
print('rows', len(rows))
