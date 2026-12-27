# (2348) c368cg 紙の台本：基線の生（計器の列だけ・エンジンは回さない）から、兌換の項を外した時の信用・外資の率・新規の流入を 1 四半期ぶんだけ数え直す（動き返しなし）。
# 使い方：python -I -X utf8 paper_cg.py <生のフォルダ> <種> [<種> …]
# fiscal_s は 9 か国しか持たない＝残りの国の兌換の度合いは、信用÷(債務の項×為替の項×国債の項) から逆算する（9 か国で逆算が台帳の値と合うかを 1 行目に出す）。
# (後半の直し) ①ループの中の変数の名が世界の新規の計を潰していた（前の表の〈世界の新規〉の欄は誤り）②残高と逃げは助走の 21 回の呼びを全部積む（表の割合の欄は今までどおり四半期ごとに最後の呼びだけ）。助走の兌換の項は 1−0.5×0.95^(呼びの番)＝開幕の 0 から 5% ずつ寄る（21 回目が台帳と合うかを出す）・助走の名目 GDP は四半期 0 の値で置く。
# 信用 cr＝2×credit−1（credit＝0.5＋0.5×cr・hdroom_s）。兌換の項 g＝0.5＋0.5×兌換の度合い（fiscal_s・同じ四半期の物価の段の後の値＝次の四半期の最初の月の行）。外した信用＝cr÷g。
import csv, sys, statistics as st
from collections import defaultdict
from multiprocessing import Pool
D = sys.argv[1]; SEEDS = [int(x) for x in sys.argv[2:]]
BANDS = [(1783, 1799), (1800, 1815), (1816, 1849), (1850, 1899), (1900, 1950)]
def band(y):
    for i, (a, b) in enumerate(BANDS):
        if a <= y <= b: return i
    return None
def rows(name, s, cols):
    with open(f"{D}/{name}_s{s}.tsv", encoding="utf-8", newline="") as f:
        r = csv.reader(f, delimiter="\t"); h = next(r); ix = [h.index(c) for c in cols]
        for x in r: yield [x[i] for i in ix]
def flow(L, cri, ri):
    N = len(L); wr = sum(x[ri] for x in L) / N; wc = sum(x[cri] for x in L) / N; ra = max(0, min(1, 1 - 0.6 * (1 - wc)))
    dem = [max(0, x[ri] - wr) * x[4] * x[3] * 0.02 for x in L]; sup = [0 if x[ri] > wr else (wr - x[ri]) * x[5] * 0.10 * x[3] for x in L]
    td, ts = sum(dem), sum(sup); tr = min(td, ts) * ra; return tr, [d / td * tr / x[3] if td > 0 else 0 for d, x in zip(dem, L)], td < ts
def step(F1, FL, bi, n, x, fp, a0, a1):   # 残高の差 ΔF＝前の ΔF×(1−0.15×(1−外した信用))＋前の基線の残高×0.15×(信用の差)＋新規の差。FL＝逃げの請求（助走こみ・後の側は動いた残高で数える）
    df = F1.get(n, 0.0); FL[(bi, 0)] += 0.15 * (1 - x[6]) * fp * x[3]; FL[(bi, 1)] += 0.15 * (1 - x[7]) * (fp + df) * x[3]
    F1[n] = df * (1 - 0.15 * (1 - x[7])) + fp * 0.15 * (x[7] - x[6]) + (a1 - a0)
