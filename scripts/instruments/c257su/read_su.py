# (1869) c257su 参政権の範囲の 2 法の 3 回目の載せ直しの紙の台本と合流の読み手。
# 使い方: python -I -X utf8 read_su.py <基線の生> [<腕の生>|-] [種の起点 1|11] [種の数 10]
#   c255su/read_su.py の行（そのまま・同じ数え方）に、事前登録 m1869 の記録の項と NG の判定の線（効きが届く母集合）を足す。
#   エンジンの関数を呼ばない（表だけを読む）。腕の生を '-' にすると基線だけを読み、NG の線の最悪の盤面（届く母集合の植民地の行を全て全面＝(1−算入) 0・分離 0）を紙で当てる。
import importlib.util, os, sys
from collections import defaultdict

_here = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location('su255', os.path.join(_here, '..', 'c255su', 'read_su.py'))
su = importlib.util.module_from_spec(_spec); _spec.loader.exec_module(su)
rows, fl = su.rows, su.fl

GUIDE = {1850: 8, 1900: 18}   # 移民原住民参政権が 1 以上（本国格の非中核の人を算入する）国の史実の目安〈AI の置いた目安・確証なし・記録だけ〉
N1_LINE = 0.10                 # (N1') 届く母集合の植民地の行の (1−算入) の平均がこれ未満
N2_FRAC = 1.0 / 3.0            # (N2') 届く母集合の植民地の分離の出来事が基線のこれ以下
BAND = (2.5, 250.0)            # 植民地格の分離の出来事の種あたりの件数の史実の桁の帯（記録・桁で比べる）
# GUIDE と BAND は出典なし〈AI の置いた目安〉＝記録だけ（腕の前の反証役の低の指摘への追記）。
N3_FRAC = 1.0 / 3.0            # (N3) 移民の側：制限選挙以上の国の本国格の州の行の (1−算入) の人口加重の平均（V_census_home_mean_1minusIncl＝Politics の inclusionLeft の入力）が基線のこれ未満（追記・腕の前）
N4_FRAC = 1.0 / 3.0            # (N4) 移民の側：危機（書き手 3）と蜂起（書き手 2）の lawstep の和が基線のこれ以下（追記・腕の前）


