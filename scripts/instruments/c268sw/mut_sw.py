# (1913) c268sw 突然変異の台本（c267sw/mut_sw.py を写した・使い捨ての木 D:/PoB_work/c268sw_work/mut・StapleBudgetBindTests と StapleSpreadTests・trx で赤と緑を読む）。
#   python -X utf8 -I mut_sw.py [名 ...]  → D:/PoB_work/c268sw_work/mut_results.txt に 1 行ずつ足す（名・回した数・赤の数・赤の試験）。
#   使い捨ての木は git worktree add --detach D:/PoB_work/c268sw_work/mut <新しい形と門を入れたコミット> で作る。M0 は係数を 116dc185e の 1−(1−ρ̂)(1−τ) に戻す。
import subprocess, sys, os, glob, xml.etree.ElementTree as ET
W = 'D:/PoB_work/c268sw_work'
T = W + '/mut'
ES = T + '/PriceOfBread.SimCore/EconomyStep.cs'
IF = T + '/PriceOfBread.SimCore/Instruments/InstrumentsF2.cs'
FILTER = 'FullyQualifiedName~StapleBudgetBindTests|FullyQualifiedName~StapleSpreadTests'   # (1909) 追記 2：B5 を見るため StapleSpreadTests を足した
M = [
 ('none', []),
 # (1913) M0：係数を 116dc185e の 1−(1−ρ̂)(1−τ) に戻す＝何もしない実装 → N8・N9 赤
 ('M0', [('(rh + (1 - rh) * sc.F2Tau[i])', '(1 - (1 - rh) * (1 - sc.F2Tau[i]))', 1)]),
 # M1：empty の段差を戻す（在庫のある財は係数 1・在庫 0 の財だけ τ の形）→ 新 1
 ('M1', [('double rh = sc.F2Rho[j], sum = 0, sumD = 0;', 'double rh = region.Markets[sc.F2Order[j].Id].Stock > 0 ? 1 : 0, sum = 0, sumD = 0;', 1)]),   # (1909) 追記 3：追記 2 の sumD に合わせた
 # M2：ρ̂＝1 に固定（τ が効かない）→ 新 2
 ('M2', [('sc.F2Rho[k] = rho;', 'sc.F2Rho[k] = rho = 1;', 1)]),
 # M3：ρ̂＝0 に固定（届く見込みの分まで τ で削る）→ 新 4（N2 の中と G4 (c)）
 ('M3', [('sc.F2Rho[k] = rho;', 'sc.F2Rho[k] = rho = 0;', 1)]),
 # M4：ρ̂ を q÷(F2W×rc) で書く（ρ̂＝1 ちょうどを崩す）→ 新 3（G4 (b)）
 ('M4', [('rho = fw > 0 ? (q / rc) / fw : 1;', 'rho = fw > 0 ? q / (fw * rc) : 1;', 1)]),
 # M5：τ の分子から届く見込みの分を引かない → 新 2
 ('M5', [('(b > pp ? Math.Min(1.0, (b - pp) / qq) : 0)', '(b > 0 ? Math.Min(1.0, b / qq) : 0)', 1)]),
 # M6（追記 2）：呼び手の配りを w×rationNow に戻す（記帳だけを縛る前半の形）→ 新 5
 ('M6', [('double qty = p2 ? StapleTake2(scratch, fdI, p.GoodDemand, available, coreDemand, rationNow) : p.GoodDemand * ration[gi];', 'double qty = p.GoodDemand * (p2 ? rationNow : ration[gi]);', 1)]),
 # M7（追記 2）：残りの在庫を届かない見込みの分へ配らない（d だけ）→ 新 5〈買えた量の和〉
 ('M7', [('return d + (w - d) * ((avail - sd) / (sumW - sd));', 'return d;', 1)]),
 # (1913) M8：係数を ρ̂＋τ と書く（(1−ρ̂) の重みを落とす）
 ('M8', [('(rh + (1 - rh) * sc.F2Tau[i])', '(rh + sc.F2Tau[i])', 1)]),
 # (1913) M9：計器 F2TakeOldNew が何も数えない → B6 赤
 ('M9', [('if (!(sumW > 1e-12) || !(sumW > st)) return;', 'if (!(sumW > 1e-12) || !(sumW > st) || sumW == sumW) return;', 1, 'IF')]),
 # (1913) M10：計器の新の配りを旧の形 w×S÷Σw にする → B6 赤
 ('M10', [('double nw = sd >= avail ?', 'double nw = sumW == sumW ? w * (avail / sumW) : sd >= avail ?', 1, 'IF')]),
]
only = sys.argv[1:] or [m[0] for m in M]
orig = open(ES, 'rb').read()
origI = open(IF, 'rb').read()
out = open(W + '/' + os.environ.get('MUTOUT', 'mut_results.txt'), 'a', encoding='utf-8', newline='\n')
NS = '{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}'
try:
    for name, reps in M:
        if name not in only:
            continue
        b, bi = orig, origI
        bad = False
        for rp in reps:
            old, new, cnt = rp[0], rp[1], rp[2]
            o, nw = old.encode('utf-8'), new.encode('utf-8')
            tgt = bi if len(rp) > 3 else b
            c = tgt.count(o)
            if c != cnt:
                out.write(f'{name}\tCOUNT {c}≠{cnt}\t{old[:40]}\n'); out.flush(); bad = True; break
            if len(rp) > 3:
                bi = bi.replace(o, nw)
            else:
                b = b.replace(o, nw)
        if bad:
            continue
        open(ES, 'wb').write(b)
        open(IF, 'wb').write(bi)
        rd = f'{W}/mut_trx/{name}'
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
    open(IF, 'wb').write(origI)
    out.close()
print('MUTDONE')
