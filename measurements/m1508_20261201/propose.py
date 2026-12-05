# 使い捨て：survey2.py の出力の〈引けない〉〈注だけ〉の錨ごとに、今のコードの行の候補か、名がコードから消えたコミットを調べて表にする。
#   python -X utf8 propose.py <repo> <survey.tsv> <出力.tsv>
import sys, re, subprocess, collections
repo, sv, out = sys.argv[1:4]
NL = chr(10); TAB = chr(9)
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
def git(*a):
    return subprocess.run(['git', '-C', repo, '-c', 'core.quotepath=off'] + list(a), capture_output=True).stdout.decode('utf-8', errors='replace')
def code_hits(tok, rev, d):   # [(path, 行, 字)]＝.cs は注の外に tok がある行だけ・他は全部
    r = []
    a = ['grep', '-F', '-n', '-e', tok] + ([rev] if rev else []) + ['--', d]
    for l in git(*a).split(NL):
        if not l: continue
        if rev: l = l.split(':', 1)[1]
        p, n, t = l.split(':', 2)
        if '/history/' in p or p.endswith('.md'): continue
        if p.endswith('.cs') and tok not in key(t): continue
        r.append((p, int(n), t))
    return r
memo = {}
def remover(tok, d):
    k = (tok, d)
    if k not in memo:
        hs = [h for h in git('log', '-S' + tok, '--format=%H', '--', d).split(NL) if h]
        res = None
        for h in hs:
            if code_hits(tok, h + '^', d): res = h; break
        memo[k] = (res, hs[0] if hs else None)
    return memo[k]
o = open(out, 'wb')
def w(*a): o.write((TAB.join(str(x) for x in a) + NL).encode('utf-8'))
for l in open(sv, 'rb').read().decode('utf-8').split(NL):
    c = l.split(TAB)
    if len(c) < 4 or c[0] == '形': continue
    cls, rid, a, path = c[0], c[1], c[2], c[3]
    m = re.match(r'^([^:]+):(\d+):(.+)$', a)
    fn, ln, tok = m.group(1), int(m.group(2)), m.group(3)
    if fn == 'Program.cs': d = 'PriceOfBread.Runner'
    elif path.startswith('PriceOfBread.SimCore/') or path == 'ファイル無し': d = 'PriceOfBread.SimCore'
    else: d = path.rsplit('/', 1)[0]
    now = code_hits(tok, None, d)
    base = fn.split('/')[-1]
    same = [h for h in now if h[0].split('/')[-1] == base or (fn == 'Program.cs' and h[0].endswith('Runner/Program.cs'))]
    if now:
        pick = same or now
        if cls == '注だけ' and same: pick = sorted(same, key=lambda h: abs(h[1] - ln))
        cand = ' '.join(f"{h[0].split('/')[-1]}:{h[1]}" for h in pick[:6])
        w(rid, a, cls, '有', len(pick), cand, pick[0][2].strip()[:110])
    else:
        h, newest = remover(tok, d)
        hh = h or newest
        subj = git('log', '-1', '--format=%h %ad %s', '--date=short', hh).strip()[:150] if hh else ''
        w(rid, a, cls, '消' if h else '注の字', 0, '', subj)
o.close()
