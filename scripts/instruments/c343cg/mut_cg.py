"""(2223) c343cg 突然変異の台本。
使い方：python -I -X utf8 mut_cg.py <使い捨ての木（この枝）> <着手前のコミットの木> <隔離ビルドの道> <出力の表>
world.json へ突然変異を 1 つずつ入れ、G1（NationModelTests の試験）と G2（清のほかの国の開幕の人数が着手前の木とビットで同じ）を見る。
G2 は OpeningDumpTests.cs.txt を両方の木に置いて書き出し、突き合わせる。清の人数は同じ書き出しから数え、表に並べる。"""
import os, re, subprocess, sys
T, OLD, ART, OUT = sys.argv[1:5]
HERE = os.path.dirname(os.path.abspath(__file__)); J = 'PriceOfBread.SimCore/world.json'; X = 'PriceOfBread.Tests/NationModelTests.cs'; Y = 'PriceOfBread.Tests/OpeningDumpTests.cs'
def rd(p): return open(p, 'rb').read()
def block(name, a, b):
    def f(s):
        i = s.index(f'"name": "{name}"'); j = s.index('"provinces"', i); k = s[i:j]; assert k.count(a) == 1, (k.count(a), a); return s[:i] + k.replace(a, b) + s[j:]
    return f
JP = re.search(r'"nobility": (\d+)', (lambda s: s[s.index('"name": "日本"'):])(rd(T + '/' + J).decode('utf-8')))[1]
MUT = [('mu0 対照（字を変えない）', '無し', lambda s: s),
       ('mu1 nobility を 14000 へ戻す', 'G1', block('清', '"nobility": 9400', '"nobility": 14000')),
       ('mu2 clergyFrac を消す（既定の 0.40）', 'G1', block('清', '   "clergyFrac": 0.1064,\n', '')),
       ('mu3 peasant を 290000 のまま', 'G1', block('清', '"peasant": 294600', '"peasant": 290000')),
       ('mu4 日本の nobility を 1 増やす', 'G2', block('日本', f'"nobility": {JP}', f'"nobility": {int(JP) + 1}'))]
def run(tree, art, dump):
    env = dict(os.environ, POB_CG_DUMP=dump)
    if os.path.exists(dump): os.remove(dump)
    b = subprocess.run(['dotnet', 'build', tree + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], capture_output=True)
    if b.returncode: return 'ビルド不可', b.stdout.decode('utf-8', 'replace')[-600:], ''
    t = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', 'FullyQualifiedName~NationModelTests.清の開幕の聖職者は|FullyQualifiedName~OpeningDumpTests.'], capture_output=True, env=env)
    o = t.stdout.decode('utf-8', 'replace'); red = '失敗 PriceOfBread.Tests.NationModelTests.清の開幕の聖職者は' in o
    m = re.search(r'エラー メッセージ:\s*\n((?:(?!\s*スタック トレース).*\n){1,5})', o)
    return ('G1' if red else ''), next((l.strip() for l in o.splitlines() if '合計:' in l), '?' + o[-300:]), ' '.join(x.strip() for x in m[1].splitlines()) if m else ''
def read(d):
    q = {}; other = []
    for l in open(d, encoding='utf-8'):
        v = l.rstrip('\n').split('\t')
        if v[0] == '清':
            for k in (v[3], '計'): q[k] = q.get(k, 0) + float(v[5])
            q['貯蓄'] = q.get('貯蓄', 0) + float(v[7]) / 1e6
            if v[2] == '0': q['耕地'] = q.get('耕地', 0) + float(v[6])
        else: other.append(tuple(v[:5]))
    return q, other
fmt = lambda q: f"聖職者 {q['6']:.1f}・貴族 {q['0']:.1f}・使用人 {q['12']:.1f}・総人口 {q['計']:.1f}・兵 {q['5']:.1f}・耕地 {q['耕地']:.0f}・貯蓄 {q['貯蓄']:.1f} 百万"
dst = rd(HERE + '/OpeningDumpTests.cs.txt')
for t in (T, OLD): open(t + '/' + Y, 'wb').write(dst)
old_test = rd(OLD + '/' + X); open(OLD + '/' + X, 'wb').write(rd(T + '/' + X))
D = os.path.dirname(os.path.abspath(OUT)) if False else ART
os.makedirs(D, exist_ok=True)
ro = run(OLD, ART + '/o', D + '/dump_old.tsv'); q0, o0 = read(D + '/dump_old.tsv'); open(OLD + '/' + X, 'wb').write(old_test)
rows = []
for i, (name, want, g) in enumerate(MUT):
    raw = rd(T + '/' + J); new = g(raw.decode('utf-8')).encode('utf-8'); assert (new == raw) == (i == 0)
    open(T + '/' + J, 'wb').write(new)
    try: r = run(T, ART + '/m', D + f'/dump_{i}.tsv')
    finally: open(T + '/' + J, 'wb').write(raw)
    if r[0] == 'ビルド不可': print(name, r); sys.exit(1)
    q, o = read(D + f'/dump_{i}.tsv'); bad = sum(a != b for a, b in zip(o, o0)) + abs(len(o) - len(o0))
    seen = ' '.join(x for x in (r[0], 'G2' if bad else '') if x) or '無し'
    rows.append((name, want, seen, r[1], fmt(q), f'ほかの国の層 {len(o)}・違う数 {bad}', r[2])); print(rows[-1], flush=True)
rows.append(('muold 着手前のコミットの木（何もしない実装）', 'G1', ro[0] or '無し', ro[1], fmt(q0), f'ほかの国の層 {len(o0)}（比べる元）', ro[2])); print(rows[-1])
with open(OUT, 'w', encoding='utf-8', newline='\n') as w:
    w.write('突然変異\t予言の赤\t見た赤\t一致\t件数\t清の開幕（千人・手の数と比べる）\tG2\t赤の文\n')
    for r in rows: w.write('\t'.join([r[0], r[1], r[2], 'はい' if r[1] == r[2] else 'いいえ', *r[3:]]) + '\n')
