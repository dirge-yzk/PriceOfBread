# (1685) 線 c203cl の突然変異の台本：使い捨ての木（git worktree・detach）に変異を 1 つずつ当て、組んで CollapseLoserFullWearyTests を回し、trx から試験ごとの赤と緑を表にする。
# 呼び方：python -X utf8 -I mut.py <使い捨ての木> <artifacts> <trx の置き場> <出力の tsv> [変異の名,...]
#   木は旗の既定 1 のコミット（⑤ の後）を指す。base は何も当てない（＝その木のまま）。μ0 は旗の既定を 0 に戻す。
#   置き換えはバイトで読み書き（CR の数と BOM を保つ）・置き換え前の文字列がちょうど 1 回あることを確かめる（無ければ止める）。
import sys, os, subprocess, re
import xml.etree.ElementTree as ET

COEF = 'PriceOfBread.SimCore/Coefficients.p04_trade.cs'
DIP = 'PriceOfBread.SimCore/Diplomacy.cs'
ADD = 'if (c.CollapseLoserFullWeary > 0 && collapseLoser is not null && !noContactBlank && war.CivilWarParent is null) (fullWeary ??= []).Add(collapseLoser);'
BASE = []
MUT = {
    'mu0_flag0': [(COEF, 'public double CollapseLoserFullWeary = 1.0;', 'public double CollapseLoserFullWeary = 0.0;')],
    'mu1_noset': [(DIP, 'if (fullWeary is not null) foreach (var fw in fullWeary) fw.WarExhaustion = 1.0;', ';')],
    'mu2_winner': [(DIP, 'collapseLoser = aLoses ? war.A : war.B;', 'collapseLoser = aLoses ? war.B : war.A;')],
    'mu3_skipbundle': [(DIP, ADD, 'bool m3 = c.CollapseLoserFullWeary > 0 && collapseLoser is not null && !noContactBlank && war.CivilWarParent is null;'),
                       (DIP, 'else ConcludeWar(c, war, i, null, 1.0);', 'else { if (m3) (fullWeary ??= []).Add(collapseLoser!); ConcludeWar(c, war, i, null, 1.0); }')],
    'mu4_anypeace': [(DIP, ADD, 'collapseLoser ??= war.Score > 0 ? war.B : war.Score < 0 ? war.A : null; ' + ADD)],
    'mu5_noblank': [(DIP, ADD, ADD.replace(' && !noContactBlank', ''))],
}


def sh(args, cwd=None, log=None):
    with open(log, 'ab') if log else open(os.devnull, 'wb') as f:
        return subprocess.run(args, cwd=cwd, stdout=f, stderr=subprocess.STDOUT).returncode


def apply(tree, reps):
    for rel, a, b in reps:
        p = os.path.join(tree, rel)
        raw = open(p, 'rb').read()
        n = raw.count(a.encode('utf-8'))
        if n != 1:
            raise SystemExit(f'置き換え前の文字列が {n} 回（1 回でない）：{rel}：{a[:60]}')
        open(p, 'wb').write(raw.replace(a.encode('utf-8'), b.encode('utf-8')))


def outcomes(trx):
    ns = {'t': 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010'}
    root = ET.parse(trx).getroot()
    res = {}
    for r in root.iter('{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}UnitTestResult'):
        name = r.get('testName').split('.')[-1]
        name = re.sub(r'^CollapseLoserFullWearyTests\.', '', name)
        res[name] = '緑' if r.get('outcome') == 'Passed' else '赤'
    return res


def main():
    tree, art, trxdir, out = sys.argv[1:5]
    names = sys.argv[5].split(',') if len(sys.argv) > 5 else list(MUT)
    os.makedirs(trxdir, exist_ok=True)
    rows = []
    for nm in ['base'] + names:
        log = os.path.join(trxdir, nm + '.log')
        if os.path.exists(log): os.remove(log)
        sh(['git', 'checkout', '--', '.'], cwd=tree, log=log)
        apply(tree, BASE)
        if nm != 'base': apply(tree, MUT[nm])
        rc = sh(['dotnet', 'build', 'PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], cwd=tree, log=log)
        if rc != 0:
            rows.append((nm, {'build': f'失敗 rc={rc}'})); continue
        trx = os.path.join(trxdir, nm + '.trx')
        if os.path.exists(trx): os.remove(trx)
        sh(['dotnet', 'test', 'PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '--artifacts-path', art, '--no-build',
            '--filter', 'FullyQualifiedName~CollapseLoserFullWearyTests', '--logger', f'trx;LogFileName={nm}.trx', '--results-directory', trxdir], cwd=tree, log=log)
        rows.append((nm, outcomes(trx) if os.path.exists(trx) else {'trx': 'なし'}))
    sh(['git', 'checkout', '--', '.'], cwd=tree)
    keys = sorted({k for _, d in rows for k in d})
    with open(out, 'wb') as f:
        f.write(('変異\t' + '\t'.join(keys) + '\n').encode('utf-8'))
        for nm, d in rows:
            f.write((nm + '\t' + '\t'.join(d.get(k, '-') for k in keys) + '\n').encode('utf-8'))
    print('MUTDONE', out)


if __name__ == '__main__':
    main()
