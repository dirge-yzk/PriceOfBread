# 固定の州の名簿：基線 m2316 の種 1〜10（keep_2316/base_ins の merch_s・四半期 0）で開幕に商人 0 の州と、その種の数
import collections, sys
C = collections.Counter(); T = {}; N = {}; per = []; Pk = collections.defaultdict(list)
for s in list(range(1, 21)):
    d = 'base_ins' if s <= 10 else 'a11'; n = 0
    with open(f'D:/PoB_work/keep_2316/{d}/merch_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\n').split('\t'); i = {c: h.index(c) for c in ('quarter', 'nation', 'region', 'tier', 'popK', 'merchantEmpty')}
        for l in f:
            v = l.split('\t', 12)
            if v[0] != '0': break
            if v[i['merchantEmpty']] == '1' and float(v[i['popK']]) > 1e-9:
                n += 1; r = v[i['region']]
                if s <= 10: C[r] += 1; T[r] = v[i['tier']]; N[r] = v[i['nation']]; Pk[r].append(float(v[i['popK']]))
    per.append(n)
out = open(sys.argv[1], 'w', encoding='utf-8', newline='\n')
out.write('# (2318) c362em の門 4 の固定の州：基線 m2316 の種 1〜10（keep_2316/base_ins）の半分（5 本）以上で、開幕（四半期 0）に商人が 0 人の州。列＝州・国・格・種の数・開幕の人口（千人・平均）\n')
n = 0
for r, k in sorted(C.items(), key=lambda x: (-x[1], N[x[0]], x[0])):
    if k >= 5: out.write(f'{r}\t{N[r]}\t{T[r]}\t{k}\t{sum(Pk[r]) / len(Pk[r]):.1f}\n'); n += 1
print('種ごとの開幕の商人 0 の州', per, '種の数の分布', sorted(collections.Counter(C.values()).items()), '固定', n, '人口', sum(sum(Pk[r]) / len(Pk[r]) for r, k in C.items() if k >= 5))
print('国', collections.Counter(N[r] for r, k in C.items() if k >= 5).most_common(), collections.Counter(T[r] for r, k in C.items() if k >= 5))
