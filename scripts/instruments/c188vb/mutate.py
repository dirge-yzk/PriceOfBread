# (1621) c188vb 突然変異の台本（使い捨ての木で回す）：突然変異ごとに 1 つの置き換えを当て、ビルドし、BuildFillOutsideTests を trx で回し、試験ごとの合否を表にする。
#   使い方: python -I -X utf8 mutate.py <使い捨ての木> <隔離ビルドの道> <出力の表>
#   置き換えはバイトで読み書きする（CR と BOM を保つ）・各突然変異の後に git checkout -- で戻す（使い捨ての木の中だけ）。
import sys, os, subprocess, re, xml.etree.ElementTree as ET
tree, art, out = sys.argv[1], sys.argv[2], sys.argv[3]
SP, FE, CO = 'PriceOfBread.SimCore/SelfPlay.cs', 'PriceOfBread.SimCore/FactoryEquipment.cs', 'PriceOfBread.SimCore/Coefficients.p04_trade.cs'
MAIN_NEW = 'if (eff > 0 && FactoryEquipment.SeesVacancy(w.Coef, rg)) score *= FactoryEquipment.FillOf(pr);'
MAIN_OLD = 'if (eff > 0 && FactoryEquipment.SeesVacancy(w.Coef, rg) && FactoryEquipment.Eligible(pr)) score *= FactoryEquipment.FillOf(pr);'
UP_NEW = 'if (vac) us *= FactoryEquipment.FillOf(upstream);'
UP_OLD = 'if (vac && FactoryEquipment.Eligible(upstream)) us *= FactoryEquipment.FillOf(upstream);'
FILL = '        if (!(sc > 0)) return 1.0;\n        double o = InjectedHeads(s) / sc;\n'
MUTS = [   # (1621) 反証役の高を直した後の形（器の外も FillOf＝棟が正で能力 0 は 0）
    ('mu0 旗の既定 0', [(CO, 'public double BuildSeesVacancy = 1;', 'public double BuildSeesVacancy = 0;')]),
    ('mu1 器の外に掛けない（(1614) の式へ）', [(SP, MAIN_NEW, MAIN_OLD), (SP, UP_NEW, UP_OLD)]),
    ('mu2 埋まりを 1−埋まり', [(FE, FILL + '        return o >= 0 ? o : 1.0;', FILL + '        return o >= 0 ? 1.0 - o : 1.0;')]),
    ('mu3 上流の口だけ戻す', [(SP, UP_NEW, UP_OLD)]),
    ('mu4 棟 0 を 0 へ倒す', [(FE, FILL, FILL.replace('return 1.0;', 'return 0.0;'))]),
    ('mu5 能力 0 を 1 へ倒す（前の形）', [(FE, FILL, FILL.replace('return 1.0;\n', 'return 1.0;\n        if (!(s.Capacity > 0)) return 1.0;\n'))]),
]
def run(cmd):
    return subprocess.run(cmd, cwd=tree, capture_output=True, text=True, encoding='utf-8', errors='replace')
lines = []
for name, reps in MUTS:
    for f, a, b in reps:
        p = os.path.join(tree, f); d = open(p, 'rb').read()
        n = d.count(a.encode('utf-8'))
        if n != 1: raise SystemExit(f'{name}: {f} の置き換えの元が {n} 件')
        open(p, 'wb').write(d.replace(a.encode('utf-8'), b.encode('utf-8')))
    trx = os.path.join(art, 'mut.trx')
    if os.path.exists(trx): os.remove(trx)
    b = run(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'])
    if b.returncode != 0:
        lines.append(f'{name}\tビルド失敗'); print(b.stdout[-2000:])
    else:
        run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '--no-build', '--filter', 'FullyQualifiedName~BuildFillOutsideTests', '--logger', f'trx;LogFileName={trx}'])
        res = {}
        ns = {'t': 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010'}
        for r in ET.parse(trx).getroot().iter('{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}UnitTestResult'):
            res[r.get('testName').split('.')[-1]] = '緑' if r.get('outcome') == 'Passed' else '赤'
        lines.append(name + '\t' + '\t'.join(f'{k.split("_")[0]}={v}' for k, v in sorted(res.items())) + f'\t（{len(res)} 本）')
    for f in sorted({f for f, _, _ in reps}): run(['git', 'checkout', '--', f])
    print(lines[-1], flush=True)
open(out, 'w', encoding='utf-8', newline='\n').write('# (1621) c188vb 突然変異の表（使い捨ての木の BuildFillOutsideTests の trx）\n' + '\n'.join(lines) + '\n')
