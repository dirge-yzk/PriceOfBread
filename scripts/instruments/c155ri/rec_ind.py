# (1442) c155ri 記録：英と清の工業化度（cons_s の industrializationIndex の州の和・その年の最後の四半期・10 種の平均）を腕と基線で並べる（読むだけ）。
import sys, csv, collections
arm, base = sys.argv[1], sys.argv[2]
NAT = ('イギリス', '清', 'プロイセン', 'フランス', 'ロシア', 'アメリカ'); YRS = ('1790', '1800', '1810', '1823')   # cons_s は 1783〜1823 だけ（計器の窓）
def read(raw):
    S = collections.defaultdict(float)
    for s in range(1, 11):
        last = {}
        rows = []
        with open(f"{raw}/cons_s{s}.tsv", newline='', encoding='utf-8') as f:
            rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
            for row in rd:
                y = row[ix['year']]; n = row[ix['nation']]
                if y not in YRS or n not in NAT: continue
                q = int(row[ix['quarter']])
                rows.append((y, n, q, float(row[ix['industrializationIndex']] or 0)))
        for y, n, q, v in rows: last[(y, n)] = max(last.get((y, n), -1), q)
        for y, n, q, v in rows:
            if q == last[(y, n)]: S[(y, n)] += v / 10
    return S
A = read(arm); B = read(base)
print("国\t年\t腕\t基線\t新÷旧")
for n in NAT:
    for y in YRS:
        a, b = A[(y, n)], B[(y, n)]
        print(f"{n}\t{y}\t{a:.4g}\t{b:.4g}\t{a / b if b else float('nan'):.3f}")
