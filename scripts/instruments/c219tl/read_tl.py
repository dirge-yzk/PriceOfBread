# (1737) c219tl 紙の台本：技術水準の生産性の括弧と投資の梃子の削除（予言の列を数える・合流の読み手の末の行）。
# 使い方: python -X utf8 -I read_tl.py <基準の生> <腕の生> <種の起点> [種の数=10] [--prodcap]
# 出す物は全て記録（採否は合流の M と S11 の止める線が決める）。基準と腕を同じ台本で数える（同じ数え方の 2 本）。
# 表か列が無い種は数えず、数えた種の数を印字する。
#   [A] 世界の和（年の 4 四半期の平均）：工場の能力 capacityRefValuePerMonth・工場の産出 outputRefValuePerMonth（factory_s）・
#       名目 GDP nominalGdpPerYear・総人口 totalPopulationK（nation_s）。1858・1900・1930 年。基準・腕の 10 種の中央値と、種ごとの腕÷基準の中央値。
#   [B] 開幕：国ごとの工場の能力の腕÷基準（factory_s の最初の四半期・種の中央値）。
#       同じ盤面の新÷旧の読み（基準の生だけ）：cons_s の techLevelMean＝max(0, 括弧×労働時間×罷業 − 1) の 1783 年の国の平均 t から、
#       能力の新÷旧＝1÷括弧 の範囲を [0.94÷(1+t), 1÷(1+t)]（t>0）・[0.94, 1]（t=0）と書く（0.94＝14 時間の疲労の罰の後の労働時間の項〈推〉）。
#       cons_s は挙げた国だけ・1823 年まで。腕の木では列 techLevelMean を消した（〈無い〉と印字する）。
#   [C] 周りの量：飢えの死 deathsFamineK（pop_s の scope=N の全期の和）・国の不履行 sovereignDefaultCumulativeCount（nation_s の国ごとの最後の値の和）。
#   [D] --prodcap のときだけ：作り手ごとの能力（prodcap_s）を 1784・1860・1900・1930 年で (州,財,製法,isRgo,class) を鍵に腕÷基準。
#       isRgo×class ごとに比の中央値と鍵の数（重いので既定は回さない）。
#   [E] 投資の 3 つの入口の持ち分（hdroom_s・腕の前の反証役の指摘 2）：主な 8 国の shareW と meanTotInd（1858・1900・1930 年）と、
#       国の平均の工業化度が 0.7〜0.8 にある国×四半期の割合（1840〜1930 年）。表が無い生（a11）は 0 種と印字する。
import sys, os, csv, statistics, collections

csv.field_size_limit(1 << 30)
YEARS = [1858, 1900, 1930]
PC_YEARS = {"1784", "1860", "1900", "1930"}


def opened(path):
    return open(path, encoding="utf-8", newline="")


def rows(path):
    with opened(path) as f:
        r = csv.reader(f, delimiter="\t")
        h = next(r, None)
        if h is None:
            return
        ix = {k: i for i, k in enumerate(h)}
        for row in r:
            yield ix, row


def fnum(s):
    try:
        v = float(s)
    except (TypeError, ValueError):
        return None
    return v if v == v and v not in (float("inf"), float("-inf")) else None


def med(xs):
    xs = [x for x in xs if x is not None]
    return statistics.median(xs) if xs else None


def f4(v):
    return "—" if v is None else f"{v:.4g}"


def world_sums(raw, seed):
    """年→(能力, 産出, 名目GDP, 人口) の年の 4 四半期の平均の世界の和。表が無ければ None。"""
    fp = os.path.join(raw, f"factory_s{seed}.tsv"); np_ = os.path.join(raw, f"nation_s{seed}.tsv")
    if not (os.path.exists(fp) and os.path.exists(np_)):
        return None
    acc = {y: collections.defaultdict(float) for y in YEARS}
    qs = {y: collections.defaultdict(set) for y in YEARS}
    for ix, row in rows(fp):
        y = int(row[ix["year"]])
        if y in acc:
            acc[y]["cap"] += fnum(row[ix["capacityRefValuePerMonth"]]) or 0.0
            acc[y]["out"] += fnum(row[ix["outputRefValuePerMonth"]]) or 0.0
            qs[y]["f"].add(row[ix["quarter"]])
    for ix, row in rows(np_):
        y = int(row[ix["year"]])
        if y in acc:
            acc[y]["gdp"] += fnum(row[ix["nominalGdpPerYear"]]) or 0.0
            acc[y]["pop"] += fnum(row[ix["totalPopulationK"]]) or 0.0
            qs[y]["n"].add(row[ix["quarter"]])
    out = {}
    for y in YEARS:
        nf, nn = len(qs[y]["f"]), len(qs[y]["n"])
        out[y] = (acc[y]["cap"] / nf if nf else None, acc[y]["out"] / nf if nf else None,
                  acc[y]["gdp"] / nn if nn else None, acc[y]["pop"] / nn if nn else None)
    return out


