# (1460) c157ed 問い 3 の入口の対照：流入の道が無い階級（貴族＝Closed）と資本家の伸びを並べる・年齢の形と影の出生（読むだけ）
# 使い方: python q3c_ctrl.py <生のフォルダ> <種の最初> <種の最後> <出力ファイル>
# 読む表: pop（階級の行＝計器の国）
import sys, os, collections, statistics as st
base, s0, s1, outp = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), sys.argv[4]
seeds = list(range(s0, s1 + 1))
MAJ = ['イギリス', 'フランス', 'プロイセン', 'アメリカ', '日本', 'ロシア', 'オーストリア', '清']
CLS = ['資本家', '貴族', '農民', '工場労働者', '技師']
YEARS = [1784, 1810, 1830, 1850, 1870, 1890, 1910]
def fl(x):
    try: return float(x)
    except Exception: return float('nan')
def med(v):
    v = [x for x in v if x == x]
    return st.median(v) if v else float('nan')
d = collections.defaultdict(dict)   # (s,nation,year)[class] = (popK, share0to14, shadowBirths/y, tfrShadow)
for s in seeds:
    with open(os.path.join(base, f'pop_s{s}.tsv'), encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for line in f:
            if not line.startswith('C\t'): continue
            r = line.rstrip('\n').split('\t')
            if int(r[ix['quarter']]) % 4 != 3 or r[ix['className']] not in CLS: continue
            y = int(r[ix['year']])
            if y not in YEARS: continue
            d[(s, r[ix['nation']], y)][r[ix['className']]] = (fl(r[ix['popK']]), fl(r[ix['share0to14']]), fl(r[ix['shadowBirthsPerYearK']]), fl(r[ix['tfrShadow']]))
out = open(outp, 'w', encoding='utf-8', newline='\n')
def P(*a): out.write(' '.join(str(x) for x in a) + '\n')
P('# (1460) q3c_ctrl 生:', base, '種', s0, '〜', s1, '（種の中央）')
P('# 列: 年 | 階級ごとに 人数(千人)・0〜14 歳の割合・影の出生÷人数(年)・影の TFR')
for n in MAJ:
    P(' ', n)
    for y in YEARS:
        v = [d[(s, n, y)] for s in seeds if (s, n, y) in d]
        if not v: continue
        P(f"   {y}: " + ' | '.join(f"{c} {med([x[c][0] for x in v if c in x]):.0f} {med([x[c][1] for x in v if c in x]):.2f} {med([x[c][2]/x[c][0] if x[c][0]>0 else float('nan') for x in v if c in x]):.4f} {med([x[c][3] for x in v if c in x]):.2f}" for c in CLS))
    for a, b in [(1784, 1850), (1850, 1870)]:
        g = collections.defaultdict(list)
        for s in seeds:
            if (s, n, a) in d and (s, n, b) in d:
                for c in CLS:
                    if c in d[(s, n, a)] and c in d[(s, n, b)] and d[(s, n, a)][c][0] > 0:
                        g[c].append((d[(s, n, b)][c][0] / d[(s, n, a)][c][0]) ** (1.0 / (b - a)) - 1.0)
        P(f"   年の伸び率 {a}→{b}: " + ' '.join(f"{c} {med(g[c])*100:+.2f}%" for c in CLS if g[c]))
out.close()
