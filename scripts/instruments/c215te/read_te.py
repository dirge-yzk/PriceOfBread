# (1725) c215te 紙の台本＝合流の読み手の末の行：開幕の海運の容量を助走の終わりで解き、船の財の市場の在庫を解いた容量の保ちの買いで解く（旗 OpeningTransportAtWarmupEnd）の記録。
# 使い方: python -X utf8 -I read_te.py <基準の生 ins> <腕の生 ins> <種の起点> [種の数=10]
# c212ts/read_ts.py を直して作った。出す物は全て記録（採否に使わない＝門は単体の機構の試験 OpeningTransportTests と作者の止める線）:
#  [0][1] 助走の終わりの解き（osolve_s の te 列）：旗・解いた値 0 以下・投資家の居る州 0・解いた後÷計器の不動点（旗 1 で 1）・解く前÷計器の不動点・
#         投資家の居る州の船の財の在庫÷(覆う月数×計器の保ちの買い)（旗 1 で 1）・解く前の在庫と需要の同じ比。列の無い木は〈読めない〉。
#  [1b] 1784 の容量÷解いた値（te の列があれば te の解いた値・無ければ osolve_s の q0 の解いた値＝どちらを読んだかを出す）・
#       1784 の容量÷今の目標の不動点（trnation_s shipFillShare÷0.898）の 0.9 未満の割合と分布。
#  [2] 予言の記録（同じ数え方で基準と腕の 2 本）：船÷目標 1784・1785・1793・貿易÷GDP q39・律速 q39・英の港湾の 1 年目の建て・
#      帆船の値段と在庫と需要（nationgood_s 1790）・侵略の門の理由 r_ok と r_ship（warentry_s の和）・戦争の行（wars_s）。
#  [3] 記録の先頭に書く数（直さない・解く時点を移しても動かないと予言）：
#      開幕 2 年の跳ねの倍率（国ごと・q0→q8 か 1783→1785）＝値段の水準（nation_s priceLevel）・市場の在庫の値（stock_s goodsStockValueStock）・
#      銀行の貸し（mintcap_s loans の通しの四半期 0→8）・海運の容量（trnation_s shipCapacityEnd 1784→1786＝表の最初の行が 1784）・国庫（stock_s treasuryStock）。
#      需要 0 で在庫 0 に解けた市場の割合（osolve_s zeroTargetMarketsCount÷marketsCount）・解いた貸し÷GDP が 1 を超える国の数（osolve_s loansAfterStock÷nominalGdpPerYear）。
#      テストプレイ〈10 回目〉の開幕の品不足＝q0 の国×財で〈需要＞産出かつ在庫 0〉の割合（pxgoods_s・需要 >0 の国×財が分母）・
#      銀行の貸しの 1783→1795 の比（mintcap_s の通しの四半期 0→48）・国庫の 1783Q1→1784Q2 の比（stock_s q0→q5）。
import sys, os, statistics as st

BASE, ARM, SB = sys.argv[1], sys.argv[2], int(sys.argv[3])
N = int(sys.argv[4]) if len(sys.argv) > 4 else 10
SEEDS = range(SB, SB + N)
NAT = ["イギリス", "フランス", "清", "日本", "ロシア", "オーストリア", "プロイセン"]
R_FILL = 0.15 / (1.0 - (1.0 - 0.15) * (1.0 - 0.02))   # 計器の側で書く不動点の比（建てる速さ 0.15・減耗 0.02）＝0.898
BUF = 1.0   # 覆う月数（TargetStockBuffer の既定）＝計器の側で書く


def rows(d, t, s, first=None, col=0):
    p = os.path.join(d, f"{t}{s}.tsv")
    if not os.path.exists(p):
        return None
    with open(p, "rb") as f:
        lines = f.read().decode("utf-8").replace("\r", "").split("\n")
    h = lines[0].split("\t")
    out = []
    for l in lines[1:]:
        if not l:
            continue
        c = l.split("\t")
        if first is not None and c[col] not in first:
            continue
        out.append(dict(zip(h, c)))
    return out


def fnum(x):
    try:
        return float(x)
    except (TypeError, ValueError):
        return float("nan")


def med(v):
    v = [x for x in v if x == x]
    return st.median(v) if v else float("nan")


def g(v):
    return "nan" if v != v else f"{v:.3g}"


def dist(v):
    v = sorted(x for x in v if x == x)
    if not v:
        return "読めない"
    q = lambda p: v[min(len(v) - 1, int(p * len(v)))]
    return f"件 {len(v)}・最小 {g(v[0])}・q25 {g(q(0.25))}・中央 {g(q(0.5))}・q75 {g(q(0.75))}・最大 {g(v[-1])}"


