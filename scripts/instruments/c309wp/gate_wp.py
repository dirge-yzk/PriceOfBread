# (2087) c309wp 線 紙の 1 回目（家内工業の行に紙〈木 2.0＋農業労働力〉を足す）の紙の台本＝記録と予言の数え方を基線と腕に同じ形で掛ける。
# 雛形は scripts/instruments/c308lm/gate_lm.py（数え方の形を写した・読む表と財が違う）。
# 呼び方：python -I -X utf8 scripts/instruments/c309wp/gate_wp.py <基線の生> <腕の生> <種の起点> [種の数=10]
#   例（M）：  ... E:/PoB_work/keep_2085/base_ins <腕の ins> 1
#   例（S11）：... E:/PoB_work/keep_2085/a11 <腕の a11> 11
# 読む表（計器つきの生・<表>_s<種>.tsv）：recipeout（作り方ごとの産出）・nationgood（国×財の産出・需要・値段）。
# 割合の量は recipeout の outputSum（＝作り手の Output の和＝その月に市場へ入った量・gate_lm と同じ量）。
# 働きの観測 W1：1800 年の日本で家内工業の紙の産出が正の種の数（基線は 0 種＝効きの無い形では働きが無いことの確かめ）。
# 記録 R1（設計 1-3 の止める線を記録へ下ろした物）：1850 年の英か仏で、紙の産出のうち家内工業の割合が 0.5 を超えた（種・国）の件数と、10 種の中央値。
# 記録 R2（同上）：1850 年の日本の主食の産出の比（腕÷基線・tier Staple の producedQty の和）が 0.97 未満の種の数と中央値。
# 予言（記録だけ・採否に使わない）：P1 紙のうち家内工業の割合・P2 紙の値段の比（1800 年）・P3 日本の主食の産出の比（1850 年）・P4 日本の紙の作った量÷需要（記録）。
# 出力は LF（バイトで書く）。
import sys, os, math, statistics

HH = "家内工業"
PAPER = "紙"
NATS = ("日本", "清", "イギリス", "フランス")
UKFR = ("イギリス", "フランス")


def rows(path):
    if not os.path.exists(path):
        return None
    with open(path, "rb") as f:
        lines = f.read().decode("utf-8").splitlines()
    if not lines:
        return []
    head = lines[0].split("\t")
    out = []
    for ln in lines[1:]:
        if not ln or ln.startswith("year\t") or ln.startswith("quarter\t"):
            continue
        out.append(dict(zip(head, ln.split("\t"))))
    return out


def fnum(x):
    try:
        return float(x)
    except (TypeError, ValueError):
        return math.nan


def paper_split(d, seed):
    # (国, 年) -> [家内工業でない産出, 家内工業の産出]
    rs = rows(os.path.join(d, f"recipeout_s{seed}.tsv"))
    if rs is None:
        return None
    acc = {}
    for r in rs:
        if r.get("good") != PAPER:
            continue
        try:
            y = int(r["year"])
        except (KeyError, ValueError):
            continue
        v = fnum(r.get("outputSum"))
        if not math.isfinite(v):
            continue
        a = acc.setdefault((r["nation"], y), [0.0, 0.0])
        a[1 if r.get("recipe") == HH else 0] += v
    return acc


def hh_share(a):
    if a is None:
        return math.nan
    tot = a[0] + a[1]
    return a[1] / tot if tot > 0 else math.nan


def ng_rows(d, seed):
    return rows(os.path.join(d, f"nationgood_s{seed}.tsv"))


def ng_val(rs, nation, year, good, col):
    if rs is None:
        return math.nan
    for r in rs:
        if r.get("nation") == nation and r.get("good") == good and r.get("year") == str(year):
            return fnum(r.get(col))
    return math.nan


def staple(rs, nation, year):
    if rs is None:
        return math.nan
    vs = [fnum(r.get("producedQty")) for r in rs if r.get("nation") == nation and r.get("year") == str(year) and r.get("tier") == "Staple"]
    vs = [v for v in vs if math.isfinite(v)]
    return sum(vs) if vs else math.nan


def med(xs):
    xs = [x for x in xs if math.isfinite(x)]
    return statistics.median(xs) if xs else math.nan


def ratio(a, b):
    return a / b if (math.isfinite(a) and math.isfinite(b) and b != 0) else math.nan


def inband(v, lo, hi):
    return "nan" if not math.isfinite(v) else ("内" if lo <= v <= hi else "外")


def mm(xs):
    f = [x for x in xs if math.isfinite(x)]
    return (min(f) if f else math.nan, max(f) if f else math.nan)


