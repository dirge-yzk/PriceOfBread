# (2011) 合流：mu の腕の前の反証役 pv 低 1 の記録（門ではない）＝国ごとに最も大きい州の人口の割合の 腕÷基線。
# 使い方: python -I -X utf8 topshare.py <基線の生> <腕の生> <種の起点> <種の数>
# 1850・1900 年と最後の年の最後の四半期で、国ごとに max(州の populationK)÷Σ州の populationK（activeFlag=1・国の人口 100 千人以上）を取り、国の平均を種ごとに出す。最後に種の平均の比。
import sys
base, arm, s0, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])


def read(d, s):
    last = {}
    with open(f'{d}/region_s{s}.tsv', encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        ix = {k: i for i, k in enumerate(h)}
        for line in f:
            c = line.rstrip('\n').split('\t')
            if c[ix['activeFlag']] != '1':
                continue
            y, q = int(c[ix['year']]), int(c[ix['quarter']])
            last.setdefault(y, {}).setdefault(q, {}).setdefault(c[ix['nation']], []).append(float(c[ix['populationK']]))
    ymax = max(last)
    out = {}
    for y in (1850, 1900, ymax):
        if y not in last:
            continue
        qd = last[y][max(last[y])]
        v = [max(p) / sum(p) for p in qd.values() if sum(p) >= 100]
        out['end' if y == ymax else y] = sum(v) / len(v) if v else float('nan')
    return out


print('seed\tkey\tbase\tarm\tratio')
acc = {}
for s in range(s0, s0 + n):
    b, a = read(base, s), read(arm, s)
    for k in b:
        if k in a:
            print(f'{s}\t{k}\t{b[k]:.4f}\t{a[k]:.4f}\t{a[k] / b[k]:.4f}')
            acc.setdefault(k, [0.0, 0.0])
            acc[k][0] += b[k]; acc[k][1] += a[k]
for k, (bb, aa) in acc.items():
    print(f'mean\t{k}\t{bb / n:.4f}\t{aa / n:.4f}\t{aa / bb:.4f}')
