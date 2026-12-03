# (1577) c178tb 突然変異：使い捨ての木（git worktree）でソースを 1 行書き換え、対応する番人を回して赤を確かめる。
#   python -I -X utf8 mut_tb.py <使い捨ての木> <出力 tsv> [鍵...]    木は c178tb の先端の写し（呼び手が作る）。1 本ごとに元へ戻す。
import sys, subprocess, os, re
tree, out = sys.argv[1], sys.argv[2]; only = set(sys.argv[3:])
BM = 'PriceOfBread.SimCore/BilateralMarket.cs'
F_GAP = 'FullyQualifiedName~TradeBuyFillsStockGapTests|FullyQualifiedName~BuyPriceQtyCopyTests|FullyQualifiedName~CapSkipSellerPotentialTests'
F_SC = 'FullyQualifiedName~ClearingScopePriceTests|FullyQualifiedName~ClearingThrottleScanTests|FullyQualifiedName~ClearingFillInstrumentTests.T3'
CASES = [
 ('mu1', 'BuyPriceQty を旧の式（目標と在庫の項なし）へ戻す', BM,
  'internal static double BuyPriceQty(Market m, double pow, double domQ) => m.TargetStock + m.LastDemand * pow - domQ - m.Stock;',
  'internal static double BuyPriceQty(Market m, double pow, double domQ) => m.LastDemand * pow - (domQ + m.LastImport);', F_GAP),
 ('mu3', 'BuyPriceQty が輸入も引く（2 度引き）', BM,
  'internal static double BuyPriceQty(Market m, double pow, double domQ) => m.TargetStock + m.LastDemand * pow - domQ - m.Stock;',
  'internal static double BuyPriceQty(Market m, double pow, double domQ) => m.TargetStock + m.LastDemand * pow - domQ - m.Stock - m.LastImport;', F_GAP),
 ('mu2a', '番の標本の行の重み potW＝idleN を idleN+1 へ', BM,
  'potW = idleN;', 'potW = idleN + 1;', F_SC),
 ('mu2b', '単価の上限を自州価格 lp から 0.5×lp へ（覚えで絞った行の単価が自州価格へ寄らない）', BM,
  'unitA = Math.Min(lp, double.IsPositiveInfinity(secondDelA) ? lp : secondDelA);',
  'unitA = Math.Min(0.5 * lp, double.IsPositiveInfinity(secondDelA) ? lp : secondDelA);', F_SC),
 ('mu2c', '覚えが尽きた時の探し直しを外す', BM,
  'if (restrict && capLeft[t] > 1e-12 && budget[t] > 1e-12) { restrict = false; scopeFell = true;',
  'if (false && restrict && capLeft[t] > 1e-12 && budget[t] > 1e-12) { restrict = false; scopeFell = true;', F_SC),
 ('mu2d', '着値が自州価格以上の売り手を除く門を外す', BM,
  'if (bestA < 0 || !(lp > bestDelA))\n', 'if (bestA < 0)\n', F_SC),
]
res = []
for key, what, f, old, new, flt in CASES:
    if only and key not in only: continue
    p = os.path.join(tree, f); orig = open(p, 'rb').read(); s = orig.decode('utf-8')
    if s.count(old) != 1: res.append((key, what, 'NOMATCH', s.count(old), '')); continue
    open(p, 'wb').write(s.replace(old, new).encode('utf-8'))
    try:
        r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', tree + '_art', '--filter', flt, '--logger', 'console;verbosity=normal'],
                           cwd=tree, capture_output=True, text=True, encoding='utf-8', errors='replace')
        txt = r.stdout + r.stderr
        failed = sorted(set(re.findall(r'失敗 (PriceOfBread\.Tests\.[^\s\[]+)', txt)))
        m = re.search(r'テストの合計数: (\d+)', txt); tot = m.group(1) if m else '?'
        built = 'error CS' not in txt
        res.append((key, what, ('赤' if failed else ('ビルド失敗' if not built else '緑')), tot, ' ; '.join(x.split('.')[-2] + '.' + x.split('.')[-1] for x in failed)))
    finally:
        open(p, 'wb').write(orig)
with open(out, 'a', encoding='utf-8') as fo:
    for r in res: fo.write('\t'.join(str(x) for x in r) + '\n')
print('\n'.join('\t'.join(str(x) for x in r) for r in res))
