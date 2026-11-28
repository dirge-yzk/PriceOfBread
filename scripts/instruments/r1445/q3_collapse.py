# (1445) 問い3 の横断：国×種で資本家の人数の 1850 年に対する 1900 年の比・1900 年と 1930 年の所得の符号・与信の返せる額の上限。
# 引数：<out>（q1_cls.tsv を読む）。出力：<out>/q3_collapse.tsv・標準出力に要約（崩れた国×種〔比 <0.01〕の数と国の一覧）
import sys, collections
out = sys.argv[1]
D = collections.defaultdict(dict)
with open(f"{out}/q1_cls.tsv", encoding='utf-8') as f:
    next(f)
    for ln in f:
        c = ln.rstrip('\n').split('\t'); D[(int(c[0]), c[1])][int(c[2])] = [float(x) for x in c[3:]]
rows = []
for (s, n), yr in D.items():
    if 1850 not in yr or 1900 not in yr or not yr[1850][0] > 1: continue
    r = yr[1900][0] / yr[1850][0]
    e19 = yr[1900][3]; e30 = yr.get(1930, [float('nan')] * 9)[3]
    rc19 = yr[1900][8]; rc30 = yr.get(1930, [float('nan')] * 9)[8]
    rows.append((s, n, yr[1850][0], yr[1900][0], r, e19, e30, rc19, rc30))
with open(f"{out}/q3_collapse.tsv", 'w', encoding='utf-8', newline='') as fo:
    fo.write("seed\tnation\tcapK1850\tcapK1900\tratio\tearned1900\tearned1930\trepayCap1900\trepayCap1930\n")
    for r in sorted(rows, key=lambda x: x[4]): fo.write('\t'.join(f"{v:.4g}" if isinstance(v, float) else str(v) for v in r) + '\n')
col = [r for r in rows if r[4] < 0.01]
print('国×種', len(rows), '崩れた（比<0.01）', len(col), '比<0.1', sum(r[4] < 0.1 for r in rows))
print('崩れた国×種のうち 1900 年の所得 ≤0', sum(r[5] <= 0 for r in col), '／崩れない国×種で ≤0', sum(r[5] <= 0 for r in rows if r[4] >= 0.01), 'of', sum(r[4] >= 0.01 for r in rows))
cn = collections.Counter(r[1] for r in col)
print('崩れた国（種の数）', cn.most_common(40))
