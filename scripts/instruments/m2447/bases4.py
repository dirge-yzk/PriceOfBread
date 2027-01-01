# (2447) m2441 と m2444 の写し：採った後の既定の基線は、種 1〜10 が keep_2447/base_ins、種 11〜20 が keep_2444/a11 のまま（(2447) は S11 を回していない＝2 つの組は別の木の世界）。
# (2433) 9 か国の実質の産出と人口・世界の計を、前と今の基線（m2444・m2447）と、この回の腕で並べる（m2429/bases4.py の写し。種 1〜10／11〜20 の平均・記録だけ）。読むだけ。
#   python -I -X utf8 bases4.py <腕 M の生> <腕 S11 の生>
import os, sys, statistics as st, collections as C
from concurrent.futures import ProcessPoolExecutor
N = 'イギリス フランス オーストリア プロイセン ロシア オスマン 日本 アメリカ 清'.split(); Y = (1820, 1850, 1880, 1913, 1949); K = 'D:/PoB_work/keep_'


def one(a):
    d, s = a; o = C.Counter()
    with open(f'{d}/nation_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) for c in ('quarter', 'year', 'nation', 'realGdpPerYear', 'totalPopulationK')]
        for l in f:
            t = l.rstrip('\r\n').split('\t'); y = int(t[I[1]])
            if y not in Y or int(t[I[0]]) % 4 != 2: continue
            for n in ({t[I[2]]} & set(N)) | {'世界'}:
                for k, i in ((0, 3), (1, 4)):
                    v = float(t[I[i]]) if t[I[i]] else 0.0
                    if v == v: o[k, n, y] += v
    return o


if __name__ == '__main__':
    G = [('2444', K + '2444/base_ins', K + '2444/a11'), ('2447', K + '2447/base_ins', K + '2444/a11')] + [('腕', sys.argv[1], sys.argv[2])]
    PR = [[(d, S) for d, S in ((m, range(1, 11)), (a, range(11, 21))) if os.path.isfile(f'{d}/nation_s{S[0]}.tsv')] for _, m, a in G]   # (2392) 片方の組の生が無い基線（m2381 の a11）は在る組だけで平均する
    J = [(d, s) for p in PR for d, S in p for s in S]
    with ProcessPoolExecutor(5) as ex: R = dict(zip(J, ex.map(one, J)))
    print('量', '国', '年', *(f'{g[0]} 種1〜10／11〜20' for g in G), '腕÷m2447', '腕÷（2 つの基線の平均）', sep='\t')
    for k, nm in ((0, '産出'), (1, '人口')):
        for n in ['世界', '清'] + N[:-1]:
            for y in Y:
                v = [[st.mean(R[d, s][k, n, y] for s in S) for d, S in p] for p in PR]; m = [st.mean(x) for x in v]
                print(nm, n, y, *('／'.join(f'{z:.4g}' for z in x) for x in v), f'{m[2] / m[1]:.3f}', f'{m[2] / st.mean(m[:2]):.3f}', sep='\t')
