#!/usr/bin/env python3
"""(2007) c289dz 突然変異：使い捨ての木 <木> の EconomyStep.cs を 1 つずつ書き換え、ZeroDemandRationTests を回して赤と緑を表にする。
使い方：python -I -X utf8 mut_dz.py <使い捨ての木> <成果物の置き場> <出力の表>"""
import subprocess, sys, os, re
tree, art, out = sys.argv[1], sys.argv[2], sys.argv[3]
p = os.path.join(tree, 'PriceOfBread.SimCore', 'EconomyStep.cs')
orig = open(p, 'rb').read()
A = b'(available > 1e-12 ? 1.0 : 0)'
L1463 = b'double rationNow = coreDemand > 1e-12 ? coreSold / coreDemand : ' + A
L1564 = b'Math.Min(1.0, sold / totalDemand) : ' + A
SOLD = b'double coreSold = coreDemand > 1e-12 ? Math.Min(available, coreDemand) : 0;'
MUT = {
    'M1 需要 0 の枝を 0 に戻す（2 か所）': [(A, b'0')],
    'M2 available を見ずに需要 0 で 1（2 か所）': [(A, b'1.0')],
    'M3 需要 0 の月に coreSold を available に': [(SOLD, b'double coreSold = coreDemand > 1e-12 ? Math.Min(available, coreDemand) : available;')],
    'M4 教育の枝（:1564）だけ旧へ': [(L1564, b'Math.Min(1.0, sold / totalDemand) : 0')],
}
rows = []
dn = os.environ.get('DOTNET', 'dotnet')
for name, reps in MUT.items():
    b = orig
    for o, n in reps:
        assert b.count(o) >= 1, (name, o)
        b = b.replace(o, n)
    open(p, 'wb').write(b)
    r = subprocess.run([dn, 'build', os.path.join(tree, 'PriceOfBread.Tests', 'PriceOfBread.Tests.csproj'), '-c', 'Release', '--artifacts-path', art], capture_output=True, text=True, encoding='utf-8', errors='replace')
    if r.returncode != 0:
        rows.append(f'{name}\tBUILD_FAIL'); continue
    t = subprocess.run([dn, 'test', os.path.join(tree, 'PriceOfBread.Tests', 'PriceOfBread.Tests.csproj'), '-c', 'Release', '--no-build', '--artifacts-path', art,
                        '--filter', 'FullyQualifiedName~ZeroDemandRationTests'], capture_output=True, text=True, encoding='utf-8', errors='replace')
    res = []
    for d in ('D1', 'D2', 'D3', 'D4'):
        failed = re.search(r'(失敗|Failed)\s+PriceOfBread\.Tests\.ZeroDemandRationTests\.' + d + '_', t.stdout) is not None
        res.append(f'{d}={"赤" if failed else "緑"}')
    rows.append(f'{name}\t' + ' '.join(res))
open(p, 'wb').write(orig)
with open(out, 'wb') as f:
    f.write(('突然変異\t結果（ZeroDemandRationTests）\n' + '\n'.join(rows) + '\n').encode('utf-8'))
print('\n'.join(rows))
