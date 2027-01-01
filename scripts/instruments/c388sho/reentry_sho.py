# (2430) c388sho 倒産した食の工場の読み（事前登録 m2430 [12]c・世界の数・記録だけ）：pband_s の 倒産の作り手×月÷州×月 を財と年代ごとに出す（読むだけ）。
#   呼び方：python -I -X utf8 reentry_sho.py <生のフォルダ> <種の始め> <種の終わり>。基線と新しい腕で同じ種を 1 回ずつ。再開の回数そのものは計器に列が無い。
import collections, csv, os, sys
D, a, b = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
FOOD = ["パン", "米", "野菜", "ジャガイモ", "トウモロコシ", "加工肉", "干物", "缶詰"]
YB = [(1783, 1789), (1790, 1815), (1816, 1849), (1850, 1899), (1900, 1949)]
acc = collections.defaultdict(lambda: [0.0, 0.0]); names = set()
for s in range(a, b + 1):
    with open(os.path.join(D, f"pband_s{s}.tsv"), encoding="utf-8-sig", newline="") as f:
        for r in csv.DictReader(f, delimiter="\t"):
            if not r["year"].isdigit(): continue
            y = int(r["year"]); k = next((f"{lo}-{hi}" for lo, hi in YB if lo <= y <= hi), None)
            if k is None: continue
            g = r["good"]; names.add(g); g = g if g in FOOD else "食でない財"
            x = acc[g, k]; x[0] += float(r["bankruptFrozenMonths"]) + float(r["bankruptMovingMonths"]); x[1] += float(r["regionMonths"])
miss = [g for g in FOOD if g not in names]
print("種", a, "〜", b, "・表に無い財", miss or "なし", "・値＝倒産の作り手の数（州 1 つ・月の平均）〔倒産の作り手×月の和〕")
for g in FOOD + ["食でない財"]:
    print(g, *(f"{lo}-{hi} " + (f"{acc[g, f'{lo}-{hi}'][0] / acc[g, f'{lo}-{hi}'][1]:.4f}〔{acc[g, f'{lo}-{hi}'][0]:.0f}〕" if acc[g, f'{lo}-{hi}'][1] > 0 else "—") for lo, hi in YB), sep="\t")
