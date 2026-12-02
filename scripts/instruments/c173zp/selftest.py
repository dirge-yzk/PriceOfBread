# (1549) check_routekm.py の自己試験（使い捨ての表を D:/PoB_work/c173zp_work に作る）。期待：正常 0・routeKm 以外の 1 欄の破壊 1・大圏割れ 1・行の欠け 1。
import subprocess, sys, os
d = 'D:/PoB_work/c173zp_work/self'; os.makedirs(d, exist_ok=True)
H = 'quarter\tfromRegion\ttoRegion\tfromNation\ttoNation\tmovedKPerQuarter\tgreatCircleKm\trouteKm\n'
base = H + '1\ta\tb\tX\tY\t1\t100\t150\n2\ta\tc\tX\tY\t2\t200\t300\n'
def w(n, s): open(f'{d}/{n}', 'wb').write(s.encode('utf-8'))
w('base.tsv', base)
w('ok.tsv', H + '1\ta\tb\tX\tY\t1\t100\t120\n2\ta\tc\tX\tY\t2\t200\tnan\n')
w('bad_col.tsv', H + '1\ta\tb\tX\tY\t9\t100\t120\n2\ta\tc\tX\tY\t2\t200\tnan\n')
w('bad_gc.tsv', H + '1\ta\tb\tX\tY\t1\t100\t50\n2\ta\tc\tX\tY\t2\t200\tnan\n')
w('bad_row.tsv', H + '1\ta\tb\tX\tY\t1\t100\t120\n')
exp = {'ok': 0, 'bad_col': 1, 'bad_gc': 1, 'bad_row': 1}; bad = 0
for k, e in exp.items():
    r = subprocess.run([sys.executable, '-X', 'utf8', '-I', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'check_routekm.py'), f'{d}/base.tsv', f'{d}/{k}.tsv'], capture_output=True, text=True, encoding='utf-8')
    print(k, r.returncode, 'OK' if r.returncode == e else 'NG', r.stdout.strip()); bad += r.returncode != e
sys.exit(1 if bad else 0)