def main():
    base, arm, s0 = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    seeds = list(range(s0, s0 + n))
    out = [f"# gate_wp 基線 {base}・腕 {arm}・種 {seeds[0]}..{seeds[-1]}"]
    missing, w1 = 0, 0
    sh = {(nat, y): ([], []) for nat in NATS for y in (1800, 1850)}
    r1 = []
    p_price = {nat: [] for nat in NATS}
    p_sta, p_cov_a, p_cov_b = [], [], []
    for s in seeds:
        A, B = paper_split(arm, s), paper_split(base, s)
        NA, NB = ng_rows(arm, s), ng_rows(base, s)
        if A is None or B is None or NA is None or NB is None:
            missing += 1
            out.append(f"種 {s}: 表が欠けた（腕 recipeout {A is None}・基線 recipeout {B is None}・腕 nationgood {NA is None}・基線 nationgood {NB is None}）")
            continue
        a00 = A.get(("日本", 1800))
        if a00 is not None and a00[1] > 0:
            w1 += 1
        for nat in NATS:
            for y in (1800, 1850):
                sh[(nat, y)][0].append(hh_share(A.get((nat, y))))
                sh[(nat, y)][1].append(hh_share(B.get((nat, y))))
            p_price[nat].append(ratio(ng_val(NA, nat, 1800, PAPER, "priceMeanGold"), ng_val(NB, nat, 1800, PAPER, "priceMeanGold")))
        for nat in UKFR:
            v = hh_share(A.get((nat, 1850)))
            if math.isfinite(v) and v > 0.5:
                r1.append((s, nat, v))
        p_sta.append(ratio(staple(NA, "日本", 1850), staple(NB, "日本", 1850)))
        p_cov_a.append(ratio(ng_val(NA, "日本", 1850, PAPER, "producedQty"), ng_val(NA, "日本", 1850, PAPER, "demandQty")))
        p_cov_b.append(ratio(ng_val(NB, "日本", 1850, PAPER, "producedQty"), ng_val(NB, "日本", 1850, PAPER, "demandQty")))
    ok = len(seeds) - missing
    out.append(f"欠けた種: {missing}")
    out.append(f"W1 働きの観測（1800 年の日本で家内工業の紙の産出が正の種の数）: {w1}（{ok} 種のうち・記録）")
    r1med = {nat: med(sh[(nat, 1850)][0]) for nat in UKFR}
    out.append(f"R1 記録（1850 年の英か仏で家内工業の紙の割合 > 0.5 の 種・国）: {len(r1)} 件・中央値 英 {r1med['イギリス']:.4f}・仏 {r1med['フランス']:.4f}（止める線ではない）")
    for h in r1[:20]:
        out.append(f"  種 {h[0]} {h[1]} 割合 {h[2]:.4f}")
    r2n = sum(1 for x in p_sta if math.isfinite(x) and x < 0.97)
    out.append(f"R2 記録（1850 年の日本の主食の産出の比 < 0.97 の種）: {r2n} 種・中央値 {med(p_sta):.4f}（止める線ではない）")
    bands = {("日本", 1800): (0.5, 0.9), ("清", 1800): (0.5, 0.9), ("イギリス", 1800): (0.0, 0.2), ("フランス", 1800): (0.05, 0.3),
             ("日本", 1850): (0.4, 0.9), ("清", 1850): (0.5, 0.9), ("イギリス", 1850): (0.0, 0.15), ("フランス", 1850): (0.0, 0.25)}
    for (nat, y), (a, b) in sh.items():
        lo, hi = bands[(nat, y)]
        ma = med(a)
        mn, mx = mm(a)
        out.append(f"P1 紙のうち家内工業の割合 {nat} {y}: 腕の中央値 {ma:.4f}（最小 {mn:.4f}・最大 {mx:.4f}）・基線 {med(b):.4f}・予言 {lo}〜{hi} の{inband(ma, lo, hi)}（記録）")
    pb = {"日本": (0.4, 0.9), "清": (0.4, 0.9), "イギリス": (0.9, 1.05), "フランス": (0.9, 1.05)}
    for nat in NATS:
        m = med(p_price[nat])
        mn, mx = mm(p_price[nat])
        lo, hi = pb[nat]
        out.append(f"P2 紙の値段の比 {nat} 1800: 種の中央値 {m:.4f}・最小 {mn:.4f}・最大 {mx:.4f}・予言 {lo}〜{hi} の{inband(m, lo, hi)}（記録）")
    mn, mx = mm(p_sta)
    out.append(f"P3 日本の主食の産出の比 1850: 種の中央値 {med(p_sta):.4f}・最小 {mn:.4f}・最大 {mx:.4f}・予言 0.98〜1.01 の{inband(med(p_sta), 0.98, 1.01)}（記録）")
    out.append(f"P4 日本の紙の作った量÷需要 1850（nationgood）: 腕の中央値 {med(p_cov_a):.4f}・基線 {med(p_cov_b):.4f}（記録）")
    sys.stdout.buffer.write(("\n".join(out) + "\n").encode("utf-8"))


if __name__ == "__main__":
    main()
