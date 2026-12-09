# (1734) c218so 突然変異の台本（使い捨ての木 D:/PoB_work/c218so_work/mut・名指した試験だけ・trx で赤と緑を読む）。(1723) の c213fb/mut_fb2.py を写した。
#   python -X utf8 -I mut_so.py [名 ...]  → D:/PoB_work/c218so_work/mut_results.txt に 1 行ずつ足す（名・回した数・赤の数・赤の試験）。
#   使い捨ての木は git worktree add --detach D:/PoB_work/c218so_work/mut <旗の既定を 1 にして番人を書き換えた後のコミット> で作る。
import subprocess, sys, os, glob, xml.etree.ElementTree as ET
W = 'D:/PoB_work/c218so_work'
T = W + '/mut'
ES = T + '/PriceOfBread.SimCore/EconomyStep.cs'
FILTER = 'FullyQualifiedName~StapleSpreadTests|FullyQualifiedName~StapleTwoTierTests|FullyQualifiedName~EconomyTests.備蓄_主食が在庫切れの月はその予算が日用品へ流れない'
M = [
 ('none', []),
 # μ1：旗の読みを外す（常に旧の形）→ T1・T2・T4・T6・T10・T10b・T12
 ('mu1', [('bool spr = stk && coef.StapleTwoTierSpread > 0;', 'bool spr = false;', 1),
          ('bool spr = coef.StapleTwoTierSpread > 0;   // (1734)', 'bool spr = false;   // (1734)', 1)]),
 # μ2：最も安い 1 財に戻す（F2W[0]＝1・届かない残りの配りを外す・予算の条件は残す）→ T1・T2・T6・T10・T10b・T12
 ('mu2', [('sc.F2W[j] = !(rc > 0) ? 0 : j == 0 && !spr ? 1 : q / rc;', 'sc.F2W[j] = !(rc > 0) ? 0 : j == 0 ? 1 : q / rc;', 1),
          ('if (spr && rc > 0 && rest > 0)', 'if (false && spr && rc > 0 && rest > 0)', 1)]),
 # μ3：重みの正規化を外す（÷ΣF2Mn を外す）→ T2・T6・T10・T12
 ('mu3', [('sc.F2W[j] += rest * (sc.F2Mn[sc.F2Order[j].Id] / mn) / rc;', 'sc.F2W[j] += rest * sc.F2Mn[sc.F2Order[j].Id] / rc;', 1)]),
 # μ4（追記 2 で改めた）：予算の縛りを全て外す（F2Q＝残りの必要の全量）→ T4・T4b・U2
 ('mu4', [('region.Pops[i].RemainingBudget > 0 && bp0 > 0 ? Math.Min(r, region.Pops[i].RemainingBudget / bp0) : 0;', 'r;', 1)]),
 # μ5：留めを外す（最後の財の届かなかった残りを 0）→ T3・U1・U4・U5・EconomyTests 備蓄
 ('mu5', [('double unfilled = f2Stk && p2 ? scratch.F2R[fdI] - qty : p.GoodDemand - qty;', 'double unfilled = f2Stk && p2 ? 0 : p.GoodDemand - qty;', 1)]),
 # μ6（追記 1）：λ の安い食の費用の単価を詰めた量でなく必要の和で割る（(1718) の mu5）→ T14（1 回目の需要の口へ替えた後も λ の番人であること）
 ('mu6', [('return filled > 0 ? cost / filled : 0;', 'return filled > 0 ? cost / need : 0;', 1)]),
 # μ7（追記 1）：1 回目の需要の口を外す（計器へ渡さない）→ T14
 ('mu7', [('f2 ? scratch.F2Sold2 : null, f2 ? scratch.F2CoreDem1 : null); }', 'f2 ? scratch.F2Sold2 : null, null); }', 1)]),
 # μ8（追記 2）：前半の形に戻す（予算＞0 なら残りの必要の全量・予算 0 の段差）→ T4b
 ('mu8', [('Math.Min(r, region.Pops[i].RemainingBudget / bp0)', 'r', 1)]),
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
