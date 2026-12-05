# (1630) gd 突然変異：使い捨ての木（git worktree・detached）の World.cs に 1 つずつ変えを当て、ビルドして門の試験を回し、trx から名ごとの合否を集める。
# 使い方: python -I -X utf8 mut.py <使い捨ての木> <成果物の道> <出力フォルダ> [μ名 ...]
#   木は呼び手が `git worktree add --detach <木> <コミット>` で作る。各 μ の後に World.cs を元のバイトへ戻す。
import os, subprocess, sys, re, shutil
import xml.etree.ElementTree as ET

MUT = {
    'mu0': [(b'FactoryEquipment.SeatUnits(p, c, placed) && !(c.SlotWear > 0)', b'FactoryEquipment.SeatUnits(p, c, placed)', 2),
            (b'if (!(Coef.SlotWear > 0) || !FactoryEquipment.SeatUnits(p, Coef, placed)) return Math.Sign(', b'if (Coef.SlotWear > -1 || !FactoryEquipment.SeatUnits(p, Coef, placed)) return Math.Sign(', 1)],
    'mu1': [(b'FactoryEquipment.SeatUnits(p, c, placed) && !(c.SlotWear > 0)', b'FactoryEquipment.SeatUnits(p, c, placed)', 2)],
    'mu2': [(b'if (-e > 0.5 * Math.Min(u, b)) return -1;', b'if (-e > 0.5 * u) return -1;', 1)],
    'mu3': [(b'if (StateStep(p, r) != 0) StepStateTarget(ri, p);', b'if (p.StateTarget != StateUnitsOf(p, r)) StepStateTarget(ri, p);', 1)],
    'mu4': [(b'if (e > 0.5 * u) return 1;', b'if (e > 0) return 1;', 1)],
    'mu5': [(b'if (e > 0.5 * u) return 1;', b'if (e >= u) return 1;', 1)],
    'mu6': [(b'if (-e > 0.5 * Math.Min(u, b)) return -1;', b'if (-e > 0.3 * Math.Min(u, b)) return -1;', 1)],   # 追記 2：売りの閾値を下げる（建てた翌月に売る振動）
}
FILTER = 'FullyQualifiedName~StateSeatGapTests|FullyQualifiedName~StateSlotWearTests|FullyQualifiedName~FactorySlotTests'

def trx(p):
    ns = {'t': 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010'}
    root = ET.parse(p).getroot()
    out = {}
    for r in root.iter('{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}UnitTestResult'):
        out[r.get('testName')] = r.get('outcome')
    return out

def main():
    tree, art, outd = sys.argv[1], sys.argv[2], sys.argv[3]
    names = sys.argv[4:] or list(MUT)
    os.makedirs(outd, exist_ok=True)
    wp = os.path.join(tree, 'PriceOfBread.SimCore', 'World.cs')
    orig = open(wp, 'rb').read()
    summ = []
    for n in ['base'] + names:
        b = orig
        diff = []
        for o, nw, cnt in MUT.get(n, []):
            assert b.count(o) == cnt, (n, o)
            b = b.replace(o, nw)
            diff.append(f'- {o.decode()}\n+ {nw.decode()}（{cnt} か所）')
        open(wp, 'wb').write(b)
        try:
            log = os.path.join(outd, f'{n}.log')
            with open(log, 'w', encoding='utf-8') as lf:
                rc = subprocess.call(['dotnet', 'build', os.path.join(tree, 'PriceOfBread.Tests', 'PriceOfBread.Tests.csproj'), '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], stdout=lf, stderr=subprocess.STDOUT)
                if rc != 0:
                    summ.append((n, diff, {'BUILD': f'rc={rc}'})); continue
                tx = os.path.join(outd, f'{n}.trx')
                subprocess.call(['dotnet', 'test', os.path.join(tree, 'PriceOfBread.Tests', 'PriceOfBread.Tests.csproj'), '-c', 'Release', '--artifacts-path', art, '--no-build', '--filter', FILTER, '--logger', f'trx;LogFileName={tx}'], stdout=lf, stderr=subprocess.STDOUT)
            summ.append((n, diff, trx(tx)))
        finally:
            open(wp, 'wb').write(orig)
    with open(os.path.join(outd, 'summary.txt'), 'w', encoding='utf-8') as f:
        for n, diff, res in summ:
            red = sorted(k for k, v in res.items() if v != 'Passed')
            f.write(f'== {n}\n')
            for d in diff: f.write(d + '\n')
            f.write(f'試験 {len(res)} 本・赤 {len(red)}\n')
            for k in red: f.write(f'  赤 {k}（{res[k]}）\n')
    print(open(os.path.join(outd, 'summary.txt'), encoding='utf-8').read())

main()
