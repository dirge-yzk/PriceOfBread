# 機能の台帳の各行について、錨の書く値を読む所を origin/main から探し、読み手を 4 区分に分ける。
# (1887) c261lc：c260lu/classify.py の写し。変えたのは参照の木 REF と台帳の出所だけ（読み手の分け方は同じ字）。
# 使い方：python -I -X utf8 classify.py <repo> <出力の tsv> [<参照の木 既定 origin/main> [<台帳 md のパス 既定は参照の木の docs/機能の台帳.md>]]
import re, subprocess, sys, os
from functools import lru_cache

REPO = sys.argv[1]
OUT = sys.argv[2]
REF = sys.argv[3] if len(sys.argv) > 3 else 'origin/main'
LEDGER_PATH = sys.argv[4] if len(sys.argv) > 4 else None

def git(*a):
    return subprocess.run(['git', '-C', REPO] + list(a), capture_output=True).stdout

# ---- ファイルの読み込み ----
names = [n for n in git('ls-tree', '-r', '--name-only', REF).decode('utf-8').splitlines() if n.endswith('.cs')]
p = subprocess.Popen(['git', '-C', REPO, 'cat-file', '--batch'], stdin=subprocess.PIPE, stdout=subprocess.PIPE)
inp = ''.join(f'{REF}:{n}\n' for n in names).encode('utf-8')
out, _ = p.communicate(inp)
files = {}
pos = 0
for n in names:
    nl = out.index(b'\n', pos)
    hdr = out[pos:nl].split()
    size = int(hdr[2])
    body = out[nl + 1: nl + 1 + size]
    pos = nl + 1 + size + 1
    files[n] = body.decode('utf-8', errors='replace').splitlines()

STR_INTERP = re.compile(r'\$@?"((?:[^"\\]|\\.)*)"')
STR_PLAIN = re.compile(r'@?"(?:[^"\\]|\\.)*"')
CHARLIT = re.compile(r"'(?:[^'\\]|\\.)'")

def clean_lines(lines):
    res = []
    inblock = False
    for ln in lines:
        s = ln
        if inblock:
            e = s.find('*/')
            if e < 0:
                res.append(''); continue
            s = s[e + 2:]; inblock = False
        s = STR_INTERP.sub(lambda m: ' ' + ' '.join(re.findall(r'\{([^{}]*)\}', m.group(1))) + ' ', s)
        s = STR_PLAIN.sub('""', s)
        s = CHARLIT.sub("' '", s)
        while True:
            b = s.find('/*'); c = s.find('//')
            if c >= 0 and (b < 0 or c < b):
                s = s[:c]; break
            if b >= 0:
                e = s.find('*/', b + 2)
                if e < 0:
                    s = s[:b]; inblock = True; break
                s = s[:b] + ' ' + s[e + 2:]
                continue
            break
        res.append(s)
    return res

clean = {n: clean_lines(ls) for n, ls in files.items()}

INS_FILES = {'SaveGame.cs', 'StateDigest.cs', 'Invariants.cs', 'Validation.cs', 'ProductionDiag.cs', 'TradeReachDiag.cs'}
SCR_FILES = {'Explain.cs', 'NationBrief.cs', 'PlayText.cs', 'EventLogLine.cs'}

def file_cat(n):
    base = n.rsplit('/', 1)[-1]
    if n.startswith('PriceOfBread.SimCore/'):
        if n.startswith('PriceOfBread.SimCore/Instruments/'): return 1
        if base.startswith('Coefficients'): return -1
        if base in INS_FILES: return 1
        if base in SCR_FILES: return 2
        return 3
    if n.startswith('PriceOfBread.Display/') or n.startswith('PriceOfBread.App/'): return 2
    return 1

