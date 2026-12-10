"""(1765) c227sm 突然変異。python -I -X utf8 mut_sm.py  写しを作って check_sm.py を回し、赤（終了コード 1）を確かめる。"""
import os, sys, subprocess, tempfile
HERE = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(HERE, '..', 'm167', 'an_steam.py'), encoding='utf-8').read()
muts = {
 'mu1 旧の式': ("    return 0.0 if h <= 0 else m / (1 + m / h)", "    return h * m / (1 + m)"),
 'mu2 下側を記録へ': ("if r >= 10 or r <= 0.1: return 'NG', r", "if r >= 10: return 'NG', r"),
}
d = tempfile.mkdtemp(dir=os.environ.get('MUT_DIR'))
for k, (o, n) in muts.items():
    assert src.count(o) == 1, k
    p = os.path.join(d, 'an_steam.py'); open(p, 'w', encoding='utf-8', newline='').write(src.replace(o, n))
    r = subprocess.run([sys.executable, '-I', '-X', 'utf8', os.path.join(HERE, 'check_sm.py'), p], capture_output=True, encoding='utf-8')
    print(k, 'rc=%d' % r.returncode, r.stdout.strip())
