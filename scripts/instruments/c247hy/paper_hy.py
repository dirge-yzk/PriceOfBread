# (1829) c247hy 紙の台本：水力発電の機械の係数 0.647 を一生の中ほどへ（2 の 54・台帳 A072 ①・(1789) el と同じ比 0.467）。
# 使い方: python -X utf8 -I paper_hy.py <基準の生> <腕の生 か -> <種の起点> [種の数=10] [places.json]
#   合流は M（種 1〜10）と S11（種 11〜20）にそのまま掛ける。腕の生に "-" を渡すと基準だけを数える（事前登録の今の盤面）。
#   出す物は全て記録（採否は合流の M と S11 の止める線が決める）。基準と腕を同じ台本で数える（⑰）。
#   [K] 境の石炭の値段（紙）：水力の単位費用＝石炭火力の単位費用となる石炭の値段 Pc*＝(m_h−0.149)÷c×Pm（自己費用と労働の投入は 4 本とも同じ＝差に出ない）。
#       el の前（m_h 0.647・石炭 0.9）・今（0.647・0.42）・後（0.302・0.42）の 3 つ。国×年（pcost_s の priceDemW の 機械 と 石炭・両方が正の行）で Pc＞Pc* の割合。
#   [L] 同じ盤面で旧と新の規則を数える（恒等の計器の代わりの紙＝教訓 ①）：recipeout_s の unitCostOutW で、水力発電が電力の 4 本の中で最も安い国×年の数を
#       旧（そのまま）と新（水力の単位費用−0.345×Pm）で数える〈近似＝国の値段の重み付けの平均で引く〉。
#   [1] 電力の作り方ごとの outputSum：水力の割合（1913・1930・1950）国ごと・世界。
#   [2] 水力発電の最初の産出の年（recipeout_s の年の刻み＝10 年ごと＋1913）国ごと（種の中央）。
#   [3] 電力の値（pcost_s の priceDemW を demandQty で重み付けた世界の平均）。
#   [4] η＜0.7 の種×州の数（prodcap_s・c235el/read_el.py の prov_eta）。表が無い種は数えない。
#   [5] hydro の大きい州（開幕の人口千人あたりの MW の上位 12）の人口：開幕・ピーク・最後・ピークの後の最小÷ピーク（フォートウィリアムの型＝(1792) 教訓 ①）。
import sys, os, json, statistics
from collections import defaultdict

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "c235el"))
from read_el import read, fl, prov_eta  # noqa: E402

M_OLD, M_NEW, M_COAL = 0.647, 0.302, 0.149
COAL_PRE, COAL_NOW = 0.9, 0.42
ELEC = ["(既定)", "水力発電", "蒸気タービン", "石油火力"]
NATS = [("伊", "サルデーニャ＝ピエモンテ"), ("スイス", "スイス"), ("スウェーデン", "スウェーデン"), ("デンマーク(ノルウェーを含む)", "デンマーク"),
        ("英", "イギリス"), ("米", "アメリカ"), ("独", "プロイセン")]
YS = [1913, 1930, 1950]


def prices(raw, s):
    ix, rows = read(raw, "pcost", s)
    out = {}
    if ix is None:
        return out
    for r in rows:
        g = r[ix["good"]]
        if g in ("機械", "石炭", "電力"):
            out[(int(fl(r[ix["year"]])), r[ix["nation"]], g)] = (fl(r[ix["priceDemW"]]), fl(r[ix["demandQty"]]))
    return out


def recipe_rows(raw, s):
    ix, rows = read(raw, "recipeout", s)
    out = {}
    if ix is None:
        return out
    for r in rows:
        if r[ix["good"]] != "電力":
            continue
        out[(int(fl(r[ix["year"]])), r[ix["nation"]], r[ix["recipe"]])] = (fl(r[ix["outputSum"]]), fl(r[ix["unitCostOutW"]]), int(fl(r[ix["producers"]])))
    return out


