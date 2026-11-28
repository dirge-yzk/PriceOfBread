# (1445) 問い3 の横断の 2：q3_collapse を〈国が生きている〉（nation_s の populationK が 1900 年に 1850 年の 0.5 倍以上）に絞る。
# 引数：<raw> <out> <種の始め> <種の終わり>。出力：<out>/q3b_alive.tsv・標準出力に要約
import sys, collections
raw, out, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
pop = {}
for s in range(s0, s1 + 1):
    with open(f"{raw}/nation_s{s}.tsv", encoding='utf-8') as f:
        h = next(f).rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for ln in f:
            c = ln.split('\t'); y = int(c[ix['year']])
            if y in (1850, 1900): pop[(s, c[ix['nation']], y)] = float(c[ix['populationK']] or 0)
rows = []
with open(f"{out}/q3_collapse.tsv", encoding='utf-8') as f:
    h = next(f).rstrip('\n').split('\t')
    for ln in f:
        c = ln.rstrip('\n').split('\t'); s, n = int(c[0]), c[1]
        p0, p1 = pop.get((s, n, 1850), 0), pop.get((s, n, 1900), 0)
        if p0 > 0 and p1 >= 0.5 * p0: rows.append(c + [f"{p0:.0f}", f"{p1:.0f}", f"{float(c[3]) / p1 * 1000 if p1 else 0:.4g}"])
with open(f"{out}/q3b_alive.tsv", 'w', encoding='utf-8', newline='') as fo:
    fo.write('\t'.join(h + ['popK1850', 'popK1900', 'capPerMille1900']) + '\n')
    for r in rows: fo.write('\t'.join(r) + '\n')
col = [r for r in rows if float(r[4]) < 0.01]
print('生きている国×種', len(rows), '崩れた', len(col), '比<0.1', sum(float(r[4]) < 0.1 for r in rows))
print('崩れた側 1900 年の所得 ≤0', sum(float(r[5]) <= 0 for r in col), '/', len(col), '・崩れない側', sum(float(r[5]) <= 0 for r in rows if float(r[4]) >= 0.01), '/', sum(float(r[4]) >= 0.01 for r in rows))
cn = collections.Counter(r[1] for r in col); print('崩れた国', cn.most_common(45))
ok = collections.Counter(r[1] for r in rows if float(r[4]) >= 0.3); print('崩れない国（比≥0.3）', ok.most_common(30))
