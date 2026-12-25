"""(2256) c349na の世界の効きの〈始まり〉を読む（記録だけ・門ではない・腕の前に書いた）：種ごとに、表が基準と最初に違う四半期を、兵器 6 財の最初の開いた四半期（腕の disc_s の E の行）と並べる。
engineer_s は必要性の列 needTerm を外して比べる（この線が直に書き換える列）。
使い方：python -I -X utf8 na_diff.py <基準の生> <腕の生> 1,2,…"""
import os, sys
B, A = sys.argv[1:3]; ROWS = ('装甲艦', '機関銃', '弩級戦艦', '戦車', '軍用機', '化学兵器')
def first(t, s, drop=()):
    p, q = (f'{d}/{t}_s{s}.tsv' for d in (B, A))
    if not (os.path.exists(p) and os.path.exists(q)): return '表が無い'
    with open(p, encoding='utf-8') as f, open(q, encoding='utf-8') as g:
        h = f.readline().rstrip('\r\n').split('\t'); h2 = g.readline().rstrip('\r\n').split('\t')
        if h != h2: return '見出しが違う'
        ix = [h.index(c) for c in drop if c in h]; k = h.index('quarter') if 'quarter' in h else 0
        while True:
            x, y = f.readline(), g.readline()
            if not x and not y: return None
            if x == y: continue
            if not x or not y: return '長さ', (x or y).split('\t')[k]
            a, b = x.rstrip('\r\n').split('\t'), y.rstrip('\r\n').split('\t')
            for i in ix:
                if i < len(a) and i < len(b): a[i] = b[i] = ''
            if a != b: return a[k], [(h[i], a[i], b[i]) for i in range(min(len(a), len(b))) if a[i] != b[i]][:2]
for s in sys.argv[3].split(','):
    with open(f'{A}/disc_s{s}.tsv', encoding='utf-8') as f:
        h = f.readline().rstrip('\r\n').split('\t'); E = [l.rstrip('\r\n').split('\t') for l in f]
    q = [int(r[h.index('quarter')]) for r in E if len(r) == len(h) and r[h.index('kind')] == 'E' and r[h.index('row')] in ROWS]
    print('種', s, '兵器の最初の四半期', min(q) if q else '-', '／最初の違い', {t: first(t, s) for t in ('nation', 'region', 'stock', 'wars', 'disc')}, '／技師の表（needTerm を外す）', first('engineer', s, ('needTerm',))); sys.stdout.flush()