# 計器の口の行（世界のファイルの中の if (Instruments.On) の塊）
insmask = {}
for n, ls in clean.items():
    m = [False] * len(ls)
    if file_cat(n) == 3:
        i = 0
        while i < len(ls):
            s = ls[i]
            if 'Instruments.' in s or 'Explain.Add' in s:
                m[i] = True
                if re.search(r'if\s*\(\s*Instruments\.', s):
                    # 塊か 1 文
                    j = i
                    depth = 0; started = False
                    while j < len(ls) and j < i + 400:
                        t = ls[j] if j > i else s[s.find(')') + 1:] if ')' in s else ''
                        for ch in t:
                            if ch == '{': depth += 1; started = True
                            elif ch == '}': depth -= 1
                        m[j] = True
                        if started and depth <= 0: break
                        if not started and j > i and t.strip().endswith(';'): break
                        if not started and j == i and t.strip().endswith(';'): break
                        j += 1
            i += 1
    insmask[n] = m

TOK = re.compile(r'[A-Za-z_]\w*')
index = {}
for n, ls in clean.items():
    for i, s in enumerate(ls):
        for t in set(TOK.findall(s)):
            index.setdefault(t, []).append((n, i))

CATNAME = {3: '世界', 2: '画面', 1: '計器だけ', 0: '無し'}
ASSIGN = re.compile(r'(?<![=!<>+\-*/%&|^?])(\+=|-=|\*=|/=|\?\?=|\|=|&=|=)(?![=>])')
TYPEKW = r'(?:var|double|int|bool|float|long|decimal|string|[A-Z]\w*(?:<[^>]*>)?(?:\[\])?\??)'
DECL_MEMBER = re.compile(r'^\s*(?:\[[^\]]*\]\s*)*(?:(?:public|private|internal|protected|static|readonly|required|const|virtual|override|sealed|init)\s+)+[\w<>\[\],\.\?\s]+?\b([A-Za-z_]\w*)\s*(?:\{|;|=(?!=)|=>)')
METHOD_SIG = re.compile(r'^\s*(?:\[[^\]]*\]\s*)*(?:(?:public|private|internal|protected|static|override|virtual|async|unsafe|extern|partial)\s+)+[\w<>\[\],\.\?\(\)\s]*?\b([A-Za-z_]\w*)\s*(?:<[^>]*>)?\s*\(')
LOCALFN = re.compile(r'^\s*(?:static\s+)?(?:void|double|int|bool|float|long|[A-Z]\w*(?:<[^>]*>)?)\s+([A-Za-z_]\w*)\s*\([^;]*$')

def assigns(s):
    """行の代入先 [(名, 種類)]。種類＝member/local。"""
    res = []
    for m in ASSIGN.finditer(s):
        lhs = s[:m.start()]
        # 括弧の中（if の条件・引数）の = は名前つきの初期化子以外は除く
        if lhs.count('(') > lhs.count(')') and not re.search(r'new\s+[\w<>\.]*\s*\(?[^)]*\{[^}]*$', lhs) and 'for' not in lhs[:lhs.rfind('(')+1][-6:]:
            continue
        mm = re.search(r'([A-Za-z_]\w*)\s*(?:\[[^\]]*\])?\s*\)?\s*$', lhs)
        if not mm: continue
        name = mm.group(1)
        pre = lhs[:mm.start()]
        if re.search(r'\.\s*$', pre):
            res.append((name, 'member'))
        elif re.search(r'\b' + TYPEKW + r'\s*$', pre) and not re.search(r'\b(return|new)\s*$', pre):
            res.append((name, 'local'))
        elif re.search(r'[{,]\s*$', pre) and 'new' in s:
            res.append((name, 'member'))
        elif name[0].islower():
            res.append((name, 'local'))
        else:
            res.append((name, 'member'))
    return res

def enclosing_method(n, i):
    ls = clean[n]
    for j in range(i, max(-1, i - 600), -1):
        m = METHOD_SIG.match(ls[j])
        if m and not re.match(r'^\s*(?:return|new|if|while|for|foreach|switch)\b', ls[j]):
            return m.group(1), j
    return None, None

