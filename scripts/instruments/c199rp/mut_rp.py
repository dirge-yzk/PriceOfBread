# -*- coding: utf-8 -*-
"""(1668) c199rp 突然変異の台本（使い捨ての木で回す）：変異を 1 つずつ入れ、隔離ビルドで機構の試験を回し、赤と緑の表を書いて元のバイトへ戻す。
使い方: python -X utf8 -I mut_rp.py <使い捨ての木> <ビルドの出力> <結果の txt> [<変異の名,...>]
ファイルはバイトで読み書きする（改行と BOM を保つ）。git は使わない。"""
import sys, os, subprocess, re
wt, art, outp = sys.argv[1], sys.argv[2], sys.argv[3]
only = set(sys.argv[4].split(',')) if len(sys.argv) > 4 else None
S = os.path.join(wt, 'PriceOfBread.SimCore')
MU1_OLD = '                r.PriceLevel = World.PriceLevel;   // (1668)'
MU1_NEW = ('                { double __s = 0, __z = 0, __ns = 0, __nz = 0; foreach (var __p in r.Pops) { __s += __p.Savings.Value; __z += __p.Size; } '
           'foreach (var __r in World.Regions) foreach (var __p in __r.Pops) { __ns += __p.Savings.Value; __nz += __p.Size; } '
           'double __m = __z > 1e-9 && __ns > 1e-9 && __nz > 1e-9 ? (__s > 0 ? Math.Clamp(DetMath.Pow(__s / __z / (__ns / __nz), 0.3), 0.7, 1.45) : 0.7) : 1.0; '
           'r.PriceLevel = World.PriceLevel * __m; }   // μ1 (1668)')
MUT = [
    ('mu1', '乗数を戻す（州の物価＝国×Clamp((州の1人あたり貯蓄÷国)^0.3,0.7,1.45)）', 'Simulation.cs', MU1_OLD, MU1_NEW),
    ('mu2', 'WagePremium の更新を消す', 'Simulation.cs', '            r.WagePremium = 0.75 * r.WagePremium + 0.25 * prem;', '            _ = prem;   // μ2'),
    ('mu3', '自己費用へ州の物価÷国の物価を掛ける', 'EconomyStep.cs',
     'double own = s.MarginalCost * (world?.CostPriceLevel ?? 1.0);',
     'double own = s.MarginalCost * (world?.CostPriceLevel ?? 1.0) * (world is not null && world.PriceLevel > 0 ? region.PriceLevel / world.PriceLevel : 1.0);'),
]
FILTER = ('(FullyQualifiedName~InvariantTests|FullyQualifiedName~PopScanTests|FullyQualifiedName~IvfInitialValuesTests|FullyQualifiedName~EconomyTests'
          '|FullyQualifiedName~InstrumentsPricecostTests)&Category!=FullLength')
res = []
for name, why, f, old, new in MUT:
    if only and name not in only: continue
    p = os.path.join(S, f); b0 = open(p, 'rb').read()
    o, n = old.encode('utf-8'), new.encode('utf-8')
    if b0.count(o) != 1: res.append(f'{name}\t変異の行が {b0.count(o)} 個（入らない）'); continue
    try:
        open(p, 'wb').write(b0.replace(o, n))
        bl = subprocess.run(['dotnet', 'build', os.path.join(wt, 'PriceOfBread.Tests', 'PriceOfBread.Tests.csproj'), '-c', 'Release', '--artifacts-path', art],
                            capture_output=True, text=True, encoding='utf-8', errors='replace')
        if bl.returncode != 0:
            res.append(f'{name}\tビルド失敗\t' + ' | '.join(l for l in bl.stdout.splitlines() if ' error ' in l)[:400]); continue
        t = subprocess.run(['dotnet', 'test', os.path.join(wt, 'PriceOfBread.Tests', 'PriceOfBread.Tests.csproj'), '-c', 'Release', '--no-build',
                            '--artifacts-path', art, '--filter', FILTER], capture_output=True, text=True, encoding='utf-8', errors='replace')
        failed = sorted(set(re.findall(r'^\s*(?:失敗|Failed)\s+(\S+)', t.stdout, re.M)))
        summ = [l.strip() for l in t.stdout.splitlines() if re.search(r'(合格|Passed!|失敗!|Failed!)\s', l)]
        res.append(f'{name}\t{why}\t{"赤" if failed else "緑"}\t{len(failed)}\t' + ' ; '.join(failed) + '\t' + ' '.join(summ)[:300])
    finally:
        open(p, 'wb').write(b0)
with open(outp, 'wb') as fo:
    fo.write(('mutant\twhy\tresult\tnFailed\tfailedTests\tsummary\n' + '\n'.join(res) + '\n').encode('utf-8'))
print('\n'.join(res))
