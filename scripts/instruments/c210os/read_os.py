# (1712) c210os 紙の台本＝合流の読み手の末の行：開幕の在庫と銀行の貸しの解き（旗 OpeningStockCreditSolved）の記録。
# 使い方: python -X utf8 -I read_os.py <基準の生 ins> <腕の生 ins> <種の起点> [種の数=10]
# 出す物（全て記録・採否に使わない＝門は単体の機構の試験 OpeningSolveTests と作者の止める線）:
#  [0] 解いた値が 0 や負になった所（osolve_s：需要 0 で在庫 0 の市場の数・投資家の所得 0・準備 0 以下）＝段 ③ の材料
#  [1] 解きの働き（osolve_s：旗 1 の在庫の残差の最大・貸しの後÷計器の予言）。基準（旗 0）は osolve_s が無い＝「読めない」と出す
#  [2] 予言の記録（同じ数え方で基準と腕の 2 本）：開幕 10 年の物価（nation_s priceLevel の q0・q19・q39）・工業化度（score_s meanIndustrialization の q39）・
#      銀行の貸し÷GDP（pxmonth_s outstandingLoansStock の qm23 ÷ nation_s nominalGdpPerYear の q7＝2 年目・pxmonth_s は開幕の 24 か月まで・家計の貸しを含む）・在庫の値段×量÷GDP（stock_s goodsStockToGdpYear の warm と q39）・
#      軍需の満ち（stock_s capitalEquipFillShare の warm と q39）・戦争の数（wars_s の行の数・内戦を含む）
import sys, os, statistics as st

BASE, ARM, SB = sys.argv[1], sys.argv[2], int(sys.argv[3])
N = int(sys.argv[4]) if len(sys.argv) > 4 else 10
SEEDS = range(SB, SB + N)
NAT = ["イギリス", "フランス", "清", "日本", "ロシア", "オスマン", "プロイセン", "オーストリア", "アメリカ"]


def rows(d, t, s, first=None):
    """first＝最初の列の値の集合（与えたらその行だけを dict にする＝大きい表を速く読む）。"""
    p = os.path.join(d, f"{t}{s}.tsv")
    if not os.path.exists(p):
        return None
    with open(p, "rb") as f:
        lines = f.read().decode("utf-8").replace("\r", "").split("\n")
    h = lines[0].split("\t")
    return [dict(zip(h, l.split("\t"))) for l in lines[1:] if l and (first is None or l.split("\t", 1)[0] in first)]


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

# [0][1] osolve_s
for tag, d in (("基準", BASE), ("腕", ARM)):
    got = [rows(d, "osolve_s", s) for s in SEEDS]
    have = [r for r in got if r is not None]
    if not have:
        print(f"[0][1] {tag}: osolve_s 無し＝解きの記録は読めない（旗 0 の基線か計器の無い木）")
        continue
    zero_by = {}
    inc0 = gold0 = 0
    resid = 0.0
    lr = []
    flags = set()
    for r in have:
        for x in r:
            zero_by.setdefault(x["nation"], []).append(int(x["zeroTargetMarketsCount"]) / max(1, int(x["marketsCount"])))
            inc0 += int(x["investorIncomeZeroFlag"]); gold0 += int(x["goldNonPositiveFlag"])
            flags.add(x["solvedFlag"])
            resid = max(resid, fnum(x["stockResidualMaxQty"]))
            if x.get("goldCoverActiveFlag", "0") == "0" and x.get("crisisFlag", "0") == "0" and fnum(x["loansPredStock"]) > 0:
                lr.append(fnum(x["loansAfterStock"]) / fnum(x["loansPredStock"]))
    allz = [z for v in zero_by.values() for z in v]
    print(f"[0] {tag}: 種 {len(have)}/{N}・旗 {sorted(flags)}・需要 0 で在庫が 0 に解ける市場の割合 中央 {g(med(allz))}・最大 {g(max(allz))}・投資家の所得 0 の国×種 {inc0}・準備 0 以下 {gold0}")
    top = sorted(zero_by.items(), key=lambda kv: -med(kv[1]))[:5]
    print(f"    0 の割合の上位 5 国: " + "・".join(f"{k} {g(med(v))}" for k, v in top))
    print(f"[1] {tag}: 在庫の残差の最大 {g(resid)}（旗 1 で 0 が狙い）・貸しの後÷計器の予言 中央 {g(med(lr))}・最小 {g(min(lr) if lr else float('nan'))}・最大 {g(max(lr) if lr else float('nan'))}（旗 1 で 1・旗 0 で開幕の手の値のまま）")
    for n in NAT[:7]:
        xs = [x for r in have for x in r if x["nation"] == n]
        if not xs:
            continue
        gd = [fnum(x["nominalGdpPerYear"]) for x in xs]
        def rat(k):
            return med([fnum(x[k]) / gg for x, gg in zip(xs, gd) if gg > 0])
        print(f"    {n}: 在庫÷GDP 前 {g(rat('goodsStockValueBeforeStock'))}→後 {g(rat('goodsStockValueAfterStock'))}・軍需 前 {g(rat('militaryStockValueBeforeStock'))}→後 {g(rat('militaryStockValueAfterStock'))}・貸し÷GDP 前 {g(rat('loansBeforeStock'))}→後 {g(rat('loansAfterStock'))}")

