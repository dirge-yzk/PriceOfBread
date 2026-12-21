# (2149) c326cm R1 の読み手＝記録だけ（門にしない）。python -I -X utf8 r1read.py <生のフォルダ> <種の最初> <種の最後> [国名=イギリス] [財=綿布]
# 作り手ごとに 年ごとの lastInputFill・lastMaterialFill・laborRationMin・output/capacity・profitFactor を並べ、
# 充足の落ち（lastInputFill<0.8）を 材料が律速／労働が律速／どちらとも合わない に数える。列は名前で読む。
import sys, os, collections
d, s0, s1 = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
nat = sys.argv[4] if len(sys.argv) > 4 else "イギリス"
good = sys.argv[5] if len(sys.argv) > 5 else "綿布"
EPS = 1e-9
def f(x):
    try: return float(x)
    except ValueError: return None
tot = collections.Counter(); byyear = collections.defaultdict(collections.Counter)
for sd in range(s0, s1 + 1):
    p = os.path.join(d, f"prodcap_s{sd}.tsv")
    if not os.path.exists(p): print("無い", p); continue
    L = open(p, encoding="utf8").read().split("\n")
    H = L[0].split("\t"); ix = {h: i for i, h in enumerate(H)}
    if "laborRationMin" not in ix: print("列が無い（古い生）", p); continue
    for ln in L[1:]:
        r = ln.split("\t")
        if len(r) != len(H) or r[ix["ownerNation"]] != nat or r[ix["good"]] != good: continue
        fill, mat, lab = f(r[ix["lastInputFill"]]), f(r[ix["lastMaterialFill"]]), f(r[ix["laborRationMin"]])
        cap, out = f(r[ix["capacity"]]), f(r[ix["output"]])
        yr = r[ix["year"]]
        if sd == s0 and len(sys.argv) > 6: print(sd, yr, r[ix["region"]], fill, mat, lab, (out / cap if cap else None), r[ix["profitFactor"]])
        tot["行"] += 1; byyear[yr]["行"] += 1
        if fill is None or fill >= 0.8: continue
        tot["落ち"] += 1; byyear[yr]["落ち"] += 1
        m = mat is not None and abs(mat - fill) <= EPS
        l = lab is not None and abs(lab - fill) <= EPS
        k = "両方" if m and l else "材料" if m else "労働" if l else "不明"
        tot[k] += 1; byyear[yr][k] += 1
print("合計", dict(tot))
for y in sorted(byyear): print(y, dict(byyear[y]))
