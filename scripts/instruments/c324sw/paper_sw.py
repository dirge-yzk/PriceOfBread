# -*- coding: utf-8 -*-
"""(2143) c324sw 紙の台本：席の配りの重み SlotWeight から前の月の比の掛け直しを外す線の予言と記録の数え。

使い方: python -I -X utf8 paper_sw.py <生のフォルダ> <種の起点> <種の終わり> [<名札>]
  合流は M（種 1〜10）と S11（種 11〜20）に同じ台本をそのまま掛ける。基線（keep_2142/base_ins）と腕を同じ数え方で並べる。
  門ではない（門は単体の機構の試験 SlotWeightOnceTests と止める線）。ここの数は全て記録。

[A] 単体の盤の手の算術（試験 SlotWeightOnceTests の G1・G2 と同じ盤）：新の規則・旧の規則・突然変異 M1〜M3 の分けを並べ、
    旧の規則（旗 0 に当たる＝何もしない実装）で G1 の期待が外れることを紙で確かめる。
[B] 生 prodcap_s の静的な見積もり（州×四半期ごとに、工場の行＝class F・isRgo 0・profitFactor＞0 を候補とみなす近似）：
    儲けの代わりに profitFactor を置く〈近似〉。埋まり＝席が正なら min(1, output×lastInputFill÷capacity)（負・NaN は 1）、席 0 は 1。
    旧の重み＝m×f×埋まり・新の重み＝席が正なら m×埋まり／席 0 なら m×f。州の中の分けの差（半分の L1）と、f＜0.999 の工場・席 0 の工場への割合。
[C] 計器 slotw_s があれば（腕の生）その集計（計器が同じ盤面で旧と新の規則を数えた物）。
"""
import csv, math, os, sys
from collections import defaultdict


def board(rows, rule):
    """rows: (scale, m, f, output, capacity)。rule: new / old / M1 / M2 / M3。分けを返す。"""
    w = []
    for sc, m, f, out, cap in rows:
        if sc > 0:
            u = out * f / cap if cap > 0 else 0.0
            fill = u if u < 1.0 else 1.0
            if not (fill >= 0):
                fill = 1.0
        else:
            fill = 1.0
        if rule in ("old", "M1"):
            x = m * f if (m > 0 and f > 0) else 0.0
            x *= fill
        elif rule == "new":
            g = fill if sc > 0 else f
            x = m * g if (m > 0 and g > 0) else 0.0
        elif rule == "M2":   # 席 0 も埋まりだけ（比を読まない）
            x = m * fill if m > 0 and fill > 0 else 0.0
        elif rule == "M3":   # 席が正に埋まりも f も掛けない
            g = 1.0 if sc > 0 else f
            x = m * g if (m > 0 and g > 0) else 0.0
        w.append(x)
    s = sum(w)
    return [x / s for x in w] if s > 1e-12 else [1.0 / len(w)] * len(w)


def part_a():
    print("[A] 単体の盤（G1：A 席 1・f 0.5・産出 1・能力 1／B 席 1・f 1・産出 0.8・能力 1／C 席 0・f 0.4。儲けは全て 1）")
    g1 = [(1.0, 1.0, 0.5, 1.0, 1.0), (1.0, 1.0, 1.0, 0.8, 1.0), (0.0, 1.0, 0.4, 0.0, 0.0)]
    g2 = [(1.0, 1.0, 1.0, 0.5, 1.0), (1.0, 1.0, 1.0, 0.8, 1.0), (0.0, 1.0, 1.0, 0.0, 0.0)]
    exp1 = board(g1, "new")
    exp2 = board(g2, "new")
    print("  期待（新）G1 = " + " ".join("%.12f" % x for x in exp1) + "  （手：0.5/1.7・0.8/1.7・0.4/1.7）")
    print("  期待（新）G2 = " + " ".join("%.12f" % x for x in exp2) + "  （手：0.5/2.3・0.8/2.3・1/2.3）")
    for rule in ("old", "M2", "M3"):
        a = board(g1, rule); b = board(g2, rule)
        r1 = "赤" if max(abs(x - y) for x, y in zip(a, exp1)) > 1e-9 else "緑"
        r2 = "赤" if max(abs(x - y) for x, y in zip(b, exp2)) > 1e-9 else "緑"
        name = {"old": "旧の規則（旗 0 に当たる・M1）", "M2": "M2 席 0 も埋まりだけ", "M3": "M3 席が正に何も掛けない"}[rule]
        print("  %s：G1 %s（%s）・G2 %s（%s）" % (name, r1, " ".join("%.6f" % x for x in a), r2, " ".join("%.6f" % x for x in b)))


def fnum(s):
    try:
        return float(s)
    except ValueError:
        return float("nan")


