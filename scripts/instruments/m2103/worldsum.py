import sys, glob, os, re, collections
# stock_s の国の行から、年ごとの世界の人口（populationK）と実質 GDP（gdpRealPerYear）の和（その年の最後の行）を種ごとに出し、腕÷基準を並べる（読むだけ・記録）
def load(d, years):
    out = {}
    for f in glob.glob(os.path.join(d, 'stock_s*.tsv')):
        s = int(re.search(r'stock_s(\d+)\.tsv$', f).group(1))
        last = {}
        with open(f, encoding='utf-8') as fh:
            h = fh.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
            for ln in fh:
                v = ln.rstrip('\n').split('\t')
                if len(v) != len(h): continue
                y = int(float(v[ix['year']]))
                if y not in years: continue
                t = int(v[ix['time']].lstrip('q'))
                key = (y, v[ix['nation']])
                if key not in last or t >= last[key][0]:
                    last[key] = (t, float(v[ix['populationK']]), float(v[ix['gdpRealPerYear']]))
        agg = collections.defaultdict(lambda: [0.0, 0.0])
        for (y, n), (t, p, g) in last.items():
            if t == max(tt for (yy, nn), (tt, _, _) in last.items() if yy == y):
                agg[y][0] += p; agg[y][1] += g
        out[s] = agg
    return out
years = {1800, 1850, 1913, 1949}
a = load(sys.argv[1], years); b = load(sys.argv[2], years)
for y in sorted(years):
    rp = [a[s][y][0] / b[s][y][0] for s in sorted(a) if s in b and b[s][y][0] > 0]
    rg = [a[s][y][1] / b[s][y][1] for s in sorted(a) if s in b and b[s][y][1] > 0]
    if rp: print(y, '人口 腕÷基準 %.3f〜%.3f' % (min(rp), max(rp)), '実質GDP 腕÷基準 %.3f〜%.3f' % (min(rg), max(rg)), '種', len(rp))
