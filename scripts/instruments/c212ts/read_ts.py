# (1716) c212ts 紙の台本＝合流の読み手の末の行：開幕の海運の容量の解き（旗 OpeningTransportSolved）の記録。
# 使い方: python -X utf8 -I read_ts.py <基準の生 ins> <腕の生 ins> <種の起点> [種の数=10]
# 出す物（全て記録・採否に使わない＝門は単体の機構の試験 OpeningTransportTests と作者の止める線）:
#  [0] 解いた値が 0 や負の所（osolve_s の ship 列：解いた値 0 以下・目標 0 以下・投資家の居る州 0・鉄道の買いの門の開いた国・汽船の割合 >0）
#  [1] 解きの働き（osolve_s：解いた後÷計器の予言＝1・解いた後÷計器の目標＝0.898・解く前÷計器の目標）。基準（列の無い木）は〈読めない〉
#  [1b] 追記 2（反証役の中 2〜4）：買い切れる時の釣り合いから外れた国（trnation_s 1784 の shipFillShare÷0.898 が 0.9 未満）の数と分布・
#      開幕 1 年目の容量÷解いた値・船の財の在庫÷解いた容量の保ちの買い（月の数）・容量の国の割合と英÷露・英÷仏（史実の比は事前登録の追記 2 に並べる）
#  [2] 予言の記録（同じ数え方で基準と腕の 2 本・基準に列が無い量は〈読めない〉・貿易÷GDP と帆船は 7 国それぞれと 61 国×種の中央）：
#      船の容量÷目標（trnation_s shipFillShare の 1784・1785・1793 年＝開幕 1・3・11 年目の終わり）・
#      貿易÷GDP（nation_s (exportsPerClearing＋importsPerClearing)÷nominalGdpPerYear の q39）・州の律速の平均（region_s tradeThrottleEnd の q39）・
#      英の港湾の 1 年目の建て（port_s builtCapacity の q0〜q3 の和）・帆船の値段と在庫と需要（nationgood_s の 1790 年）・
#      侵略の門の理由（warentry_s の r_ok と r_ship の和）・戦争の行（wars_s の行の数）
import sys, os, statistics as st

BASE, ARM, SB = sys.argv[1], sys.argv[2], int(sys.argv[3])
N = int(sys.argv[4]) if len(sys.argv) > 4 else 10
SEEDS = range(SB, SB + N)
NAT = ["イギリス", "フランス", "清", "日本", "ロシア", "オーストリア", "プロイセン"]
R_FILL = 0.15 / (1.0 - (1.0 - 0.15) * (1.0 - 0.02))   # 計器の側で書く不動点の比（建てる速さ 0.15・減耗 0.02）＝0.898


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


print(f"args base={BASE} arm={ARM} seeds={SB}..{SB+N-1}")