# [2] 予言の記録（基準と腕を同じ数え方で）
def series(d):
    out = {}
    for s in SEEDS:
        px = rows(d, "pxmonth_s", s, {"qm23"}) or []   # pxmonth_s は助走の 60 か月と開幕の 24 か月だけ
        na = rows(d, "nation_s", s, {"0", "7", "19", "39"}) or []
        sk = rows(d, "stock_s", s, {"warm", "q39"}) or []
        sc = rows(d, "score_s", s, {"39"}) or []
        wr = rows(d, "wars_s", s)
        gdp7 = {x["nation"]: fnum(x["nominalGdpPerYear"]) for x in na if x["quarter"] == "7"}
        for x in na:
            if x["nation"] in NAT:
                out.setdefault((x["nation"], "物価q" + x["quarter"]), []).append(fnum(x["priceLevel"]))
        for x in px:
            if gdp7.get(x["nation"], 0) > 0:
                out.setdefault((x["nation"], "貸し÷GDP_y2"), []).append(fnum(x["outstandingLoansStock"]) / gdp7[x["nation"]])
        for x in sk:
            if x["time"] in ("warm", "q39"):
                out.setdefault((x["nation"], "在庫÷GDP_" + x["time"]), []).append(fnum(x["goodsStockToGdpYear"]))
                out.setdefault((x["nation"], "軍需の満ち_" + x["time"]), []).append(fnum(x["capitalEquipFillShare"]))
        for x in sc:
            if x["quarter"] == "39":
                out.setdefault((x["nation"], "工業化度_q39"), []).append(fnum(x["meanIndustrialization"]))
        if wr is not None:
            out.setdefault(("世界", "戦争の行"), []).append(len(wr))
    return out

b, a = series(BASE), series(ARM)
keys = ["物価q0", "物価q19", "物価q39", "工業化度_q39", "貸し÷GDP_y2", "在庫÷GDP_warm", "在庫÷GDP_q39", "軍需の満ち_warm", "軍需の満ち_q39"]
print("[2] 予言の記録（種の中央・基準 → 腕・腕÷基準）")
for n in NAT:
    parts = []
    for k in keys:
        vb, va = med(b.get((n, k), [])), med(a.get((n, k), []))
        parts.append(f"{k} {g(vb)}→{g(va)}({g(va / vb) if vb == vb and vb != 0 else 'nan'})")
    print(f"  {n}: " + "・".join(parts))
wb, wa = b.get(("世界", "戦争の行"), []), a.get(("世界", "戦争の行"), [])
print(f"  戦争の行（wars_s・10 種の和）: 基準 {sum(wb)}（{len(wb)} 種）→ 腕 {sum(wa)}（{len(wa)} 種）")
print("READ_OS_DONE")
