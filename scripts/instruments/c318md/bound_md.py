# (2119) c318md（(2113) c317md の写し） 上界の紙：基線の生で、医薬品（既定・能力が正）の行のうち、同じ種・同じ年に州で果実を作っていない（果実の行の output×lastInputFill が 0）行の割合＝
# 果実だけの作り方でも州の中では果実が届かない行の上界（輸入で届く分は数えない＝止まりの割合の上側の見積もり）。呼び方：python -I -X utf8 bound_md.py <生> [種の起点] [種の数]
import sys, os
d = sys.argv[1]; s0 = int(sys.argv[2]) if len(sys.argv) > 2 else 1; ns = int(sys.argv[3]) if len(sys.argv) > 3 else 10
YEARS = {1800, 1810, 1820, 1830, 1840, 1850, 1860}
tot = {}; nofruit = {}
for s in range(s0, s0 + ns):
    fruit = set(); med = []
    with open(os.path.join(d, f'prodcap_s{s}.tsv'), encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for ln in f:
            if '医薬品' not in ln and '果実' not in ln: continue
            c = ln.rstrip('\n').split('\t'); y = int(c[ix['year']])
            if y not in YEARS: continue
            g = c[ix['good']]
            if g == '果実' and float(c[ix['output']]) * float(c[ix['lastInputFill']]) > 0: fruit.add((y, c[ix['region']]))
            elif g == '医薬品' and c[ix['recipe']] == '(既定)' and float(c[ix['capacity']]) > 0: med.append((y, c[ix['region']]))
    for y, r in med:
        tot[y] = tot.get(y, 0) + 1
        if (y, r) not in fruit: nofruit[y] = nofruit.get(y, 0) + 1
for y in sorted(tot): print(f'{y}\t能力の行 {tot[y]}\t州で果実を作らない行 {nofruit.get(y,0)}\t割合 {nofruit.get(y,0)/tot[y]:.4f}')
