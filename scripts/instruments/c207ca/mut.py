# (1701) 線 c207ca の突然変異の台本（c206gt/mut.py の写し）：使い捨ての木（git worktree・detach）に変異を 1 つずつ当て、組んで InvadeSparesAllyTests・WarInstrumentTests・FlagLifeTableTests を回し、
#   試験ごとの赤と緑を表に書く。事前登録 measurements/m1701_20261208_prereg_ca.txt [4]。
# 呼び方：python -X utf8 -I mut.py <使い捨ての木> <artifacts> <trx の置き場> <出力の tsv> <印のファイル> [変異の名,...]
#   木は旗の既定 1 のコミットを指す。base は何も当てない（＝その木のまま）。μ0 は旗の既定を 0 に戻す。終わったら印に rc=0 の 1 行を書く。
#   置き換えはバイトで読み書き（CR の数と BOM を保つ）・置き換え前の文字列がちょうど 1 回あることを確かめる（無ければ止める）。
import sys, os, subprocess
import xml.etree.ElementTree as ET

COEF = 'PriceOfBread.SimCore/Coefficients.p05_port_insurance.cs'
WORLD = 'PriceOfBread.SimCore/World.cs'
INSW = 'PriceOfBread.SimCore/Instruments/InstrumentsWar.cs'
GATE = 'if (Coef.InvadeSparesAlly > 0 && Diplomacy.HasAlliance(SelfPower, target)) { reason = "同盟国"; return false; }'
MUT = {
    'mu0_flag0': [(COEF, 'public double InvadeSparesAlly = 1;', 'public double InvadeSparesAlly = 0;')],
    'mu1_nogate': [(WORLD, GATE, '')],
    'mu2_aionly': [(WORLD, 'if (Coef.InvadeSparesAlly > 0 && Diplomacy.HasAlliance', 'if (Coef.InvadeSparesAlly > 0 && !SelfPower.IsPlayer && Diplomacy.HasAlliance')],
    'mu3_suzerain': [(WORLD, 'Diplomacy.HasAlliance(SelfPower, target)) { reason = "同盟国"', 'Diplomacy.Suzerain(target) == SelfPower) { reason = "同盟国"')],
    'mu4_noshadow': [(INSW, '        if (!skipAlly && gw.Coef.InvadeSparesAlly > 0 && d.HasAlliance(self, t)) return 5;\n', '')],
    'mu5_reason': [(WORLD, '{ reason = "同盟国"; return false; }', '{ reason = "同盟中"; return false; }')],
}
FILTER = 'FullyQualifiedName~InvadeSparesAllyTests|FullyQualifiedName~WarInstrumentTests|FullyQualifiedName~FlagLifeTableTests'


def sh(args, cwd=None, log=None):
    with open(log, 'ab') if log else open(os.devnull, 'wb') as f:
        return subprocess.run(args, cwd=cwd, stdout=f, stderr=subprocess.STDOUT).returncode


def apply(tree, reps):
    for rel, a, b in reps:
        p = os.path.join(tree, rel)
        raw = open(p, 'rb').read()
        A, B = a.encode('utf-8'), b.encode('utf-8')
        n = raw.count(A)
        if n != 1:
            raise SystemExit(f'置き換え前の文字列が {n} 回（1 回でない）：{rel}：{a[:60]}')
        open(p, 'wb').write(raw.replace(A, B))


def outcomes(trx):
    root = ET.parse(trx).getroot()
    res = {}
    for r in root.iter('{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}UnitTestResult'):
        name = r.get('testName').split('.')[-1]
        res[name] = '緑' if r.get('outcome') == 'Passed' else '赤'
    return res


def main():
    tree, art, trxdir, out, mark = sys.argv[1:6]
    names = sys.argv[6].split(',') if len(sys.argv) > 6 else list(MUT)
    os.makedirs(trxdir, exist_ok=True)
    rows = []
    for nm in ['base'] + names:
        log = os.path.join(trxdir, nm + '.log')
        if os.path.exists(log): os.remove(log)
        sh(['git', 'checkout', '--', '.'], cwd=tree, log=log)
        if nm != 'base': apply(tree, MUT[nm])
        rc = sh(['dotnet', 'build', 'PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], cwd=tree, log=log)
        if rc != 0:
            rows.append((nm, {'build': f'失敗 rc={rc}'})); continue
        trx = os.path.join(trxdir, nm + '.trx')
        if os.path.exists(trx): os.remove(trx)
        sh(['dotnet', 'test', 'PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '--artifacts-path', art, '--no-build',
            '--filter', FILTER, '--logger', f'trx;LogFileName={nm}.trx', '--results-directory', trxdir], cwd=tree, log=log)
        rows.append((nm, outcomes(trx) if os.path.exists(trx) else {'trx': 'なし'}))
    sh(['git', 'checkout', '--', '.'], cwd=tree)
    keys = sorted({k for _, d in rows for k in d})
    with open(out, 'wb') as f:
        f.write(('変異\t' + '\t'.join(keys) + '\n').encode('utf-8'))
        for nm, d in rows:
            f.write((nm + '\t' + '\t'.join(d.get(k, '-') for k in keys) + '\n').encode('utf-8'))
    with open(mark, 'wb') as f: f.write(f'rc=0 mut {len(rows)}\n'.encode('utf-8'))
    print('MUTDONE', out)


if __name__ == '__main__':
    main()
