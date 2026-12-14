# (1532) c171zb：c169zg/ledger_gate.py の写し＋門 1b の但し書き 2 つ＋門 1c。c169zg の台本の字は変えていない（①② と key() は同じ）。
#   python -X utf8 ledger_gate.py <repo> <commit> <台帳 md> [--out <取り直した台帳>] [--rec <記録.tsv>] [--no-reanchor] [--only-stamps]
# 順：
#   ① c166za/reanchor166.py（file:line:名 の錨の行番号を <commit> の木で取り直す）を使い捨ての出力へ回す。--no-reanchor なら飛ばして台帳をそのまま読む。
#   ② c167zl/ledger_check.py（門 1〜9）を ① の出力に回す。--only-stamps なら ①② を飛ばす（試験の台本用＝③ だけを見る・②は通った扱い）。
#   ③ 門 1b：〈—（名 は消した＝…・SHA）〉の印の SHA が、その名を消したコミットであること。
#        印の意味＝SHA は、その名が PriceOfBread.SimCore の注の外から消えた最初のコミット（宣言まで消したコミット・機構を止めただけのコミットではない）。
#        ＝ SHA^ の木の注の外に名（単語）があり、SHA の木に無い。名が〈・〉で並ぶ印は名ごとに見る。
#        但し書き（＝ の直後に書く・名が木に残る時だけ）：
#          〈<ファイル>.cs の読み手・〉＝そのファイルの中だけで数える（親 >0・後 0）。
#          〈文字列に名が残る N・〉＝後の木の名は N 件ちょうどで、どれも文字列の中（文字列を除くと名が無い）。
#        名が識別子の形でない印は検査の外＝件数と行の id を印字する。
#      門 1c：〈—（〈字〉の行は消えた＝…・SHA）〉の印の SHA が、その字（固定の字の一致）の行を減らしたコミットであること（親 >0・後 < 親）。
#        後の木に同じ字の行が残る印は記録として印字する（ありふれた字の行＝門にしない）。
#   ④ 門ごとの行を 1 本に。終了コード＝c167zl が 0 で 門1b・門1c も通れば 0、他は 1。
# 試験：gate_selftest.py（合格の行と不合格の行を使い捨ての git の木に置く）。
import sys, subprocess, re, os, tempfile, shutil
from concurrent.futures import ThreadPoolExecutor
args = sys.argv[1:]
def opt(name, has_val=True):
    if name not in args: return None
    i = args.index(name)
    v = args[i + 1] if has_val else True
    del args[i:i + (2 if has_val else 1)]
    return v
out = opt('--out'); rec = opt('--rec'); no_re = opt('--no-reanchor', False); only = opt('--only-stamps', False)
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
    if only:
        rc2, so2 = 0, ''
        text = open(cur, 'rb').read().decode('utf-8')
    elif not no_re:
        cur = os.path.join(tmp, 'ledger.md'); trec = os.path.join(tmp, 'rec.tsv')
        rc, so, se = run(REANCHOR, repo, commit, md, cur, trec)
        print('== ① 錨の取り直し（c166za/reanchor166.py）'); print(so.rstrip())
        if rc != 0 or not os.path.exists(cur): print('STOP 取り直しが失敗', se[-400:]); sys.exit(2)
        same = open(md, 'rb').read() == open(cur, 'rb').read()
        print('取り直した台帳は入力と', '同じ字' if same else '違う（--out で書き出す）')
        if rec: shutil.copyfile(trec, rec)
    else:
        print('== ① 錨の取り直しは飛ばした（--no-reanchor）')
    if not only:
        if out: shutil.copyfile(cur, out)
        rc2, so2, se2 = run(CHECK, repo, commit, cur)
        print('== ② 門 1〜9（c167zl/ledger_check.py）'); print(so2.rstrip())
        if rc2 not in (0, 1): print('STOP 門の台本が失敗', se2[-400:]); sys.exit(2)
        text = open(cur, 'rb').read().decode('utf-8')
finally:
    shutil.rmtree(tmp, ignore_errors=True)

# ---- ③ 門 1b・門 1c ----
D = os.environ.get('LEDGER_GATE_DIR', 'PriceOfBread.SimCore')   # 試験の台本だけが差し替える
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
def no_strings(s):
    # 注を除いた行（key の返り値）から文字列と文字の中身を除く。〈文字列に名が残る〉の但し書きの確かめに使う。
    o, i, n, q = [], 0, len(s), None
    while i < n:
        ch = s[i]
        if q:
            if ch == chr(92): i += 2; continue
            if ch == q: q = None
        elif ch in ('"', "'"): q = ch
        else: o.append(ch)
        i += 1
    return ''.join(o)
def git(*a):
    return subprocess.run(['git', '-C', repo, '-c', 'core.quotepath=off'] + list(a), capture_output=True).stdout.decode('utf-8', errors='replace')
def code_lines(tok, rev, word=True):
    # 名（単語）か字（固定の字）を含む行＝(ファイル, 注を除いた行)。history と .md は数えない。.cs は注の外だけ。
    o = []
    for l in git('grep', '-F', '-n', *(['-w'] if word else []), '-e', tok, rev, '--', D).split(NL):
        if not l: continue
        l = l.split(':', 1)[1]
        p, _, t = l.split(':', 2)
        if '/history/' in p or p.endswith('.md'): continue
        if word:
            if p.endswith('.cs'):
                t = key(t)
                if tok not in t: continue
        o.append((p, t))
    return o
