# (2008) c289mu 門の台本：線の止める線（移民の量の桁）と記録（失業の高い州から出る量・同じ盤面の新÷旧の機会）
# 使い方: python -I -X utf8 gate_mu.py <基線の生> <腕の生> <種の起点> <種の数> [出力]
# 止める線: 10 種の和で 国内の移り（migrationOutKPerQuarter の和）と越境（crossBorderOutKPerQuarter の和）の 腕÷基線 が 0.1 未満か 10 超 → FAIL
# 記録: 失業の高い州（employmentShare<0.9・人口 2 万以上）から出る量の 腕÷基線・腕の盤面で 新÷旧＝1/employmentShare（旧＝機会×雇用の項）の人口の重みの平均
import sys, math
base, arm, s0, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
out = open(sys.argv[5], 'w', encoding='utf-8', newline='\n') if len(sys.argv) > 5 else sys.stdout
def read(d, s):
    t = {'mig': 0.0, 'xo': 0.0, 'migHU': 0.0, 'xoHU': 0.0, 'hu': 0, 'rows': 0, 'lnr': 0.0, 'w': 0.0}
    with open(f'{d}/region_s{s}.tsv', encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for line in f:
            c = line.rstrip('\n').split('\t')
            if c[ix['activeFlag']] != '1': continue
            g = lambda k: float(c[ix[k]])
            m, x, e, p = g('migrationOutKPerQuarter'), g('crossBorderOutKPerQuarter'), g('employmentShare'), g('populationK')
            t['mig'] += m; t['xo'] += x; t['rows'] += 1
            if p >= 20 and e < 0.9: t['migHU'] += m; t['xoHU'] += x; t['hu'] += 1
            if p >= 20 and e > 0: t['lnr'] += p * math.log(1.0 / e); t['w'] += p
    return t
print('seed\tbase_mig\tarm_mig\tr_mig\tbase_xo\tarm_xo\tr_xo\tbase_migHU\tarm_migHU\tr_migHU\tbase_xoHU\tarm_xoHU\tr_xoHU\tarm_newOverOld_geo', file=out)
S = {k: 0.0 for k in ['bm', 'am', 'bx', 'ax', 'bmh', 'amh', 'bxh', 'axh']}
r = lambda a, b: a / b if b > 0 else float('nan')
for s in range(s0, s0 + n):
    b, a = read(base, s), read(arm, s)
    for k, v in [('bm', b['mig']), ('am', a['mig']), ('bx', b['xo']), ('ax', a['xo']), ('bmh', b['migHU']), ('amh', a['migHU']), ('bxh', b['xoHU']), ('axh', a['xoHU'])]: S[k] += v
    print(f"{s}\t{b['mig']:.1f}\t{a['mig']:.1f}\t{r(a['mig'], b['mig']):.4f}\t{b['xo']:.1f}\t{a['xo']:.1f}\t{r(a['xo'], b['xo']):.4f}\t{b['migHU']:.1f}\t{a['migHU']:.1f}\t{r(a['migHU'], b['migHU']):.4f}\t{b['xoHU']:.1f}\t{a['xoHU']:.1f}\t{r(a['xoHU'], b['xoHU']):.4f}\t{math.exp(a['lnr'] / a['w']) if a['w'] > 0 else float('nan'):.4f}", file=out)
rm, rx = r(S['am'], S['bm']), r(S['ax'], S['bx'])
fail = [nm for nm, v in [('国内の移り', rm), ('越境', rx)] if not (0.1 <= v <= 10)]
print(f"SUM\tr_mig={rm:.4f}\tr_xo={rx:.4f}\tr_migHU={r(S['amh'], S['bmh']):.4f}\tr_xoHU={r(S['axh'], S['bxh']):.4f}", file=out)
print('GATE ' + ('FAIL ' + '・'.join(fail) if fail else 'PASS（10 種の和の 腕÷基線 が 0.1〜10）'), file=out)
