# 物差しの候補で、今の基線（m1916・W20・種 1〜10・計器の 4 国）に何件の赤が出るかを数える。
# 助走の区間（class_s の open→q0）を前に継ぐ。出生と死亡は pop_s の N 行の cbr/cdr で突き合わせる。
# (1946) c275fw：流れの速さの節（設計 fast_flows_1216 §5-1 の 3・§5-2 の小さい形＝成績表の本文には足さず計器の表から数える）。
#   clsflow_s に phase 列（助走の行＝1）と xferOutK・xferInK（国境の付け替えで国を移った人数）が有れば、助走の純は助走の行から取り、
#   本番の年は国境の動きの年を外した件数も出す。列が無い古い生では class_s の open→q0 で代用し、国境の列は 0 として読む。
#   史実の幅は報告の側の定数（Coefficients・POB_COEF には置かない）：10 倍＝典型の 4 ポイント／年・極端の 20 ポイント／年。
# 使い方：python -I -X utf8 flows_gate.py <base> > flows_gate_out.txt
import csv, sys, os, math
from collections import defaultdict
base = sys.argv[1]
FOUR = ("清", "フランス", "イギリス", "プロイセン")   # (1946) 設計の数（6,600 件・40 件）と同じ 4 国に絞る（計器の国が増えても同じ母集合）

def rd(name, s):
    return csv.DictReader(open(os.path.join(base, f"{name}_s{s}.tsv"), encoding="utf-8"), delimiter="\t")
def f(x):
    try:
        v = float(x); return v if math.isfinite(v) else 0.0
    except Exception: return 0.0

print("## 1. 助走の区間：class_s の open（構築の直後）→ q0（開いた後の最初の四半期）の割合（種 1〜10 の中央・人口比）")
opn = defaultdict(list)
for s in range(1, 11):
    rows = defaultdict(dict)
    for r in rd("class", s):
        if r["time"] in ("open", "q0", "q4", "q8", "q28"):
            rows[(r["time"], r["nation"])][r["className"]] = f(r["sizeK"])
    for (t, n), d in rows.items():
        tot = sum(d.values())
        if tot > 0: opn[(n, t)].append((d.get("農民", 0) / tot, d.get("工場労働者", 0) / tot, tot))