def opening_cap(raw, seed):
    """国→最初の四半期の工場の能力。"""
    fp = os.path.join(raw, f"factory_s{seed}.tsv")
    if not os.path.exists(fp):
        return None
    first = None; d = {}
    for ix, row in rows(fp):
        q = row[ix["quarter"]]
        if first is None:
            first = q
        if q != first:
            break
        d[row[ix["nation"]]] = fnum(row[ix["capacityRefValuePerMonth"]])
    return d


def opening_tech(raw, seed):
    """国→1783 年の cons_s の techLevelMean の州×四半期の平均（列が無ければ None）。"""
    cp = os.path.join(raw, f"cons_s{seed}.tsv")
    if not os.path.exists(cp):
        return None
    s = collections.defaultdict(list)
    for ix, row in rows(cp):
        if "techLevelMean" not in ix:
            return "absent"
        if row[ix["year"]] != "1783":
            if int(row[ix["year"]]) > 1783:
                break
            continue
        v = fnum(row[ix["techLevelMean"]])
        if v is not None:
            s[row[ix["nation"]]].append(v)
    return {k: sum(v) / len(v) for k, v in s.items() if v}


def around(raw, seed):
    pp = os.path.join(raw, f"pop_s{seed}.tsv"); np_ = os.path.join(raw, f"nation_s{seed}.tsv")
    if not (os.path.exists(pp) and os.path.exists(np_)):
        return None
    fam = 0.0
    for ix, row in rows(pp):
        if row[ix["scope"]] == "N":
            fam += fnum(row[ix["deathsFamineK"]]) or 0.0
    last = {}
    for ix, row in rows(np_):
        v = fnum(row[ix["sovereignDefaultCumulativeCount"]])
        if v is not None:
            last[row[ix["nation"]]] = v
    return fam, sum(last.values())


def prodcap(raw, seed):
    pp = os.path.join(raw, f"prodcap_s{seed}.tsv")
    if not os.path.exists(pp):
        return None
    d = {}
    with opened(pp) as f:
        h = f.readline().rstrip("\r\n").split("\t")
        ix = {k: i for i, k in enumerate(h)}
        for line in f:
            y = line[:4]
            if y not in PC_YEARS:
                continue
            c = line.rstrip("\r\n").split("\t")
            key = (y, c[ix["region"]], c[ix["good"]], c[ix["recipe"]], c[ix["isRgo"]], c[ix["class"]])
            v = fnum(c[ix["capacity"]])
            if v is not None:
                d[key] = d.get(key, 0.0) + v
    return d


MAIN = ["イギリス", "フランス", "プロイセン", "アメリカ", "ロシア", "オーストリア", "日本", "清"]


def hdroom(raw, seed):
    """(年,国)→(shareW の年の平均, meanTotInd の年の平均)（主な国・YEARS）と、1840〜1930 年の 0.7≤meanTotInd≤0.8 の行の割合。"""
    hp = os.path.join(raw, f"hdroom_s{seed}.tsv")
    if not os.path.exists(hp):
        return None
    acc = collections.defaultdict(lambda: [0.0, 0.0, 0])
    inband = tot = 0
    for ix, row in rows(hp):
        y = int(row[ix["year"]]); nat = row[ix["nation"]]
        sw, mi = fnum(row[ix["shareW"]]), fnum(row[ix["meanTotInd"]])
        if sw is None or mi is None:
            continue
        if y in YEARS and nat in MAIN:
            a = acc[(y, nat)]; a[0] += sw; a[1] += mi; a[2] += 1
        if 1840 <= y <= 1930 and (fnum(row[ix["eligibleCount"]]) or 0) > 0:
            tot += 1
            if 0.7 <= mi <= 0.8:
                inband += 1
    out = {k: (v[0] / v[2], v[1] / v[2]) for k, v in acc.items() if v[2] > 0}
    return out, (inband / tot if tot else None)


