import sys,subprocess,re
NL=chr(10)
def git(*a):
    return subprocess.run(['git','-C','.','-c','core.quotepath=off']+list(a),capture_output=True).stdout.decode('utf-8',errors='replace')
def cnt(txt,rev):
    return sum(1 for l in git('grep','-F','-n','-e',txt,rev,'--','PriceOfBread.SimCore').split(NL) if l and '/history/' not in l and '.md:' not in l)
for l in open(sys.argv[1],encoding='utf-8'):
    i,rid,a=l.rstrip(NL).split('\t')
    if 'の行は消えた' not in a: continue
    m=re.match(r'^—（〈(.+)〉の行は消えた＝.*・([0-9a-f]{7,40})）$',a)
    if not m: print('形',rid,a[:120]); continue
    q,s=m.groups()
    print(rid,s,cnt(q,s+'^'),cnt(q,s),q[:70],sep='\t')
