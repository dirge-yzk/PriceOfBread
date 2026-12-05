# 使い捨て：台帳の全ての錨を今の作業ツリーで読み、(a) 引けない錨 (b) 注にしか名の無い行を指す錨 を並べる
#   python -X utf8 survey2.py <repo> <台帳 md> <出力.tsv>
import sys, re, collections, subprocess
repo, md, out = sys.argv[1:4]
SKIP = ('/*', '@"', '"""', '$"')
def key(s):
    s = s.rstrip(chr(13))
    if any(t in s for t in SKIP): return s.strip()
    i, n, q = 0, len(s), None
    while i < n:
        ch = s[i]
        if q:
            if ch == chr(92): i += 2; continue
            if ch == q: q = None
        elif ch in ('"', "'"): q = ch
        elif s[i:i + 2] == '//': return s[:i].strip()
        i += 1
    return s.strip()
NL = chr(10)
tracked = [p for p in subprocess.run(['git', '-C', repo, '-c', 'core.quotepath=off', 'ls-files'], capture_output=True).stdout.decode('utf-8').split(NL) if p]
tset = set(tracked)
byname = collections.defaultdict(list)
for p in tracked: byname[p.split('/')[-1]].append(p)
class L(dict):
    def __missing__(self, p):
        self[p] = open(repo + '/' + p, 'rb').read().decode('utf-8-sig', errors='replace').split(NL); return self[p]
files = L()
class K(dict):
    def __missing__(self, p):
        self[p] = [key(t) for t in files[p]]; return self[p]
keys = K()
SIM = [p for p in tracked if p.startswith('PriceOfBread.SimCore/') and p.endswith('.cs')]
def resolve(fn):
    if '/' in fn: return fn if fn in tset else None
    c = [p for p in byname.get(fn, []) if p.startswith('PriceOfBread.SimCore/')] or byname.get(fn, [])
    return c[0] if c else None
text = open(md, 'rb').read().decode('utf-8')
o = open(out, 'wb')
def w(*a): o.write((chr(9).join(str(x) for x in a) + NL).encode('utf-8'))
for l in text.split(NL):
    if not re.match(r'^\| S\d\d-', l): continue
    cells = [c.strip() for c in l.strip().strip('|').split('|')]
    if cells[4] in ('—', ''): continue
    for a in cells[4].split(';'):
        a = a.strip()
        if not a: continue
        m = re.match(r'^([^:]+):(\d+):(.+)$', a)
        if not m: w('形', cells[0], a); continue
        fn, ln, tok = m.group(1), int(m.group(2)), m.group(3)
        p = resolve(fn)
        ok = bool(p) and 1 <= ln <= len(files[p]) and tok in files[p][ln - 1]
        iscs = bool(p) and p.endswith('.cs')
        incode = ok and (not iscs or tok in keys[p][ln - 1])
        if ok and incode: continue
        same = [i + 1 for i, k in enumerate(keys[p] if iscs else files[p]) if tok in k] if p else []
        allc = sum(1 for q in SIM for k in keys[q] if tok in k)
        others = sorted(set(q.split('/')[-1] for q in SIM if q != p and any(tok in k for k in keys[q])))
        cmt = sum(1 for q in SIM for i, t in enumerate(files[q]) if tok in t and tok not in keys[q][i])
        w('注だけ' if ok else '引けない', cells[0], a, p or 'ファイル無し', 'same=' + ','.join(map(str, same[:8])) + ('…' if len(same) > 8 else ''), 'code=%d' % allc, 'cmt=%d' % cmt, ' '.join(others[:6]))
o.close()