def main():
    a = [x for x in sys.argv[1:] if not x.startswith("--")]
    do_pc = "--prodcap" in sys.argv
    base, arm, s0 = a[0], a[1], int(a[2])
    n = int(a[3]) if len(a) > 3 else 10
    seeds = list(range(s0, s0 + n))
    print(f"# (1737) c219tl read_tl 基準={base} 腕={arm} 種={seeds[0]}..{seeds[-1]}")

    # [A]
    print("[A] 世界の和（年の 4 四半期の平均）：基準の中央値・腕の中央値・種ごとの腕÷基準の中央値（最小〜最大）")
    names = ["工場の能力", "工場の産出", "名目GDP", "総人口K"]
    per = {y: [[] for _ in names] for y in YEARS}; bv = {y: [[] for _ in names] for y in YEARS}; av = {y: [[] for _ in names] for y in YEARS}
    counted = 0
    for s in seeds:
        b, x = world_sums(base, s), world_sums(arm, s)
        if b is None or x is None:
            continue
        counted += 1
        for y in YEARS:
            for i in range(4):
                bb, xx = b[y][i], x[y][i]
                bv[y][i].append(bb); av[y][i].append(xx)
                per[y][i].append(xx / bb if (bb and xx is not None and bb > 0) else None)
    print(f"  数えた種 {counted}")
    for y in YEARS:
        for i, nm in enumerate(names):
            rs = [r for r in per[y][i] if r is not None]
            rng = f"{min(rs):.3g}〜{max(rs):.3g}" if rs else "—"
            print(f"  {y} {nm}: 基準 {f4(med(bv[y][i]))} 腕 {f4(med(av[y][i]))} 腕÷基準 {f4(med(rs))}（{rng}・{len(rs)} 種）")

    # [B]
    print("[B] 開幕の国ごとの工場の能力の腕÷基準（最初の四半期・種の中央値）と、基準の盤面の新÷旧の範囲（cons_s 1783 年）")
    rat = collections.defaultdict(list); tech = collections.defaultdict(list); tech_absent_arm = False
    for s in seeds:
        b, x = opening_cap(base, s), opening_cap(arm, s)
        if b and x:
            for k, v in b.items():
                if v and v > 0 and x.get(k) is not None:
                    rat[k].append(x[k] / v)
        t = opening_tech(base, s)
        if isinstance(t, dict):
            for k, v in t.items():
                tech[k].append(v)
        if opening_tech(arm, s) == "absent":
            tech_absent_arm = True
    for k in sorted(rat, key=lambda z: -len(rat[z])):
        t = med(tech.get(k, []))
        if t is None:
            band = "—（挙げた国でない）"
        elif t > 0:
            band = f"[{0.94 / (1 + t):.3f}, {1 / (1 + t):.3f}]"
        else:
            band = "[0.94, 1]"
        print(f"  {k}: 腕÷基準 {f4(med(rat[k]))}（{len(rat[k])} 種）・基準の t={f4(t)}・新÷旧の範囲 {band}")
    print(f"  腕の cons_s の列 techLevelMean：{'無い（この線で消した）' if tech_absent_arm else 'ある'}")

    # [C]
    print("[C] 周りの量：飢えの死（K・全期の和）・国の不履行（国ごとの最後の累計の和）")
    fb, fa, db, da = [], [], [], []
    for s in seeds:
        b, x = around(base, s), around(arm, s)
        if b is None or x is None:
            continue
        fb.append(b[0]); fa.append(x[0]); db.append(b[1]); da.append(x[1])
    print(f"  飢えの死 基準 {f4(med(fb))} 腕 {f4(med(fa))}・不履行 基準 {f4(med(db))} 腕 {f4(med(da))}（{len(fb)} 種）")

    # [D]
    if do_pc:
        print("[D] 作り手の能力の腕÷基準（prodcap_s・鍵＝年・州・財・製法・isRgo・class）：isRgo×class ごとの比の中央値と鍵の数")
        agg = collections.defaultdict(list)
        for s in seeds:
            b, x = prodcap(base, s), prodcap(arm, s)
            if b is None or x is None:
                continue
            for k, v in b.items():
                if v > 0 and k in x:
                    agg[(k[0], k[4], k[5])].append(x[k] / v)
        for k in sorted(agg):
            print(f"  {k[0]} isRgo={k[1]} class={k[2]}: 比 {f4(med(agg[k]))}・鍵 {len(agg[k])}")
    else:
        print("[D] 回さない（--prodcap を渡したときだけ）")

    # [E]（腕の前の反証役の指摘 2 で足した・記録だけ）
    print("[E] 投資の 3 つの入口の持ち分（hdroom_s）：主な国の shareW と meanTotInd（年の平均・種の中央値）と、国の平均の工業化度が 0.7〜0.8 にある行の割合")
    print("    新の式の持ち分の上限（締め出しと熱を外す）＝1−0.7÷1.2＝0.4167・粗の収益がハードルを割る稼働の工業化度＝2.5×(√(1.2/0.7)−1)＝0.773")
    eb, ea = collections.defaultdict(list), collections.defaultdict(list)
    bandb, banda = [], []
    for s in seeds:
        b, x = hdroom(base, s), hdroom(arm, s)
        if b is None or x is None:
            continue
        for k, v in b[0].items():
            eb[k].append(v)
        for k, v in x[0].items():
            ea[k].append(v)
        bandb.append(b[1]); banda.append(x[1])
    for y in YEARS:
        for nat in MAIN:
            sb, sa = med([v[0] for v in eb.get((y, nat), [])]), med([v[0] for v in ea.get((y, nat), [])])
            ib, ia = med([v[1] for v in eb.get((y, nat), [])]), med([v[1] for v in ea.get((y, nat), [])])
            r = f4(sa / sb) if (sa is not None and sb) else "—"
            print(f"  {y} {nat}: shareW 基準 {f4(sb)} 腕 {f4(sa)}（腕÷基準 {r}）・meanTotInd 基準 {f4(ib)} 腕 {f4(ia)}")
    print(f"  0.7〜0.8 の行の割合（1840〜1930 年・eligibleCount>0 の国×四半期）：基準 {f4(med(bandb))} 腕 {f4(med(banda))}（{len(bandb)} 種）")


if __name__ == "__main__":
    main()
