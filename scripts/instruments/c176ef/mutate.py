# (1564) c176ef 突然変異の台本：使い捨ての木 <木> で μ0〜μ4 を 1 本ずつ入れ、ElecFillLockOffTests を回して T1〜T4 の赤と緑を表にする（バイトで読み書き・終わりに元へ戻す）。
# 呼び方：python scripts/instruments/c176ef/mutate.py <使い捨ての木> <成果物のフォルダ> <出力の表>
import subprocess, sys, os, re

tree, art, outp = sys.argv[1], sys.argv[2], sys.argv[3]
P02 = os.path.join(tree, 'PriceOfBread.SimCore', 'Coefficients.p02_borrow_polity_epidemic.cs')
ES = os.path.join(tree, 'PriceOfBread.SimCore', 'EconomyStep.cs')
L1902 = b'if (elecStep < 0) elecStep *= 1.0 - coef.ElecFillIrreversibility;'
L1861 = b'if (elecStep0 < 0) elecStep0 *= 1.0 - coef.ElecFillIrreversibility;'
MUT = [
    ('μ0', '既定を 1 に戻す（何もしない実装）', P02, b'public double ElecFillIrreversibility = 0;', b'public double ElecFillIrreversibility = 1.0;'),
    ('μ1', ':1902 の錠だけ残す', ES, L1902, b'if (elecStep < 0) elecStep *= 1.0 - 1.0;'),
    ('μ2', ':1861 の錠だけ残す', ES, L1861, b'if (elecStep0 < 0) elecStep0 *= 1.0 - 1.0;'),
    ('μ3', ':1902 の負の時だけを外す', ES, L1902, b'elecStep *= 1.0 - coef.ElecFillIrreversibility;'),
    ('μ4', ':1902 の錠を目標が正の時だけ残す（目標 0 の時だけ外す）', ES, L1902, b'if (elecStep < 0 && fillTarget > 0) elecStep *= 1.0 - 1.0;'),
]
rows = []
for key, what, path, old, new in MUT:
    src = open(path, 'rb').read()
    assert src.count(old) == 1, (key, src.count(old))
    open(path, 'wb').write(src.replace(old, new))
    try:
        log = os.path.join(os.path.dirname(outp), f'mutation_mu{key[1:]}.log')
        with open(log, 'wb') as lf:
            subprocess.run(['dotnet', 'test', os.path.join(tree, 'PriceOfBread.Tests', 'PriceOfBread.Tests.csproj'), '-c', 'Release',
                            '--artifacts-path', art, '--filter', 'FullyQualifiedName~ElecFillLockOffTests', '--logger', 'console;verbosity=normal'],
                           stdout=lf, stderr=subprocess.STDOUT)
        text = open(log, 'rb').read().decode('utf-8', 'replace')
        res = []
        for t in ('T1', 'T2', 'T3', 'T4'):
            m = re.search(r'(成功|失敗|Passed|Failed)\s+PriceOfBread\.Tests\.ElecFillLockOffTests\.' + t + '_', text)
            res.append('?' if m is None else ('緑' if m.group(1) in ('成功', 'Passed') else '赤'))
        rows.append(f'{key}\t{what}\t' + '\t'.join(res))
    finally:
        open(path, 'wb').write(src)
with open(outp, 'wb') as f:
    f.write('突然変異\t中身\tT1\tT2\tT3\tT4\n'.encode('utf-8'))
    for r in rows:
        f.write((r + '\n').encode('utf-8'))
