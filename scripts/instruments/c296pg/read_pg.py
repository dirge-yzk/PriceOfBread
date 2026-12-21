# (2036) c296pg prodguard_s の読み手（読むだけ）。使い方：python -I -X utf8 read_pg.py <prodguard_*.tsv を含む出力フォルダ> [国の上位の数]
# 出すもの：全期間・10 年ごとの overV/madeV・underV/madeV・inShortV/inGotV・inUnusedV/inGotV・negRetV/inGotV・retTieV/inGotV・
#   prodBookDiffQ/prodBookQ・orderDiffQ（絶対）・lagProdMonths・zeroClampQ（(2061) c303lb で w1 の 3 列を消し 2 列を足した＝21 列）、国ごとの overV の割合の上位、国×年（--nation-year で全行）。
import sys, glob, os, collections
d = sys.argv[1]; top = int(sys.argv[2]) if len(sys.argv) > 2 and sys.argv[2].isdigit() else 7
files = sorted(glob.glob(os.path.join(d, '**', 'prodguard*.tsv'), recursive=True))
if not files: sys.exit('prodguard の表が無い: ' + d)
cols = None
dec = collections.defaultdict(lambda: collections.defaultdict(float))
nat = collections.defaultdict(lambda: collections.defaultdict(float))
ny = collections.defaultdict(lambda: collections.defaultdict(float))
tot = collections.defaultdict(float); nations = set(); maxbook = 0.0; maxorder = 0.0; maxorder_rel = 0.0; rows = 0
for f in files:
    with open(f, encoding='utf-8') as fh:
        h = fh.readline().rstrip('\n').split('\t')
        assert len(h) == 21, (f, len(h))
        ix = {k: i for i, k in enumerate(h)}
        for ln in fh:
            v = ln.rstrip('\n').split('\t')
            if len(v) != 21: continue
            rows += 1
            y = int(v[ix['year']]); n = v[ix['nation']]; nations.add(n)
            num = {k: float(v[ix[k]]) for k in h[4:]}
            for tgt, key in ((dec[y // 10 * 10], None), (nat[n], None), (ny[(n, y)], None), (tot, None)):
                for k, x in num.items(): tgt[k] += x
            if num['prodBookQ'] > 0: maxbook = max(maxbook, num['prodBookDiffQ'] / num['prodBookQ'])
            maxorder = max(maxorder, num['orderDiffQ'])
            if num['prodBookQ'] > 0: maxorder_rel = max(maxorder_rel, num['orderDiffQ'] / num['prodBookQ'])
def r(a, b): return (a / b) if b else float('nan')
def line(t):
    return ' '.join('%s=%.4g' % (k, x) for k, x in (
        ('over/made', r(t['overV'], t['madeV'])), ('under/made', r(t['underV'], t['madeV'])), ('short/got', r(t['inShortV'], t['inGotV'])),
        ('unused/got', r(t['inUnusedV'], t['inGotV'])), ('negRet/got', r(t['negRetV'], t['inGotV'])), ('retTie/got', r(t['retTieV'], t['inGotV'])),
        ('bookDiff/bookQ', r(t['prodBookDiffQ'], t['prodBookQ'])), ('orderDiffQ', t['orderDiffQ']), ('lagProdMonths', t['lagProdMonths']), ('zeroClampQ', t['zeroClampQ'])))
print('rows=%d nations=%d' % (rows, len(nations)))
print('ALL', line(tot), 'retV=%.4g trickleV=%.4g madeV=%.4g inGotV=%.4g' % (tot['retV'], tot['trickleV'], tot['madeV'], tot['inGotV']))
print('max prodBookDiffQ/prodBookQ (州×四半期)=%.3g  max orderDiffQ (絶対)=%.3g  max orderDiffQ/prodBookQ=%.3g' % (maxbook, maxorder, maxorder_rel))
for y in sorted(dec): print(y, line(dec[y]))
s = sum(t['overV'] for t in nat.values())
print('国の overV の割合の上位', top)
for n, t in sorted(nat.items(), key=lambda kv: -kv[1]['overV'])[:top]: print('  %s %.1f%%  over/made=%.4g' % (n, 100 * r(t['overV'], s), r(t['overV'], t['madeV'])))
if '--nation-year' in sys.argv:
    for (n, y), t in sorted(ny.items()): print(n, y, line(t))
