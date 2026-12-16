# (1806) c240cr 紙の台本：昇格を〈持ち金の比〉で連続にする線（戊）の基線の数えと予言・腕の数え。
# 呼び方: python -I -X utf8 paper_cr.py <基線の生> <種の起点> <種の数> [<腕の生>]
#   例: M＝D:/PoB_work/keep_1805/base_ins 1 10 / S11＝E:/PoB_work/keep_1805/a11 11 10
# 読む表：class_s（国×層・四半期）・clsflow_s（国×層・四半期）・merch_s（州・四半期）・fslot_s（州・四半期）。
# 予言（基線の生だけで出す）：商人は州ごと（merch_s の商人の 1 人あたり貯蓄・資本家の人数と 1 人あたり貯蓄・fslot_s の民間の席×P）、
# 職人と専門職は国ごとの近似（class_s の層の 1 人あたり貯蓄・資本家の貯蓄×(1＋席の値打ち÷資本家の貯蓄の国の比)）。
# P＝席 1 つの値段＝SlotBundleCount×(1＋工賃の率)×束の費用（fslot_s の bundleCostMean）。B×(1＋w)＝PB は既定の係数で 12.61。
# 腕の生を渡すと、同じ数えを腕にも掛けて並べる（予言の行は基線だけ）。
import csv, sys, statistics as st
from collections import defaultdict

RATE = 0.01
PB = 12.61
MAJ = ["イギリス", "フランス", "アメリカ", "日本", "プロイセン"]
PROF = ["技師", "教師", "官僚", "医者", "研究者"]
MIDDLE = ["商人", "技師", "官僚"]
PER = [(1783, 1783), (1783, 1800), (1801, 1850), (1851, 1900), (1901, 1950)]


def rows(path):
    with open(path, encoding="utf-8", newline="") as f:
        yield from csv.DictReader(f, delimiter="\t")


def fl(d, k):
    try:
        v = float(d[k])
    except (KeyError, ValueError, TypeError):
        return float("nan")
    return v


def med(v):
    v = [x for x in v if x == x]
    return st.median(v) if v else float("nan")


def q(v, p):
    v = sorted(x for x in v if x == x)
    if not v:
        return float("nan")
    return v[min(len(v) - 1, int(p * len(v)))]


def frac(a, n, w):
    # x÷(1＋x)＝a·N÷(W＋a·N)・a≦0 は 0・W≦0 は極限の 1
    if not (a > 0):
        return 0.0
    an = a * n
    return 1.0 if not (w > 0) else an / (w + an)