def block_end(n, i):
    ls = clean[n]
    depth = 0
    for j in range(i, min(len(ls), i + 4000)):
        for ch in ls[j]:
            if ch == '{': depth += 1
            elif ch == '}':
                depth -= 1
                if depth < 0: return j
    return min(len(ls) - 1, i + 4000)

def is_self_update(s, name):
    a = [x for x, k in assigns(s) if x == name]
    return bool(a)

def word_in(s, name):
    return re.search(r'(?<![\w])' + re.escape(name) + r'(?!\w)', s) is not None

def reads_name(s, name):
    """行が name を〈読む〉か（代入の左辺にだけ出るなら読まない・自分への代入は読まない）。"""
    if not word_in(s, name): return False
    for t, k in assigns(s):
        if t == name: return False  # 自分の更新か書くだけ
    if DECL_MEMBER.match(s) and re.search(r'\b' + re.escape(name) + r'\s*(\{|;|=(?!=)|=>)', s) and not re.search(r'=>.*\b' + re.escape(name) + r'\b', s):
        return False
    if METHOD_SIG.match(s) and re.search(r'\b' + re.escape(name) + r'\s*(<[^>]*>)?\s*\(', s):
        return False
    return True

MAXD = 4
memo = {}

def line_effect(n, i, depth, visited, callee=None, nameq=None):
    """読む行 (n,i) の効きの区分と経路を返す。"""
    fc = file_cat(n)
    if fc == -1: return -1, []
    s = clean[n][i]
    if fc == 3 and insmask[n][i]:
        k = s.find('Instruments.')
        k2 = s.find('if (Instruments')
        k = k2 if k2 >= 0 else k
        nm = callee or nameq
        if k > 0 and nm and re.search(r'(?<!\w)' + re.escape(nm) + r'(?!\w)', s[:k]) and s[:k].strip() not in ('', '{', '}'):
            pass
        else:
            fc = 1
    if fc == 2 and callee and n.startswith('PriceOfBread.App/') and re.search(r'\.' + re.escape(callee) + r'\s*\(', s):
        return 3, [(n, i, '操作の口')]
    if fc != 3: return fc, [(n, i)]
    if depth >= MAXD: return 3, [(n, i, '打ち切り')]
    if callee and re.search(r'(?:^|[;{]|\bawait\b)\s*(?:[\w\.\?]+\.)?' + re.escape(callee) + r'\s*(?:<[^>]*>)?\s*\(', s):
        return 3, [(n, i)]
    tg = assigns(s)
    if '=>' in s and METHOD_SIG.match(s) and not tg:
        tg = [(METHOD_SIG.match(s).group(1), 'member')]
    if re.match(r'^\s*return\b', s) or re.search(r'=>', s) and DECL_MEMBER.match(s):
        mname, mj = enclosing_method(n, i)
        dm = DECL_MEMBER.match(s)
        if dm and '=>' in s: mname = dm.group(1)
        if mname: tg = tg + [(mname, 'member')]
    if not tg:
        return 3, [(n, i)]  # 条件・引数・呼び出し＝世界の計算が読む
    best = -1; path = []
    for name, kind in tg:
        if kind == 'local':
            c, pth = local_cat(n, i, name, depth + 1, visited)
        else:
            c, pth = member_cat(name, depth + 1, visited)
        if c > best: best, path = c, [(n, i)] + pth
        if best == 3: break
    return max(best, 0), path

