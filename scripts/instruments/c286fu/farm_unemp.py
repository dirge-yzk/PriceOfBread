# (1992) c286fu：農民の失業と自給 10 割超の州の割合を subst_s の今の列だけで数える（読むだけ）。
# 使い方: python -I -X utf8 farm_unemp.py <生のフォルダ> <種の起点> <種の終点> [年末の四半期だけ=1]
# 列：s2UnempEngine（農民の失業）・s3SrawInst（削る前の自給の割合）・s2LneedEnd÷s2CapEnd（要る労働÷能力）・subPopK（重み）
import sys, os, math, statistics as st
d, s0, s1 = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
yend = (sys.argv[4] if len(sys.argv) > 4 else "1") == "1"
def f(x):
    try:
        v = float(x); return v if v == v else None
    except: return None
rows = []
for s in range(s0, s1 + 1):
    p = os.path.join(d, f"subst_s{s}.tsv")
    if not os.path.exists(p): continue
    with open(p, encoding="utf-8") as fh:
        h = fh.readline().rstrip("\n").split("\t"); ix = {k: i for i, k in enumerate(h)}
        need = ["quarter", "year", "nation", "subPopK", "s2UnempEngine", "s3SrawInst", "s2LneedEnd", "s2CapEnd"]
        miss = [k for k in need if k not in ix]
        if miss: print("列が無い", miss); sys.exit(2)
        for ln in fh:
            c = ln.rstrip("\n").split("\t")
            q = int(c[ix["quarter"]])
            if yend and q % 4 != 3: continue
            w = f(c[ix["subPopK"]]); u = f(c[ix["s2UnempEngine"]]); sr = f(c[ix["s3SrawInst"]])
            ln_, cp = f(c[ix["s2LneedEnd"]]), f(c[ix["s2CapEnd"]])
            if w is None or u is None: continue
            ratio = ln_ / cp if (ln_ is not None and cp and cp > 0) else None
            rows.append((int(c[ix["year"]]), c[ix["nation"]], w, u, sr, ratio))
n = len(rows); W = sum(r[2] for r in rows)
print(f"行 {n}（{'年末の四半期' if yend else '全四半期'}）・種 {s0}〜{s1}")
pu = [r for r in rows if r[3] >= 0.001]
print(f"農民の失業 0.001 以上：行の割合 {len(pu)/n:.4%}・人の重みの割合 {sum(r[2] for r in pu)/W:.4%}・正（>0）の行 {sum(1 for r in rows if r[3]>0)}（{sum(1 for r in rows if r[3]>0)/n:.4%}）・正の値の中央 {st.median([r[3] for r in rows if r[3]>0]) if any(r[3]>0 for r in rows) else float('nan'):.4f}")
sr = [r for r in rows if r[4] is not None]
over = [r for r in sr if r[4] > 1.0]
print(f"削る前の自給の割合 > 1：行の割合 {len(over)/len(sr):.4%}・人の重み {sum(r[2] for r in over)/sum(r[2] for r in sr):.4%}（母 {len(sr)} 行）・中央 {st.median([r[4] for r in sr]):.3f}")
rt = [r for r in rows if r[5] is not None]
print(f"要る労働÷能力：中央 {st.median([r[5] for r in rt]):.3f}・1 未満（失業が立ちうる側）の行 {sum(1 for r in rt if r[5]<1)/len(rt):.2%}・人の重み {sum(r[2] for r in rt if r[5]<1)/sum(r[2] for r in rt):.2%}")
print("-- 年代別（農民の失業 0.001 以上の行の割合／削る前 σ>1 の行の割合）")
for dec in range(1780, 1960, 25):
    a = [r for r in rows if dec <= r[0] < dec + 25]
    if not a: continue
    b = [r for r in a if r[4] is not None]
    print(f"{dec}代  失業{sum(1 for r in a if r[3]>=0.001)/len(a):.3%}  σ>1 {sum(1 for r in b if r[4]>1)/max(1,len(b)):.3%}")
print("-- 国別（失業 0.001 以上の行の割合の上位 10・年末の行）")
by = {}
for r in rows: by.setdefault(r[1], []).append(r)
top = sorted(by.items(), key=lambda kv: -sum(1 for r in kv[1] if r[3] >= 0.001) / len(kv[1]))[:10]
for k, v in top: print(f"{k}  {sum(1 for r in v if r[3]>=0.001)/len(v):.2%}（{len(v)} 行）")
