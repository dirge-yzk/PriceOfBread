"""(2214) c341lt 突然変異の台本（形は c340cs/mut_cs.py の写し）。
使い方：python -I -X utf8 mut_lt.py <使い捨ての木（この枝）> <着手前のコミットの木> <隔離ビルドの道> <出力の表>
使い捨ての木の SimCore へ突然変異を 1 つずつ入れ、L1〜L3（ConservationTests）と L4（廃止の名簿の番人）を回し、赤になった試験の名と文を表に書く。muold は着手前の木に ConservationTests だけを置く（何もしない実装）。"""
import re, subprocess, sys
T, OLD, ART, OUT = sys.argv[1:5]
P = 'PriceOfBread.SimCore/Politics.cs'; C = 'PriceOfBread.SimCore/Coefficients.cs'; X = 'PriceOfBread.Tests/ConservationTests.cs'
AT = '        if (OldGuardDispossessed(target))\n'
HEAD = ('        if (target is Polity.Republic or Polity.ProletarianDictatorship or Polity.Anarchy)\n        {\n'
        '            var o = new List<Pop>(); var m = new List<Pop>(); var amt = new List<double>(); double ms = 0, sum = 0;\n'
        '            foreach (var p in w.AllPops()) { if (p.Closed && !p.IsSoldier && p.Size > 0) o.Add(p); if (IsMassPop(p)) { m.Add(p); ms += p.Size; } }\n')
def add(body): return lambda s: sub(s, AT, HEAD + body + '        }\n' + AT)
def sub(s, a, b):
    assert s.count(a) == 1, (s.count(a), a[:60]); return s.replace(a, b)
FLOOR = '            if (floor is { } fl && (int)w.LandReform < (int)fl)'
MUT = [
    ('mu0 対照（字を変えない）', P, '無し', lambda s: s),
    ('mu1 人口の側だけ戻す（失脚した層の 0.25 を殺す）', P, 'L1 L2', add('            foreach (var p in o) sum += p.Size * 0.25;\n            w.KillPops(o, null, sum, violent: true);\n')),
    ('mu2 貯蓄の側だけ戻す（0.25 を大衆へ）', P, 'L1 L2', add('            foreach (var p in o) { double z = Math.Max(0, p.Savings.Value) * 0.25; amt.Add(z); sum += z; }\n            World.Transfer((w, o), (w, m, null), sum, TreasuryCat.OtherIn, fromWeights: amt);\n')),
    ('mu3 国債の側だけ戻す（保有の 0.25 を大衆へ）', P, 'L1', add('            MoneyStock bonds = default;\n            foreach (var p in o) { var z = p.BondHoldings * 0.25; p.BondHoldings -= z; bonds += z; }\n            foreach (var p in m) p.BondHoldings += bonds * (p.Size / ms);\n')),
    ('mu4 土地改革の床を消す', P, 'L3', lambda s: sub(s, FLOOR, '            if (false && floor is { } fl && (int)w.LandReform < (int)fl)')),
    ('mu5 国債の帳消しを消す', P, 'L2', lambda s: sub(s, '        if (target is Polity.ProletarianDictatorship or Polity.Anarchy) Fiscal.RepudiateDebt(w, c);\n', '')),
    ('mu6 失脚の判定から共和を外す', P, 'L3', lambda s: sub(s, 'target is Polity.ConstitutionalMonarchy or Polity.Republic\n        or ', 'target is Polity.ConstitutionalMonarchy\n        or ')),
    ('mu7 係数 RevolutionTerror を戻す', C, 'L4', lambda s: sub(s, '    public double CivilWarLandslideRatio', '    public double RevolutionTerror = 0.25;\n    public double CivilWarLandslideRatio')),
]
def rd(p): return open(p, 'rb').read()
def run(tree, art, flt):
    b = subprocess.run(['dotnet', 'build', tree + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], capture_output=True)
    if b.returncode:
        o = b.stdout.decode('utf-8', 'replace'); return 'ビルド失敗', '', '\n'.join(sorted({l[:250] for l in o.splitlines() if 'error' in l})[:3])
    t = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', flt], capture_output=True)
    o = t.stdout.decode('utf-8', 'replace'); red = {}
    for m in re.finditer(r'失敗 PriceOfBread\.Tests\.(\w+)\.([^\s\[(]+)([^\n]*)\n\s*エラー メッセージ:\s*\n((?:(?!\s*スタック トレース).*\n){1,6})', o):
        k = 'L4' if m[1] == 'RetiredNameRosterTests' else m[2].split('_')[0]
        red.setdefault(k, []).append((m[2] + re.sub(r' \[.*', '', m[3])).strip() + '：' + ' '.join(x.strip() for x in m[4].splitlines())[:300])
    tail = [l.strip() for l in o.splitlines() if '合計:' in l]
    return ' '.join(sorted(red)) or '無し', (tail or ['?' + o[-300:]])[-1], '\n'.join(f'{k}｜{x}' for k, v in sorted(red.items()) for x in v)
F = 'FullyQualifiedName~PriceOfBread.Tests.ConservationTests.L'
rows = []
for name, f, want, g in MUT:
    raw = rd(T + '/' + f); src = raw.decode('utf-8'); crlf = '\r\n' in src; s = src.replace('\r\n', '\n')
    new = g(s); assert (new == s) == name.startswith('mu0')
    open(T + '/' + f, 'wb').write((new.replace('\n', '\r\n') if crlf else new).encode('utf-8'))
    try: r = run(T, ART + '/m', F + '|FullyQualifiedName~PriceOfBread.Tests.RetiredNameRosterTests.')
    finally: open(T + '/' + f, 'wb').write(raw)
    rows.append((name, want) + r); print(name, '｜予言', want, '｜見た', r[0], r[1], r[2] if 'ビルド' in r[0] else '', flush=True)
open(OLD + '/' + X, 'wb').write(rd(T + '/' + X)); r = run(OLD, ART + '/o', F)
rows.append(('muold 着手前のコミット（何もしない実装）', 'L1 L2') + r); print(rows[-1][:4], flush=True)
with open(OUT, 'w', encoding='utf-8', newline='\n') as w:
    w.write('突然変異\t予言の赤\t見た赤\t一致\t件数\n')
    for r in rows: w.write('\t'.join([r[0], r[1], r[2], 'はい' if r[1] == r[2] else 'いいえ', r[3]]) + '\n')
    w.write('\n赤の文\n')
    for r in rows: w.write('## ' + r[0] + '\n' + r[4] + '\n')
