# (1746) c222sa 満足度の値を消した線の紙の台本と合流の読み手（記録だけ・採否の門にしない）。
# (1746) 後半（腕の前の反証の高と中を直した形）：協力度と天命の満足の項は〈符号つきの不満度〉へ付け替えた＝
#     協力度 新′＝Clamp(−WantWeight×drop − mil, −1, 1)・天命の項 新′＝−WantWeight×drop（drop＝dcont_s の livingDropMeanIndex＝大衆の平均 R−s・WantWeight 0.8）。
#     政体の実績（RegimeTrackRecord）を、毎四半期の行がある国（dcont が毎四半期書く 9 国）について旧・前半（−mil）・新′の 3 通りの協力度で
#     組み立て直し（減衰 0.00346・積む率 0.02・正の側は在任 20 年で満額・系統は polityCode から）、議会制の系統の実績が負の四半期の割合を数える
#     （PowerAffinity.ArmyHoldsCommand の門の片方）。腕の表に regRec1・coopPublic・crimeVesselAllK があればそのまま数える。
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
    cSig = []; dmSig = []; rec = {'old': [0, 0], 'half': [0, 0], 'new': [0, 0]}; recPos = {'old': 0, 'half': 0, 'new': 0}
    armRec = []; armCoop = []; cvAll = 0.0
    for s in seeds:
        h, R = read(f'{d}/dcont_s{s}.tsv')
        if h is None: continue
        sseen += 1
        i, j, k = h.index('satMeanShare'), h.index('discontentMeanShare'), h.index('militancyMeanShare')
        io = h.index('crimeVesselOldK') if 'crimeVesselOldK' in h else -1
        inn = h.index('crimeVesselNewK') if 'crimeVesselNewK' in h else -1
        idp = h.index('livingDropMeanIndex')
        ia = h.index('crimeVesselAllK') if 'crimeVesselAllK' in h else -1
        irr = h.index('regRec1') if 'regRec1' in h else -1
        icp = h.index('coopPublic') if 'coopPublic' in h else -1
        series = {}
        for r in R:
            a, b, m = fl(r[i]), fl(r[j]), fl(r[k])
            if a != a or m != m: continue
            nations.add(r[2])
            sat.append(a); dis.append(b); mil.append(m)
            cOld.append(clamp((a - 0.14) / 0.86 - m, -1, 1)); cNew.append(clamp(-m, -1, 1))
            if a < 0.43: gate += 1
            dm.append(0.6 * (a - 0.16) / 0.84)
            dp = fl(r[idp]); dp = 0.0 if dp != dp else dp
            cs = clamp(-0.8 * dp - m, -1, 1); cSig.append(cs); dmSig.append(-0.8 * dp)
            series.setdefault(r[2], []).append((int(r[0]), clamp((a - 0.14) / 0.86 - m, -1, 1), clamp(-m, -1, 1), cs))
            if ia >= 0 and len(r) > ia: cvAll += fl(r[ia])
            if irr >= 0 and len(r) > irr: armRec.append(fl(r[irr]))
            if icp >= 0 and len(r) > icp: armCoop.append(fl(r[icp]))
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
            pol = {(int(r[0]), r[2]): int(r[ip]) for r in R2}
            fam = lambda pc: 0 if pc in (0, 1, 2) else 1 if pc in (3, 4) else 2 if pc in (5, 7) else 3
            for n, S in series.items():
                S.sort()
                if len(S) < 600 or any(S[t + 1][0] - S[t][0] != 1 for t in range(len(S) - 1)): continue   # 毎四半期の行がある国だけ
                for kk, col in (('old', 1), ('half', 2), ('new', 3)):
                    R4 = [0.0] * 4; ten = 0; prevPc = None
                    for row in S:
                        pc = pol.get((row[0], n))
                        if pc is None: continue
                        if prevPc is not None and pc != prevPc: ten = 0
                        prevPc = pc; ten += 1
                        R4 = [x * (1.0 - 0.00346) for x in R4]
                        x = row[col]
                        if x > 0: x *= clamp(ten / (4 * 20.0), 0, 1)
                        f = fam(pc); R4[f] = clamp(R4[f] + 0.02 * x, -1, 1)
                        rec[kk][1] += 1
                        if R4[1] < 0: rec[kk][0] += 1
                        if R4[f] > 0: recPos[kk] += 1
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
    out['coop_signed_mean'] = st.mean(cSig); out['coop_signed_pos_share'] = sum(x > 0 for x in cSig) / n
    out['mandate_signed_term_mean'] = st.mean(dmSig); out['mandate_signed_term_pos_share'] = sum(x > 0 for x in dmSig) / n
    for kk in ('old', 'half', 'new'):
        out[f'rec1_neg_share_{kk}'] = (rec[kk][0] / rec[kk][1]) if rec[kk][1] else 'none'
        out[f'rec_cur_pos_share_{kk}'] = (recPos[kk] / rec[kk][1]) if rec[kk][1] else 'none'
    out['rec_rows'] = rec['new'][1]
    out['arm_regRec1_neg_share'] = (sum(x < 0 for x in armRec) / len(armRec)) if armRec else 'none'
    out['arm_coopPublic_mean'] = st.mean(armCoop) if armCoop else 'none'
    out['arm_coopPublic_pos_share'] = (sum(x > 0 for x in armCoop) / len(armCoop)) if armCoop else 'none'
    out['crime_vessel_mass_over_all'] = (cvN / cvAll) if cvAll > 0 else 'none'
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
