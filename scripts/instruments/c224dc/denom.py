# (1754) dc §0-1：世界の高度労働の使用 W と分母の候補（年代ごと・種の中央値）。読むだけ。
# 使い方: python -I -X utf8 denom.py <生のフォルダ> [<生のフォルダ2> ...]
# 分母の候補：L＝平の労働の売れ高＋農の労働の売れ高＋W（labor 表の Q4・全ての国の和）、P＝総人口（nation 表・千人）、Y＝名目 GDP の和（国ごとの通貨・記録だけ）
import sys, os, glob, csv, statistics as st
csv.field_size_limit(10**9)
def rows(p):
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r)
        for x in r: yield dict(zip(h, x))
def num(s):
    try: return float(s)
    except: return float('nan')
def seedsof(d): return sorted(int(os.path.basename(p)[7:-4]) for p in glob.glob(os.path.join(d, 'clock_s*.tsv')))
for d in sys.argv[1:]:
    per = {}  # decade -> list of tuples per seed
    for s in seedsof(d):
        W = {}
        for x in rows(os.path.join(d, f'clock_s{s}.tsv')):
            if x['kind'] == 'W': W[int(x['year'])] = num(x['worldTotalPerMonth'])
        Lp = {}; Lf = {}
        for x in rows(os.path.join(d, f'labor_s{s}.tsv')):
            if int(x['quarter']) % 4 != 3: continue
            y = int(x['year']); Lp[y] = Lp.get(y, 0) + num(x['plainSoldPerMonth']); Lf[y] = Lf.get(y, 0) + num(x['farmSoldPerMonth'])
        P = {}; Y = {}
        for x in rows(os.path.join(d, f'nation_s{s}.tsv')):
            if int(x['quarter']) % 4 != 3: continue
            y = int(x['year']); P[y] = P.get(y, 0) + num(x['totalPopulationK']); Y[y] = Y.get(y, 0) + num(x['nominalGdpPerYear'])
        for y, w in W.items():
            if y not in Lp or y not in P: continue
            dec = (y // 10) * 10
            L = Lp[y] + Lf[y] + w
            per.setdefault(dec, []).append((w, Lp[y], Lf[y], L, P[y], w / L, w / (Lp[y] + w), w / P[y]))
    print(f'== {d}  種 {len(seedsof(d))}')
    print('年代\tW\t平\t農\tL=平+農+W\t人口K\tW/L\tW/(平+W)\tW/人口K\t標本')
    for dec in sorted(per):
        v = per[dec]
        m = [st.median(t[i] for t in v) for i in range(8)]
        print(f'{dec}\t{m[0]:.0f}\t{m[1]:.0f}\t{m[2]:.0f}\t{m[3]:.0f}\t{m[4]:.0f}\t{m[5]:.5f}\t{m[6]:.5f}\t{m[7]:.5f}\t{len(v)}')
