# (1740) c220tp 腕の前の紙の見積もり（反証役の中 2 への答え・記録だけ・門にしない）。
# 使い方: python -X utf8 -I fade_est.py <基準の生> [種の起点=1] [種の数=10] [速さ=0.025]
# 基準の生（旧の世界）で港の外国の持分がある国×四半期（rule_s の portForeignShare＞0）ごとに、
#   受け手＝その国、持ち主＝その国を負かした旧の条約港の講和（peaceva_s の treatyPortLike=1）のうち直近の勝者、
#   国力＝score_s の scoreShare（世界の総量に対する割合＝NationalScore.ScoresByPower と同じ物差し）。
# 新の風化の比＝受け手÷(受け手＋持ち主)・1 四半期の削り＝速さ×比・半減の年＝ln2÷(−ln(1−削り))÷4 を数え、分布を印字する。
# 持ち主が見つからない国×四半期は比 1（新の式の既定）として別に数える。
# 同じ国×四半期で旧の式（自国÷列強〔isGreatShare=1〕の国力の中央値を 0.5 で割り Clamp01・速さ 0.025）の半減の年も並べる（同じ数え方の 2 本）。
import sys, os, csv, math, statistics

csv.field_size_limit(1 << 30)


def rows(path):
    with open(path, encoding="utf-8", newline="") as f:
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
        return v if math.isfinite(v) else None
    except (ValueError, TypeError):
        return None


def q(xs, p):
    if not xs:
        return None
    s = sorted(xs)
    return s[min(len(s) - 1, int(p * (len(s) - 1) + 0.5))]


def main():
    sys.stdout.reconfigure(newline="\n")   # 出力は LF
    d = sys.argv[1]
    s0 = int(sys.argv[2]) if len(sys.argv) > 2 else 1
    ns = int(sys.argv[3]) if len(sys.argv) > 3 else 10
    speed = float(sys.argv[4]) if len(sys.argv) > 4 else 0.025
    ratios = []; halfs = []; oldhalfs = []; noholder = 0; total = 0; last = {}
    for seed in range(s0, s0 + ns):
        pr = os.path.join(d, f"rule_s{seed}.tsv"); ps = os.path.join(d, f"score_s{seed}.tsv"); pp = os.path.join(d, f"peaceva_s{seed}.tsv")
        if not (os.path.isfile(pr) and os.path.isfile(ps) and os.path.isfile(pp)):
            continue
        peaces = {}
        for ix, r in rows(pp):
            if r[ix["path"]] == "peace" and r[ix["treatyPortLike"]] == "1":
                peaces.setdefault(r[ix["loser"]], []).append((int(float(r[ix["year"]])), r[ix["winner"]]))
        score = {}; great = {}
        for ix, r in rows(ps):
            v = fnum(r[ix["scoreShare"]])
            if v is not None:
                score[(r[ix["quarter"]], r[ix["nation"]])] = v
                if r[ix["isGreatShare"]] == "1":
                    great.setdefault(r[ix["quarter"]], []).append(v)
        gmed = {qq: sorted(vs)[len(vs) // 2] for qq, vs in great.items()}
        seen = set()
        for ix, r in rows(pr):
            k = (r[ix["quarter"]], r[ix["nation"]])
            if k in seen:
                continue
            seen.add(k)
            v = fnum(r[ix["portForeignShare"]])
            if not v or v <= 0:
                continue
            total += 1
            yr = int(float(r[ix["year"]]))
            hs = [w for (y, w) in peaces.get(k[1], []) if y <= yr]
            host = score.get(k)
            own = score.get((k[0], hs[-1])) if hs else None
            if host is None or own is None or host + own <= 0:
                noholder += 1; ratio = 1.0
            else:
                ratio = host / (host + own)
            ratios.append(ratio)
            cut = speed * ratio
            halfs.append(math.log(2) / -math.log(1 - cut) / 4 if cut > 0 else float("inf"))
            gm = gmed.get(k[0])
            oc = speed * min(1.0, max(0.0, (host / gm) / 0.5)) if (host is not None and gm and gm > 1e-9) else 0.0
            oldhalfs.append(math.log(2) / -math.log(1 - oc) / 4 if oc > 0 else float("inf"))
            last[(seed, k[1])] = (yr, v)
    print(f"# fade_est 種 {s0}〜{s0 + ns - 1}・速さ {speed}")
    print(f"持分のある国×四半期 {total}・持ち主が見つからない（比 1） {noholder}")
    if ratios:
        for p in (0.1, 0.25, 0.5, 0.75, 0.9):
            print(f"  比の {int(p * 100)} 分位 {q(ratios, p):.4f}・半減の年 {q(halfs, 1 - p):.1f}")
        for p in (0.1, 0.5, 0.9):
            print(f"  旧の式の半減の年 {int(p * 100)} 分位 {q(oldhalfs, p):.1f}")
        print(f"  旧の式で半減が 167 年を超える国×四半期 {sum(1 for h in oldhalfs if h > 167)}")
        print(f"  比の平均 {statistics.fmean(ratios):.4f}・半減が 167 年を超える国×四半期 {sum(1 for h in halfs if h > 167)}・50 年を超える {sum(1 for h in halfs if h > 50)}")
    print(f"持分のある最後の行（種・国・年・持分）")
    for (seed, n), (yr, v) in sorted(last.items()):
        print(f"  s{seed} {n} {yr} {v:.3f}")


if __name__ == "__main__":
    main()
