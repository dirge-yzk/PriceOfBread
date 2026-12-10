"""(1761) c226ns an_steam.py の自己点検。python -I -X utf8 check_ns.py [an_steam.py の道]（既定＝m167/an_steam.py）
小さい入力 small_gate.txt を an_steam.py に通し、出力の行を読んで 3+1 の確かめをする（期待値は入力の手計算＝an_steam.py の式を写さない）。
  (a) シミュ 0.00・史実の換算が 0.05 以上のセル（英 1913）が NG
  (b) 両方が床の下のセル（英 1793）が 可
  (c) 比 3〜10 のセル（仏 1813＝シミュ 0.20・換算 0.02 → 比 4）が 記録
  (d) m の表に無い年は convert が None（比べから外す）
赤なら終了コード 1。突然変異は mutate_ns.py が写しを作って回す。"""
import sys, os, subprocess, importlib.util
HERE = os.path.dirname(os.path.abspath(__file__))
target = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, '..', 'm167', 'an_steam.py')
out = subprocess.run([sys.executable, '-I', '-X', 'utf8', target, os.path.join(HERE, 'small_gate.txt')],
                     capture_output=True, encoding='utf-8').stdout
rows = {l.split(':')[0].strip(): l for l in out.splitlines() if l.startswith('  ') and ': ' in l and 'NG のセル' not in l}
def cell(c, y):
    for x in rows[c].split(': ', 1)[1].split('・'):
        if x.startswith(f'{y} '): return x
res = {}
res['a'] = cell('イギリス', 1913).endswith('NG')
res['b'] = cell('イギリス', 1793).endswith('可')
res['c'] = cell('フランス', 1813).endswith('記録')
spec = importlib.util.spec_from_file_location('an_steam_t', target)
mod = importlib.util.module_from_spec(spec); spec.loader.exec_module(mod)
res['d'] = mod.convert(0.5, 1800) is None
print(res)
sys.exit(0 if all(res.values()) else 1)
