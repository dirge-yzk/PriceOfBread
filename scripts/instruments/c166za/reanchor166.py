# (1508) c166za：機能の台帳の〈引けない錨〉（file:line:名）の行番号を今の木で取り直す。c165zd/reanchor165.py の写しで、差は④だけ。読むのは git の木だけ。
#   python -X utf8 reanchor166.py <repo> <new のコミット> <台帳 md 入力> <台帳 md 出力> <記録.tsv>
# m1116 との差：
#   ①旧の木を 1 本に決めない。台帳の錨は確かめた回がばらばら＝錨ごとに、台帳を触ったコミットと台帳の〈最後に確かめたコミット〉の列の木を
#     新しい順にたどり、その錨が引ける（その行に名がある）一番新しい木を旧の木にする。
#   ②行の対応は git diff -U0（旧の中身→今の中身）の塊で取る。塊の外の行はずれを足すだけ＝同じ中身の行へ写る。
#   ③塊の中の行は、注を除いたコードの字（m1116 の key と同じ規則）が同じ行が今のファイルに 1 本だけならそこへ。
#     旧のファイルが Coefficients.cs で今の本体に無いなら、今の部品（Coefficients*.cs）の全体で 1 本だけの行へ（部品の名で書く）。
#   ④どれも無ければ、推した位置の ±80 行で、コードの字（key()＝行末の // 注を除いた字）に名を含む一番近い行へ。それも無ければ動かさない＝〈写せない〉。
#     (1504) の形は行の全体で名を探した＝名が注にしか残っていない行（消した機構の経緯の注）へ錨を動かし、〈引けない〉の印を消した。.cs でないファイルは行の全体のまま。
# 動かさない物：今の木で引ける錨・どの木でも引けない錨（名が行に無い）・形が file:line:名 でない錨・今の木にファイルが無い錨。名と他の欄は変えない。
import sys, subprocess, re, collections
repo, new, src, dst, rec = sys.argv[1:6]
LEDGER = 'docs/機能の台帳.md'

def git(*a, raw=False):
    r = subprocess.run(['git', '-C', repo] + list(a), capture_output=True)
    return r.stdout if raw else r.stdout.decode('utf-8', errors='replace')

text = open(src, 'rb').read().decode('utf-8')
rows = []   # (行の番号, cells)
for n, l in enumerate(text.split('\n')):
    if re.match(r'^\| S\d\d-', l):
        cells = l.split('|')
        if len(cells) in (13, 14, 15): rows.append((n, cells))

# 木ごとの〈ファイルの名→(パス, blob)〉。要るファイルの名だけ持つ。
need = set()
for _, cells in rows:
    for a in cells[5].split(';'):
        m = re.match(r'^([^:]+):(\d+):(.+)$', a.strip())
        if m: need.add(m.group(1).split('/')[-1])
trees = {}
def tree(c):
    if c not in trees:
        d = collections.defaultdict(list); full = {}
        for l in git('-c', 'core.quotepath=off', 'ls-tree', '-r', c).split('\n'):
            if not l: continue
            meta, path = l.split('\t', 1)
            b = path.split('/')[-1]
            if b in need: d[b].append((path, meta.split()[2])); full[path] = meta.split()[2]
        trees[c] = (d, full)
    return trees[c]
def resolve(c, fn):   # → (パス, blob) か None
    d, full = tree(c)
    if '/' in fn: return (fn, full[fn]) if fn in full else None
    cand = [x for x in d.get(fn, []) if x[0].startswith('PriceOfBread.SimCore/')] or d.get(fn, [])
    return cand[0] if cand else None
blobs = {}
def lines(sha):
    if sha not in blobs:
        blobs[sha] = git('cat-file', 'blob', sha, raw=True).decode('utf-8-sig', errors='replace').split('\n')
    return blobs[sha]

SKIP = ('/*', '@"', '"""', '$"')
def key(s):   # 行末の // 注を除いたコードの字（文字列・文字リテラルの外）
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

# 旧の木の候補：台帳を触ったコミット＋台帳の〈最後に確かめたコミット〉の列。新しい順。
cands = [h for h in git('log', '--format=%H', new, '--', LEDGER).split('\n') if h]
for c in sorted(set(cells[8].strip() for _, cells in rows)):
    if re.match(r'^[0-9a-f]{7,40}$', c):
        h = git('rev-parse', '--verify', '--quiet', c + '^{commit}').strip()
        if h and h not in cands: cands.append(h)
when = {}
for l in git('log', '--no-walk', '--format=%H %ct', *cands).split('\n'):
    if l: when[l.split()[0]] = int(l.split()[1])
cands.sort(key=lambda h: -when.get(h, 0))

