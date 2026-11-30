# (1487) 合流：c161cp/paper1486.py の写しに種の起点（第 3 引数）を足した物。(1486) c161cp 紙の台本と門の台本：露・ビルマ・西山朝の 1783 年の都（1 番目の州）を国の座標の都へ。
# 計器の生（region_s・rule_s・nation_s）を自分で読む＝エンジンの関数を呼ばない。
# 使い方: python paper1486.py <生のフォルダ> [種の数=10]
import csv, sys, os, math
csv.field_size_limit(10**9)
sys.stdout.reconfigure(newline="\n")   # 出力を LF に（Windows の文字モードの CRLF を避ける）
D = sys.argv[1]; NS = int(sys.argv[2]) if len(sys.argv) > 2 else 10; SB = int(sys.argv[3]) if len(sys.argv) > 3 else 1   # (1487) 種の起点（S11 は 11）
NEW = {"ロシア": "サンクトペテルブルク", "ビルマ": "アマラプラ", "西山朝": "フエ"}
OLD = {"ロシア": "モスクワ", "ビルマ": "ラングーン", "西山朝": "ハノイ"}
YEARS = (1850, 1900, 1913, 1950)

def rows(path):
    with open(path, encoding="utf-8", newline="") as f:
        r = csv.reader(f, delimiter="\t"); h = next(r); ix = {k: i for i, k in enumerate(h)}
        for row in r: yield ix, row

def fnum(s):
    try: return float(s)
    except Exception: return float("nan")

gw = {n: 0 for n in NEW}; gwr = 0; lh_ok = 0; seen = 0
print("種\t露q0の1番目/ペテルブルクkm\tビルマq0の1番目\t西山朝q0の1番目\t門G-W\t露の本国州1914\t門L-H\t旧の都の持ち主1850/1900/1950（露・ビルマ・西山朝）\t新の都の持ち主1950\t持ち州の数1850/1900/1950（露・ビルマ・西山朝）\t露の実質GDPの順位1913\t露の人口q0/1913/1950(千)")
for s in range(SB, SB + NS):
    pg = os.path.join(D, f"region_s{s}.tsv")
    if not os.path.exists(pg): print(f"{s}\t欠け"); continue
    seen += 1
    first = {}; home1914 = set(); q1914 = None; owner = {}; cnt = {}
    for ix, row in rows(pg):
        q = int(row[ix["quarter"]]); y = int(row[ix["year"]]); n = row[ix["nation"]]; rg = row[ix["region"]]
        if q == 0 and n in NEW and n not in first: first[n] = rg
        if n == "ロシア" and y == 1914:
            if q1914 is None: q1914 = q
            if q == q1914 and row[ix["tier"]] != "Colonial" and fnum(row[ix["activeFlag"]]) != 0: home1914.add(rg)
        if y in YEARS:
            key = (rg, y)
            if rg in OLD.values() or rg in NEW.values():
                owner.setdefault(key, (q, n))
            if n in NEW:
                cnt.setdefault((n, y), {}).setdefault(q, set()).add(rg)
    # 露の都の距離（rule_s は計器 9 国だけ＝露だけ読める）
    spb = float("nan")
    pr = os.path.join(D, f"rule_s{s}.tsv")
    if os.path.exists(pr):
        for ix, row in rows(pr):
            if int(row[ix["quarter"]]) != 0: break
            if row[ix["nation"]] == "ロシア" and row[ix["region"]] == NEW["ロシア"]: spb = fnum(row[ix["capitalDistanceKm"]])
    ok = all(first.get(n) == c for n, c in NEW.items()) and spb == 0.0
    for n, c in NEW.items(): gw[n] += first.get(n) == c
    gwr += ok
    lh = len(home1914) >= 2; lh_ok += lh
    # 露の 1913 年の実質 GDP の順位と人口
    g13 = {}; pop = {}; q13 = None
    for ix, row in rows(os.path.join(D, f"nation_s{s}.tsv")):
        q = int(row[ix["quarter"]]); y = int(row[ix["year"]]); n = row[ix["nation"]]
        if y == 1913:
            if q13 is None: q13 = q
            if q == q13: g13[n] = fnum(row[ix["realGdpPerYear"]])
        if n == "ロシア":
            if q == 0: pop[0] = fnum(row[ix["populationK"]])
            if y in (1913, 1950) and y not in pop: pop[y] = fnum(row[ix["populationK"]])
    rk = sorted((v for v in g13.values() if v == v), reverse=True)
    rr = (rk.index(g13["ロシア"]) + 1) if g13.get("ロシア") in rk else "-"
    def own(c):
        return "/".join(owner.get((c, y), (0, "-"))[1] for y in (1850, 1900, 1950))
    def nc(n):
        out = []
        for y in (1850, 1900, 1950):
            d = cnt.get((n, y))
            out.append(str(len(d[min(d)])) if d else "0")
        return "/".join(out)
    print(f"{s}\t{first.get('ロシア','-')}/{spb:.1f}\t{first.get('ビルマ','-')}\t{first.get('西山朝','-')}\t{'緑' if ok else '赤'}\t{len(home1914)}\t{'緑' if lh else '赤'}\t"
          f"{own(OLD['ロシア'])}・{own(OLD['ビルマ'])}・{own(OLD['西山朝'])}\t"
          f"{owner.get((NEW['ロシア'],1950),(0,'-'))[1]}・{owner.get((NEW['ビルマ'],1950),(0,'-'))[1]}・{owner.get((NEW['西山朝'],1950),(0,'-'))[1]}\t"
          f"{nc('ロシア')}・{nc('ビルマ')}・{nc('西山朝')}\t{rr}\t{pop.get(0,math.nan):.0f}/{pop.get(1913,math.nan):.0f}/{pop.get(1950,math.nan):.0f}")
print(f"門G-W（q0 で 3 国の 1 番目の州が新しい都・露のペテルブルクの capitalDistanceKm が 0）：{gwr}/{seen} 種で緑（国ごと 露 {gw['ロシア']}・ビルマ {gw['ビルマ']}・西山朝 {gw['西山朝']}）＝{'緑' if gwr == seen == NS else '赤'}")
print(f"門L-H（露の 1914 年の本国格の州が 2 以上＝HomeProvinces1914 13 の 1/10＝1.3 の外で赤）：{lh_ok}/{seen} 種で緑＝{'緑' if lh_ok == seen == NS else '赤'}")
