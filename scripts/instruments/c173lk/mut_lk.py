# (1544) c173lk：(1516) c168lk の台本（scripts/instruments/c168lk/mut_lk.py）を広げた写し。事前登録 measurements/m1544_20261202_prereg_lk2.txt の G4 の表。
# 使い捨ての木（旗 TradeBuyFillsStockGap を 1 に置いた木）でソースを書き換え、試験を回して trx で試験ごとの合否を読む。最後に全てのファイルを元へ戻す。
# 使い方：python -I -X utf8 mut_lk.py <使い捨ての木> <成果物の置き場> <出力ファイル> [鍵,鍵,...]
import os, re, subprocess, sys
T, ART, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
ONLY = set(sys.argv[4].split(',')) if len(sys.argv) > 4 else None
BM = 'PriceOfBread.SimCore/BilateralMarket.cs'
CK = 'PriceOfBread.SimCore/Instruments/InstrumentsCapskip.cs'
MD = 'PriceOfBread.SimCore/Model.cs'
LB = 'PriceOfBread.Tests.Ui/LaborMarketFormTests.cs'
A1 = b'm.TargetStock + m.LastDemand * powVal - a1Q - m.Stock'
A0 = b'm.TargetStock + m.LastDemand * powVal - m.LastProduced - m.Stock'
XPS = b'double xpS = gapOn ? m.TargetStock + m.LastDemand * Math.Pow(ratioS, twoEps) - m.LastProduced - m.Stock : '
CKX = b'cf.TradeBuyFillsStockGap > 0 ? mb.TargetStock + d * System.Math.Pow(rp / p, 2.0 * eps) - prod - mb.Stock : '
# pd (1543) の形の当て（コミットしない）：最後の人だけの amount−done を、重みの累計の割合の差へ
PD_O = b'            double share = i < pops.Count - 1 ? amount * ((weights is null ? pops[i].Size : weights[i]) / total) : amount - done;'
PD_N = b'            cum += weights is null ? pops[i].Size : weights[i]; double upTo = amount * (cum / total); double share = upTo - prevUpTo; prevUpTo = upTo;'
PD_O2 = b'        double done = 0;\n        for (int i = 0; i < pops.Count; i++)'
PD_N2 = b'        double done = 0, cum = 0, prevUpTo = 0;\n        for (int i = 0; i < pops.Count; i++)'
LB_O1 = b' && int.TryParse(r[qi], out int rq) && liftOk.Contains((rq, r[ni])))'
LB_O2 = re.compile(rb'\n[^\n]*Assert\.True\(floorChecked >= 2 && liftOk\.Count >= 2[^\n]*')
TESTS = os.path.join(T, 'PriceOfBread.Tests', 'PriceOfBread.Tests.csproj')
TUI = os.path.join(T, 'PriceOfBread.Tests.Ui', 'PriceOfBread.Tests.Ui.csproj')
F_TB = 'FullyQualifiedName~TradeBuyFillsStockGapTests|FullyQualifiedName~CapSkipSellerPotentialTests'
F_LB = 'FullyQualifiedName~LaborInstrumentTests'
F_FS = 'FullyQualifiedName~FiscalTests'
CASES = [  # 鍵・書き換え（ファイル, 旧, 新）・試験の組・絞り・POB_COEF
    ('none', [], TESTS, F_TB, None),
    ('mu0', [(BM, b'bool gapOn = c.TradeBuyFillsStockGap > 0;', b'bool gapOn = false;')], TESTS, F_TB, None),
    ('mu1', [(BM, A1, b'm.LastDemand * powVal - a1Q'), (BM, A0, b'm.LastDemand * powVal - m.LastProduced')], TESTS, F_TB, None),
    ('mu2', [(BM, A1, A1 + b' - m.LastImport'), (BM, A0, A0 + b' - m.LastImport')], TESTS, F_TB, None),
    ('mu3', [(BM, A0, b'm.LastDemand * powVal - (m.LastProduced + m.LastImport)')], TESTS, F_TB, None),
    ('mu4', [(BM, XPS, b'double xpS = ')], TESTS, F_TB, None),
    ('mu5', [(CK, CKX, b'')], TESTS, F_TB, None),
    ('fis1', [], TESTS, F_FS, None),
    ('fispd', [(MD, PD_O2, PD_N2), (MD, PD_O, PD_N)], TESTS, F_FS, None),
    ('lab1', [], TUI, F_LB, None),
    ('lab0', [], TUI, F_LB, 'TradeBuyFillsStockGap=0'),
    ('labx', [(LB, LB_O1, b')'), (LB, LB_O2, b'')], TUI, F_LB, None),
]
files = {f: open(os.path.join(T, f), 'rb').read() for f in (BM, CK, MD, LB)}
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
        if flt == F_FS: rows = [(n, o) for n, o in rows if '対外借入は貸し手' in n]
        res.append(k + '\t' + f'n={len(rows)}\t' + '\t'.join(f'{sn(n)}={"緑" if o == "Passed" else "赤"}' for n, o in rows))
        print(res[-1], flush=True)
finally:
    for f, b in files.items(): open(os.path.join(T, f), 'wb').write(b)
open(OUT, 'wb').write(('\n'.join(res) + '\n').encode('utf-8'))
