# (1793) c236sq 在庫の差を〈1−√(在庫÷目標)〉へ：紙の台本（予言と記録の読み・門にしない）
# 呼び方：python -I -X utf8 read_sq.py <生のフォルダ> <種の起点> <種の数> [<比べる生のフォルダ>]
#   例：M＝E:/PoB_work/keep_1792/base_ins 1 10 ・ S11＝D:/PoB_work/keep_1792/a11 11 10
#   合流は腕の生を 4 番目に渡す（基線＝1 番目・腕＝4 番目＝同じ数え方で 2 本を並べる）。
# 読む表：nationgood_s（年末の州の和＝在庫÷需要は需要の月数）・pcost_s・pband_s。どれも最後の年（1950）。
# 在庫÷需要は TargetStockBuffer＝1 なので 在庫÷目標 と同じ（MarketFlow.TargetStockOf）。
import csv, math, os, sys, statistics as st

HEAP = ["火砲", "小銃", "建造物", "セメント", "機関車", "線路", "汽船"]
STAPLE6 = ["パン", "米", "野菜", "ジャガイモ", "トウモロコシ", "麦"]
K = 0.48 / 0.13   # FlowAdjustSpeed÷PriceAdjustSpeed（Coefficients.cs:8〜:9・値は変えない）


def rows(path):
    if not os.path.exists(path):
        return None
    with open(path, encoding="utf-8", newline="") as f:
        return list(csv.DictReader(f, delimiter="\t"))


def num(s):
    try:
        v = float(s)
        return v if math.isfinite(v) else None
    except (TypeError, ValueError):
        return None


def q(xs, p):
    xs = sorted(xs)
    if not xs:
        return float("nan")
    i = min(len(xs) - 1, max(0, int(round(p * (len(xs) - 1)))))
    return xs[i]


def rstar(qq):
    return (1 + K * (1 - qq) / (1 + qq)) ** 2


def read(d, s0, n):
    out = {"seeds": 0, "gt50": 0, "gt10": 0, "gt219": 0, "uN": 0, "uG1": 0, "pairs": 0, "tier": {}, "ukart": [], "heapSD": {g: [] for g in HEAP},
           "heapPD": {g: [] for g in HEAP}, "heapPR": {g: [] for g in HEAP}, "heapRstar": {g: [] for g in HEAP},
           "svcWater": [], "sot": [], "rest": [], "seatFill": [], "gapPos": 0, "gapNeg": 0, "gapN": 0,
           "band": 0, "flip": 0, "flipHeap": 0, "stShort": 0.0, "stDem": 0.0, "qlt1": 0, "qN": 0, "rstarAll": []}
    for s in range(s0, s0 + n):
        ng = rows(os.path.join(d, f"nationgood_s{s}.tsv"))
        if ng is None:
            continue
        out["seeds"] += 1
        last = max(int(r["year"]) for r in ng)
        for r in ng:
            if int(r["year"]) != last:
                continue
            dem, stock, prod = num(r["demandQty"]), num(r["stockQty"]), num(r["producedQty"])
            if dem is None or stock is None or not dem > 0:
                continue
            sd = stock / dem
            if r["tier"] == "Service":
                if r["good"] == "上下水道" and stock > 0:
                    out["svcWater"].append(sd)
                continue
            out["pairs"] += 1
            out["gt50"] += sd > 50
            out["gt10"] += sd > 10
            out["gt219"] += sd > R_NOREST   # (1793) 追記 3：止まる所の無い範囲 r＞(1＋0.48÷0.13)²
            out["tier"].setdefault(r["tier"], []).append(sd)
            if r["good"] in HEAP:
                out["heapSD"][r["good"]].append(sd)
                if prod is not None:
                    out["heapPD"][r["good"]].append(prod / dem)
            if r["good"] == "火砲" and r["nation"] == "イギリス":
                out["ukart"].append(sd)
        pc = rows(os.path.join(d, f"pcost_s{s}.tsv"))
        if pc:
            lastp = max(int(r["year"]) for r in pc)
            for r in pc:
                if int(r["year"]) != lastp:
                    continue
                if num(r["demandQty"]) is None or not num(r["demandQty"]) > 0:
                    continue
                v = num(r["stockOverTargetP50"]); v is not None and out["sot"].append(v)
                v = num(r["restStockOverTargetP50"]); v is not None and out["rest"].append(v)
                v = num(r.get("uP50"))
                if v is not None:
                    out["uN"] += 1; out["uG1"] += v > U_G1   # (1793) 追記 3：PcRestF の g≧1 の行
                a, b = num(r.get("uSeatP50")), num(r.get("fillSideP50"))
                if a is not None and b is not None and b > 0:
                    out["seatFill"].append(a / b)
                g = num(r.get("lnPriceCostGapP50"))
                if g is not None:
                    out["gapN"] += 1; out["gapPos"] += g > 0; out["gapNeg"] += g < 0
                mc, piv, pr = num(r["unitCostCapW"]), num(r["refTimesPlDemW"]), num(r["priceDemW"])
                if mc is not None and piv is not None and piv > 0 and mc > 0:
                    qq = mc / piv
                    out["qN"] += 1; out["qlt1"] += qq < 1
                    rs = rstar(qq) if qq < 1 else 1.0
                    out["rstarAll"].append(rs)
                    if r["good"] in HEAP:
                        out["heapRstar"][r["good"]].append(rs)
                if r["good"] in HEAP and pr is not None and piv is not None and piv > 0:
                    out["heapPR"][r["good"]].append(pr / piv)
        pb = rows(os.path.join(d, f"pband_s{s}.tsv"))
        if pb:
            for r in pb:
                bh, sf = num(r["bandHitMonths"]), num(r["signFlipMonths"])
                out["band"] += bh or 0; out["flip"] += sf or 0
                if r["good"] in HEAP:
                    out["flipHeap"] += sf or 0
                if r["good"] in STAPLE6:
                    out["stShort"] += num(r["shortageQtyYear"]) or 0; out["stDem"] += num(r["demandQtyYear"]) or 0
    return out


