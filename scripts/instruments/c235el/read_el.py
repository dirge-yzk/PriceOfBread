# (1789) c235el 紙の台本：送電網と電化インフラを消す・火力 3 本の燃料を約 0.47 倍・州の水力の素の量（上書き 17 の列 ②・台帳 A070）の読み。
# 使い方: python -X utf8 -I read_el.py <基準の生> <腕の生> <種の起点> [種の数=10] [places.json]
#   腕の生に "-" を渡すと基準だけを数える（事前登録の今の盤面の数え）。
# 出す物は全て記録（採否は合流の M と S11 の止める線が決める）。基準と腕を同じ台本で数える（⑰）。予言は事前登録 measurements/m1789_20261211_prereg_el.txt の §2。
#   [A] 発見の行の開き（disc_s の E 行）：石炭火力・水力発電・蒸気タービン・石油火力。開いた種の数・最初の国と年。
#   [B] 電力（nationgood_s）：世界の産出の和・値の中央（産出が正の国）。年ごと。
#   [C] ガス（nationgood_s）：世界の需要の和と、腕÷基準。
#   [D] 作り方の産出（recipeout_s）：水車・水力発電・電力の (既定)＝石炭火力・蒸気タービン・石油火力・ガス灯（電化インフラ）。世界の和と上位の国。
#   [E] 電化インフラの充足の上界（基準だけ）：ガス灯の産出÷電化インフラの需要（nationgood_s の demandQty＝国の買いの望み）。
#   [F] 国の支払い率（nation_s の payRateMeanShare）：国の平均の平均。
#   [G] 紙の η（国の粒度の近似）：H＝Σ州の hydro÷0.75・D_w＝水車の産出÷70・E＝水力発電の産出÷0.25÷70（産出は年の終わりの月の流れ）。η＝H÷(H＋E＋D_w)。places.json を渡した時だけ。
import sys, os, json
from collections import defaultdict

YEARS = [1800, 1830, 1850, 1880, 1900, 1913, 1930, 1950]
ROWS = ["石炭火力", "水力発電", "蒸気タービン", "石油火力"]
RECIPES = [("労働力", "水車"), ("電力", "水力発電"), ("電力", "(既定)"), ("電力", "蒸気タービン"), ("電力", "石油火力"), ("電化インフラ", "ガス灯"), ("電化インフラ", "電灯網")]


def read(raw, name, seed):
    p = os.path.join(raw, f"{name}_s{seed}.tsv")
    if not os.path.exists(p):
        return None, None
    with open(p, "rb") as f:
        lines = [l.rstrip("\r") for l in f.read().decode("utf-8").split("\n") if l.strip()]
    head = lines[0].split("\t")
    return {c: k for k, c in enumerate(head)}, [l.split("\t") for l in lines[1:]]


def fl(x):
    try:
        v = float(x)
        return v if v == v else 0.0
    except ValueError:
        return 0.0


def seeds_of(s0, n):
    return list(range(s0, s0 + n))


def disc(raw, seeds):
    first = {r: [] for r in ROWS}
    for s in seeds:
        ix, rows = read(raw, "disc", s)
        if ix is None:
            continue
        got = {}
        for r in rows:
            if r[ix["kind"]] != "E":
                continue
            row = r[ix["row"]]
            if row in first and row not in got:
                got[row] = (int(fl(r[ix["year"]])), r[ix["nation"]])
        for row in ROWS:
            if row in got:
                first[row].append((s,) + got[row])
    return first


