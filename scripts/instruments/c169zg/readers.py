# (1567) c176zl：台帳の門は scripts/instruments/c171zb/ledger_gate.py を使う。この読み手は台帳の〈読み手の数〉の注が名指す道具なので残す（c171zb は使わない）。
# 読むだけ：名ごとに、注の外に名を含む行の数を置き場ごとに数える（(1522) c169zg・台帳の門 9 の〈読み手の数〉の出どころ）
#   python -X utf8 readers.py <repo> <rev> <名> [<名> ...]
#   出力：名 TAB SimCore TAB App TAB Runner TAB Display TAB Tests（Tests と Tests.Ui の和）
#   数え方：git grep -F -w で名を単語として含む行（.cs は行末の // 注を除いた字に名がある行だけ・.axaml は行の全体）。宣言の行も数える。
#   key() は c168zk/remover.py の写し（台本は変えない＝写して使う）。
import sys, subprocess
repo, rev = sys.argv[1:3]
NL = chr(10); TAB = chr(9)
DIRS = [('SimCore', ['PriceOfBread.SimCore']), ('App', ['PriceOfBread.App']), ('Runner', ['PriceOfBread.Runner']),
        ('Display', ['PriceOfBread.Display']), ('Tests', ['PriceOfBread.Tests', 'PriceOfBread.Tests.Ui'])]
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
def hits(tok, dirs):
    n = 0
    for l in git('grep', '-F', '-w', '-n', '-e', tok, rev, '--', *dirs).split(NL):
        if not l: continue
        l = l.split(':', 1)[1]
        p, _, t = l.split(':', 2)
        if '/history/' in p or not (p.endswith('.cs') or p.endswith('.axaml')): continue
        if p.endswith('.cs') and tok not in key(t): continue
        n += 1
    return n
print('名', *[d for d, _ in DIRS], sep=TAB)
for tok in sys.argv[3:]:
    print(tok, *[hits(tok, ds) for _, ds in DIRS], sep=TAB)
