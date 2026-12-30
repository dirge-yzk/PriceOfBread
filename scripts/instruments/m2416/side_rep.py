# (2416) 線 c384rep の世界での脇の読み（結果を見た後に組んだ・記録だけ）：プロイセンの歳入・清とフランスの国債・ジェノヴァの人口を種ごとに並べる。読むだけ。
#   python -I -X utf8 side_rep.py <基線 M> <基線 S11> <線 M> <線 S11>
import sys, statistics as st, collections as C
from concurrent.futures import ProcessPoolExecutor
Y = (1820, 1850, 1900, 1949); N = {'プロイセン', '清', 'フランス', 'オーストリア', 'オスマン', 'ジェノヴァ', 'バイエルン', 'ハノーファー'}


def one(a):
    d, s = a; o = C.defaultdict(float)
    def rd(t, cols, f):
        with open(f'{d}/{t}_s{s}.tsv', encoding='utf-8-sig') as h:
            H = h.readline().rstrip('\r\n').split('\t'); I = [H.index(c) for c in cols]
            for l in h:
                x = l.rstrip('\r\n').split('\t')
                if x[I[1]] in N and int(x[I[0]]) in Y: f([x[i] for i in I])
    def g(x):
        for k, v in zip(('人口', '国債', '対外債', '産出', '名目産出'), x[2:]): o[k, x[1], int(x[0])] += float(v or 0) / 4
    rd('nation', ('year', 'nation', 'populationK', 'govDebtStock', 'foreignDebt', 'realGdpPerYear', 'nominalGdpPerYear'), g)
    def h(x): o['歳入', x[1], int(x[0])] += float(x[2] or 0) / 4
    rd('fiscal', ('year', 'nation', 'revenueBasePerMonth'), h)
    return dict(o)


if __name__ == '__main__':
    D = sys.argv[1:5]; J = [(D[i], s) for i in range(4) for s in (range(1, 11) if i % 2 == 0 else range(11, 21))]
    with ProcessPoolExecutor(5) as ex: R = dict(zip(J, ex.map(one, J)))
    for k, n in (('歳入', 'プロイセン'), ('人口', 'プロイセン'), ('国債', '清'), ('国債', 'フランス'), ('国債', 'オーストリア'), ('国債', 'オスマン'), ('人口', 'ジェノヴァ'), ('人口', 'バイエルン'), ('人口', 'ハノーファー')):
        for y in Y:
            v = [[R[D[i], s].get((k, n, y), 0.0) for s in (range(1, 11) if i % 2 == 0 else range(11, 21))] for i in range(4)]; m = [st.mean(x) for x in v]
            r = lambda a, b: f'{b / a:.3f}' if a else '—'
            print(k, n, y, f'平均 {m[0]:.4g}→{m[2]:.4g}（{r(m[0], m[2])}）／{m[1]:.4g}→{m[3]:.4g}（{r(m[1], m[3])}）', '種ごと 基 ' + ' '.join(f'{z:.3g}' for z in v[0] + v[1]), '線 ' + ' '.join(f'{z:.3g}' for z in v[2] + v[3]), sep='\t')