# [0][1] osolve_s の ship 列
for tag, d in (("基準", BASE), ("腕", ARM)):
    have = [r for r in (rows(d, "osolve_s", s) for s in SEEDS) if r is not None]
    if not have or "shipCapacityPredStock" not in have[0][0]:
        print(f"[0][1] {tag}: osolve_s の ship 列が無い＝海運の解きの記録は読めない（列の無い基線）")
        continue
    xs = [x for r in have for x in r]
    flags = sorted({x["shipSolvedFlag"] for x in xs})
    z_pred = sum(1 for x in xs if not fnum(x["shipCapacityPredStock"]) > 0)
    z_tgt = sum(1 for x in xs if not fnum(x["shipTargetPredStock"]) > 0)
    z_inv = sum(1 for x in xs if x["shipInvestorRegionsCount"] == "0")
    rail = sum(1 for x in xs if x["railBuyGateFlag"] == "1")
    track = sum(1 for x in xs if fnum(x["railTrackBeforeStock"]) > 0)
    steam = sum(1 for x in xs if fnum(x["shipSteamBeforeShare"]) > 0)
    print(f"[0] {tag}: 種 {len(have)}/{N}・旗 {flags}・国×種 {len(xs)}・解いた値 0 以下 {z_pred}・目標 0 以下 {z_tgt}・投資家の居る州 0 {z_inv}・鉄道の買いの門が開いた {rail}・線路 >0 {track}・汽船の割合 >0 {steam}")
    ap = [fnum(x["shipCapacityAfterStock"]) / fnum(x["shipCapacityPredStock"]) for x in xs if fnum(x["shipCapacityPredStock"]) > 0]
    at = [fnum(x["shipCapacityAfterStock"]) / fnum(x["shipTargetPredStock"]) for x in xs if fnum(x["shipTargetPredStock"]) > 0]
    bt = [fnum(x["shipCapacityBeforeStock"]) / fnum(x["shipTargetPredStock"]) for x in xs if fnum(x["shipTargetPredStock"]) > 0]
    print(f"[1] {tag}: 解いた後÷計器の予言 中央 {g(med(ap))}・最小 {g(min(ap) if ap else float('nan'))}・最大 {g(max(ap) if ap else float('nan'))}（旗 1 で 1）"
          f"・解いた後÷計器の目標 中央 {g(med(at))}（旗 1 で {R_FILL:.4f}）・解く前÷計器の目標 中央 {g(med(bt))}")
    for n in NAT:
        v = [x for x in xs if x["nation"] == n]
        if v:
            print(f"    {n}: 目標 {g(med([fnum(x['shipTargetPredStock']) for x in v]))}・前 {g(med([fnum(x['shipCapacityBeforeStock']) for x in v]))}→後 {g(med([fnum(x['shipCapacityAfterStock']) for x in v]))}")
    # [1b] 追記 2：買い切れる時の釣り合いから外れた国・開幕 1 年目の容量÷解いた値・船の財の在庫の覆う月数・容量の国の割合
    solved = {(s, x["nation"]): fnum(x["shipCapacityAfterStock"]) for s, r in zip(SEEDS, (rows(d, "osolve_s", s) for s in SEEDS)) if r for x in r}
    fills, capr = {}, {}
    for s in SEEDS:
        for x in rows(d, "trnation_s", s, {"1784"}) or []:
            if "shipFillShare" not in x:
                continue
            fills.setdefault(x["nation"], []).append(fnum(x["shipFillShare"]) / R_FILL)
            sv = solved.get((s, x["nation"]), float("nan"))
            if sv > 0:
                capr.setdefault(x["nation"], []).append(fnum(x["shipCapacityEnd"]) / sv)
    fv = sorted(v for vs in fills.values() for v in vs if v == v)
    if fv:
        q = lambda p: fv[min(len(fv) - 1, int(p * len(fv)))]
        short = sum(1 for v in fv if v < 0.9)
        print(f"[1b] {tag}: 1784 の容量÷今の目標の不動点（shipFillShare÷{R_FILL:.3f}）国×種 {len(fv)}・0.9 未満（買い切れる時の釣り合いから外れた）{short}"
              f"・分布 最小 {g(fv[0])}・q25 {g(q(0.25))}・中央 {g(q(0.5))}・q75 {g(q(0.75))}・最大 {g(fv[-1])}")
        cv = [v for vs in capr.values() for v in vs if v == v]
        print(f"     {tag}: 1784 の容量÷解いた値（osolve_s の後）中央 {g(med(cv))}・最小 {g(min(cv) if cv else float('nan'))}・最大 {g(max(cv) if cv else float('nan'))}")
        for n in NAT:
            print(f"     {n}: 容量÷不動点 {g(med(fills.get(n, [])))}・容量÷解いた値 {g(med(capr.get(n, [])))}")
    else:
        print(f"[1b] {tag}: trnation_s の shipFillShare が無い＝読めない")
    if "shipKeepDemandPredQty" in xs[0]:
        cover, dem = {}, {}
        for x in xs:
            k = fnum(x["shipKeepDemandPredQty"])
            if k > 0:
                cover.setdefault(x["nation"], []).append(fnum(x["shipGoodsStockAfterQty"]) / k)
                dem.setdefault(x["nation"], []).append(fnum(x["shipGoodsLastDemandQty"]) / k)
        allc = [v for vs in cover.values() for v in vs]
        alld = [v for vs in dem.values() for v in vs]
        print(f"     {tag}: 船の財の在庫÷保ちの買い（月の数）中央 {g(med(allc))}・最大 {g(max(allc) if allc else float('nan'))}・在庫の解きが読んだ需要÷保ちの買い 中央 {g(med(alld))}"
              + "".join(f"・{n} {g(med(cover.get(n, [])))}月" for n in NAT))
    else:
        print(f"     {tag}: osolve_s の船の財の在庫の列が無い＝読めない")
    tot = {}
    for (s, n), v in solved.items():
        if v == v:
            tot[s] = tot.get(s, 0.0) + v
    shr = lambda n: med([solved[(s, n)] / tot[s] for s in SEEDS if (s, n) in solved and tot.get(s, 0) > 0])
    rat = lambda a, b: med([solved[(s, a)] / solved[(s, b)] for s in SEEDS if (s, a) in solved and (s, b) in solved and solved[(s, b)] > 0])
    print(f"     {tag}: 解いた容量の世界の割合 " + "・".join(f"{n} {g(shr(n))}" for n in NAT)
          + f"・英÷露 {g(rat('イギリス', 'ロシア'))}・英÷仏 {g(rat('イギリス', 'フランス'))}")