def one(s):
    conv = {}
    for m, n, c in rows("fiscal", s, ["monthIndex", "nation", "convertibilityShare"]): conv[(int(m), n)] = float(c)
    nat = {}
    for q, n, g, d, fci, ab, rg in rows("nation", s, ["quarter", "nation", "nominalGdpPerYear", "govDebtStock", "foreignCapitalIn", "capitalAbroad", "realGdpPerYear"]): nat[(int(q), n)] = tuple(float(v or 0) for v in (g, d, fci, ab, rg))
    inv = defaultdict(list)
    for q, n, fx, sav, fl1, fl2, dst, abn in rows("invfin", s, ["quarter", "nation", "fxRate", "invSavPosPreStock", "capFlightGotInCall", "othFlightGotInCall", "fciNewFlowStockDelta", "abroadNewFlowStockDelta"]):
        inv[(int(q), n)].append((float(fx), float(sav), float(fl1) + float(fl2), float(dst), float(abn)))
    Q = defaultdict(list)
    for q, y, n, ga, lo, es, va, ho, we, cr, fr, pt, ret in rows("hdroom", s, ["quarter", "year", "nation", "gains", "losses", "est", "value", "holdMonth", "wearMonth", "credit", "facRate", "policyTerm", "ret"]):
        Q[int(q)].append((int(y), n, *map(float, (ga, lo, es, va, ho, we, cr, fr, pt, ret))))
    B = [defaultdict(float) for _ in BANDS]; res = [0.0, 0.0, 0]
    F1 = {}; prev = {}; run = [0.0, 0.0, 0.0, 0.0, 0, 0.0, 0.0]; FL = defaultdict(float); END = {0: "開幕", 67: "1799", 131: "1815", 267: "1849"}; end = {}   # F1＝外した時の外資の残高（国ごと・自国の通貨）を基線の残高の動きに差だけ足して積む
    for q in sorted(Q):
        last = {}; seq = defaultdict(list)
        for r in Q[q]: last[r[1]] = r; seq[r[1]].append(r)
        calls = max(len(v) for v in seq.values())
        for c in range(1, calls):              # 助走（四半期 0 だけ・最後の呼びの前まで）
            g = 1 - 0.5 * 0.95 ** c; L = []
            for n, v in seq.items():
                if (q, n) not in nat or len(inv.get((q, n), ())) != calls or len(v) != calls: continue
                _, _, ga, lo, es, va, ho, we, credit, fr, pt, ret = v[c - 1]; fx, sav, fl, dst, abn = inv[(q, n)][c - 1]
                cr = 2 * credit - 1; c2 = min(1.0, cr / g); cd2 = 0.5 + 0.5 * c2; fr2 = 12 * ((cd2 * (ga + es) - lo) / va - we) if va > 0 else 0.0
                L.append((0, n, 0, fx, nat[(q, n)][0] / 12, sav, cr, c2, ret, fr2 + pt / g, dst))
            _, d0, _ = flow(L, 6, 8); _, d1, _ = flow(L, 7, 9)
            for x, a0, a1 in zip(L, d0, d1):
                n = x[1]; fp = prev.get(n, 0.0); step(F1, FL, 0, n, x, fp, a0, a1); prev[n] = fp * (1 - 0.15 * (1 - x[6])) + x[10]
                run[0] += a0 * x[3]; run[1] += x[10] * x[3]
        L = []
        for n, r in last.items():
            y, _, ga, lo, es, va, ho, we, credit, fr, pt, ret = r
            if (q, n) not in nat or not inv.get((q, n)): continue
            g1 = conv.get((3 * q + 4, n)); g0 = conv.get((3 * q + 3, n))
            fx, sav, fl, dst, abn = inv[(q, n)][-1]
            cr = 2 * credit - 1; bc = max(0.0, min(1.0, 1 - 1.5 * max(0, ho * 12 - 0.024))); fxc = min(1.0, fx)
            gdp, debt, fci, ab, rg = nat[(q, n)]
            dt = max(0.0, min(1.0, 1 - min(9, debt / gdp if gdp > 0 else 9) / 3))
            if cr > 1e-9 and dt > 0.05 and g1 is not None:
                res[0] += abs(cr / (dt * fxc * bc) - (0.5 + 0.5 * g1)); res[1] += abs(cr / (dt * fxc * bc) - (0.5 + 0.5 * (g0 if g0 is not None else g1))); res[2] += 1
            if g1 is None: g1 = max(0.0, min(1.0, (cr / (dt * fxc * bc) - 0.5) * 2)) if cr > 1e-9 and dt * fxc * bc > 1e-9 else 1.0
            g = 0.5 + 0.5 * g1; c2 = min(1.0, cr / g) if cr > 0 else 0.0; cd2 = 0.5 + 0.5 * c2
            fr2 = 12 * ((cd2 * (ga + es) - lo) / va - we) if va > 0 else 0.0
            pt2 = pt / g; L.append((y, n, g1, fx, gdp / 12, sav, cr, c2, ret, fr2 + pt2, dst, fci, rg, bc, dt, abn))
        if not L: continue
        if q == 0:
            for x in L: run[2] += abs(x[2] - (1 - 0.95 ** calls)); run[3] = max(run[3], abs(x[2] - (1 - 0.95 ** calls))); run[4] += 1; run[5] += (prev.get(x[1], 0.0) * (1 - 0.15 * (1 - x[6])) + x[10]) * x[3]; run[6] += x[11] * x[3]
        f0, d0, bind0 = flow(L, 6, 8); f1, d1, bind1 = flow(L, 7, 9)
        bi = band(L[0][0])
        for x, a0, a1 in zip(L, d0, d1):
            step(F1, FL, bi, x[1], x, prev.get(x[1], 0.0), a0, a1); prev[x[1]] = x[11]
        if q in END: w0 = sum(x[11] * x[3] for x in L); end[END[q]] = 1 + sum(F1[x[1]] * x[3] for x in L) / w0
        i = band(L[0][0])
        if i is None: continue
        b = B[i]; b["q"] += 1; b["flow0"] += f0; b["flow1"] += f1; b["real"] += sum(x[10] * x[3] for x in L); b["dembind"] += bind0
        for x, a0, a1 in zip(L, d0, d1):
            b["n"] += 1; b["fci"] += x[11] * x[3]
            b["flt0"] += 0.15 * (1 - x[6]) * x[11] * x[3]; b["flt1"] += 0.15 * (1 - x[7]) * x[11] * x[3]
            if x[2] < 0.75: b["low"] += 1
            if x[2] < 0.05: b["zero"] += 1
            if x[6] <= 0: b["cr0"] += 1
            k = "L" if x[2] < 0.75 else "H"; b["c0"] += x[6]; b["c1"] += x[7]; b["dfl" + k] += 0.15 * (x[7] - x[6]) * x[11] * x[3]; b["dnw" + k] += (a1 - a0) * x[3]
            if x[2] < 0.75 and x[6] > 0:
                b["lowpos"] += 1; b["lowcr0"] += x[6]; b["lowcr1"] += x[7]; b["lowret0"] += x[8]; b["lowret1"] += x[9]; b["lowin0"] += a0 * x[3]; b["lowin1"] += a1 * x[3]; b["lowfx"] += x[3] < 1; b["lowfci"] += x[11] * x[3]
            if x[2] < 0.05 and x[3] >= 1: b["zerofx1"] += 1
    return s, B, res, end, run, dict(FL)
