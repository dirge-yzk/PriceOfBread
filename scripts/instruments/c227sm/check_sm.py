"""(1765) c227sm an_steam.py の換算の自己点検。python -I -X utf8 check_sm.py [an_steam.py の道]（既定＝m167/an_steam.py）
  (a) H＝1 のセルで新旧の換算が一致（1853：m＝0.5 → 0.5/1.5）
  (b) 0＜H＜1 のセルで新の H' が旧の H×m/(1+m) より大きい（1853・H＝0.7／1813・H＝0.30）
  (c) シミュ 0.00・換算した史実が床以上のセル（英 1913）が NG のまま
期待値は手計算（m/(1+m/H) の分数）で置く。赤なら終了コード 1。突然変異は mut_sm.py。"""
import sys, os, subprocess, importlib.util
HERE = os.path.dirname(os.path.abspath(__file__))
target = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, '..', 'm167', 'an_steam.py')
spec = importlib.util.spec_from_file_location('an_steam_t', target)
mod = importlib.util.module_from_spec(spec); spec.loader.exec_module(mod)
old = lambda h, y: h * mod.M[y] / (1 + mod.M[y])
res = {}
res['a'] = abs(mod.convert(1.0, 1853) - 0.5 / 1.5) < 1e-12
res['b'] = all(mod.convert(h, y) > old(h, y) + 1e-9 for h, y in [(0.7, 1853), (0.30, 1813), (0.5, 1833)]) \
    and abs(mod.convert(0.7, 1853) - 0.5 / (1 + 0.5 / 0.7)) < 1e-12
out = subprocess.run([sys.executable, '-I', '-X', 'utf8', target, os.path.join(HERE, 'small_gate.txt')],
                     capture_output=True, encoding='utf-8').stdout
row = [l for l in out.splitlines() if l.startswith('  イギリス:')][0]
cell = [x for x in row.split(': ', 1)[1].split('・') if x.startswith('1913 ')][0]
res['c'] = cell.endswith('NG')
print(res)
sys.exit(0 if all(res.values()) else 1)
