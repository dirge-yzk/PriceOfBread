# (1746) c222sa 満足度の値を消した線の紙の台本と合流の読み手（記録だけ・採否の門にしない）。
#   python -I -X utf8 read_sa.py <基線の生> [<腕の生>] [--seeds 1-10]
#   生＝計器の表のフォルダ（dcont_s<種>.tsv・scalars_s<種>.tsv・region_s<種>.tsv）。表が無い種・列は飛ばして「無し」と書く。
#   同じ数え方を基線と腕の 2 本に掛ける。基線の盤面では旧と新の規則を両方数える（同じ盤面の新÷旧）：
#     協力度   旧＝Clamp((sat−0.14)/0.86 − mil, −1, 1)・新＝Clamp(−mil, −1, 1)（sat・mil＝dcont_s の大衆の平均）
#     一党支配の門  旧＝sat<0.43 の行の割合・新＝門なし（1）
#     天命の満足の項  旧＝0.6×(sat−0.16)/0.84（大衆の平均で近似・未教育の加重は表に無い）・新＝0
#     犯罪の母体  旧と新＝dcont_s の crimeVesselOldK・crimeVesselNewK（腕の表だけ）。基線は大衆の平均で近似＝mil÷(mil×(1−sat))
#   腕との比べ：政体の転換の数（scalars_s の polityCode が同じ国の前の行から変わった数）・天命の平均と 0.5 超の割合・
#     正統性の平均・犯罪の盗みの和（region_s の theftPoolPerMonth・M だけ）・不満度と闘争度の平均。
import sys, os, glob, statistics as st

def seeds_of(arg):
    a, b = arg.split('-'); return list(range(int(a), int(b) + 1))

def read(path):
    if not os.path.exists(path): return None, []
    with open(path, encoding='utf-8') as f:
        L = f.read().splitlines()
    return L[0].split('\t'), [l.split('\t') for l in L[1:]]

def fl(x):
    try: return float(x)
    except: return float('nan')

def clamp(x, lo, hi): return lo if x < lo else hi if x > hi else x

def board(d, seeds):
    out = {}
    sat = []; mil = []; dis = []; cOld = []; cNew = []; gate = 0; dm = []; cvO = 0.0; cvN = 0.0; cvRows = 0; nations = set()
    trans = 0; mand = []; leg = []; theft = 0.0; theftSeeds = 0; sseen = 0
    for s in seeds:
        h, R = read(f'{d}/dcont_s{s}.tsv')
        if h is None: continue
        sseen += 1
        i, j, k = h.index('satMeanShare'), h.index('discontentMeanShare'), h.index('militancyMeanShare')
        io = h.index('crimeVesselOldK') if 'crimeVesselOldK' in h else -1
        inn = h.index('crimeVesselNewK') if 'crimeVesselNewK' in h else -1
        for r in R:
            a, b, m = fl(r[i]), fl(r[j]), fl(r[k])
            if a != a or m != m: continue
            nations.add(r[2])
            sat.append(a); dis.append(b); mil.append(m)
            cOld.append(clamp((a - 0.14) / 0.86 - m, -1, 1)); cNew.append(clamp(-m, -1, 1))
            if a < 0.43: gate += 1
            dm.append(0.6 * (a - 0.16) / 0.84)
            if io >= 0 and inn >= 0 and len(r) > max(io, inn):
                cvO += fl(r[io]); cvN += fl(r[inn]); cvRows += 1
        h2, R2 = read(f'{d}/scalars_s{s}.tsv')
        if h2:
            ip, im, il = h2.index('polityCode'), h2.index('dynMandate'), h2.index('legitimacy')
            last = {}
            for r in sorted(R2, key=lambda r: int(r[0])):
                n = r[2]
                if n in last and last[n] != r[ip]: trans += 1
                last[n] = r[ip]
                mand.append(fl(r[im])); leg.append(fl(r[il]))
        h3, R3 = read(f'{d}/region_s{s}.tsv')
        if h3:
            it = h3.index('theftPoolPerMonth'); theftSeeds += 1
            for r in R3:
                v = fl(r[it])
                if v == v: theft += v
    n = len(sat)
    if n == 0: return None
    out['seeds'] = sseen; out['rows'] = n; out['nations'] = len(nations)
    out['sat_mean'] = st.mean(sat); out['dis_mean'] = st.mean(dis); out['mil_mean'] = st.mean(mil)
    out['coop_old_mean'] = st.mean(cOld); out['coop_new_mean'] = st.mean(cNew)
    out['coop_old_pos_share'] = sum(x > 0 for x in cOld) / n; out['coop_new_pos_share'] = sum(x > 0 for x in cNew) / n
    out['gate_old_open_share'] = gate / n
    out['mandate_sat_term_mean'] = st.mean(dm); out['mandate_sat_term_pos_share'] = sum(x > 0 for x in dm) / n
    out['crime_vessel_ratio_massapprox'] = (st.mean(mil) / st.mean([m * (1 - a) for a, m in zip(sat, mil)])) if n else float('nan')
    out['crime_vessel_new_over_old'] = (cvN / cvO) if cvO > 0 else 'none'
    out['polity_transitions'] = trans
    out['mandate_mean'] = st.mean(mand) if mand else 'none'
    out['mandate_gt05_share'] = (sum(x > 0.5 for x in mand) / len(mand)) if mand else 'none'
    out['legitimacy_mean'] = st.mean(leg) if leg else 'none'
    out['theft_sum_per_month'] = theft if theftSeeds else 'none'
    out['theft_seeds'] = theftSeeds
    return out

def fmt(v): return f'{v:.6g}' if isinstance(v, float) else str(v)

def main(argv):
    seeds = list(range(1, 11))
    if '--seeds' in argv:
        k = argv.index('--seeds'); seeds = seeds_of(argv[k + 1]); del argv[k:k + 2]
    base = board(argv[0], seeds)
    arm = board(argv[1], seeds) if len(argv) > 1 else None
    print('# read_sa（記録だけ）seeds', seeds[0], '-', seeds[-1], 'base', argv[0], 'arm', argv[1] if arm else '-')
    keys = list(base.keys()) if base else []
    for k in keys:
        b = base[k]; a = arm.get(k) if arm else None
        ratio = ''
        if isinstance(b, float) and isinstance(a, float) and b != 0: ratio = f'\tarm/base={a / b:.4g}'
        print(f'{k}\tbase={fmt(b)}' + (f'\tarm={fmt(a)}' if arm else '') + ratio)

if __name__ == '__main__':
    main(sys.argv[1:])
