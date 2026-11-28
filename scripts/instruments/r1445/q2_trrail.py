# (1445) 問い2：名簿の州×種（<out>/q1c_rows.tsv・savBind÷goodMonths≥0.5＝型 K）の trrail の年の行。
# 国の中の買いの呼び（φ<0.05）の買い手の投資家の貯蓄（呼びの時点＝自分の州の調達の後）の和・0 以下の呼び・負の和の年。
# 引数：<raw> <out> <種の始め> <種の終わり>。出力：<out>/q2_trrail.tsv・標準出力に要約
import sys, csv, collections
raw, out, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
K = set()
with open(f"{out}/q1c_rows.tsv", encoding='utf-8') as f:
    rd = csv.DictReader(f, delimiter='\t')
    for r in rd:
        gm = float(r['goodMonths'] or 0)
        if r['tier'] in ('Core', 'Integrated') and gm > 0 and float(r['savBind']) / gm >= 0.5: K.add((int(r['seed']), r['region']))
def fl(x):
    try: v = float(x); return v if v == v else 0.0
    except Exception: return 0.0
tot = collections.Counter(); neg = []
with open(f"{out}/q2_trrail.tsv", 'w', encoding='utf-8', newline='') as fo:
    fo.write("seed\tregion\tnation\tyear\tnatCallsPhiLow\tzeroCalls\tsavSum\tsavPerCall\tsavBindGoodMonths\twant\tgot\n")
    for s in range(s0, s1 + 1):
        with open(f"{raw}/trrail_s{s}.tsv", encoding='utf-8') as f:
            rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
            for row in rd:
                if (s, row[ix['region']]) not in K: continue
                y = int(row[ix['year']])
                if y < 1870: continue
                nc = fl(row[ix['natCallsPhiLow']]); z = fl(row[ix['natInvestorSavingsZeroCallsPhiLow']]); ss = fl(row[ix['natInvestorSavingsSumPhiLow']])
                sb = fl(row[ix['procureSavingsBindGoodMonths']])
                fo.write(f"{s}\t{row[ix['region']]}\t{row[ix['nation']]}\t{y}\t{nc:g}\t{z:g}\t{ss:.6g}\t{(ss/nc if nc else 0):.6g}\t{sb:g}\t{fl(row[ix['procureWantUnitsPerYear']]):.6g}\t{fl(row[ix['procureGotUnitsPerYear']]):.6g}\n")
                tot['rows'] += 1; tot['calls'] += nc; tot['zero'] += z; tot['sb'] += sb
                if ss < 0: tot['negYears'] += 1; neg.append((ss, s, row[ix['region']], y))
                if nc > 0 and ss > 0: tot['posYears'] += 1
print('K', sorted(K))
print(dict(tot))
print('最も負の 6', sorted(neg)[:6])
