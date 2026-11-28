#!/usr/bin/env python
"""読み手の台本の独立な行を同時に回す共通の口（読むだけの行用）。
使い方: python -X utf8 -I runreads.py 表 [-j 4] [--cache フォルダ] [--log 記録.tsv] [--cwd 作業フォルダ]
表の形（タブ区切り・# で始まる行と空行は読み飛ばす）:
    出力のファイル<TAB>命令[<TAB>base=基準の生のフォルダ]
  命令は bash -c で回し、標準出力と標準エラーを出力のファイルへ書く。$名・${名} は環境変数で展開する（無い名はそのまま）。
  base= を付けた行は結果を --cache の置き場へ置いて使い回す。鍵＝基準の生のフォルダの道・ファイルの数・大きさの和・一番新しい更新時刻・
  ファイルごとの（道・大きさ・更新時刻・ファイル番号・中身の sha256＝16MB 超は 16 か所の抜き読み）と、命令の文字列と命令が名指す存在するファイルの sha256。鍵が合わなければ使わず計算し直す（記録の備考に「計算し直した」）。
  rc が 0 でない結果は置かない。
記録（TSV）: 出力 rc 始め 終わり 秒 大きさ 備考。どれか 1 行でも rc≠0 なら全体の rc は 1。走る前の拒み（同じ出力・出力のフォルダ無し）は rc=2。
"""
import argparse, hashlib, json, os, re, shutil, subprocess, sys, time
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

BIG = 16 << 20

