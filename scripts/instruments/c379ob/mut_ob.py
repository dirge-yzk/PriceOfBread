# (2393) c379ob の突然変異：使い捨ての木で 1 件ずつ当てて、赤のはずのクラスだけを回し、戻す（事前登録 measurements/m2393_20261229_prereg_ob.txt の [A5]）
#   python -I -X utf8 mut_ob.py <使い捨ての木> <出力の置き場> <番,番…|all>
# 変え方は元の枝の台本（E:/PoB_work/overbuy_work/mut.py・E:/PoB_work/overbuy62/work/mut.py）と同じ。足した物＝対照 0・z1 と z2（着手前の main の量の式を当てる＝何もしない実装）
import re, subprocess, sys
W, OUT, pick = sys.argv[1:4]
MF = 'PriceOfBread.SimCore/MarketFlow.cs'; BM = 'PriceOfBread.SimCore/BilateralMarket.cs'
n = lambda *c: '|'.join('FullyQualifiedName~PriceOfBread.Tests.' + x + '.' for x in c)
OA, GS, TB, SL, CS = 'OverbuyAheadTests', 'GoodsStepTests', 'TradeBuyFillsStockGapTests', 'SeaLandFreightTests', 'CapSkipSellerPotentialTests'
AT = 'ahead.StockAt(m.Stock, needStock, costA)'; KEY = 'if (!(costA == aheadPay && needStock == aheadNeed))'; BEG = 'if (!aheadOn) { ahead.Begin(goodsK[ni], m, gd.RefPrice * tr[t].r.PriceLevel); aheadOn = true; }\n                            aheadStock'
WANT = 'wantStock = ahead.StockAt(m.Stock, wantStock, payMin);'; PM = 'payMin = Math.Min(payMin, CutPay('
M = [('0 壊さない（対照・全部のクラス）', [], n(OA, GS, TB, SL, CS), []),
 ('z1 着手前の main の量の式を当てる（目標＋需要×(基準÷着値の単価)^2ε−産出の見込み）', [(BM, AT, 'm.TargetStock + m.LastDemand * DetMath.Pow(rpT / unitA, 2.0 * c.PriceElasticity) - a1Q')], n(OA, TB), ['T3_', 'L1a_']),
 ('z2 海が使えずに通らなかった量へ、着手前の main の式を当てる', [(BM, WANT, 'wantStock = Math.Min(wantStock, m.TargetStock + m.LastDemand * DetMath.Pow(RefGold(gd, tr[t].r, exRate[ni]) / lp, 2.0 * c.PriceElasticity) - m.LastProduced);')], n(OA), ['T10_']),
 ('a1 歩みから輸出の足しを落とす', [(MF, 'double demandRaw = demand + export;', 'double demandRaw = demand;')], n(GS), ['T16_書き直した']),
 ('a2 下の端の守りを外す', [(MF, 'g1 <= 0 ? double.NegativeInfinity : u + DetMath.Log(g1)', 'u + DetMath.Log(g1)')], n(GS), ['T16_書き直した']),
 ('a3 平方根を 1 回減らす', [(MF, 'System.Math.Sqrt(System.Math.Sqrt(System.Math.Sqrt(1 + h * x)))', 'System.Math.Sqrt(System.Math.Sqrt(1 + h * x))')], n(GS), ['T16_書き直した']),
 ('a4 1 日目で動かない時の守りを外す', [(MF, 'return walk.Unmoved ? P0 : rp', 'return rp')], n(GS), ['T16_止まった']),
 ('a5 止まった財が眠らない', [(MF, 'if (still) { walk.AtRest = pinned; break; }', 'if (still) break;')], n(GS), ['T16_止まった']),
 ('b1 刻みを 10 日に固定', [(MF, '_h = k.Coef.PriceOnlyStepDays > 0 ? k.Coef.PriceOnlyStepDays : k.Coef.PriceFlowStepDays;', '_h = 10;')], n(OA), ['T2_']),
 ('b2 先読みが輸出を読まない', [(MF, '_x = m.LastExport;', '_x = 0;')], n(OA), ['T2_']),
 ('b3 覚えた組を行の始めに消さない', [(MF, '_x = m.LastExport; _memN = 0;', '_x = m.LastExport;')], n(OA, CS), ['CapSkipSellerPotentialTests.']),
 ('b4 今の在庫での確かめを消す', [(MF, 'if (s <= have && f <= 0) return have;', 'if (s <= have && f <= 0) return 0.5 * (have + need);')], n(OA), ['T6_']),
 ('b5 見当をそのまま答えに', [(MF, 'double u = LnAt(s), f = u - up;', 'double u = LnAt(s), f = 0;')], n(OA), ['T15_']),
 ('c1 先読みを外して必要の側だけ', [(BM, 'if (aheadStock < needStock)', 'if (false)')], n(OA, TB), ['T3_', 'L1a_']),
 ('c2 先読みを必要の側より優先', [(BM, 'if (aheadStock < needStock)', 'if (ahead.StockAt(m.Stock, needStock * 0.8, costA) is var aa && (aheadStock = aa) > 0)')], n(OA), ['T4_']),
 ('c3 止める値段を着値の単価に', [(BM, AT, AT.replace('costA', 'unitA / exRate[ni]'))], n(OA), ['T5_']),
 ('c4 払いから関税を落とす', [(BM, AT, AT.replace('costA', 'sA * (1 + frA + portT + portS) / exRate[ni]'))], n(OA), ['T7_']),
 ('c5 払いから運賃を落とす', [(BM, AT, AT.replace('costA', 'sA * (1 + dutyA + portT + portS) / exRate[ni]'))], n(OA), ['T7_']),
 ('c6 払いから港の料金を落とす', [(BM, AT, AT.replace('costA', 'sA * (1 + dutyA + frA) / exRate[ni]'))], n(OA), ['T18_']),
 ('c7 払いを金建てのまま渡す', [(BM, AT, AT.replace('costA', 'costA * exRate[ni]'))], n(OA), ['T18_']),
 ('c8 港の料金を買い手の側だけに', [(BM, '* (1 + dutyA + frA + portT + portS) / exRate[ni];', '* (1 + dutyA + frA + portT) / exRate[ni];')], n(OA), ['T18_']),
 ('c9 先読みの基準の値段から物価を落とす', [(BM, BEG, BEG.replace(' * tr[t].r.PriceLevel', ''))], n(OA), ['T18_']),
 ('d1 成約の後に止まる在庫を置き直さない', [(BM, 'if (byAhead && qA >= X) aheadStock = m.Stock;', '')], n(OA), ['T8_']),
 ('d2 成約ごとに求め直す', [(BM, KEY, 'if (true)')], n(OA), ['T8_']),
 ('d3 前の止まる在庫を上の端に使う', [(BM, 'aheadStock = ' + AT, 'aheadStock = ahead.StockAt(m.Stock, double.IsNaN(aheadPay) ? needStock : Math.Min(needStock, aheadStock), costA)')], n(OA), ['T13_']),
 ('d4 決まり直しごとに求める', [(BM, 'if (X > 1e-12 && qY > 1e-12)', 'if (X > 1e-12)')], n(OA), ['T14_']),
 ('d5 払いの鍵を売り手と単価だけに', [(BM, KEY, 'if (!(unitA == aheadPay && bestA == (int)aheadNeed))'), (BM, 'aheadPay = costA; aheadNeed = needStock;', 'aheadPay = unitA; aheadNeed = bestA;')], n(OA), ['T17_']),
 ('d6 鍵を売り手だけに', [(BM, KEY, 'if (double.IsNaN(aheadNeed) || bestA != (int)aheadNeed)'), (BM, 'aheadPay = costA; aheadNeed = needStock;', 'aheadPay = costA; aheadNeed = bestA;')], n(OA), ['T17_']),
 ('d7 鍵を払いだけに（必要の側の在庫を外す）', [(BM, KEY, 'if (!(costA == aheadPay))')], n(OA, TB, SL, CS), []),
 ('e1 通らなかった量を自分の値段の必要の側だけで読む', [(BM, WANT, '_ = ahead;')], n(OA), ['T10_']),
 ('e2 一番安い払いの選びを逆にする', [(BM, PM, 'payMin = Math.Max(double.IsInfinity(payMin) ? 0 : payMin, CutPay(')], n(OA), ['T19_']),
 ('e3 最初の荷の払いだけで読む', [(BM, PM, 'payMin = Math.Min(payMin, payMin < double.PositiveInfinity ? payMin : CutPay(')], n(OA), ['T19_']),
 ('e4 通らなかった量の払いから関税と運賃を落とす', [(BM, 'price * (1 + duty + (freightRate > 1e-12 ? freightRate * km / Diplomacy.DistanceNormKm : 0.0) + portT + portS) / fx', 'price / fx')], n(OA), ['T19_'])]
