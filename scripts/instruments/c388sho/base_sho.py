# (2430) c388sho 事前登録の材料：基線の生から、直す前に読める数を出す（読むだけ）。
#   呼び方：python -I -X utf8 base_sho.py <生のフォルダ> <種の始め> <種の終わり>
#   表 A＝食の 1 回目に家計へ届かなかった割合（f2_s：1−got1÷marketNeed＝(got2＋unmet)÷marketNeed の上の端）。
#   表 B＝年末の月の食の欄（nationgood_s：食 8 財の shortageQty÷demandQty・財ごと）。
#   表 C＝清算の行（tradeskip_s：主食 5 財と全ての財の rows・rowIdle・rowNoNeed・rowScan）。rowIdle の主食の分が、起きうる行の上の端。
import collections, csv, glob, os, sys
D, a, b = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
STAPLE = ["パン", "米", "野菜", "ジャガイモ", "トウモロコシ"]
MEAT = ["加工肉", "干物", "缶詰"]
YB = [(1783, 1789), (1790, 1815), (1816, 1849), (1850, 1899), (1900, 1949)]
def band(y):
    for lo, hi in YB:
        if lo <= y <= hi: return f"{lo}-{hi}"
    return None
def rows(t, s):
    p = os.path.join(D, f"{t}_s{s}.tsv")
    with open(p, encoding="utf-8-sig", newline="") as f:
        for r in csv.DictReader(f, delimiter="\t"): yield r
def fl(x):
    try: return float(x)
    except ValueError: return 0.0
A = collections.defaultdict(lambda: collections.defaultdict(float))
B = collections.defaultdict(lambda: [0.0, 0.0])
C = collections.defaultdict(lambda: [0.0] * 4)
names = set()
for s in range(a, b + 1):
    for r in rows("f2", s):
        if not r["year"].isdigit(): continue
        k = band(int(r["year"]))
        if k is None: continue
        for c in ("marketNeedQty", "got1Qty", "got2Qty", "unmetFoodQty"): A[k][c] += fl(r[c])
    for r in rows("nationgood", s):
        if not r["year"].isdigit(): continue
        g = r["good"]; names.add(g)
        if g in STAPLE or g in MEAT:
            B[(int(r["year"]), g)][0] += fl(r["shortageQty"]); B[(int(r["year"]), g)][1] += fl(r["demandQty"])
    for r in rows("tradeskip", s):
        if not r["year"].isdigit(): continue
        for k in (("主食 5 財", int(r["year"])) if r["good"] in STAPLE else ("ほかの財", int(r["year"])), ("全ての財", int(r["year"]))):
            for i, c in enumerate(("rows", "rowIdle", "rowNoNeed", "rowScan")): C[k][i] += fl(r[c])
print("無い財の名", [g for g in STAPLE + MEAT if g not in names])
print("表 A 食の 1 回目（種の和）\n帯\t市場の必要\t1 回目に届いた\t2 回目に届いた\t届かずに終わった\t1 回目に届かなかった割合")
for lo, hi in YB:
    v = A[f"{lo}-{hi}"]; m = v["marketNeedQty"]
    if m > 0: print(f"{lo}-{hi}\t{m:.4g}\t{v['got1Qty']/m:.4f}\t{v['got2Qty']/m:.4f}\t{v['unmetFoodQty']/m:.4f}\t{1-v['got1Qty']/m:.4f}")
ys = sorted({y for y, _ in B})
print("表 B 年末の月の 足りない量÷需要（今の欄）\n年\t" + "\t".join(STAPLE + MEAT) + "\t8 財の和")
for y in ys:
    o = []; s0 = d0 = 0
    for g in STAPLE + MEAT:
        s, d = B[(y, g)]; s0 += s; d0 += d; o.append(f"{s/d:.3f}" if d > 0 else "-")
    print(y, *o, f"{s0/d0:.3f}" if d0 > 0 else "-", sep="\t")
print("表 C 清算の行\n年\t主食の行\t主食の眠り\t主食の必要なし\t主食の探し\t全ての行\t全ての探し\t主食の眠り÷全ての探し")
for y in sorted({k[1] for k in C}):
    p, q = C[("主食 5 財", y)], C[("全ての財", y)]
    print(y, *(f"{x:.0f}" for x in p), f"{q[0]:.0f}", f"{q[3]:.0f}", f"{p[1]/q[3]:.4f}" if q[3] else "-", sep="\t")
