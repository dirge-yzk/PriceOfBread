# (1714) c211f2 突然変異の台本（使い捨ての木 D:/PoB_work/c211f2_work/mut・名指した試験だけ・trx で赤と緑を読む）
import subprocess, sys, os, re, glob, xml.etree.ElementTree as ET
T = 'D:/PoB_work/c211f2_work/mut'
ES = T + '/PriceOfBread.SimCore/EconomyStep.cs'
FILTER = ('FullyQualifiedName~StapleTwoTierTests|FullyQualifiedName~FoodLedgerTests|FullyQualifiedName~NutritionTests'
          '|FullyQualifiedName~EconomyTests.階層3分割|FullyQualifiedName~EconomyTests.備蓄_|FullyQualifiedName~SmallFixes471Tests.月初の床')
M = [
 ('none', None, None),
 ('mu1', '        return n;\n    }\n\n    /// <summary>(1714) 食の 2 段の段 1 の 2 回目', '        return 0;\n    }\n\n    /// <summary>(1714) 食の 2 段の段 1 の 2 回目'),
 ('mu2', '            sc.F2Lam[i] = !open || !(cPref > cMin) ? 1.0 : Math.Clamp((b - cMin) / (cPref - cMin), 0.0, 1.0);', '            sc.F2Lam[i] = 1.0;'),
 ('mu3', '            double b = p.RemainingBudget, cMin = mNeed * pMin;', '            double b = p.RemainingBudget, cMin = cPref;'),
 ('mu4', '(!f2 || !staple || (p2 && coi == f2S + f2N - 1))', '(!f2 || !staple || !p2 || coi == f2S + f2N - 1)'),
 ('mu5', '            m.LastDemand = p2 ? m.LastDemand + totalDemand : totalDemand;', '            m.LastDemand = p2 ? m.LastDemand : totalDemand;'),
 ('mu6a', 'bool f2 = coef.StapleTwoTier > 0;', 'bool f2 = true;'),
 ('mu6b', 'bool f2 = coef.StapleTwoTier > 0;', 'bool f2 = false;'),
]
only = sys.argv[1:] or [m[0] for m in M]
orig = open(ES, 'rb').read()
out = open('D:/PoB_work/c211f2_work/mut_results.txt', 'a', encoding='utf-8')
try:
    for name, old, new in M:
        if name not in only: continue
        b = orig
        if old is not None:
            o, nw = old.encode('utf-8'), new.encode('utf-8')
            c = b.count(o)
            if c != 1: out.write(f'{name}\tCOUNT {c}\n'); out.flush(); continue
            b = b.replace(o, nw)
        open(ES, 'wb').write(b)
        rd = f'D:/PoB_work/c211f2_work/mut_trx/{name}'
        os.makedirs(rd, exist_ok=True)
        for f in glob.glob(rd + '/*.trx'): os.remove(f)
        r = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', 'D:/PoB_work/c211f2_work/mut_art',
                            '--filter', FILTER, '--logger', 'trx', '--results-directory', rd], capture_output=True, text=True, encoding='utf-8', errors='replace')
        trx = glob.glob(rd + '/*.trx')
        if not trx:
            out.write(f'{name}\tNO TRX rc={r.returncode}\t' + ' '.join(l for l in r.stdout.splitlines() if 'error' in l)[:400] + '\n'); out.flush(); continue
        ns = {'t': 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010'}
        root = ET.parse(trx[0]).getroot()
        res = [(u.get('testName'), u.get('outcome')) for u in root.iter('{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}UnitTestResult')]
        fail = sorted(n.split('.')[-1] if '(' not in n else n for n, o in res if o != 'Passed')
        out.write(f'{name}\ttotal {len(res)}\tfailed {len(fail)}\t' + '｜'.join(f[:60] for f in fail) + '\n'); out.flush()
finally:
    open(ES, 'wb').write(orig)
    out.close()
print('MUTDONE')