def local_cat(n, i, name, depth, visited):
    key = (n, i, name)
    if key in visited: return 0, []
    visited = visited | {key}
    start = i
    decl = re.compile(r'(?:\b(?:var|double|int|bool|float|long|decimal|string|[A-Z]\w*(?:<[^>]*>)?(?:\[\])?\??)\s+|\bout\s+(?:var\s+|double\s+|int\s+)?|,\s*)' + re.escape(name) + r'\s*(?:=|;|,|\))')
    found = False
    for j in range(i, max(-1, i - 3000), -1):
        if decl.search(clean[n][j]):
            start = j; found = True; break
    if not found:
        mn, mj = enclosing_method(n, i)
        if mj is not None:
            start = mj
            if word_in(clean[n][mj], name) and mn:
                # 引数（配列や ref・out）へ書く＝呼び手が読む
                c0, p0 = member_cat(mn, depth + 1, visited)
                if c0 == 3: return c0, [(n, mj)] + p0
    end = block_end(n, start)
    best = 0; path = []
    for j in range(i + 1, end + 1):
        s = clean[n][j]
        if not reads_name(s, name):
            # 同じ名への複合代入（x += y の形で x を読む）は自分の更新
            continue
        c, pth = line_effect(n, j, depth, visited, nameq=name)
        if c > best: best, path = c, pth
        if best == 3: break
    # 同じ行の後ろで読む（例 var x = ...; foo(x);）は粗く無視
    return best, path

def member_cat(name, depth, visited):
    if name in memo and depth >= memo[name][2]:
        return memo[name][0], memo[name][1]
    key = ('m', name)
    if key in visited: return 0, []
    visited = visited | {key}
    best = 0; path = []
    occ = index.get(name, [])
    cand = []
    for (n, i) in occ:
        fc = file_cat(n)
        if fc == -1: continue
        s = clean[n][i]
        if not reads_name(s, name): continue
        cand.append((n, i))
    # 世界の行を先に
    cand.sort(key=lambda x: -file_cat(x[0]))
    tried = 0
    for (n, i) in cand:
        c, pth = line_effect(n, i, depth, visited, callee=name)
        if c > best: best, path = c, pth
        if best == 3: break
        tried += 1
        if tried > 40 and best >= 1: break
    if best == 3 or len(visited) == 1:
        memo[name] = (best, path, depth)
    return best, path

# ---- 台帳 ----
led = (open(LEDGER_PATH, 'rb').read() if LEDGER_PATH else git('show', f'{REF}:docs/機能の台帳.md')).decode('utf-8').splitlines()
rows = []
for ln in led:
    if re.match(r'^\| S\d\d-', ln):
        cols = [c.strip() for c in ln.strip().strip('|').split('|')]
        rows.append(cols)

base2paths = {}
for n in files:
    base2paths.setdefault(n.rsplit('/', 1)[-1], []).append(n)

ANCH_SPLIT = re.compile(r'[;；](?=\s*(?:[\w\./]+\.(?:cs|json|md|csproj):\d+:|—|\())')

def locate(fn, lno, expr):
    paths = base2paths.get(fn, [])
    paths = sorted(paths, key=lambda p: (not p.startswith('PriceOfBread.SimCore/'), 'Tests' in p))
    if not paths: return None
    n = paths[0]
    raw = files[n]
    e = expr.strip().rstrip(';').strip()
    if not e: return None
    hits = []
    if re.fullmatch(r'[A-Za-z_]\w*', e):
        for i, s in enumerate(clean[n]):
            if word_in(s, e): hits.append(i)
        # 宣言か代入の行を先に
        pref = [i for i in hits if any(t == e for t, k in assigns(clean[n][i])) or DECL_MEMBER.match(clean[n][i]) and word_in(clean[n][i], e) or METHOD_SIG.match(clean[n][i]) and word_in(clean[n][i], e)]
        if pref: hits = pref
    else:
        key = re.sub(r'\s+', ' ', e)[:60]
        for i, s in enumerate(raw):
            if key in re.sub(r'\s+', ' ', s): hits.append(i)
        if not hits:
            k2 = re.sub(r'\s+', ' ', e)[:25]
            for i, s in enumerate(raw):
                if k2 in re.sub(r'\s+', ' ', s): hits.append(i)
    if not hits: return None
    i = min(hits, key=lambda h: abs(h + 1 - lno))
    return n, i