RX_NAME = re.compile(r'^[A-Za-z_][A-Za-z0-9_]*$')
RX_FILE = re.compile(r'^([A-Za-z0-9_./]+\.cs) の読み手・')
RX_STR = re.compile(r'^文字列に名が残る ([0-9]+)・')
stamps = []   # (行, 印, 名の並び, SHA, ファイルの絞りか None, 文字列に残る数か None)
lines1c = []  # (行, 字, SHA)
outside = 0; outside_ids = []
for l in text.split(NL):
    if not re.match(r'^\| S\d\d-', l): continue
    cells = [c.strip() for c in l.strip().strip('|').split('|')]
    if len(cells) not in (11, 12, 13): continue
    for a in cells[4].split(';'):
        a = a.strip()
        if not (a.startswith('—（') and ('は消した＝' in a or 'は消えた＝' in a)): continue
        m1c = re.match(r'^—（〈(.+)〉の行は消えた＝.*・([0-9a-f]{7,40})）$', a)
        if m1c: lines1c.append((cells[0], m1c.group(1), m1c.group(2))); continue
        m = re.match(r'^—（(.+?) ?は消した＝(.*・)([0-9a-f]{7,40})）$', a)
        names = [x.strip() for x in m.group(1).split('・')] if m else []
        if not m or not all(RX_NAME.match(x) for x in names): outside += 1; outside_ids.append(cells[0]); continue
        mf = RX_FILE.match(m.group(2)); ms = RX_STR.match(m.group(2))
        stamps.append((cells[0], a, names, m.group(3), mf.group(1) if mf else None, int(ms.group(1)) if ms else None))
jobs = sorted({(n, s) for _, _, names, s, _, _ in stamps for n in names})
def probe(j):
    n, s = j
    return j, (code_lines(n, s + '^'), code_lines(n, s))
with ThreadPoolExecutor(8) as ex: res = dict(ex.map(probe, jobs))
def in_file(hits, f): return [h for h in hits if h[0] == f or h[0].endswith('/' + f)]
bad = []; n_file = n_str = 0
for rid, a, names, s, fsel, nstr in stamps:
    for n in names:
        before, after = res[(n, s)]
        if fsel is not None:
            n_file += 1
            before, after = in_file(before, fsel), in_file(after, fsel)
        nb, na = len(before), len(after)
        if nb == 0: bad.append((rid, n, s, f'親の木の注の外に名が無い＝このコミットは名を消していない（親 {nb}・後 {na}）'))
        elif nstr is not None:
            n_str += 1
            code = [h for h in after if n in no_strings(h[1])]
            if na != nstr: bad.append((rid, n, s, f'〈文字列に名が残る {nstr}〉と書いたが後の木の名は {na} 件（親 {nb}）'))
            elif code: bad.append((rid, n, s, f'〈文字列に名が残る〉と書いたが文字列の外に名が残る {len(code)} 件（{code[0][0]}）'))
        elif na != 0: bad.append((rid, n, s, f'コミットの木に名が残る（親 {nb}・後 {na}）'))
print('== ③ 門 1b（印の SHA が名を消したコミットか）')
print(f'見た印 {len(stamps)}・名×SHA の組 {len(jobs)}・但し書き〈ファイルの読み手〉 {n_file}・〈文字列に名が残る〉 {n_str}・検査の外の印（名が識別子でない） {outside}{"（" + " ".join(outside_ids) + "）" if outside_ids else ""}・落ちた名 {len(bad)}')
for b in bad: print('  門1b:', *b)
g1b = not bad
# ---- 門 1c（(1532) c171zb が足した検査）：〈…〉の行は消えた の印の SHA が、その字の行を減らしたコミットか ----
jobs_c = sorted({(q, s) for _, q, s in lines1c})
def probe_c(j):
    q, s = j
    return j, (len(code_lines(q, s + '^', word=False)), len(code_lines(q, s, word=False)))
with ThreadPoolExecutor(8) as ex: res_c = dict(ex.map(probe_c, jobs_c))
bad_c = []; note_c = []
for rid, q, s in lines1c:
    nb, na = res_c[(q, s)]
    if nb == 0: bad_c.append((rid, s, f'親の木にその字の行が無い（親 {nb}・後 {na}）', q[:60]))
    elif na >= nb: bad_c.append((rid, s, f'このコミットはその字の行を減らしていない（親 {nb}・後 {na}）', q[:60]))
    elif na > 0: note_c.append((rid, s, f'同じ字の行が別の所に残る（親 {nb}・後 {na}）', q[:60]))
print('== ③ 門 1c（〈…〉の行は消えた の印の SHA が、その字の行を減らしたコミットか）')
print(f'見た印 {len(lines1c)}・字×SHA の組 {len(jobs_c)}・落ちた印 {len(bad_c)}・記録（後の木に同じ字が残る） {len(note_c)}')
for b in bad_c: print('  門1c:', *b)
for b in note_c: print('  記録（門にしない）: 門1c:', *b)
g1c = not bad_c
m = re.search(r'^門ごと (.*)$', so2, re.M)
per = m.group(1).split('・') if m else []
ext = ['門1b ' + ('通る' if g1b else '落ちる'), '門1c ' + ('通る' if g1c else '落ちる')]
per2 = []
for x in per:
    per2.append(x)
    if x.startswith('門1 '): per2 += ext
if not any(x.startswith('門1b') for x in per2): per2 += ext
print('== ④ 門ごと（ledger_gate）', '・'.join(per2))
ok = rc2 == 0 and g1b and g1c
print('門（取り直し・上側・下側・門1b・門1c）', '通る' if ok else '落ちる')
sys.exit(0 if ok else 1)
