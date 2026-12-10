"""(1768) c228zm an_steam.py の換算の自己点検。python -I -X utf8 check_zm.py [an_steam.py の道]（既定＝m167/an_steam.py）
  (a) 英のセルで新旧の換算が 1e-12 で一致（旧の式 m/(1+m/H) は台本の中に独立に書く）
  (b) H＜H_英 のセル（仏 1853・H＝0.20／墺 1853・H＝0.10／仏 1813・H＝0.02）で新の H' が旧より小さい・手計算の値とも一致
  (c) シミュ 0.00・換算した史実が床以上のセル（英 1913）が NG のまま
期待値は手計算の分数。赤なら終了コード 1。突然変異は mut_zm.py。"""
import sys, os, subprocess, importlib.util
HERE = os.path.dirname(os.path.abspath(__file__))
target = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, '..', 'm167', 'an_steam.py')
spec = importlib.util.spec_from_file_location('an_steam_t', target)
mod = importlib.util.module_from_spec(spec); spec.loader.exec_module(mod)
old = lambda h, m: m / (1 + m / h)
uk = [(0.70, 0.5, 1853), (0.30, 0.08, 1813), (0.50, 0.2, 1833), (0.92, 2.0, 1893)]
res = {}
res['a'] = all(abs(mod.convert(h, y) - old(h, m)) < 1e-12 for h, m, y in uk)
# 手計算：仏 1853＝0.20×(0.5/0.7)/(1+0.5/0.7)＝0.20×5/12・墺 1853＝0.10×5/12・仏 1813＝0.02×(0.08/0.30)/(1+0.08/0.30)＝0.02×4/19
cases = [(0.20, 0.5, 1853, 0.20 * 5 / 12), (0.10, 0.5, 1853, 0.10 * 5 / 12), (0.02, 0.08, 1813, 0.02 * 4 / 19)]
res['b'] = all(mod.convert(h, y) < old(h, m) - 1e-6 and abs(mod.convert(h, y) - e) < 1e-12 for h, m, y, e in cases)
out = subprocess.run([sys.executable, '-I', '-X', 'utf8', target, os.path.join(HERE, 'small_gate.txt')],
                     capture_output=True, encoding='utf-8').stdout
row = [l for l in out.splitlines() if l.startswith('  イギリス:')][0]
cell = [x for x in row.split(': ', 1)[1].split('・') if x.startswith('1913 ')][0]
res['c'] = cell.endswith('NG')
print(res)
sys.exit(0 if all(res.values()) else 1)
