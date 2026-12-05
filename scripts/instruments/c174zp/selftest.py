# (1555) check_routekm.py の自己試験（使い捨ての表を D:/PoB_work/c174zp_work/self に作る）。
# 期待：正常 0・大圏割れ 0（外した条件）・nan 1 行 0・inf 0／routeKm 以外の 1 欄の破壊 1・行の欠け 1・全て nan 1・半分 nan 1・写しにある組が nan 1。
import subprocess, sys, os
d = 'D:/PoB_work/c174zp_work/self'; os.makedirs(d, exist_ok=True)
H = 'quarter\tfromRegion\ttoRegion\tfromNation\ttoNation\tmovedKPerQuarter\tgreatCircleKm\trouteKm\n'
N = 400
def row(i, v, a=None, b=None): return f'1\t{a or "a%d" % i}\t{b or "b%d" % i}\tX\tY\t1\t{100 + i}\t{v}\n'
def tbl(rk, extra=''):   # 400 行・行 i は a<i>→b<i>（四半期 1）・大圏 100+i。rk は {行: 値} の上書き（既定は 150+1.5i）
    return H + ''.join(row(i, rk.get(i, 150 + 1.5 * i)) for i in range(N)) + extra
def w(n, s): open(f'{d}/{n}', 'wb').write(s.encode('utf-8'))
w('base.tsv', tbl({}))
w('ok.tsv', tbl({0: 120}))
w('ok_nan.tsv', tbl({3: 'nan'}))                 # 1 行だけ nan（0.25%）・その州は他の行に出ない＝写しの外
w('ok_below.tsv', tbl({1: 40, 2: 20}))           # 大圏割れ＝通る（外した条件）
w('ok_inf.tsv', tbl({i: 'inf' for i in range(0, N, 20)}))   # inf 5%（道が無い組）＝通る
w('bad_allinf.tsv', tbl({i: 'inf' for i in range(N)}))
w('bad_mostinf.tsv', tbl({i: 'inf' for i in range(0, N, 3)} | {i: 'inf' for i in range(1, N, 3)}))   # inf 2/3（有限 1/3）
w('bad_col.tsv', tbl({0: 120}).replace('\t1\t100\t120', '\t9\t100\t120'))
w('bad_row.tsv', tbl({}).rsplit('\n', 2)[0] + '\n')
w('bad_allnan.tsv', tbl({i: 'nan' for i in range(N)}))
w('bad_mostnan.tsv', tbl({i: 'nan' for i in range(0, N, 2)}))   # 半分 nan（各行の州は別＝(c) は通り (d) の割合で落ちる）
w('base_p.tsv', tbl({}, row(0, 150, 'a0', 'b1')))
w('bad_pairnan.tsv', tbl({}, row(0, 'nan', 'a0', 'b1')))       # a0・b1 は他の行で有限＝写しにあるのに nan
exp = {'ok': 0, 'ok_nan': 0, 'ok_below': 0, 'ok_inf': 0, 'bad_col': 1, 'bad_row': 1, 'bad_allinf': 1, 'bad_mostinf': 1, 'bad_allnan': 1, 'bad_mostnan': 1, 'bad_pairnan': 1}; bad = 0
for k, e in exp.items():
    base = 'base_p.tsv' if k == 'bad_pairnan' else 'base.tsv'
    r = subprocess.run([sys.executable, '-X', 'utf8', '-I', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'check_routekm.py'), f'{d}/{base}', f'{d}/{k}.tsv'], capture_output=True, text=True, encoding='utf-8')
    print(k, r.returncode, 'OK' if r.returncode == e else 'NG', r.stdout.strip()); bad += r.returncode != e
sys.exit(1 if bad else 0)