print(f"args base={BASE} arm={ARM} seeds={SB}..{SB+N-1}")

# [0][1] te 列
for tag, d in (("基準", BASE), ("腕", ARM)):
    have = [r for r in (rows(d, "osolve_s", s) for s in SEEDS) if r is not None]
    if not have or "teCapacityPredStock" not in have[0][0]:
        print(f"[0][1] {tag}: osolve_s の te 列が無い＝助走の終わりの解きの記録は読めない（列の無い基線）")
        continue
    xs = [x for r in have for x in r]
    flags = sorted({x["teSolvedFlag"] for x in xs})
    z_pred = sum(1 for x in xs if not fnum(x["teCapacityPredStock"]) > 0)
    z_inv = sum(1 for x in xs if x["teInvestorRegionsCount"] == "0")
    print(f"[0] {tag}: 種 {len(have)}/{N}・旗 {flags}・国×種 {len(xs)}・解いた値 0 以下 {z_pred}・投資家の居る州 0 {z_inv}")
    ap = [fnum(x["teCapacityAfterStock"]) / fnum(x["teCapacityPredStock"]) for x in xs if fnum(x["teCapacityPredStock"]) > 0]
    bp = [fnum(x["teCapacityBeforeStock"]) / fnum(x["teCapacityPredStock"]) for x in xs if fnum(x["teCapacityPredStock"]) > 0]
    sa = [fnum(x["teShipStockInvAfterQty"]) / (BUF * fnum(x["teKeepWantPredQty"])) for x in xs if fnum(x["teKeepWantPredQty"]) > 0]
    sb = [fnum(x["teShipStockInvBeforeQty"]) / (BUF * fnum(x["teKeepWantPredQty"])) for x in xs if fnum(x["teKeepWantPredQty"]) > 0]
    db = [fnum(x["teShipDemandBeforeQty"]) / fnum(x["teKeepWantPredQty"]) for x in xs if fnum(x["teKeepWantPredQty"]) > 0]
    print(f"[1] {tag}: 解いた後÷計器の不動点 {dist(ap)}（旗 1 で 1）")
    print(f"    {tag}: 解く前÷計器の不動点 {dist(bp)}")
    print(f"    {tag}: 投資家の居る州の船の財の在庫 解いた後÷(覆う月数×保ちの買い) {dist(sa)}（旗 1 で 1・汽船の在庫が残る州は 1 を超える）")
    print(f"    {tag}: 同じ 解く前 {dist(sb)}・船の財の需要（解く前）÷保ちの買い {dist(db)}")
    for n in NAT:
        v = [x for x in xs if x["nation"] == n]
        if v:
            print(f"    {n}: 不動点 {g(med([fnum(x['teCapacityPredStock']) for x in v]))}・前 {g(med([fnum(x['teCapacityBeforeStock']) for x in v]))}→後 {g(med([fnum(x['teCapacityAfterStock']) for x in v]))}"
                  f"・在庫 前 {g(med([fnum(x['teShipStockInvBeforeQty']) for x in v]))}→後 {g(med([fnum(x['teShipStockInvAfterQty']) for x in v]))}・保ちの買い {g(med([fnum(x['teKeepWantPredQty']) for x in v]))}")

# [1b] 1784 の容量÷解いた値
for tag, d in (("基準", BASE), ("腕", ARM)):
    solved, src = {}, set()
    for s in SEEDS:
        for x in rows(d, "osolve_s", s) or []:
            if "teCapacityAfterStock" in x and x.get("teSolvedFlag") == "1":
                solved[(s, x["nation"])] = fnum(x["teCapacityAfterStock"]); src.add("te（助走の終わり）")
            elif "shipCapacityAfterStock" in x and x.get("shipSolvedFlag") == "1":
                solved[(s, x["nation"])] = fnum(x["shipCapacityAfterStock"]); src.add("ts（助走の最初の四半期の後）")
    fills, capr = [], {}
    for s in SEEDS:
        for x in rows(d, "trnation_s", s, {"1784"}) or []:
            if "shipFillShare" not in x:
                continue
            fills.append(fnum(x["shipFillShare"]) / R_FILL)
            sv = solved.get((s, x["nation"]), float("nan"))
            if sv > 0:
                capr.setdefault(x["nation"], []).append(fnum(x["shipCapacityEnd"]) / sv)
    fv = [v for v in fills if v == v]
    short = sum(1 for v in fv if v < 0.9)
    print(f"[1b] {tag}: 1784 の容量÷今の目標の不動点 {dist(fv)}・0.9 未満 {short}/{len(fv)}（{g(short / len(fv)) if fv else 'nan'}）")
    cv = [v for vs in capr.values() for v in vs]
    print(f"     {tag}: 1784 の容量÷解いた値（読んだ解き {'・'.join(sorted(src)) or '無し'}）{dist(cv)}"
          + "".join(f"・{n} {g(med(capr.get(n, [])))}" for n in NAT))


