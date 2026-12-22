"""(2194) c337cn 突然変異の台本。
使い方：python -I -X utf8 mut_cn.py <使い捨ての木（この枝）> <着手前のコミットの木> <隔離ビルドの道> <出力の表>
使い捨ての木の StepCanals へ突然変異を 1 つずつ入れ、CanalRemainingCostTests を回し、赤になった試験の名と文を表に書く。
μold は着手前の木に同じ試験のファイルを置いて回す（何もしない実装）。"""
import re, subprocess, sys
T, OLD, ART, OUT = sys.argv[1:5]
N = 'PriceOfBread.SimCore/MultiNationSim.cs'; TF = 'PriceOfBread.Tests/CanalRemainingCostTests.cs'
PAY = 'opens ? amount * remaining / able : amount, w);'
SET = 'cp.BuildProgress = opens ? cp.BuildCost : cp.BuildProgress + able;'
LOOP = 'foreach (var (w, investors, amount) in payers)\n                InternationalMarket.PaySales('
SELL = 'if (!(InternationalMarket.SalesOutput(null, Catalog.LaborId, w) > 0)) continue;'
WAR = 'if (cp.Owner is { Nation: not null } cpo && w.SelfPower is { } wsp && Diplomacy.IsAtWar(wsp, cpo)) continue;'
MUT = [
    ('mu0 対照（字を変えない）', '無し', [(PAY, PAY)]),
    ('mu1 残りで割り戻さない', 'T1 T3 T4 T7', [(PAY, 'amount, w);')]),
    ('mu2 進みの足し算で開通を判定する', 'T1', [
        (LOOP, 'foreach (var (w, investors, amount) in payers)\n                cp.BuildProgress += w.FxRate * InternationalMarket.PaySales('),
        (SET, 'opens = cp.BuildProgress >= cp.BuildCost;')]),
    ('mu3 売り手の居ない国を分母に入れる', 'T3', [(SELL, '')]),
    ('mu4 為替を外す', 'T1 T2 T4', [('able += amount * w.FxRate;', 'able += amount;')]),
    ('mu5 並びの順に残りが尽きるまで払う', 'T4 T5', [
        ('bool opens = able >= remaining;', 'bool opens = able >= remaining; double left = remaining;'),
        (LOOP, 'foreach (var (w, investors, amount) in payers)\n                left -= w.FxRate * InternationalMarket.PaySales('),
        (PAY, 'Math.Min(amount, left / w.FxRate), w);')]),
    ('mu6 建設費 0 の守りを外す', 'T6', [('if (!(cp.BuildCost > 1e-9)) continue;', '')]),
    ('mu7 交戦の門を外す', 'T7', [(WAR, '')]),
]
def rd(p): return open(p, 'rb').read().decode('utf-8')
def wr(p, s): open(p, 'wb').write(s.encode('utf-8'))
def run(tree, art):
    b = subprocess.run(['dotnet', 'build', tree + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], capture_output=True)
    if b.returncode:
        o = b.stdout.decode('utf-8', 'replace'); return 'ビルド失敗', '', '\n'.join(sorted({l[:250] for l in o.splitlines() if 'error' in l})[:3])
    t = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', 'FullyQualifiedName~CanalRemainingCostTests'], capture_output=True)
    o = t.stdout.decode('utf-8', 'replace')
    red = {}
    for m in re.finditer(r'失敗 PriceOfBread\.Tests\.CanalRemainingCostTests\.(T\d+)_[^\s(]*(?:\(nations: (\d+)\))?[^\n]*\n\s*エラー メッセージ:\s*\n((?:(?!\s*スタック トレース).*\n){1,4})', o):
        red.setdefault(m[1], []).append((m[2], ' '.join(x.strip() for x in m[3].splitlines())[:230]))
    tail = [l.strip() for l in o.splitlines() if '合計:' in l]
    names = ' '.join(k + ('（%s か国）' % '・'.join(sorted(a for a, _ in v if a)) if v[0][0] else '') for k, v in sorted(red.items()))
    return names or '無し', (tail or ['?' + o[-300:]])[-1], '\n'.join(f'{k}：{v[0][1]}' for k, v in sorted(red.items()))
rows = []
for name, want, edits in MUT:
    p = T + '/' + N; orig = rd(p); s = orig
    bad = [o[:40] for o, _ in edits if orig.count(o) != 1]
    if bad: rows.append((name, want, '置けない：' + '・'.join(bad), '', '')); continue
    for o, n in edits: s = s.replace(o, n)
    try: wr(p, s); r = run(T, ART + '/m')
    finally: wr(p, orig)
    rows.append((name, want) + r); print(name, r[0], flush=True)
wr(OLD + '/' + TF, rd(T + '/' + TF))
rows.append(('muold 着手前のコミット（何もしない実装）', 'T1 T2 T3 T4 T6 T7') + run(OLD, ART + '/o')); print(rows[-1][2])
with open(OUT, 'w', encoding='utf-8', newline='\n') as w:
    w.write('突然変異\t予言の赤\t見た赤\t件数\n')
    for r in rows: w.write('\t'.join(r[:4]) + '\n')
    w.write('\n赤の文（試験ごとに 1 件）\n')
    for r in rows: w.write('## ' + r[0] + '\n' + r[4] + '\n')
