"""(2340) c367hl 突然変異の台本。
使い方：python -I -X utf8 mut_hl.py <使い捨ての木（この枝の写し）> <着手前のコミットの木の写し> <隔離ビルドの道> <出力の表>
使い捨ての木の SimCore へ突然変異を 1 つずつ入れ、門の試験の 3 クラスを回し、赤になった試験の名と文を表に書く。
mold は着手前の木に LawHoursFactoryOnlyTests だけを置いて回す（何もしない実装）。"""
import re, subprocess, sys
T, OLD, ART, OUT = sys.argv[1:5]
LS, ES, SI, LW = ('PriceOfBread.SimCore/' + x for x in ('LaborSupply.cs', 'EconomyStep.cs', 'Simulation.cs', 'Instruments/InstrumentsLwk.cs'))
FILT = '|'.join('FullyQualifiedName~PriceOfBread.Tests.%s.' % c for c in ('LawHoursFormTests', 'LawHoursFactoryOnlyTests', 'InstrumentsLaborCapTests'))
GATE = {'平均の効きは': '①', '法の比は': '②', '八時間の法は届いた': '③', '八時間の法は畑も': '④', '届きの違う': '⑤', '縛らない法': '⑥', '八時間の国では': '⑦', '最低賃金の床': '⑧', '建設と開業': '⑨'}
MULROW = 'if (s.GoodId == Catalog.LaborId) boost *= lawHoursMul;'
REACH = 'Politics.RuleReach(region) * PoliticalQuantities.Clamp01(region.AdminFill)'
MUT = [
    ('m0 対照（字を変えない）', '無し', []),
    ('m1 倍を農業労働力にも掛ける', '④', [(ES, MULROW, 'if (isLabor) boost *= lawHoursMul;')]),
    ('m2 min を max に', '② ③ ④ ⑤ ⑦ ⑧', [(LS, 'System.Math.Min(PeakWeekHours,', 'System.Math.Max(PeakWeekHours,')]),
    ('m3 8 乗を 2 乗に', '① ② ③ ⑤ ⑧', [(LS, '1.0 + x4 * x4 / 7.0', '1.0 + x2 / 7.0')]),
    ('m4 届きを国の平均に', '⑤', [(ES, REACH, '(world is null ? 1.0 : Politics.StateReach(world, coef))')]),
    ('m5 工場の倍率に旧の倍を残す', '④', [(ES, 'double boost = factoryMade ? FactoryBoost(s, region, coef, gate)', 'double boost = factoryMade ? lawHoursOutput * FactoryBoost(s, region, coef, gate)')]),
    ('m6 OneSeatNow に法の倍を足す', '⑨', [(ES, 'double boost = FactoryBoost(s, r, c, gate);', 'double boost = LaborSupply.LawHoursOutput(w.WorkHours) * FactoryBoost(s, r, c, gate);')]),
    ('m7 倍を工場の労働力にも掛けない', '③ ④ ⑤ ⑦ ⑧', [(ES, MULROW, '')]),
    ('m8 本体の呼び所が 1.0 を渡す', '④ ⑦', [(SI, 'double lawHoursOutput = LaborSupply.LawHoursOutput(World.WorkHours);', 'double lawHoursOutput = 1.0;')]),
    ('m9 届きから行政の足り具合を外す', '③', [(ES, REACH, 'Politics.RuleReach(region)')]),
    ('m10 計器の倍を農業労働の財にも掛ける', '計器T7', [(LW, 'if (goodId == Catalog.LaborId) cap *= rec.LawMul;', 'cap *= rec.LawMul;')]),
]


def rd(p):
    return open(p, 'rb').read().decode('utf-8')


def wr(p, s):
    open(p, 'wb').write(s.encode('utf-8'))


def gate(cls, name):
    for k, v in GATE.items():
        if name.startswith(k):
            return v
    return '計器' + name.split('_')[0] if cls == 'InstrumentsLaborCap' else name


def run(tree, art, filt=FILT):
    b = subprocess.run(['dotnet', 'build', tree + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], capture_output=True)
    if b.returncode:
        o = b.stdout.decode('utf-8', 'replace')
        return 'ビルド失敗', '', '\n'.join(sorted({x[:250] for x in o.splitlines() if 'error' in x})[:3])
    t = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', filt], capture_output=True)
    o = t.stdout.decode('utf-8', 'replace')
    red = {}
    for m in re.finditer(r'失敗 PriceOfBread\.Tests\.(\w+?)Tests\.([^\s\[(]+)[^\n]*\n\s*エラー メッセージ:\s*\n((?:(?!\s*スタック トレース).*\n){1,4})', o):
        red.setdefault(gate(m[1], m[2]), ' '.join(x.strip() for x in m[3].splitlines())[:300])
    tail = [x.strip() for x in o.splitlines() if '合計:' in x]
    return ' '.join(sorted(red)) or '無し', (tail or ['?' + o[-300:]])[-1], '\n'.join(f'{k}：{v}' for k, v in sorted(red.items()))


rows = []
for name, want, edits in MUT:
    orig = {p: rd(T + '/' + p) for p in {e[0] for e in edits}}
    s = dict(orig)
    bad = [o[:40] for p, o, n in edits if orig[p].count(o) != 1]
    if bad:
        rows.append((name, want, '置けない：' + '・'.join(bad), '', ''))
        print(rows[-1], flush=True)
        continue
    for p, o, n in edits:
        s[p] = s[p].replace(o, n)
    try:
        for p in s:
            wr(T + '/' + p, s[p])
        r = run(T, ART + '/m')
    finally:
        for p in orig:
            wr(T + '/' + p, orig[p])
    rows.append((name, want) + r)
    print(name, '｜予言', want, '｜見た', r[0], r[2] if 'ビルド' in r[0] else '', flush=True)
wr(OLD + '/PriceOfBread.Tests/LawHoursFactoryOnlyTests.cs', rd(T + '/PriceOfBread.Tests/LawHoursFactoryOnlyTests.cs'))
rows.append(('mold 着手前のコミット（何もしない実装）', '③ ④ ⑤ ⑦ ⑧ ⑨') + run(OLD, ART + '/o', 'FullyQualifiedName~PriceOfBread.Tests.LawHoursFactoryOnlyTests.'))
print(rows[-1][:3], flush=True)
with open(OUT, 'w', encoding='utf-8', newline='\n') as w:
    w.write('突然変異\t予言の赤\t見た赤\t件数\n')
    for r in rows:
        w.write('\t'.join(r[:4]) + '\n')
    w.write('\n赤の文（門ごとに 1 件）\n')
    for r in rows:
        w.write('## ' + r[0] + '\n' + r[4] + '\n')