# [2] 予言の記録
def series(d):
    out = {}
    for s in SEEDS:
        for x in rows(d, "trnation_s", s, {"1784", "1785", "1793"}) or []:
            if "shipFillShare" in x:
                for k in (x["nation"], "61国"):
                    out.setdefault((k, "船÷目標_" + x["year"]), []).append(fnum(x["shipFillShare"]))
        for x in rows(d, "nation_s", s, {"39"}) or []:
            gd = fnum(x["nominalGdpPerYear"])
            if gd > 0:
                v = (fnum(x["exportsPerClearing"]) + fnum(x["importsPerClearing"])) / gd
                for k in (x["nation"], "61国"):
                    out.setdefault((k, "貿易÷GDP_q39"), []).append(v)
        acc = {}
        for x in rows(d, "region_s", s, {"39"}) or []:
            acc.setdefault(x["nation"], []).append(fnum(x["tradeThrottleEnd"]))
        for n, v in acc.items():
            m = [y for y in v if y == y]
            if m:
                for k in (n, "61国"):
                    out.setdefault((k, "律速_q39"), []).append(sum(m) / len(m))
        pt = rows(d, "port_s", s, {"0", "1", "2", "3"})
        if pt:
            out.setdefault(("イギリス", "港湾の1年目の建て"), []).append(sum(fnum(x["builtCapacity"]) for x in pt if x["nation"] == "イギリス" and fnum(x["builtCapacity"]) == fnum(x["builtCapacity"])))
        for x in rows(d, "nationgood_s", s, {"1790"}) or []:
            if x["good"] == "帆船":
                for k2, col in (("帆船の値段_1790", "priceMeanGold"), ("帆船の在庫_1790", "stockQty"), ("帆船の需要_1790", "demandQty")):
                    for k in (x["nation"], "61国"):
                        out.setdefault((k, k2), []).append(fnum(x[col]))
        we = rows(d, "warentry_s", s)
        if we is not None:
            out.setdefault(("世界", "r_ok"), []).append(sum(fnum(x["r_ok"]) for x in we))
            out.setdefault(("世界", "r_ship"), []).append(sum(fnum(x["r_ship"]) for x in we))
        wr = rows(d, "wars_s", s)
        if wr is not None:
            out.setdefault(("世界", "戦争の行"), []).append(len(wr))
    return out


b, a = series(BASE), series(ARM)
print("[2] 予言の記録（種の中央・基準 → 腕・腕÷基準）")
keys = ["船÷目標_1784", "船÷目標_1785", "船÷目標_1793", "貿易÷GDP_q39", "律速_q39", "帆船の値段_1790", "帆船の在庫_1790", "帆船の需要_1790"]
for n in NAT + ["61国"]:
    parts = []
    for k in keys:
        vb, va = med(b.get((n, k), [])), med(a.get((n, k), []))
        if vb != vb and va != va:
            continue
        parts.append(f"{k} {g(vb)}→{g(va)}({g(va / vb) if vb == vb and vb != 0 else 'nan'})")
    print(f"  {n}: " + "・".join(parts))
pb, pa = b.get(("イギリス", "港湾の1年目の建て"), []), a.get(("イギリス", "港湾の1年目の建て"), [])
print(f"  英の港湾の 1 年目の建て（port_s q0〜q3・種の中央）: 基準 {g(med(pb))} → 腕 {g(med(pa))}")
for k in ("r_ok", "r_ship", "戦争の行"):
    vb, va = b.get(("世界", k), []), a.get(("世界", k), [])
    print(f"  {k}（{N} 種の和）: 基準 {g(sum(vb))}（{len(vb)} 種）→ 腕 {g(sum(va))}（{len(va)} 種）")


