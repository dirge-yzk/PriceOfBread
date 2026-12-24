# (2243) c347lt で打ち切りの行の割合（gdRows÷成約のある行・÷全ての行）を足した。前からの〈打切の割合〉は越境の組で重みづけた値。
# (2233) c345lt の読み手：関税の高い国の輸出と、清算の環の打ち切りの行を種ごとに数える。
# 使い方：python -I -X utf8 read_lt.py <生の置き場> [種の初め 種の終わり]
# 表：tradeskip_s（年 1 度・第 4 四半期の最初の清算の実効関税 tarEff と、行の終わり方 xpEndDealt・xpEndGuard）と
#     nation_s（同じ年の年末の四半期の exportsPerClearing と nominalGdpPerYear）。列は名で引く。
import sys, os, statistics as st
root = sys.argv[1]; lo, hi = (int(sys.argv[2]), int(sys.argv[3])) if len(sys.argv) > 3 else (1, 10)
OPEN3 = ("日本", "朝鮮", "清")
def rows(p, names):
    with open(p, encoding="utf-8") as f:
        h = f.readline().rstrip("\n").split("\t"); ix = [h.index(n) for n in names]; mx = max(ix)
        for ln in f:
            c = ln.rstrip("\n").split("\t", mx + 1)
            if len(c) > mx: yield [c[i] for i in ix]
def med(v): return st.median(v) if v else float("nan")
print("種\t国年\t高関税の国年\t高関税の輸出の平均\t高関税の輸出÷GDP(和の比)\t高関税の輸出÷GDP(中央)\t関税正の輸出の和\t関税0以下の輸出の和\t全輸出の和\t成約の行\t打切の行\t打切の割合\t3国1784-90の輸出の和\t95%以上の国年\t成約のある行\t全ての行\tgdRows\tgdRows÷成約のある行\tgdRows÷全ての行")
tot = []
for s in range(lo, hi + 1):
    tar = {}; dealt = guard = gr = dr = ar = 0
    for y, n, t, d, g, r0, r1, r2, r3 in rows(os.path.join(root, f"tradeskip_s{s}.tsv"), ["year", "nation", "tarEff", "xpEndDealt", "xpEndGuard", "gdRows", "rowDealtCross", "rowDealtDomOnly", "rows"]):
        tar[(int(y), n)] = float(t); dealt += int(d); guard += int(g); gr += int(r0); dr += int(r1) + int(r2); ar += int(r3)
    last = {}   # 四半期×国の最後の行だけ（年の最後の四半期が残る）
    for q, y, n, e, gd in rows(os.path.join(root, f"nation_s{s}.tsv"), ["quarter", "year", "nation", "exportsPerClearing", "nominalGdpPerYear"]):
        q = int(q)
        if q % 4 != 3: continue
        last[(1783 + q // 4, n)] = (float(e) * 12, float(gd))   # 年＝四半期の番号から（表の year は年末に進むことがある）
    hiE = []; hiG = []; pos = zero = allv = o3 = 0.0; n95 = 0; ny = 0; miss = 0
    for (y, n), t in tar.items():
        v = last.get((y - 1, n))   # tradeskip の year は四半期の処理の後の年＝1 進んでいる
        if v is None: miss += 1; continue
        e, gd = v; ny += 1; allv += e
        if t > 0: pos += e
        else: zero += e
        if t >= 0.95: n95 += 1
        if n in OPEN3:
            continue
        if t >= 0.5: hiE.append(e); hiG.append(gd)
    for (y, n), (e, gd) in last.items():
        if n in OPEN3 and 1784 <= y <= 1790: o3 += e
    r = [ny, len(hiE), sum(hiE) / len(hiE) if hiE else float("nan"), sum(hiE) / sum(hiG) if hiG else float("nan"), med([a / b for a, b in zip(hiE, hiG) if b > 0]), pos, zero, allv, dealt, guard, guard / max(1, dealt + guard), o3, n95, dr, ar, gr, gr / max(1, dr), gr / max(1, ar)]
    tot.append(r); print(s, *[f"{x:.6g}" for x in r], sep="\t", flush=True)
    if miss: print(f"# 種 {s}：突き合わせられない国年 {miss}")
def ms(i):
    v = [r[i] for r in tot if r[i] == r[i]]
    return (st.mean(v), st.stdev(v) if len(v) > 1 else float("nan"))
print("平均", *[f"{ms(i)[0]:.6g}" for i in range(len(tot[0]))], sep="\t"); print("標準偏差", *[f"{ms(i)[1]:.4g}" for i in range(len(tot[0]))], sep="\t")
