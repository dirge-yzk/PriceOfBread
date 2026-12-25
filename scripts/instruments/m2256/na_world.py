"""(2256) c349na の世界の数の記録（門ではない・腕の後に選んだ量＝〈結果の後の読み〉）：清と 7 国の実質の産出（1913・1949 年の種の中央）・7 国の戦争の月の割合（1877〜1950 年）・10 年ごとの世界の人口・始まった年ごとの戦争の数と戦死・病と飢えの死（pop_s に在れば）。
使い方：python -I -X utf8 na_world.py <基準の生> <腕の生> <種の起点>"""
import collections, statistics as st, sys, math
B, A, S0 = sys.argv[1], sys.argv[2], int(sys.argv[3]); SS = range(S0, S0 + 10); P7 = 'イギリス フランス プロイセン オーストリア ロシア アメリカ 日本'.split()
def rows(p, cols):
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(c) for c in cols]
        for l in f:
            x = l.rstrip('\r\n').split('\t'); yield [x[i] for i in ix]
def load(D):
    R = collections.defaultdict(lambda: [0.0] * 10)
    for k, s in enumerate(SS):
        wm = wn = 0; last = {}
        for y, q, n, g, w, p in rows(f'{D}/nation_s{s}.tsv', ('year', 'quarter', 'nation', 'realGdpPerYear', 'atWarMonths', 'totalPopulationK')):
            y = int(y)
            if n in P7 and 1877 <= y <= 1950: wm += float(w) / 3; wn += 1
            if y % 10 == 0 or y in (1913, 1949): last[y, n] = (float(g), float(p))
        for (y, n), (g, p) in last.items():
            if n == '清' and y in (1913, 1949): R[f'産出 清 {y}'][k] += g
            if n in P7 and y in (1913, 1949): R[f'産出 7 国 {y}'][k] += g
            if y >= 1870: R[f'世界の人口 {y}（千人）'][k] += p
        R['7 国の戦争の月の割合 1877〜1950'][k] = wm / max(wn, 1)
        for y, c, d in rows(f'{D}/wars_s{s}.tsv', ('startYear', 'civilWarFlag', 'deadK')):
            y = int(y)
            if y >= 1870: t = '1870〜1909' if y < 1910 else '1910〜1950'; R[f'戦争の行 {t}'][k] += 1; R[f'戦争の死（千人） {t}'][k] += float(d)
    return R
b, a = load(B), load(A)
print('量\t基線の中央\t腕の中央\t平均の差%\t標準誤差%')
for q in sorted(b):
    x, y = b[q], a[q]; m = st.mean(x); se = math.sqrt((st.variance(x) + st.variance(y)) / 10)
    print(f'{q}\t{st.median(x):.6g}\t{st.median(y):.6g}\t{(st.mean(y)/m-1)*100:+.1f}\t{se/abs(m)*100:.1f}')
