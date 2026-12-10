"""(1761) c226ns 突然変異 μ1〜μ3 を an_steam.py の写し（作業フォルダ）に作って check_ns.py を回す。全て赤（終了コード 1）が期待。
μ1 下側の NG を記録へ下げる（tr の形）→(a)・μ2 床を外す→(b)・μ3 外れを可へ戻す→(d)。python -I -X utf8 mutate_ns.py <作業フォルダ>"""
import sys, os, subprocess
HERE = os.path.dirname(os.path.abspath(__file__)); W = sys.argv[1]
src = open(os.path.join(HERE, '..', 'm167', 'an_steam.py'), encoding='utf-8').read()
MUT = {
 'mu1': ("if r >= 10 or r <= 0.1: return 'NG', r", "if r >= 10: return 'NG', r"),
 'mu2': ("if s < floor and h < floor: return '可', None", "if False: return '可', None"),
 'mu3': ("return None if m is None else h * m / (1 + m)", "return h * (m or 0) / (1 + (m or 0))"),
}
for k, (a, b) in MUT.items():
    assert src.count(a) == 1, k
    p = os.path.join(W, f'an_steam_{k}.py'); open(p, 'w', encoding='utf-8', newline='').write(src.replace(a, b))
    r = subprocess.run([sys.executable, '-I', '-X', 'utf8', os.path.join(HERE, 'check_ns.py'), p], capture_output=True, encoding='utf-8')
    print(k, '赤' if r.returncode == 1 else f'緑(rc={r.returncode})', r.stdout.strip(), r.stderr.strip()[-200:])
