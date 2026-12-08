# (1714) c211f2 紙の台本：食の 2 段の段 1（安い主食で必要まで同じ月の中で買い直す・旗 StapleTwoTier）の予言を、基準の生と腕の生を同じ数え方で並べる。
# 使い方: python -X utf8 -I read_f2.py <基準の生> <腕の生> <種の起点> [種の数=10]
# 出す物は全て記録（採否は合流の M と S11 の止める線が決める）。
#   [0] 働きの段（f2_s＝この線の計器・旗 1 の腕だけで 0 でない）：2 回目に買った量の割合・財ごとの内訳・λ の分布（0・中・1 の人口の割合）・予算が安い食の費用に届かない人口の割合。
#       λ の分布は計器の近似（値は m.Price で買い値でない・自給の掛け目は収穫×天候で収穫の三重積でない・地理の門と習慣を含まない）＝エンジンの λ ではない（追記 3）。
#       追記 3 の記録：締めの後に残った食の不足と、そのうち予算≧安い食の費用（計器の式）の POP の分の割合・州×月の最安の財の入れ替わりの率・州×月の主食の値の対数の差の絶対値の平均（旗 1 の腕の中だけ＝基準に f2_s は無い）。
#       fd_s の desiredOld は旗 1 では削りの無い値（priceFactor＝1）＝交差の弾力を含まない。
#   [1] FoodFill（satneeds_s の foodFillLastMonth・国×四半期）：種ごとに四半期の平均 → 種の中央。欧米 5 国と日・清。
#   [2] 主食の売れた量（nationgood_s の demandQty−shortageQty・世界の和・10 年おきの年の和）：財ごとの腕÷基準（種ごとの比の中央と、和の比）。
#   [3] 飢えの死（pop_s の N 行の deathsFamineK÷popMeanK・年あたり‰）：世界と 7 国・種の中央。
#   [4] 記録：人口（nation_s の最後の四半期の totalPopulationK）・主食の値（nationgood_s priceMeanGold の国×年の中央）・主食の越境の輸入量（crossImportQty の和）・安い 3 財（野菜・ジャガイモ・トウモロコシ）とパン・米に分けた越境の輸入量の和（追記 3）。
# 同じ台本で基準と腕を数える（⑰）。表が無い種は数えず、数えた種の数を出す。
import sys, os, statistics

STAPLES = ["パン", "米", "野菜", "ジャガイモ", "トウモロコシ"]
NATIONS = ["アメリカ", "イギリス", "フランス", "プロイセン", "ロシア", "日本", "清"]


def rows(path):
    if not os.path.exists(path):
        return None
    with open(path, "rb") as f:
        data = f.read().decode("utf-8")
    lines = [l.rstrip("\r") for l in data.split("\n") if l.strip()]
    if not lines:
        return None
    head = lines[0].split("\t")
    return head, [l.split("\t") for l in lines[1:]]


def fnum(s):
    try:
        v = float(s)
    except ValueError:
        return None
    return v if v == v else None


def med(xs):
    xs = [x for x in xs if x is not None]
    return statistics.median(xs) if xs else None


def fmt(v, d=4):
    return "nan" if v is None else f"{v:.{d}f}"


def foodfill(raw, seed):
    t = rows(os.path.join(raw, f"satneeds_s{seed}.tsv"))
    if t is None:
        return None
    h, rs = t
    iN, iF = h.index("nation"), h.index("foodFillLastMonth")
    acc = {}
    for r in rs:
        v = fnum(r[iF])
        if v is None:
            continue
        acc.setdefault(r[iN], []).append(v)
    return {n: sum(v) / len(v) for n, v in acc.items()}


def sold(raw, seed):
    t = rows(os.path.join(raw, f"nationgood_s{seed}.tsv"))
    if t is None:
        return None
    h, rs = t
    iG, iD, iS, iP, iM = h.index("good"), h.index("demandQty"), h.index("shortageQty"), h.index("priceMeanGold"), h.index("crossImportQty")
    q = {g: 0.0 for g in STAPLES}; imp = {g: 0.0 for g in STAPLES}; px = {g: [] for g in STAPLES}
    for r in rs:
        g = r[iG]
        if g not in q:
            continue
        d, s = fnum(r[iD]), fnum(r[iS])
        if d is not None and s is not None:
            q[g] += d - s
        m = fnum(r[iM])
        if m is not None:
            imp[g] += m
        p = fnum(r[iP])
        if p is not None and p > 0:
            px[g].append(p)
    return q, imp, {g: med(v) for g, v in px.items()}


