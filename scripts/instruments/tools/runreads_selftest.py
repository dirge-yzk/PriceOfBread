#!/usr/bin/env python
"""runreads.py の確かめ（偽の小さい読み手で）。使い方: python -X utf8 -I runreads_selftest.py"""
import os, subprocess, sys, tempfile, shutil
H = os.path.dirname(os.path.abspath(__file__)); RR = os.environ.get('RUNREADS_PY') or os.path.join(H, 'runreads.py')
def run(tab, *args, env=None):
    p = subprocess.run([sys.executable, '-X', 'utf8', '-I', RR, tab, *args], capture_output=True, text=True, encoding='utf-8', env=env)
    return p.returncode, p.stdout, p.stderr
def table(path, rows):
    open(path, 'w', encoding='utf-8', newline='\n').write(''.join('\t'.join(r) + '\n' for r in rows))
ok = True
def chk(name, c):
    global ok; ok &= bool(c); print(('OK  ' if c else 'NG  ') + name)
T = tempfile.mkdtemp(); o = T.replace('\\', '/') + '/o'; os.makedirs(o); base = T.replace('\\', '/') + '/base'; os.makedirs(base)
open(base + '/a.txt', 'w').write('x')
fake = lambda n: f"python -I -c \"import sys;print('r{n}',*sys.argv[1:])\" {n}"
try:
    t = T + '/t1.tsv'
    table(t, [[o + '/a.txt', fake(1)], [o + '/b.txt', "python -I -c \"import sys;sys.exit(1)\""], [o + '/c.txt', fake(3)]])
    rc, out, _ = run(t); chk('1 rc=1 の行で全体が非 0', rc != 0 and '\t1\t' in out)
    table(t, [[o + '/Dup.txt', fake(1)], [o + '/./dup.txt', fake(2)]])
    rc, _, err = run(t); chk('2 大文字小文字・道の書き方だけ違う出力を走る前に拒む', rc == 2 and '同じ出力' in err and not os.path.exists(o + '/Dup.txt'))
    table(t, [[T + '/nodir/x.txt', fake(1)]]); rc, _, err = run(t); chk('2b 出力のフォルダ無しを拒む', rc == 2)
    rows = [[o + f'/p{i}.txt', fake(i)] for i in range(3)]; table(t, rows)
    got = {}
    for j in ('1', '4'):
        assert run(t, '-j', j)[0] == 0
        got[j] = [open(o + f'/p{i}.txt', 'rb').read() for i in range(3)]
    chk('4 -j 1 と -j 4 で出力がバイト一致', got['1'] == got['4'] and all(got['1']))
    c = T + '/cache'; rb = [[o + '/q.txt', fake(7), 'base=' + base]]; table(t, rb)
    rc, out, _ = run(t, '--cache', c); chk('3a 初回は計算（置き無し）', rc == 0 and '計算し直した' in out)
    rc, out, _ = run(t, '--cache', c); chk('5 鍵が合えば使い回す', rc == 0 and '置いた結果を使った' in out)
    open(base + '/b.txt', 'w').write('yy')
    rc, out, _ = run(t, '--cache', c); chk('3 基準が変われば使わず計算し直す', rc == 0 and '計算し直した' in out and '使った' not in out)
    rc, out, _ = run(t, '--cache', c); chk('3b 置き直した後は再び使い回す', '置いた結果を使った' in out)
    table(t, [[o + '/q.txt', fake(8), 'base=' + base]])
    rc, out, _ = run(t, '--cache', c); chk('3c 台本（命令）が変われば計算し直す', '計算し直した' in out)
    table(t, [[o + '/n.txt', 'echo $NO_SUCH_NAME_XYZ']])
    rc, _, err = run(t); chk('① 環境に無い名を走る前に拒む', rc == 2 and 'NO_SUCH_NAME_XYZ' in err and not os.path.exists(o + '/n.txt'))
    table(t, [[o + '/pf.txt', 'false | cat']]); rc, _, _ = run(t); chk('② pipefail の行が落ちる', rc != 0)
    bf = base + '/same.bin'; open(bf, 'w').write('AAAA'); st0 = os.stat(bf); c2 = T + '/cache2'
    table(t, [[o + '/s.txt', 'cat ' + base + '/*.bin', 'base=' + base]]); run(t, '--cache', c2)
    open(bf, 'w').write('BBBB'); os.utime(bf, ns=(st0.st_atime_ns, st0.st_mtime_ns))
    rc, out, _ = run(t, '--cache', c2); chk('③ 同じ大きさで書き換え時刻を戻しても計算し直す', rc == 0 and '計算し直した' in out and open(o + '/s.txt').read().strip() == 'BBBB')
    table(t, [[o + '/m1.txt', 'echo 1 > ' + o + '/side.txt'], [o + '/m2.txt', 'echo 2 > ' + o + '/Side.txt']])
    rc, _, err = run(t); chk('④ 脇の出力の重なりを拒む', rc == 2 and '脇の出力' in err)
finally: shutil.rmtree(T, ignore_errors=True)
print('ALL OK' if ok else 'FAILED'); sys.exit(0 if ok else 1)
