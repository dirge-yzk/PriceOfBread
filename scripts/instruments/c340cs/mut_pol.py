"""(2209) c340cs 幕府の試験の突然変異。使い方：python -I -X utf8 mut_pol.py <使い捨ての木> <隔離ビルドの道> <出力の表>"""
import re, subprocess, sys
T, ART, OUT = sys.argv[1:4]; N = '宗教教育のままの幕府は倒れず_国民の意識は公教育の幕府より低い'
P = T + '/PriceOfBread.SimCore/Politics.cs'; Q = T + '/PriceOfBread.Tests/PolityTests.cs'
LAW = '        reformed.World.EducationLaw = EducationLaw.Public; reformed.World.Policy.EducationLaw = EducationLaw.Public;'
MUT = [('nu0 対照（字を変えない）', '緑', P, None, None),
       ('nu1 識字→意識の変換を公教育も 0.15 にする', '赤', P, 'EducationLaw.Public => 1.0,', 'EducationLaw.Public => 0.15,'),
       ('nu2 公教育の腕の教育の法を替えない', '赤', Q, LAW, '')]
rows = []
for name, want, f, a, b in MUT:
    src = open(f, 'rb').read(); new = src
    if a: assert src.count(a.encode()) == 1, name; new = src.replace(a.encode(), b.encode())
    open(f, 'wb').write(new)
    try:
        r = subprocess.run(['dotnet', 'build', T + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART, '-v', 'q', '-nologo'], capture_output=True)
        if r.returncode: rows.append((name, want, 'ビルド失敗', r.stdout.decode('utf-8', 'replace')[-300:])); continue
        r = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', ART, '--filter', 'FullyQualifiedName~PolityTests.宗教教育のままの幕府'], capture_output=True)
    finally: open(f, 'wb').write(src)
    o = r.stdout.decode('utf-8', 'replace'); m = re.search(r'エラー メッセージ:\s*\n\s*(.*)', o); t = [l.strip() for l in o.splitlines() if '合計:' in l]
    rows.append((name, want, '赤' if '失敗 PriceOfBread' in o else '緑' if t and '合格:     1' in t[-1] else '？', (m[1].strip() if m else '') + ' ｜ ' + (t or ['?'])[-1])); print(rows[-1], flush=True)
with open(OUT, 'w', encoding='utf-8', newline='\n') as w:
    w.write(f'試験 {N}\n突然変異\t予言\t見た\t一致\t文と件数\n')
    for r in rows: w.write('\t'.join([r[0], r[1], r[2], 'はい' if r[1] == r[2] else 'いいえ', r[3]]) + '\n')
