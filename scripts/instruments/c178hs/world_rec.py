# (1575) c178hs の紙の台本＝世界の予言の記録（門にしない・採否に使わない）。
# 使い方: python -I -X utf8 world_rec.py <基線の生> <腕の生> <ヌル腕の生> [種の起点=1] [種の数=10]
#   ① 初めの 12 か月（四半期 0〜3）の国ごとの総人口と名目 GDP の、基線に対する相対の差の最大（種ごと・全ての国）。
#   ② 6 大国（国の番号 0 仏・2 英・3 米・4 露・5 普・7 墺＝開幕の並び）の 1850・1913 年の総人口と名目 GDP の
#      種の中央値の差 |腕−基線| を、ヌル腕の差 |N1−基線| で割った倍率。
# 読むのは nation_s<種>.tsv の列 quarter・year・nationIndex・totalPopulationK・nominalGdpPerYear だけ。
import sys, os, statistics

COLS = ("quarter", "year", "nationIndex", "totalPopulationK", "nominalGdpPerYear")
BIG6 = {0: "仏", 2: "英", 3: "米", 4: "露", 5: "普", 7: "墺"}


def load(d, s):
    p = os.path.join(d, f"nation_s{s}.tsv")
    if not os.path.exists(p):
        return None
    with open(p, encoding="utf-8") as f:
        head = f.readline().rstrip("\n").split("\t")
        ix = [head.index(c) for c in COLS]
        rows = []
        for line in f:
            a = line.rstrip("\n").split("\t")
            try:
                rows.append((int(a[ix[0]]), int(a[ix[1]]), int(a[ix[2]]), float(a[ix[3]]), float(a[ix[4]])))
            except (ValueError, IndexError):
                continue
    return rows


def first12(rows):
    return {(q, n): (pop, gdp) for q, y, n, pop, gdp in rows if q <= 3}


def year_mean(rows, yr):
    acc = {}
    for q, y, n, pop, gdp in rows:
        if y == yr and n in BIG6:
            a = acc.setdefault(n, [0.0, 0.0, 0])
            a[0] += pop; a[1] += gdp; a[2] += 1
    return {n: (a[0] / a[2], a[1] / a[2]) for n, a in acc.items() if a[2] > 0}


def rel(a, b):
    den = max(abs(a), abs(b), 1e-12)
    return abs(a - b) / den


def main():
    base, arm, null = sys.argv[1], sys.argv[2], sys.argv[3]
    s0 = int(sys.argv[4]) if len(sys.argv) > 4 else 1
    ns = int(sys.argv[5]) if len(sys.argv) > 5 else 10
    seeds = list(range(s0, s0 + ns))
    print(f"# world_rec 基線={base} 腕={arm} ヌル={null} 種={seeds[0]}..{seeds[-1]}（記録だけ・門にしない）")
    worst = 0.0; n_seen = 0
    per = {}
    for s in seeds:
        rb, ra, rn = load(base, s), load(arm, s), load(null, s)
        if rb is None or ra is None:
            print(f"種{s}\t欠け"); continue
        fb, fa = first12(rb), first12(ra)
        m = 0.0
        for k, (pb, gb) in fb.items():
            if k in fa:
                pa, ga = fa[k]; m = max(m, rel(pa, pb), rel(ga, gb)); n_seen += 1
        worst = max(worst, m)
        print(f"種{s}\t初め12か月の相対差の最大\t{m:.3e}")
        for yr in (1850, 1913):
            for tag, rr in (("b", rb), ("a", ra), ("n", rn)):
                if rr is None: continue
                for n, v in year_mean(rr, yr).items():
                    per.setdefault((yr, n, tag), []).append(v)
    print(f"全体\t初め12か月の相対差の最大\t{worst:.3e}\t比べた行\t{n_seen}\t1e-6 以内\t{'はい' if worst <= 1e-6 else 'いいえ'}")
    for yr in (1850, 1913):
        for n, nm in BIG6.items():
            vals = {t: per.get((yr, n, t)) for t in "ban"}
            if not vals["b"] or not vals["a"]:
                print(f"{yr}\t{nm}\t欠け"); continue
            out = [f"{yr}", nm]
            for j, lab in ((0, "人口"), (1, "GDP")):
                mb = statistics.median(v[j] for v in vals["b"]); ma = statistics.median(v[j] for v in vals["a"])
                if vals["n"]:
                    mn = statistics.median(v[j] for v in vals["n"]); wn = abs(mn - mb)
                    ratio = abs(ma - mb) / wn if wn > 0 else float("inf")
                    out.append(f"{lab} 腕−基線 {ma - mb:+.4g} ヌル幅 {wn:.4g} 倍率 {ratio:.2f}")
                else:
                    out.append(f"{lab} 腕−基線 {ma - mb:+.4g} ヌル無し")
            print("\t".join(out))


if __name__ == "__main__":
    main()
