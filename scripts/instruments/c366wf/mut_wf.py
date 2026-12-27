# (2336) c366wf の突然変異（当て直しで回し直す 4 本＋対照・事前登録 m2336_20261227_prereg_wf.txt の [4]）。使い捨ての写し（git archive で出した木）の本体を 1 つずつ壊し、給付の組だけを回す。
#   python -I -X utf8 mut_wf.py <使い捨ての写し> <写しの元のコミット> <出力>
import re, subprocess, sys
W, HEAD, OUT = sys.argv[1].rstrip('/') + '/', sys.argv[2], sys.argv[3]; S = 'PriceOfBread.SimCore/'; F, Z = S + 'Fiscal.cs', S + 'Simulation.cs'
PAY = '        Fiscal.PayRelief(World, relief, payRate);'
M = [('m0 壊さない', []),
     ('m1 届きを掛けない', [(F, 'double wel = ReliefOf(bill[k], held, kept, x1) * reach;', 'double wel = ReliefOf(bill[k], held, kept, x1);'), (F, 'double all = ReliefOf(bill[k], held, kept, x2) * reach;', 'double all = ReliefOf(bill[k], held, kept, x2);')]),
     ('m2 C−S を C に替える', [(F, 'alone * Math.Max(0, bill - kept)), bill - held);', 'alone * Math.Max(0, bill - kept)), bill);')]),
     ('m3 払いを州の環の後へ', [(Z, PAY, '//' + PAY), (Z, '        Fiscal.Step(World, World.Coef, spare', PAY + '\n        Fiscal.Step(World, World.Coef, spare')]),
     ('m4 助走の条件を外す', [(F, 'if (!w.FiscalEnabled || w.WarmupFrozen || ReliefOffForTest) return plan;', 'if (!w.FiscalEnabled || ReliefOffForTest) return plan;')])]
FLT = '|'.join('FullyQualifiedName~' + c for c in ('WelfareNeed', 'WelfareSeam', 'FoodCostSplit', 'FiscalClaimSingleSource', 'ReliefInstrument'))
rows = [f'写しの元 {HEAD}・組 WelfareNeedTests・WelfareNeedBehaviorTests・WelfareSeamTests・FoodCostSplitTests・FiscalClaimSingleSourceTests・ReliefInstrumentTests']
for name, eds in M:
    orig = {}
    try:
        for f, a, b in eds:
            s = open(W + f, encoding='utf-8', newline='').read(); orig.setdefault(f, s)
            assert s.count(a) == 1, (name, f, s.count(a)); open(W + f, 'w', encoding='utf-8', newline='').write(s.replace(a, b))
        q = subprocess.run(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '-v:q', '-nologo', '--disable-build-servers', '-clp:ErrorsOnly'], cwd=W, capture_output=True)
        r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--no-build', '--filter', FLT, '-nologo', '--logger', 'console;verbosity=normal'], cwd=W, capture_output=True) if q.returncode == 0 else None
    finally:
        for f, s in orig.items(): open(W + f, 'w', encoding='utf-8', newline='').write(s)
    if r is None: rows.append(f'{name}｜組み立てで止まる ' + q.stdout.decode('utf-8', 'replace')[-300:])
    else:
        t = r.stdout.decode('utf-8', 'replace'); bad = sorted(set(re.findall(r'^\s*失敗 PriceOfBread\.Tests\.(.*?) \[', t, re.M))); n = re.search(r'テストの合計数: (\d+)', t)
        rows.append(f'{name}｜回した {n[1] if n else "読めない"}・赤 {len(bad)}・終わりの符号 {r.returncode}' + ''.join('\n    ' + x for x in bad))
    open(OUT, 'w', encoding='utf-8', newline='\n').write('\n'.join(rows) + '\n'); print(rows[-1], flush=True)
