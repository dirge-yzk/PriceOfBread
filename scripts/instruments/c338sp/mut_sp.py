"""(2199) c338sp 突然変異の台本。
使い方：python -I -X utf8 mut_sp.py <使い捨ての木（この枝）> <着手前のコミット> <隔離ビルドの道> <出力の表> [回す名（mu0 mu10 muold など・無ければ全部）]
使い捨ての木の SimCore へ突然変異を 1 つずつ入れ、SoldierPayFoodTests と F5（計器の受け取りの比）を回し、赤になった試験の名と文を表に書く。
μold は使い捨ての木の SimCore だけを着手前のコミットへ戻し、新しい SoldierPayFoodTests を回す（何もしない実装）。
  着手前の SimCore に無い口（RecruitWages の引数・控えの幅）を読む SoldierPayPassThroughTests だけは、着手前の版へ戻す。"""
import re, subprocess, sys
T, OLD, ART, OUT = sys.argv[1:5]; ONLY = set(sys.argv[5:])
M, S, E, V, C = ('PriceOfBread.SimCore/' + x for x in ('Military.cs', 'Simulation.cs', 'Meritocracy.cs', 'Instruments/InstrumentsSoldierVac.cs', 'Instruments/InstrumentsConscriptTgt.cs'))
OWN = 'double own = heads > 1e-9 ? food / heads : 0;'
ADD = 'double v = p.SubsistenceValuePerMonth.Value; if (v > 0) food += v;'
NATF = '(poolHeads > 1e-9 ? poolFood / poolHeads : 0)'
BASE = 'soldierBasePay[ri] = size * (keepPay ? keepUnit : regularUnit);'
MUT = [
    ('mu0 対照（字を変えない）', '無し', [(M, OWN, OWN)]),
    ('mu1 食の分を足さない（単価の全部の口）', 'T1（ほか T2〜T9 も）', [(M, ADD, '')]),
    ('mu2 食の分を働き盛りで割る', 'T1 T2', [(M, OWN, 'double own = adults > 1e-9 ? food / adults : 0;')]),
    ('mu3 幹部にも食の分を足す', 'T3 T4a', [(M, 'cash = adults > 1e-9 ? bill / adults : 0;\n        regular = cash + own;', 'cash = (adults > 1e-9 ? bill / adults : 0) + own;\n        regular = cash;')]),
    ('mu4a 月の請求だけ古い式', 'T3 T4a', [(S, BASE, 'soldierBasePay[ri] = size * (keepPay ? keepUnit - (regularUnit - cashUnit) : cashUnit);')]),
    ('mu4b 定員だけ古い式', 'T4b', [(M, ' + ' + NATF, '')]),
    ('mu5 食の分を〈主食の値段×必要〉で組み直す', 'T1 T5', [(M, ADD, 'double v = 0; foreach (var g in r.Goods) if (g.Tier == GoodTier.Staple) v += p.Size * g.BaseNeed * r.Markets[g.Id].Price; food += v;')]),
    ('mu6 食の分だけ全ての層から足す', 'T6', [(M, ADD, ''), (M, 'foreach (var s in r.Producers)\n        {\n            if (s.GoodId != Catalog.LaborId', 'foreach (var p in r.Pops) if (p.SubsistenceValuePerMonth.Value > 0) food += p.SubsistenceValuePerMonth.Value;\n        foreach (var s in r.Producers)\n        {\n            if (s.GoodId != Catalog.LaborId')]),
    ('mu7 比を〈代金＋食〉の全体に掛ける', 'T7', [(E, ' + w.MilitaryTrainingFill * c.MilitaryCadrePayRatio * cash;', ';')]),
    ('mu8 計器 conscripttgt_s だけ古い式', 'T8', [(C, ' + (heads > 1e-9 ? food / heads : 0)', '')]),
    ('mu8b 計器 soldiervac_s だけ食の分を足さない', 'F5', [(V, ' + (heads > 1e-9 ? food / heads : 0)', '')]),
    ('mu8c 計器 soldiervac_s だけ幹部の分を足さない', 'F5', [(V, ' + cadre * cash;', ';')]),
    ('mu9 負と NaN の守りを外す', 'T5', [(M, 'if (v > 0) food += v;', 'food += v;')]),
    ('mu10 給与の後に残る器を引かずに装備へ渡す（止める線 L2 の読みが当たらない形）', 'T10', [(S, 'double equipRoom = Math.Max(0, milEnvelope - payFull * soldierPayFill);', 'double equipRoom = milEnvelope;')]),
]
def rd(p): return open(T + '/' + p, 'rb').read().decode('utf-8')
def wr(p, s): open(T + '/' + p, 'wb').write(s.encode('utf-8'))
def git(*a): subprocess.run(['git', '-C', T, *a], check=True, capture_output=True)
def run(art):
    b = subprocess.run(['dotnet', 'build', T + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], capture_output=True)
    if b.returncode:
        o = b.stdout.decode('utf-8', 'replace'); return 'ビルド失敗', '', '\n'.join(sorted({l[:250] for l in o.splitlines() if 'error' in l})[:3])
    t = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', 'FullyQualifiedName~SoldierPayFoodTests|FullyQualifiedName~SoldierVacancyFromZeroTests.F5'], capture_output=True)
    o = t.stdout.decode('utf-8', 'replace'); red = {}
    for m in re.finditer(r'失敗 PriceOfBread\.Tests\.\w+\.([TF]\d+[ab]?)_[^\n]*\n\s*エラー メッセージ:\s*\n((?:(?!\s*スタック トレース).*\n){1,5})', o):
        red[m[1]] = ' '.join(x.strip() for x in m[2].splitlines())[:230]
    tail = [l.strip() for l in o.splitlines() if '合計:' in l]
    return ' '.join(sorted(red)) or '無し', (tail or ['?' + o[-300:]])[-1], '\n'.join(f'{k}：{v}' for k, v in sorted(red.items()))
rows = []
for name, want, edits in MUT:
    if ONLY and name.split()[0] not in ONLY: continue
    orig = {p: rd(p) for p, _, _ in edits}; cur = dict(orig); bad = []
    for p, o, n in edits:
        if cur[p].count(o) != 1: bad.append(o[:40])
        cur[p] = cur[p].replace(o, n)
    if bad: rows.append((name, want, '置けない：' + '・'.join(bad), '', '')); print(rows[-1][:3], flush=True); continue
    try:
        for p, s in cur.items(): wr(p, s)
        r = run(ART)
    finally:
        for p, s in orig.items(): wr(p, s)
    rows.append((name, want) + r); print(name, '|', r[0], flush=True)
try:
    git('checkout', OLD, '--', 'PriceOfBread.SimCore', 'PriceOfBread.Tests/SoldierPayPassThroughTests.cs')
    rows.append(('muold 着手前の SimCore（何もしない実装）', 'T1〜T10') + run(ART)); print(rows[-1][0], '|', rows[-1][2])
finally: git('checkout', 'HEAD', '--', 'PriceOfBread.SimCore', 'PriceOfBread.Tests/SoldierPayPassThroughTests.cs')
with open(OUT, 'w', encoding='utf-8', newline='\n') as w:
    w.write('突然変異\t予言の赤\t見た赤\t件数\n')
    for r in rows: w.write('\t'.join(r[:4]) + '\n')
    w.write('\n赤の文（試験ごとに 1 件）\n')
    for r in rows: w.write('## ' + r[0] + '\n' + r[4] + '\n')
