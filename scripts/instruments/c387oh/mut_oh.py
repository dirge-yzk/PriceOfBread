"""(2426) c387oh 突然変異の台本。
使い方：python -I -X utf8 mut_oh.py <使い捨ての木（この枝の写し）> <着手前のコミットの木の写し> <隔離ビルドの道> <出力の表>
使い捨ての木へ 1 つずつ入れ、予定の盤のクラスだけを回し、赤になった試験と予定（事前登録 measurements/m2426_20270101_prereg_oh.txt [4]）を並べて、元へ戻す。mold は着手前の木に試験を置いて回す（何もしない実装）。"""
import re, subprocess, sys
T, OLD, ART, OUT = sys.argv[1:5]
S = 'PriceOfBread.SimCore/'; CR, SP, WO = S + 'Credit.cs', S + 'SelfPlay.cs', S + 'World.cs'
CONF = 'double targetConf = PoliticalQuantities.Clamp01(1.0 - bondLoss);'
LINE = 'p.InterestRateTarget = OrdinaryInterestRate - (OrdinaryInterestRate - EasingInterestRate) * w.GdpPcDrawdown.Value / RecessionDrawdownThreshold;'
LOSS = 'double bondLoss = w.FiscalEnabled ?'
WB = '    public MoneyPerMonth NominalGdpPerMonth =>'
HEAT = 'Math.Min(1.5, {b}.Loans.Value / Math.Max(1e-9, Credit.TargetLoans(w, {c}, {b}, {b}.Gold, 1.0).MaxLoans))'
AI, CT, RN = 'AiPolicyRateTests', 'CreditTests', 'RetiredNameRosterTests'
G1, G3 = '所得が半分になっても', '国債の評価損は'
g3 = lambda c, m, d, l, t: f'{G3}クーポンより市場の金利が上がった分だけ信頼の目標を下げる(coupon: {c}, market: {m}, debtYears: {d}, loanRatio: {l}, target: {t})'
HOT = (g3('0.048', '0.048', 3, '1.3', 1), g3('0.03', '0.06', 3, '1.3', '0.75'))
LOW = (g3('0.03', '0.06', 3, 0, '0.75'), g3('0.024', '0.048', 3, 0, '0.75'), HOT[1], g3('0.03', '0.06', '0.5', 0, '0.875'))
ZERO = (g3('0.048', '0.048', 3, 0, 1), g3('0.06', '0.03', 3, 0, 1), g3('0.03', '0.06', 0, 0, 1))
g2 = lambda d: f'目標は一人あたりの落ち込みに比例し貸しも所得も読まない(drawdown: {d},'
EDGE, DEEP, G4A, G4B = '不況の境の両側で', '深い不況の金利は', '総額だけの落ち込みでは', '割譲だけでは'
G5 = '廃止した名'
MUT = [   # 名・回すクラス・赤になるはずの試験（1 つ残らず赤で当たり）・緑のはずの試験・字の置き換え
    ('m0 壊さない（対照）', (AI, CT, RN), (), (), []),
    ('m1 脆さの項を戻す', (CT,), (G1,) + HOT, LOW[:2] + ZERO, [(CR, CONF, CONF.replace('bondLoss)', 'bondLoss - 1.1 * Math.Max(0, ' + HEAT.format(b='bank', c='c') + ' - 1.0))'))]),
    ('m2 過熱度の直線を戻す', (AI,), (g2(0), g2('0.02'), g2('0.04'), g2('0.08'), EDGE, G4A), (), [(SP, LINE, 'p.InterestRateTarget = 0.25 + (' + HEAT.format(b='w.Bank!', c='w.Coef') + ' - 0.525) * 0.125 / 0.175;')]),
    ('m3 傾きを 0 にする', (AI,), (g2('0.02'), g2('0.04'), g2('0.08'), g2('0.12'), EDGE, DEEP), (g2(0), G4A, G4B), [(SP, LINE, LINE.replace('(OrdinaryInterestRate - EasingInterestRate)', '0.0'))]),
    ('m4 総額の落ち込みを読む', (AI,), (G4A, G4B), (g2(0), g2('0.04'), EDGE, DEEP), [(SP, LINE, LINE.replace('GdpPcDrawdown', 'GdpDrawdown'))]),
    ('m5 国債の評価損の項を外す', (CT,), LOW, (G1,) + ZERO + HOT[:1], [(CR, LOSS, 'double bondLoss = w.FiscalEnabled && c.BondLossConfWeight < 0 ?')]),
    ('m6 ふだん 0.25・不況 0.05 の 2 段', (AI,), (g2('0.02'), g2('0.04'), g2('0.12'), EDGE, DEEP), (g2(0), G4A, G4B), [(SP, LINE, 'p.InterestRateTarget = w.GdpPcDrawdown.Value > RecessionDrawdownThreshold ? EasingInterestRate : OrdinaryInterestRate;')]),
    ('m7 消した名を 1 つ書く', (RN,), ('?',), (), [(WO, WB, '    public double FinancialHeat => 0.0;\n' + WB)]),
]
rd = lambda p: open(p, 'rb').read().decode('utf-8')
wr = lambda p, s: open(p, 'wb').write(s.encode('utf-8'))


