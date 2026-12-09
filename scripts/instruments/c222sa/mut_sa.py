# (1746) c222sa 突然変異の台本：使い捨ての木に 1 つずつ変異を当て、試験の組を名指しで回し、門ごとの赤と緑を表にする。
#   python -I -X utf8 mut_sa.py <使い捨ての木> <隔離ビルドの道> <出力の表>
#   変異：μ1 犯罪に (1−NeedFill) を戻す・μ2 一党支配の門に満足度の平均を戻す・μ3 失望の s を 1.0 に固定・μ4 World に MeanSatisfactionPol を戻す。
#   (1746) 後半（追記 1）：μ5 天命に満足度の水準を戻す・μ6 協力度に満足度の水準を戻す・μ7 犯罪の母体（率の分子）を全ての POP へ戻す・μ8 協力度を Clamp(−闘争度) へ戻す。
#   各変異の前に木をきれいに戻す（バイトで読み書き・元の中身を写して戻す）。μ0＝変異なし（全て緑の対照）。
import sys, subprocess, re, os

tree, art, out = sys.argv[1], sys.argv[2], sys.argv[3]
S = tree + '/PriceOfBread.SimCore/'
MUTS = [
    ('mu0', None, None, None),
    ('mu1', S + 'Crime.cs', b'criminal += p.Size * p.Militancy;', b'criminal += p.Size * p.Militancy * (1.0 - p.NeedFill);'),
    ('mu2', S + 'Politics.cs', b'maxSeat > c.PartyDominanceThreshold.Value)', b'maxSeat > c.PartyDominanceThreshold.Value && NationalScore.MeanSatisfaction(w) < 0.43)'),
    ('mu3', S + 'Politics.cs', b'double s = p.NeedFill;', b'double s = 1.0;'),
    ('mu4', S + 'World.cs', b'    public double ReformistPower { get; internal set; }', b'    public double MeanSatisfactionPol { get; internal set; }\n    public double ReformistPower { get; internal set; }'),
    ('mu5', S + 'Politics.cs', b'double dmLiving = -c.WantWeight * AvgMassLivingWant(w);', b'double dmLiving = 0.6 * (NationalScore.MeanSatisfaction(w) - 0.16) / 0.84;'),
    ('mu6', S + 'CrownParliament.cs', b'-c.WantWeight * Politics.AvgMassLivingWant(w) - Politics.AvgMassMilitancy(w)', b'(NationalScore.MeanSatisfaction(w) - 0.14) / 0.86 - Politics.AvgMassMilitancy(w)'),
    ('mu7', S + 'Crime.cs', b'if (Politics.IsMassPop(p)) criminal += ', b'criminal += '),
    ('mu8', S + 'CrownParliament.cs', b'-c.WantWeight * Politics.AvgMassLivingWant(w) - Politics.AvgMassMilitancy(w)', b'-Politics.AvgMassMilitancy(w)'),
]
TESTS = ['T1_', 'T2_', 'T3_', 'T4_', 'T5_','RetiredNameRosterTests.廃止した名を読む行の数は名簿の許可表のとおり']
FILTER = 'FullyQualifiedName~SatisfactionAbolitionTests|FullyQualifiedName~RetiredNameRosterTests'
rows = []
for name, path, old, new in MUTS:
    orig = None
    if path:
        orig = open(path, 'rb').read()
        o, n = old, new
        if b'\r\n' in orig: o = o.replace(b'\n', b'\r\n'); n = n.replace(b'\n', b'\r\n')
        assert orig.count(o) == 1, (name, orig.count(o))
        open(path, 'wb').write(orig.replace(o, n))
    try:
        b = subprocess.run(['dotnet', 'build', tree + '/PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '--artifacts-path', art],
                           capture_output=True, text=True, encoding='utf-8', errors='replace')
        if b.returncode != 0:
            rows.append((name, 'BUILD_FAIL', '')); continue
        t = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '--artifacts-path', art, '--no-build',
                            '--filter', FILTER], capture_output=True, text=True, encoding='utf-8', errors='replace')
        txt = t.stdout + t.stderr
        failed = set(re.findall(r'失敗 PriceOfBread\.Tests\.(\S+)', txt)) | set(re.findall(r'Failed PriceOfBread\.Tests\.(\S+)', txt))
        summ = re.findall(r'(失敗:\s*\d+、合格:\s*\d+[^\n]*)', txt)
        cells = []
        for k in TESTS:
            red = any(k in f for f in failed)
            cells.append(k.rstrip('_') + '=' + ('赤' if red else '緑'))
        rows.append((name, ' '.join(cells), summ[-1] if summ else 'no-summary'))
    finally:
        if path: open(path, 'wb').write(orig)
with open(out, 'w', encoding='utf-8', newline='\n') as f:
    f.write('# (1746) c222sa 突然変異（使い捨ての木 ' + tree + '・名指しの --filter ' + FILTER + '）\n')
    for r in rows: f.write('\t'.join(r) + '\n')
print(open(out, encoding='utf-8').read())
