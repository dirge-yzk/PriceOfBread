# (1780) c232fx 突然変異の台本（c228fq/mut_fq.py を写した・使い捨ての木 D:/PoB_work/c232fx_work/mut・名指した試験だけ・trx で赤と緑を読む）。
#   python -X utf8 -I mut_fx.py [名 ...]  → D:/PoB_work/c232fx_work/mut_results.txt に 1 行ずつ足す（名・回した数・赤の数・赤の試験）。
#   使い捨ての木は git worktree add --detach D:/PoB_work/c232fx_work/mut <両側の不動点を入れたコミット> で作る。
import subprocess, sys, os, glob, xml.etree.ElementTree as ET
W = 'D:/PoB_work/c232fx_work'
T = W + '/mut'
ES = T + '/PriceOfBread.SimCore/EconomyStep.cs'
FILTER = 'FullyQualifiedName~StapleTwoSidedTests|FullyQualifiedName~StapleSpreadTests|FullyQualifiedName~Dq1612FastPathTests|FullyQualifiedName~StapleTwoTierTests|FullyQualifiedName~EconomyTests.備蓄_主食が在庫切れの月はその予算が日用品へ流れない'
M = [
 ('none', []),
 # μ1：下の端を bp0 に戻す（縛る値を bp0 より下げない）→ G1・G2
 ('mu1', [('StapleFill2(region, sc, p, n, spr, costL);', 'StapleFill2(region, sc, Math.Max(p, bp0), n, spr, costL);', 1)]),
 # μ2：POP の切れ目 t_i を数えない（全ての POP を縛られない区間で解く）→ G2
 ('mu2', [('if (rTot * tMin - cAt < 0)', 'if (rTot * tMin - cAt < 0 && rTot < 0)', 1)]),
 # μ3：2 次式のもう一方の根（負の根）を取る → G2
 ('mu3', [('p = qb >= 0 ? (qb + sq > 0 ? 2 * qc / (qb + sq) : 0) : (sq - qb) / (2 * qa);', 'p = (-qb - sq) / (2 * qa);', 1)]),
 # μ4：終わりを計画が予算を超える側（根を挟む POP の区間の左の端）にする → G1・G2（B1・B5 も）
 ('mu4', [('StapleFill2(region, sc, p, n, spr, costL);', 'StapleFill2(region, sc, pl, n, spr, costL);', 1)]),
]
only = sys.argv[1:] or [m[0] for m in M]
orig = open(ES, 'rb').read()
out = open(W + '/' + os.environ.get('MUTOUT', 'mut_results.txt'), 'a', encoding='utf-8', newline='\n')
NS = '{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}'
try:
    for name, reps in M:
        if name not in only:
            continue
        b = orig
        bad = False
        for old, new, cnt in reps:
            o, nw = old.encode('utf-8'), new.encode('utf-8')
            c = b.count(o)
            if c != cnt:
                out.write(f'{name}\tCOUNT {c}≠{cnt}\t{old[:40]}\n'); out.flush(); bad = True; break
            b = b.replace(o, nw)
        if bad:
            continue
        open(ES, 'wb').write(b)
        rd = f'{W}/' + os.environ.get('MUTTRX', 'mut_trx') + f'/{name}'
        os.makedirs(rd, exist_ok=True)
        for f in glob.glob(rd + '/*.trx'):
            os.remove(f)
        r = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', W + '/mut_art',
                            '--filter', FILTER, '--logger', 'trx', '--results-directory', rd], capture_output=True, text=True, encoding='utf-8', errors='replace')
        trx = glob.glob(rd + '/*.trx')
        if not trx:
            out.write(f'{name}\tNO TRX rc={r.returncode}\t' + ' '.join(l for l in r.stdout.splitlines() if 'error' in l)[:400] + '\n'); out.flush(); continue
        res = [(u.get('testName'), u.get('outcome')) for u in ET.parse(trx[0]).getroot().iter(NS + 'UnitTestResult')]
        fail = sorted(n.split('.')[-1] for n, o in res if o != 'Passed')
        out.write(f'{name}\ttotal {len(res)}\tfailed {len(fail)}\t' + '｜'.join(f[:40] for f in fail) + '\n'); out.flush()
finally:
    open(ES, 'wb').write(orig)
    out.close()
print('MUTDONE')
