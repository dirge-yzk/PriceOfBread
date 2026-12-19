# (2090) c309zg：紙の台本の盤。基準の生の trrail_s の写しを作って旧・新の台本と突然変異を回す。標準ライブラリだけ。
#   python -I -X utf8 boards.py <基準の trrail_s1.tsv> <作業フォルダ> <旧の台本> <新の台本> > 出力
import sys, os, subprocess, re
from decimal import Decimal

src, work, old, new = sys.argv[1:5]
os.makedirs(work, exist_ok=True)
raw = open(src, 'rb').read()
lines = raw.split(b'\n')
tail = b'' if lines[-1] != b'' else None
if lines[-1] == b'':
    lines.pop()
rows = [l.split(b'\t') for l in lines]
h = rows[0]
ci, cp, cw = h.index(b'railFreightInsGoldPerYear'), h.index(b'railFreightPaidGoldPerYear'), h.index(b'waterFlag')


def write(name, rr):
    p = os.path.join(work, name)
    with open(p, 'wb') as f:
        f.write(b'\n'.join(b'\t'.join(r) for r in rr) + b'\n')
    return p


def fmt(x):
    return repr(x).encode()


def mut(rr, idx, fn):
    out = [list(r) for r in rr]
    for i in idx:
        out[i][ci] = fn(out[i][ci])
    return out


land = [i for i in range(1, len(rows)) if rows[i][cw] == b'0' and float(rows[i][ci]) > 0 and rows[i][ci] == rows[i][cp]]
water = [i for i in range(1, len(rows)) if rows[i][cw] != b'0' and float(rows[i][ci]) > 0 and rows[i][ci] == rows[i][cp]]
sel200 = land[::max(1, len(land) // 200)][:200]
shift10 = lambda v: fmt(float(v) * 1.1)
unit = lambda v: str(Decimal(v.decode()) + Decimal(1).scaleb(Decimal(v.decode()).adjusted() - 9)).encode()
p0 = write('base.tsv', rows)
boards = {}
boards['B0'] = (p0, p0, '0/0')
shifted = mut(rows, sel200, shift10)
ps = write('b1.tsv', shifted)
boards['B1'] = (ps, ps, '0/非0')
boards['B2'] = (p0, write('b2.tsv', mut(rows, land[:1], unit)), '非0/0')
boards['B3'] = (p0, write('b3.tsv', mut(rows, land[:1], lambda v: unit(unit(v)))), '非0/非0')
boards['B4'] = (p0, write('b4.tsv', mut(rows, water[:1], shift10)), '0/0')
boards['B5'] = (p0, write('b5.tsv', mut(rows, land[:1], shift10)), '非0/非0')
cut = [r[:cp] + r[cp + 1:] for r in rows]
boards['B6'] = (p0, write('b6.tsv', cut), '非0/非0')
# B2b：印字の 1 つ分ちょうど（1000.000000 と 1000.000001・大きい方の桁の 1 つ分は 1e-6）
rb = [list(r) for r in rows]
rb[land[0]][ci] = rb[land[0]][cp] = b'1000.000000'
ra = [list(r) for r in rb]
ra[land[0]][ci] = b'1000.000001'
boards['B2b'] = (write('b2b0.tsv', rb), write('b2b1.tsv', ra), '0/0')


def run(script, a, b):
    r = subprocess.run([sys.executable, '-I', '-X', 'utf8', script, a, b], capture_output=True)
    return r.returncode


def mutant(name, f):
    s = open(new, 'rb').read().decode('utf-8')
    t = f(s)
    assert t != s, name
    p = os.path.join(work, name + '.py')
    open(p, 'wb').write(t.encode('utf-8'))
    return p


m1 = mutant('M1_changed_only', lambda s: s.replace("        if rb[c_w] == b'0':\n            vi, vp = float(rb[c_ins])", "        if rb[c_w] == b'0' and ra[c_ins] != rb[c_ins]:\n            vi, vp = float(rb[c_ins])"))
m2 = mutant('M2_wide', lambda s: s.replace('* (1 + 1e-6)', '* 10'))
m3 = mutant('M3_nomargin', lambda s: s.replace(' * (1 + 1e-6)', ''))
fail = 0
print('盤\t予言(旧/新)\t旧\t新\t判定')
for k, (a, b, pred) in boards.items():
    o, n = run(old, a, b), run(new, a, b)
    po, pn = pred.split('/')
    exp = lambda x, p: (x == 0) == (p == '0')
    ok = exp(o, po) and exp(n, pn)
    fail += (not ok)
    print(k, pred, o, n, '合格' if ok else '不合格', sep='\t')
print('突然変異（新の台本を壊す）：赤になるべき盤で 0 を返す＝赤）')
for name, p, board, want in (('M1', m1, 'B1', '0'), ('M2', m2, 'B3', '0'), ('M3', m3, 'B2', '非0')):
    a, b, _ = boards[board]
    r = run(p, a, b)
    print(name, board, '戻り', r, '予言', want, sep='\t')
print('不合格', fail)
