# (1798) c237tb 突然変異の台本（c234sb/mut_sb.py の形）。使い捨ての木 D:/PoB_work/c237tb_work/mut（git worktree add --detach <今の木のコミット>）。
#   python -I -X utf8 mut_tb.py [none mu1 mu8 ...]  → D:/PoB_work/c237tb_work/mut_results.txt に 1 行ずつ足す。
import subprocess, sys, os, glob, xml.etree.ElementTree as ET
W = 'D:/PoB_work/c237tb_work'
T = W + '/mut'
ES = T + '/PriceOfBread.SimCore/EconomyStep.cs'
FILTER = 'FullyQualifiedName~StapleBudgetBindTests'
AF = 'double afford = (empty ? p.RemainingBudget - u : p.RemainingBudget) / buyerPrice;'
M = [
 ('none', []),
 ('mu1', [(AF, 'double afford = p.RemainingBudget / buyerPrice;', 1)]),
 # μ8：返り値 sum だけに、空の棚の財で旧の形の w（縛りなしの min(r, 予算÷買い値)）を足す（GoodDemand は今のまま＝POP ごとの門は通る）
 ('mu8', [('            sum += w;\n', '            sum += w + (empty ? Math.Min(r, p.RemainingBudget / buyerPrice) - w : 0);\n', 1)]),
]
only = sys.argv[1:] or [m[0] for m in M]
orig = open(ES, 'rb').read()
crlf = b'\r\n' in orig
out = open(W + '/mut_results.txt', 'a', encoding='utf-8', newline='\n')
NS = '{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}'
try:
    for name, reps in M:
        if name not in only:
            continue
        b = orig; bad = False
        for old, new, cnt in reps:
            if crlf: old, new = old.replace('\n', '\r\n'), new.replace('\n', '\r\n')
            o, nw = old.encode('utf-8'), new.encode('utf-8')
            c = b.count(o)
            if c != cnt:
                out.write(f'{name}\tCOUNT {c}≠{cnt}\t{old[:40]}\n'); out.flush(); bad = True; break
            b = b.replace(o, nw)
        if bad: continue
        open(ES, 'wb').write(b)
        rd = f'{W}/mut_trx/{name}'
        os.makedirs(rd, exist_ok=True)
        for f in glob.glob(rd + '/*.trx'): os.remove(f)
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
