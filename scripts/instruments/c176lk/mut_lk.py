# (1584) 対象は cf327077f (1577) で消えた＝旗 TradeBuyFillsStockGap と BuyPriceQty の gapOn 引数。今の木では動かない（測定の記録が指す道具なので残す）。
# (1563) c176lk：(1544) c173lk の台本（scripts/instruments/c173lk/mut_lk.py）を新しい関数 BuyPriceQty の上で取り直した写し。事前登録 measurements/m1563_20261203_prereg_lk3.txt §7 の表。
# 使い捨ての木（旗 TradeBuyFillsStockGap を 1 に置いた木）でソースを書き換え、試験を回して trx で試験ごとの合否を読む。最後に全てのファイルを元へ戻す。
# 使い方：python -I -X utf8 mut_lk.py <使い捨ての木> <成果物の置き場> <出力ファイル> [鍵,鍵,...]
import os, re, subprocess, sys
T, ART, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
ONLY = set(sys.argv[4].split(',')) if len(sys.argv) > 4 else None
BM = 'PriceOfBread.SimCore/BilateralMarket.cs'
CK = 'PriceOfBread.SimCore/Instruments/InstrumentsCapskip.cs'
LB = 'PriceOfBread.Tests.Ui/LaborMarketFormTests.cs'
GAP = b'bool gapOn = c.TradeBuyFillsStockGap > 0;'
NEWF = b'gapOn ? m.TargetStock + m.LastDemand * pow - domQ - m.Stock :'
C1090 = b'BuyPriceQty(m, powVal, m.LastProduced, gapOn)'
C980 = b'BuyPriceQty(m, Math.Pow(ratioS, twoEps), m.LastProduced, gapOn)'
CKX = b'cf.TradeBuyFillsStockGap > 0 ? mb.TargetStock + d * System.Math.Pow(rp / p, 2.0 * eps) - prod - mb.Stock : '
LB_O1 = b' && int.TryParse(r[qi], out int rq) && liftOk.Contains((rq, r[ni])))'
LB_O2 = re.compile(rb'\n[^\n]*Assert\.True\(floorChecked >= 2 && liftOk\.Count >= 2[^\n]*')
TESTS = os.path.join(T, 'PriceOfBread.Tests', 'PriceOfBread.Tests.csproj')
TUI = os.path.join(T, 'PriceOfBread.Tests.Ui', 'PriceOfBread.Tests.Ui.csproj')
F_TB = 'FullyQualifiedName~TradeBuyFillsStockGapTests|FullyQualifiedName~CapSkipSellerPotentialTests|FullyQualifiedName~BuyPriceQtyCopyTests'
F_LB = 'FullyQualifiedName~LaborInstrumentTests'
CASES = [  # 鍵・書き換え（ファイル, 旧, 新）・試験の組・絞り・POB_COEF
    ('none', [], TESTS, F_TB, None),
    ('mu0', [(BM, GAP, b'bool gapOn = false;')], TESTS, F_TB, None),
    ('mu1', [(BM, NEWF, b'gapOn ? m.LastDemand * pow - domQ :')], TESTS, F_TB, None),
    ('mu2', [(BM, NEWF, b'gapOn ? m.TargetStock + m.LastDemand * pow - domQ - m.Stock - m.LastImport :')], TESTS, F_TB, None),
    ('mu3', [(BM, C1090, b'BuyPriceQty(m, powVal, m.LastProduced, false)')], TESTS, F_TB, None),
    ('mu4', [(BM, C980, b'BuyPriceQty(m, Math.Pow(ratioS, twoEps), m.LastProduced, false)')], TESTS, F_TB, None),
    ('mu5', [(CK, CKX, b'')], TESTS, F_TB, None),
    ('mu6', [(BM, NEWF, b'gapOn ? m.TargetStock + m.LastDemand * pow - m.LastProduced - m.Stock :')], TESTS, F_TB, None),
    ('lab1', [], TUI, F_LB, None),
    ('lab0', [], TUI, F_LB, 'TradeBuyFillsStockGap=0'),
    ('labx', [(LB, LB_O1, b')'), (LB, LB_O2, b'')], TUI, F_LB, None),
]
files = {f: open(os.path.join(T, f), 'rb').read() for f in (BM, CK, LB)}
res = []
def sn(n):
    s = n.split('(')[0].split('.')[-1]; return s.split('_')[0] + (n[n.find('('):] if '(' in n else '')
try:
    for k, reps, proj, flt, coef in CASES:
        if ONLY and k not in ONLY: continue
        cur = dict(files)
        for f, o, n in reps:
            if isinstance(o, re.Pattern):
                assert len(o.findall(cur[f])) == 1, (k, f); cur[f] = o.sub(n, cur[f])
            else:
                assert cur[f].count(o) == 1, (k, f, o); cur[f] = cur[f].replace(o, n)
        for f, b in cur.items(): open(os.path.join(T, f), 'wb').write(b)
        trx = os.path.join(ART, f'mut_{k}.trx')
        if os.path.exists(trx): os.remove(trx)
        env = dict(os.environ)
        if coef: env['POB_COEF'] = coef
        else: env.pop('POB_COEF', None)
        r = subprocess.run(['dotnet', 'test', proj, '-c', 'Release', '--artifacts-path', ART, '--filter', flt,
                            '--results-directory', ART, '--logger', f'trx;LogFileName=mut_{k}.trx'], capture_output=True, env=env)
        if not os.path.exists(trx):
            res.append(f'{k}\tBUILD-OR-RUN-FAIL rc={r.returncode}'); continue
        x = open(trx, encoding='utf-8').read()
        rows = sorted(re.findall(r'testName="([^"]+)"[^>]*outcome="(\w+)"', x))
        res.append(k + '\t' + f'n={len(rows)}\t' + '\t'.join(f'{sn(n)}={"緑" if o == "Passed" else "赤"}' for n, o in rows))
        print(res[-1], flush=True)
finally:
    for f, b in files.items(): open(os.path.join(T, f), 'wb').write(b)
open(OUT, 'wb').write(('\n'.join(res) + '\n').encode('utf-8'))
