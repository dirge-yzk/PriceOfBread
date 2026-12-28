# (2373) c374lc の紙の台本：扶養力の 0.05 の項と、薬の必要の倍の、基線の生での大きさ。読むだけ・エンジンの関数は呼ばない。
#   python -I -X utf8 paper_lc.py <基線の生 base_ins> <基線の生 a11>
# ① 0.05 の項の分＝0.05×医者の役務の充足×掛ける前の扶養力÷扶養力（労働時間の倍は 1 と置く）を国×年で出し、種の中央
# ② 人口への響き（紙）＝d ln ρ/dt＝月率 0.006×(人口÷扶養力)×(1−ρ÷(1−①)) を 1783 年から毎月足す（出生率・飢え・移民・食料の戻りは入れない）。ρ＝線÷基線
# ③ 薬の必要の倍＝Σ人口×(1＋2×社会保障)÷Σ人口（nation の socialSecurityEndShare）・倍が 1 を超える国×年の割合
# ④ 医者の役務の充足が 0 の国×年の割合（①の門が届く上界）
import os, statistics as S, sys
A = ('フランス', 'イギリス', 'プロイセン', 'ロシア', 'オーストリア', 'アメリカ', '日本', '清', 'オスマン'); Y = (1800, 1850, 1880, 1913, 1930, 1949)


def tab(p, cols):
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(c) for c in cols]
        for l in f:
            c = l.rstrip('\r\n').split('\t'); yield [c[i] for i in ix]


def one(d, s):
    cut, rho, cur, zero = {}, {}, {}, [0, 0]
    for y, n, q, pop, cap, base, dc in tab(f'{d}/mbilln_s{s}.tsv', ('year', 'nation', 'quarters', 'popK', 'capacityQ', 'capacityBaseQ', 'doctorCareQ')):
        y, q, pop, cap, base, dc = int(y), float(q), float(pop), float(cap), float(base), float(dc)
        if not (q > 0 and cap > 0): continue
        zero[0] += dc <= 0; zero[1] += 1
        x = 0.05 * dc / q * base / cap; r = cur.get(n, 1.0)
        for _ in range(int(round(q)) * 3): r *= 1 + 0.006 * (pop / cap) * (1 - r / (1 - x))
        cur[n] = r; cut[n, y] = -x; rho[n, y] = r - 1
    need = {}
    for y, qr, n, pop, ss in tab(f'{d}/nation_s{s}.tsv', ('year', 'quarter', 'nation', 'totalPopulationK', 'socialSecurityEndShare')):
        k = (int(y) - 1783) // 1 + 1783; a = need.setdefault(k, [0.0, 0.0, 0, 0]); p, v = float(pop), float(ss)
        a[0] += p; a[1] += p * (1 + 2 * v); a[2] += v > 0; a[3] += 1
    return cut, rho, need, zero


for lab, d, seeds in (('種 1〜10', sys.argv[1], range(1, 11)), ('種 11〜20', sys.argv[2], range(11, 21))):
    R = [one(d, s) for s in seeds if os.path.isfile(f'{d}/mbilln_s{s}.tsv')]
    print(f'== {lab}（{len(R)} 種・中央〔最小〜最大〕・%）')
    for t, k in (('① 0.05 の項が占める扶養力', 0), ('② 人口（紙）', 1)):
        print(t); print('国\t' + '\t'.join(map(str, Y)))
        for n in A:
            o = []
            for y in Y:
                v = [100 * r[k][n, y] for r in R if (n, y) in r[k]]
                o.append(f'{S.median(v):+.2f}〔{min(v):+.2f}〜{max(v):+.2f}〕' if v else '無し')
            print(n + '\t' + '\t'.join(o))
    print('③ 薬の必要の倍（人口の重み・種の中央）と、社会保障が 0 でない国×四半期の割合')
    for a, b in ((1783, 1799), (1800, 1849), (1850, 1899), (1900, 1949)):
        m, z = [], []
        for r in R:
            q = [v for y, v in r[2].items() if a <= y <= b]; m.append(sum(v[1] for v in q) / sum(v[0] for v in q)); z.append(sum(v[2] for v in q) / sum(v[3] for v in q))
        print(f'{a}〜{b}\t{S.median(m):.3f}〔{min(m):.3f}〜{max(m):.3f}〕\t{100 * S.median(z):.1f}%')
    print(f'④ 医者の役務の充足が 0 の国×年：{100 * sum(r[3][0] for r in R) / sum(r[3][1] for r in R):.1f}%')
