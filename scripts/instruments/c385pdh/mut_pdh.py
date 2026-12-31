"""(2417) c385pdh 突然変異の台本。
使い方：python -I -X utf8 mut_pdh.py <使い捨ての木（この枝の写し）> <着手前のコミットの木の写し> <隔離ビルドの道> <出力の表>
使い捨ての木の SimCore へ 1 つずつ入れ、予定の盤のクラスだけを回し、赤になった試験と予定（事前登録 measurements/m2417_20261230_prereg_pdh.txt [4]）を並べて、元へ戻す。mold は着手前の木に試験 2 枚を置いて回す（何もしない実装）。"""
import re, subprocess, sys
T, OLD, ART, OUT = sys.argv[1:5]
S = 'PriceOfBread.SimCore/'; SIM = S + 'Simulation.cs'
CAP = 'double capacity = CapacityOf(capacityBaseline, World, sanitation, World.FoodFill, healthcare);'
LIV = 'double living = CapacityOf(1.0, World, SanitationMean(World), 1.0, CareTerm(World, out _));'
LAW = '(1.0 + 0.015 * (12.0 - World.WorkHours.Hours()))'
SHARE = '(World.AllPops().Where(p => p.ClassId == PopClass.Worker).Sum(p => p.Size) / World.TotalPopulation)'
OC, NH, FO = 'OpeningCapacityTests', 'LawHoursNotHealthTests', 'LawHoursFactoryOnlyTests'
CAPT, ANCT, COLT = '労働時間の法が違っても扶養力と人口は同じ', '労働時間の法が違っても開幕に置く元の人口は同じ', '計器の列は法の段の番号を書く'
MUT = [   # 名・回すクラス・赤になるはずの試験（1 つ残らず赤で当たり）・緑のはずの行・字の置き換え
    ('m0 壊さない（対照）', (OC, NH, FO), (), (), []),
    ('m1 人口の段だけ ×0.97 を戻す', (OC,), ('T2', 'T5'), (), [(SIM, CAP, CAP.replace('= CapacityOf', '= 0.97 * CapacityOf'))]),
    ('m2 法を読む倍を人口の段だけへ戻す', (OC, NH), ('T2', 'T5', CAPT + '(workers: 0', CAPT + '(workers: 900'), (ANCT,), [(SIM, CAP, CAP.replace('= CapacityOf', f'= {LAW} * CapacityOf'))]),
    ('m3 法を読む倍を開幕の割り戻しだけへ戻す', (OC, NH), ('T1', 'T6', 'T8b', 'T8c', ANCT + '(workers: 0', ANCT + '(workers: 900'), (CAPT,), [(SIM, LIV, LIV.replace('= CapacityOf', f'= {LAW} * CapacityOf'))]),
    ('m4 生産の側の法の倍も消す', (FO,), ('八時間の法は届いた割合だけ',), (), [(S + 'EconomyStep.cs', 'if (s.GoodId == Catalog.LaborId) boost *= lawHoursMul;', '')]),
    ('m5 健康の得を工場労働者の割合に付け替えて残す', (NH,), (CAPT + '(workers: 900',), (CAPT + '(workers: 0', ANCT), [(SIM, CAP, CAP.replace('= CapacityOf', f'= (1.0 + 0.015 * (12.0 - World.WorkHours.Hours()) * {SHARE}) * CapacityOf'))]),
    ('m6 計器の列へ法の段でなく時間を書く', (NH,), (COLT,), (CAPT, ANCT), [(S + 'Instruments/InstrumentsScalars.cs', 'I((int)w.WorkHours),', 'F(w.WorkHours.Hours()),')]),
]
rd = lambda p: open(p, 'rb').read().decode('utf-8')
wr = lambda p, s: open(p, 'wb').write(s.encode('utf-8'))


def run(tree, art, classes):
    b = subprocess.run(['dotnet', 'build', tree + '/PriceOfBread.Tests', '-c', 'Release', '--disable-build-servers', '--artifacts-path', art, '-v', 'q', '-nologo'], capture_output=True)
    if b.returncode: return None, 'ビルド失敗 ' + ' '.join(sorted({x[:250] for x in b.stdout.decode('utf-8', 'replace').splitlines() if 'error' in x})[:3])
    filt = '|'.join(f'FullyQualifiedName~PriceOfBread.Tests.{c}.' for c in classes)
    t = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', filt], capture_output=True)
    o = t.stdout.decode('utf-8', 'replace')
    red = sorted({m[1] for m in re.finditer(r'^\s*(?:失敗|Failed) PriceOfBread\.Tests\.\w+\.(.+?) \[', o, re.M)})
    return red, ([x.strip() for x in o.splitlines() if '合計:' in x or 'Total:' in x] or ['?' + o[-300:]])[-1]


def row(name, want, green, red, tail):
    hit = lambda k: [r for r in (red or []) if r.startswith(k)]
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
for c in (OC, NH): wr(f'{OLD}/PriceOfBread.Tests/{c}.cs', rd(f'{T}/PriceOfBread.Tests/{c}.cs'))
red, tail = run(OLD, ART + '/o', (OC, NH))
rows.append(row('mold 着手前の木（何もしない実装）', ('T1', 'T2', 'T4', 'T5', 'T6', 'T8b', 'T8c', CAPT + '(workers: 0', CAPT + '(workers: 900', ANCT + '(workers: 0', ANCT + '(workers: 900', COLT), (), red, tail)); print(rows[-1], flush=True)
open(OUT, 'w', encoding='utf-8', newline='\n').write('突然変異\t予定の赤\t見た赤\t判定\t件数\n' + '\n'.join(rows) + '\n')
