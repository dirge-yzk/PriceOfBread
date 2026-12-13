# (1865) c256si 効く側を揃える線（Politics.RegionAvgSuffrageInclusion を州の兵でない POP の人口で重みを付けた
# InterestGroups.SuffrageInclusion の平均へ）の紙の台本と合流の読み手。
# 使い方: python -I -X utf8 read_si.py <基線の生> [<腕の生>|-] [種の起点 1|11] [種の数 10]
#   生＝計器つきの帯の ins（secession_s*.tsv・sf_s*.tsv・dcont_s*.tsv・lawstep_s*.tsv）。腕を '-' にすると基線だけ（紙の予言）。
# エンジンの関数を呼ばない。旧と新の規則は表の列（州の中核の割合・2 法の段・州の格）から台本が自分で組む：
#   旧＝移民原住民参政権 Granted なら 1・そうでなければ州の中核の割合（州の格を見ない）
#   新＝植民地格は植民地参政権（なし 0・自国民のみ 中核・全面 1）・本国格と編入格は旧と同じ
# 分離の圧の組み直し＝(関税の項＋民族の項)×(1−算入)×群衆の比（Politics.SecessionParts と同じ形を表の列で）。
import csv, os, sys
from collections import defaultdict


def rows(path):
    if not os.path.exists(path):
        return None
    with open(path, encoding='utf-8', newline='') as f:
        return list(csv.DictReader(f, delimiter='\t'))


def fl(x):
    try:
        return float(x)
    except (TypeError, ValueError):
        return float('nan')


def clamp01(x):
    return 0.0 if x < 0 else (1.0 if x > 1 else x)


def rule_old(mig, core):
    return 1.0 if mig == 1 else core


def rule_new(tier, col, mig, core):
    if tier == 'Colonial':
        return 1.0 if col == 2 else (core if col == 1 else 0.0)
    return rule_old(mig, core)


