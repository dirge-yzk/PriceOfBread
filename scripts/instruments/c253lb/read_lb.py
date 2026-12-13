# (1853) c253lb 削除の束 β の読み手（記録だけ・採否の門にしない）。
# 使い方: python -I -X utf8 read_lb.py <基線の生> <腕の生> <種の起点 1|11> [種の数 10]
# 数える量（同じ数え方で基線と腕を並べる）：
#   法の段  : lawstep_s の行の数（全体・消した 4 軸・残る軸）
#   AI の手 : monai_s の changedQuarters の和（消した 4 欄・残る欄）
#   戦線    : nation_s の openFrontsCount の和・openFrontStates の 'L.<消した軸>' の数・pushBudgetFactor の平均
#   軍需財  : nationgood_s の crossExportQty の和（小銃・弾薬・火砲・軍艦）と非軍需財の和
#   届き    : tradeskip_s の sogMilitary の和（表が無い腕は '-'）
#   戦争    : wars_s の行の数
# 技術者の移った量を書く表は無い＝代わりに monai_s の SpecialistExitLaw の changedQuarters（0 なら ban は全期間 0）。
import csv, os, sys

AX = ['WartimeRationing', 'MilitaryExport', 'SpecialistExitBan', 'Guild']
FLD = ['WartimeRationing', 'MilitaryExportBan', 'SpecialistExitLaw', 'Guild']
MIL = {'小銃', '弾薬', '火砲', '軍艦'}
csv.field_size_limit(1 << 30)


def rows(d, t, s):
    p = os.path.join(d, f'{t}{s}.tsv')
    if not os.path.exists(p):
        return None
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        h = next(r, None)
        if h is None:
            return None
        ix = {k: i for i, k in enumerate(h)}
        return ix, [c for c in r if len(c) == len(h)]


def fl(x):
    try:
        v = float(x)
        return v if v == v else 0.0
    except ValueError:
        return 0.0


def seed(d, s):
    o = {}
    x = rows(d, 'lawstep_s', s)
    if x:
        ix, rs = x
        o['lawstep_all'] = len(rs)
        for a in AX:
            o['lawstep_' + a] = sum(1 for c in rs if c[ix['axis']] == a)
        o['lawstep_keep'] = o['lawstep_all'] - sum(o['lawstep_' + a] for a in AX)
    x = rows(d, 'monai_s', s)
    if x:
        ix, rs = x
        tot = sum(fl(c[ix['changedQuarters']]) for c in rs)
        for f in FLD:
            o['monai_' + f] = sum(fl(c[ix['changedQuarters']]) for c in rs if c[ix['field']] == f)
        o['monai_keep'] = tot - sum(o['monai_' + f] for f in FLD)
    x = rows(d, 'nation_s', s)
    if x:
        ix, rs = x
        fc = [fl(c[ix['openFrontsCount']]) for c in rs]
        o['fronts_sum'] = sum(v for v in fc if v >= 0)
        for a in AX:
            o['frontsL_' + a] = sum(sum(1 for e in c[ix['openFrontStates']].split(';') if e.startswith('L.' + a + ':')) for c in rs)
        pb = [fl(c[ix['pushBudgetFactor']]) for c in rs]
        o['pushBudget_mean'] = sum(pb) / len(pb) if pb else 0.0
    x = rows(d, 'nationgood_s', s)
    if x:
        ix, rs = x
        o['milCrossExportQty'] = sum(fl(c[ix['crossExportQty']]) for c in rs if c[ix['good']] in MIL)
        o['nonMilCrossExportQty'] = sum(fl(c[ix['crossExportQty']]) for c in rs if c[ix['good']] not in MIL)
    x = rows(d, 'tradeskip_s', s)
    if x:
        ix, rs = x
        o['sogMilitary'] = sum(fl(c[ix['sogMilitary']]) for c in rs) if 'sogMilitary' in ix else -1
    x = rows(d, 'wars_s', s)
    if x:
        o['wars_rows'] = len(x[1])
    return o


def main():
    base, arm, s0 = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    seeds = range(s0, s0 + n)
    B = {s: seed(base, s) for s in seeds}
    A = {s: seed(arm, s) for s in seeds}
    keys = []
    for s in seeds:
        for k in list(B[s]) + list(A[s]):
            if k not in keys:
                keys.append(k)
    print('key\tbase_sum\tarm_sum\tarm/base\tbase_seeds\tarm_seeds')
    for k in keys:
        bv = [B[s][k] for s in seeds if k in B[s]]
        av = [A[s][k] for s in seeds if k in A[s]]
        if k == 'pushBudget_mean':
            bs = sum(bv) / len(bv) if bv else float('nan'); as_ = sum(av) / len(av) if av else float('nan')
        else:
            bs = sum(bv) if bv else float('nan'); as_ = sum(av) if av else float('nan')
        rat = (as_ / bs) if bv and av and bs != 0 else float('nan')
        print(f'{k}\t{bs:.6g}\t{as_:.6g}\t{rat:.4g}\t{len(bv)}\t{len(av)}')


if __name__ == '__main__':
    main()
