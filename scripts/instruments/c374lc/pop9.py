# (2373) c374lc 止めて読む線の読み：8 大国と清の人口（nation の totalPopulationK・その年の四半期の平均）。腕の前に固定。読むだけ。
#   python -I -X utf8 pop9.py <基線 M> <基線 S11> [<線 M> <線 S11>]
# 線の組がある時：種ごとに読み、国×年で 20 種の平均の比と、M だけ・S11 だけの比。線＝1913 年の 20 種の平均の比が 0.95〜1.05 の外なら〈当たり〉（幅の内外は当たりの判定に使わず並べるだけ）。
# 当たりの中身を割る読み（1913 年・mbilln の capacityQ と capacityBaseQ）：人口＝掛ける前の扶養力×括弧（医療・都市・食料・衛生・労働時間の束）×（人口÷扶養力）。3 つの比を並べる。この線が直に動かせるのは括弧だけ（0.05 の項の分は下がる側に 3.2% まで＋医者の役務の充足の動き）。
# 空振りの率＝何も変えない時に線に当たる率：基線 20 種から 20 種を 2 回、重ねて引いて（4,000 回）平均の比が 0.95〜1.05 の外に出る割合。〈どれか〉は同じ引きで 9 国のどれかが出る割合。
# 幅＝基線 20 種を 10 対 10 へ 4,000 回割り直した平均の比の、1 からの離れの 95% 点（20 対 20 の幅はおよそその 0.71 倍）。同じ番号の種は対にしない。国が居ない種は平均に入れず、居た種の数を書く。
import random, statistics as S, sys
N = 'イギリス フランス オーストリア プロイセン ロシア オスマン 日本 アメリカ 清'.split(); Y = (1850, 1880, 1913, 1930, 1949)


def one(d, s):
    o = {}
    with open(f'{d}/nation_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); iy, i, ip = h.index('year'), h.index('nation'), h.index('totalPopulationK')
        for l in f:
            c = l.split('\t', ip + 1)
            if c[i] in N and int(c[iy]) in Y: o.setdefault((c[i], int(c[iy])), []).append(float(c[ip]))
    return {k: S.mean(v) for k, v in o.items()}


def cap(d, s):
    o = {}
    with open(f'{d}/mbilln_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(c) for c in ('year', 'nation', 'quarters', 'popK', 'capacityQ', 'capacityBaseQ', 'doctorCareQ')]
        for l in f:
            c = l.rstrip('\r\n').split('\t'); y, n, q, p, k, b, dc = (c[i] for i in ix)
            if y == '1913' and n in N and float(b) > 0: o[n] = (float(b) / float(q), float(k) / float(b), float(p) / float(k), float(dc) / float(q))
    return o


a = sys.argv[1:]; B = [one(a[0], s) for s in range(1, 11)] + [one(a[1], s) for s in range(11, 21)]
A = [one(a[2], s) for s in range(1, 11)] + [one(a[3], s) for s in range(11, 21)] if len(a) > 3 else None
rnd = random.Random(1); print('国', '年', '基線の平均（千人）', '居た種', '10 対 10 の幅 %', *(('比 20 対 20', '比 M', '比 S11', '1913 年の線') if A else ()), sep='\t')
for n in N:
    for y in Y:
        b = [r[n, y] for r in B if (n, y) in r]; w = []
        if len(b) < 10: print(n, y, '居た種が 10 未満', len(b), sep='\t'); continue
        for _ in range(4000): rnd.shuffle(b); k = len(b) // 2; w.append(abs(S.mean(b[:k]) / S.mean(b[k:]) - 1))
        o = [n, y, f'{S.mean(b):.0f}', len(b), f'{100 * sorted(w)[int(.95 * len(w))]:.1f}']
        if A:
            def m(R): v = [r[n, y] for r in R if (n, y) in r]; return S.mean(v) if v else float('nan')
            q = m(A) / m(B); o += [f'{q:.3f}', f'{m(A[:10]) / m(B[:10]):.3f}', f'{m(A[10:]) / m(B[10:]):.3f}', ('当たり' if not .95 <= q <= 1.05 else '内') if y == 1913 else '']
        print(*o, sep='\t')
print('\n空振りの率（1913 年・何も変えない時に線に当たる率）'); hit = dict.fromkeys(N, 0); anyh = 0
for _ in range(4000):
    u, v, f = [rnd.randrange(20) for _ in range(20)], [rnd.randrange(20) for _ in range(20)], False
    for n in N:
        g = [[B[i][n, 1913] for i in t if (n, 1913) in B[i]] for t in (u, v)]
        if g[0] and g[1] and not .95 <= S.mean(g[1]) / S.mean(g[0]) <= 1.05: hit[n] += 1; f = True
    anyh += f
print('\t'.join(f'{n} {hit[n] / 40:.0f}%' for n in N) + f'\tどれか {anyh / 40:.0f}%')
def tri(D): R = [cap(d, s) for d, r in D for s in r]; return {n: [S.mean(v) for v in zip(*(r[n] for r in R if n in r))] for n in N}
print('\n1913 年の中身（掛ける前の扶養力・括弧・人口÷扶養力・医者の役務の充足）'); b = tri(((a[0], range(1, 11)), (a[1], range(11, 21)))); l = tri(((a[2], range(1, 11)), (a[3], range(11, 21)))) if A else None
for n in N: print(n, *(f'{x:.4g}' for x in b[n]), *([f'線÷基 {x / z:.3f}' for x, z in zip(l[n], b[n])] if l else ()), sep='\t')
