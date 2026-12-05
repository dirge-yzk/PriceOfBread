# -*- coding: utf-8 -*-
"""(1450) c156fx の紙の台本：為替の偏りの政策金利の項（PolicyRateFxWeight×InterestRate）の大きさを基線の生から読む。

使い方: python paper_fx.py <生のフォルダ（例 D:/PoB_work/keep_1446/base_ins）> [種の数 10]
読む表: nation_s*.tsv（四半期・全ての国）と s4cost_s*.tsv（年・全ての国）。
エンジンの関数を呼ばない。政策金利 InterestRate は表に直接は無い＝国債の政策金利の項から逆に解く（近似）:
  bondPolicyRateTermPerYear = 月平均( PolicyRateBondWeight × IR × convDiscount )
  bondConvertibilityDiscountMeanFactor = 月平均( convDiscount ),  convDiscount = 1 − Conv × (1 − GoldStandardRateDiscount)
  → IR ≈ term ÷ (0.02 × 割引) ・ Conv ≈ (1 − 割引) ÷ (1 − 0.6)
係数（0.02・0.6・0.2）はこの台本で手書き＝Coefficients.p03_debt_money.cs の :58・:113・:60 の値（ab2bca2d4）。
"""
import sys, os, statistics

BOND_W, GOLD_DISC, FX_W, CLAMP = 0.02, 0.6, 0.2, 0.2


def cols(header):
    return {n: i for i, n in enumerate(header.rstrip('\r\n').split('\t'))}


def q(xs, p):
    if not xs:
        return float('nan')
    xs = sorted(xs)
    k = min(len(xs) - 1, max(0, int(round(p * (len(xs) - 1)))))
    return xs[k]


def main():
    base = sys.argv[1]
    nseed = int(sys.argv[2]) if len(sys.argv) > 2 else 10
    ir_all, eff_all, rp_fiat = [], [], []
    nq = gold = part = fiat = undef = 0
    eff_ge_001 = eff_ge_002 = 0
    for s in range(1, nseed + 1):
        p = os.path.join(base, f'nation_s{s}.tsv')
        with open(p, 'r', encoding='utf-8') as f:
            c = cols(f.readline())
            it, idc, ifx, ipl = c['bondPolicyRateTermPerYear'], c['bondConvertibilityDiscountMeanFactor'], c['fxRate'], c['priceLevel']
            ipop = c['totalPopulationK']
            for line in f:
                a = line.rstrip('\r\n').split('\t')
                try:
                    term, disc, fx, pl, pop = float(a[it]), float(a[idc]), float(a[ifx]), float(a[ipl]), float(a[ipop])
                except (ValueError, IndexError):
                    undef += 1
                    continue
                if not (disc > 0) or term != term or not (pop > 0):
                    undef += 1
                    continue
                nq += 1
                ir = term / (BOND_W * disc)
                conv = min(1.0, max(0.0, (1.0 - disc) / (1.0 - GOLD_DISC)))
                ir_all.append(ir)
                eff = FX_W * ir * (1.0 - conv)
                eff_all.append(eff)
                if eff >= 0.01:
                    eff_ge_001 += 1
                if eff >= 0.02:
                    eff_ge_002 += 1
                if conv >= 0.999:
                    gold += 1
                elif conv <= 0.001:
                    fiat += 1
                    if fx > 0 and pl > 0:
                        rp_fiat.append(fx * pl)
                else:
                    part += 1
    print(f'# nation の国×四半期（{nseed} 種・人口>0・項が有限）: {nq}  読めない行: {undef}')
    print(f'IR（近似）: p10 {q(ir_all,.1):.4f}  p50 {q(ir_all,.5):.4f}  p90 {q(ir_all,.9):.4f}  max {max(ir_all):.4f}')
    print(f'兌換（近似）: 金に縛られる(Conv>=0.999) {gold} ({gold/nq:.3f})  部分 {part} ({part/nq:.3f})  不換(Conv<=0.001) {fiat} ({fiat/nq:.3f})')
    print(f'為替の目標への実効の寄与 0.2×IR×(1−Conv): p50 {q(eff_all,.5):.5f}  p90 {q(eff_all,.9):.5f}  max {max(eff_all):.5f}  >=0.01 {eff_ge_001} ({eff_ge_001/nq:.3f})  >=0.02 {eff_ge_002} ({eff_ge_002/nq:.3f})')
    print(f'不換の国×四半期の 為替×物価（＝為替÷購買力平価）: n {len(rp_fiat)}  p10 {q(rp_fiat,.1):.4f}  p50 {q(rp_fiat,.5):.4f}  p90 {q(rp_fiat,.9):.4f}')

    # s4cost：年の行＝四半期ごとの偏りの生（クランプの前）の平均・クランプに掛かった四半期の割合
    obs = pinned = 0.0
    rows = rows_ge = rows_ge_wo = 0
    raw_all = []
    for s in range(1, nseed + 1):
        p = os.path.join(base, f's4cost_s{s}.tsv')
        if not os.path.exists(p):
            continue
        with open(p, 'r', encoding='utf-8') as f:
            c = cols(f.readline())
            io, ip, ir_ = c['fxBiasObs'], c['fxBiasPinnedShare'], c['fxBiasMeanRaw']
            for line in f:
                a = line.rstrip('\r\n').split('\t')
                try:
                    o, ps, r = float(a[io]), float(a[ip]), float(a[ir_])
                except (ValueError, IndexError):
                    continue
                if not (o > 0) or r != r:
                    continue
                obs += o
                pinned += ps * o
                rows += 1
                raw_all.append(r)
                if abs(r) >= CLAMP:
                    rows_ge += 1
    print(f'# s4cost の国×年の行: {rows}  四半期の観測: {obs:.0f}')
    print(f'クランプ ±0.2 に掛かった四半期の割合（エンジンの式の写し）: {pinned/obs if obs else float("nan"):.4f}  ({pinned:.0f}/{obs:.0f})')
    print(f'年平均の偏りの生: p01 {q(raw_all,.01):.4f}  p10 {q(raw_all,.1):.4f}  p50 {q(raw_all,.5):.4f}  p90 {q(raw_all,.9):.4f}  p99 {q(raw_all,.99):.4f}  |平均|>=0.2 の行 {rows_ge}')


if __name__ == '__main__':
    main()