def famine(raw, seed):
    t = rows(os.path.join(raw, f"pop_s{seed}.tsv"))
    if t is None:
        return None
    h, rs = t
    iSc, iN, iD, iP = h.index("scope"), h.index("nation"), h.index("deathsFamineK"), h.index("popMeanK")
    d = {}; p = {}
    for r in rs:
        if r[iSc] != "N":
            continue
        dv, pv = fnum(r[iD]), fnum(r[iP])
        if dv is None or pv is None:
            continue
        for k in (r[iN], "世界"):
            d[k] = d.get(k, 0.0) + dv; p[k] = p.get(k, 0.0) + pv
    # 1 行＝1 四半期・deathsFamineK は四半期の死・popMeanK は四半期の平均の人口 → 年あたり‰＝4×1000×Σ死÷Σ人口
    return {k: 4000.0 * d[k] / p[k] for k in d if p[k] > 0}


def finalpop(raw, seed):
    t = rows(os.path.join(raw, f"nation_s{seed}.tsv"))
    if t is None:
        return None
    h, rs = t
    iQ, iN, iP = h.index("quarter"), h.index("nation"), h.index("totalPopulationK")
    last = {}
    for r in rs:
        q, v = fnum(r[iQ]), fnum(r[iP])
        if q is None or v is None:
            continue
        if r[iN] not in last or q >= last[r[iN]][0]:
            last[r[iN]] = (q, v)
    out = {n: v for n, (q, v) in last.items()}
    out["世界"] = sum(out.values())
    return out


def f2table(raw, seed):
    t = rows(os.path.join(raw, f"f2_s{seed}.tsv"))
    if t is None:
        return None
    h, rs = t
    cols = [c for c in h if c not in ("year", "q", "nation")]
    s = {c: 0.0 for c in cols}
    for r in rs:
        for c in cols:
            v = fnum(r[h.index(c)])
            if v is not None:
                s[c] += v
    return s


