# (2181) statkit.py の突然変異：照合や欠けの扱いを 1 つずつ外した写しで selftest を回し、終了コード 1（不合格）になることを記録する。
# 使い方：python -I -X utf8 scripts/instruments/c334zs/mut_statkit.py   （標準出力が記録。元の statkit.py は書き換えない）
import os, subprocess, sys, tempfile
here = os.path.dirname(os.path.abspath(__file__))
src = os.path.join(here, '..', 'tools', 'statkit.py')
orig = open(src, 'rb').read().decode('utf-8')
MUTS = [
    ('M1 読み手の照合 5〜10 の不一致を積まない', "            if not ok: bad.append('%s が合わない（%s）' % (name, txt))", "            if False: bad.append('%s が合わない（%s）' % (name, txt))"),
    ('M2 照合 2（CARD の sha256）を外す', "if hashlib.sha256(open(mm.group(1), 'rb').read()).hexdigest() != hashlib", "if False and hashlib.sha256(open(mm.group(1), 'rb').read()).hexdigest() != hashlib"),
    ('M3 落ちた段（stages.txt の rc）を読む', "if st is not None and rcs.get(st, '0') != '0':", "if False:"),
    ('M4 Traceback のファイルを読む', "if 'Traceback (most recent call last)' in txt:", "if False:"),
    ('M5 国債の不履行の国の和の行が無くても値を使う', "        else: vals['nation_default'] = d\n", "        vals['nation_default'] = d\n"),
    ('M6 空洞化の件数の行が無くても値を使う', "        else: vals['hollow_1_10'] = cnt\n", "        vals['hollow_1_10'] = cnt\n"),
    ('M7 戦争の TOTAL の行が無くても値を使う', "        if keep: vals['wars'] = w\n", "        vals['wars'] = w\n"),
    ('M8 人口の跳びの見出しが無くても値を使う', "        else: vals['pop_jump_rows'] = cnt\n", "        vals['pop_jump_rows'] = cnt\n"),
]
bad = 0
for nm, a, c in MUTS:
    if orig.count(a) != 1: print('赤 %s：置き換える箇所が 1 つでない（%d）' % (nm, orig.count(a))); bad += 1; continue
    d = tempfile.mkdtemp(prefix='statkit_mut_')
    p = os.path.join(d, 'statkit.py')
    open(p, 'wb').write(orig.replace(a, c).encode('utf-8'))
    r = subprocess.run([sys.executable, '-I', '-X', 'utf8', p, 'selftest'], capture_output=True)
    out = r.stdout.decode('utf-8', 'replace').split('\n')
    reds = [l for l in out if l.startswith('赤')]
    ok = r.returncode == 1 and len(reds) > 0
    print('%s %s：終了コード %d・赤 %d 件（%s）' % ('緑' if ok else '赤', nm, r.returncode, len(reds), (reds[0][:60] if reds else '')))
    if not ok: bad += 1
r = subprocess.run([sys.executable, '-I', '-X', 'utf8', src, 'selftest'], capture_output=True)
print('元の statkit.py の selftest：終了コード %d' % r.returncode)
print('突然変異 %s（%d 本中 取り逃し %d）' % ('全て捕まった' if bad == 0 and r.returncode == 0 else '取り逃しあり', len(MUTS), bad))
sys.exit(0 if bad == 0 and r.returncode == 0 else 1)
