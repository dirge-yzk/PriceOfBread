# (1689) 線 c204sl の突然変異の台本（c203cl/mut.py の写し）：使い捨ての木（git worktree・detach）に変異を 1 つずつ当て、組んで ReturnedDominanceFullTests を回し、trx から試験ごとの赤と緑を表にする。
# 呼び方：python -X utf8 -I mut.py <使い捨ての木> <artifacts> <trx の置き場> <出力の tsv> <印のファイル> [変異の名,...]
#   木は旗の既定 1 のコミット（⑤ の後）を指す。base は何も当てない（＝その木のまま）。μ0 は旗の既定を 0 に戻す。終わったら印に rc=0 の 1 行を書く（waitmark が読む）。
#   置き換えはバイトで読み書き（CR の数と BOM を保つ）・置き換え前の文字列がちょうど 1 回あることを確かめる（無ければ止める）。
import sys, os, subprocess, re
import xml.etree.ElementTree as ET

COEF = 'PriceOfBread.SimCore/Coefficients.p08_audit_soldiers.cs'
MNS = 'PriceOfBread.SimCore/MultiNationSim.cs'
TER = 'PriceOfBread.SimCore/Territory.cs'
SET = 'if (!rebelWon && _coef.ReturnedDominanceFull > 0 && !(peaceful?.Contains(rebelP) ?? false)) rr.Dominance = 1.0;'
CEDED = 'case Rehoming.Ceded:\n                if (r.Tier != RegionTier.Colonial) r.Tier = RegionTier.Integrated;'
RETURNED = 'case Rehoming.Returned:\n                foreach (var p in r.Pops) p.CoreEthnicShare = new Share(1.0 - p.CoreEthnicShare.Value);'
MUT = {
    'mu0_flag0': [(COEF, 'public double ReturnedDominanceFull = 1.0;', 'public double ReturnedDominanceFull = 0.0;')],
    'mu1_noset': [(MNS, SET, ';')],
    'mu2_ceded': [(TER, CEDED, CEDED + ' r.Dominance = 1.0;')],
    'mu3_half': [(MNS, SET, SET.replace('rr.Dominance = 1.0;', 'rr.Dominance = 0.5;'))],
    'mu4_skipplayer': [(MNS, SET, SET.replace('!rebelWon &&', '!rebelWon && !(rebelP.IsPlayer || parentP.IsPlayer) &&'))],
    'mu5_peaceful0': [(MNS, SET, SET + ' else if (peaceful?.Contains(rebelP) ?? false) rr.Dominance = 0.0;')],
    'mu6_rebelwon': [(MNS, SET, SET.replace('!rebelWon && ', ''))],
    'mu7_inrehome': [(MNS, SET, ';'), (TER, RETURNED, RETURNED + ' r.Dominance = 1.0;')],
}


def sh(args, cwd=None, log=None):
    with open(log, 'ab') if log else open(os.devnull, 'wb') as f:
        return subprocess.run(args, cwd=cwd, stdout=f, stderr=subprocess.STDOUT).returncode


def apply(tree, reps):
    for rel, a, b in reps:
        p = os.path.join(tree, rel)
        raw = open(p, 'rb').read()
        crlf = b'\r\n' in raw
        A, B = a.encode('utf-8'), b.encode('utf-8')
        if crlf: A, B = A.replace(b'\n', b'\r\n'), B.replace(b'\n', b'\r\n')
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
            '--filter', 'FullyQualifiedName~ReturnedDominanceFullTests|FullyQualifiedName~FlagLifeTableTests', '--logger', f'trx;LogFileName={nm}.trx', '--results-directory', trxdir], cwd=tree, log=log)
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
