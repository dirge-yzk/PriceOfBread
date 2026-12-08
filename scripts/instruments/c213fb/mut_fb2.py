# (1723) c214fb 突然変異の台本（使い捨ての木 D:/PoB_work/c214fb_work/mut・名指した試験だけ・trx で赤と緑を読む）。(1718) の mut_fb.py を写し、1 つの変異で複数の置き換えを持てる形にした。
#   python -X utf8 -I mut_fb2.py [名 ...]  → D:/PoB_work/c214fb_work/mut_results.txt に 1 行ずつ足す（名・回した数・赤の数・赤の試験）。
#   使い捨ての木は git worktree add --detach D:/PoB_work/c214fb_work/mut <直した後のコミット> で作る。試験は旗 StapleTwoTierStock を試験の中で置く（U1 は旗 0 と 1 の両方）。
import subprocess, sys, os, glob, xml.etree.ElementTree as ET
T = 'D:/PoB_work/c214fb_work/mut'
ES = T + '/PriceOfBread.SimCore/EconomyStep.cs'
FILTER = 'FullyQualifiedName~StapleTwoTierTests|FullyQualifiedName~EconomyTests.備蓄_主食が在庫切れの月はその予算が日用品へ流れない'
HOLD = 'double hold = unfilled * m.Price * (1 + stateMonop + distM + monRent + guildRent) - unfilled * insureBase * insure;'
M = [
 ('none', []),
 # μa：留めを直す前の形（最後の財の unfilled だけ＝籠 1 財の時だけ効く）に戻す → U1・U4
 ('mua', [('double unfilled = f2Stk && p2 ? scratch.F2R[fdI] - qty : p.GoodDemand - qty;', 'double unfilled = p.GoodDemand - qty;', 1)]),
 # μf：旗 Stock＝1 の 2 回目で留めない（留めを外す）→ U1・U4
 ('muf', [('double unfilled = f2Stk && p2 ? scratch.F2R[fdI] - qty : p.GoodDemand - qty;', 'double unfilled = f2Stk && p2 ? 0 : p.GoodDemand - qty;', 1)]),
 # μb：欲しい量の min から今の残り F2R を外す → U2
 ('mub', [('Math.Min(stk ? Math.Min(sc.F2Q[i] * sc.F2W[j], r) : r, afford)', 'Math.Min(stk ? sc.F2Q[i] * sc.F2W[j] : r, afford)', 1)]),
 # μc：留めを 2 回目の全ての財で掛ける（同じ不足を財の数だけ留める）→ T11
 ('muc', [('if (foodTier && (!f2 || !staple || (p2 && coi == f2S + f2N - 1)))', 'if (foodTier && (!f2 || !staple || (p2 && (f2Stk || coi == f2S + f2N - 1))))', 1)]),
 # μd：旗の読みを外す（常に新の形）→ T13
 ('mud', [('bool stk = coef.StapleTwoTierStock > 0;', 'bool stk = true;', 2), ('bool f2Stk = coef.StapleTwoTierStock > 0;', 'bool f2Stk = true;', 1)]),
 # μe（記録）：留めの値を籠の最も安い財の買い値にする（指示の案）→ U1・U4
 ('mue', [(HOLD, 'double hold = f2Stk && p2 ? unfilled * scratch.F2Bp[scratch.F2Order[0].Id] : unfilled * m.Price * (1 + stateMonop + distM + monRent + guildRent) - unfilled * insureBase * insure;', 1)]),
 # μg（反証役の中 1 を受けて腕の前に足した）：残りの必要が正なら残りの予算を全て留める → U5
 ('mug', [('if (f2Stk && p2 && hold > p.RemainingBudget) hold = p.RemainingBudget > 0 ? p.RemainingBudget : 0;', 'if (f2Stk && p2) hold = p.RemainingBudget > 0 ? p.RemainingBudget : 0;', 1)]),
 # μ0：旗を常に 0 として読む（何もしない実装）→ T9・T10・T10b・T11・T12・T14（U1・U2 は旗 0 でも緑）
 ('mu0', [('bool stk = coef.StapleTwoTierStock > 0;', 'bool stk = false;', 2), ('bool f2Stk = coef.StapleTwoTierStock > 0;', 'bool f2Stk = false;', 1)]),
 # (1718) の変異（直しの後の行に合わせて写した）
 ('mu1', [('cMin = stk ? mNeed * cUnit : mNeed * pMin;', 'cMin = stk ? mNeed * pMin : mNeed * pMin;', 1)]),
 ('mu2', [('Math.Min(stk ? Math.Min(sc.F2Q[i] * sc.F2W[j], r) : r, afford)', 'Math.Min(r, afford)', 1)]),
 ('mu3', [('double a = region.Markets[id].Stock + produced[id];', 'double a = produced[id];', 1)]),
 ('mu5', [('return filled > 0 ? cost / filled : 0;', 'return filled > 0 ? cost / need : 0;', 1)]),
 ('mu6', [('            double q = Math.Min(a, rest);', '            double q = rest;', 1)]),
 ('mu8', [('sc.F2W[j] = !(rc > 0) ? 0 : j == 0 ? 1 : q / rc;', 'sc.F2W[j] = !(rc > 0) ? 0 : q / rc;', 1)]),
]
only = sys.argv[1:] or [m[0] for m in M]
orig = open(ES, 'rb').read()
out = open('D:/PoB_work/c214fb_work/mut_results.txt', 'a', encoding='utf-8')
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
        rd = f'D:/PoB_work/c214fb_work/mut_trx/{name}'
        os.makedirs(rd, exist_ok=True)
        for f in glob.glob(rd + '/*.trx'):
            os.remove(f)
        r = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', 'D:/PoB_work/c214fb_work/mut_art',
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
