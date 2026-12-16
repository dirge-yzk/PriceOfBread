#!/usr/bin/env python3
"""捨てる枝の腕の一時の書き換え。使い方：patch.py <腕> <SimCore のフォルダ>（c5bc8dde0 の行に合わせた文字の置き換え）"""
import sys, os
arm, root = sys.argv[1], sys.argv[2]
def sub(fn, old, new):
    p = os.path.join(root, fn); s = open(p, encoding='utf-8').read()
    assert s.count(old) == 1, (fn, old[:60], s.count(old))
    open(p, 'w', encoding='utf-8').write(s.replace(old, new))
BM = 'BilateralMarket.cs'
if arm == 'g831':
    # 2・3 月目の清算の門（前の月の輸入 0 かつ今月の不足 0／失敗の覚え）を外す＝毎月全ての行を通す
    sub(BM, "                if (thin && !(m.PrevImport > 0) && !(m.LastShortage > 0)) continue;\n", "")
    sub(BM, "                if (thin && !(m.PrevImport > 0) && m.ClearFailLp > 0 && !(lp > m.ClearFailLp)) continue;\n", "")
elif arm == 'g1040':
    # 輸入の量を〈足りない量の全部〉でなく、(lp−着値)÷(lp−出し値) を行の累計に掛けた量までにする
    sub(BM, "                int guard = 0; var tsWhy = Instruments.TsExit.None; bool yRemoved = false;\n",
            "                int guard = 0; var tsWhy = Instruments.TsExit.None; bool yRemoved = false; double rowQ = 0;\n")
    sub(BM, "                    qA = Math.Min(qA, Math.Min(capLeft[t], capLeft[snA]) / Math.Max(1e-9, Wg));\n",
            "                    qA = Math.Min(qA, Math.Min(capLeft[t], capLeft[snA]) / Math.Max(1e-9, Wg));\n"
            "                    { double selPx = sellers[bestA].Price, den = lp - selPx; double fr = den > 1e-12 ? Math.Max(0.0, Math.Min(1.0, (lp - bestDelA) / den)) : 0.0;\n"
            "                      double capRow = fr * (X + tr[t].access * rowQ) - rowQ; qA = Math.Min(qA, Math.Max(0.0, capRow)); }\n")
    sub(BM, "                    dealtRow = true;\n", "                    dealtRow = true; rowQ += qA;\n")
elif arm == 'g1965':
    # (b)：生産者がいてもいなくても、売上のうち国内の値を超える分（輸入の分＋在庫の売上の分）は商人へ。生産者は min(売上, 国内の値) まで
    ES = 'EconomyStep.cs'
    sub(ES, "if (good.Tier == GoodTier.Service || good.NonTradeable || producerCount[gi] == 0 || revenue[gi] <= Eps) continue;",
            "if (good.Tier == GoodTier.Service || good.NonTradeable || revenue[gi] <= Eps) continue;")
    sub(ES, "double merchantCut = Math.Min(revenue[gi] - domesticValue, importValue);",
            "double merchantCut = revenue[gi] - domesticValue; _ = importValue;")
elif arm == 'g913':
    # 最良の売り手の選び（:913）を、最良と 2 番目の 2 つの間で値の差で按分する形へ（近似）：
    #   最良の売り手が行の累計のうち取れるのは (lp−最良の着値)÷((lp−最良)+(lp−2 番目)) まで。上限に当たると最良を外し、次の 2 つで同じことをする。
    #   2 番目を正しく知るため、走査の打ち切りを〈下界≧最良〉から〈下界≧2 番目〉へ（:981）。
    sub(BM, "                            if (lbv >= bestDelA) break;\n", "                            if (lbv >= secondDelA) break;\n")
    sub(BM, "                int guard = 0; var tsWhy = Instruments.TsExit.None; bool yRemoved = false;\n",
            "                int guard = 0; var tsWhy = Instruments.TsExit.None; bool yRemoved = false; double rowQ = 0; Dictionary<int, double>? perS = null;\n")
    sub(BM, "                    qA = Math.Min(qA, Math.Min(capLeft[t], capLeft[snA]) / Math.Max(1e-9, Wg));\n",
            "                    qA = Math.Min(qA, Math.Min(capLeft[t], capLeft[snA]) / Math.Max(1e-9, Wg));\n"
            "                    { double w1 = lp - bestDelA, w2 = secondDelA < lp ? lp - secondDelA : 0.0; double shB = w1 + w2 > 0 ? w1 / (w1 + w2) : 1.0;\n"
            "                      double got = 0; if (perS is not null) perS.TryGetValue(bestA, out got);\n"
            "                      double capS = shB * (X + tr[t].access * rowQ) - got; qA = Math.Min(qA, Math.Max(0.0, capS)); }\n")
    sub(BM, "                    dealtRow = true;\n", "                    dealtRow = true; rowQ += qA; perS ??= new Dictionary<int, double>(); perS[bestA] = (perS.TryGetValue(bestA, out var g0) ? g0 : 0) + qA;\n")
elif arm == 'base':
    pass
else:
    sys.exit('unknown arm')
print('patched', arm)