R_NOREST = (1 + 0.48 / 0.13) ** 2   # ≒21.9（PriceAdjustSpeed 0.13・FlowAdjustSpeed 0.48）
U_G1 = 2 / (0.48 / 0.13 * 0.5 - 0.5)   # ≒1.486（SupplySlope 0.5 で g＝1）


def med(xs):
    return st.median(xs) if xs else float("nan")


def show(tag, o):
    p = lambda *a: print(tag, *a, sep="\t")
    p("seeds", o["seeds"], "pairs(財×国・役務を除く・需要>0・最後の年)", o["pairs"])
    p("在庫÷需要>50", o["gt50"], ">10", o["gt10"], ">21.9（止まる所なし）", o["gt219"])
    p("pcost uP50>1.486（g≧1・PcRestF が 0）", o["uG1"], "n", o["uN"])
    for t, xs in sorted(o["tier"].items()):
        p("層", t, "n", len(xs), "中央", f"{med(xs):.3g}", "90%点", f"{q(xs, 0.9):.3g}")
    p("英の火砲 在庫÷需要（種ごと）", " ".join(f"{x:.3g}" for x in o["ukart"]))
    for g in HEAP:
        p("山の財", g, "在庫÷需要の中央", f"{med(o['heapSD'][g]):.3g}", "産出÷需要の中央", f"{med(o['heapPD'][g]):.3g}",
          "値段÷参照×物価の中央", f"{med(o['heapPR'][g]):.3g}", "紙の r*の中央", f"{med(o['heapRstar'][g]):.3g}")
    p("上下水道（役務）在庫>0 の件", len(o["svcWater"]), "在庫÷需要の中央", f"{med(o['svcWater']):.3g}")
    p("pcost stockOverTargetP50 の中央", f"{med(o['sot']):.3g}", "restStockOverTargetP50 の中央", f"{med(o['rest']):.3g}")
    p("pcost uSeatP50÷fillSideP50 の中央", f"{med(o['seatFill']):.4g}", "n", len(o["seatFill"]))
    p("pcost lnPriceCostGapP50 正", o["gapPos"], "負", o["gapNeg"], "n", o["gapN"])
    p("紙 q＝mc÷支点 <1 の件", o["qlt1"], "n", o["qN"], "r*の中央", f"{med(o['rstarAll']):.3g}", "r*の最大", f"{max(o['rstarAll']) if o['rstarAll'] else float('nan'):.3g}")
    p("pband bandHitMonths の和", int(o["band"]), "signFlipMonths の和", int(o["flip"]), "うち山の財", int(o["flipHeap"]))
    p("主食6財 品切れ÷需要（pband の年の和）", f"{o['stShort'] / o['stDem'] if o['stDem'] > 0 else float('nan'):.4g}")


def main():
    d, s0, n = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    b = read(d, s0, n)
    show("基線", b)
    if len(sys.argv) > 4:
        a = read(sys.argv[4], s0, n)
        show("腕", a)
        if b["gt50"] > 0:
            print("予言1 在庫÷需要>50 の減り", f"{1 - a['gt50'] / b['gt50']:.3f}", "（7 割以上の向き＝0.7 以上）", sep="\t")
        ua = med(a["ukart"])
        print("予言2 英の火砲 在庫÷需要の中央", f"{ua:.3g}", "（30 未満）", sep="\t")


if __name__ == "__main__":
    main()