def main():
    base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    seeds = list(range(sb, sb + n))
    print(f"read_f2 基準={base} 腕={arm} 種={seeds[0]}〜{seeds[-1]}")

    print("[0] 働きの段（f2_s・腕）")
    for side, raw in (("基準", base), ("腕", arm)):
        tabs = [x for x in (f2table(raw, s) for s in seeds) if x is not None]
        if not tabs:
            print(f"  {side}: f2_s 無し＝読めない")
            continue
        tot = {c: sum(t[c] for t in tabs) for c in tabs[0]}
        got1, got2 = tot.get("got1Qty", 0.0), tot.get("got2Qty", 0.0)
        popk = tot.get("popK" if "popK" in tot else "allPopK", 0.0)
        allk = tot.get("allPopK", 0.0)
        share2 = got2 / (got1 + got2) if got1 + got2 > 0 else None
        print(f"  {side}: 種 {len(tabs)}・2 回目の量の割合 {fmt(share2)}（got1 {got1:.4g}・got2 {got2:.4g}・市場の必要 {tot.get('marketNeedQty', 0.0):.4g}）")
        if allk > 0:
            print(f"    λ の分布（人口の割合）：0＝{fmt(tot.get('lam0PopK', 0.0) / allk)}・中＝{fmt(tot.get('lamMidPopK', 0.0) / allk)}・1＝{fmt(tot.get('lam1PopK', 0.0) / allk)}・予算＜安い食の費用＝{fmt(tot.get('belowMinPopK', 0.0) / allk)}")
        parts = [f"{g} {fmt(tot.get('got2Good' + str(i) + 'Qty', 0.0) / got2 if got2 > 0 else None, 3)}" for i, g in enumerate(STAPLES)]
        print("    2 回目の財ごとの割合（主食の順＝パン・米・野菜・ジャガイモ・トウモロコシ）：" + "・".join(parts))
        if "unmetFoodQty" in tot:
            mn, un, ua = tot.get("marketNeedQty", 0.0), tot["unmetFoodQty"], tot.get("unmetAboveMinQty", 0.0)
            rm = tot.get("regionMonthN", 0.0)
            print(f"    追記 3：締めの後に残った不足÷市場の必要 {fmt(un / mn if mn > 0 else None)}・うち予算≧安い食の費用の POP の分 {fmt(ua / un if un > 0 else None)}（不足の量の内の割合）")
            if rm > 0:
                print(f"    追記 3：州×月 {rm:.0f}・最安の財の入れ替わりの率 {fmt(tot.get('cheapSwitchN', 0.0) / rm)}・値の対数の差の絶対値の平均 パンと米 {fmt(tot.get('absDlnPxBreadRice', 0.0) / (2 * rm))}・野菜とジャガイモとトウモロコシ {fmt(tot.get('absDlnPxVegPotMaize', 0.0) / (3 * rm))}")

    print("[1] FoodFill（satneeds_s foodFillLastMonth・種ごとの四半期の平均の種の中央）")
    fb = [x for x in (foodfill(base, s) for s in seeds) if x is not None]
    fa = [x for x in (foodfill(arm, s) for s in seeds) if x is not None]
    print(f"  種の数 基準 {len(fb)}・腕 {len(fa)}")
    up = 0
    for nat in NATIONS:
        b = med([x.get(nat) for x in fb]); a = med([x.get(nat) for x in fa])
        ok = a is not None and b is not None and a > b
        up += ok
        print(f"  {nat}: 基準 {fmt(b)}・腕 {fmt(a)}・差 {fmt(None if a is None or b is None else a - b)}・上がる {'はい' if ok else 'いいえ'}")
    print(f"  上がった国 {up}/{len(NATIONS)}（予言 7/7・記録）")

    print("[2] 主食の売れた量（nationgood_s demandQty−shortageQty・世界の和）")
    sbv = [x for x in (sold(base, s) for s in seeds) if x is not None]
    sav = [x for x in (sold(arm, s) for s in seeds) if x is not None]
    print(f"  種の数 基準 {len(sbv)}・腕 {len(sav)}")
    for g in STAPLES:
        tb = sum(x[0][g] for x in sbv); ta = sum(x[0][g] for x in sav)
        k = min(len(sbv), len(sav))
        rmed = med([sav[i][0][g] / sbv[i][0][g] if sbv[i][0][g] > 0 else None for i in range(k)])
        want = "増える" if g in ("野菜", "ジャガイモ", "トウモロコシ") else "下がる"
        print(f"  {g}: 和の比 {fmt(ta / tb if tb > 0 else None)}・種の比の中央 {fmt(rmed)}（予言 {want}）")

    print("[3] 飢えの死（pop_s deathsFamineK÷popMeanK・年あたり‰・種の中央）")
    mb = [x for x in (famine(base, s) for s in seeds) if x is not None]
    ma = [x for x in (famine(arm, s) for s in seeds) if x is not None]
    print(f"  種の数 基準 {len(mb)}・腕 {len(ma)}")
    for nat in ["世界"] + NATIONS:
        b = med([x.get(nat) for x in mb]); a = med([x.get(nat) for x in ma])
        print(f"  {nat}: 基準 {fmt(b, 3)}・腕 {fmt(a, 3)}（予言 下がる）")

    print("[4] 記録：最後の四半期の人口（千人・種の中央）・主食の値の中央・主食の越境の輸入量の和")
    pb = [x for x in (finalpop(base, s) for s in seeds) if x is not None]
    pa = [x for x in (finalpop(arm, s) for s in seeds) if x is not None]
    for nat in ["世界"] + NATIONS:
        b = med([x.get(nat) for x in pb]); a = med([x.get(nat) for x in pa])
        print(f"  人口 {nat}: 基準 {fmt(b, 0)}・腕 {fmt(a, 0)}・比 {fmt(a / b if a is not None and b else None)}")
    for g in STAPLES:
        b = med([x[2][g] for x in sbv]); a = med([x[2][g] for x in sav])
        ib = sum(x[1][g] for x in sbv); ia = sum(x[1][g] for x in sav)
        print(f"  {g}: 値の中央 基準 {fmt(b)}・腕 {fmt(a)}／越境の輸入量 基準 {ib:.4g}・腕 {ia:.4g}")
    for label, gs in (("安い 3 財（野菜・ジャガイモ・トウモロコシ）", STAPLES[2:]), ("パンと米", STAPLES[:2])):
        ib = sum(x[1][g] for x in sbv for g in gs); ia = sum(x[1][g] for x in sav for g in gs)
        print(f"  越境の輸入量の和 {label}: 基準 {ib:.4g}・腕 {ia:.4g}・比 {fmt(ia / ib if ib > 0 else None)}（追記 3）")


if __name__ == "__main__":
    main()
