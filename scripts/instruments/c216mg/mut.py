# (1727) 線 c216mg の突然変異の台本（c208mr/mut.py の写し）：使い捨ての木（git worktree・detach）に変異を 1 つずつ当て、組んで
#   FactionMergeAbsorbTests（T1〜T10）を回し、試験ごとの赤と緑を表に書く。事前登録 measurements/m1727_20261209_prereg_mg.txt [4]。
# 呼び方：python -X utf8 -I mut.py <使い捨ての木> <artifacts> <trx の置き場> <出力の tsv> <印のファイル> [変異の名,...]
#   base は何も当てない（＝その木のまま）。試験は旗 1 と旗 0 を自分で置く＝木の旗の既定に依らない。終わったら印に rc=0 の 1 行を書く。
#   置き換えはバイトで読み書き（CR の数と BOM を保つ）・置き換え前の文字列がちょうど 1 回あることを確かめる（無ければ止める）。
import sys, os, subprocess
import xml.etree.ElementTree as ET

FAC = 'PriceOfBread.SimCore/Factions.cs'
INS = 'PriceOfBread.SimCore/Instruments/InstrumentsFacfloor2.cs'
MUT = {
    'mu1_noflag': [(FAC, 'bool absorb = c.FactionMergeAbsorb > 0;', 'bool absorb = false;')],
    'mu2_nocheck': [(FAC, 'if (HasMovementInRange(w, c, reg, bloc, ideo, seenKeys)) continue;', '{ }')],
    'mu3_keep': [(FAC, 'if (absorb) w.Factions.Remove(small); else small.Cohesion = 0;', 'small.Cohesion = 0;')],
    'mu4_nolog': [(FAC, 'if (spentAtHead is null || !spentAtHead.Contains(small)) w.LogAdd', 'if (false) w.LogAdd')],
    'mu5_nodist': [(FAC, 'if (!InMergeRange(f.Region, reg, c) || !w.Regions.Contains(f.Region)) continue;', 'if (!w.Regions.Contains(f.Region)) continue;')],
    'mu6_noideo': [(FAC, 'if (f.Bloc != bloc || f.Ideo != ideo) continue;', 'if (f.Bloc != bloc) continue;')],
    'mu7_insabs': [(INS, 'n++; break;', 'break;')],
    'mu8_insrepeat': [(INS, 'if (k >= 2) repeat++;', '')],
    # (1727) 腕の前の反証役の指摘 1 の直し（形の変え直し 1 回目）：見えない運動は束ねない・見えた側が大きい側
    'mu9_unseen': [(FAC, 'if (!seen.Contains((f.Region, f.Bloc, f.Ideo))) continue;', '')],
    'mu10_rank': [(FAC, 'var big = seenA != seenB ? (seenA ? a : b) : a.Size >= b.Size ? a : b;', 'var big = a.Size >= b.Size ? a : b;')],
}
FILTER = 'FullyQualifiedName~FactionMergeAbsorbTests'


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
        name = r.get('testName').split('.')[-1].split('_')[0]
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