def side(lab, raw, seeds, places):
    print(f"== {lab}: {raw}（種 {seeds[0]}〜{seeds[-1]}）")
    ratio = defaultdict(list); kb = defaultdict(lambda: [0, 0, 0, 0]); lcnt = defaultdict(lambda: [0, 0, 0])
    share = defaultdict(lambda: [0.0, 0.0]); first = defaultdict(list); ep = defaultdict(lambda: [0.0, 0.0])
    have = 0
    for s in seeds:
        pr = prices(raw, s); ro = recipe_rows(raw, s)
        if not pr or not ro:
            continue
        have += 1
        fy = {}
        for (y, n, g), (p, q) in pr.items():
            if g == "機械":
                pc = pr.get((y, n, "石炭"), (0.0, 0.0))[0]
                if p > 0 and pc > 0:
                    a = kb[y]; a[0] += 1; ratio[y].append(pc / p)
                    a[1] += pc > (M_OLD - M_COAL) / COAL_PRE * p
                    a[2] += pc > (M_OLD - M_COAL) / COAL_NOW * p
                    a[3] += pc > (M_NEW - M_COAL) / COAL_NOW * p
            if g == "電力" and q > 0 and p > 0:
                ep[y][0] += p * q; ep[y][1] += q
        for (y, n, rc), (o, uc, k) in ro.items():
            if rc != "水力発電" or k <= 0:
                continue
            pm = pr.get((y, n, "機械"), (0.0, 0.0))[0]
            others = [ro[(y, n, x)][1] for x in ELEC if x != "水力発電" and (y, n, x) in ro and ro[(y, n, x)][2] > 0 and ro[(y, n, x)][1] > 0]
            if not others or not (uc > 0) or not (pm > 0):
                continue
            c = lcnt[y]; c[0] += 1; c[1] += uc < min(others); c[2] += uc - (M_OLD - M_NEW) * pm < min(others)
        for (y, n, rc), (o, uc, k) in ro.items():
            if rc not in ELEC:
                continue
            for lab2, nat in NATS + [("世界", None)]:
                if nat is None or n == nat:
                    share[(y, lab2)][1] += o
                    if rc == "水力発電":
                        share[(y, lab2)][0] += o
            if rc == "水力発電" and o > 0:
                fy[n] = min(fy.get(n, 9999), y)
        for lab2, nat in NATS:
            first[lab2].append(fy.get(nat, 9999))
    print(f"  種の表がそろった数 {have}")
    print("[K] 境の石炭の値段 Pc*÷Pm：el の前 {:.3f}・今 {:.3f}・後 {:.3f}（紙の式）".format((M_OLD - M_COAL) / COAL_PRE, (M_OLD - M_COAL) / COAL_NOW, (M_NEW - M_COAL) / COAL_NOW))
    for y in sorted(kb):
        if y < 1880:
            continue
        a = kb[y]
        q = sorted(ratio[y]); md = q[len(q) // 2] if q else float("nan"); p90 = q[int(len(q) * 0.9)] if q else float("nan")
        print(f"  {y}: 石炭÷機械の値段 中央 {md:.3f}・上位 1 割の境 {p90:.3f}・国×種 {a[0]}・石炭の値段が境より上（水力が石炭火力より安い）el の前 {a[1]}・今 {a[2]}・後 {a[3]}")
    print("[L] 水力発電が電力の 4 本で最も安い国×年（同じ盤面・旧と新）〈近似〉")
    for y in sorted(lcnt):
        if y < 1880:
            continue
        c = lcnt[y]
        print(f"  {y}: 比べた国×種 {c[0]}・旧 {c[1]}・新 {c[2]}")
    print("[1] 水力の割合（電力 4 本の outputSum の和に対して・種の和）")
    for lab2, _ in NATS + [("世界", None)]:
        print("  " + lab2 + ": " + "・".join(f"{y} {share[(y, lab2)][0] / share[(y, lab2)][1]:.3f}（和 {share[(y, lab2)][1] / max(1, have):.4g}）" if share[(y, lab2)][1] > 0 else f"{y} 産出なし" for y in YS))
    print("[2] 水力発電の最初の産出の年（種の中央・9999＝出ない）")
    print("  " + "・".join(f"{lab2} {statistics.median(v):.0f}" for lab2, v in first.items() if v))
    print("[3] 電力の値（demandQty で重み付けた世界の平均・種の和）")
    print("  " + "・".join(f"{y} {ep[y][0] / ep[y][1]:.4g}" for y in sorted(ep) if y >= 1900 and ep[y][1] > 0))
    if places:
        hyd = {p["name"]: float(p.get("hydro", 0.0)) for p in json.load(open(places, encoding="utf-8-sig"))}
        pe = prov_eta(raw, seeds, hyd)
        print("[4] η＜0.7 の種×州（prodcap_s・水車か水力発電の産出が正の州）")
        for y, rows in pe.items():
            print(f"  {y}: 種×州 {len(rows)}・η<0.7 {sum(1 for r in rows if r[0] < 0.7)}・η<0.5 {sum(1 for r in rows if r[0] < 0.5)}")
        big(raw, seeds, hyd)


def big(raw, seeds, hyd):
    pops = defaultdict(list)
    for s in seeds:
        ix, rows = read(raw, "region", s)
        if ix is None:
            continue
        ser = defaultdict(list)
        for r in rows:
            ser[r[ix["region"]]].append((int(fl(r[ix["quarter"]])), fl(r[ix["populationK"]])))
        for reg, v in ser.items():
            if hyd.get(reg, 0.0) > 0:
                v.sort(); ps = [x[1] for x in v]
                if ps and ps[0] > 0:
                    k = max(range(len(ps)), key=lambda i: ps[i])
                    pops[reg].append((s, ps[0], ps[k], ps[-1], min(ps[k:]) / ps[k] if ps[k] > 0 else 0.0))
    top = sorted(pops, key=lambda r: -hyd[r] / statistics.median(x[1] for x in pops[r]))[:12]
    print("[5] hydro の大きい州（MW÷開幕の人口千人の上位 12）：開幕・ピーク・最後（千人・種の中央）・ピークの後の最小÷ピークの最小（種）")
    for r in top:
        v = pops[r]
        print(f"  {r}: MW {hyd[r]:.3g}・開幕 {statistics.median(x[1] for x in v):.4g}・ピーク {statistics.median(x[2] for x in v):.4g}・最後 {statistics.median(x[3] for x in v):.4g}・崩れ {min(x[4] for x in v):.3f}（種 {min(v, key=lambda x: x[4])[0]}）")


def main():
    base, arm, s0 = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    places = sys.argv[5] if len(sys.argv) > 5 else None
    seeds = list(range(s0, s0 + n))
    side("基準", base, seeds, places)
    if arm != "-":
        side("腕", arm, seeds, places)


if __name__ == "__main__":
    main()
