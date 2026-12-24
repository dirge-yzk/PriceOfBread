# (2233) c345lt の読み手 2：運びたい量（潜在量）と、港の絞り・商船。自国の関税の因子が潜在量の側に残していた過小を見る。
# 使い方：python -I -X utf8 read_port.py <生の置き場> [種の初め 種の終わり]
# 表：port_s（四半期×港の州。暦年＝1783＋四半期÷4）・trnation_s と tradeskip_s（年 1 度・year はどちらも 1 進んでいる）。
import sys, os, statistics as st
root = sys.argv[1]; lo, hi = (int(sys.argv[2]), int(sys.argv[3])) if len(sys.argv) > 3 else (1, 10)
def rows(name, s, cols):
    with open(os.path.join(root, f"{name}_s{s}.tsv"), encoding="utf-8") as f:
        h = f.readline().rstrip("\n").split("\t"); ix = [h.index(c) for c in cols]
        for ln in f:
            c = ln.rstrip("\n").split("\t")
            if len(c) > max(ix): yield [c[i] for i in ix]
H = ["日本 1784-89 潜在量", "日本 絞り<0.9 の行の割合", "日本 1789 商船", "清 1784-89 潜在量", "清 絞り<0.9 の行の割合", "清 1789 商船",
     "高関税の国年 潜在量", "高関税 絞り<0.9 の行の割合", "高関税 商船", "全ての国 潜在量の和(四半期の平均)", "全ての国 商船の和(年の平均)"]
print("種", *H, sep="\t"); tot = []
for s in range(lo, hi + 1):
    tar = {(int(y) - 1, n): float(t) for y, n, t in rows("tradeskip", s, ["year", "nation", "tarEff"])}
    ship = {(int(y) - 1, n): float(v) for y, n, v in rows("trnation", s, ["year", "nation", "shipCapacityEnd"]) if float(v) == float(v)}
    P = {"日本": [0.0, 0, 0], "清": [0.0, 0, 0]}; hi3 = [0.0, 0, 0]; allp = 0.0; qs = set()
    for q, n, th, p in rows("port", s, ["quarter", "nation", "tradeThrottleIndex", "tradePotentialWeight"]):
        q = int(q); y = 1783 + q // 4; th = float(th); p = float(p); allp += p; qs.add(q)
        a = P[n] if n in P and 1784 <= y <= 1789 else hi3 if n not in ("日本", "朝鮮", "清") and tar.get((y, n), 0) >= 0.5 else None
        if a is not None: a[0] += p; a[1] += th < 0.9; a[2] += 1
    ky = [k for k, t in tar.items() if t >= 0.5 and k[1] not in ("日本", "朝鮮", "清")]
    r = []
    for n in ("日本", "清"): r += [P[n][0] / 24, P[n][1] / max(1, P[n][2]), ship.get((1789, n), float("nan"))]
    r += [hi3[0] / 4 / max(1, len(ky)), hi3[1] / max(1, hi3[2]), st.mean([ship[k] for k in ky if k in ship] or [float("nan")]), allp / len(qs), sum(ship.values()) / len({y for y, _ in ship})]
    tot.append(r); print(s, *[f"{x:.6g}" for x in r], sep="\t", flush=True)
for nm, f in (("平均", st.mean), ("標準偏差", st.stdev)):
    if len(tot) > 1: print(nm, *[f"{f([r[i] for r in tot]):.4g}" for i in range(len(H))], sep="\t")