def extra(d, seeds):
    out = {}; missing = []
    law = {}   # (s,q,n) -> (col, mig, su)
    yr = defaultdict(dict)   # (s, year) -> {nation: (q, col, mig)}（その年の最初の四半期）
    stage_q = defaultdict(int)
    for s in seeds:
        r = rows(os.path.join(d, f'monlaw_s{s}.tsv'))
        if r is None:
            missing.append(f'monlaw_s{s}'); continue
        for x in r:
            q = int(x['quarter']); n = x['nation']; y = int(x['year'])
            c, m, sfr = fl(x['ColonialSuffrage']), fl(x['MigrantNativeSuffrage']), fl(x['Suffrage'])
            law[(s, q, n)] = (c, m, sfr)
            stage_q[(int(c), int(m))] += 1
            if y in GUIDE:
                cur = yr[(s, y)].get(n)
                if cur is None or q < cur[0]:
                    yr[(s, y)][n] = (q, c, m, sfr)
    for k in sorted(stage_q):
        out[f'S_stage_col{k[0]}_mig{k[1]}_natq'] = stage_q[k]
    ns = len(seeds)
    for y, g in GUIDE.items():
        cnt = sum(sum(1 for v in yr[(s, y)].values() if v[2] >= 1) for s in seeds) / ns
        ccnt = sum(sum(1 for v in yr[(s, y)].values() if v[1] >= 1) for s in seeds) / ns
        out[f'V2_{y}_mig_ge1_nations_per_seed'] = round(cnt, 2)
        out[f'V2_{y}_mig_ratio_to_guide{g}'] = round(cnt / g, 3)
        out[f'V2_{y}_col_ge1_nations_per_seed'] = round(ccnt, 2)
        out[f'V2_{y}_census_plus_nations_per_seed'] = round(sum(sum(1 for v in yr[(s, y)].values() if v[3] >= 1) for s in seeds) / ns, 2)
    # 届く母集合＝制限選挙以上で植民地格の州を持つ国×四半期の植民地格の行
    reach = [0, 0.0, 0]; allcol = [0, 0.0, 0]; reach_nq = set()
    excl = defaultdict(float)   # 段 -> Σ popK(1−core)(1−算入)（制限選挙以上の国・少数派の闘争の項が残る重みの近似。移民の法を全ての国で上げた盤面の残り＝植民地格の分）
    hm1 = [0.0, 0.0]   # 制限選挙以上の国の本国格の州の行：Σ popK(1−算入)・Σ popK（N3 が読む）
    homenc = set()   # (s,q,n)：制限選挙以上で本国格の州に非中核の人がいる（追記・V2 の割合の分母）
    nv = defaultdict(lambda: [0.0, 0.0])   # 段 -> [Σ popK(1−core)mil, Σ popK(1−core)]（制限選挙以上の国・州の行）
    for s in seeds:
        r = rows(os.path.join(d, f'secession_s{s}.tsv'))
        if r is None:
            missing.append(f'secession_s{s}'); continue
        for x in r:
            k = (s, int(x['quarter']), x['nation'])
            lw = law.get(k)
            cen = lw is not None and lw[2] >= 1
            go = fl(x['goFlag']); go = 1 if (go == go and go != 0.0) else 0
            sf = fl(x['suffrageFactorShare'])
            if x['tier'] == 'Colonial':
                allcol[0] += 1; allcol[1] += sf; allcol[2] += go
                if cen:
                    reach[0] += 1; reach[1] += sf; reach[2] += go; reach_nq.add(k)
            if cen:
                pop, mil, core = fl(x['popK']), fl(x['militancyMeanIndex']), fl(x['coreShareMeanShare'])
                w = pop * (1.0 - core)
                if w == w and sf == sf:
                    excl['Colonial' if x['tier'] == 'Colonial' else 'home'] += w * sf
                if x['tier'] != 'Colonial' and pop == pop and sf == sf:
                    hm1[0] += pop * sf; hm1[1] += pop
                if x['tier'] != 'Colonial' and w == w and w > 0:
                    homenc.add(k)
                if w == w and mil == mil:
                    t = nv['Colonial' if x['tier'] == 'Colonial' else 'home']; t[0] += w * mil; t[1] += w
    for y in GUIDE:
        den = num = 0
        for s in seeds:
            for nat, v in yr[(s, y)].items():
                if v[3] >= 1 and (s, v[0], nat) in homenc:
                    den += 1; num += v[2] >= 1
        out[f'V2_{y}_mig_ge1_share_of_censusplus_home_noncore'] = round(num / den, 3) if den else float('nan')
        out[f'V2_{y}_censusplus_home_noncore_nations_per_seed'] = round(den / ns, 2)
    out['V_census_home_mean_1minusIncl'] = hm1[0] / hm1[1] if hm1[1] else float('nan')
    te = excl['Colonial'] + excl['home']
    out['V_census_excl_weight_colonial_share'] = excl['Colonial'] / te if te else float('nan')
    out['R_reach_natq'] = len(reach_nq)
    out['R_reach_colrows'] = reach[0]
    out['R_reach_mean_1minusIncl'] = reach[1] / reach[0] if reach[0] else float('nan')
    out['R_reach_secession_go'] = reach[2]
    out['R_all_colrows'] = allcol[0]
    out['R_all_secession_go'] = allcol[2]
    out['R_all_secession_go_per_seed'] = allcol[2] / ns
    out['R_all_secession_go_in_band'] = BAND[0] <= allcol[2] / ns <= BAND[1]
    for key, t in nv.items():
        out[f'V_census_noncore_mil_{key}'] = t[0] / t[1] if t[1] else float('nan')
    mn = [0.0, 0.0]
    for s in seeds:
        r = rows(os.path.join(d, f'dcont_s{s}.tsv'))
        if r is None:
            missing.append(f'dcont_s{s}'); continue
        for x in r:
            lw = law.get((s, int(x['quarter']), x['nation']))
            if lw is not None and lw[2] >= 1:
                m = fl(x['massPopK']); v = fl(x['milNationMeanShare'])
                if m == m and v == v:
                    mn[0] += m * v; mn[1] += m
    out['V_census_milNation_mean'] = mn[0] / mn[1] if mn[1] else float('nan')
    wr = 0
    for s in seeds:
        p = os.path.join(d, f'wars_s{s}.tsv')
        if os.path.exists(p):
            with open(p, encoding='utf-8') as f:
                wr += max(0, sum(1 for _ in f) - 1)
        else:
            missing.append(f'wars_s{s}')
    out['W_war_rows'] = wr
    out['missing_extra'] = missing
    return out


def ng(rb, ra):
    n1 = ra['R_reach_mean_1minusIncl'] < N1_LINE
    n2 = ra['R_reach_secession_go'] <= rb['R_reach_secession_go'] * N2_FRAC
    return n1, n2


def cr(r):
    g = r['G4_crisis_revolt']
    return g.get('lawstep_writer2', 0) + g.get('lawstep_writer3', 0)


