# (2136) --cost-unit-allow の門 G1〜G5：実例の .cost を cmp_cost に直に掛ける（期待は G ごとに FAILS の有無で書く）
import sys, importlib.util, os, re
R, CK = sys.argv[1], sys.argv[2]   # R＝リポジトリの根（measurements を読む）・CK＝測る ident_check.py（突然変異の写しも渡せる）
spec = importlib.util.spec_from_file_location('ic', CK); ic = importlib.util.module_from_spec(spec); spec.loader.exec_module(ic)
new = R + '/measurements/b5_20261221_m2131.cost'; old = R + '/measurements/b5_20261220_m2125.cost'
W = sys.argv[3]; os.makedirs(W, exist_ok=True)
t = open(new, encoding='utf-8').read()
m = re.search(r'^(  生産：生産者×月\t)(\d+)', t, re.M)
cnt = W + '/new_count_changed.cost'
open(cnt, 'w', encoding='utf-8', newline='').write(t[:m.start(2)] + str(int(m.group(2)) + 1) + t[m.end(2):])
A = ('生産：生産者×月', '0.48553'); B = ('線 B：財ごとの作り', '0.10554')
cases = [('G1 宣言なし', new, [], True), ('G2 2 行を宣言', new, [A, B], False), ('G3 1 行だけ宣言', new, [A], True),
         ('G4 件数を 1 つ変え 2 行を宣言', cnt, [A, B], True), ('G5 旧の単価を偽って宣言', new, [('生産：生産者×月', '0.40000'), B], True)]
bad = 0
for name, n, ua, expect_fail in cases:
    ic.FAILS.clear(); ic.MISSING.clear(); ic.OUT.clear()
    ic.cmp_cost(name, n, old, [], ua)
    got = bool(ic.FAILS or ic.MISSING)
    print(('OK ' if got == expect_fail else 'NG ') + name + '：' + ('不一致' if got else '一致') + '（期待 ' + ('不一致' if expect_fail else '一致') + '）')
    print('\n'.join(('    ' + l) for l in ic.OUT[-4:]))
    bad += got != expect_fail
print('門の赤 ' + str(bad) + ' 本'); sys.exit(1 if bad else 0)
