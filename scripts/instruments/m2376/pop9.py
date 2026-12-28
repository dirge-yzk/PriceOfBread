# (2376) 合流の写し（c374lc/pop9.py・腕の前の直し）：医療の値の差を〈0.6×充足の差〉と〈残り＝社会保障の法の段の側〉へ割り、〈分けて測る〉は −0.05×充足＋0.6×充足の差 だけで半分を超えた時に限る。残りの側を足して初めて半分を超える国は〈法の段の揺れ（足さない）〉。線の値 5% と組は同じ。
# (2373) c374lc 止めて読む線の読み：8 大国と清の人口（nation の totalPopulationK・その年の四半期の平均）。腕の前に固定。読むだけ。
#   python -I -X utf8 pop9.py <基線 M> <基線 S11> [<線 M> <線 S11>]
# 線の組がある時：種ごとに読み、国×年で 20 種の平均の比と、M だけ・S11 だけの比。線＝1913 年の 20 種の平均の比が 0.95〜1.05 の外なら〈当たり〉（幅の内外は当たりの判定に使わず並べるだけ）。
# 当たりの中身を割る読み（1913 年・mbilln の capacityQ と capacityBaseQ）：人口＝掛ける前の扶養力×括弧（医療・都市・食料・衛生・労働時間の束）×（人口÷扶養力）。3 つの比を並べる。この線が直に動かせるのは括弧だけ（0.05 の項の分は下がる側に 3.2% まで＋医者の役務の充足の動き）。
# 腕を分けるかの判定（反証の後の追記・腕の前・事前登録 [11]）：同じ国で〈人口の比 0.95 未満〉かつ〈括弧の比 0.95 未満〉かつ〈括弧の下げの半分より多くが 2 項の通り道＝−0.05×基線の充足＋1.2×医療の値の差 から来た〉の時だけ〈分けて測る〉。ほかの当たりは名前だけ付けて腕を足さない。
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
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(c) for c in ('year', 'nation', 'quarters', 'popK', 'capacityQ', 'capacityBaseQ', 'doctorCareQ', 'healthcareQ')]
        for l in f:
            c = l.rstrip('\r\n').split('\t'); y, n, q, p, k, b, dc, hc = (c[i] for i in ix)
            if y == '1913' and n in N and float(b) > 0: o[n] = (float(b) / float(q), float(k) / float(b), float(p) / float(k), float(dc) / float(q), float(hc) / float(q), float(p) / float(q))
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
CB = [cap(a[0], s) for s in range(1, 11)] + [cap(a[1], s) for s in range(11, 21)]; CA = [cap(a[2], s) for s in range(1, 11)] + [cap(a[3], s) for s in range(11, 21)] if A else None
def tri(R, n): v = [r[n] for r in R if n in r]; return [S.mean(x) for x in zip(*v)] if v else None


def judge(b, l, term):   # b・l＝基線と線の平均（掛ける前・括弧・人口÷扶養力・充足・医療の値・人口）。term＝消した項の重み（基線どうしの引き直しでは 0）
    p, base, br = l[5] / b[5], l[0] / b[0], l[1] / b[1]; d = -term * b[3]; h = .6 * (l[3] - b[3]); w = 1.2 * (l[4] - b[4]) - h; t = l[1] - b[1]
    if .95 <= p <= 1.05: k = '内'
    elif p < .95 and br < .95: k = '分けて測る' if (d + h) / t > .5 else '法の段の揺れ（足さない）' if (d + h + w) / t > .5 else '括弧の下げ・2 項の外'
    elif p > 1.05 and br > 1.05: k = '括弧の上げ（足さない）'
    elif not .95 <= base <= 1.05: k = '掛ける前の扶養力の揺れ'
    else: k = '3 つの積・割り切れない'
    return k, p, base, br, l[2] / b[2], l[3] / b[3], 100 * d / b[1], 100 * h / b[1], 100 * w / b[1], 100 * (t - d - h - w) / b[1]


rnd = random.Random(2); K = {n: {} for n in N}; ak = brk = 0
for _ in range(4000):
    u, v, f, g = [CB[rnd.randrange(20)] for _ in range(20)], [CB[rnd.randrange(20)] for _ in range(20)], False, False
    for n in N:
        b, l = tri(u, n), tri(v, n)
        if b and l: k = judge(b, l, 0)[0]; K[n][k] = K[n].get(k, 0) + 1; f |= k == '分けて測る'; g |= not .95 <= l[1] / b[1] <= 1.05
    ak += f; brk += g
print(f'\n読み方の空振りの率（何も変えない時・1913 年）：括弧がどれかの国で外 {brk / 40:.0f}%・〈分けて測る〉がどれかの国で出る {ak / 40:.1f}%')
for n in N: print(n, *(f'{k} {v / 40:.1f}%' for k, v in sorted(K[n].items(), key=lambda x: -x[1])), sep='\t')
print('\n1913 年の中身', '掛ける前の扶養力', '括弧', '人口÷扶養力', '医者の役務の充足', '医療の値', *(('判定', '人口の比', '掛ける前の比', '括弧の比', '人口÷扶養力の比', '充足の比', '括弧の内訳%：0.05 の項', '0.6×充足の差', '医療の値の残り＝法の段の側', 'ほかの項と労働時間') if A else ()), sep='\t')
for n in N:
    b, l = tri(CB, n), tri(CA, n) if A else None; j = judge(b, l, .05) if l else ()
    print(n, *(f'{x:.4g}' for x in b[:5]), *(j[:1] + tuple(f'{x:.3f}' for x in j[1:6]) + tuple(f'{x:+.2f}' for x in j[6:]) if j else ()), sep='\t')