def anchor_targets(n, i, expr):
    s = clean[n][i]
    base = n.rsplit('/', 1)[-1]
    e = expr.strip()
    if base.startswith('Coefficients'):
        m = re.fullmatch(r'[A-Za-z_]\w*', e)
        name = e if m else (DECL_MEMBER.match(s).group(1) if DECL_MEMBER.match(s) else None)
        return [(name, 'member')] if name else []
    if re.fullmatch(r'[A-Za-z_]\w*', e) and not word_in(s, e):
        return [(e, 'member')]
    if re.fullmatch(r'[A-Za-z_]\w*', e):
        kind = 'member'
        for t, k in assigns(s):
            if t == e: kind = k
        if METHOD_SIG.match(s) and word_in(s, e): kind = 'member'
        elif DECL_MEMBER.match(s): kind = 'member'
        elif e[0].islower(): kind = 'local'
        return [(e, kind)]
    tg = assigns(s)
    if tg: return tg
    ms = METHOD_SIG.match(s)
    if ms: return [(ms.group(1), 'member')]
    dm = DECL_MEMBER.match(s)
    if dm: return [(dm.group(1), 'member')]
    if re.match(r'^\s*return\b', s):
        mn, _ = enclosing_method(n, i)
        return [(mn, 'member')] if mn else []
    if re.search(r'\b(if|while|else)\b|\?', s):
        # 門＝塊の中の代入
        out = []
        end = block_end(n, i + 1) if s.rstrip().endswith('{') or (i + 1 < len(clean[n]) and clean[n][i + 1].strip() == '{') else i + 1
        for j in range(i, min(end + 1, i + 30)):
            for t in assigns(clean[n][j]):
                if t not in out: out.append(t)
            if re.match(r'^\s*(return|break|continue)\b', clean[n][j]):
                out.append(('門', 'gate'))
        return out or [('門', 'gate')]
    # 呼び出しの行＝働く（効きは呼び先）
    return [('呼び出し', 'gate')]

def fmt(loc):
    n = loc[0]; i = loc[1]
    t = n.replace('PriceOfBread.', '')
    return f'{t}:{i + 1}'

