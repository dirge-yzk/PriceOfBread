# (1785) c234sb 突然変異の台本（c232fx/mut_fx.py を写した・使い捨ての木 D:/PoB_work/c234sb_work/mut・名指した試験だけ・trx で赤と緑を読む）。
#   python -X utf8 -I mut_sb.py [名 ...]  → D:/PoB_work/c234sb_work/mut_results.txt に 1 行ずつ足す（名・回した数・赤の数・赤の試験）。
#   使い捨ての木は git worktree add --detach D:/PoB_work/c234sb_work/mut <予算の縛りを入れたコミット> で作る。
import subprocess, sys, os, glob, xml.etree.ElementTree as ET
W = 'D:/PoB_work/c234sb_work'
T = W + '/mut'
ES = T + '/PriceOfBread.SimCore/EconomyStep.cs'
FILTER = 'FullyQualifiedName~StapleBudgetBindTests|FullyQualifiedName~StapleTwoSidedTests|FullyQualifiedName~StapleSpreadTests|FullyQualifiedName~StapleTwoTierTests'
AF = 'double afford = (empty ? p.RemainingBudget - u : p.RemainingBudget) / buyerPrice;'
M = [
 ('none', []),
 # μ1：旧の afford に戻す（積みを引かない）→ G1（G3 も）
 ('mu1', [(AF, 'double afford = p.RemainingBudget / buyerPrice;', 1)]),
 # μ2：作業欄を j＝0 で 0 に戻さない（前の州×月の積みを持ち越す）→ G3
 ('mu2', [('double u = j == 0 ? 0 : sc.F2U[i]', 'double u = sc.F2U[i]', 1)]),
 # μ3：引く金額を買い値でなく売り値（市場の値）で数える → G1
 ('mu3', [('sc.F2Wp[i] * rr) * bq;', 'sc.F2Wp[i] * rr) * region.Markets[sc.F2Order[j - 1].Id].Price;', 1)]),
 # μ5：積みを在庫のある財にも効かせる（追記 1 の前の形）→ G4 (c)（StapleSpreadTests の B1・B5 も）
 ('mu5', [('bool empty = stk && !(s2 > 0);', 'bool empty = stk;', 1)]),
 # μ6（追記 2）：配り率を無視して払った分まで積む → G4 (d)
 ('mu6', [('(sc.F2Wp[i] - sc.F2Wp[i] * rr) * bq;', 'sc.F2Wp[i] * bq;', 1)]),
 # μ7（追記 2）：在庫のある財（配り率＞0）の払われなかった分を積みに足さない → G4 (d)
 ('mu7', [('(sc.F2Wp[i] - sc.F2Wp[i] * rr) * bq;', '(rr > 0 ? 0 : sc.F2Wp[i]) * bq;', 1)]),
 # μ4：積みを予算でなく記す量の側から引く（縛られない POP にも効く）→ G2
 ('mu4', [(AF, 'double afford = p.RemainingBudget / buyerPrice;', 1),
          ('w = afford > 0 ? Math.Min(stk ? Math.Min(sc.F2Q[i] * sc.F2W[j], r) : r, afford) : 0;', 'w = afford > 0 ? Math.Max(0, Math.Min(stk ? Math.Min(sc.F2Q[i] * sc.F2W[j], r) : r, afford) - u / buyerPrice) : 0;', 1)]),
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
