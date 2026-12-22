"""(2209) c340cs 突然変異の台本（形は c339sb/mut_sb.py の写し）。
使い方：python -I -X utf8 mut_cs.py <使い捨ての木（この枝）> <着手前のコミットの木> <隔離ビルドの道> <出力の表>
使い捨ての木の Simulation.cs へ突然変異を 1 つずつ入れ、CapitalistHouseholdTests を回し、赤になった試験の名と文を表に書く。muold は着手前の木に同じ試験を置く（何もしない実装）。"""
import re, subprocess, sys
T, OLD, ART, OUT = sys.argv[1:5]
F = 'PriceOfBread.SimCore/Simulation.cs'; C = 'PriceOfBread.Tests/CapitalistHouseholdTests.cs'
HOME = '        // SetAdultFemaleShare〔履歴 Simulation.cs#69〕\n'
COL = '        clergy.SetAdultFemaleShare(0.10); engineer.SetAdultFemaleShare(0.02);   // 職業POPの女性比'
def lines_out(s, a, n):   # a から始まる n 行を消す
    i = s.index(a); j = i
    for _ in range(n): j = s.index('\n', j) + 1
    assert s[i:j].count('SetAdultFemaleShare(') >= n and s.count(a) == 1; return s[:i] + s[j:]
def ins(a, t):
    def f(s): assert s.count(a) == 1; return s.replace(a, t + a)
    return f
def home_all(s):
    i = s.index(HOME) + len(HOME); return s[:i] + lines_out(s[i:], '        clergy.SetAdultFemaleShare(0.10); engineer.SetAdultFemaleShare(0.02);\n', 3)
MUT = [
    ('mu0 対照（字を変えない）', '無し', lambda s: s),
    ('mu1 本国の資本家の 0.20 を戻す', 'T1 T2', ins(HOME, '        bourgeois.SetAdultFemaleShare(0.20);\n')),
    ('mu2 海外の器の資本家の 0.20 を戻す', 'T3', ins(COL, '        bourgeois.SetAdultFemaleShare(0.20);\n')),
    ('mu3 本国の使用人の 0.75 を戻す', 'T2 T5', ins(HOME, '        servant.SetAdultFemaleShare(0.75);\n')),
    ('mu4 本国の資本家を 0.40 にする', 'T1 T2', ins(HOME, '        bourgeois.SetAdultFemaleShare(0.40);\n')),
    ('mu5 海外の器の使用人の 0.75 を戻す', 'T6', ins(COL, '        servant.SetAdultFemaleShare(0.75);\n')),
    ('mu6 本国の SetAdultFemaleShare の行を全部消す', 'T4', home_all),
    ('mu7 海外の器の SetAdultFemaleShare の行を全部消す', 'T4', lambda s: lines_out(s, COL, 3)),
]
def rd(p): return open(p, 'rb').read().decode('utf-8')
def wr(p, s): open(p, 'wb').write(s.encode('utf-8'))
def run(tree, art):
    b = subprocess.run(['dotnet', 'build', tree + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], capture_output=True)
    if b.returncode:
        o = b.stdout.decode('utf-8', 'replace'); return 'ビルド失敗', '', '\n'.join(sorted({l[:250] for l in o.splitlines() if 'error' in l})[:3])
    t = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', 'FullyQualifiedName~PriceOfBread.Tests.CapitalistHouseholdTests.'], capture_output=True)
    o = t.stdout.decode('utf-8', 'replace'); red = {}
    for m in re.finditer(r'失敗 PriceOfBread\.Tests\.CapitalistHouseholdTests\.([^\s\[(]+)[^\n]*\n\s*エラー メッセージ:\s*\n((?:(?!\s*スタック トレース).*\n){1,4})', o):
        red.setdefault(m[1].split('_')[0], ' '.join(x.strip() for x in m[2].splitlines())[:260])
    tail = [l.strip() for l in o.splitlines() if '合計:' in l]
    return ' '.join(sorted(red)) or '無し', (tail or ['?' + o[-300:]])[-1], '\n'.join(f'{k}：{v}' for k, v in sorted(red.items()))
rows = []; src = rd(T + '/' + F)
for name, want, f in MUT:
    new = f(src); assert (new == src) == name.startswith('mu0')
    wr(T + '/' + F, new)
    try: r = run(T, ART + '/m')
    finally: wr(T + '/' + F, src)
    rows.append((name, want) + r); print(name, '｜予言', want, '｜見た', r[0], r[2] if 'ビルド' in r[0] else '', flush=True)
wr(OLD + '/' + C, rd(T + '/' + C)); r = run(OLD, ART + '/o')
rows.append(('muold 着手前のコミット（何もしない実装）', 'T1 T2 T3 T5 T6') + r); print(rows[-1][:3], flush=True)
with open(OUT, 'w', encoding='utf-8', newline='\n') as w:
    w.write('突然変異\t予言の赤\t見た赤\t一致\t件数\n')
    for r in rows: w.write('\t'.join([r[0], r[1], r[2], 'はい' if r[1] == r[2] else 'いいえ', r[3]]) + '\n')
    w.write('\n赤の文（試験ごとに 1 件）\n')
    for r in rows: w.write('## ' + r[0] + '\n' + r[4] + '\n')
