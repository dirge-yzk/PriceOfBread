# (1445) 問い3 の大きさ：資本家の所得が負の国×種×年（class_s の標本年 1880〜1949）で、負の所得×12 を名目 GDP（nation_s・同じ年の最後の四半期）と比べる。
# 負の所得は月末の精算で貯蓄を負にし、BackstopNegativeSavings（Simulation.cs:2480）が外からの与信で 0 へ埋める額の下限〈推〉。
# 引数：<raw> <out> <種の始め> <種の終わり>。出力：<out>/q7_loss.tsv・標準出力
import sys, statistics as st, collections
raw, out, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
g = {}
for s in range(s0, s1 + 1):
    with open(f"{raw}/nation_s{s}.tsv", encoding='utf-8') as f:
        h = next(f).rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for ln in f:
            c = ln.split('\t'); g[(s, c[ix['nation']], int(c[ix['year']]))] = float(c[ix['nominalGdpPerYear']] or 0)
R = []
with open(f"{out}/q1_cls.tsv", encoding='utf-8') as f:
    next(f)
    for ln in f:
        c = ln.rstrip('\n').split('\t'); s, n, y = int(c[0]), c[1], int(c[2])
        if y < 1880: continue
        capK, e = float(c[3]), float(c[6]); gd = g.get((s, n, y), 0)
        if gd > 0: R.append((s, n, y, capK, e, -e * 12 / gd if e < 0 else 0.0))
with open(f"{out}/q7_loss.tsv", 'w', encoding='utf-8', newline='') as fo:
    fo.write("seed\tnation\tyear\tcapK\tcapEarnedPerMonth\tlossOverGdp\n")
    for r in R: fo.write('\t'.join(f"{v:.4g}" if isinstance(v, float) else str(v) for v in r) + '\n')
neg = [r for r in R if r[4] < 0]
print('国×種×年', len(R), '所得が負', len(neg), '・そのうち資本家 <1 人（capK<0.001）', sum(r[3] < 1e-3 for r in neg), '・資本家 ≥1 人で負', sum(r[3] >= 1e-3 for r in neg))
l = [r[5] for r in neg]; print('負の所得×12÷名目 GDP の中央', st.median(l) if l else 0, '・90%', sorted(l)[int(0.9 * len(l))] if l else 0, '・最大', max(l) if l else 0)
for y in (1900, 1930):
    tot = collections.Counter(); 
    for r in R:
        if r[2] == y: tot['n'] += 1; tot['neg'] += r[4] < 0
    print(y, dict(tot))
