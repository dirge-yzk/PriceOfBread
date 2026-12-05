# (1620) 合流の記録の読み手（vi の計器の初読み）：aib_s の pickRegions・pickDiff・oldOutside・newOutside を種ごとに足し、
# pickDiff÷pickRegions・oldOutside÷pickRegions・newOutside÷pickRegions を出す（読むだけ・判定ではない）。
# 器の外の定義は個体の単位（FindFactory が無いか Eligible でない）＝aib_rgo.py（財の単位・着工の startedGoods）とは別の定義。
#   python -I -X utf8 vi_aib.py <ins> <種の起点> <種の終わり>
import sys, os, statistics
ins, s0, s1 = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
cols = ('pickRegions', 'pickDiff', 'oldOutside', 'newOutside')
print('seed\t' + '\t'.join(cols) + '\tdiffShare\toldOutShare\tnewOutShare')
r = {k: [] for k in ('d', 'o', 'n')}
for s in range(s0, s1 + 1):
    p = os.path.join(ins, f'aib_s{s}.tsv')
    if not os.path.exists(p): print(f'{s}\t(表が無い)'); continue
    tot = dict.fromkeys(cols, 0.0)
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = {c: h.index(c) for c in cols}
        for line in f:
            c = line.rstrip('\r\n').split('\t')
            for k, i in ix.items():
                if i < len(c) and c[i]: tot[k] += float(c[i])
    pr = tot['pickRegions']
    d, o, n = (tot['pickDiff'] / pr, tot['oldOutside'] / pr, tot['newOutside'] / pr) if pr else (float('nan'),) * 3
    r['d'].append(d); r['o'].append(o); r['n'].append(n)
    print(f'{s}\t' + '\t'.join(f'{tot[k]:.0f}' for k in cols) + f'\t{d:.3f}\t{o:.3f}\t{n:.3f}')
if r['d']:
    print('median\t\t\t\t\t' + '\t'.join(f'{statistics.median(r[k]):.3f}' for k in ('d', 'o', 'n')))