def run(tree, art, classes):
    b = subprocess.run(['dotnet', 'build', tree + '/PriceOfBread.Tests', '-c', 'Release', '--disable-build-servers', '--artifacts-path', art, '-v', 'q', '-nologo'], capture_output=True)
    if b.returncode: return None, 'ビルド失敗 ' + ' '.join(sorted({x[:250] for x in b.stdout.decode('utf-8', 'replace').splitlines() if 'error' in x})[:3])
    filt = '|'.join(f'FullyQualifiedName~PriceOfBread.Tests.{c}.' for c in classes)
    t = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', filt], capture_output=True)
    o = t.stdout.decode('utf-8', 'replace')
    red = sorted({re.sub(r'\d+\.\d{12,}', lambda x: f'{float(x[0]):.10g}', m[1]) for m in re.finditer(r'^\s*(?:失敗|Failed) PriceOfBread\.Tests\.\w+\.(.+?) \[', o, re.M)})
    return red, ([x.strip() for x in o.splitlines() if '合計:' in x or 'Total:' in x] or ['?' + o[-300:]])[-1]


def row(name, want, green, red, tail):
    hit = lambda k: [r for r in (red or []) if k == '?' or r.startswith(k)]
    ok = red is not None and all(hit(k) for k in want) and not any(hit(k) for k in green) and (bool(want) or not red)
    return f'{name}\t{"・".join(want) or "無し"}\t{" ／ ".join(red) if red else "無し"}\t{"予定どおり" if ok else "違う"}\t{tail}'


rows = []
for name, classes, want, green, edits in MUT:
    keep = {p: rd(f'{T}/{p}') for p, _, _ in edits}
    try:
        for p, o, n in edits:
            assert keep[p].count(o) == 1, (name, p, keep[p].count(o)); wr(f'{T}/{p}', keep[p].replace(o, n))
        red, tail = run(T, ART + '/m', classes)
    finally:
        for p, s in keep.items(): wr(f'{T}/{p}', s)
    rows.append(row(name, want, green, red, tail)); print(rows[-1], flush=True)
for c in (AI, CT, RN): wr(f'{OLD}/PriceOfBread.Tests/{c}.cs', rd(f'{T}/PriceOfBread.Tests/{c}.cs'))
red, tail = run(OLD, ART + '/o', (AI, CT, RN))
rows.append(row('mold 着手前の木（何もしない実装）', (g2(0), g2('0.02'), g2('0.04'), g2('0.08'), g2('0.12'), EDGE, DEEP, G4A, G1) + HOT + (G5,), LOW[:2] + ZERO + (G4B,), red, tail)); print(rows[-1], flush=True)
open(OUT, 'w', encoding='utf-8', newline='\n').write('突然変異\t予定の赤\t見た赤\t判定\t件数\n' + '\n'.join(rows) + '\n')