free = lambda: float(subprocess.run(['powershell', '-NoProfile', '-Command', '(Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB'], capture_output=True, text=True).stdout)
for k, E, flt, want in M:
    if pick != 'all' and k.split()[0] not in pick.split(','): continue
    if free() < 4: print(k, '未実行（空きメモリ）', sep='\t', flush=True); continue
    O = {f: open(f'{W}/{f}', 'rb').read() for f, _, _ in E}; N = {f: o.decode('utf-8') for f, o in O.items()}
    for f, a, b in E: assert N[f].count(a) == 1, (k, f, N[f].count(a)); N[f] = N[f].replace(a, b)
    try:
        for f, x in N.items(): open(f'{W}/{f}', 'wb').write(x.encode('utf-8'))
        r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--nologo', '-m:2', '--filter', flt], cwd=W, capture_output=True, text=True, encoding='utf-8', errors='replace')
        t = r.stdout + r.stderr; open(f'{OUT}/mut_{k.split()[0]}.log', 'w', encoding='utf-8', newline='\n').write(t)
        red = sorted(set(re.findall(r'^\s+(?:失敗|Failed) (?:PriceOfBread\.Tests\.)?(.+?) \[', t, re.M))); end = re.findall(r'(?:成功|失敗|Passed|Failed)!.*', t)[-1:]
        built = bool(end) and ' error ' not in t; ok = built and (all(any(x in y for y in red) for x in want) if want else not red and r.returncode == 0)
        print(k, '予定 ' + ('・'.join(want) or '緑'), ('緑' if not red else f'赤 {len(red)}：' + '・'.join(red)) if built else 'ビルド誤りか試験 0', '一致' if ok else '★不一致', *end, sep='\t', flush=True)
    finally:
        for f, o in O.items(): open(f'{W}/{f}', 'wb').write(o)