def nationgood(raw, seeds, good):
    prod = defaultdict(float); dem = defaultdict(float); price = defaultdict(list)
    for s in seeds:
        ix, rows = read(raw, "nationgood", s)
        if ix is None:
            continue
        for r in rows:
            if r[ix["good"]] != good:
                continue
            y = int(fl(r[ix["year"]]))
            if y not in YEARS:
                continue
            q = fl(r[ix["producedQty"]]); prod[y] += q; dem[y] += fl(r[ix["demandQty"]])
            if q > 0:
                price[y].append(fl(r[ix["priceMeanGold"]]))
    n = max(1, len(seeds))
    med = {y: (sorted(v)[len(v) // 2] if v else float("nan")) for y, v in price.items()}
    return {y: prod[y] / n for y in prod}, {y: dem[y] / n for y in dem}, med


def recipeout(raw, seeds):
    tot = defaultdict(float); by = defaultdict(lambda: defaultdict(float))
    for s in seeds:
        ix, rows = read(raw, "recipeout", s)
        if ix is None:
            continue
        for r in rows:
            k = (r[ix["good"]], r[ix["recipe"]])
            if k not in RECIPES:
                continue
            y = int(fl(r[ix["year"]]))
            if y not in YEARS:
                continue
            v = fl(r[ix["outputSum"]])
            tot[(k, y)] += v; by[(k, y)][r[ix["nation"]]] += v
    n = max(1, len(seeds))
    return {k: v / n for k, v in tot.items()}, by


def payrate(raw, seeds):
    acc = defaultdict(list)
    for s in seeds:
        ix, rows = read(raw, "nation", s)
        if ix is None or "payRateMeanShare" not in ix:
            continue
        for r in rows:
            y = int(fl(r[ix["year"]]))
            if y in YEARS:
                acc[y].append(fl(r[ix["payRateMeanShare"]]))
    return {y: sum(v) / len(v) for y, v in acc.items() if v}


def hydro_by_nation(places, world):
    pl = {p["name"]: p for p in json.load(open(places, encoding="utf-8-sig"))}
    w = json.load(open(world, encoding="utf-8-sig"))
    out = {}
    for n in w["nations"]:
        names = [p["city"] for p in n["provinces"]]
        out[n["name"]] = sum(float(pl.get(x, {}).get("hydro", 0.0)) for x in names)
    return out


def main():
    base, arm, s0 = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    places = sys.argv[5] if len(sys.argv) > 5 else None
    seeds = seeds_of(s0, n)
    sides = [("基準", base)] + ([("腕", arm)] if arm != "-" else [])
    print(f"# read_el 種 {seeds[0]}〜{seeds[-1]}・基準 {base}・腕 {arm}")
    print("[A] 発見の行の開き（開いた種の数／種の数・最初の国と年＝最も早い種）")
    for lab, raw in sides:
        d = disc(raw, seeds)
        for row in ROWS:
            v = d[row]
            e = min(v, key=lambda t: t[1]) if v else None
            nat = sorted({t[2] for t in v if t[1] == e[1]}) if e else []
            print(f"  {lab} {row}: {len(v)}/{n}" + (f"・最初 {e[1]} 年 {'・'.join(nat)}（種 {e[0]}）・中央の年 {sorted(t[1] for t in v)[len(v)//2]}" if e else ""))
    print("[B] 電力：世界の産出の和（種の平均）・値の中央（産出が正の国×年）")
    ng = {lab: nationgood(raw, seeds, "電力") for lab, raw in sides}
    for y in YEARS:
        print(f"  {y}: " + "  ".join(f"{lab} 産出 {ng[lab][0].get(y, 0):.4g} 値 {ng[lab][2].get(y, float('nan')):.4g}" for lab, _ in sides))
    print("[C] ガス：世界の需要の和（種の平均）・腕÷基準")
    gs = {lab: nationgood(raw, seeds, "ガス") for lab, raw in sides}
    for y in YEARS:
        b = gs["基準"][1].get(y, 0.0)
        line = f"  {y}: 基準 需要 {b:.4g} 産出 {gs['基準'][0].get(y, 0):.4g}"
        if arm != "-":
            a = gs["腕"][1].get(y, 0.0)
            line += f"  腕 需要 {a:.4g}・比 {a / b if b > 0 else float('nan'):.3f}"
        print(line)
    print("[D] 作り方の産出（世界の和・種の平均）と 1913・1930 の上位 3 国（種の和）")
    ro = {lab: recipeout(raw, seeds) for lab, raw in sides}
    for k in RECIPES:
        print(f"  {k[0]}/{k[1]}: " + "  ".join(f"{lab} " + " ".join(f"{y}={ro[lab][0].get((k, y), 0):.3g}" for y in (1850, 1880, 1913, 1930)) for lab, _ in sides))
        for lab, _ in sides:
            for y in (1913, 1930):
                top = sorted(ro[lab][1].get((k, y), {}).items(), key=lambda t: -t[1])[:3]
                if top and top[0][1] > 0:
                    print(f"    {lab} {y} 上位: " + "・".join(f"{a} {b:.3g}" for a, b in top))
    print("[E] 電化インフラの充足の上界（基準・ガス灯の産出÷国の買いの望み・世界の和）")
    ei = nationgood(base, seeds, "電化インフラ")
    for y in YEARS:
        g = ro["基準"][0].get((("電化インフラ", "ガス灯"), y), 0.0); d = ei[1].get(y, 0.0)
        print(f"  {y}: ガス灯の産出 {g:.4g}・望み {d:.4g}・上界 {g / d if d > 0 else float('nan'):.3f}（衛生の下がりの上界＝0.2×これ）")
    print("[F] 国の支払い率（payRateMeanShare の国の平均）")
    pr = {lab: payrate(raw, seeds) for lab, raw in sides}
    for y in YEARS:
        print(f"  {y}: " + "  ".join(f"{lab} {pr[lab].get(y, float('nan')):.4f}" for lab, _ in sides))
    if places:
        world = os.path.join(os.path.dirname(places), "world.json")
        hb = hydro_by_nation(places, world)
        print("[G] 紙の η（国の粒度・基準の産出で）：H＝MW÷0.75・D_w＝水車÷70・E＝水力発電÷0.25÷70（産出は年の終わりの月の流れ・種の平均）")
        for y in (1850, 1913, 1930):
            ww = ro["基準"][1].get((("労働力", "水車"), y), {}); hh = ro["基準"][1].get((("電力", "水力発電"), y), {})
            rows = []
            for nat, mw in hb.items():
                H = mw / 0.75
                dw = ww.get(nat, 0.0) / n / 70.0; e = hh.get(nat, 0.0) / n / 0.25 / 70.0
                eta = H / (H + e + dw) if H > 0 else 0.0
                rows.append((eta, nat, H, dw))
            rows.sort()
            low = [r for r in rows if r[3] > 0][:5]
            print(f"  {y}: 水車のある国の η の低い 5 国: " + "・".join(f"{r[1]} η={r[0]:.3f}(H={r[2]:.3g} D_w={r[3]:.3g})" for r in low))


if __name__ == "__main__":
    main()
