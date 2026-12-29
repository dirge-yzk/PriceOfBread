# (2385) c377hc の読み（合流の M と S11 の後）。腕の前に固定。読むだけ・エンジンの関数は呼ばない。
#   python -I -X utf8 read_hc.py <基線 M> <基線 S11> <線 M> <線 S11>
# ① 働き：全ての国×年で 医療の値（healthcareQ）＝0.5×医者の役務の充足（doctorCareQ）。相対の差 1e-6 を超える行の数（基線の行の数を並べる＝何もしない実装では 0 にならない）
# ② 法の前：基線と線のどちらかで社会保障が 0 でなくなる最初の四半期より前の nation_s の行が、両方に在る列で全部同じか（種ごと）。
#   四半期の途中で法を上げて同じ四半期の内に併合された国は nation_s に残らない（基線の種 5 のシク連邦 1794 年・種 7 のライン諸邦 1799 年）＝基線の mbilln_s で ① の差が最初に出る年より前だけを読む
# ③ 人口：10 種の中央の比（線の中央÷基線の中央・種を対にしない）を、紙の予言（paper_hc.py ⑤）と並べる。同じ量が M と S11 の両方で〈予言−0.05〉より低い時だけ〈止めて読む〉
import statistics as S, sys
STOP = ('日本', 'アメリカ', '清', 'ロシア', 'イギリス', 'フランス', '世界')
REF = {('日本', 1913): (0.874, 0.851), ('アメリカ', 1913): (0.925, 0.887), ('清', 1913): (0.991, 0.877), ('ロシア', 1913): (0.994, 0.992), ('イギリス', 1913): (1.000, 1.000), ('フランス', 1913): (0.999, 1.000), ('世界', 1913): (0.965, 0.935), ('日本', 1949): (0.818, 0.810), ('アメリカ', 1949): (0.835, 0.825), ('清', 1949): (0.944, 0.864), ('ロシア', 1949): (0.847, 0.873), ('イギリス', 1949): (1.000, 1.000), ('フランス', 1949): (0.999, 1.000), ('世界', 1949): (0.940, 0.921)}   # 事前登録 [7] の値（paper_hc.py ⑤ の出力の写し）


def rows(p):
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t')
        for l in f: yield h, l.rstrip('\r\n').split('\t')


def mb(d, s):
    pop, bad, n, y0 = {}, 0, 0, 9999
    for h, c in rows(f'{d}/mbilln_s{s}.tsv'):
        v = dict(zip(h, c)); y, q = int(v['year']), float(v['quarters'])
        if not q > 0: continue
        a, b = float(v['healthcareQ']), 0.5 * float(v['doctorCareQ']); n += 1
        if abs(a - b) > 1e-6 * max(abs(a), abs(b), 1e-9): bad += 1; y0 = min(y0, y)
        p = float(v['popK']) / q; pop['世界', y] = pop.get(('世界', y), 0.0) + p; pop[v['nation'], y] = p
    return pop, bad, n, y0


def first(d, s):
    return min((int(c[h.index('quarter')]) for h, c in rows(f'{d}/nation_s{s}.tsv') if float(c[h.index('socialSecurityEndShare')]) > 0), default=1 << 30)


def before(b, l, s, y0):
    t = min(first(b, s), first(l, s)); A, B = ([(h, c) for h, c in rows(f'{d}/nation_s{s}.tsv') if int(c[h.index('quarter')]) < t and int(c[h.index('year')]) < y0] for d in (b, l))
    if len(A) != len(B): return t, len(A), -1, '行の数が違う'
    if not A: return t, 0, 0, ''
    ix = [(A[0][0].index(x), B[0][0].index(x)) for x in A[0][0] if x in B[0][0]]
    D = [(x, [A[0][0][i] for i, j in ix if x[1][i] != y[1][j]]) for x, y in zip(A, B)]; D = [d for d in D if d[1]]
    f = min(D, key=lambda d: int(d[0][1][d[0][0].index('quarter')]), default=None)   # 最初に違った行（反証 低 1）
    return t, len(A), len(D), '' if f is None else ' '.join(f'{k}={v}' for k, v in list(zip(f[0][0], f[0][1]))[:4]) + ' 列 ' + '・'.join(f[1][:12])


b1, b2, l1, l2 = sys.argv[1:5]; low, high = {}, []
for k, (lab, b, l, seeds) in enumerate((('M', b1, l1, range(1, 11)), ('S11', b2, l2, range(11, 21)))):
    X, Y = [mb(b, s) for s in seeds], [mb(l, s) for s in seeds]
    print(f'== {lab}\n① 医療の値≠0.5×充足 の国×年：線 {sum(r[1] for r in Y)}/{sum(r[2] for r in Y)}・基線 {sum(r[1] for r in X)}/{sum(r[2] for r in X)}')
    Z = [(s, before(b, l, s, x[3])) for s, x in zip(seeds, X)]
    print('② 法の前の行（種：最初の四半期・行の数・違う行）：' + ' '.join('s{}:{}・{}・{}'.format(s, *z[:3]) for s, z in Z)); print(*(f'   s{s} の最初の違い：{z[3]}' for s, z in Z if z[2]), sep='\n', end='\n' if any(z[2] for s, z in Z) else ''); print('③ 年\t国\t線÷基線\t紙\t差')
    for y in (1850, 1880, 1913, 1949):
        for n in STOP:
            v = S.median([r[0][n, y] for r in Y if (n, y) in r[0]] or [float('nan')]) / S.median([r[0][n, y] for r in X if (n, y) in r[0]]); w = REF.get((n, y))
            print(f'{y}\t{n}\t{v:.3f}\t' + (f'{w[k]:.3f}\t{v - w[k]:+.3f}' if w else '-\t-'))
            if w and v < w[k] - 0.05: low.setdefault((n, y), []).append(lab)
            if w and v > w[k] + 0.05: high.append(f'{y} {n} {lab} {v - w[k]:+.3f}')
hit = [f'{y} {n}' for (n, y), v in low.items() if len(v) == 2]
print('止めて読む線：' + ('〈止めて読む〉 ' + '・'.join(hit) if hit else '当たり無し') + '（片方だけ：' + ('・'.join(f'{y} {n} {v[0]}' for (n, y), v in low.items() if len(v) == 1) or '無し') + '）')
print('紙より 0.05 を超えて高い（記録だけ・止めない）：' + ('・'.join(high) or '無し'))   # 反証 低 5
