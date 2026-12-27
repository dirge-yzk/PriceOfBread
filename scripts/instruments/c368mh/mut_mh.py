# (2347) c368mh の突然変異：使い捨ての写し（git archive で出した木）で 1 つずつ字を変え、予言の試験のクラスだけを回す（形は c363af/mut_af.py と同じ）
# python -I -X utf8 mut_mh.py <使い捨ての写し> <線の木（頭を名乗る用）> <出力> [番号…]
import subprocess, sys, re
T, G, OUT = sys.argv[1:4]; ONLY = sys.argv[4:]
E, IA, AP = 'PriceOfBread.SimCore/EconomyStep.cs', 'PriceOfBread.SimCore/Instruments/InstrumentsArms.cs', 'PriceOfBread.App/ViewModels/GameViewModel.Politics.cs'
CL, UI = ('PriceOfBread.Tests', 'WarConsumableOrderTests'), ('PriceOfBread.Tests.Ui', 'WarConsumableScreenTests')
WAR = '        => BaseArmsWear(coef, b) < 1.0 ? (region.MilitaryScale - region.MilitaryScalePeace) * rate * mul : 0.0;'
F1 = 'need > Eps ? Math.Min(1.0, budget / need) : 0.0,'; F2 = 'war > Eps ? Math.Min(1.0, Math.Max(0, budget - need) / war) : 0.0);'
PAY = '                    got = militaryDemand[gi] * ration[gi];\n                    double pay = got * clearPrice[gi];\n                    revenue[gi] += pay;\n                    region.StateSpent[(int)TreasuryCat.Army] += pay;\n                }\n                // 消耗品の寄与'
M = [('m0 対照（字を変えない）', '無し', (CL, UI), []),
('m1 弾薬と馬も戦時の倍率つきで見積もり、買う', 'G1・G2・G7・G8', (CL,), [(E, WAR, '        => (region.MilitaryScale - region.MilitaryScalePeace) * rate * mul;')]),
('m2 武器庫の財の上乗せまで外す', 'G2・G2b', (CL,), [(E, WAR, '        => 0.0;')]),
('m3 画面の必要だけ戦時の倍率つきへ戻す', 'G5', (UI,), [(AP, 'double need = BaseNeed(b);', 'double need = r.MilitaryScale * milRates[b] * MilMul(g);')]),
('m4 割りを 1 つにする（推奨の形 A）', 'G2・G4', (CL,), [(E, F1, 'need + war > Eps ? Math.Min(1.0, budget / (need + war)) : 0.0,'), (E, F2, 'need + war > Eps ? Math.Min(1.0, budget / (need + war)) : 0.0);')]),
('m5 作り手の売り上げだけ必要までで切る', 'G6', (CL,), [(E, PAY, PAY.replace('revenue[gi] += pay;', 'revenue[gi] += Math.Min(got, want) * clearPrice[gi];'))]),
('m6 計器の発注の写しだけ戻す', 'G8', (CL,), [(IA, 'double order = plan * gate,', 'double order = want * System.Math.Min(1.0, cap.MilitaryBudgetCeiling / System.Math.Max(eps, needCost * (scalePeace > 0 ? scale / scalePeace : 1.0))) * gate,')]),
('m7 上乗せの予算から必要の費用を引かない', 'G2', (CL,), [(E, F2, 'war > Eps ? Math.Min(1.0, budget / war) : 0.0);')]),
('m8 平時の割りを逆数で作る', 'G3', (CL,), [(E, F1, 'need > Eps ? Math.Min(1.0, 1.0 / (need / budget)) : 0.0,')]),
]
out = open(OUT, 'w', encoding='utf-8', newline='\n'); det = []
def w(s): out.write(s + '\n'); out.flush(); print(s, flush=True)
w('木 ' + subprocess.run(['git', '-C', G, 'rev-parse', 'HEAD'], capture_output=True).stdout.decode().strip() + '・門の字＝試験の名の頭の字'); w('突然変異\t予言の門\t見た門\t判定\t赤の数\t件数の行')
for n, exp, cl, ed in M:
    if ONLY and n.split()[0] not in ONLY: continue
    keep = {f: open(T + '/' + f, 'rb').read() for f, *_ in ed}
    try:
        for f, o, r in ed:
            x = open(T + '/' + f, 'rb').read().decode('utf-8'); assert x.count(o) == 1, (n, f, o, x.count(o)); open(T + '/' + f, 'wb').write(x.replace(o, r).encode('utf-8'))
        L = []
        for pj, c in cl: L += subprocess.run(['dotnet', 'test', T + '/' + pj, '-c', 'Release', '--logger', 'console;verbosity=normal', '--filter', 'FullyQualifiedName~' + c], capture_output=True).stdout.decode('utf-8', 'replace').splitlines()
        red = [l.strip()[len('失敗 '):] for l in L if re.match(r'\s+失敗 ', l)]
        seen = sorted({re.search(r'Tests\.(G\w+?)_', x)[1] for x in red}); want = set() if exp == '無し' else set(exp.split('・'))
        err = [l for l in L if ' error ' in l][:2]; cnt = ' '.join(l.strip() for l in L if re.search(r'^\s*(テストの合計数|成功|失敗|スキップ)\s*:', l))
        ok = 'ビルドか走りの誤り ' + ' '.join(err) if err or not cnt else '対照は緑' if not ed and not red else '★対照が赤' if not ed else '★緑' if not red else '赤・予言どおり' if set(seen) == want else '赤・予言の門は全て赤（ほかも赤）' if want <= set(seen) else '赤・★予言の門の一部が緑 ' + '・'.join(sorted(want - set(seen)))
        w(f'{n}\t{exp}\t{"・".join(seen) or "無し"}\t{ok}\t{len(red)}\t{cnt}')
        for i, l in enumerate(L):
            if 'エラー メッセージ' in l: det.append(n.split()[0] + ' ' + ' '.join(x.strip() for x in L[i - 1:i + 5])[:300])
    finally:
        for f, b in keep.items(): open(T + '/' + f, 'wb').write(b)
w('\n赤の文'); [w(d) for d in det]