def read(d, seeds):
    out = {}
    missing = []
    laws = {}   # (s, q, nation) -> (col, mig)
    lawq = defaultdict(int)
    for s in seeds:
        r = rows(os.path.join(d, f'sf_s{s}.tsv'))
        if r is None:
            missing.append(f'sf_s{s}'); continue
        for x in r:
            col, mig = int(fl(x['colonialSuffrageLaw'])), int(fl(x['migrantNativeSuffrageLaw']))
            laws[(s, int(x['quarter']), x['nation'])] = (col, mig)
            lawq[f'col{col}_mig{mig}'] += 1
    out['A_nationQ_by_col_mig'] = dict(sorted(lawq.items()))
    T = ('Colonial', 'Integrated', 'Core')
    st = {t: defaultdict(float) for t in T}
    grantedCol = set()
    for s in seeds:
        r = rows(os.path.join(d, f'secession_s{s}.tsv'))
        if r is None:
            missing.append(f'secession_s{s}'); continue
        for x in r:
            t = x['tier']
            if t not in st:
                continue
            a = st[t]
            k = (s, int(x['quarter']), x['nation'])
            law = laws.get(k)
            if law is None:
                a['nolaw_rows'] += 1; continue
            col, mig = law
            core, inc, sf = fl(x['coreShareMeanShare']), fl(x['suffrageInclusionShare']), fl(x['suffrageFactorShare'])
            pr, tt, et, cf = fl(x['pressureIndex']), fl(x['tariffTermIndex']), fl(x['ethnicTermIndex']), fl(x['crowdFactorShare'])
            mg, pop, mil = fl(x['marginIndex']), fl(x['popK']), fl(x['militancyMeanIndex'])
            go = fl(x['goFlag'])
            iold, inew = clamp01(rule_old(mig, core)), clamp01(rule_new(t, col, mig, core))
            if not (pop > 0):
                inew = iold   # 人の居ない州（エンジンは両方の規則で 1）。兵だけの州は表から分けられない＝食い違いの数に残る（近似）
            a['rows'] += 1
            a['sum_1minusIncl_rec'] += sf
            a['sum_incl_rec'] += inc
            a['sum_pressure_rec'] += pr
            a['go_rec'] += (go == go and go != 0)
            a['margin_neg_rec'] += mg < 0
            # 表の算入と旧・新の規則の食い違い（旧の木の生なら旧が 0・新の木の生なら新が 0 の見込み）
            a['mismatch_rec_vs_old'] += abs(inc - iold) > 1e-9
            a['mismatch_rec_vs_new'] += abs(inc - inew) > 1e-9
            # 圧の組み直しの点検（旧の規則で組んだ圧と表の圧）
            pold = (tt + et) * (1.0 - iold) * cf
            pnew = (tt + et) * (1.0 - inew) * cf
            a['mismatch_pressure_rebuild_old'] += abs(pold - pr) > 1e-9 * max(1.0, abs(pr))
            a['sum_pressure_old_rule'] += pold
            a['sum_pressure_new_rule'] += pnew
            a['sum_1minusIncl_old_rule'] += 1.0 - iold
            a['sum_1minusIncl_new_rule'] += 1.0 - inew
            a['rows_rule_differs'] += abs(iold - inew) > 1e-12
            # 保ちが圧を下回る行（余裕＝保ち÷共有分母−圧 が負）を新の規則の圧で数える（同じ盤面・一次の近似）
            a['margin_neg_new_rule'] += (mg - (pnew - pr)) < 0
            a['margin_neg_old_rule'] += (mg - (pold - pr)) < 0
            # 少数派の闘争の項の重み Σ人口×(1−中核)×(1−算入)（州の平均の中核で近似）
            a['sum_minor_old_rule'] += pop * (1.0 - core) * (1.0 - iold)
            a['sum_minor_new_rule'] += pop * (1.0 - core) * (1.0 - inew)
            a['sum_pop'] += pop
            a['sum_pop_mil'] += pop * mil
            if t == 'Colonial' and mig == 1:
                a['rows_mig_granted'] += 1
                grantedCol.add((s, x['nation'], x['region']))
            if t == 'Colonial':
                a[f'rows_col{col}'] += 1
                # 中核の帯ごと（反証役の中の指摘＝張り付きで州ごとの倍率 1/(1−中核) が帯で違う・記録だけ）
                bd = 'lo' if core < 0.3 else ('mid' if core < 0.7 else 'hi')
                a[f'band_{bd}_rows'] += 1
                a[f'band_{bd}_pressure_rec'] += pr
                a[f'band_{bd}_pressure_old_rule'] += pold
                a[f'band_{bd}_pressure_new_rule'] += pnew
                a[f'band_{bd}_marginNeg_rec'] += mg < 0
                a[f'band_{bd}_marginNeg_old_rule'] += (mg - (pold - pr)) < 0
                a[f'band_{bd}_marginNeg_new_rule'] += (mg - (pnew - pr)) < 0
                a[f'band_{bd}_go_rec'] += (go == go and go != 0)
    for t in T:
        a = st[t]
        n = a['rows'] or 1
        out[f'B_{t}_rows'] = int(a['rows'])
        out[f'B_{t}_nolaw_rows'] = int(a['nolaw_rows'])
        out[f'B_{t}_mean_1minusIncl'] = a['sum_1minusIncl_rec'] / n
        out[f'B_{t}_mean_incl'] = a['sum_incl_rec'] / n
        out[f'B_{t}_mean_pressure'] = a['sum_pressure_rec'] / n
        out[f'B_{t}_go'] = int(a['go_rec'])
        out[f'B_{t}_marginNeg'] = int(a['margin_neg_rec'])
        out[f'B_{t}_popWeighted_mil'] = a['sum_pop_mil'] / a['sum_pop'] if a['sum_pop'] else float('nan')
        out[f'C_{t}_mismatch_rec_vs_oldRule'] = int(a['mismatch_rec_vs_old'])
        out[f'C_{t}_mismatch_rec_vs_newRule'] = int(a['mismatch_rec_vs_new'])
        out[f'C_{t}_mismatch_pressureRebuild_oldRule'] = int(a['mismatch_pressure_rebuild_old'])
        out[f'D_{t}_rows_rule_differs'] = int(a['rows_rule_differs'])
        out[f'D_{t}_mean_1minusIncl_oldRule'] = a['sum_1minusIncl_old_rule'] / n
        out[f'D_{t}_mean_1minusIncl_newRule'] = a['sum_1minusIncl_new_rule'] / n
        out[f'D_{t}_pressure_new_over_old'] = (a['sum_pressure_new_rule'] / a['sum_pressure_old_rule']) if a['sum_pressure_old_rule'] else float('nan')
        out[f'D_{t}_marginNeg_oldRule'] = int(a['margin_neg_old_rule'])
        out[f'D_{t}_marginNeg_newRule'] = int(a['margin_neg_new_rule'])
        out[f'D_{t}_minorTerm_new_over_old'] = (a['sum_minor_new_rule'] / a['sum_minor_old_rule']) if a['sum_minor_old_rule'] else float('nan')
    out['B_Colonial_rows_by_colLaw'] = {k: int(st['Colonial'][k]) for k in ('rows_col0', 'rows_col1', 'rows_col2')}
    c = st['Colonial']
    for bd in ('lo', 'mid', 'hi'):   # 中核の帯 lo＝0〜0.3・mid＝0.3〜0.7・hi＝0.7〜1
        po = c[f'band_{bd}_pressure_old_rule']
        out[f'F_Colonial_core_{bd}'] = {
            'rows': int(c[f'band_{bd}_rows']),
            'pressure_rec_sum': round(c[f'band_{bd}_pressure_rec'], 6),
            'pressure_new_over_old_rule': (round(c[f'band_{bd}_pressure_new_rule'] / po, 6) if po else float('nan')),
            'marginNeg_rec': int(c[f'band_{bd}_marginNeg_rec']),
            'marginNeg_oldRule': int(c[f'band_{bd}_marginNeg_old_rule']),
            'marginNeg_newRule': int(c[f'band_{bd}_marginNeg_new_rule']),
            'go_rec': int(c[f'band_{bd}_go_rec'])}
    out['B_Colonial_rows_migGranted'] = int(st['Colonial']['rows_mig_granted'])
    out['B_Colonial_regions_migGranted'] = len(grantedCol)
    # E：少数派の闘争（大衆の人口の重みの民族の項・dcont）と蜂起
    mn = [0, 0.0]; rev = 0.0
    for s in seeds:
        r = rows(os.path.join(d, f'dcont_s{s}.tsv'))
        if r is None:
            missing.append(f'dcont_s{s}'); continue
        last = {}
        for x in r:
            v = fl(x['milNationMeanShare'])
            if v == v:
                mn[0] += 1; mn[1] += v
            q = int(x['quarter'])
            if x['nation'] not in last or q >= last[x['nation']][0]:
                last[x['nation']] = (q, fl(x['factionRevoltsCum']))
        rev += sum(v for _, v in last.values() if v == v)
    out['E_dcont_milNation_mean'] = mn[1] / mn[0] if mn[0] else float('nan')
    out['E_dcont_factionRevoltsCum_end'] = rev
    lw = defaultdict(int)
    for s in seeds:
        r = rows(os.path.join(d, f'lawstep_s{s}.tsv'))
        if r is None:
            missing.append(f'lawstep_s{s}'); continue
        for x in r:
            lw[f'writer{x["writerCode"]}'] += 1
            if x['axis'] in ('ColonialSuffrage', 'MigrantNativeSuffrage'):
                lw[f'{x["axis"]}_writer{x["writerCode"]}'] += 1
    out['E_lawstep_by_writer'] = dict(sorted(lw.items()))
    out['missing'] = missing
    return out


