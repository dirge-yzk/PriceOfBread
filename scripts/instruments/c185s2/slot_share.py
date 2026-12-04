# (1610) c185s2 頭の読み：slotcmp_s から、小麦粉とパンの工場が工場の層の頭数・能力・産出・席に占める割合を年ごとに数える（l の効く割合の基線・記録）。
# 呼び方：python -I -X utf8 slot_share.py <生のフォルダ> <種の起点> <種の終わり> [年…]
# 出力：年・財・割合の列（種の中央と最小〜最大）。actualHeads・actualCapacity・scale（席）の割合。産出は財の単位が違うので量の和の割合（記録）。
import sys, os, statistics
d = sys.argv[1]; s0 = int(sys.argv[2]); s1 = int(sys.argv[3])
years = [int(y) for y in sys.argv[4:]] or list(range(1790, 1951, 20))
ys = set(str(y) for y in years)
FOOD = ("小麦粉", "パン")
res = {}  # (year, good, col) -> [per seed share]
for sd in range(s0, s1 + 1):
    p = os.path.join(d, f"slotcmp_s{sd}.tsv")
    if not os.path.exists(p):
        print(f"# 種 {sd} の表が無い: {p}"); continue
    tot = {}; part = {}
    with open(p, encoding="utf-8") as f:
        h = f.readline().rstrip("\n").split("\t")
        ix = {k: i for i, k in enumerate(h)}
        iy, ig, ion = ix["year"], ix["good"], ix["slotsOn"]
        cols = ["actualHeads", "actualCapacity", "scale", "actualOutput"]
        ic = [ix[c] for c in cols]
        for line in f:
            if line[:4] not in ys: continue
            v = line.rstrip("\n").split("\t")
            if v[ion] != "1": continue
            y = int(v[iy]); g = v[ig]
            for c, i in zip(cols, ic):
                try: x = float(v[i])
                except ValueError: continue
                if x != x: continue
                tot[(y, c)] = tot.get((y, c), 0.0) + x
                if g in FOOD:
                    part[(y, g, c)] = part.get((y, g, c), 0.0) + x
    for y in years:
        for g in FOOD:
            for c in cols:
                t = tot.get((y, c), 0.0)
                res.setdefault((y, g, c), []).append(part.get((y, g, c), 0.0) / t if t > 0 else float("nan"))
print("年\t財\t" + "\t".join(f"{c}(中央[最小〜最大])" for c in ["actualHeads", "actualCapacity", "scale", "actualOutput"]))
for y in years:
    for g in FOOD:
        row = []
        for c in ["actualHeads", "actualCapacity", "scale", "actualOutput"]:
            a = [x for x in res.get((y, g, c), []) if x == x]
            row.append(f"{statistics.median(a):.4f}[{min(a):.4f}〜{max(a):.4f}]" if a else "-")
        print(f"{y}\t{g}\t" + "\t".join(row))
