# (1851) c252cr：突然変異（ident_check.py の写しを壊して selftest_cr.py を回し、赤の試験の名を出す）
import os, sys, subprocess, tempfile, shutil
HERE = os.path.dirname(os.path.abspath(__file__))
SRC = open(os.path.join(HERE, '..', 'ident', 'ident_check.py'), encoding='utf-8', newline='').read()
MUTS = {
    'mu1 CR を除かない': ("x.rstrip(b'\\r') == y.rstrip(b'\\r')", "x == y"),
    'mu2 値の列も伏せる': ("for i in rc:\n                    r[i] = _mask_route(r[i])", "for i in range(n):\n                    r[i] = re.sub(r'\\d+', '#', r[i])"),
    'mu3 ファイル名も伏せる': ("return _ROUTE_NUM_RE.sub(r'\\1:#', v)", "return re.sub(r'^[A-Za-z0-9_]+\\.cs:\\d+', '#', v)"),
}
for name, (old, new) in MUTS.items():
    assert old in SRC, name
    d = tempfile.mkdtemp(prefix='c252cr_mut_')
    open(os.path.join(d, 'ident_check.py'), 'w', encoding='utf-8', newline='').write(SRC.replace(old, new, 1))
    env = dict(os.environ, IDENT_DIR=d)
    r = subprocess.run([sys.executable, '-I', '-X', 'utf8', os.path.join(HERE, 'selftest_cr.py')], capture_output=True, env=env)
    out = r.stdout.decode('utf-8', 'replace').splitlines()
    print(name, '→ rc', r.returncode)
    for l in out:
        if l.startswith('赤') or l.startswith('試験'): print('   ', l)
    shutil.rmtree(d, ignore_errors=True)
