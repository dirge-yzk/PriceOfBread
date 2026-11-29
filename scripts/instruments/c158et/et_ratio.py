# (1465) c158et 同じ盤面の新÷旧（記録）：nation_s の人口と実質 GDP を、主な国と世界の和で、年の最後の四半期・種ごとの比の中央と幅
# 使い方: python et_ratio.py <腕の生> <基準の生> [種の最初 種の最後]
import sys, os, collections, statistics
A, B = sys.argv[1], sys.argv[2]
s0 = int(sys.argv[3]) if len(sys.argv) > 3 else 1
s1 = int(sys.argv[4]) if len(sys.argv) > 4 else 10
NS = ['イギリス', 'フランス', 'プロイセン', 'アメリカ', '日本', '清', 'ロシア', 'オーストリア', 'オスマン', '世界']
YS = ['1850', '1880', '1913', '1940']
COLS = ['populationK', 'realGdpPerYear']
def load(root, s):
    p = os.path.join(root, f'nation_s{s}.tsv'); out = {}
    if not os.path.exists(p): return out
    last = {}
    with open(p, encoding='utf-8', newline='') as f:
        hdr = f.readline().rstrip('\r\n').split('\t'); ix = {h: i for i, h in enumerate(hdr)}
        rows = collections.defaultdict(list)
        for line in f:
            r = line.rstrip('\r\n').split('\t'); y = r[ix['year']]
            if y in YS: rows[y].append(r)
    for y, rs in rows.items():
        qm = max(int(r[ix['quarter']]) for r in rs)
        for c in COLS:
            tot = 0.0
            for r in rs:
                if int(r[ix['quarter']]) != qm: continue
                try: v = float(r[ix[c]])
                except: v = float('nan')
                if v == v: tot += v
                if r[ix['nation']] in NS: out[(r[ix['nation']], y, c)] = out.get((r[ix['nation']], y, c), 0.0) + (v if v == v else 0.0)
            out[('世界', y, c)] = tot
    return out
rat = collections.defaultdict(list)
for s in range(s0, s1 + 1):
    a, b = load(A, s), load(B, s)
    for k, v in a.items():
        if k in b and b[k] > 0: rat[k].append(v / b[k])
print(f'# (1465) c158et 同じ盤面の新÷旧 腕 {A} ÷ 基準 {B}（種 {s0}〜{s1}・年の最後の四半期・同じ名の国の和）')
for c in COLS:
    print(f'## {c}')
    for n in NS:
        cells = []
        for y in YS:
            v = rat.get((n, y, c), [])
            cells.append(f'{y} 中央 {statistics.median(v):.3f}（{min(v):.3f}〜{max(v):.3f}）' if v else f'{y} なし')
        print(f'  {n}: ' + '・'.join(cells))
