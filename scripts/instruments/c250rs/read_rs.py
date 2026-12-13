# (1842) c250rs 席 0 の再開の注文の読み手（事前登録 measurements/m1842_20261213_prereg_rs.txt の ①〜⑤）。
# 呼び方：python -I -X utf8 read_rs.py <生のフォルダ>[:<ラベル>] [<生のフォルダ>[:<ラベル>] ...]
#   例（合流）：read_rs.py D:/PoB_work/keep_1841/base_ins:基線M <M の ins>:腕M E:/PoB_work/keep_1841/a11:基線S11 <S11 の生>:腕S11
#   種はフォルダの中の recipeout_s<N>.tsv の N をそのまま使う（種の起点は名に入っている）。
# 読む表：recipeout_s・nationgood_s・mongood_s・spend_s（どれも S11 の名簿 measurements/m1740_20261209/s11_tables.txt にある）。
# エンジンの関数は呼ばない（表の行を数えるだけ）。数はどれも種ごとの値と種の中央値。
import sys, os, re, glob, statistics

YEAR = 1900
NEW_RECIPES = [("缶詰", "(既定)"), ("缶詰", "魚の缶詰"), ("ソーダ灰", "ルブラン法"), ("ソーダ灰", "ソルベー法"), ("ガス", "(既定)"),
               ("灯油", "石油ケロシン"), ("ゴム", "(既定)"), ("革", "クロムなめし"), ("内燃機関", "(既定)")]
REIG = "止まった工場の再開の発注"


def rows(p):
    with open(p, encoding="utf-8", newline="") as f:
        head = f.readline().rstrip("\r\n").split("\t")
        for ln in f:
            v = ln.rstrip("\r\n").split("\t")
            yield dict(zip(head, v))


def fl(x):
    try:
        return float(x)
    except (TypeError, ValueError):
        return float("nan")


def med(xs):
    xs = [x for x in xs if x == x]
    return statistics.median(xs) if xs else float("nan")


def one(d, seed):
    r = {}
    ro = os.path.join(d, f"recipeout_s{seed}.tsv")
    cap = {"石油ケロシン": 0.0, "(既定)": 0.0}
    out = {"石油ケロシン": 0.0, "(既定)": 0.0}
    crude_sc = {"E": 0.0, "N": 0.0}
    first_sc = {k: None for k in NEW_RECIPES}
    first_out = {k: None for k in NEW_RECIPES}
    seat0_rows = 0
    sz_rows = 0; sz_sum = 0.0; has_sz = False
    sf_all = 0; sf_kero = 0; has_sf = False   # 列 seatFracN（端数の席 0<Scale<1・門が開いた工場の数・1900 年）
    out1900 = {k: 0.0 for k in NEW_RECIPES}
    for x in rows(ro):
        y = int(x["year"]); g = x["good"]; rc = x["recipe"]
        sc = fl(x["scaleSum"]); o = fl(x["outputSum"])
        if "seatZeroOrder" in x:
            has_sz = True
            v = fl(x["seatZeroOrder"])
            if v > 0:
                sz_rows += 1; sz_sum += v
        k = (g, rc)
        if k in first_sc:
            if sc > 0 and (first_sc[k] is None or y < first_sc[k]): first_sc[k] = y
            if o > 0 and (first_out[k] is None or y < first_out[k]): first_out[k] = y
        if y != YEAR: continue
        if "seatFracN" in x:
            has_sf = True
            nf = int(fl(x["seatFracN"])) if fl(x["seatFracN"]) == fl(x["seatFracN"]) else 0
            sf_all += nf
            if g == "灯油" and rc == "石油ケロシン": sf_kero += nf
        if k in out1900: out1900[k] += o
        if g == "灯油" and rc in cap:
            cap[rc] += fl(x["capacitySum"]); out[rc] += o
        if g == "原油" and x["class"] in crude_sc:
            crude_sc[x["class"]] += sc
        if x["class"] == "F" and sc == 0 and int(x["producers"]) > 0:
            seat0_rows += 1
    r["灯油の能力 石油ケロシン"] = cap["石油ケロシン"]; r["灯油の能力 鯨油(既定)"] = cap["(既定)"]
    r["灯油の産出 石油ケロシン"] = out["石油ケロシン"]
    r["原油の規模 E"] = crude_sc["E"]; r["原油の規模 N"] = crude_sc["N"]
    r["F級で規模0の製法×国の行(1900)"] = seat0_rows
    if has_sz:
        r["席0の注文が正の製法×国×年の行"] = sz_rows; r["席0の注文の和(表の行)"] = sz_sum
    if has_sf:
        r["端数の席(0<Scale<1)で門が開いた工場の数(1900)"] = sf_all; r["そのうち石油ケロシン(1900)"] = sf_kero
    for k in NEW_RECIPES:
        r[f"最初に規模が正の年 {k[0]}|{k[1]}"] = first_sc[k] if first_sc[k] is not None else float("nan")
        r[f"最初に産出が正の年 {k[0]}|{k[1]}"] = first_out[k] if first_out[k] is not None else float("nan")
        r[f"産出(1900) {k[0]}|{k[1]}"] = out1900[k]
    ng = os.path.join(d, f"nationgood_s{seed}.tsv")
    crude = 0.0; rubber = 0.0; ice = 0.0; crude_dem_n = 0
    for x in rows(ng):
        if int(x["year"]) != YEAR: continue
        if x["good"] == "原油":
            crude += fl(x["producedQty"])
            if fl(x["demandQty"]) > 0: crude_dem_n += 1
        elif x["good"] == "生ゴム": rubber += fl(x["producedQty"])
        elif x["good"] == "内燃機関": ice += fl(x["producedQty"])
    r["原油の産出(1900)"] = crude; r["原油の需要がある国(1900)"] = crude_dem_n
    r["生ゴムの産出(1900)"] = rubber; r["内燃機関の産出(1900)"] = ice
    mg = os.path.join(d, f"mongood_s{seed}.tsv")
    lo = [fl(x["pxLoYears_le0.05"]) for x in rows(mg) if x["goodName"] == "原油"]
    r["原油の値段が底の年数(国の中央値)"] = med(lo)
    sp = os.path.join(d, f"spend_s{seed}.tsv")
    tot = 0.0
    for x in rows(sp):
        if x.get("slotName") == REIG:
            tot += fl(x["payPerMonth"]) * fl(x["monthsCount"])
    r["再開の発注の支出の和(spend)"] = tot
    return r


def main(args):
    if not args:
        print(__doc__ or "引数：<生のフォルダ>[:<ラベル>] ..."); return 2
    allres = []
    for a in args:
        m = re.match(r"^(.*?)(?::([^:/\\]+))?$", a)
        d, lab = m.group(1), m.group(2) or os.path.basename(a.rstrip("/"))
        seeds = sorted(int(re.search(r"_s(\d+)\.tsv$", p).group(1)) for p in glob.glob(os.path.join(d, "recipeout_s*.tsv")))
        per = {s: one(d, s) for s in seeds}
        allres.append((lab, d, seeds, per))
    keys = []
    for _, _, _, per in allres:
        for rr in per.values():
            for k in rr:
                if k not in keys: keys.append(k)
    for lab, d, seeds, per in allres:
        print(f"== {lab}  {d}  種 {seeds[0] if seeds else '-'}〜{seeds[-1] if seeds else '-'}（{len(seeds)} 本）")
        for k in keys:
            vals = [per[s].get(k, float("nan")) for s in seeds]
            print(f"{k}\t中央値 {med(vals):.6g}\t種ごと " + " ".join(f"{v:.4g}" for v in vals))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
