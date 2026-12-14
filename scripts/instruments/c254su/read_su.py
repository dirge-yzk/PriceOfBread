# (1857) c254su 参政権の範囲の 2 法（植民地参政権・移民原住民参政権）の紙の台本と合流の読み手。
# 使い方: python -I -X utf8 read_su.py <基線の生> [<腕の生>] [種の起点 1|11] [種の数 10]
#   生＝計器つきの帯の ins（lawstep_s*.tsv・monlaw_s*.tsv・secession_s*.tsv・sf_s*.tsv）。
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
    out['B_end_nations'] = end_n
    out['B_end_col_ne0'] = end_col
    out['B_end_mig_ne0'] = end_mig
    out['B_share_census_plus'] = cen_q / nat_q if nat_q else float('nan')
    out['B_share_col_ne0'] = col_q / nat_q if nat_q else float('nan')
    out['B_share_mig_ne0'] = mig_q / nat_q if nat_q else float('nan')
    # C・E・F：分離の圧の表
    sec = {'Colonial': [0, 0.0, 0.0, 0.0], 'home': [0, 0.0, 0.0, 0.0]}  # 行・Σ(1−incl)・Σpressure・Σincl
    raised = [0, 0.0]; flat = [0, 0.0]   # 植民地格の州の行で、その四半期に 2 法のどちらかが ≥1 の国／どちらも 0 の国：行数・Σpressure
    thr = defaultdict(lambda: [0.0, 0.0, 0.0, 0.0, 0.0])  # (s,q,n) -> [Σcol pop·mil·core, Σhome pop·mil·(1−core), totalPopK, Σcol pop, Σcol pop·core]
    for s in seeds:
        r = rows(os.path.join(d, f'secession_s{s}.tsv'))
        if r is None:
            missing.append(f'secession_s{s}'); continue
        for x in r:
            key = 'Colonial' if x['tier'] == 'Colonial' else 'home'
            sf, pr, inc = fl(x['suffrageFactorShare']), fl(x['pressureIndex']), fl(x['suffrageInclusionShare'])
            a = sec[key]; a[0] += 1; a[1] += sf; a[2] += pr; a[3] += inc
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
                t[1] += pop * mil * (1.0 - core)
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
    out['missing'] = missing
    return out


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
