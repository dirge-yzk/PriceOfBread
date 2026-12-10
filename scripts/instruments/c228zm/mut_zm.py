"""(1768) c228zm 突然変異。python -I -X utf8 mut_zm.py  写しを作って check_zm.py を回し、赤（終了コード 1）を確かめる。"""
import os, sys, subprocess, tempfile
HERE = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(HERE, '..', 'm167', 'an_steam.py'), encoding='utf-8').read()
muts = {
 'mu1 旧の式': ("    return 0.0 if h <= 0 else h * t / (1 + t)", "    return 0.0 if h <= 0 else m / (1 + m / h)"),
 'mu2 T を国ごとの H で割る': ("    return 0.0 if h <= 0 else h * t / (1 + t)", "    return 0.0 if h <= 0 else h * (m / h) / (1 + m / h)"),
 'mu3 下側を記録へ': ("if r >= 10 or r <= 0.1: return 'NG', r", "if r >= 10: return 'NG', r"),
}
d = tempfile.mkdtemp(dir=os.environ.get('MUT_DIR'))
for k, (o, n) in muts.items():
    assert src.count(o) == 1, k
    p = os.path.join(d, 'an_steam.py'); open(p, 'w', encoding='utf-8', newline='').write(src.replace(o, n))
    r = subprocess.run([sys.executable, '-I', '-X', 'utf8', os.path.join(HERE, 'check_zm.py'), p], capture_output=True, encoding='utf-8')
    print(k, 'rc=%d' % r.returncode, r.stdout.strip())
