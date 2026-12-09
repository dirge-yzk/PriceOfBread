# (1751) 合流の記録：工場の能力の和（recipeout_s の class F・労働の財を除く capacitySum）を国ごと・年ごとに基線と腕で並べる（反証役 v2 の中 1 (b)・記録だけ）。
#   python -I -X utf8 natcap.py <基線の生> <腕の生> <種の起点> <種の数> [国,...]
import sys, os, collections
LABOR = {'労働力', '農業労働力', '高度労働力'}
def load(d, seeds, years):
    s = collections.defaultdict(float)
    for sd in seeds:
        p = os.path.join(d, 'recipeout_s%d.tsv' % sd)
        if not os.path.exists(p): continue
        L = open(p, encoding='utf-8').read().splitlines(); h = L[0].split('\t'); ix = {k: i for i, k in enumerate(h)}
        for l in L[1:]:
            x = l.split('\t')
            if x[ix['class']] != 'F' or x[ix['good']] in LABOR: continue
            y = int(x[ix['year']])
            if y not in years: continue
            try: v = float(x[ix['capacitySum']])
            except ValueError: continue
            if v == v: s[(y, x[ix['nation']])] += v / len(seeds)
    return s
b, a, sb, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
nats = sys.argv[5].split(',') if len(sys.argv) > 5 else ['イギリス', 'ヴェネツィア', 'ソコト', 'フランス', 'プロイセン', 'アメリカ', '清', 'ロシア']
seeds = range(sb, sb + n); years = {1790, 1850, 1880, 1910}
B, A = load(b, seeds, years), load(a, seeds, years)
print('year\tnation\tbase\tarm\tarm/base')
for y in sorted(years):
    for nt in nats:
        x, z = B.get((y, nt), 0.0), A.get((y, nt), 0.0)
        print('%d\t%s\t%.4g\t%.4g\t%s' % (y, nt, x, z, ('%.4f' % (z / x)) if x > 0 else 'nan'))
