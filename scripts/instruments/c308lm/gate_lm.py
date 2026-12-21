# (2080) c308lm 線 輪の出し直し（家内工業の行に製材を足す）の紙の台本＝記録と予言の数え方を基線と腕に同じ形で掛ける。
# 元は (2076) c307lm の scripts/instruments/c307lm/gate_lm.py（枝 origin/c307lm）。変えた所：S1 を止める線から記録の列 R1 へ下ろした（事前登録 measurements/m2080_20261219_prereg_lm.txt の (a)）。
# 呼び方：python -I -X utf8 scripts/instruments/c308lm/gate_lm.py <基線の生> <腕の生> <種の起点> [種の数=10]
#   例（M）：  ... D:/PoB_work/keep_2075/base_ins <腕の ins> 1
#   例（S11）：... E:/PoB_work/keep_2075/a11 <腕の a11> 11
# 読む表（計器つきの生・<表>_s<種>.tsv）：recipeout（作り方ごとの産出）・nationgood（国×財の産出と値段）・aib（国営の着工）・consf（民の建設の完成の単位）。
# 記録 R1（旧の S1・止める線ではない）：1900 年以後の英か仏で製材所の割合（製材の産出のうち家内工業でない行の割合）が 0.5 未満の（種・国・年）の件数。
# 割合の量は recipeout の outputSum（＝作り手の Output の和＝その月に市場へ入った量・EconomyStep.cs:930 produced[] と同じ量）。
# 働きの観測（W1）：1850 年の英と仏で家内工業の製材の産出が正の種の数（基線は 0 種＝旗 0 では働きが無いことの確かめ）。
# 予言（記録だけ・採否に使わない）：P1 製材所の割合・P2 製材と建造物の値段の比・P3 着工の件数の比・P4 主食の産出の比。
# 出力は LF（バイトで書く）。
import sys, os, math, statistics

HH = "家内工業"
UKFR = ("イギリス", "フランス")
LATE = (1900, 1910, 1913, 1920, 1930, 1940, 1950)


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
        cells = ln.split("\t")
        out.append(dict(zip(head, cells)))
    return out


def fnum(x):
    try:
        v = float(x)
    except (TypeError, ValueError):
        return math.nan
    return v


def lumber_share(d, seed):
    # (国, 年) -> (家内工業でない産出, 家内工業の産出)
    rs = rows(os.path.join(d, f"recipeout_s{seed}.tsv"))
    if rs is None:
        return None
    acc = {}
    for r in rs:
        if r.get("good") != "製材":
            continue
        try:
            y = int(r["year"])
        except (KeyError, ValueError):
            continue
        k = (r["nation"], y)
        v = fnum(r.get("outputSum"))
        if not math.isfinite(v):
            continue
        a = acc.setdefault(k, [0.0, 0.0])
        if r.get("recipe") == HH:
            a[1] += v
        else:
            a[0] += v
    return acc


def share_of(a):
    if a is None:
        return math.nan
    tot = a[0] + a[1]
    return a[0] / tot if tot > 0 else math.nan


def price_mean(d, seed, good):
    rs = rows(os.path.join(d, f"nationgood_s{seed}.tsv"))
    if rs is None:
        return math.nan
    vs = [fnum(r.get("priceMeanGold")) for r in rs if r.get("good") == good]
    vs = [v for v in vs if math.isfinite(v) and v > 0]
    return sum(vs) / len(vs) if vs else math.nan


def staple_sum(d, seed):
    rs = rows(os.path.join(d, f"nationgood_s{seed}.tsv"))
    if rs is None:
        return math.nan
    return sum(v for v in (fnum(r.get("producedQty")) for r in rs if r.get("tier") == "Staple") if math.isfinite(v))


def starts(d, seed):
    rs = rows(os.path.join(d, f"aib_s{seed}.tsv"))
    if rs is None:
        return math.nan
    return sum(v for v in (fnum(r.get("startedCount")) for r in rs) if math.isfinite(v))


def built_units(d, seed):
    rs = rows(os.path.join(d, f"consf_s{seed}.tsv"))
    if rs is None:
        return math.nan
    return sum(v for v in (fnum(r.get("builtUnitsSum")) for r in rs if r.get("scope") == "home") if math.isfinite(v))


