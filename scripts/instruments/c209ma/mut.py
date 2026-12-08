# (1708) 線 c209ma の突然変異の台本（c207ca/mut.py の写し）：使い捨ての木（git worktree・detach）に変異を 1 つずつ当て、組んで
#   MediationSparesAllyTests・HyenaBranchTests・FlagLifeTableTests を回し、試験ごとの赤と緑を表に書く。事前登録 measurements/m1708_20261208_prereg_ma.txt [4]。
# 呼び方：python -X utf8 -I mut.py <使い捨ての木> <artifacts> <trx の置き場> <出力の tsv> <印のファイル> [変異の名,...]
#   木は旗の既定 1 のコミットを指す。base は何も当てない（＝その木のまま）。μ0 は旗の既定を 0 に戻す。終わったら印に rc=0 の 1 行を書く。
#   置き換えはバイトで読み書き（CR の数と BOM を保つ）・置き換え前の文字列がちょうど 1 回あることを確かめる（無ければ止める）。
#   変異ごとに置き換えた後のファイルの更新時刻を今にそろえる（組み立ての取りこぼしを防ぐ）。
import sys, os, subprocess
import xml.etree.ElementTree as ET

COEF = 'PriceOfBread.SimCore/Coefficients.p05_port_insurance.cs'
DIP = 'PriceOfBread.SimCore/Diplomacy.cs'
INSD = 'PriceOfBread.SimCore/Instruments/InstrumentsDipcool.cs'
GATE = 'if (!AtWar(greatPower, refuser) && !(c.MediationSparesAlly > 0 && HasAlliance(greatPower, refuser)))'
TENS = 'AddTension(greatPower, refuser, c.InterventionRivalTension, TensionReason.Mediation);'
MUT = {
    'mu0_flag0': [(COEF, 'public double MediationSparesAlly = 1;', 'public double MediationSparesAlly = 0;')],
    'mu1_noally': [(DIP, GATE, 'if (!AtWar(greatPower, refuser))')],
    'mu2_reverse': [(DIP, '!(c.MediationSparesAlly > 0 && HasAlliance(greatPower, refuser))', '!(c.MediationSparesAlly > 0 && !HasAlliance(greatPower, refuser))')],
    'mu3_otherside': [(DIP, '!(c.MediationSparesAlly > 0 && HasAlliance(greatPower, refuser))', '!(c.MediationSparesAlly > 0 && HasAlliance(greatPower, refuser == war.A ? war.B : war.A))')],
    'mu4_skiptension': [(DIP, TENS, 'if (!(c.MediationSparesAlly > 0 && HasAlliance(greatPower, refuser))) ' + TENS)],
    'mu5_noflag': [(DIP, '!(c.MediationSparesAlly > 0 && HasAlliance(greatPower, refuser))', '!(HasAlliance(greatPower, refuser))')],
    'mu7_nofirst': [(INSD, 'if (sk.MedSeen.Add((war, g, refuser))) a.MedAllyFirst++;', 'a.MedAllyFirst++;')],
    'mu6_insnowar': [(INSD, '        foreach (var w in d.Wars) if ((w.A == g && w.B == refuser) || (w.A == refuser && w.B == g)) return;\n', '')],
}
FILTER = 'FullyQualifiedName~MediationSparesAllyTests|FullyQualifiedName~HyenaBranchTests|FullyQualifiedName~FlagLifeTableTests'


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
        os.utime(p, None)


def touch_all(tree):
    for rel in {r for reps in MUT.values() for r, _, _ in reps}:
        os.utime(os.path.join(tree, rel), None)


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
        touch_all(tree)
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
