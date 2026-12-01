# 読むだけ：名ごとに〈注の外の字が SimCore から消えたコミット〉を引く（(1508) propose.py の remover の型を写した・(1518) c168zk）
#   python -X utf8 remover.py <repo> <名> [<名> ...]
#   出力：名 TAB 今の注の外の件数 TAB 消したコミットの短い SHA TAB 日付 TAB 件名（引けなければ —）
import sys, subprocess
repo = sys.argv[1]
NL = chr(10); TAB = chr(9)
D = 'PriceOfBread.SimCore'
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
def code_hits(tok, rev):
    n = 0
    for l in git('grep', '-F', '-n', '-e', tok, rev, '--', D).split(NL):
        if not l: continue
        l = l.split(':', 1)[1]
        p, _, t = l.split(':', 2)
        if '/history/' in p or p.endswith('.md'): continue
        if p.endswith('.cs') and tok not in key(t): continue
        n += 1
    return n
for tok in sys.argv[2:]:
    now = code_hits(tok, 'HEAD')
    res = None
    for h in [h for h in git('log', '-S' + tok, '--format=%H', '--', D).split(NL) if h]:
        if code_hits(tok, h + '^'): res = h; break
    if res: print(tok, now, git('log', '-1', '--format=%h%x09%ad%x09%s', '--date=short', res).strip()[:170], sep=TAB)
    else: print(tok, now, '—', sep=TAB)
