# (1769) c228fq 突然変異の台本（c218so/mut_so.py を写した・使い捨ての木 D:/PoB_work/c228fq_work/mut・名指した試験だけ・trx で赤と緑を読む）。
#   python -X utf8 -I mut_fq.py [名 ...]  → D:/PoB_work/c228fq_work/mut_results.txt に 1 行ずつ足す（名・回した数・赤の数・赤の試験）。
#   使い捨ての木は git worktree add --detach D:/PoB_work/c228fq_work/mut <(b′) を入れたコミット> で作る。
import subprocess, sys, os, glob, xml.etree.ElementTree as ET
W = 'D:/PoB_work/c228fq_work'
T = W + '/mut'
ES = T + '/PriceOfBread.SimCore/EconomyStep.cs'
FILTER = 'FullyQualifiedName~StapleSpreadTests|FullyQualifiedName~StapleTwoTierTests|FullyQualifiedName~EconomyTests.備蓄_主食が在庫切れの月はその予算が日用品へ流れない'
M = [
 ('none', []),
 # μ1：bp0 に戻す（(1735) の形＝不動点を解かない）→ B1
 ('mu1', [('if (!spr || !(rc > 0)) return;', 'if (spr || !spr) return;', 1)]),
 # μ2：籠の値（F2W の重み）でなく籠の最も高い財の買い値で縛る → B2（B1 も）
 ('mu2', [('if (!(pb > bp0)) return;', 'StapleFill2(region, sc, hi, n, spr, costL, out _); return;', 1)]),
 # μ3：予算の条件を外す（予算 0 の層も残りの必要の全量で分母に入る）→ T4
 ('mu3', [('region.Pops[i].RemainingBudget > 0 && p > 0 ? Math.Min(r, region.Pops[i].RemainingBudget / p) : 0;',
           'p > 0 ? (region.Pops[i].RemainingBudget > 0 ? Math.Min(r, region.Pops[i].RemainingBudget / p) : r) : 0;', 1)]),
 # μ4：二分の向きを逆にする（不動点でない端へ寄る）→ B1
 ('mu4', [('if (cm <= mid * rm) hi = mid; else lo = mid;', 'if (cm <= mid * rm) lo = mid; else hi = mid;', 1)]),
 # μ5（追記 3）：縛る値に届かない残り U の項を戻す（籠の値 p̄＝Σ F2W×買い値＝4b433e30c の形）→ B5
 ('mu5', [('double pb = c0 / rc;', 'double pb = 0; for (int j = 0; j < n; j++) pb += sc.F2W[j] * sc.F2Bp[sc.F2Order[j].Id];', 1),
          ('if (cm <= mid * rm) hi = mid; else lo = mid;', 'double pm = 0; for (int j = 0; j < n; j++) pm += sc.F2W[j] * sc.F2Bp[sc.F2Order[j].Id]; if (pm <= mid) hi = mid; else lo = mid;', 1)]),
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
