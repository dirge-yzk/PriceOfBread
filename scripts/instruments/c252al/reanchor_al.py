# (1849) c252al 機能の台帳の錨の取り直し：旧の木で引けて新しい木で引けない錨を、行の対応（difflib）で新しい行へ写す。
# 旧の行が消えた錨は〈—（(1849) c252al で消した・台帳 A079）〉に置き換える（(1846) c251bx の前例の形）。
# 使い方: python -I -X utf8 reanchor_al.py <repo> <旧の木> <新しい木> <docs/機能の台帳.md>
import sys, re, subprocess, difflib
repo, old, new, md = sys.argv[1:5]
def tracked(c):
    return [p for p in subprocess.run(['git', '-C', repo, 'ls-tree', '-r', '--name-only', c], capture_output=True, text=True).stdout.split('\n') if p]
def byname(c):
    d = {}
    for p in tracked(c): d.setdefault(p.split('/')[-1], []).append(p)
    return d
BO, BN = byname(old), byname(new)
def resolve(b, fn):
    c = [p for p in b.get(fn, []) if p.startswith('PriceOfBread.SimCore/')] or b.get(fn, [])
    return c[0] if c else None
cache = {}
def lines(c, p):
    k = (c, p)
    if k not in cache:
        cache[k] = subprocess.run(['git', '-C', repo, 'show', f'{c}:{p}'], capture_output=True).stdout.decode('utf-8-sig', errors='replace').split('\n')
    return cache[k]
maps = {}
def mapping(p):
    if p not in maps:
        a, b = lines(old, p), lines(new, p); m = {}
        for blk in difflib.SequenceMatcher(None, a, b, autojunk=False).get_matching_blocks():
            for i in range(blk.size): m[blk.a + i + 1] = blk.b + i + 1
        maps[p] = m
    return maps[p]
DEAD = '—（(1849) c252al で消した・台帳 A079）'
text = open(md, 'rb').read().decode('utf-8')
out = []; moved = dead = 0; rows_dead = []
for l in text.split('\n'):
    if re.match(r'^\| S\d\d-', l):
        cells = l.split('|')
        anc = cells[5]
        parts = [a.strip() for a in anc.strip().split(';')]
        newp = []; changed = False
        for a in parts:
            m = re.match(r'^([^:]+):(\d+):(.+)$', a)
            if not m: newp.append(a); continue
            fn, ln, tok = m.group(1), int(m.group(2)), m.group(3)
            po = resolve(BO, fn) if '/' not in fn else fn
            pn = resolve(BN, fn) if '/' not in fn else fn
            okold = po is not None and 1 <= ln <= len(lines(old, po)) and tok in lines(old, po)[ln - 1]
            oknew = pn is not None and 1 <= ln <= len(lines(new, pn)) and tok in lines(new, pn)[ln - 1]
            if not okold or oknew: newp.append(a); continue
            if pn is None: newp.append(DEAD); dead += 1; changed = True; continue
            nl = mapping(po).get(ln)
            if nl is not None and tok in lines(new, pn)[nl - 1]:
                newp.append(f'{fn}:{nl}:{tok}'); moved += 1; changed = True
            else:
                newp.append(DEAD); dead += 1; changed = True
        if changed:
            seen = []; [seen.append(x) for x in newp if x not in seen]
            cells[5] = ' ' + ';'.join(seen) + ' '
            if all(x == DEAD for x in seen): rows_dead.append(cells[1].strip())
            l = '|'.join(cells)
    out.append(l)
open(md, 'wb').write('\n'.join(out).encode('utf-8'))
print('moved', moved, 'dead', dead, 'rows_all_dead', ' '.join(rows_dead))
