# (1442) c155ri 紙の台本：今の盤面（keep_1439/base_ins・旗 0 の世界）で、EconomyStep の鉄道インフラ（使い道 1）を消した時に動く量を数える（読むだけ）。
# 使い方：python paper_ri.py <生のフォルダ> <出力の txt>
# P1 使い道 1（railspend_s の Build/Maint の Rail/Loco の量と金）と使い道 2（trrail_s の procureGot＋natGot）の 10 年の和と比。1780〜1800 の使い道 1（T2 の旗 0 の赤）。
# P2 線路と機関車の市場（sellr_s：lastDemand・lastProduced・stock・price）の 10 年の帯の和と中央。
# P3 計器の国（spend_s の kind=extra）の投資家の払い：建設の材料と工賃・建設に付く線路と機関車・インフラ保守。
# P4 1913 年の RailTrack（trrail_s の railTrackEnd）の国の和（10 種の平均）と世界の和＝km の換算（世界 1913 の史実 1.1e6 km÷世界の和）。
import sys, csv, collections, statistics
raw, outp = sys.argv[1], sys.argv[2]
def fl(x):
    try:
        v = float(x); return v if v == v else 0.0
    except Exception: return 0.0
SEEDS = range(1, 11)
U1 = collections.defaultdict(float); U1g = collections.defaultdict(float); U2 = collections.defaultdict(float)
U1b = collections.defaultdict(float)
for s in SEEDS:
    with open(f"{raw}/railspend_s{s}.tsv", newline='', encoding='utf-8') as f:
        rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
        for row in rd:
            y = int(row[ix['year']]); d = (y // 10) * 10
            for p in ('pre', 'post'):
                for k in ('BuildRail', 'BuildLoco', 'MaintRail', 'MaintLoco'):
                    q = fl(row[ix[p + k + 'Qty']]); g = fl(row[ix[p + k + 'AmtGold']])
                    U1[d] += q; U1g[d] += g
                    if k.startswith('Build'): U1b[d] += q
    with open(f"{raw}/trrail_s{s}.tsv", newline='', encoding='utf-8') as f:
        rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
        for row in rd:
            y = int(row[ix['year']]); d = (y // 10) * 10
            U2[d] += fl(row[ix['procureGotUnitsPerYear']]) + sum(fl(row[ix['natGotPhi' + b]]) for b in ('Low', 'Mid', 'High'))
L = []
L.append("P1 使い道 1（EconomyStep の鉄道インフラ）と使い道 2（Transport の敷き）・10 種の和")
L.append("帯\t使い道1の量\t内の建設\t使い道1の金\t使い道2の量\t1÷(1＋2)")
for d in range(1780, 1951, 10):
    a, b = U1[d], U2[d]
    if a + b > 0: L.append(f"{d}\t{a:.4g}\t{U1b[d]:.4g}\t{U1g[d]:.4g}\t{b:.4g}\t{a / (a + b):.3f}")
early = U1[1780] + U1[1790]
L.append(f"1780〜1799 の使い道 1 の量（10 種の和）＝{early:.4g}（旗 0 で ＞0＝T2 は旗 0 で赤）・使い道 2＝{U2[1780] + U2[1790]:.4g}")
# P2
rail_names = ('線路', '機関車')
P = {g: collections.defaultdict(lambda: [0.0, 0.0, 0.0, []]) for g in rail_names}
for s in SEEDS:
    with open(f"{raw}/sellr_s{s}.tsv", newline='', encoding='utf-8') as f:
        rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
        for row in rd:
            g = row[ix['good']]
            if g not in P: continue
            d = (int(row[ix['year']]) // 10) * 10
            e = P[g][d]; e[0] += fl(row[ix['lastDemand']]); e[1] += fl(row[ix['lastProduced']]); e[2] += fl(row[ix['stock']])
            pr = fl(row[ix['price']])
            if pr > 0: e[3].append(pr)
L.append("")
L.append("P2 線路と機関車の市場（sellr_s・州×標本の和・10 種）")
L.append("財\t帯\tlastDemand\tlastProduced\tstock\t値段の中央")
for g in rail_names:
    for d in range(1780, 1951, 20):
        e = P[g][d]
        if e[0] + e[1] + e[2] > 0: L.append(f"{g}\t{d}\t{e[0]:.4g}\t{e[1]:.4g}\t{e[2]:.4g}\t{statistics.median(e[3]) if e[3] else float('nan'):.4g}")
# P3
S = collections.defaultdict(lambda: collections.defaultdict(float))
for s in SEEDS:
    with open(f"{raw}/spend_s{s}.tsv", newline='', encoding='utf-8') as f:
        rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
        for row in rd:
            if row[ix['kind']] != 'extra': continue
            fq = int(row[ix['firstQuarter']]); d = ((1783 + fq // 4) // 20) * 20
            S[d][row[ix['slotName']]] += fl(row[ix['payPerMonth']]) * fl(row[ix['monthsCount']])
L.append("")
L.append("P3 計器の国の extra の払い（10 種の和・金）＝線路と機関車の取り分")
slots = ('建設の材料と工賃', '建設に付く線路と機関車', 'インフラ保守')
L.append("帯\t" + "\t".join(slots) + "\t付く線路÷(材料＋付く線路)")
for d in sorted(S):
    v = [S[d][k] for k in slots]
    L.append(f"{d}\t" + "\t".join(f"{x:.4g}" for x in v) + f"\t{v[1] / (v[0] + v[1]) if v[0] + v[1] > 0 else float('nan'):.3f}")
# P4
NAT = ('イギリス', 'アメリカ', 'プロイセン', 'ロシア', 'フランス')
HIST = {'イギリス': 38000, 'アメリカ': 400000, 'プロイセン': 40000, 'ロシア': 70000, 'フランス': 40800}
T = collections.defaultdict(float)
for s in SEEDS:
    with open(f"{raw}/trrail_s{s}.tsv", newline='', encoding='utf-8') as f:
        rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
        for row in rd:
            if row[ix['year']] != '1913': continue
            v = fl(row[ix['railTrackEnd']]); T[row[ix['nation']]] += v / 10; T['*'] += v / 10
k = 1.1e6 / T['*'] if T['*'] > 0 else float('nan')
L.append("")
L.append(f"P4 1913 年の RailTrack（10 種の平均）・世界の和 {T['*']:.6g}・10 種の和 {T['*'] * 10:.6g}・km の換算 k＝1.1e6÷世界の和＝{k:.6g} km／単位")
L.append("国\tRailTrack\tkm（×k）\t史実 km\t比")
for n in NAT:
    km = T[n] * k
    L.append(f"{n}\t{T[n]:.5g}\t{km:.5g}\t{HIST[n]}\t{km / HIST[n]:.3f}")
open(outp, 'w', encoding='utf-8', newline='\n').write("\n".join(L) + "\n")
print('ok')
