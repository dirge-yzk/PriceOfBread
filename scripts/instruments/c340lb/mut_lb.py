"""(2210) c340lb 突然変異の台本。
使い方：python -I -X utf8 mut_lb.py <使い捨ての木（この枝）> <着手前のコミットの木> <隔離ビルドの道> <出力の表>
使い捨ての木の SimCore へ突然変異を 1 つずつ入れ、門の試験の 4 クラスを回し、赤になった試験の名と文を表に書く。
mold は着手前の木に LaborBaseTests だけを置いて回す（何もしない実装）。"""
import re, subprocess, sys
T, OLD, ART, OUT = sys.argv[1:5]
LS, ES, MD = 'PriceOfBread.SimCore/LaborSupply.cs', 'PriceOfBread.SimCore/EconomyStep.cs', 'PriceOfBread.SimCore/Model.cs'
CL = ['LaborBaseTests', 'LaborWeightTests', 'InstrumentsLaborCapTests', 'DormantIdentityTests']
FILT = '|'.join('FullyQualifiedName~PriceOfBread.Tests.%s.' % c for c in CL)
DIV = 'boost *= work / laborBase;'
HB = 'AdultWork(Pop.StdAgesRef, c, c.FemalePartBase, c.FemaleHandLaborWeight);'
FLD = ('    public Share InitialFertileShare = new Share(-1.0);', '    public double InitialWork = -1.0;\n    public Share InitialFertileShare = new Share(-1.0);')
MUT = [
    ('mu0 対照（字を変えない）', '無し', []),
    ('mu1 割る数を手作業と技師で取り違える', 'B2 B3 B4 B5 B6', [(ES, 'double laborBase = lwW ? handBase : engineerBase;', 'double laborBase = lwW ? engineerBase : handBase;')]),
    ('mu2 手作業の基準の女の重みを 1 に', 'B2 B4 B5', [(LS, HB, 'AdultWork(Pop.StdAgesRef, c, c.FemalePartBase, 1.0);')]),
    ('mu3 層ごとの記憶を戻す（最初の月の働き手で割る）', 'B1 B2 B5', [(MD,) + FLD, (ES, DIV, 'if (lpop.InitialWork < 0) lpop.InitialWork = work; boost *= work / System.Math.Max(1e-9, lpop.InitialWork);')]),
    ('mu4 技師の基準を標準の男女半々で作る（設計の式のまま）', 'B3', [(LS, 'AdultWork(EngineerAges, c, c.FemalePartBase, 1.0);', 'AdultWork(Pop.StdAgesRef, c, c.FemalePartBase, 1.0);')]),
    ('mu5 技師の大人の女の割合の定数を 0.05 に', 'B3', [(LS, 'EngineerAdultFemaleShare = 0.02;', 'EngineerAdultFemaleShare = 0.05;')]),
    ('mu6 基準に子の労働 1 を入れる', 'B2 B4 B5 B6', [(LS, HB, HB[:-1] + ' + Pop.StdShare(10, 15) * c.ChildHandLaborWeight;')]),
    ('mu7 手作業の基準をその月の動力の割合で作る', 'B2', [(ES, 'double laborBase = lwW ? handBase : engineerBase;', 'double laborBase = lwW ? LaborSupply.AdultWork(Pop.StdAgesRef, coef, coef.FemalePartBase, coef.FemaleHandLaborWeight + (1.0 - coef.FemaleHandLaborWeight) * ((lwRole[lp] & 1) != 0 ? mPow : 0.0)) : engineerBase;')]),
    ('mu8 欄 Pop.InitialWork を戻す', '廃止の名簿', [(MD,) + FLD]),
    ('mu9 技師の式が動力を読む（追記 1）', 'B2 W.T6', [(ES, 'LaborSupply.AdultWork(lpop.Ages, coef, part, 1.0)', 'LaborSupply.AdultWork(lpop.Ages, coef, part * (1.0 + mPow), 1.0)')]),
]
def rd(p): return open(p, 'rb').read().decode('utf-8')
def wr(p, s): open(p, 'wb').write(s.encode('utf-8'))
def gate(cls, name):
    if cls == 'LaborBase': return name.split('_')[0]
    if name.startswith('削除した休眠の係数は'): return '廃止の名簿'
    return {'LaborWeight': 'W', 'InstrumentsLaborCap': 'C'}.get(cls, cls) + '.' + name.split('_')[0]
def run(tree, art, filt=FILT):
    b = subprocess.run(['dotnet', 'build', tree + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], capture_output=True)
    if b.returncode:
        o = b.stdout.decode('utf-8', 'replace'); return 'ビルド失敗', '', '\n'.join(sorted({l[:250] for l in o.splitlines() if 'error' in l})[:3])
    t = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', filt], capture_output=True)
    o = t.stdout.decode('utf-8', 'replace'); red = {}
    for m in re.finditer(r'失敗 PriceOfBread\.Tests\.(\w+?)Tests\.([^\s\[(]+)[^\n]*\n\s*エラー メッセージ:\s*\n((?:(?!\s*スタック トレース).*\n){1,4})', o):
        red.setdefault(gate(m[1], m[2]), ' '.join(x.strip() for x in m[3].splitlines())[:300])
    tail = [l.strip() for l in o.splitlines() if '合計:' in l]
    return ' '.join(sorted(red)) or '無し', (tail or ['?' + o[-300:]])[-1], '\n'.join(f'{k}：{v}' for k, v in sorted(red.items()))
rows = []
for name, want, edits in MUT:
    orig = {p: rd(T + '/' + p) for p in {e[0] for e in edits}}; s = dict(orig); bad = []
    for p, o, n in edits:
        if '\r\n' in orig[p]: o, n = o.replace('\n', '\r\n'), n.replace('\n', '\r\n')
        if orig[p].count(o) != 1: bad.append(o[:40])
        s[p] = s[p].replace(o, n)
    if bad: rows.append((name, want, '置けない：' + '・'.join(bad), '', '')); print(rows[-1], flush=True); continue
    try:
        for p in s: wr(T + '/' + p, s[p])
        r = run(T, ART + '/m')
    finally:
        for p in orig: wr(T + '/' + p, orig[p])
    rows.append((name, want) + r); print(name, '｜予言', want, '｜見た', r[0], r[2] if 'ビルド' in r[0] else '', flush=True)
wr(OLD + '/PriceOfBread.Tests/LaborBaseTests.cs', rd(T + '/PriceOfBread.Tests/LaborBaseTests.cs'))
rows.append(('mold 着手前のコミット（何もしない実装）', 'B1 B2 B5 B6') + run(OLD, ART + '/o', 'FullyQualifiedName~LaborBaseTests')); print(rows[-1][:3], flush=True)
with open(OUT, 'w', encoding='utf-8', newline='\n') as w:
    w.write('突然変異\t予言の赤\t見た赤\t件数\n')
    for r in rows: w.write('\t'.join(r[:4]) + '\n')
    w.write('\n赤の文（試験ごとに 1 件・W＝LaborWeightTests・C＝InstrumentsLaborCapTests）\n')
    for r in rows: w.write('## ' + r[0] + '\n' + r[4] + '\n')