hunks = {}
def hunk_map(osha, nsha):   # 旧の blob→今の blob の塊の表 [(旧の頭, 旧の本数, 今の頭, 今の本数)]（1 始まり）
    k = (osha, nsha)
    if k not in hunks:
        out = git('diff', '-U0', '--no-color', osha, nsha)
        hs = []
        for m in re.finditer(r'^@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))? @@', out, re.M):
            hs.append((int(m.group(1)), int(m.group(2) or 1), int(m.group(3)), int(m.group(4) or 1)))
        hunks[k] = hs
    return hunks[k]
def map_line(osha, nsha, ln):   # → (今の行 か None, 推した今の行)
    if osha == nsha: return ln, ln
    off = 0
    for os_, on, ns, nn in hunk_map(osha, nsha):
        if on == 0:   # 足しただけの塊＝旧の os_ 行の後ろに入る
            if ln <= os_: break
            off = (ns + nn - 1) - os_
            continue
        if ln < os_: break
        if ln < os_ + on: return None, (ns if nn else ns + 1) + min(ln - os_, max(nn - 1, 0))
        off = (ns + nn - 1 if nn else ns) - (os_ + on - 1)
    return ln + off, ln + off

keyidx = {}
def uniq_by_key(sha, k):   # その blob で key が k の行が 1 本だけならその行（1 始まり）
    if sha not in keyidx:
        d = collections.defaultdict(list)
        for i, t in enumerate(lines(sha)): d[key(t)].append(i + 1)
        keyidx[sha] = d
    v = keyidx[sha].get(k, [])
    return v[0] if len(v) == 1 else None

ntree, nfull = tree(new)
CPARTS = sorted(p for p in nfull if re.match(r'^PriceOfBread\.SimCore/Coefficients(\.[^/]+)?\.cs$', p))

def remap(a):
    m = re.match(r'^([^:]+):(\d+):(.+)$', a)
    if not m: return a, '形が違う', ''
    fn, ln, tok = m.group(1), int(m.group(2)), m.group(3)
    nr = resolve(new, fn)
    if nr is None: return a, 'ファイルが木に無い', ''
    lb = lines(nr[1])
    if 1 <= ln <= len(lb) and tok in lb[ln - 1]: return a, '同じ', ''
    for c in cands:
        orr = resolve(c, fn)
        if orr is None: continue
        la = lines(orr[1])
        if not (1 <= ln <= len(la)) or tok not in la[ln - 1]: continue
        nl, guess = map_line(orr[1], nr[1], ln)
        if nl is not None and 1 <= nl <= len(lb) and tok in lb[nl - 1]:
            return f'{fn}:{nl}:{tok}', '写した', c[:9]
        k = key(la[ln - 1])
        if len(k) >= 8:
            u = uniq_by_key(nr[1], k)
            if u is not None and tok in lb[u - 1]: return f'{fn}:{u}:{tok}', '同じ字の行へ写した', c[:9]
            if fn.split('/')[-1] == 'Coefficients.cs':
                hit = [(p, uniq_by_key(nfull[p], k)) for p in CPARTS if key_count(nfull[p], k) > 0]
                if len(hit) == 1 and hit[0][1] is not None and tok in lines(nfull[hit[0][0]])[hit[0][1] - 1]:
                    return f"{hit[0][0].split('/')[-1]}:{hit[0][1]}:{tok}", '部品へ写した', c[:9]
        best = None
        for d in range(0, 81):
            for j in (guess - 1 - d, guess - 1 + d):
                if 0 <= j < len(lb) and tok in (key(lb[j]) if nr[0].endswith('.cs') else lb[j]): best = j; break
            if best is not None: break
        if best is not None: return f'{fn}:{best + 1}:{tok}', '近くへ写した', c[:9]
        return a, '写せない', c[:9]
    return a, 'どの木でも引けない', ''
def key_count(sha, k):
    uniq_by_key(sha, k)
    return len(keyidx[sha].get(k, []))

L = text.split('\n'); recs = []; other_diff = 0
for n, cells in rows:
    anc = cells[5].strip()
    if anc in ('—', ''): continue
    parts = []; moved = False
    for a in anc.split(';'):
        a = a.strip()
        if not a: continue
        na, why, oc = remap(a)
        if why != '同じ': recs.append((cells[1].strip(), a, na, why, oc))
        if na != a: moved = True
        parts.append(na)
    if moved:
        before = cells[:5] + cells[6:]
        cells[5] = ' ' + ';'.join(parts) + ' '
        if before != cells[:5] + cells[6:]: other_diff += 1
        L[n] = '|'.join(cells)
open(dst, 'wb').write('\n'.join(L).encode('utf-8'))
with open(rec, 'wb') as fh:
    fh.write('行\t前\t後\t写し方\t旧の木\n'.encode('utf-8'))
    for r in recs: fh.write(('\t'.join(r) + '\n').encode('utf-8'))
cnt = collections.Counter(r[3] for r in recs)
print('旧の木の候補', len(cands), '本')
print('写し方', dict(cnt))
print('錨の列の外が変わった行', other_diff)
