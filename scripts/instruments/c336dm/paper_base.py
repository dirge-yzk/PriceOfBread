# (2188) c336dm 紙の台本：基線の生（trrail_s）から、線路と機関車の需要の記帳が新しい式で動ける幅（上界）を数える。
# 旧の記帳＝want（買い手の州）＋国の中の買い natGot（売り手の州）。新の記帳＝w＝max(x, min(want, 貯蓄÷Σ州の値段))＝買えた量 got と want の間。
# 使い方: python -I -X utf8 m2188_20261222_paper_base.py <ラベル=フォルダ> ...
import sys, os
def f(x):
    try:
        v = float(x); return v if v == v else 0.0
    except ValueError: return 0.0
BANDS = [(1784, 1849), (1850, 1899), (1900, 1913), (1914, 1950)]
print('腕\t年の束\t種の数\twant\tgot\tnatGot\tgot÷want\t新の下端÷旧\t新の上端÷旧\t貯蓄で縛った財月÷財月〔在庫の立つ月だけ〕')
for a in sys.argv[1:]:
    lab, d = a.split('=', 1)
    acc = {b: [0.0] * 6 for b in BANDS}; seeds = 0
    for s in range(1, 21):
        p = os.path.join(d, f'trrail_s{s}.tsv')
        if not os.path.exists(p): continue
        seeds += 1
        with open(p, encoding='utf-8-sig') as h:
            ix = {k: i for i, k in enumerate(h.readline().rstrip('\r\n').split('\t'))}
            for l in h:
                c = l.rstrip('\r\n').split('\t'); y = int(float(c[ix['year']]))
                for b in BANDS:
                    if b[0] <= y <= b[1]:
                        v = acc[b]
                        v[0] += f(c[ix['procureWantUnitsPerYear']]); v[1] += f(c[ix['procureGotRailUnitsPerYear']]) + f(c[ix['procureGotLocoUnitsPerYear']])
                        v[2] += sum(f(c[ix['natGotPhi' + k]]) for k in ('Low', 'Mid', 'High'))
                        v[3] += f(c[ix['procureSavingsBindGoodMonths']]); v[4] += f(c[ix['monthsCount']]) * 2 - f(c[ix['procureStockZeroGoodMonths']])
    for b in BANDS:
        w, g, n, sb, gm, _ = acc[b]; r = lambda p, q: f'{p / q:.4f}' if q > 0 else 'nan'
        print(f'{lab}\t{b[0]}-{b[1]}\t{seeds}\t{w:.6g}\t{g:.6g}\t{n:.6g}\t{r(g, w)}\t{r(g, w + n)}\t{r(w, w + n)}\t{r(sb, gm)}')
