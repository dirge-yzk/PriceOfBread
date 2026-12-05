# (1610) 反証役の中 1（PlaceSlots の州の換算 k に l の違う工場が混ざる）を読む記録の台本。
# 各工場（国・州・財・製法）の slotsOn=1 の最初の行で 新の能力÷旧の能力（newCapacity÷oldCapacity）を取り、
# 財の群（小麦粉・パン・他）ごとに件数・四分位・3 倍超の件数を出す。眠って置かれた工場の膨らみは上の尾に出る。
# 使い方：python -I -X utf8 place_ratio.py <生のフォルダ> <種...>（slotcmp_s<種>.tsv を読む・旧の能力の式は取り分の分母が l で動くので参考）
#         python -I -X utf8 place_ratio.py --pair <基線の生> <腕の生> <種...>（主に読む＝同じ工場の置きの直後の新の能力の 腕÷基線）
import sys, os

def q(xs, p):
    if not xs: return float('nan')
    xs = sorted(xs); i = (len(xs) - 1) * p; lo = int(i); hi = min(lo + 1, len(xs) - 1)
    return xs[lo] + (xs[hi] - xs[lo]) * (i - lo)

def read(path):
    seen = {}; groups = {'小麦粉': [], 'パン': [], '他': []}
    with open(path, 'rb') as f:
        head = f.readline().decode('utf-8').rstrip('\r\n').split('\t'); ix = {h: i for i, h in enumerate(head)}
        for raw in f:
            c = raw.decode('utf-8').rstrip('\r\n').split('\t')
            if c[ix['slotsOn']] != '1': continue
            key = (c[ix['nation']], c[ix['region']], c[ix['good']], c[ix['recipe']])
            if key in seen: continue
            seen[key] = 1
            try: o = float(c[ix['oldCapacity']]); n = float(c[ix['newCapacity']])
            except ValueError: continue
            if not (o > 1e-9) or n != n: continue
            g = key[2] if key[2] in ('小麦粉', 'パン') else '他'
            groups[g].append(n / o)
    return groups

def first_caps(path):
    out = {}
    with open(path, 'rb') as f:
        head = f.readline().decode('utf-8').rstrip('\r\n').split('\t'); ix = {h: i for i, h in enumerate(head)}
        for raw in f:
            c = raw.decode('utf-8').rstrip('\r\n').split('\t')
            if c[ix['slotsOn']] != '1': continue
            key = (c[ix['nation']], c[ix['region']], c[ix['good']], c[ix['recipe']])
            if key in out: continue
            try: out[key] = (c[ix['year']] + 'Q' + c[ix['q']], float(c[ix['newCapacity']]))
            except ValueError: pass
    return out

def path_of(root, s):
    p = os.path.join(root, 'slotcmp_s%s.tsv' % s)
    return p if os.path.exists(p) else os.path.join(root, 'ins', 'slotcmp_s%s.tsv' % s)

if sys.argv[1] == '--pair':
    # 同じ種の 腕÷基線 を同じ工場・同じ置きの四半期で（置きの直後の能力）。頭数で置いた工場は約 1・眠って置かれた l の違う工場は膨らむ。
    base, arm = sys.argv[2], sys.argv[3]
    for s in sys.argv[4:]:
        A = first_caps(path_of(arm, s)); B = first_caps(path_of(base, s))
        g = {'小麦粉': [], 'パン': [], '他': []}
        for k, (t, n) in A.items():
            if k not in B or B[k][0] != t or not (B[k][1] > 1e-9) or n != n: continue
            g[k[2] if k[2] in ('小麦粉', 'パン') else '他'].append(n / B[k][1])
        for k in ('小麦粉', 'パン', '他'):
            xs = g[k]
            print('種%s\t%s\t組 %d\tq05 %.3f\tq25 %.3f\t中央 %.3f\tq75 %.3f\tq95 %.3f\t2倍超 %d\t5倍超 %d' % (s, k, len(xs), q(xs, .05), q(xs, .25), q(xs, .5), q(xs, .75), q(xs, .95), sum(1 for x in xs if x > 2), sum(1 for x in xs if x > 5)))
    sys.exit(0)

root = sys.argv[1]
for s in sys.argv[2:]:
    g = read(path_of(root, s))
    for k in ('小麦粉', 'パン', '他'):
        xs = g[k]
        print('種%s\t%s\t件数 %d\tq25 %.3f\t中央 %.3f\tq75 %.3f\tq95 %.3f\t3倍超 %d' % (s, k, len(xs), q(xs, .25), q(xs, .5), q(xs, .75), q(xs, .95), sum(1 for x in xs if x > 3)))
