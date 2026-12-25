"""(2282) c355se 突然変異の台本（事前登録 measurements/m2282_20261225_prereg_se.txt [9]）。使い捨ての木だけで回す：python -I -X utf8 mut_se.py <使い捨ての木> <着手前のコミット> <出力> [<名,名>]"""
import subprocess, sys
R, BASE, OUT = sys.argv[1].rstrip('/') + '/', sys.argv[2], sys.argv[3]
assert R.endswith('_mut/'), '使い捨ての木（名の終わりが _mut）だけで回す'
S = 'PriceOfBread.SimCore/Simulation.cs'; W = 'PriceOfBread.SimCore/World.cs'; WR = 'PriceOfBread.Tests/WriterRatchetTests.cs'
SE = ['SoldierEstateTests', 'SoldierDeathTests']
M = [('m0 変えない（対照）', [], SE + ['ClsflowInstrumentTests.死んだ兵の遺産', 'InheritanceLawTests']),
 ('z0 Simulation.cs と World.cs を着手前の字へ丸ごと戻す（何もしない実装）', [(S, 'BASE', None), (W, 'BASE', None)], SE + ['ClsflowInstrumentTests.死んだ兵の遺産', 'InheritanceLawTests']),
 ('7 遠征の呼びを外す', [(W, '                Estate.Settle(this, Estate.Since(homes, soldiers, s0));\n', '')], SE),
 ('8 疫病の呼びを外す', [(W, '        Estate.Settle(this, Estate.Since(pops.ConvertAll(_ => wr), pops, s0));\n', '')], SE),
 ('9 相続税の月の額を 0 へ戻す行を人口の段へ戻す', [(S, ' World.LastEstateDutyPerMonth = 0;', ''), (S, 'List<Estate.Dead>? estate = null;', 'World.LastEstateDutyPerMonth = 0; List<Estate.Dead>? estate = null;')], SE),
 ('c0 件数の番人を全部赤にして今の件数を書き出す（突然変異でない）', [(WR, 'Assert.True(n <= declared * (1 + CostSlackUp),', 'Assert.True(n < 0,')], ['WriterRatchetTests.計算量の見た件数は宣言した表を超えない'])]
def run(*a): return subprocess.run(a, cwd=R, capture_output=True).stdout.decode('utf-8', 'replace')
only = set(sys.argv[4].split(',')) if len(sys.argv) > 4 else None
with open(OUT, 'w', encoding='utf-8', newline='\n') as out:
    print('# 木', run('git', 'rev-parse', 'HEAD').strip(), '着手前', BASE, file=out, flush=True)
    for name, edits, cls in M:
        if only and name.split()[0] not in only: continue
        keep = {f: open(R + f, 'rb').read() for f, _, _ in edits}
        try:
            for f, o, x in edits:
                b = open(R + f, 'rb').read()
                if o == 'BASE': b = subprocess.run(['git', 'show', f'{BASE}:{f}'], cwd=R, capture_output=True, check=True).stdout
                else:
                    assert b.count(o.encode()) == 1, (name, o, b.count(o.encode())); b = b.replace(o.encode(), x.encode())
                open(R + f, 'wb').write(b)
            b = run('dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '-v', 'q', '-nologo')
            if ' error ' in b: print(name, '| ビルドの誤り |', [l for l in b.split('\n') if ' error ' in l][:2], file=out, flush=True); continue
            L = run('dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--no-build', '--filter', '|'.join('FullyQualifiedName~PriceOfBread.Tests.' + c for c in cls)).replace('\r', '').split('\n')
            tail = [l for l in L if l.startswith(('失敗!', '成功!'))]
            print(name, '|', tail[0].split('、期間')[0].strip() if tail else '結果が読めない ' + '\n'.join(L)[-300:], file=out)
            for i, l in enumerate(L):
                if l.startswith('  失敗 '): print('   赤', l.strip().split(' [')[0].replace('失敗 PriceOfBread.Tests.', ''), '：', L[i + 2].strip()[:230] if i + 2 < len(L) else '', file=out)
            out.flush()
        finally:
            for f, b in keep.items(): open(R + f, 'wb').write(b)
    print('終わり', file=out)