# [2] 予言の記録
def series(d):
    out = {}
    have_fill = False
    for s in SEEDS:
        tn = rows(d, "trnation_s", s, {"1784", "1785", "1793"}) or []
        for x in tn:
            if "shipFillShare" in x:
                have_fill = True
                out.setdefault((x["nation"], "船÷目標_" + x["year"]), []).append(fnum(x["shipFillShare"]))
                out.setdefault(("61国", "船÷目標_" + x["year"]), []).append(fnum(x["shipFillShare"]))
        na = rows(d, "nation_s", s, {"39"}) or []
        for x in na:
            gd = fnum(x["nominalGdpPerYear"])
            if gd > 0:
                out.setdefault((x["nation"], "貿易÷GDP_q39"), []).append((fnum(x["exportsPerClearing"]) + fnum(x["importsPerClearing"])) / gd)
                out.setdefault(("61国", "貿易÷GDP_q39"), []).append((fnum(x["exportsPerClearing"]) + fnum(x["importsPerClearing"])) / gd)
        rg = rows(d, "region_s", s, {"39"}) or []
        acc = {}
        for x in rg:
            acc.setdefault(x["nation"], []).append(fnum(x["tradeThrottleEnd"]))
        for n, v in acc.items():
            m = [y for y in v if y == y]
            if m:
                out.setdefault((n, "律速_q39"), []).append(sum(m) / len(m))
                out.setdefault(("61国", "律速_q39"), []).append(sum(m) / len(m))
        pt = rows(d, "port_s", s, {"0", "1", "2", "3"}) or []
        uk = sum(fnum(x["builtCapacity"]) for x in pt if x["nation"] == "イギリス" and fnum(x["builtCapacity"]) == fnum(x["builtCapacity"]))
        if pt:
            out.setdefault(("イギリス", "港湾の1年目の建て"), []).append(uk)
        ng = rows(d, "nationgood_s", s, {"1790"}) or []
        for x in ng:
            if x["good"] == "帆船":
                out.setdefault((x["nation"], "帆船の値段_1790"), []).append(fnum(x["priceMeanGold"]))
                out.setdefault((x["nation"], "帆船の在庫_1790"), []).append(fnum(x["stockQty"]))
                out.setdefault((x["nation"], "帆船の需要_1790"), []).append(fnum(x["demandQty"]))
                for k, col in (("帆船の値段_1790", "priceMeanGold"), ("帆船の在庫_1790", "stockQty"), ("帆船の需要_1790", "demandQty")):
                    out.setdefault(("61国", k), []).append(fnum(x[col]))
        we = rows(d, "warentry_s", s)
        if we is not None:
            out.setdefault(("世界", "r_ok"), []).append(sum(fnum(x["r_ok"]) for x in we))
            out.setdefault(("世界", "r_ship"), []).append(sum(fnum(x["r_ship"]) for x in we))
        wr = rows(d, "wars_s", s)
        if wr is not None:
            out.setdefault(("世界", "戦争の行"), []).append(len(wr))
    return out, have_fill


(b, bf), (a, af) = series(BASE), series(ARM)
print(f"[2] 予言の記録（種の中央・基準 → 腕・腕÷基準）。船÷目標の列：基準 {'あり' if bf else '無し＝読めない'}・腕 {'あり' if af else '無し＝読めない'}")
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
print("READ_TS_DONE")
