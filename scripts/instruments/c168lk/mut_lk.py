# (1516) c168lk：(1501) c165lk の台本の写し（置き換えの字は同じ・2 回目の事前登録 measurements/m1516_20261202_prereg_lk2.txt の D4）。
# (1501) c165lk 突然変異（使い捨ての木で BilateralMarket.cs を書き換え、TradeBuyFillsStockGapTests だけを回して trx で試験ごとの合否を読む・最後に元へ戻す）。
# 使い方：python -I -X utf8 mut_lk.py <使い捨ての木> <成果物の置き場> <出力ファイル>
import os, re, subprocess, sys
T, ART, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
P = os.path.join(T, 'PriceOfBread.SimCore', 'BilateralMarket.cs')
A1 = b'm.TargetStock + m.LastDemand * powVal - a1Q - m.Stock'
A0 = b'm.TargetStock + m.LastDemand * powVal - m.LastProduced - m.Stock'
MUT = {
    'none': [],
    'mu0': [(b'bool gapOn = c.TradeBuyFillsStockGap > 0;', b'bool gapOn = false;')],
    'mu1': [(A1, b'm.LastDemand * powVal - a1Q'), (A0, b'm.LastDemand * powVal - m.LastProduced')],
    'mu2': [(A1, A1 + b' - m.LastImport'), (A0, A0 + b' - m.LastImport')],
    'mu3': [(A0, b'm.LastDemand * powVal - (m.LastProduced + m.LastImport)')],
}
orig = open(P, 'rb').read()
res = []
try:
    for k, reps in MUT.items():
        b = orig
        for o, n in reps:
            assert b.count(o) == 1, (k, o); b = b.replace(o, n)
        open(P, 'wb').write(b)
        trx = os.path.join(ART, f'mut_{k}.trx')
        if os.path.exists(trx): os.remove(trx)
        r = subprocess.run(['dotnet', 'test', os.path.join(T, 'PriceOfBread.Tests', 'PriceOfBread.Tests.csproj'), '-c', 'Release', '--artifacts-path', ART,
                            '--filter', 'FullyQualifiedName~TradeBuyFillsStockGapTests', '--results-directory', ART, '--logger', f'trx;LogFileName=mut_{k}.trx'], capture_output=True)
        if not os.path.exists(trx):
            res.append(f'{k}\tBUILD-OR-RUN-FAIL rc={r.returncode}'); continue
        x = open(trx, encoding='utf-8').read()
        rows = sorted(re.findall(r'testName="([^"]+)"[^>]*outcome="(\w+)"', x))
        res.append(k + '\t' + '\t'.join(f'{n.split(".")[-1]}={"緑" if o == "Passed" else "赤"}' for n, o in rows))
finally:
    open(P, 'wb').write(orig)
open(OUT, 'wb').write(('\n'.join(res) + '\n').encode('utf-8'))
print('\n'.join(res))
