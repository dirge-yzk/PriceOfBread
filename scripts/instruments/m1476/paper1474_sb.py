# (1476) 合流の写し：種の起点を環境変数 SB（既定 1）で替える（S11＝SB=11）。元の台本から変えたのは種の range の 1 行だけ。
# (1474) c159qc 紙の台本と門の台本：清の 1783 年の都（1 番目の州）を北京へ。
# 計器の生（rule_s・secession_s・nation_s）を自分で読む＝エンジンの関数を呼ばない。
# 使い方: python paper1474.py <生のフォルダ> [種の数=10]
import csv, sys, os, math
csv.field_size_limit(10**9)
D = sys.argv[1]; NS = int(sys.argv[2]) if len(sys.argv) > 2 else 10
QING = "清"; BJ = "北京"; SH = "上海"; GZ = "広州"
YEARS = (1850, 1900, 1913, 1950)

def rows(path):
    with open(path, encoding="utf-8", newline="") as f:
        r = csv.reader(f, delimiter="\t"); h = next(r); ix = {k: i for i, k in enumerate(h)}
        for row in r: yield ix, row

def fnum(s):
    try: return float(s)
    except Exception: return float("nan")

gw_ok = 0; seeds_seen = 0
print("種\tq0北京km\tq0上海km\tq0北京reach\tq0上海reach\t門G-W\t新しい国の持つ清の州1950\t新しい国が清の州を持った最初の年\t上海の持ち主1850/1900/1950\t上海外国1900/1950\t広州外国1900/1950\t清の貿易÷GDP1850/1900/1913\t人口q0/1913/1950(千)\t伸び1913÷q0\t門L-P\t本国州1914\t門L-H")
for s in range(int(os.environ.get("SB","1")), int(os.environ.get("SB","1")) + NS):
    pr = os.path.join(D, f"rule_s{s}.tsv")
    if not os.path.exists(pr): print(f"{s}\t欠け"); continue
    seeds_seen += 1
    q0 = {}; owner = {}; forn = {}; home1914 = set(); q1914 = None
    nat0 = set(); qreg0 = set(); newheld = {}; firstnew = None
    for ix, row in rows(pr):
        q = int(row[ix["quarter"]]); y = int(row[ix["year"]]); n = row[ix["nation"]]; rg = row[ix["region"]]
        if q == 0:
            nat0.add(n)
            if n == QING: qreg0.add(rg)
        elif rg in qreg0 and n not in nat0:
            # 開幕に無い国（分離・建国でできた国）が清の初めの州を持つ
            if firstnew is None or y < firstnew: firstnew = y
            if y == 1950: newheld.setdefault(rg, n)
        if q == 0 and n == QING:
            q0[rg] = (fnum(row[ix["capitalDistanceKm"]]), fnum(row[ix["reachShare"]]))
        if rg in (SH, GZ) and y in YEARS and (rg, y) not in owner:
            owner[(rg, y)] = n; forn[(rg, y)] = fnum(row[ix["ruleForeignShare"]])
        if y == 1914 and n == QING:
            if q1914 is None: q1914 = q
            if q == q1914 and row[ix["tier"]] != "Colonial": home1914.add(rg)
    go = len(newheld); firsty = firstnew
    pop = {}; tr = {}
    for ix, row in rows(os.path.join(D, f"nation_s{s}.tsv")):
        if row[ix["nation"]] != QING: continue
        q = int(row[ix["quarter"]]); y = int(row[ix["year"]])
        if q == 0: pop[0] = fnum(row[ix["populationK"]])
        if y in YEARS and y not in pop:
            pop[y] = fnum(row[ix["populationK"]])
            g = fnum(row[ix["nominalGdpPerYear"]])
            tr[y] = (fnum(row[ix["exportsPerClearing"]]) + fnum(row[ix["importsPerClearing"]])) / g if g > 0 else float("nan")
    bj = q0.get(BJ, (math.nan, math.nan)); sh = q0.get(SH, (math.nan, math.nan))
    gw = (bj[0] == 0.0) and (1000.0 < sh[0] < 1100.0)
    gw_ok += gw
    gro = pop.get(1913, math.nan) / pop[0] if pop.get(0) else math.nan
    lp = "緑" if (gro == gro and 0.11 <= gro <= 19.0) else ("欠け" if gro != gro else "赤")
    lh = "緑" if len(home1914) >= 2 else "赤"
    f = lambda d, k: ("%.3f" % d[k]) if k in d and d[k] == d[k] else "-"
    print(f"{s}\t{bj[0]:.1f}\t{sh[0]:.1f}\t{bj[1]:.3f}\t{sh[1]:.3f}\t{'緑' if gw else '赤'}\t{go}\t{firsty if firsty else '-'}\t"
          f"{owner.get((SH,1850),'-')}/{owner.get((SH,1900),'-')}/{owner.get((SH,1950),'-')}\t"
          f"{f(forn,(SH,1900))}/{f(forn,(SH,1950))}\t{f(forn,(GZ,1900))}/{f(forn,(GZ,1950))}\t"
          f"{f(tr,1850)}/{f(tr,1900)}/{f(tr,1913)}\t{pop.get(0,math.nan):.0f}/{pop.get(1913,math.nan):.0f}/{pop.get(1950,math.nan):.0f}\t{gro:.3f}\t{lp}\t{len(home1914)}\t{lh}")
print(f"門G-W（q0 で北京 0km・上海 1000〜1100km）：{gw_ok}/{seeds_seen} 種で緑＝{'緑' if gw_ok == seeds_seen == NS else '赤'}")
