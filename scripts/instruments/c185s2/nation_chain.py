# (1610) 反証役の中 3（普の食の値の跳ね）を読む記録の台本。1 国の食の鎖（小麦粉・パン）を slotcmp_s の書く年（1784・1791・1801…10 年ごと）で集計し、
# 基線と腕を並べる：工場の数・席の和（scale）・能力の和（actualCapacity）・産出の和（actualOutput）・頭数の和（actualHeads）・産出÷能力。
# 使い方：python -I -X utf8 nation_chain.py <基線の生> <腕の生> <種> <国の名> <年...>
import sys, os

def path_of(root, s):
    p = os.path.join(root, 'slotcmp_s%s.tsv' % s)
    return p if os.path.exists(p) else os.path.join(root, 'ins', 'slotcmp_s%s.tsv' % s)

def agg(path, nation, years):
    out = {}
    with open(path, 'rb') as f:
        head = f.readline().decode('utf-8').rstrip('\r\n').split('\t'); ix = {h: i for i, h in enumerate(head)}
        for raw in f:
            c = raw.decode('utf-8').rstrip('\r\n').split('\t')
            if c[ix['nation']] != nation or c[ix['year']] not in years: continue
            g = c[ix['good']]
            if g not in ('小麦粉', 'パン'): continue
            k = (c[ix['year']], g); a = out.setdefault(k, [0, 0.0, 0.0, 0.0, 0.0])
            def f_(n):
                try:
                    v = float(c[ix[n]]); return v if v == v else 0.0
                except ValueError: return 0.0
            a[0] += 1; a[1] += f_('scale'); a[2] += f_('actualCapacity'); a[3] += f_('actualOutput'); a[4] += f_('actualHeads')
    return out

base, arm, s, nation = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4]
years = set(sys.argv[5:])
B = agg(path_of(base, s), nation, years); A = agg(path_of(arm, s), nation, years)
print('年\t財\t工場 基/腕\t席 基/腕\t能力 基/腕\t産出 基/腕\t頭数 基/腕\t稼働 基/腕')
for y in sorted(years):
    for g in ('小麦粉', 'パン'):
        b = B.get((y, g), [0, 0, 0, 0, 0]); a = A.get((y, g), [0, 0, 0, 0, 0])
        u = lambda x: x[3] / x[2] if x[2] > 0 else float('nan')
        print('%s\t%s\t%d/%d\t%.1f/%.1f\t%.1f/%.1f\t%.1f/%.1f\t%.1f/%.1f\t%.2f/%.2f' % (y, g, b[0], a[0], b[1], a[1], b[2], a[2], b[3], a[3], b[4], a[4], u(b), u(a)))
