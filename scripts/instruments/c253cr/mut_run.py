# (1851) c252cr：突然変異（ident_check.py の写しを壊して selftest_cr.py を回し、赤の試験の名を出す）
import os, sys, subprocess, tempfile, shutil
HERE = os.path.dirname(os.path.abspath(__file__))
SRC = open(os.path.join(HERE, '..', 'ident', 'ident_check.py'), encoding='utf-8', newline='').read()
MUTS = {
    'mu1 CR を除かない': ("x.rstrip(b'\\r') == y.rstrip(b'\\r')", "x == y"),
    'mu2 値の列も伏せる（基準と腕の両方）': [("pt = tuple(pm)\n", "pt = tuple(pm)\n                r[4] = ''\n"), ("q = list(r)\n", "q = list(r); q[4] = ''\n")],
    'mu3 伏せる対象を全ての経路の欄へ広げる（守りも外す）': [("if m2 == v + '?':", "if True:"), ("if q[i] in strict or not _arm_maskable(q[i]):", "if False:")],   # 下の組で守りも外す
    'mu4 写像が使えない時の守りを外す': ("    if not CEARN['base'] or not CEARN['root'] or not (CEARN['tree'] or CEARN['arm_commit']):\n        return False\n    try:\n        with open(pa, encoding='utf-8', newline='') as fa, open(pb, encoding='utf-8', newline='') as fb:\n            ra, rb = csv.reader(fa, delimiter='\\t'), csv.reader(fb, delimiter='\\t')\n            ha, hb = next(ra, None), next(rb, None)\n            if not ha or ha != hb:\n                return False\n            rc = [i for i, c in enumerate(ha) if c in route_cols]\n            if not rc:\n                return False\n            n = len(ha)\n            masks", "    try:\n        with open(pa, encoding='utf-8', newline='') as fa, open(pb, encoding='utf-8', newline='') as fb:\n            ra, rb = csv.reader(fa, delimiter='\\t'), csv.reader(fb, delimiter='\\t')\n            ha, hb = next(ra, None), next(rb, None)\n            if not ha or ha != hb:\n                return False\n            rc = [i for i, c in enumerate(ha) if c in route_cols]\n            if not rc:\n                return False\n            n = len(ha)\n            masks"),
    'mu5 sameline の守りを外す': ("if q[i] in strict or not _arm_maskable", "if not _arm_maskable"),   # (1862) 新しい規則のもとでも S8 が赤のまま＝strict は包まれない
    'mu7 腕の側の制限を外す（全部伏せる）': ("or not _arm_maskable(q[i]):", "or False:"),
    'mu8 (a) 基準の行の写し先を許す': ("if ln in image or not 1 <=", "if not 1 <="),
    'mu9 (b) 行数の外を許す': [("or not 1 <= ln <= len(lines) - (1 if lines and lines[-1] == b'' else 0):", "or False:"), ("    t = lines[ln - 1]\n", "    t = lines[ln - 1] if 0 < ln <= len(lines) else b'x'\n")],
    'mu10 (c) 注と空の行を許す': ("    return bool(t) and not t.startswith(b'//')", "    return True"),
    'mu6 ファイル名も伏せる': ("return _ROUTE_NUM_RE.sub(r'\\1:#', v)", "return re.sub(r'^[A-Za-z0-9_]+\\.cs:\\d+', '#', v)"),
}
for name, spec in MUTS.items():
    pairs = spec if isinstance(spec, list) else [spec]
    src2 = SRC
    for old, new in pairs:
        assert old in src2, name
        src2 = src2.replace(old, new, 1)
    d = tempfile.mkdtemp(prefix='c252cr_mut_')
    open(os.path.join(d, 'ident_check.py'), 'w', encoding='utf-8', newline='').write(src2)
    env = dict(os.environ, IDENT_DIR=d)
    r = subprocess.run([sys.executable, '-I', '-X', 'utf8', os.path.join(HERE, 'selftest_cr.py')], capture_output=True, env=env)
    out = r.stdout.decode('utf-8', 'replace').splitlines()
    print(name, '→ rc', r.returncode)
    for l in out:
        if l.startswith('赤') or l.startswith('試験'): print('   ', l)
    shutil.rmtree(d, ignore_errors=True)
