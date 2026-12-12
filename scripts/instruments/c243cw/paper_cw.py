# (1817) c243cw 紙の台本：置く前の州でも資本家の値打ち W に席を数える線（2 の 57）の予言と腕の数え。
# 呼び方: python -I -X utf8 paper_cw.py <基線の生> <種の起点> <種の数> [<腕の生>]
#   M＝E:/PoB_work/keep_1813/base_ins 1 10 / S11＝E:/PoB_work/keep_1809/a11 11 10（腕の生を足すと同じ数えを腕にも掛けて並べる）
# 読む表：class_s（open と warm の行＝助走の前と後）・fslot_s（州・四半期）・merch_s（州・四半期・本国格）。
# 数える物（種の中央・予言の行は基線だけ）：
#  ① 置く前の州の割合（年の最初の四半期で、Eligible の工場はあるが、その年までに頭数が一度も立っていない州の割合と取り分の割合）＝〈推〉（置きの旗は表に無い＝頭数で近似）。助走の中は全ての州が置く前（作りの上の事実）。
#  ② 助走の終わり（1783 年の最初の四半期）の席の部分÷資本家の持ち金（州の和の比と州の中央）。席の部分＝(scaleSum−builtScaleSum)×PB×bundleCostMean
#     ＝持ち主を問わない Eligible の民間の席の上界（持ち主が資本家の層の席だけを数える式より大きいか等しい）。
#  ③ 昇る商人の縮み＝Σ商人×frac(a, 資本家＋商人, 持ち金＋席の部分) ÷ Σ商人×frac(a, 資本家＋商人, 持ち金)（同じ盤面・1783 年の 4 四半期・paper_cr.py の frac と同じ式）。
#     予言の warm_資本家K＝open＋(warm−open)×縮み（助走の 20 四半期の昇格が同じ比で縮むと見る近似＝〈推〉）。席の部分を 0 にした形（μ1＝今の式）では縮み＝1。
import csv, sys, statistics as st
from collections import defaultdict

PB = 12.61


def rows(path):
    with open(path, encoding="utf-8", newline="") as f:
        yield from csv.DictReader(f, delimiter="\t")


def fl(d, k):
    try:
        return float(d[k])
    except (KeyError, ValueError, TypeError):
        return float("nan")


def med(v):
    v = [x for x in v if x == x]
    return st.median(v) if v else float("nan")


def frac(a, n, w):
    if not (a > 0):
        return 0.0
    an = a * n
    return 1.0 if not (w > 0) else an / (w + an)


def seed_stats(raw, s):
    out = {}
    ow = defaultdict(float)
    for d in rows(f"{raw}/class_s{s}.tsv"):
        if d["time"] in ("open", "warm") and d["className"] == "資本家":
            ow[d["time"]] += fl(d, "sizeK")
    out["open_資本家K"] = ow["open"]; out["warm_資本家K"] = ow["warm"]
    seat = {}
    first_q = None
    ever = set(); tot = {}
    yr_stats = {}
    for d in rows(f"{raw}/fslot_s{s}.tsv"):
        qq = int(d["quarter"]); y = int(d["year"]); key = (d["nation"], d["region"])
        if first_q is None or qq < first_q:
            first_q = qq
        nf = fl(d, "nFactories"); hs = fl(d, "headsSum"); sc = fl(d, "scaleSum")
        if hs > 0:
            ever.add(key)
        if y in (1783, 1800, 1850, 1900) and (y, key) not in yr_stats and nf > 0:
            yr_stats[(y, key)] = (key in ever, sc if sc == sc else 0.0)
        if qq <= 3:
            seat[(key, qq)] = (fl(d, "scaleSum") - fl(d, "builtScaleSum"), PB * fl(d, "bundleCostMean"))
    for y in (1783, 1800, 1850, 1900):
        v = [(e, sc) for (yy, _), (e, sc) in yr_stats.items() if yy == y]
        n = len(v); un = sum(1 for e, _ in v if not e)
        st_all = sum(sc for _, sc in v); st_un = sum(sc for e, sc in v if not e)
        out[f"unplacedRegionShare_{y}"] = un / n if n else float("nan")
        out[f"unplacedScaleShare_{y}"] = st_un / st_all if st_all > 0 else float("nan")
    sumSeat = sumSav = 0.0; ratios = []
    riseOld = riseNew = 0.0
    for d in rows(f"{raw}/merch_s{s}.tsv"):
        qq = int(d["quarter"])
        if qq > 3:
            break
        if d["tier"] != "Core":
            continue
        sv = seat.get(((d["nation"], d["region"]), qq))
        if sv is None:
            continue
        ck = fl(d, "capitalistK"); cs = fl(d, "capitalistSavPerCap")
        capSav = ck * cs if (ck == ck and cs == cs and ck > 0) else 0.0
        sval = max(0.0, sv[0]) * sv[1] if (sv[0] == sv[0] and sv[1] == sv[1]) else 0.0
        if qq == 0:
            sumSeat += sval; sumSav += capSav
            if capSav > 0:
                ratios.append(sval / capSav)
        mk = fl(d, "merchantK"); a = fl(d, "merchSavPerCapAtGate")
        if not (mk > 0) or not (a == a):
            continue
        n = (ck if ck == ck else 0.0) + mk
        riseOld += mk * frac(a, n, capSav)
        riseNew += mk * frac(a, n, capSav + sval)
    out["warmSeatOverSav_sum"] = sumSeat / sumSav if sumSav > 0 else float("nan")
    out["warmSeatOverSav_regionMedian"] = med(ratios)
    shrink = riseNew / riseOld if riseOld > 0 else float("nan")
    out["riseShrink_1783"] = shrink
    out["pred_warm_資本家K"] = ow["open"] + (ow["warm"] - ow["open"]) * shrink
    return out


def run(raw, s0, ns):
    per = [seed_stats(raw, s) for s in range(s0, s0 + ns)]
    keys = sorted({k for p in per for k in p})
    return {k: med([p.get(k, float("nan")) for p in per]) for k in keys}


def main():
    raw, s0, ns = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    arm = sys.argv[4] if len(sys.argv) > 4 else None
    b = run(raw, s0, ns)
    a = run(arm, s0, ns) if arm else {}
    print(f"# 種 {s0}..{s0 + ns - 1}・基線 {raw}" + (f"・腕 {arm}" if arm else "") + "（種の中央）")
    print("key\tbase\tarm\tarm/base")
    for k in sorted(b):
        x = b[k]; y = a.get(k, float("nan"))
        r = y / x if (x == x and y == y and x != 0) else float("nan")
        print(f"{k}\t{x:.6g}\t{y:.6g}\t{r:.4g}")


if __name__ == "__main__":
    main()