def med(v):
    v = sorted(v); return v[len(v) // 2] if v else float("nan")
for n in ("清", "フランス", "イギリス", "プロイセン"):
    line = [n]
    for t in ("open", "q0", "q4", "q8", "q28"):
        L = opn.get((n, t), [])
        line.append(f"{t} 農民 {med([a for a,_,_ in L]):.3f} 工場労働者 {med([b for _,b,_ in L]):.3f} 人口 {med([c for *_,c in L]):.0f}")
    print("\t".join(line))
print()

print("## 2. 出生と死亡：pop_s の N 行（年の和の千人あたり。四半期の cbr/cdr の年の平均）")
cb = defaultdict(list)
for s in range(1, 11):
    acc = defaultdict(lambda: [0.0, 0.0, 0.0, 0])
    for r in rd("pop", s):
        if r["scope"] != "N": continue
        a = acc[(r["nation"], int(r["year"]))]
        a[0] += f(r["cbrPerMille"]); a[1] += f(r["cdrPerMille"]); a[2] += f(r["deathsFamineK"]); a[3] += 1
    for (n, y), a in acc.items():
        if a[3] >= 4: cb[n].append((a[0] / a[3], a[1] / a[3], y, s))
for n, L in cb.items():
    b = sorted(x[0] for x in L); d = sorted(x[1] for x in L)
    mb = max(L, key=lambda x: x[0]); md = max(L, key=lambda x: x[1])
    print(f"{n}\t出生 中央 {b[len(b)//2]:.1f}‰ 最小 {b[0]:.1f} 最大 {mb[0]:.1f}（{mb[2]}・種{mb[3]}）\t死亡 中央 {d[len(d)//2]:.1f}‰ 最小 {d[0]:.1f} 最大 {md[1]:.1f}（{md[2]}・種{md[3]}）")
print()

print("## 3. 物差しの候補ごとの赤の数（本番 1785〜1950・国×年 6,600 件。1784 年は別に）")
recs = []   # (seed, nation, year, farmer share change pp/yr, worker share change)
warmnet = defaultdict(float); warmpop = defaultdict(float); xfer = defaultdict(float); xferyear = set()
netF = defaultdict(dict)
for s in range(1, 11):
    share = {}
    for r in rd("class", s):
        t = r["time"]
        if not t.startswith("q"): continue
        k = (r["nation"], int(r["year"]))
        q = int(t[1:])
        share.setdefault(k, {}).setdefault(q, {})[r["className"]] = f(r["sizeK"])
    sh = {}
    for k, qs in share.items():
        row = qs[min(qs)]; tot = sum(row.values())
        if tot > 0: sh[k] = (row.get("農民", 0) / tot, row.get("工場労働者", 0) / tot)
    pop = defaultdict(float); ru = defaultdict(float); cnt = defaultdict(int)
    xfer.clear()
    for r in rd("clsflow", s):
        k = (r["nation"], int(r["year"]))
        if r.get("phase") == "1":
            warmnet[(s, r["nation"])] += (f(r["ruralUrbanOutK"]) - f(r["ruralUrbanInK"])) if r["className"] == "農民" else 0.0
            warmpop[(s, r["nation"])] += f(r["sizeK"]); continue
        xfer[k] += f(r.get("xferOutK")) + f(r.get("xferInK"))
        pop[k] += f(r["sizeK"]); cnt[k] += 1
        if r["className"] == "農民": ru[k] += f(r["ruralUrbanOutK"]) - f(r["ruralUrbanInK"])
    for (n, y), (fa, wo) in sh.items():
        if n not in FOUR: continue
        if (n, y + 1) in sh and cnt[(n, y)] >= 52:
            fb, wb = sh[(n, y + 1)]
            recs.append((s, n, y, (fb - fa) * 100, (wb - wo) * 100))
            if xfer[(n, y)] > 0 or xfer[(n, y + 1)] > 0: xferyear.add((s, n, y))
            P = pop[(n, y)] / 4
            netF[(s, n)][y] = ru[(n, y)] / P * 100 if P > 0 else 0
lines = [("10 倍×典型（0.4 ポイント/年）＝4 ポイント", 4.0), ("10 倍×極端（ソ連 1928〜40 の農の割合 約 2 ポイント/年）＝20 ポイント", 20.0),
         ("参考：2 ポイント", 2.0)]
for lab, th in lines:
    main = [r for r in recs if r[2] >= 1785 and (abs(r[3]) > th or abs(r[4]) > th)]
    first = [r for r in recs if r[2] == 1784 and (abs(r[3]) > th or abs(r[4]) > th)]
    tot = len([r for r in recs if r[2] >= 1785])
    nb = len([r for r in main if (r[0], r[1], r[2]) in xferyear])
    print(f"{lab}\t（国境の付け替えの年を外すと {len(main) - nb}・外した {nb}）")
    print(f"{lab}\t本番 {len(main)}/{tot}\t1784 年 {len(first)}/40\t例 " + "・".join(f"種{r[0]}{r[1]}{r[2]}（{r[3]:+.1f}）" for r in sorted(main, key=lambda r: -abs(r[3]))[:4]))
print()
print("## 4. 行って戻る：助走の区間を前に継いだ、5 年の窓の打ち消し（ポイント）")
# 助走の区間＝open→q0 の農民の割合の変化（人口は止まっているので純の移り）
wq = {}
for s in range(1, 11):
    o = {}; q0 = {}
    for r in rd("class", s):
        if r["time"] in ("open", "q0"):
            (o if r["time"] == "open" else q0).setdefault(r["nation"], {})[r["className"]] = f(r["sizeK"])
    for n in o:
        if n in q0 and n in FOUR:
            ta = sum(o[n].values()); tb = sum(q0[n].values())
            wq[(s, n)] = (o[n].get("農民", 0) / ta - q0[n].get("農民", 0) / tb) * 100   # ＋＝都市へ
# (1946) 助走の行（phase=1）が有れば、助走の純はそれで置き換える（class_s の open→q0 の代用より正確）
for k, v in warmnet.items():
    if warmpop[k] > 0: wq[k] = v / warmpop[k] * 100
for th in (1.0, 2.0, 4.0):
    red_main = 0; tot = 0; red_open = []
    for (s, n), ser in netF.items():
        ys = sorted(ser)
        for i in range(len(ys) - 4):
            w = [ser[y] for y in ys[i:i + 5]]
            c = sum(abs(x) for x in w) - abs(sum(w)); tot += 1
            if c > th: red_main += 1
        w0 = [wq.get((s, n), 0.0)] + [ser[y] for y in ys[:4]]
        c0 = sum(abs(x) for x in w0) - abs(sum(w0))
        red_open.append((c0, s, n, w0[0]))
    ro = [x for x in red_open if x[0] > th]
    print(f"線 {th} ポイント\t本番の窓 {red_main}/{tot}\t開幕の窓（助走＋1784〜87） {len(ro)}/{len(red_open)}")
print("開幕の窓の中身（種 1〜3）：助走の純・打ち消し")
for c0, s, n, w in sorted(red_open, key=lambda x: (x[1], x[2])):
    if s <= 3: print(f"  種{s}\t{n}\t助走の純 {w:+.2f}\t打ち消し {c0:.2f}")
