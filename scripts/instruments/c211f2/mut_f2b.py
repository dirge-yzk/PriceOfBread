# (1714) c211f2 突然変異の台本 その 2（追記 3 の計器の列と、書き換えた窃盗の計器の試験）。使い捨ての木 D:/PoB_work/c211f2_work/mut2（git archive で作る）・名指した試験だけ・trx で赤と緑を読む。
# 使い方: python -X utf8 -I mut_f2b.py [変異の名...]   結果は D:/PoB_work/c211f2_work/mut2_results.txt（1 行＝変異）
import subprocess, sys, os, glob, xml.etree.ElementTree as ET
T = 'D:/PoB_work/c211f2_work/mut2'
F2 = T + '/PriceOfBread.SimCore/Instruments/InstrumentsF2.cs'
IN = T + '/PriceOfBread.SimCore/Instruments/Instruments.cs'
TT = T + '/PriceOfBread.Tests/InstrumentsTests.cs'
FILTER = ('FullyQualifiedName~StapleTwoTierTests.T8_|FullyQualifiedName~StapleTwoTierTests.T4a_'
          '|FullyQualifiedName~InstrumentsTests.州ごとの窃盗の列は貯蓄の書き手の台帳の窃盗の受け取りと国ごとに合う')
M = [
 ('none', None, None, None),
 # 計器の列：予算≧安い食の費用の不足を積まない → T8 が赤
 ('muF1', F2, '            if (match && a.AboveMin[i]) a.UnmetAboveMin += u;', '            if (match && a.AboveMin[i]) a.UnmetAboveMin += 0;'),
 # 計器の列：州×月を数えない → T4a が赤
 ('muF2', F2, '        if (pv.Has) { a.RegionMonths += 1; if (cheap != pv.Cheapest) a.CheapSwitches += 1; }', '        if (pv.Has) { if (cheap != pv.Cheapest) a.CheapSwitches += 1; }'),
 # 書き換えた窃盗の試験の新しい行：受け手の所得の和を NaN にする → 窃盗の試験が赤（有限の Assert）
 ('muT1', IN, '        f.TheftRecipientsEarnedSum += e;', '        f.TheftRecipientsEarnedSum += double.NaN;'),
 # 書き換えを外す（元の Assert へ戻す）→ 旗 1 で窃盗の試験が赤
 ('muT2', TT, '                Assert.True(pool >= 0 && earned >= 0, "負の量");', '                Assert.True(pool >= 0 && rec >= 0 && earned >= 0, "負の量");'),
]
only = sys.argv[1:] or [m[0] for m in M]
out = open('D:/PoB_work/c211f2_work/mut2_results.txt', 'a', encoding='utf-8')
for name, path, old, new in M:
    if name not in only: continue
    orig = open(path, 'rb').read() if path else None
    try:
        if old is not None:
            o, nw = old.encode('utf-8'), new.encode('utf-8')
            c = orig.count(o)
            if c != 1: out.write(f'{name}\tCOUNT {c}\n'); out.flush(); continue
            open(path, 'wb').write(orig.replace(o, nw))
        rd = f'D:/PoB_work/c211f2_work/mut2_trx/{name}'
        os.makedirs(rd, exist_ok=True)
        for f in glob.glob(rd + '/*.trx'): os.remove(f)
        r = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', 'D:/PoB_work/c211f2_work/mut2_art',
                            '--filter', FILTER, '--logger', 'trx', '--results-directory', rd], capture_output=True, text=True, encoding='utf-8', errors='replace')
        trx = glob.glob(rd + '/*.trx')
        if not trx:
            out.write(f'{name}\tNO TRX rc={r.returncode}\t' + ' '.join(l for l in r.stdout.splitlines() if 'error' in l)[:400] + '\n'); out.flush(); continue
        root = ET.parse(trx[0]).getroot()
        ns = '{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}'
        res = [(u.get('testName'), u.get('outcome'), ''.join(x.text or '' for x in u.iter(ns + 'Message'))) for u in root.iter(ns + 'UnitTestResult')]
        fail = sorted((n.split('.')[-1][:40] + '〔' + msg.strip().splitlines()[0][:50] + '〕') if msg.strip() else n.split('.')[-1][:40] for n, o, msg in res if o != 'Passed')
        out.write(f'{name}\ttotal {len(res)}\tfailed {len(fail)}\t' + '｜'.join(fail) + '\n'); out.flush()
    finally:
        if orig is not None: open(path, 'wb').write(orig)
out.close()
print('MUTDONE')