if __name__ == "__main__":
    with Pool(4) as p: R = p.map(one, SEEDS)
    r0 = sum(r[2][0] for r in R); r1 = sum(r[2][1] for r in R); rn = sum(r[2][2] for r in R)
    print(f"# 生 {D} 種 {SEEDS}\n# 兌換の項の逆算との差の平均：物価の段の後の値 {r0/rn:.5f}・前の値 {r1/rn:.5f}（行 {rn}）")
    print("期\t国の四半期\t兌換<0.75の割合\t兌換<0.05の割合\t信用0の割合\t兌換<0.75で信用が正の四半期\tその信用 今→外した後（倍）\tその率 今→後\tその国々への新規 今→後（倍）\t世界の新規の計算÷実際\t世界の新規 後÷今（種の最小〜最大）\t逃げの請求 後÷今\t需要側が縛る割合\t全ての国の信用 今→後\t逃げの減りのうち兌換0.75以上の国の割合\t新規の増えのうち同じ割合\t兌換<0.05で為替が1以上の割合\t兌換<0.75で為替が1未満の割合")
    for i, (a, z) in enumerate(BANDS):
        t = defaultdict(float)
        for _, B, *_ in R:
            for k, v in B[i].items(): t[k] += v
        per = [B[i]["flow1"] / B[i]["flow0"] for _, B, *_ in R if B[i]["flow0"] > 0]; lp = max(1, t["lowpos"])
        print(f"{a}-{z}\t{t['n']:.0f}\t{t['low']/t['n']:.4f}\t{t['zero']/t['n']:.4f}\t{t['cr0']/t['n']:.4f}\t{t['lowpos']:.0f}\t{t['lowcr0']/lp:.4f}→{t['lowcr1']/lp:.4f}（{t['lowcr1']/max(1e-12,t['lowcr0']):.3f}）\t{t['lowret0']/lp:.4f}→{t['lowret1']/lp:.4f}\t{t['lowin0']:.4g}→{t['lowin1']:.4g}（{t['lowin1']/max(1e-12,t['lowin0']):.3f}）\t{t['flow0']/max(1e-12,t['real']):.4f}\t{t['flow1']/max(1e-12,t['flow0']):.4f}（{min(per):.4f}〜{max(per):.4f}）\t{t['flt1']/max(1e-12,t['flt0']):.4f}\t{t['dembind']/t['q']:.3f}\t{t['c0']/t['n']:.4f}→{t['c1']/t['n']:.4f}\t{t['dflH']/max(1e-12,t['dflH']+t['dflL']):.3f}\t{t['dnwH']/(t['dnwH']+t['dnwL']) if abs(t['dnwH']+t['dnwL'])>1e-9 else 0:.3f}\t{t['zerofx1']/max(1,t['zero']):.3f}\t{t['lowfx']/lp:.3f}")
    print(f"# 助走 20 回の新規の計算÷実際 {sum(r[4][0] for r in R)/sum(r[4][1] for r in R):.4f}・21 回目の兌換の度合いと 1−0.95^21 の差：平均 {sum(r[4][2] for r in R)/sum(r[4][4] for r in R):.5f}・最大 {max(r[4][3] for r in R):.4f}・助走を積んだ基線の残高÷台帳の残高（四半期 0 の終わり） {sum(r[4][5] for r in R)/sum(r[4][6] for r in R):.4f}")
    for i, nm in ((0, "1783〜99 年（助走こみ）"), (1, "1800〜15 年")): v = [r[5][(i, 1)] / r[5][(i, 0)] for r in R]; print(f"# 逃げの請求 {nm} 後÷今（動いた残高で数える）：平均 {st.mean(v):.3f}（種 {min(v):.3f}〜{max(v):.3f}）")
    for k in ("開幕", "1799", "1815", "1849"): v = [r[3][k] for r in R if k in r[3]]; print(f"# 外資の残高（世界の和・金建て）{k + (' 年末' if k[0] == '1' else '（四半期 0 の終わり）')} 後÷今（助走から差だけを積む・産出と為替への動き返しなし）：平均 {st.mean(v):.3f}（種 {min(v):.3f}〜{max(v):.3f}）")
