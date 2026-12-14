# (1885) c261sr 門の突然変異：使い捨ての木で船の買いの式を 1 本ずつ壊し、ShipReplaceTests の 5 本の赤と緑を数える。
# 使い方: python -I -X utf8 mut_sr.py <使い捨ての木> <成果物の置き場> <出力の表>
# 木は c261sr の実装のコミットの detached の worktree。壊すのはバイトの置き換え（1 か所ずつ・必ず 1 回だけ当たる）・回した後に戻す。
import sys, os, re, subprocess

TREE, ART, OUT = sys.argv[1:4]
TR = 'PriceOfBread.SimCore/Transport.cs'
SIM = 'PriceOfBread.SimCore/Simulation.cs'
WANT = b'double gapUnits = (sunk + (target - capBefore) * c.TransportBuildRate) / c.TransportCapPerUnit;'
FP = b'if (inv) return c.TransportBuildRate > 0 ? Target(w, c) : w.ShipCapacity;'
KEEP = b'Transport.ShipWantPerRegion(World, c, Transport.Target(World, c), cap);'
MUTS = [
    ('M0_無変異', []),
    ('mu1_埋めの項を外す（旧の式へ）', [(TR, WANT, b'double gapUnits = (target - ShipAfterDecay(capBefore, c)) * c.TransportBuildRate / c.TransportCapPerUnit;')]),
    ('mu2_埋めの項を2倍', [(TR, WANT, b'double gapUnits = (2.0 * sunk + (target - capBefore) * c.TransportBuildRate) / c.TransportCapPerUnit;')]),
    ('mu3_ShipFixedPointだけ旧の式', [(TR, FP, b'if (inv) return c.TransportBuildRate * Target(w, c) / (1.0 - (1.0 - c.TransportBuildRate) * (1.0 - c.TransportDecay));')]),
    ('mu4_開幕の保ちの買いだけ旧の式の値', [(SIM, KEEP, b'Transport.ShipWantPerRegion(World, c, Transport.Target(World, c), cap) * c.TransportBuildRate;')]),
]
COLS = ['A', 'B', 'C1', 'C2', 'D']


def swap(edits, back=False):
    for f, o, n in edits:
        p = os.path.join(TREE, f); d = open(p, 'rb').read()
        a, b = (n, o) if back else (o, n)
        assert d.count(a) == 1, (f, a[:50]); open(p, 'wb').write(d.replace(a, b))


lines = ['突然変異\t' + '\t'.join(COLS) + '\tビルド']
for name, edits in MUTS:
    swap(edits)
    try:
        b = subprocess.run(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART, '-v', 'q', '-nologo'], cwd=TREE, capture_output=True)
        if b.returncode != 0:
            lines.append(name + '\t' + '\t'.join('-' for _ in COLS) + '\t失敗'); continue
        trx = os.path.join(ART, '..', 'mut_trx'); tn = f'mut_{name[:3]}.trx'
        subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART, '--no-build', '--filter', 'FullyQualifiedName~ShipReplaceTests',
                        '--logger', f'trx;LogFileName={tn}', '--results-directory', trx], cwd=TREE, capture_output=True)
        t = open(os.path.join(trx, tn), encoding='utf-8').read()
        res = {}
        for m in re.finditer(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="(\w+)"', t):
            res[m.group(1).split('.')[-1].split('_')[0]] = '緑' if m.group(2) == 'Passed' else '赤'
        lines.append(name + '\t' + '\t'.join(res.get(k, '?') for k in COLS) + '\t成功')
    finally:
        swap(edits, back=True)
lines.append('差分（全て戻した後）：' + subprocess.run(['git', 'status', '--porcelain', '--untracked-files=no'], cwd=TREE, capture_output=True, text=True).stdout.strip())
open(OUT, 'wb').write(('\n'.join(lines) + '\n').encode('utf-8'))
open(OUT + '.done', 'wb').write(b'done\n')
