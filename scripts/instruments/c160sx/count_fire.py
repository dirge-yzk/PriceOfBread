"""(1480) sx：発火の条件に近い数＝region_s で〈兵＞1 人かつ住民（populationK−soldierK）＜1 人〉の州×四半期（単位は千人＝0.001）。
python count_fire.py <dir>...  ＝dir ごとに数と、州ごとの最初と最後の年・その四半期の国の州の数。"""
import sys, os, collections

def rows(p):
    with open(p, encoding='utf-8') as fh:
        h = fh.readline().rstrip('\n').split('\t')
        ix = {k: h.index(k) for k in ('quarter', 'year', 'nationIndex', 'nation', 'region', 'populationK', 'soldierK', 'activeFlag')}
        for line in fh:
            f = line.rstrip('\n').split('\t')
            yield {k: f[i] for k, i in ix.items()}

for d in sys.argv[1:]:
    tot = 0; tot_any0 = 0; nreg = 0
    ev = collections.OrderedDict()
    files = sorted([f for f in os.listdir(d) if f.startswith('region_s') and f.endswith('.tsv')], key=lambda f: int(f[8:-4]))
    for f in files:
        sd = int(f[8:-4])
        nat_regions = collections.Counter()
        cand = []
        for r in rows(os.path.join(d, f)):
            q = int(r['quarter']); nat_regions[(q, r['nationIndex'])] += 1
            try: pop = float(r['populationK']); sol = float(r['soldierK'])
            except ValueError: continue
            res = pop - sol
            if sol > 0.001 and res < 0.001:
                cand.append((q, r))
            if sol > 0 and res <= 0: tot_any0 += 1
        for q, r in cand:
            tot += 1
            k = (sd, r['region'], r['nation'])
            n = nat_regions[(q, r['nationIndex'])]
            if k not in ev: ev[k] = [r['year'], r['year'], 0, n, n, float(r['soldierK'])]
            e = ev[k]; e[1] = r['year']; e[2] += 1; e[3] = min(e[3], n); e[4] = max(e[4], n); e[5] = max(e[5], float(r['soldierK']))
    print(f'## {d}: 種 {len(files)}・兵＞0.001K かつ住民＜0.001K の州×四半期 {tot}・兵＞0 かつ住民≦0 {tot_any0}')
    for k, e in ev.items():
        print(f'  s{k[0]} {k[1]}（{k[2]}） {e[0]}〜{e[1]} {e[2]} 四半期・国の州の数 {e[3]}〜{e[4]}・兵の最大 {e[5]:.4g}K')
