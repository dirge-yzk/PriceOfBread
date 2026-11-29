#!/usr/bin/env python
"""読み手の台本の独立な行を同時に回す共通の口（読むだけの行用）。
使い方: python -X utf8 -I runreads.py 表 [-j 4] [--log 記録.tsv] [--cwd 作業フォルダ]
表の形（タブ区切り・# で始まる行と空行は読み飛ばす）:  出力のファイル<TAB>命令
  命令は bash -c（set -o pipefail つき）で回し、標準出力と標準エラーを出力のファイルへ書く。$名・${名} は環境変数で展開し、無い名は走る前に拒む。
  3 列目（base= の使い回し）は外した＝あれば走る前に拒む。
走る前の拒み（rc=2）: 同じ出力（大文字小文字・道の書き方違いも同じ）・脇の出力（> や -o の先）の重なり・出力のフォルダ無し・無い名・3 列目。
記録（TSV）: 出力 rc 始め 終わり 秒 大きさ。どれか 1 行でも rc≠0 なら全体の rc は 1。
"""
import argparse, os, re, shutil, subprocess, sys, time
from concurrent.futures import ThreadPoolExecutor

MISSING = set()

def expand(s):
    def f(m):
        n = m.group(1) or m.group(2)
        if n in os.environ: return os.environ[n]
        MISSING.add(n); return m.group(0)
    return re.sub(r'\$(?:\{(\w+)\}|(\w+))', f, s)

SIDE = re.compile(r'(?:^|[\s;|&(])(?:\d?>>?|&>|-o)\s*(?!&)([^\s;|&<>()]+)')

def side_outs(cmd, cwd):
    r = []
    for m in SIDE.finditer(cmd):
        t = m.group(1).strip('"\'')
        if t in ('/dev/null', 'NUL'): continue
        r.append(t if os.path.isabs(t) or re.match(r'^[A-Za-z]:', t) else os.path.join(cwd, t))
    return r

def norm(p):
    return os.path.normcase(os.path.normpath(os.path.abspath(p))).replace('\\', '/').lower()

def find_bash():
    for c in (os.environ.get('RUNREADS_BASH'), r'C:\Program Files\Git\bin\bash.exe', shutil.which('bash')):
        if c and os.path.exists(c): return c
    return 'bash'

def parse(path):
    rows = []
    for i, line in enumerate(open(path, encoding='utf-8'), 1):
        line = line.rstrip('\r\n')
        if not line.strip() or line.lstrip().startswith('#'): continue
        f = line.split('\t')
        if len(f) < 2: raise SystemExit(f'表 {i} 行目: タブ区切りの 2 列が要る')
        if len(f) > 2: raise ValueError(f'表 {i} 行目: 使い回しは外した（3 列目は使えない）')
        rows.append((expand(f[0]), expand(f[1])))
    return rows

def refuse(rows):
    errs = []; seen = {}
    for out, _ in rows:
        k = norm(out)
        if k in seen: errs.append(f'同じ出力: {out} と {seen[k]}')
        else: seen[k] = out
        d = os.path.dirname(os.path.abspath(out))
        if not os.path.isdir(d): errs.append(f'出力のフォルダが無い: {d}')
    return errs

def refuse_side(rows, cwd):
    errs = []; owner = {norm(o): o for o, _ in rows}
    for o, cmd in rows:
        for t in side_outs(cmd, cwd):
            k = norm(t)
            if k == norm(o): continue
            if k in owner: errs.append(f'脇の出力が別の出力と重なる: {t}（{o} の命令）と {owner[k]}')
            else: owner[k] = t + '（' + o + ' の命令）'
    return errs

def main():
    ap = argparse.ArgumentParser(); ap.add_argument('table'); ap.add_argument('-j', type=int, default=4)
    ap.add_argument('--log'); ap.add_argument('--cwd', default=os.getcwd())
    a = ap.parse_args()
    try: rows = parse(a.table)
    except ValueError as e:
        print('拒む: ' + str(e), file=sys.stderr); return 2
    if MISSING:
        print('拒む: 環境に無い名: ' + ' '.join(sorted(MISSING)), file=sys.stderr); return 2
    cwd = os.path.abspath(a.cwd); errs = refuse(rows) + refuse_side(rows, cwd)
    if errs:
        for e in errs: print('拒む: ' + e, file=sys.stderr)
        return 2
    bash = find_bash()
    env = dict(os.environ, PYTHONUTF8='1', PYTHONIOENCODING='utf-8')
    def one(row):
        out, cmd = row; t0 = time.time()
        with open(out, 'wb') as fo:
            rc = subprocess.run([bash, '-c', 'set -o pipefail; ' + cmd], cwd=cwd, env=env, stdout=fo, stderr=subprocess.STDOUT).returncode
        return out, rc, t0, time.time(), os.path.getsize(out), ''
    with ThreadPoolExecutor(max(1, a.j)) as ex: res = list(ex.map(one, rows))
    fmt = lambda t: time.strftime('%H:%M:%S', time.localtime(t))
    lines = ['出力\trc\t始め\t終わり\t秒\t大きさ'] + [f'{o}\t{rc}\t{fmt(s)}\t{fmt(e)}\t{e-s:.1f}\t{n}' for o, rc, s, e, n, _ in res]
    txt = '\n'.join(lines) + '\n'
    if a.log: open(a.log, 'w', encoding='utf-8', newline='\n').write(txt)
    print(txt, end='')
    bad = [o for o, rc, *_ in res if rc != 0]
    if bad: print(f'rc≠0 の行 {len(bad)} 本', file=sys.stderr)
    return 1 if bad else 0

if __name__ == '__main__': sys.exit(main())