def main():
    a = sys.argv[1:]
    if not a:
        print('usage: read_si.py <base> [<arm>|-] [seed0] [n]'); return 2
    base = a[0]; arm = a[1] if len(a) > 1 and a[1] != '-' else None
    s0 = int(a[2]) if len(a) > 2 else 1; n = int(a[3]) if len(a) > 3 else 10
    seeds = list(range(s0, s0 + n))
    rb = read(base, seeds)
    ra = read(arm, seeds) if arm else None
    print(f'# read_si.py base={base} arm={arm or "-"} seeds={s0}..{s0 + n - 1}')
    for k in rb:
        print(f'{k}\t{rb[k]}' if ra is None else f'{k}\tbase={rb[k]}\tarm={ra[k]}')
    if ra is not None:
        # 狙いの観測（事前登録 段 3）：植民地格の行の (1−算入) の平均が基線より上がった（表の値＝エンジンの新の定義）
        b, x = rb['B_Colonial_mean_1minusIncl'], ra['B_Colonial_mean_1minusIncl']
        print(f'J_aim_colonial_1minusIncl_up\t{"働いた" if x > b else "働かなかった"}\tbase={b}\tarm={x}')
        # 表の算入と新の規則の食い違い（門にしない・記録）：兵だけの州は表の popK から分けられない＝0 行か、ごく少数の見込み
        nm = sum(ra[f'C_{t}_mismatch_rec_vs_newRule'] for t in ('Colonial', 'Integrated', 'Core'))
        nr = sum(ra[f'B_{t}_rows'] for t in ('Colonial', 'Integrated', 'Core'))
        print(f'J_rec_arm_mismatch_newRule\trows={nm}\tof={nr}\tshare={nm / nr if nr else float("nan")}')
    bad = rb['missing'] or (ra and ra['missing'])
    return 1 if bad else 0


if __name__ == '__main__':
    sys.exit(main())
