# (1567) c176zl：台帳の門は scripts/instruments/c171zb/ledger_gate.py を使う（門 1b の但し書きと門 1c を足した後継）。この台本は c171zb の写しの元＝新しい検査は足さない。
# (1522) c169zg：機能の台帳の錨の取り直しと門を 1 回で回す。木は書かない（--out を渡した時だけ、取り直した台帳をそこへ書く）。
#   python -X utf8 ledger_gate.py <repo> <commit> <台帳 md> [--out <取り直した台帳>] [--rec <記録.tsv>] [--no-reanchor]
# 順：
#   ① c166za/reanchor166.py（file:line:名 の錨の行番号を <commit> の木で取り直す）を使い捨ての出力へ回す。--no-reanchor なら飛ばして台帳をそのまま読む。
#   ② c167zl/ledger_check.py（門 1〜9）を ① の出力に回す。
#   ③ 門 1b（この台本が足した検査）：〈—（名 は消した＝…・SHA）〉の印の SHA が、その名を消したコミットであること。
#        ＝ SHA^ の木の PriceOfBread.SimCore の注の外に名（単語）があり、SHA の木に無い（c168zk/remover.py の code_hits の型の写し・名は単語として数える）。
#        c167zl の門 1 は〈SHA が引ける〉だけを見る＝引けるが別のコミットを指す SHA が通る穴を塞ぐ。
#        名が〈・〉で並ぶ印は名ごとに見る。名が識別子の形でない印（〈…の行は消えた〉・番号つきの枝の名）は検査の外＝件数を印字する。
#   ④ 門ごとの行を 1 本に（c167zl の〈門ごと〉の行に 門1b を挟む）。終了コード＝c167zl が 0 で 門1b も通れば 0、他は 1。
# c166za・c167zl・c168zk の台本の字は変えない（①② は子として呼ぶ・③ の key() と code_hits は写し）。
import sys, subprocess, re, os, tempfile, shutil
from concurrent.futures import ThreadPoolExecutor
args = sys.argv[1:]
def opt(name, has_val=True):
    if name not in args: return None
    i = args.index(name)
    v = args[i + 1] if has_val else True
    del args[i:i + (2 if has_val else 1)]
    return v
out = opt('--out'); rec = opt('--rec'); no_re = opt('--no-reanchor', False)
repo, commit, md = args[:3]
HERE = os.path.dirname(os.path.abspath(__file__))
REANCHOR = os.path.join(HERE, '..', 'c166za', 'reanchor166.py')
CHECK = os.path.join(HERE, '..', 'c167zl', 'ledger_check.py')
NL = chr(10)
def run(*a):
    r = subprocess.run([sys.executable, '-X', 'utf8'] + list(a), capture_output=True)
    return r.returncode, r.stdout.decode('utf-8', errors='replace'), r.stderr.decode('utf-8', errors='replace')
tmp = tempfile.mkdtemp(prefix='ledger_gate_')
try:
    cur = md
    if not no_re:
        cur = os.path.join(tmp, 'ledger.md'); trec = os.path.join(tmp, 'rec.tsv')
        rc, so, se = run(REANCHOR, repo, commit, md, cur, trec)
        print('== ① 錨の取り直し（c166za/reanchor166.py）'); print(so.rstrip())
        if rc != 0 or not os.path.exists(cur): print('STOP 取り直しが失敗', se[-400:]); sys.exit(2)
        same = open(md, 'rb').read() == open(cur, 'rb').read()
        print('取り直した台帳は入力と', '同じ字' if same else '違う（--out で書き出す）')
        if rec: shutil.copyfile(trec, rec)
    else:
        print('== ① 錨の取り直しは飛ばした（--no-reanchor）')
    if out: shutil.copyfile(cur, out)
    rc2, so2, se2 = run(CHECK, repo, commit, cur)
    print('== ② 門 1〜9（c167zl/ledger_check.py）'); print(so2.rstrip())
    if rc2 not in (0, 1): print('STOP 門の台本が失敗', se2[-400:]); sys.exit(2)
    text = open(cur, 'rb').read().decode('utf-8')
finally:
    shutil.rmtree(tmp, ignore_errors=True)

# ---- ③ 門 1b ----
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
    for l in git('grep', '-F', '-w', '-n', '-e', tok, rev, '--', D).split(NL):
        if not l: continue
        l = l.split(':', 1)[1]
        p, _, t = l.split(':', 2)
        if '/history/' in p or p.endswith('.md'): continue
        if p.endswith('.cs') and tok not in key(t): continue
        n += 1
    return n
stamps = []   # (行, 印, 名の並び, SHA)
outside = 0
for l in text.split(NL):
    if not re.match(r'^\| S\d\d-', l): continue
    cells = [c.strip() for c in l.strip().strip('|').split('|')]
    if len(cells) not in (11, 12): continue
    for a in cells[4].split(';'):
        a = a.strip()
        if not (a.startswith('—（') and ('は消した＝' in a or 'は消えた＝' in a)): continue
        m = re.match(r'^—（(.+?) ?は消した＝.*・([0-9a-f]{7,40})）$', a)
        names = [x.strip() for x in m.group(1).split('・')] if m else []
        if not m or not all(re.match(r'^[A-Za-z_][A-Za-z0-9_]*$', x) for x in names): outside += 1; continue
        stamps.append((cells[0], a, names, m.group(2)))
jobs = sorted({(n, s) for _, _, names, s in stamps for n in names})
def probe(j):
    n, s = j
    return j, (code_hits(n, s + '^'), code_hits(n, s))
with ThreadPoolExecutor(8) as ex: res = dict(ex.map(probe, jobs))
bad = []
for rid, a, names, s in stamps:
    for n in names:
        before, after = res[(n, s)]
        if before == 0: bad.append((rid, n, s, f'親の木の注の外に名が無い＝このコミットは名を消していない（親 {before}・後 {after}）'))
        elif after != 0: bad.append((rid, n, s, f'コミットの木に名が残る（親 {before}・後 {after}）'))
print('== ③ 門 1b（印の SHA が名を消したコミットか）')
print(f'見た印 {len(stamps)}・名×SHA の組 {len(jobs)}・検査の外の印（名が識別子でない） {outside}・落ちた名 {len(bad)}')
for b in bad: print('  門1b:', *b)
g1b = not bad
m = re.search(r'^門ごと (.*)$', so2, re.M)
per = m.group(1).split('・') if m else []
per2 = []
for x in per:
    per2.append(x)
    if x.startswith('門1 '): per2.append('門1b ' + ('通る' if g1b else '落ちる'))
if not any(x.startswith('門1b') for x in per2): per2.append('門1b ' + ('通る' if g1b else '落ちる'))
print('== ④ 門ごと（ledger_gate）', '・'.join(per2))
ok = rc2 == 0 and g1b
print('門（取り直し・上側・下側・門1b）', '通る' if ok else '落ちる')
sys.exit(0 if ok else 1)