def file_hash(p, size):
    h = hashlib.sha256()
    with open(p, 'rb') as f:
        if size <= BIG:
            for b in iter(lambda: f.read(1 << 20), b''): h.update(b)
        else:  # 大きい物は先頭・末尾と等間隔の 14 か所（各 1MB）だけ読む
            for i in range(16):
                f.seek(max(0, (size - (1 << 20)) * i // 15)); h.update(f.read(1 << 20))
    return h.hexdigest()

def dir_sig(d):
    ents = []; tot = 0; newest = 0
    for root, _, files in os.walk(d):
        for f in sorted(files):
            p = os.path.join(root, f)
            try: st = os.stat(p); hx = file_hash(p, st.st_size)
            except OSError: continue
            ents.append([norm(p), st.st_size, st.st_mtime_ns, st.st_ino, hx])
            tot += st.st_size; newest = max(newest, st.st_mtime_ns)
    ents.sort()
    return {'path': norm(d), 'files': len(ents), 'bytes': tot, 'newest_ns': newest, 'entries': ents}

def script_sha(cmd, cwd):
    h = hashlib.sha256(cmd.encode('utf-8'))
    for tok in re.split(r'\s+', cmd):
        tok = tok.strip('"\'')
        p = tok if os.path.isabs(tok) else os.path.join(cwd, tok)
        if tok and os.path.isfile(p):
            h.update(b'\0' + norm(p).encode()); h.update(open(p, 'rb').read())
            if p.endswith(('.py', '.sh')):  # 同じフォルダの補助の台本（import 先・source 先）も鍵に入れる
                d = os.path.dirname(os.path.abspath(p))
                for q in sorted(os.listdir(d)):
                    if q.endswith(('.py', '.sh')):
                        h.update(b'\1' + q.encode()); h.update(open(os.path.join(d, q), 'rb').read())
    return h.hexdigest()

def parse(path):
    rows = []
    for i, line in enumerate(open(path, encoding='utf-8'), 1):
        line = line.rstrip('\r\n')
        if not line.strip() or line.lstrip().startswith('#'): continue
        f = line.split('\t')
        if len(f) < 2: raise SystemExit(f'表 {i} 行目: タブ区切りの 2 列が要る')
        base = None
        if len(f) > 2:
            if not f[2].startswith('base='): raise SystemExit(f'表 {i} 行目: 3 列目は base=フォルダ')
            base = expand(f[2][5:])
        rows.append((expand(f[0]), expand(f[1]), base))
    return rows

def refuse(rows):
    errs = []; seen = {}
    for out, _, _ in rows:
        k = norm(out)
        if k in seen: errs.append(f'同じ出力: {out} と {seen[k]}')
        else: seen[k] = out
        d = os.path.dirname(os.path.abspath(out))
        if not os.path.isdir(d): errs.append(f'出力のフォルダが無い: {d}')
    return errs

def refuse_side(rows, cwd):
    errs = []; owner = {norm(o): o for o, _, _ in rows}
    for o, cmd, _ in rows:
        for t in side_outs(cmd, cwd):
            k = norm(t)
            if k == norm(o): continue
            if k in owner: errs.append(f'脇の出力が別の出力と重なる: {t}（{o} の命令）と {owner[k]}')
            else: owner[k] = t + '（' + o + ' の命令）'
    return errs

def main():
    ap = argparse.ArgumentParser(); ap.add_argument('table'); ap.add_argument('-j', type=int, default=4)
    ap.add_argument('--cache'); ap.add_argument('--log'); ap.add_argument('--cwd', default=os.getcwd())
    a = ap.parse_args()
    rows = parse(a.table)
    if MISSING:
        print('拒む: 環境に無い名: ' + ' '.join(sorted(MISSING)), file=sys.stderr); return 2
    cwd = os.path.abspath(a.cwd); errs = refuse(rows) + refuse_side(rows, cwd)
    if errs:
        for e in errs: print('拒む: ' + e, file=sys.stderr)
        return 2
    bash = find_bash()
    if a.cache: os.makedirs(a.cache, exist_ok=True)
    env = dict(os.environ, PYTHONUTF8='1', PYTHONIOENCODING='utf-8')
    def one(row):
        out, cmd, base = row; t0 = time.time(); note = ''
        key = None; cf = None
        if base and a.cache:
            key = {'base': dir_sig(base), 'script': script_sha(cmd, cwd)}
            cf = os.path.join(a.cache, hashlib.sha1((norm(out) + cmd).encode('utf-8')).hexdigest())
            if os.path.exists(cf + '.key') and os.path.exists(cf + '.out'):
                if json.load(open(cf + '.key', encoding='utf-8')) == key:
                    shutil.copyfile(cf + '.out', out); note = '置いた結果を使った'
                    return out, 0, t0, time.time(), os.path.getsize(out), note
                note = '計算し直した'
            else: note = '計算し直した(置き無し)'
        with open(out, 'wb') as fo:
            rc = subprocess.run([bash, '-c', 'set -o pipefail; ' + cmd], cwd=cwd, env=env, stdout=fo, stderr=subprocess.STDOUT).returncode
        if cf and rc == 0:
            for e in ('.key', '.out'):
                try: os.remove(cf + e)
                except OSError: pass
            shutil.copyfile(out, cf + '.tmp'); os.replace(cf + '.tmp', cf + '.out')
            json.dump(key, open(cf + '.ktmp', 'w', encoding='utf-8')); os.replace(cf + '.ktmp', cf + '.key')
        return out, rc, t0, time.time(), os.path.getsize(out), note
    with ThreadPoolExecutor(max(1, a.j)) as ex: res = list(ex.map(one, rows))
    fmt = lambda t: time.strftime('%H:%M:%S', time.localtime(t))
    lines = ['出力\trc\t始め\t終わり\t秒\t大きさ\t備考'] + [f'{o}\t{rc}\t{fmt(s)}\t{fmt(e)}\t{e-s:.1f}\t{n}\t{note}' for o, rc, s, e, n, note in res]
    txt = '\n'.join(lines) + '\n'
    if a.log: open(a.log, 'w', encoding='utf-8', newline='\n').write(txt)
    print(txt, end='')
    bad = [o for o, rc, *_ in res if rc != 0]
    if bad: print(f'rc≠0 の行 {len(bad)} 本', file=sys.stderr)
    return 1 if bad else 0

if __name__ == '__main__': sys.exit(main())
