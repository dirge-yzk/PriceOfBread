# (1891) c262lq：台帳の全行へ refresh_col13.guard を当てて、同じ型（名が汎用・道の最初のファイルが錨と違う）の行を数える（読むだけ）。
# 使い方：python -I -X utf8 scan_guard.py <台帳> <uses.tsv>
import csv, os, re, sys, importlib.util
here = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(here, '..', 'c261lc'))
src = open(os.path.join(here, '..', 'c261lc', 'refresh_col13.py'), encoding='utf-8').read().split('src, uses, dst')[0]
ns = {'__file__': os.path.join(here, '..', 'c261lc', 'refresh_col13.py')}; exec(compile(src, 'rc', 'exec'), ns)
U = {r[0]: r for r in list(csv.reader(open(sys.argv[2], encoding='utf-8'), delimiter='\t'))[1:]}
n = 0; hand = 0; rows = []
for l in open(sys.argv[1], 'rb').read().decode('utf-8').split('\n'):
    if not re.match(r'^\| S\d\d-', l): continue
    c = [x.strip() for x in l.strip().strip('|').split('|')]
    if len(c) != 13 or c[0] not in U: continue
    n += 1; g = ns['guard'](c, U[c[0]])
    if g:
        h = '手で' in c[12]; hand += h; rows.append((c[0], g, '手の印あり' if h else '印なし'))
print('行', n, '守りに当たる', len(rows), '（手の印あり', hand, '）')
print('汎用の名', sum(1 for r in rows if r[1].startswith('錨の名が汎用')), '・最初のファイルが錨と違う', sum(1 for r in rows if r[1].startswith('道の最初')))
for r in rows: print(*r)