def med(xs):
    xs = [x for x in xs if math.isfinite(x)]
    return statistics.median(xs) if xs else math.nan


def ratio(a, b):
    return a / b if (math.isfinite(a) and math.isfinite(b) and b != 0) else math.nan


def inband(v, lo, hi):
    return "nan" if not math.isfinite(v) else ("内" if lo <= v <= hi else "外")


def main():
    base, arm, s0 = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    seeds = list(range(s0, s0 + n))
    out = [f"# gate_lm 基線 {base}・腕 {arm}・種 {seeds[0]}..{seeds[-1]}"]
    stop_hits, missing, w1 = [], 0, {"イギリス": 0, "フランス": 0}
    sh = {(nat, y): ([], []) for nat in UKFR for y in (1850, 1900)}
    p_lum, p_bld, p_st, p_bu, p_sta = [], [], [], [], []
    for s in seeds:
        A, B = lumber_share(arm, s), lumber_share(base, s)
        if A is None or B is None:
            missing += 1
            out.append(f"種 {s}: recipeout が欠けた（腕 {A is None}・基線 {B is None}）")
            continue
        for nat in UKFR:
            for y in LATE:
                v = share_of(A.get((nat, y)))
                if math.isfinite(v) and v < 0.5:
                    stop_hits.append((s, nat, y, v))
            a50 = A.get((nat, 1850))
            if a50 is not None and a50[1] > 0:
                w1[nat] += 1
            for y in (1850, 1900):
                sh[(nat, y)][0].append(share_of(A.get((nat, y))))
                sh[(nat, y)][1].append(share_of(B.get((nat, y))))
        p_lum.append(ratio(price_mean(arm, s, "製材"), price_mean(base, s, "製材")))
        p_bld.append(ratio(price_mean(arm, s, "建造物"), price_mean(base, s, "建造物")))
        p_st.append(ratio(starts(arm, s), starts(base, s)))
        p_bu.append(ratio(built_units(arm, s), built_units(base, s)))
        p_sta.append(ratio(staple_sum(arm, s), staple_sum(base, s)))
    out.append(f"R1 記録（旧の S1・1900 年以後の英か仏で製材所の割合 < 0.5 の 種・国・年）: {len(stop_hits)} 件（止める線ではない）")
    for h in stop_hits[:20]:
        out.append(f"  種 {h[0]} {h[1]} {h[2]} 割合 {h[3]:.4f}")
    out.append(f"欠けた種: {missing}")
    out.append(f"W1 働きの観測（1850 年に家内工業の製材の産出が正の種の数）: 英 {w1['イギリス']}・仏 {w1['フランス']}（{len(seeds) - missing} 種のうち・記録）")
    bands = {("イギリス", 1850): (0.6, 0.95), ("フランス", 1850): (0.4, 0.9), ("イギリス", 1900): (0.85, 1.0), ("フランス", 1900): (0.7, 1.0)}
    for (nat, y), (a, b) in sh.items():
        lo, hi = bands[(nat, y)]
        ma = med(a)
        out.append(f"P1 製材所の割合 {nat} {y}: 腕の中央値 {ma:.4f}・基線 {med(b):.4f}・予言 {lo}〜{hi} の{inband(ma, lo, hi)}（記録）")
    for name, xs, lo, hi in (("P2 製材の値段の比", p_lum, 0.5, 0.9), ("P2 建造物の値段の比", p_bld, 0.5, 0.9),
                             ("P3 着工の件数の比（国営 aib.startedCount の和）", p_st, 1.0, 1.5),
                             ("P3' 民の建設の完成の単位の比（consf.builtUnitsSum・本国）", p_bu, 1.0, 1.5),
                             ("P4 主食の産出の比（tier Staple の producedQty の和）", p_sta, 0.97, 1.01)):
        m = med(xs)
        out.append(f"{name}: 種の中央値 {m:.4f}・最小 {min([x for x in xs if math.isfinite(x)], default=math.nan):.4f}・最大 {max([x for x in xs if math.isfinite(x)], default=math.nan):.4f}・予言 {lo}〜{hi} の{inband(m, lo, hi)}（記録）")
    sys.stdout.buffer.write(("\n".join(out) + "\n").encode("utf-8"))


if __name__ == "__main__":
    main()