res = []
if os.environ.get('DBG'): rows = []
for cols in rows:
    if len(cols) < 12: cols += [''] * (12 - len(cols))
    rid, sysn, feat, exp, anc, owner, typ, com, verdict = cols[:9]
    anchors = [a.strip() for a in ANCH_SPLIT.split(anc) if a.strip()]
    best = -2; bpath = []; written = []; notes = []; gone = 0
    for a in anchors:
        if a.startswith('—') or a == '':
            notes.append('錨なし'); continue
        if a.startswith('('):
            notes.append('錨の注'); continue
        m = re.match(r'([\w\./]+\.(cs\.md|cs|json|md|csproj)):(\d+):(.*)$', a)
        if not m:
            notes.append('錨の形が読めない'); continue
        fn, ext, lno, expr = m.group(1), m.group(2), int(m.group(3)), m.group(4)
        if ext in ('json', 'csproj'):
            notes.append('データ'); continue
        if ext in ('md', 'cs.md'):
            notes.append('錨は履歴の文書（消えた）'); gone += 1; continue
        if '/' in fn and fn in files:
            loc0 = fn
        loc = locate(fn.rsplit('/', 1)[-1], lno, expr)
        if not loc:
            ids = [expr.strip()] if re.fullmatch(r'[A-Za-z_]\w*', expr.strip()) else re.findall(r'\.([A-Z]\w{3,})', expr)
            live = [x for x in ids if any(file_cat(n) >= 2 or file_cat(n) == -1 for n, _ in index.get(x, []))]
            if live:
                for name in live:
                    c, pth = member_cat(name, 1, frozenset())
                    written.append(name)
                    if c > best: best, bpath = c, pth
                notes.append('錨の行は動いた＝名で引いた')
            elif ids:
                notes.append(f'錨の名が木に無い({",".join(ids)[:40]})'); gone += 1
            else:
                notes.append(f'錨が引けない({fn}:{expr[:30]})')
            continue
        n, i = loc
        tgs = anchor_targets(n, i, expr)
        for name, kind in tgs:
            if kind == 'gate':
                fc0 = file_cat(n)
                if fc0 == 3 and insmask[n][i]:
                    s0 = clean[n][i]
                    k = s0.find('if (Instruments'); k = k if k >= 0 else s0.find('Instruments.')
                    if not (k > 0 and s0[:k].strip().strip('{}').strip()): fc0 = 1
                c, pth = max(fc0, 0), [(n, i, '門')]
                written.append(f'{name}@{n.rsplit("/",1)[-1]}:{i+1}')
            elif kind == 'local':
                c, pth = local_cat(n, i, name, 1, frozenset())
                written.append(name)
            else:
                c, pth = member_cat(name, 1, frozenset())
                written.append(name)
            if c > best: best, bpath = c, pth
    if best == -2 and not any(not x.startswith('錨') or x in ('錨なし',) for x in []) :
        pass
    if best == -2:
        # 錨の無い行は機能と期待の欄の英字の名から引く
        ids = [x for x in re.findall(r'\b([A-Z][a-z]+[A-Z]\w+)\b', feat + ' ' + exp) if x in index]
        live = [x for x in dict.fromkeys(ids) if any(file_cat(n) == -1 or file_cat(n) == 3 for n, _ in index.get(x, []))]
        for name in live[:4]:
            c, pth = member_cat(name, 1, frozenset())
            written.append(name)
            if c > best: best, bpath = c, pth
        if live: notes.append('錨なし→機能の欄の名で引いた')
        if not live:
            # c260lu の足し：機能の欄に引ける名が無い時は、根拠の欄（cols[9]）と持ち主の欄の名で引く
            ids2 = [x for x in re.findall(r'\b([A-Z][a-z]+[A-Z]\w+)\b', cols[9] + ' ' + owner) if x in index]
            live2 = [x for x in dict.fromkeys(ids2) if any(file_cat(n) == -1 or file_cat(n) == 3 for n, _ in index.get(x, []))]
            for name in live2[:4]:
                c, pth = member_cat(name, 1, frozenset())
                written.append(name)
                if c > best: best, bpath = c, pth
            if live2: notes.append('錨なし→根拠の欄の名で引いた')
    if best == -2:
        cat = '錨の名が木に無い' if gone else '判定できず'
    else:
        cat = CATNAME[max(best, 0)]
    wr = '・'.join(dict.fromkeys(written))[:200]
    rd = ' → '.join(fmt(x) for x in bpath[:3])
    flags = []
    if any(len(x) > 2 and x[2] == '打ち切り' for x in bpath): flags.append('打ち切り')
    if any(len(x) > 2 and x[2] == '門' for x in bpath): flags.append('門の行＝先を追わず')
    if any(len(x) > 2 and x[2] == '操作の口' for x in bpath): flags.append('画面の操作の口から呼ぶ')
    if any('欄の名' in x for x in notes): flags.append('錨なし＝名で引いた')
    if cat not in ('錨の名が木に無い',) and gone: flags.append('一部の錨が消えた')
    notes = flags + notes
    res.append([rid, feat, wr, cat, rd, '機械', verdict[:60], '・'.join(dict.fromkeys(notes))[:160]])

with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
    f.write('行\t機能\t書く値\t読み手の区分\t読む所\t手で確かめたか\t台帳の判定\t印と注\n')
    for r in res:
        f.write('\t'.join(x.replace('\t', ' ') for x in r) + '\n')
from collections import Counter
print(Counter(r[3] for r in res))
print(Counter((r[3], r[6][:6]) for r in res if r[3] in ('計器だけ', '無し')).most_common(20))
