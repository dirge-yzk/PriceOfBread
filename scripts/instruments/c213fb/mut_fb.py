# (1718) c213fb 突然変異の台本（使い捨ての木 D:/PoB_work/c213fb_work/mut・名指した試験だけ・trx で赤と緑を読む）。
#   python -X utf8 -I mut_fb.py [名 ...]  → D:/PoB_work/c213fb_work/mut_results.txt に 1 行ずつ足す（名・回した数・赤の数・赤の試験）。
#   使い捨ての木は git worktree add --detach D:/PoB_work/c213fb_work/mut <旗 0 の実装のコミット> で作る。試験は旗 StapleTwoTierStock を試験の中で置く（既定に依らない）。
import subprocess, sys, os, glob, xml.etree.ElementTree as ET
T = 'D:/PoB_work/c213fb_work/mut'
ES = T + '/PriceOfBread.SimCore/EconomyStep.cs'
FILTER = 'FullyQualifiedName~StapleTwoTierTests'
M = [
 ('none', None, None, 1),
 # μ1：安い食の費用の段の和を M×最安の買い値に戻す → T9（門 T1）
 ('mu1', 'cMin = stk ? mNeed * cUnit : mNeed * pMin;', 'cMin = stk ? mNeed * pMin : mNeed * pMin;', 1),
 # μ2：2 回目の配りを安い順の詰め（残り R を全て最も安い財へ）に戻す → T10・T10b・T12（門 T2・T4）
 ('mu2', 'Math.Min(stk ? sc.F2Q[i] * sc.F2W[j] : r, afford)', 'Math.Min(r, afford)', 1),
 # μ3：在庫を産出だけで数える → T9（門 T1）
 ('mu3', 'double a = region.Markets[id].Stock + produced[id];', 'double a = produced[id];', 1),
 # μ4：旗の読みを外す（常に新の形）→ T13（門 T5）
 ('mu4', 'bool stk = coef.StapleTwoTierStock > 0;', 'bool stk = true;', 2),
 # μ0（旗 0 の盤面＝何もしない実装）：旗を常に 0 として読む → 新の門 T9・T10・T10b・T11・T12 が全て赤になること（門が旗 0 で落ちる確かめ）
 ('mu0', 'bool stk = coef.StapleTwoTierStock > 0;', 'bool stk = false;', 2),
 # μ7（記録・形の選びの証拠）：配りの重みを〈残りの在庫そのものの比〉（指示の字のままの形）にする → 既にある T2・T7（予算が安い食の費用と好む食の費用の間なら満たされる）が赤になるか
 ('mu7', 'sc.F2W[j] = !(rc > 0) ? 0 : t > 0 ? q / (fill ? rc : t) : (j == n - 1 ? 1 : 0);', 'sc.F2W[j] = !(rc > 0) ? 0 : t > 0 ? s / t : (j == n - 1 ? 1 : 0);', 1),
 # μ5（足した）：州の全体が足りない時の在庫の比を外す（q÷Rc に固定）→ T10・T12
 ('mu5', 'q / (fill ? rc : t)', 'q / rc', 1),
 # μ6（足した）：安い順の詰めで在庫の上限を外す（最も安い財で全て満たす）→ T9
 ('mu6', '            double q = Math.Min(a, rest);', '            double q = rest;', 1),
]
only = sys.argv[1:] or [m[0] for m in M]
orig = open(ES, 'rb').read()
out = open('D:/PoB_work/c213fb_work/mut_results.txt', 'a', encoding='utf-8')
NS = '{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}'
try:
    for name, old, new, cnt in M:
        if name not in only:
            continue
        b = orig
        if old is not None:
            o, nw = old.encode('utf-8'), new.encode('utf-8')
            c = b.count(o)
            if c != cnt:
                out.write(f'{name}\tCOUNT {c}\n'); out.flush(); continue
            b = b.replace(o, nw)
        open(ES, 'wb').write(b)
        rd = f'D:/PoB_work/c213fb_work/mut_trx/{name}'
        os.makedirs(rd, exist_ok=True)
        for f in glob.glob(rd + '/*.trx'):
            os.remove(f)
        r = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', 'D:/PoB_work/c213fb_work/mut_art',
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
