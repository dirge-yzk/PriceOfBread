import sys,subprocess,re
repo='.'
NL=chr(10)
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
    return subprocess.run(['git','-C',repo,'-c','core.quotepath=off']+list(a),capture_output=True).stdout.decode('utf-8',errors='replace')
def hits(tok,rev):
    o=[]
    for l in git('grep','-F','-w','-n','-e',tok,rev,'--','PriceOfBread.SimCore').split(NL):
        if not l: continue
        l=l.split(':',1)[1]; p,_,t=l.split(':',2)
        if '/history/' in p or p.endswith('.md'): continue
        if p.endswith('.cs') and tok not in key(t): continue
        o.append(p.split('/')[-1])
    return o
for a in sys.argv[1:]:
    n,s=a.split('@')
    b=hits(n,s+'^'); f=hits(n,s)
    from collections import Counter
    print(n,s,'親',len(b),dict(Counter(b)),'後',len(f),dict(Counter(f)))
