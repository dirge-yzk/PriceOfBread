# (1634) c191fd 突然変異：使い捨ての木（git worktree・detached）の SelfPlay.cs と InstrumentsAiBuild.cs に 1 つずつ変えを当て、ビルドして門の試験を回し、trx から名ごとの合否を集める（c190gd の mut.py を写して 2 ファイルへ）。
# 使い方: python -I -X utf8 mut.py <使い捨ての木> <成果物の道> <出力フォルダ> [μ名 ...]
#   木は呼び手が `git worktree add --detach <木> <コミット>` で作る。各 μ の後に World.cs を元のバイトへ戻す。
import os, subprocess, sys, re, shutil
import xml.etree.ElementTree as ET

SP = 'PriceOfBread.SimCore/SelfPlay.cs'
IA = 'PriceOfBread.SimCore/Instruments/InstrumentsAiBuild.cs'
MUT = {
    'mu1': [(SP, b'if (!perGood) continue;', b'continue;', 1)],   # いつも州丸ごと除外（今の形へ戻す）
    'mu2': [(SP, b'            if (Blocked(cri, gid)) return;\n', b'', 1)],   # 待ちの財を外さない
    'mu3': [(SP, b'monthlyBuild += e0 > 0 ? e0 : 0;', b'monthlyBuild += 0;', 1)],   # 待ちの e0 の予約を外す
    'mu4': [(SP, b'bool perGood = w.Coef.SlotWear > 0;', b'bool perGood = !(w.Coef.SlotWear > 0);', 1)],   # 旗の分岐を逆に
    'mu5': [(IA, b'if (pendingRegion && newGid >= 0) { a.PendPick++;', b'if (pendingRegion && newGid >= 0) {', 1)],   # 計器の選びを数えない
}
FILTER = 'FullyQualifiedName~StatePendingBuildTests|FullyQualifiedName~StateSeatGapTests|FullyQualifiedName~BuildSeesVacancyTests|FullyQualifiedName~InstrumentsViTests'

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
    origs = {f: open(os.path.join(tree, f), 'rb').read() for f in (SP, IA)}
    summ = []
    for n in ['base'] + names:
        bs = dict(origs)
        diff = []
        for fp, o, nw, cnt in MUT.get(n, []):
            assert bs[fp].count(o) == cnt, (n, o)
            bs[fp] = bs[fp].replace(o, nw)
            diff.append(f'{fp}\n- {o.decode().rstrip()}\n+ {nw.decode().rstrip()}（{cnt} か所）')
        for fp, b in bs.items(): open(os.path.join(tree, fp), 'wb').write(b)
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
            for fp, b in origs.items(): open(os.path.join(tree, fp), 'wb').write(b)
    with open(os.path.join(outd, 'summary.txt'), 'w', encoding='utf-8') as f:
        for n, diff, res in summ:
            red = sorted(k for k, v in res.items() if v != 'Passed')
            f.write(f'== {n}\n')
            for d in diff: f.write(d + '\n')
            f.write(f'試験 {len(res)} 本・赤 {len(red)}\n')
            for k in red: f.write(f'  赤 {k}（{res[k]}）\n')
    print(open(os.path.join(outd, 'summary.txt'), encoding='utf-8').read())

main()