def part_b(raw, s0, s1):
    print("[B] 生 prodcap_s の静的な見積もり（近似：儲け＝profitFactor）")
    tot = defaultdict(float)
    dis_list = []
    for seed in range(s0, s1 + 1):
        p = os.path.join(raw, "prodcap_s%d.tsv" % seed)
        if not os.path.exists(p):
            print("  種 %d：prodcap_s が無い" % seed)
            continue
        groups = defaultdict(list)
        nrow = nlow = npos = 0
        with open(p, encoding="utf-8", newline="") as fh:
            rd = csv.reader(fh, delimiter="\t")
            hd = next(rd)
            ix = {k: i for i, k in enumerate(hd)}
            for r in rd:
                if r[ix["class"]] != "F" or r[ix["isRgo"]] != "0":
                    continue
                m = fnum(r[ix["profitFactor"]]); sc = fnum(r[ix["scale"]]); f = fnum(r[ix["lastInputFill"]])
                if not (m > 0) or not (sc >= 0):
                    continue
                nrow += 1
                if sc > 0:
                    npos += 1
                    if f < 0.999:
                        nlow += 1
                groups[(r[ix["year"]], r[ix["q"]], r[ix["ownerNation"]], r[ix["region"]])].append(
                    (sc, m, f, fnum(r[ix["output"]]), fnum(r[ix["capacity"]])))
        g_used = 0; d_sum = 0.0
        lo_old = lo_new = z_old = z_new = 0.0
        for rows in groups.values():
            if len(rows) < 2:
                continue
            o = board(rows, "old"); n = board(rows, "new")
            d = 0.5 * sum(abs(a - b) for a, b in zip(o, n))
            g_used += 1; d_sum += d; dis_list.append(d)
            for (sc, m, f, out, cap), a, b in zip(rows, o, n):
                if f < 0.999:
                    lo_old += a; lo_new += b
                if not (sc > 0):
                    z_old += a; z_new += b
        tot["g"] += g_used; tot["d"] += d_sum; tot["lo_old"] += lo_old; tot["lo_new"] += lo_new
        tot["z_old"] += z_old; tot["z_new"] += z_new; tot["rows"] += nrow; tot["pos"] += npos; tot["low"] += nlow
        print("  種 %d：工場の行 %d（席が正 %d・そのうち f＜0.999 %d）・州×四半期 %d・分けの差の平均 %.4f・f＜0.999 への割合の和 旧 %.1f→新 %.1f・席 0 への割合の和 旧 %.1f→新 %.1f"
              % (seed, nrow, npos, nlow, g_used, d_sum / g_used if g_used else float("nan"), lo_old, lo_new, z_old, z_new))
    if tot["g"] > 0:
        dis_list.sort()
        q = lambda x: dis_list[min(len(dis_list) - 1, int(x * len(dis_list)))]
        print("  合計：州×四半期 %d・分けの差 平均 %.4f（中央 %.4f・90%% %.4f・最大 %.4f）・f＜0.999 への割合 旧 %.4f→新 %.4f（州×四半期あたり）・席 0 への割合 旧 %.4f→新 %.4f・席が正の行のうち f＜0.999 の比 %.4f"
              % (tot["g"], tot["d"] / tot["g"], q(0.5), q(0.9), dis_list[-1], tot["lo_old"] / tot["g"], tot["lo_new"] / tot["g"],
                 tot["z_old"] / tot["g"], tot["z_new"] / tot["g"], tot["low"] / tot["pos"] if tot["pos"] else float("nan")))


def part_c(raw, s0, s1):
    have = [s for s in range(s0, s1 + 1) if os.path.exists(os.path.join(raw, "slotw_s%d.tsv" % s))]
    if not have:
        print("[C] 計器 slotw_s は無い（基線の生には無い＝この線で足す表）")
        return
    print("[C] 計器 slotw_s（同じ盤面で旧と新の規則を計器が数えた物）")
    n = 0; d = lo_o = lo_n = z_o = z_n = 0.0; nan = 0
    for s in have:
        with open(os.path.join(raw, "slotw_s%d.tsv" % s), encoding="utf-8", newline="") as fh:
            rd = csv.DictReader(fh, delimiter="\t")
            for r in rd:
                x = fnum(r["dis"])
                if not (x == x):
                    nan += 1
                    continue
                n += 1; d += x
                lo_o += fnum(r["lowOld"]); lo_n += fnum(r["lowNew"]); z_o += fnum(r["zeroOld"]); z_n += fnum(r["zeroNew"])
    if n:
        print("  種 %s：行 %d（重みの和が 0 の行 %d）・分けの差の平均 %.4f・f＜1 への割合 旧 %.4f→新 %.4f・席 0 への割合 旧 %.4f→新 %.4f"
              % (",".join(map(str, have)), n, nan, d / n, lo_o / n, lo_n / n, z_o / n, z_n / n))


def main():
    raw, s0, s1 = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    label = sys.argv[4] if len(sys.argv) > 4 else os.path.basename(raw.rstrip("/\\"))
    print("(2143) c324sw 紙の台本 名札=%s 生=%s 種 %d〜%d" % (label, raw, s0, s1))
    part_a()
    part_b(raw, s0, s1)
    part_c(raw, s0, s1)


if __name__ == "__main__":
    main()