def ng_mig(rb, ra):
    # 移民の側（追記・腕の前）：少数派の闘争の項がほぼ消え、かつ危機と蜂起がほぼ消えた時だけ発火
    n3 = ra['V_census_home_mean_1minusIncl'] < rb['V_census_home_mean_1minusIncl'] * N3_FRAC
    n4 = cr(ra) <= cr(rb) * N4_FRAC
    return n3, n4


def board(rb, frac):
    # 紙の盤面：届く母集合の植民地の行の frac を全面にした（(1−算入) と分離を (1−frac) 倍）・移民の側は闘争の項と危機と蜂起を (1−frac) 倍
    b = dict(rb)
    b['R_reach_mean_1minusIncl'] = rb['R_reach_mean_1minusIncl'] * (1 - frac)
    b['R_reach_secession_go'] = int(round(rb['R_reach_secession_go'] * (1 - frac)))
    b['V_census_milNation_mean'] = rb['V_census_milNation_mean'] * (1 - frac)
    b['V_census_home_mean_1minusIncl'] = rb['V_census_home_mean_1minusIncl'] * (1 - frac)
    g = dict(rb['G4_crisis_revolt'])
    for k in ('lawstep_writer2', 'lawstep_writer3'):
        g[k] = int(round(g.get(k, 0) * (1 - frac)))
    b['G4_crisis_revolt'] = g
    return b


def main():
    a = sys.argv[1:]
    if not a:
        print('usage: read_su.py <base> [<arm>|-] [seed0] [n]'); return 2
    base = a[0]; arm = a[1] if len(a) > 1 and a[1] != '-' else None
    s0 = int(a[2]) if len(a) > 2 else 1; n = int(a[3]) if len(a) > 3 else 10
    seeds = list(range(s0, s0 + n))
    rb = su.read(base, seeds); rb.update(extra(base, seeds))
    ra = None
    if arm:
        ra = su.read(arm, seeds); ra.update(extra(arm, seeds))
    print(f'# c257su/read_su.py base={base} arm={arm or "-"} seeds={s0}..{s0 + n - 1}')
    for k in rb:
        print(f'{k}\t{rb[k]}' if ra is None else f'{k}\tbase={rb[k]}\tarm={ra[k]}')
    worst = dict(rb); worst['R_reach_mean_1minusIncl'] = 0.0; worst['R_reach_secession_go'] = 0
    w1, w2 = ng(rb, worst)
    print(f'NG_worst_case\tN1={w1}\tN2={w2}\tfires={w1 and w2}\t(届く母集合の植民地の行を全て全面にした紙の盤面)')
    f1, f2 = ng(rb, rb)
    print(f'NG_noop(base_as_arm)\tN1={f1}\tN2={f2}\tfires={f1 and f2}\t(何もしない実装＝基線を腕に)')
    hm = board(rb, 0.5)
    h1, h2 = ng(rb, hm)
    print(f'NG_half\tN1={h1}\tN2={h2}\tfires={h1 and h2}\t(中ぐらいの盤面＝届く国の半分を全面・分離 {rb["R_reach_secession_go"]}->{hm["R_reach_secession_go"]})')
    wm = board(rb, 1.0); cs = rb['V_census_excl_weight_colonial_share']
    wm['V_census_milNation_mean'] = rb['V_census_milNation_mean'] * cs   # 全ての国で移民の法あり＝本国格の分が消え植民地格の分だけ残る（近似・記録）
    # 最悪の盤面：全ての国で移民の法あり＝本国格の算入 1（InterestGroups.SuffrageInclusion）＝(1−算入) 0 ちょうど。危機と蜂起 0 は紙の置き方（シミュレーションなしには導けない）。
    for lab, bd in (('worst', wm), ('half', hm), ('noop(base_as_arm)', rb)):
        m3, m4 = ng_mig(rb, bd)
        print(f'NGmig_{lab}\tN3={m3}\tN4={m4}\tfires={m3 and m4}\t(本国格の 1−算入 {rb["V_census_home_mean_1minusIncl"]:.4f}->{bd["V_census_home_mean_1minusIncl"]:.4f}・milNation {rb["V_census_milNation_mean"]:.4f}->{bd["V_census_milNation_mean"]:.4f}・危機と蜂起 {cr(rb)}->{cr(bd)})')
    if ra is not None:
        x1, x2 = ng(rb, ra)
        print(f'NG_arm\tN1={x1}\tN2={x2}\tfires={x1 and x2}')
        y3, y4 = ng_mig(rb, ra)
        print(f'NGmig_arm\tN3={y3}\tN4={y4}\tfires={y3 and y4}')
    bad = rb['missing'] or rb['missing_extra'] or (ra and (ra['missing'] or ra['missing_extra']))
    return 1 if bad else 0


if __name__ == '__main__':
    sys.exit(main())