def seed_stats(raw, s, predict):
    out = {}
    # class_s：国×年の最後の四半期の行
    cls = {}
    for d in rows(f"{raw}/class_s{s}.tsv"):
        if not d["time"].startswith("q"):
            continue
        cls[(d["nation"], int(d["year"]), d["className"])] = (fl(d, "sizeK"), fl(d, "savingsStock"))
    # (1806) 腕の前の反証 所見 1：助走（warm＝助走の後・open＝助走の前）の層の人数＝助走の中の昇格を見る（腕を渡せば arm/base）
    ow = defaultdict(float)
    for d in rows(f"{raw}/class_s{s}.tsv"):
        if d["time"] in ("open", "warm") and d["className"] in ("資本家", "商人", "職人", "技師", "教師", "官僚", "医者"):
            ow[(d["time"], d["className"])] += fl(d, "sizeK")
    for cn in ("資本家", "商人", "職人", "技師", "教師", "官僚", "医者"):
        o, w = ow.get(("open", cn), 0.0), ow.get(("warm", cn), 0.0)
        out[f"warm_{cn}K"] = w
        out[f"warmOverOpen_{cn}"] = w / o if o > 0 else float("nan")
    nat_year = defaultdict(lambda: [0.0, 0.0])
    for (n, y, c), (k, sv) in cls.items():
        a = nat_year[(n, y)]
        a[0] += k
        if c == "資本家":
            a[1] += k
    for y in (1800, 1850, 1900, 1930):
        tw = cw = 0.0
        for n in MAJ:
            a = nat_year.get((n, y))
            if a and a[0] > 0:
                out[f"capShare_{n}_{y}"] = a[1] / a[0]
        for (n, yy), a in nat_year.items():
            if yy == y:
                tw += a[0]; cw += a[1]
        out[f"capShare_world_{y}"] = cw / tw if tw > 0 else float("nan")
    for n in MAJ + ["world"]:
        m = 0.0
        for (nn, y, c), (k, sv) in cls.items():
            if y == 1900 and c in MIDDLE and (n == "world" or nn == n):
                m += k
        out[f"middle1900K_{n}"] = m
    # clsflow_s：昇格の列の期ごとの和（千人）
    per = PER
    cols = ["riseOutK", "riseFromMiddleK", "riseFromMerchantK", "riseFromArtisanK"]
    acc = defaultdict(float)
    for d in rows(f"{raw}/clsflow_s{s}.tsv"):
        if d.get("phase") == "1": continue   # (1946) 助走の行は数えない
        y = int(d["year"])
        for a, b in per:
            if a <= y <= b:
                for c in cols:
                    v = fl(d, c)
                    if v == v:
                        acc[(c, a, b)] += v
    for (c, a, b), v in acc.items():
        out[f"{c}_{a}_{b}"] = v
    # merch_s と fslot_s：州×四半期
    seat = {}
    for d in rows(f"{raw}/fslot_s{s}.tsv"):
        key = (d["nation"], d["region"], int(d["quarter"]))   # fslot_s の quarter は通しの番号で merch_s より 1 つ前（同じ四半期の終わり）
        seat[key] = (fl(d, "scaleSum") - fl(d, "builtScaleSum"), PB * fl(d, "bundleCostMean"))
    capk = defaultdict(dict)   # (国, 州) → 四半期 → 資本家の千人（本国格）
    capm = defaultdict(lambda: [0.0, 0.0])
    fr_open, fr_y = [], defaultdict(list)
    newM = defaultdict(float); oldZeroN = oldZeroRise = 0
    seatShare = defaultdict(lambda: [0.0, 0.0])   # (国, 年) → [席の値打ち, 資本家の貯蓄]
    for d in rows(f"{raw}/merch_s{s}.tsv"):
        if d["tier"] != "Core":
            continue
        qq = int(d["quarter"]); y = int(d["year"])
        ck = fl(d, "capitalistK"); cs = fl(d, "capitalistSavPerCap")
        capk[(d["nation"], d["region"])][qq] = ck if ck == ck else 0.0
        if y in (1800, 1850, 1900, 1930) and qq % 4 == 3:
            m = capm[y]
            if ck == ck: m[0] += ck
            if ck == ck and cs == cs: m[1] += ck * cs
        if not predict:
            continue
        sv = seat.get((d["nation"], d["region"], qq - 1)) or seat.get((d["nation"], d["region"], qq))
        if sv is None or not (sv[1] == sv[1]):
            continue
        sval = max(0.0, sv[0]) * sv[1] if sv[0] == sv[0] else 0.0
        capSav = ck * cs if (ck == ck and cs == cs and ck > 0) else 0.0
        a2 = seatShare[(d["nation"], y)]; a2[0] += sval; a2[1] += capSav
        mk = fl(d, "merchantK"); a = fl(d, "merchSavPerCapAtGate")
        if not (mk > 0) or not (a == a):
            continue
        f = frac(a, (ck if ck == ck else 0.0) + mk, capSav + sval)
        if 1784 <= y <= 1800:
            fr_open.append(f)
        if y in (1840, 1900, 1930):
            fr_y[y].append(f)
        newM[y] += RATE * mk * f
        if fl(d, "merchCapRiseOut") == 0:
            oldZeroN += 1
            if f > 0:
                oldZeroRise += 1
    for y, m in capm.items():
        out[f"merchCapK_{y}"] = m[0]
        out[f"merchCapSavPerCap_{y}"] = m[1] / m[0] if m[0] > 0 else float("nan")
    # 戻り：山の 2 割を割った本国格の州のうち、底の 80 四半期後に底より多い州の割合
    hit = rec = 0
    for key, ser in capk.items():
        qs = sorted(ser)
        if not qs:
            continue
        pk = 0.0; low_q = None
        for qq in qs:
            v = ser[qq]
            if v > pk:
                pk = v
            elif pk > 0 and v < 0.2 * pk:
                low_q = qq
                break
        if low_q is None:
            continue
        tail = [qq for qq in qs if low_q <= qq <= low_q + 40]
        bq = min(tail, key=lambda z: ser[z])
        if bq + 80 > qs[-1]:
            continue
        hit += 1
        if ser.get(bq + 80, 0.0) > ser[bq]:
            rec += 1
    out["recov_hit"] = hit; out["recov_up"] = rec
    if predict:
        out["frac_open_p10"] = q(fr_open, 0.1); out["frac_open_p50"] = q(fr_open, 0.5); out["frac_open_p90"] = q(fr_open, 0.9)
        for y, v in fr_y.items():
            out[f"frac_{y}_p50"] = q(v, 0.5)
        out["oldZero_share_rising"] = oldZeroRise / oldZeroN if oldZeroN else float("nan")
        for a, b in per:
            out[f"predMerchK_{a}_{b}"] = sum(v for y, v in newM.items() if a <= y <= b)
        # 職人と専門職：国×年の近似（年の最後の四半期・年あたり 4 四半期）
        predA = defaultdict(float); predP = defaultdict(float); first4 = 0.0; cap0 = 0.0
        years = sorted({y for (_, y, _) in cls})
        for (n, y, c), (k, sv) in cls.items():
            if c != "資本家" or not (k > 0):
                continue
            ss = seatShare.get((n, y))
            ratio = ss[0] / ss[1] if ss and ss[1] > 0 else 0.0
            W = sv * (1.0 + ratio)
            for cc in ["職人"] + PROF:
                t = cls.get((n, y, cc))
                if not t or not (t[0] > 0):
                    continue
                f = frac(t[1] / t[0], k + t[0], W)
                v = 4 * RATE * t[0] * f
                if cc == "職人":
                    predA[y] += v
                else:
                    predP[y] += v
                if y == 1783:
                    first4 += v
            if y == 1783:
                cap0 += k
        for a, b in per:
            out[f"predArtisanK_{a}_{b}"] = sum(v for y, v in predA.items() if a <= y <= b)
            out[f"predMiddleK_{a}_{b}"] = sum(v for y, v in predP.items() if a <= y <= b)
        first4 += sum(v for y, v in newM.items() if y == 1783)
        out["open1783_inflowK"] = first4
        out["open1783_inflow_over_capK"] = first4 / cap0 if cap0 > 0 else float("nan")
    return out


def run(raw, s0, ns, predict):
    per = [seed_stats(raw, s, predict) for s in range(s0, s0 + ns)]
    keys = sorted({k for p in per for k in p})
    return {k: med([p.get(k, float("nan")) for p in per]) for k in keys}, per


def main():
    raw, s0, ns = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    arm = sys.argv[4] if len(sys.argv) > 4 else None
    b, bper = run(raw, s0, ns, True)
    a = run(arm, s0, ns, False)[0] if arm else {}
    print(f"# 種 {s0}..{s0 + ns - 1}・基線 {raw}" + (f"・腕 {arm}" if arm else "") + "（種の中央）")
    print("key\tbase" + ("\tarm\tarm/base" if arm else ""))
    for k in sorted(b):
        line = f"{k}\t{b[k]:.6g}"
        if arm:
            v = a.get(k, float("nan"))
            line += f"\t{v:.6g}\t" + (f"{v / b[k]:.4g}" if b[k] not in (0, 0.0) and b[k] == b[k] and v == v else "nan")
        print(line)
    hit = sum(p.get("recov_hit", 0) for p in bper); up = sum(p.get("recov_up", 0) for p in bper)
    print(f"recov_total_base\t{up}/{hit}")


if __name__ == "__main__":
    main()
