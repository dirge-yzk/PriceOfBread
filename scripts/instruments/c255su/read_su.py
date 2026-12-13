# (1861) c255su 参政権の範囲の 2 法の 2 回目の紙の台本と合流の読み手（(1857) c254su/read_su.py の写しに段 F の新しい損と段 G の記録の項を足した）。
# 使い方: python -I -X utf8 read_su.py <基線の生> [<腕の生>] [種の起点 1|11] [種の数 10]
#   生＝計器つきの帯の ins（lawstep_s*.tsv・monlaw_s*.tsv・secession_s*.tsv・sf_s*.tsv・lawdir_s*.tsv・dcont_s*.tsv）。
#   腕の生を '-' にすると基線だけを読む（紙の予言の段）。
# 出力は事前登録 measurements/m1857_*_prereg_su.txt の段 A〜F と同じ数え方（エンジンの関数を呼ばない＝表だけを読む）。
import csv, os, sys
from collections import defaultdict

AX = ('ColonialSuffrage', 'MigrantNativeSuffrage')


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


def read(d, seeds):
    out = {}
    missing = []
    ls_n = defaultdict(int)
    nat_q = 0; cen_q = 0; col_q = 0; mig_q = 0
    end_col = 0; end_mig = 0; end_n = 0
    law_at = {}  # (seed, quarter, nation) -> (col, mig, suffrage)
    # 追記（腕の前の反証役の中・低の指摘）：参政権の段（0 なし・1 制限選挙・2 男子普通選挙・3 普通選挙）ごとの内訳
    stg_q = defaultdict(lambda: [0, 0, 0])   # 段 -> [国×四半期, 植民地≠0, 移民≠0]
    end_stg = defaultdict(lambda: [0, 0, 0])
    for s in seeds:
        r = rows(os.path.join(d, f'monlaw_s{s}.tsv'))
        if r is None:
            missing.append(f'monlaw_s{s}'); continue
        last = {}
        for x in r:
            q = int(x['quarter']); n = x['nation']
            c, m, su = fl(x['ColonialSuffrage']), fl(x['MigrantNativeSuffrage']), fl(x['Suffrage'])
            law_at[(s, q, n)] = (c, m, su)
            nat_q += 1; cen_q += su >= 1; col_q += c != 0; mig_q += m != 0
            g = stg_q[int(su) if su == su else -1]; g[0] += 1; g[1] += c != 0; g[2] += m != 0
            if n not in last or q >= last[n][0]:
                last[n] = (q, c, m, su)
        qmax = max(v[0] for v in last.values()) if last else -1
        for n, (q, c, m, su) in last.items():
            if q == qmax:
                end_n += 1; end_col += c != 0; end_mig += m != 0
                g = end_stg[int(su) if su == su else -1]; g[0] += 1; g[1] += c != 0; g[2] += m != 0
    ls_stage = defaultdict(int)
    seq = defaultdict(list)   # (seed, nation, axis) -> [(quarter, +1|-1)]
    for s in seeds:
        r = rows(os.path.join(d, f'lawstep_s{s}.tsv'))
        if r is None:
            missing.append(f'lawstep_s{s}'); continue
        for x in r:
            if x['axis'] in AX:
                up = fl(x['toStage']) > fl(x['fromStage'])
                ls_n[(x['axis'], 'up' if up else 'down', x['writerCode'])] += 1
                law = law_at.get((s, int(x['quarter']), x['nation']))
                su = int(law[2]) if law is not None and law[2] == law[2] else -1
                ls_stage[(x['axis'], 'up' if up else 'down', f'suffrage{su}')] += 1
                seq[(s, x['nation'], x['axis'])].append((int(x['quarter']), 1 if up else -1))
    out['A_lawstep'] = dict(sorted(ls_n.items()))
    out['A_lawstep_by_suffrage'] = dict(sorted(ls_stage.items()))
    # 往復：国×種×軸ごとに向きが反転した回数と、上げも下げもあった国×種の数
    rt = defaultdict(lambda: [0, 0, 0])   # 軸 -> [動いた国×種, 上げと下げの両方, 向きの反転の和]
    for (s, n, ax), v in seq.items():
        v.sort()
        dirs = [d_ for _, d_ in v]
        a = rt[ax]; a[0] += 1; a[1] += (1 in dirs and -1 in dirs)
        a[2] += sum(1 for i in range(1, len(dirs)) if dirs[i] != dirs[i - 1])
    out['A_roundtrip_nationseeds_moved_both_reversals'] = {ax: tuple(rt[ax]) for ax in AX}
    out['B_by_suffrage_natq_col_mig'] = {k: tuple(v) for k, v in sorted(stg_q.items())}
    out['B_end_by_suffrage_n_col_mig'] = {k: tuple(v) for k, v in sorted(end_stg.items())}
    # 狙いの観測 (b)（事前登録 段 4 の追記）：植民地参政権の lawstep＞0 なら働いた。移民は記録。
    col_steps = sum(v for k, v in ls_n.items() if k[0] == 'ColonialSuffrage')
    mig_steps = sum(v for k, v in ls_n.items() if k[0] == 'MigrantNativeSuffrage')
    out['J_b_col_lawstep'] = col_steps
    out['J_b_mig_lawstep'] = mig_steps
    out['J_b_this_band'] = ('働いた（植民地参政権の lawstep>0）' if col_steps > 0
                            else ('働かなかった（2 法とも 0）' if mig_steps == 0 else '働かなかった（植民地参政権が 0・移民だけ動いた）'))
    # 追記（腕の前の反証役 2 の低と中・記録だけ・判定の行は変えない）：
    #   J_b の書き手 1（AI）の件数と、植民地参政権の lawstep を〈その前の四半期に移民の法が ≥1 だったか〉で分けた件数（monlaw の前の四半期の値・無ければ同じ四半期）。
    out['J_b_col_lawstep_ai'] = sum(v for k, v in ls_n.items() if k[0] == 'ColonialSuffrage' and k[2] == '1')
    out['J_b_mig_lawstep_ai'] = sum(v for k, v in ls_n.items() if k[0] == 'MigrantNativeSuffrage' and k[2] == '1')
    colx = defaultdict(int)
    for s in seeds:
        r = rows(os.path.join(d, f'lawstep_s{s}.tsv'))
        if r is None:
            continue
        for x in r:
            if x['axis'] != 'ColonialSuffrage':
                continue
            q = int(x['quarter'])
            law = law_at.get((s, q - 1, x['nation'])) or law_at.get((s, q, x['nation']))
            mg = 'migNA' if law is None else ('mig1' if law[1] >= 1 else 'mig0')
            colx[('up' if fl(x['toStage']) > fl(x['fromStage']) else 'down', mg)] += 1
    out['J_col_lawstep_by_prev_mig'] = dict(sorted(colx.items()))
    out['B_end_nations'] = end_n
    out['B_end_col_ne0'] = end_col
    out['B_end_mig_ne0'] = end_mig
    out['B_share_census_plus'] = cen_q / nat_q if nat_q else float('nan')
    out['B_share_col_ne0'] = col_q / nat_q if nat_q else float('nan')
    out['B_share_mig_ne0'] = mig_q / nat_q if nat_q else float('nan')
    # C・E・F：分離の圧の表
    sec = {'Colonial': [0, 0.0, 0.0, 0.0], 'home': [0, 0.0, 0.0, 0.0]}  # 行・Σ(1−incl)・Σpressure・Σincl
    raised = [0, 0.0]; flat = [0, 0.0]   # 植民地格の州の行で、その四半期に 2 法のどちらかが ≥1 の国／どちらも 0 の国：行数・Σpressure
    thr = defaultdict(lambda: [0.0, 0.0, 0.0, 0.0, 0.0, 0.0])  # (s,q,n) -> [Σcol pop·mil·core, Σhome pop·mil·(1−core), totalPopK, Σcol pop, Σcol pop·core, Σhome pop·(1−core)]
    secgo = {'Colonial': 0, 'home': 0}   # 追記：goFlag≠0 の行（分離が起きた州）。NG の判定の線（事前登録 段 11）が読む
    for s in seeds:
        r = rows(os.path.join(d, f'secession_s{s}.tsv'))
        if r is None:
            missing.append(f'secession_s{s}'); continue
        for x in r:
            key = 'Colonial' if x['tier'] == 'Colonial' else 'home'
            sf, pr, inc = fl(x['suffrageFactorShare']), fl(x['pressureIndex']), fl(x['suffrageInclusionShare'])
            a = sec[key]; a[0] += 1; a[1] += sf; a[2] += pr; a[3] += inc
            if fl(x['goFlag']) not in (0.0,) and fl(x['goFlag']) == fl(x['goFlag']):
                secgo[key] += 1
            k = (s, int(x['quarter']), x['nation'])
            pop, mil, core = fl(x['popK']), fl(x['militancyMeanIndex']), fl(x['coreShareMeanShare'])
            t = thr[k]; t[2] = fl(x['totalPopK'])
            if key == 'Colonial':
                t[0] += pop * mil * core; t[3] += pop; t[4] += pop * core
                law = law_at.get(k)
                if law is not None:
                    tgt = raised if (law[0] >= 1 or law[1] >= 1) else flat
                    tgt[0] += 1; tgt[1] += pr
            else:
                t[1] += pop * mil * (1.0 - core); t[5] += pop * (1.0 - core)
    out['K_secession_go_Colonial'] = secgo['Colonial']
    out['K_secession_go_home'] = secgo['home']
    for key, a in sec.items():
        n = a[0] or 1
        out[f'C_sec_{key}_rows'] = a[0]
        out[f'C_sec_{key}_mean_1minusIncl'] = a[1] / n
        out[f'C_sec_{key}_mean_pressure'] = a[2] / n
        out[f'C_sec_{key}_mean_incl'] = a[3] / n
    out['E_colrows_raised'] = raised[0]
    out['E_colrows_raised_mean_pressure'] = raised[1] / raised[0] if raised[0] else float('nan')
    out['E_colrows_flat'] = flat[0]
    out['E_colrows_flat_mean_pressure'] = flat[1] / flat[0] if flat[0] else float('nan')
    # D・F：声の表
    dsum = [0, 0.0, 0.0, 0.0, 0.0]
    fcnt = defaultdict(int)
    fstg = defaultdict(int)   # (参政権の段, 項) -> 件数（追記：F の段ごとの内訳）
    col_nat = set(); mig_nat = set(); mig_first = {}   # (1861) 上げうる国×種（上界）と、移民の最初の四半期
    for s in seeds:
        r = rows(os.path.join(d, f'sf_s{s}.tsv'))
        if r is None:
            missing.append(f'sf_s{s}'); continue
        for x in r:
            va, vs, vc, vsc = fl(x['voteWeightAll']), fl(x['voteWeightScoped']), fl(x['colonialVoteWeight']), fl(x['voteWeightScopedColonialOnly'])
            dsum[0] += 1; dsum[1] += vc; dsum[2] += (vsc / va if va > 0 else 0); dsum[3] += (vs / va if va > 0 else 0)
            k = (s, int(x['quarter']), x['nation'])
            law = law_at.get(k)
            if law is None or law[2] < 1:
                continue   # 前提〈制限選挙以上〉を満たす国×四半期だけ
            t = thr.get(k)
            if t is None or not (t[2] > 0) or not (vs > 0):
                continue
            fcnt['n'] += 1
            sg = f'suffrage{int(law[2])}'
            # 植民地参政権 なし→自国民：加わる声＝植民地の声×植民地の中核度（人口の重み）・脅し＝Σ植民地 pop·mil·core÷総人口
            if law[0] == 0 and t[3] > 0:
                fcnt['col_n'] += 1
                lossc = vc * (t[4] / t[3]) / vs
                thc = t[0] / t[2]
                fcnt['col_thr_gt_loss'] += thc > lossc
                fcnt['col_any_excl'] += t[4] > 0
                fstg[(sg, 'col_n')] += 1; fstg[(sg, 'col_thr_gt_loss')] += thc > lossc
                # (1861) 2 回目の損：分母＝エンジンの声 SeatVoice の和（voteWeightScopedColonialOnly＝本国格は算入を掛けない）
                lossc2 = vc * (t[4] / t[3]) / vsc if vsc > 0 else 0.0
                fcnt['col_thr_gt_loss2'] += thc > lossc2
                fstg[(sg, 'col_thr_gt_loss2')] += thc > lossc2
                col_nat.add((s, x['nation']))
            if law[1] == 0 and t[5] > 0:
                # (1861) 2 回目の形：移民の損は 0＝trad と modern の好みは脅し（≥0）・大衆は加わる人の割合（>0）＝正味は正（大衆の力が 0 でなければ）
                fcnt['mig_noncore_n'] += 1; fcnt['mig_thr_pos'] += t[1] > 0
                fstg[(sg, 'mig_noncore_n')] += 1
                mig_nat.add((s, x['nation']))
                q0 = mig_first.get((s, x['nation']))
                if q0 is None or k[1] < q0:
                    mig_first[(s, x['nation'])] = k[1]
            if law[1] == 0:
                fcnt['mig_n'] += 1
                lossm = max(0.0, vsc - vs) / vs
                thm = t[1] / t[2]
                fcnt['mig_thr_gt_loss'] += thm > lossm
                fcnt['mig_any_excl'] += t[1] > 0
                fstg[(sg, 'mig_n')] += 1; fstg[(sg, 'mig_thr_gt_loss')] += thm > lossm
    out['D_sf_rows'] = dsum[0]
    out['D_sf_mean_colonialVoteWeight'] = dsum[1] / dsum[0] if dsum[0] else float('nan')
    out['D_sf_mean_scopedColOnly_over_all'] = dsum[2] / dsum[0] if dsum[0] else float('nan')
    out['D_sf_mean_scoped_over_all'] = dsum[3] / dsum[0] if dsum[0] else float('nan')
    for k in ('n', 'col_n', 'col_any_excl', 'col_thr_gt_loss', 'mig_n', 'mig_any_excl', 'mig_thr_gt_loss'):
        out[f'F_{k}'] = fcnt[k]
    out['F_by_suffrage'] = dict(sorted(fstg.items()))
    # (1861) 2 回目の形の予言の上界
    for k in ('col_thr_gt_loss2', 'mig_noncore_n', 'mig_thr_pos'):
        out[f'F2_{k}'] = fcnt[k]
    out['F2_col_nationseeds_censusplus_with_colony'] = len(col_nat)
    out['F2_mig_nationseeds_censusplus_with_home_noncore'] = len(mig_nat)
    fq = sorted(mig_first.values())
    out['F2_mig_first_quarter_median'] = fq[len(fq) // 2] if fq else float('nan')
    read_g(d, seeds, out, missing)
    out['missing'] = missing
    return out


LAWCOLS_SKIP = {'quarter', 'year', 'nationUid', 'nationIndex', 'nation', 'polityCode', 'blockadeRiskShare'} | set(AX)


def read_g(d, seeds, out, missing):
    """(1861) 段 G：記録の項（門にしない）。
    G1 2 法以外の軸の lawstep を書き手（writerCode）×向きで数える。
    G2 monlaw の 2 法以外の法の段の動き（四半期ごとの差）を向きで数える（目標の列・lawGateOpen の列は数えない）。
    G3 近代エリートの要求の上位 3 つの入れ替わり：要求の表は生に無い（grep 0）＝lawdir の近代エリートの好み prefModernIndex×向きの残りの可動域
       （上げ＝1−levelShare・下げ＝levelShare）で軸と向きを順位づけ、年末ごとの上位 3 つの組が前の年末と違った回数と、入れ替わった軸の数の和。
       lawdir は計器の国だけ（9 国）・反対の力は入らない（ComputeDemands の 1÷(1＋反対の力) を写さない）。
    G4 危機と蜂起：lawstep の writerCode 3（派閥の危機）と 2（蜂起の要求）の行（2 法を含む全軸）・dcont の factionRevoltsCum の各国の最後の値の和。
       陣営（近代エリート）で分ける列は生に無い（grep 0）＝全陣営の数。"""
    g1 = defaultdict(int)
    g4 = defaultdict(int)
    for s in seeds:
        r = rows(os.path.join(d, f'lawstep_s{s}.tsv'))
        if r is None:
            continue
        for x in r:
            w = x['writerCode']
            if w in ('2', '3'):
                g4[f'lawstep_writer{w}'] += 1
            if x['axis'] in AX:
                continue
            up = fl(x['toStage']) > fl(x['fromStage'])
            g1[(w, 'up' if up else 'down')] += 1
    out['G1_other_lawstep_total'] = sum(g1.values())
    out['G1_other_lawstep_by_writer_dir'] = dict(sorted(g1.items()))
    g2 = defaultdict(int)
    for s in seeds:
        r = rows(os.path.join(d, f'monlaw_s{s}.tsv'))
        if r is None:
            continue
        cols = [c for c in r[0].keys() if c not in LAWCOLS_SKIP and not c.startswith('lawGateOpen:') and not c.endswith('Target')] if r else []
        prev = {}
        for x in sorted(r, key=lambda z: int(z['quarter'])):
            n = x['nation']
            cur = [fl(x[c]) for c in cols]
            if n in prev:
                for a_, b_ in zip(prev[n], cur):
                    if b_ > a_:
                        g2['up'] += 1
                    elif b_ < a_:
                        g2['down'] += 1
            prev[n] = cur
    out['G2_monlaw_other_steps'] = dict(sorted(g2.items()))
    g3 = [0, 0, 0]   # [年末の組の比べ, 組が違った回数, 入れ替わった軸の数の和]
    for s in seeds:
        r = rows(os.path.join(d, f'lawdir_s{s}.tsv'))
        if r is None:
            missing.append(f'lawdir_s{s}'); continue
        by = defaultdict(list)   # (nation, quarter) -> [(score, axis, dir)]
        for x in r:
            pm, lv = fl(x['prefModernIndex']), fl(x['levelShare'])
            if not (pm == pm and lv == lv) or pm == 0:
                continue
            room = (1.0 - lv) if pm > 0 else lv
            sc = abs(pm) * room
            if sc > 0:
                by[(x['nation'], int(x['quarter']))].append((sc, x['axis'], pm > 0))
        prev = {}
        for (n, q) in sorted(by.keys(), key=lambda z: (z[0], z[1])):
            top = frozenset((ax, up) for _, ax, up in sorted(by[(n, q)], key=lambda z: (-z[0], z[1]))[:3])
            if n in prev:
                g3[0] += 1
                if top != prev[n]:
                    g3[1] += 1; g3[2] += len(top - prev[n])
            prev[n] = top
    out['G3_modern_top3_yearpairs_changed_swappedaxes'] = tuple(g3)
    for s in seeds:
        r = rows(os.path.join(d, f'dcont_s{s}.tsv'))
        if r is None:
            missing.append(f'dcont_s{s}'); continue
        last = {}
        for x in r:
            q = int(x['quarter'])
            if x['nation'] not in last or q >= last[x['nation']][0]:
                last[x['nation']] = (q, fl(x['factionRevoltsCum']))
        g4['dcont_factionRevoltsCum_end'] += sum(v for _, v in last.values() if v == v)
    out['G4_crisis_revolt'] = dict(sorted(g4.items()))


def main():
    a = sys.argv[1:]
    if not a:
        print(__doc__ or 'usage: read_su.py <base> [<arm>|-] [seed0] [n]'); return 2
    base = a[0]; arm = a[1] if len(a) > 1 and a[1] != '-' else None
    s0 = int(a[2]) if len(a) > 2 else 1; n = int(a[3]) if len(a) > 3 else 10
    seeds = list(range(s0, s0 + n))
    rb = read(base, seeds)
    ra = read(arm, seeds) if arm else None
    print(f'# read_su.py base={base} arm={arm or "-"} seeds={s0}..{s0 + n - 1}')
    for k in rb:
        if ra is None:
            print(f'{k}\t{rb[k]}')
        else:
            print(f'{k}\tbase={rb[k]}\tarm={ra[k]}')
    bad = rb['missing'] or (ra and ra['missing'])
    return 1 if bad else 0


if __name__ == '__main__':
    sys.exit(main())
