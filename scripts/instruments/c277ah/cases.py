# (1950) 合成 3 組：python -I -X utf8 cases.py <ident_check.py のパス> <リポジトリの根>
import sys, os, importlib.util
src, root = sys.argv[1], sys.argv[2]
spec = importlib.util.spec_from_file_location('ic', src); ic = importlib.util.module_from_spec(spec); spec.loader.exec_module(ic)
M = os.path.join(root, 'measurements'); T = os.environ.get('C277_TMP', '.')
def rd(n): return open(os.path.join(M, n), 'rb').read().split(b'\n')
def sub(lines, old, new):
    n = [i for i, l in enumerate(lines) if old in l]; assert len(n) == 1, (old, n)
    r = list(lines); r[n[0]] = new; return r
def wr(name, lines):
    p = os.path.join(T, name); open(p, 'wb').write(b'\n'.join(lines)); return p
b43, p43 = rd('b10_20261216_m1943_ins'), 'b5_20261216_m1943'
b47 = rd('b10_20261216_m1947_ins')
new_i = wr('new_i', sub(b43, '★赤 ハーネス不合格'.encode(), '  緑 ハーネス不合格: 0/5（許容≤5 %＝0.2試合）'.encode()))
new_ii = wr('new_ii', sub(b47, '未達 列強・再現率'.encode(), '  合格 列強・再現率: 50.0 %（参照8カ国）　前回比 +16.3 pt'.encode()))
new_iii = wr('new_iii', open(new_ii, 'rb').read().split(b'\n') + ['  緑 新しい見出しの番人: 1'.encode()])
res = {}
for name, new, plain, base, want in (('(i)', new_i, 'b5_20261216_m1943', 'b10_20261216_m1943_ins', 0), ('(ii)', new_ii, 'b5_20261216_m1947', 'b10_20261216_m1947_ins', 0), ('(iii)', new_iii, 'b5_20261216_m1947', 'b10_20261216_m1947_ins', 1)):
    ic.FAILS.clear(); ic.OUT.clear()
    ic.cmp_report_sub(name, new, os.path.join(M, plain), os.path.join(M, base))
    got = len(ic.FAILS); print(name, '不一致' if got else '新しい行 0', got, '予言どおり' if (got > 0) == (want > 0) else '予言と違う')
