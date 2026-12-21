# (2160) 合流の記録の読み（反証役 v・v2 の低＝open_water の 1790 年の 1 点では開幕の跳ねが見えない）：
# prodcap_s の 1784 年（第 3 四半期の写し）と 1790 年の行で、上下水道（作り方 水道局）の output の和と、
# 上下水道の作り手・全ての作り手（isRgo=0）の laborRationMin・lastInputFill の平均を、基線と腕で種ごとに並べる。記録だけ。
# 使い方: python -I -X utf8 water1784.py <基線の生> <腕の生> <種の起点> <種の数>
import sys, csv, os
base, arm, sb, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
YEARS = ('1784', '1790')
def read(d, s):
    p = os.path.join(d, 'prodcap_s%d.tsv' % s)
    r = {y: {'wout': 0.0, 'wlab': [], 'wfill': [], 'alab': [], 'afill': []} for y in YEARS}
    with open(p, encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t')
        h = next(rd); ix = {k: i for i, k in enumerate(h)}
        for row in rd:
            y = row[ix['year']]
            if y not in r: continue
            if y > '1790': break
            a = r[y]
            fl = lambda k: float(row[ix[k]]) if row[ix[k]] not in ('', 'NaN') else None
            lab = fl('laborRationMin'); fill = fl('lastInputFill')
            if row[ix['good']] == '上下水道':
                a['wout'] += float(row[ix['output']]); lab is not None and a['wlab'].append(lab); fill is not None and a['wfill'].append(fill)
            if row[ix['isRgo']] in ('0', 'False', 'false'):
                lab is not None and a['alab'].append(lab); fill is not None and a['afill'].append(fill)
    return r
mean = lambda v: sum(v) / len(v) if v else float('nan')
print('種\t年\t上下水道の output 基線→腕（比）\t上下水道の laborRationMin 基線→腕\t上下水道の lastInputFill 基線→腕\t全作り手の laborRationMin 基線→腕\t全作り手の lastInputFill 基線→腕')
tot = {y: [0.0, 0.0] for y in YEARS}
for s in range(sb, sb + n):
    b = read(base, s); a = read(arm, s)
    for y in YEARS:
        B, A = b[y], a[y]
        tot[y][0] += B['wout']; tot[y][1] += A['wout']
        rt = A['wout'] / B['wout'] if B['wout'] else float('nan')
        print('%d\t%s\t%.1f→%.1f（%.3f）\t%.3f→%.3f\t%.3f→%.3f\t%.3f→%.3f\t%.3f→%.3f' % (s, y, B['wout'], A['wout'], rt, mean(B['wlab']), mean(A['wlab']), mean(B['wfill']), mean(A['wfill']), mean(B['alab']), mean(A['alab']), mean(B['afill']), mean(A['afill'])))
for y in YEARS:
    b, a = tot[y]
    print('和\t%s\t%.1f→%.1f（%.3f）' % (y, b, a, a / b if b else float('nan')))
