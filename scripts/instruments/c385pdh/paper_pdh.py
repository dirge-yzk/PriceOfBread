"""(2417) 紙の台本。python -I -X utf8 paper_pdh.py [生のフォルダ=D:/PoB_work/keep_2416/base_ins] [種の起点=1]
甲：手の数の盤を、着手前の式（×労働時間の倍）と新しい式で並べる＝何もしない実装で門が落ちるか。
乙：基線の生だけから、線の後の扶養力と人口の新÷旧を予言する（E:/PoB_work/paid1230_fix/e1.py の写し・読む先と種だけ引数にした）。移民と食の跳ね返りは入れない。
計器の国（9 国）の外は年末の行しか無いので、前の行からの四半期の数だけ月を進める（追記 2。1 行 3 か月の旧の数え方は --old3）。"""
import collections, math, statistics as st, sys
OLD3 = '--old3' in sys.argv; sys.argv = [a for a in sys.argv if a != '--old3']
old = lambda h: 1 + 0.015 * max(0, 12 - h) - 0.015 * max(0, h - 12)
print('甲 盤\t着手前（14 時間）\t新')
for name, brk in (('条件（都市 .5・衛生 0）', .74), ('植民地つきの条件', .80), ('医者つきの条件', .92)):
    print(f'{name}\t{brk * old(14):.4f}\t{brk:.4f}\t元の人口 {1000 / (brk * old(14)):.2f}→{1000 / brk:.2f}')
for name, base in (('書かない盤の扶養力', 1000), ('耕地 1600 の国の扶養力', 1600)):
    a, b = base * .74 * old(14), base * .74
    print(f'{name}\t{a:.2f}\t{b:.2f}\t最初の月の純増 {6 * (1 - 1000 / a):.4f}→{6 * (1 - 1000 / b):.4f}')
print('法だけが違う 4 つの写しの扶養力の倍（着手前）', {h: round(old(h), 4) for h in (14, 12, 10, 8)}, '→ 新は 1 つの値')
B = sys.argv[1] if len(sys.argv) > 1 else 'D:/PoB_work/keep_2416/base_ins'; S0 = int(sys.argv[2]) if len(sys.argv) > 2 else 1
Y = [1784, 1800, 1850, 1900, 1913, 1950]
N = ['イギリス', 'フランス', 'プロイセン', 'ロシア', 'オーストリア', 'オスマン', '日本', 'アメリカ', '清']
f = lambda x: float(x) if x not in ('', 'nan') else float('nan')
rho, popr, q0 = (collections.defaultdict(list) for _ in range(3)); W, X = (collections.defaultdict(lambda: [0, 0, 0]) for _ in range(2))
for s in range(S0, S0 + 10):
    wh = {}
    with open(f'{B}/scalars_s{s}.tsv', encoding='utf8') as h:
        iw = next(h).rstrip('\n').split('\t').index('workHoursValue')
        for l in h:
            p = l.rstrip('\n').split('\t'); wh[(int(p[0]), p[2])] = f(p[iw])
    d = {}; lq = {}
    with open(f'{B}/anchor_s{s}.tsv', encoding='utf8') as h:
        next(h)
        for l in h:
            p = l.rstrip('\n').split('\t'); q, y, n, P, C, cb, ar = int(p[0]), int(p[1]), p[2], f(p[3]), f(p[10]), f(p[11]), f(p[12]); hh = wh.get((q, n))
            if hh is None or not C > 0 or not P > 0: continue
            r = (1.0 if ar >= cb * .999 else max(cb * .97, ar) / cb) / old(hh)
            if q == 0: q0[n].append(r)
            x = d.get(n, 0.0)
            g = 1 if OLD3 else q - lq.get(n, -1 if q < 4 else q - 1); lq[n] = q
            for _ in range(3 * g): x += .006 * (P / C) * (1 - math.exp(x) / r)
            d[n] = x
            if q % 4 == 3 and y in Y:
                for w in [W[(s, y)]] + ([X[(s, y)]] if n not in N else []): w[0] += P; w[1] += P * r; w[2] += P * math.exp(x)
                if n in N: rho[(n, y)].append(r); popr[(n, y)].append(math.exp(x))
print(f'乙 生 {B}・種 {S0}〜{S0 + 9}')
print('最初の四半期の扶養力の新÷旧（種ごと）'); [print(n, ' '.join('%.4f' % r for r in q0[n])) for n in N]
for name, k, t in (('扶養力', 1, rho), ('人口', 2, popr)):
    print(name, '新÷旧（10 種の中央）'); print('世界', ' '.join('%d:%.3f' % (y, st.median(v[k] / v[0] for (s, yy), v in W.items() if yy == y)) for y in Y))
    print('9 国の外', ' '.join('%d:%.3f' % (y, st.median(v[k] / v[0] for (s, yy), v in X.items() if yy == y)) for y in Y))
    for n in N: print(n, ' '.join('%d:%.3f' % (y, st.median(t[(n, y)])) for y in Y))
