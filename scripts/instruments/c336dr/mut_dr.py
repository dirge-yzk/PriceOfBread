"""(2189) c336dr 突然変異の台本。
使い方：python -I -X utf8 mut_dr.py <使い捨ての木（この枝）> <着手前のコミットの木> <隔離ビルドの道> <出力の表>
使い捨ての木の本体へ突然変異を 1 つずつ入れ、MiddleExitTests と MiddleExitInstrumentTests を回し、赤になった試験の名を表に書く。
μold は着手前の木に、係数の名だけ合わせた同じ試験（MiddleExitTests だけ）を置いて回す（何もしない実装）。"""
import re, subprocess, sys
T, OLD, ART, OUT = sys.argv[1:5]
M = 'PriceOfBread.SimCore/Meritocracy.cs'; I = 'PriceOfBread.SimCore/Instruments/InstrumentsMerch.cs'
TF = 'PriceOfBread.Tests/MiddleExitTests.cs'
GATE = 'if (t.Size <= Eps || !(x < 1.0)) continue;'
MUT = [
    ('mu0 対照（字を変えない）', '無し', M, GATE, GATE),
    ('mu1 旧の持ち金の線へ戻す', 'T1 T4', M, GATE,
     'double thr = 0.4 * FallAnchor(t, fallAvg, c); if (t.Size <= Eps || !(AssetPerCap(t) < thr)) continue; x = 1.0 - FallDepth(AssetPerCap(t), thr);'),
    ('mu2 出の点だけ 1.0 倍', 'T2', M, 'double x = xs[i];', 'double x = xs[i] * c.PromotionPremium;'),
    ('mu3 率×(P÷y−1)', 'T2', M, 'c.MiddleExitRatePerQuarter.Value * (1.0 - x) * t.Size', 'c.MiddleExitRatePerQuarter.Value * (1.0 / x - 1.0) * t.Size'),
    ('mu4 0÷0 の決まりを外す', 'T5', M, 'if (own <= Eps && point <= Eps) return 1.0;', ''),
    ('mu5 職人を範囲から外す', 'T6', M, GATE, 'if (t.Size <= Eps || !(x < 1.0) || i == tn + 1) continue;'),
    ('mu6 出が動かした後の x を読む', 'T7', M, 'double x = xs[i];', 'double x = AttractRatio(t, fromIncome, c);'),
    ('mu7 入りの頭打ちを外す', 'T9', M, 'gate * from.Size * Math.Min(attract - 1.0, 1.0) * minorityF', 'gate * from.Size * (attract - 1.0) * minorityF'),
    ('mu8 押し込みの列を全ての道で数える', 'T10', I, 'if (_clsRoute == ClsRtUpperFall && _clsStage == ClsStForced) a.Mid', 'a.Mid'),
]
def rd(p): return open(p, 'rb').read().decode('utf-8')
def wr(p, s): open(p, 'wb').write(s.encode('utf-8'))
def run(tree, art, name, flt):
    b = subprocess.run(['dotnet', 'build', tree + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art], capture_output=True)
    if b.returncode: return 'ビルド失敗', '', b.stdout.decode('utf-8', 'replace')
    t = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', flt], capture_output=True)
    o = t.stdout.decode('utf-8', 'replace')
    red = sorted(set(re.findall(r'失敗 PriceOfBread\.Tests\.MiddleExit(?:Instrument)?Tests\.(T\d+b?)_', o)), key=lambda s: (int(re.sub(r'\D', '', s)), s))
    tail = [l.strip() for l in o.splitlines() if '合計:' in l or 'Total:' in l]
    msg = [l.strip()[:170] for l in o.splitlines() if re.search(r'≠|出た|出した|跳んだ|動いた|違う|混ざった|数の和|Failure', l)]
    return ' '.join(red) or '無し', (tail or ['?'])[-1], '\n'.join(dict.fromkeys(msg[:6]))
rows = []
for name, want, f, o, n in MUT:
    p = T + '/' + f; orig = rd(p)
    if orig.count(o) != 1: rows.append((name, want, '置けない（字が %d か所）' % orig.count(o), '', '')); continue
    try:
        wr(p, orig.replace(o, n)); r = run(T, ART + '/m', name, 'FullyQualifiedName~MiddleExit')
    finally: wr(p, orig)
    rows.append((name, want) + r)
s = rd(T + '/' + TF); s = s[:s.index('/// <summary>(2189) merch_s の末尾の 35 列')].replace('MiddleExitRatePerQuarter', 'MiddleFallRatePerQuarter')
wr(OLD + '/' + TF, s)
rows.append(('muold 着手前のコミット（何もしない実装）', 'T1 T2 T3 T4 T5 T6 T8') + run(OLD, ART + '/o', 'old', 'FullyQualifiedName~MiddleExit'))
with open(OUT, 'w', encoding='utf-8', newline='\n') as w:
    w.write('突然変異\t予言の赤\t見た赤\t件数\n')
    for r in rows: w.write('\t'.join(r[:4]) + '\n')
    w.write('\n赤の文（頭の 6 行まで）\n')
    for r in rows: w.write('## ' + r[0] + '\n' + r[4] + '\n')
