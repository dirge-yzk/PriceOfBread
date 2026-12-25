"""(2277) c354sd 突然変異の台本（事前登録 measurements/m2277_20261225_prereg_sd.txt [9]）。使い捨ての木だけで回す：python -I -X utf8 mut_sd.py <使い捨ての木> <着手前のコミット> <出力>"""
import os, subprocess, sys
R, BASE, OUT = sys.argv[1].rstrip('/') + '/', sys.argv[2], sys.argv[3]
assert R.endswith('_mut/'), '使い捨ての木（名の終わりが _mut）だけで回す'
SIM = 'PriceOfBread.SimCore/Simulation.cs'; MER = 'PriceOfBread.SimCore/Meritocracy.cs'; FIS = 'PriceOfBread.SimCore/Fiscal.cs'; WR = 'PriceOfBread.Tests/WriterRatchetTests.cs'
SD = ['SoldierDeathTests']
M = [('m0 変えない（対照）', SIM, None, None, SD + ['SoldierPayFoodTests', 'LivingIncomeJobSearchTests', 'SoldierVacancyFromZeroTests']),
 ('m1 死の重みの和から兵を外す', SIM, 'massDeathWeight += p.Size * AgeMortalityIndex(p, mortW);', 'if (!p.IsSoldier) massDeathWeight += p.Size * AgeMortalityIndex(p, mortW);', SD),
 ('m2 後の走査の枝を戻す（兵は年を取るだけ）', SIM, '                double bk = !p.IsSoldier && regBWr', '                if (p.IsSoldier) { if (p.Size > 1e-12) p.StepAges(p.Size, 0, 0, mortW); continue; }\n                double bk = !p.IsSoldier && regBWr', SD),
 ('m3 Simulation.cs を着手前の字へ丸ごと戻す（兵は死なない・会計は閉じた旧の形）', SIM, 'BASE', None, SD),
 ('m4 飢えの上乗せだけ兵を外す', SIM, 'if (excess > 0 && p.Size > 0)', 'if (excess > 0 && p.Size > 0 && !p.IsSoldier)', SD),
 ('n1 社会移動の頭で席を控えない', MER, 'if (soldierVac > Eps) HoldSeat(w, r, soldierPop, c, seatPayRate);', '', SD),
 ('n2 控えを読まない', MER, 'if (ReferenceEquals(_seatRegion, r)) {', 'if (false) {', SD),
 ('n3 控えを次の州へ持ち越す', MER, 'if (ReferenceEquals(_seatRegion, r)) {', 'if (_seatRegion is not null) {', SD),
 ('n4 終わりで外さない', MER, '        _seatRegion = null;\n    }', '    }', SD),
 ('n5 食の分にも割合を掛ける', MER, 'workShare = full > 0 ? work / full : 1.0;', 'workShare = 1.0;', SD),
 ('n6 徴兵の手当にも割合を掛ける', MER, 'work = SeatUnit(w, c, cash, 0.0, cash);', 'work = SeatUnit(w, c, cash, kept, cash);', SD),
 ('n7 控えで国の受け取りの比を掛けない', MER, 'soldierPop, c, seatPayRate)', 'soldierPop, c, 1.0)', SD),
 ('n8 兵が送り手の側だけ旧の式へ戻す', MER, 'return cash + (t.Size > Eps && sub > 0 ? sub / t.Size : 0.0);', 'return cash + (wa > Eps && sub > 0 ? sub / wa * WorkerShare(src) : 0.0);', SD),
 ('t1 使用人だけ人頭税を免じる', FIS, 'if (pollRate > 1e-9 && p.IsCommoner)', 'if (pollRate > 1e-9 && p.IsCommoner && p.ClassName != "使用人")', ['PolicyPoliticsTests.実税が重い世界ほど生活が苦しく不満度が高い']),
 ('c0 件数の番人を全部赤にして今の件数を書き出す（突然変異でない）', WR, 'Assert.True(n <= declared * (1 + CostSlackUp),', 'Assert.True(n < 0,', ['WriterRatchetTests.計算量の見た件数は宣言した表を超えない'])]
def run(*a): return subprocess.run(a, cwd=R, capture_output=True).stdout.decode('utf-8', 'replace')
only = set(sys.argv[4].split(',')) if len(sys.argv) > 4 else None
with open(OUT, 'w', encoding='utf-8', newline='\n') as out:
    print('# 木', run('git', 'rev-parse', 'HEAD').strip(), '着手前', BASE, file=out, flush=True)
    for n, f, o, x, cls in M:
        if only and n.split()[0] not in only: continue
        orig = open(R + f, 'rb').read()
        try:
            if o == 'BASE': open(R + f, 'wb').write(subprocess.run(['git', 'show', f'{BASE}:{f}'], cwd=R, capture_output=True, check=True).stdout)
            elif o:
                assert orig.count(o.encode()) == 1, (n, orig.count(o.encode()))
                open(R + f, 'wb').write(orig.replace(o.encode(), x.encode()))
            b = run('dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '-v', 'q', '-nologo')
            if ' error ' in b: print(n, '| ビルドの誤り |', [l for l in b.split('\n') if ' error ' in l][:2], file=out, flush=True); continue
            t = run('dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--no-build', '--filter', '|'.join('FullyQualifiedName~PriceOfBread.Tests.' + c for c in cls)).replace('\r', '')
            L = t.split('\n'); tail = [l for l in L if l.startswith(('失敗!', '成功!'))]
            print(n, '|', tail[0].split('、期間')[0].strip() if tail else '結果が読めない ' + t[-300:], file=out)
            for i, l in enumerate(L):
                if l.startswith('  失敗 '):
                    msg = L[i + 2].strip()[:230] if i + 2 < len(L) else ''
                    print('   赤', l.strip().split(' [')[0].replace('失敗 PriceOfBread.Tests.', ''), '：', msg, file=out)
            out.flush()
        finally: open(R + f, 'wb').write(orig)
    print('終わり', file=out)
