# (2008) c289mu 紙の台本：移民の機会の値で失業が 2 回数えられるか（区分の表 region_s*.tsv を読む）
# 使い方: python -I -X utf8 overlap.py <生のフォルダ> <種の起点> <種の数> [出力]
# 読む列: employmentShare（1−失業÷人口）・pushFactor（max(床,1−不満度−犯罪)）・foodFillShare・移りと越境の量
import sys, math, collections
base, s0, n = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
out = open(sys.argv[4], 'w', encoding='utf-8', newline='\n') if len(sys.argv) > 4 else sys.stdout
def corr(xs, ys):
    k = len(xs)
    if k < 3: return float('nan')
    mx, my = sum(xs)/k, sum(ys)/k
    sxy = sum((a-mx)*(b-my) for a, b in zip(xs, ys)); sxx = sum((a-mx)**2 for a in xs); syy = sum((b-my)**2 for b in ys)
    return sxy/math.sqrt(sxx*syy) if sxx > 0 and syy > 0 else float('nan')
print('seed\tpairs\tcorr_dEmp_dPush\tcorr_dFood_dPush\tushock_n\tushock_dlnEmp\tushock_dlnPush_q0q2\trho_u\tfshock_n\tfshock_dlnFood\tfshock_dlnPush_q0q2\trho_f\tpushLt1_share\tmigOutK\tcrossOutK', file=out)
tot = collections.Counter()
for s in range(s0, s0+n):
    ser = collections.defaultdict(list)
    with open(f'{base}/region_s{s}.tsv', encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for line in f:
            c = line.rstrip('\n').split('\t')
            if c[ix['activeFlag']] != '1': continue
            ser[(c[ix['nationIndex']], c[ix['region']])].append(c)
    dE, dP, dF, dP2 = [], [], [], []
    us = [0, 0.0, 0.0]; fs = [0, 0.0, 0.0]; pl1 = [0, 0]; mig = 0.0; xo = 0.0
    for key, rows in ser.items():
        g = lambda r, k: float(r[ix[k]])
        for r in rows:
            mig += g(r, 'migrationOutKPerQuarter'); xo += g(r, 'crossBorderOutKPerQuarter')
            if g(r, 'populationK') >= 20: pl1[1] += 1; pl1[0] += g(r, 'pushFactor') < 0.999
        for i in range(1, len(rows)):
            a, b = rows[i-1], rows[i]
            if int(b[ix['quarter']]) != int(a[ix['quarter']]) + 1 or g(a, 'populationK') < 20: continue
            e0, e1, p0, p1, f0, f1 = g(a, 'employmentShare'), g(b, 'employmentShare'), g(a, 'pushFactor'), g(b, 'pushFactor'), g(a, 'foodFillShare'), g(b, 'foodFillShare')
            if min(e0, e1, p0, p1, f0, f1) <= 0: continue
            dE.append(math.log(e1/e0)); dP.append(math.log(p1/p0)); dF.append(math.log(f1/f0))
            p2 = g(rows[i+2], 'pushFactor') if i+2 < len(rows) else p1
            if e1 - e0 <= -0.05: us[0] += 1; us[1] += math.log(e1/e0); us[2] += math.log(p2/p0)
            if f1 - f0 <= -0.05: fs[0] += 1; fs[1] += math.log(f1/f0); fs[2] += math.log(p2/p0)
    ru = us[2]/us[1] if us[1] else float('nan'); rf = fs[2]/fs[1] if fs[1] else float('nan')
    print(f'{s}\t{len(dE)}\t{corr(dE, dP):.4f}\t{corr(dF, dP):.4f}\t{us[0]}\t{us[1]/max(1,us[0]):.4f}\t{us[2]/max(1,us[0]):.5f}\t{ru:.4f}\t{fs[0]}\t{fs[1]/max(1,fs[0]):.4f}\t{fs[2]/max(1,fs[0]):.5f}\t{rf:.4f}\t{pl1[0]/max(1,pl1[1]):.4f}\t{mig:.1f}\t{xo:.1f}', file=out)
    tot['us'] += us[0]; tot['usE'] += us[1]; tot['usP'] += us[2]; tot['fs'] += fs[0]; tot['fsF'] += fs[1]; tot['fsP'] += fs[2]
print(f"ALL rho_u={tot['usP']/tot['usE'] if tot['usE'] else float('nan'):.4f} (n={tot['us']}) rho_f={tot['fsP']/tot['fsF'] if tot['fsF'] else float('nan'):.4f} (n={tot['fs']})", file=out)