# [3] 記録の先頭に書く数
def opening(d):
    out = {}
    def put(n, k, v):
        if v == v:
            for kk in (n, "61国"):
                out.setdefault((kk, k), []).append(v)
    for s in SEEDS:
        pl = {}
        for x in rows(d, "nation_s", s, {"0", "8"}) or []:
            pl[(x["nation"], x["quarter"])] = fnum(x.get("priceLevel"))
        for (n, q), v in pl.items():
            if q == "0" and (n, "8") in pl and v > 0:
                put(n, "値段の水準_q0→q8", pl[(n, "8")] / v)
        sk = {}
        for x in rows(d, "stock_s", s, {"q0", "q5", "q8"}) or []:
            sk[(x["nation"], x["time"])] = (fnum(x["goodsStockValueStock"]), fnum(x["treasuryStock"]))
        for (n, t), (gv, tr) in sk.items():
            if t != "q0":
                continue
            if (n, "q8") in sk and gv > 0:
                put(n, "在庫の値_q0→q8", sk[(n, "q8")][0] / gv)
            if (n, "q8") in sk and tr > 0:
                put(n, "国庫_q0→q8", sk[(n, "q8")][1] / tr)
            if (n, "q5") in sk and tr > 0:
                put(n, "国庫_1783Q1→1784Q2", sk[(n, "q5")][1] / tr)
        ln = {}
        for x in rows(d, "mintcap_s", s, {"0", "8", "48"}, col=1) or []:   # q は通しの四半期（0＝1783 の最初・8＝1785・48＝1795）
            ln[(x["nation"], x["q"])] = fnum(x["loans"])
        for (n, q), v in ln.items():
            if q == "0" and v > 0:
                if (n, "8") in ln:
                    put(n, "貸し_1783→1785", ln[(n, "8")] / v)
                if (n, "48") in ln:
                    put(n, "貸し_1783→1795", ln[(n, "48")] / v)
        cp = {}
        for x in rows(d, "trnation_s", s, {"1784", "1786"}) or []:   # trnation_s の最初の行は 1784（開幕 1 年目の終わり）＝1784→1786 の 2 年で読む
            if "shipCapacityEnd" in x:
                cp[(x["nation"], x["year"])] = fnum(x["shipCapacityEnd"])
        for (n, y), v in cp.items():
            if y == "1784" and v > 0 and (n, "1786") in cp:
                put(n, "海運の容量_1784→1786", cp[(n, "1786")] / v)
        os_ = rows(d, "osolve_s", s)
        if os_:
            z = [fnum(x["zeroTargetMarketsCount"]) / fnum(x["marketsCount"]) for x in os_ if fnum(x["marketsCount"]) > 0]
            out.setdefault(("世界", "需要0で在庫0の市場の割合"), []).append(sum(fnum(x["zeroTargetMarketsCount"]) for x in os_) / max(1.0, sum(fnum(x["marketsCount"]) for x in os_)))
            out.setdefault(("世界", "貸し÷GDP>1の国の数"), []).append(sum(1 for x in os_ if fnum(x["nominalGdpPerYear"]) > 0 and fnum(x["loansAfterStock"]) / fnum(x["nominalGdpPerYear"]) > 1))
        pg = rows(d, "pxgoods_s", s, {"q0"})
        if pg:
            den = [x for x in pg if fnum(x["lastDemandQty"]) > 0]
            sh = sum(1 for x in den if fnum(x["lastDemandQty"]) > fnum(x["lastProducedQty"]) and not fnum(x["stockQty"]) > 1e-9)
            if den:
                out.setdefault(("世界", "開幕の品不足の国×財の割合_q0"), []).append(sh / len(den))
    return out


ob, oa = opening(BASE), opening(ARM)
print("[3] 記録の先頭に書く数（種の中央・基準 → 腕・腕÷基準・直さない・解く時点を移しても動かないと予言）")
okeys = ["値段の水準_q0→q8", "在庫の値_q0→q8", "貸し_1783→1785", "海運の容量_1784→1786", "国庫_q0→q8", "貸し_1783→1795", "国庫_1783Q1→1784Q2"]
for n in NAT + ["61国"]:
    parts = []
    for k in okeys:
        vb, va = med(ob.get((n, k), [])), med(oa.get((n, k), []))
        if vb != vb and va != va:
            continue
        parts.append(f"{k} {g(vb)}→{g(va)}({g(va / vb) if vb == vb and vb != 0 else 'nan'})")
    print(f"  {n}: " + "・".join(parts))
for k in ("需要0で在庫0の市場の割合", "貸し÷GDP>1の国の数", "開幕の品不足の国×財の割合_q0"):
    vb, va = ob.get(("世界", k), []), oa.get(("世界", k), [])
    print(f"  {k}（種の中央）: 基準 {g(med(vb))}（{len(vb)} 種）→ 腕 {g(med(va))}（{len(va)} 種）")

print("READ_TE_DONE")
