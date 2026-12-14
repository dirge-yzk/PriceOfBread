# -*- coding: utf-8 -*-
"""(1877) c259cs 植民地参政権の往復の読み手（記録と門 (A) の台本）。
使い方: python -I -X utf8 read_cs.py <基線の生> <腕の生> <種の起点> [種の数=10]
  例 M  : read_cs.py D:/PoB_work/keep_1876/base_ins <M の生> 1
  例 S11: read_cs.py E:/PoB_work/keep_1876/a11 <S11 の生> 11
読む表: lawstep_s*（法の段の変化）・lawdir_s*（法の段の標本）・secession_s*（州の分離の圧）・nation_s*（政体の番号）。
エンジンの関数は呼ばない（表の行だけを数える）。
(A) 全面→自国民のみ に下げた後、同じ国（uid）の植民地参政権の次の動きが ちょうど 1 四半期後だった件数（向きを問わない＝next_any_1q・A[3]）。
    門は M の next_any_1q ×2 ＜ 基線の next_any_1q（基線 M 1,065）。表の A_up1（1 四半期後に 自国民のみ→全面＝基線 882）は記録で門ではない。
(H) 読めることの条件（事前登録の追記 1・腕の前の反証の高）：lawdir の標本で植民地参政権が 自国民のみ以上（levelShare≥0.5）の国×四半期の数。
    腕の (H) が基線の半分未満なら〈法が上がらなくなって往復が消えた〉形＝GATE_A は FAIL（輪を断ったのでなく法を殺した形を通さない）。
(B) 同じ国×種×法で、施行の道（writerCode 1）の段の変化の向きが前の変化と逆だった回数（そのうち 1 四半期で逆へ動いた回数）。
"""
import csv, os, sys
from collections import defaultdict

csv.field_size_limit(10**9)


def rows(path):
    if not os.path.exists(path):
        return None
    with open(path, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        head = next(r, None)
        if head is None:
            return []
        ix = {h: i for i, h in enumerate(head)}
        out = []
        for row in r:
            if len(row) < len(head):
                continue
            out.append({h: row[i] for h, i in ix.items()})
        return out


def fnum(s):
    try:
        return float(s)
    except ValueError:
        return float('nan')


def read_dir(d, s0, n):
    res = {}
    seeds_seen = 0
    A_down = A_has_next = A_next1 = A_up1 = 0
    steps = defaultdict(int)
    rev = defaultdict(int)
    rev1 = defaultdict(int)
    mig_steps = 0
    end_ne0 = 0
    sec_go = 0
    col_mil_num = col_mil_den = 0.0
    near_rev = near_rev_n = 0
    near_base = near_base_n = 0
    held = held_n = 0
    hm = hm_up = 0
    for s in range(s0, s0 + n):
        ls = rows(os.path.join(d, f'lawstep_s{s}.tsv'))
        if ls is None:
            continue
        seeds_seen += 1
        by = defaultdict(list)   # (uid, axis) -> [(q, from, to, writer, name)]
        for r in ls:
            by[(r['nationUid'], r['axis'])].append((int(r['quarter']), int(r['fromStage']), int(r['toStage']), r['writerCode'], r['nation']))
        sufq = defaultdict(set)   # name -> quarters with a Suffrage step (any writer)
        for (uid, ax), lst in by.items():
            if ax == 'Suffrage':
                for q, *_rest in lst:
                    sufq[lst[0][4]].add(q)
        colrev_q = []   # (name, q) of colonial reversals
        colup_q = defaultdict(set)   # name -> quarters of a ColonialSuffrage up step (writer 1)
        for (uid, ax), lst in by.items():
            if ax == 'ColonialSuffrage':
                for t in lst:
                    if t[3] == '1' and t[2] > t[1]:
                        colup_q[t[4]].add(t[0])
        for (uid, ax), lst in by.items():
            w1 = [t for t in lst if t[3] == '1']
            if ax == 'MigrantNativeSuffrage':
                mig_steps += len(w1)
            prev = None
            for t in w1:
                d_ = 1 if t[2] > t[1] else -1
                steps[ax] += 1
                if prev is not None and d_ != prev[0]:
                    rev[ax] += 1
                    if t[0] - prev[1] == 1:
                        rev1[ax] += 1
                    if ax == 'ColonialSuffrage':
                        colrev_q.append((t[4], t[0]))
                prev = (d_, t[0])
            if ax == 'ColonialSuffrage':
                for i, t in enumerate(w1):
                    if t[1] == 2 and t[2] == 1:
                        A_down += 1
                        if i + 1 < len(w1):
                            A_has_next += 1
                            nx = w1[i + 1]
                            if nx[0] - t[0] == 1:
                                A_next1 += 1
                                if nx[1] == 1 and nx[2] == 2:
                                    A_up1 += 1
        # 政体の変化
        polq = defaultdict(set)
        nq = defaultdict(set)
        nt = rows(os.path.join(d, f'nation_s{s}.tsv')) or []
        last = {}
        for r in nt:
            nm = r['nation']; q = int(r['quarter'])
            nq[nm].add(q)
            pc = r.get('polityCode', '')
            if nm in last and last[nm] != pc:
                polq[nm].add(q)
            last[nm] = pc
        # 植民地格の中核の割合（国×四半期の人口加重）と闘争度・分離の出来事
        sec = rows(os.path.join(d, f'secession_s{s}.tsv')) or []
        core = defaultdict(lambda: [0.0, 0.0])
        cmil = defaultdict(lambda: [0.0, 0.0])
        for r in sec:
            if r.get('goFlag', '0') not in ('0', ''):
                sec_go += 1
            if r['tier'] == 'Colonial':
                pk = fnum(r['popK']); m = fnum(r['militancyMeanIndex']); cs = fnum(r['coreShareMeanShare'])
                if pk == pk and m == m:
                    col_mil_num += pk * m; col_mil_den += pk
                    cm = cmil[(r['nation'], int(r['quarter']))]; cm[0] += pk * m; cm[1] += pk
                if pk == pk and cs == cs:
                    c = core[(r['nation'], int(r['quarter']))]; c[0] += pk * cs; c[1] += pk
        # 記録（反証の中）：植民地格の州の闘争度（人口加重）が 0.5 以上の国×四半期と、その後 4 四半期以内に植民地参政権が上がった割合
        for (nm, q), v in cmil.items():
            if v[1] > 0 and v[0] / v[1] >= 0.5:
                hm += 1
                hm_up += any((q + k) in colup_q.get(nm, ()) for k in range(0, 5))
        coreq = defaultdict(set)
        coreval = {k: v[0] / v[1] for k, v in core.items() if v[1] > 0}
        for (nm, q), v in coreval.items():
            p4 = coreval.get((nm, q - 4))
            if p4 is not None and abs(v - p4) > 0.02:
                coreq[nm].add(q)

        def near(nm, q):
            for qq in range(q - 4, q + 5):
                if qq in sufq.get(nm, ()) or qq in polq.get(nm, ()) or qq in coreq.get(nm, ()):
                    return True
            return False
        for nm, q in colrev_q:
            near_rev_n += 1
            near_rev += near(nm, q)
        colnames = {t[4] for (uid, ax), lst in by.items() if ax == 'ColonialSuffrage' for t in lst}
        for nm in colnames:
            for q in nq.get(nm, ()):
                near_base_n += 1
                near_base += near(nm, q)
        # 終わりの標本の四半期に植民地参政権が なし でない国
        ld = rows(os.path.join(d, f'lawdir_s{s}.tsv')) or []
        lq = max((int(r['quarter']) for r in ld), default=-1)
        for r in ld:
            if r['axis'] == 'ColonialSuffrage':
                held_n += 1
                held += fnum(r['levelShare']) >= 0.5
        end_ne0 += sum(1 for r in ld if int(r['quarter']) == lq and r['axis'] == 'ColonialSuffrage' and fnum(r['levelShare']) > 0)
    res['seeds'] = seeds_seen
    res['A'] = (A_up1, A_has_next, A_down, A_next1)
    res['B'] = (rev['ColonialSuffrage'], steps['ColonialSuffrage'], rev1['ColonialSuffrage'])
    res['mig_steps'] = mig_steps
    res['end_ne0'] = end_ne0
    res['sec_go'] = sec_go
    res['col_mil'] = col_mil_num / col_mil_den if col_mil_den > 0 else float('nan')
    res['other'] = {ax: (rev[ax], steps[ax], rev1[ax]) for ax in ('Censorship', 'LaborUnion')}
    res['near'] = (near_rev, near_rev_n, near_base, near_base_n)
    res['held'] = (held, held_n)
    res['hm'] = (hm_up, hm)
    return res


def show(tag, r):
    k = max(r['seeds'], 1)
    a = r['A']; b = r['B']; nr = r['near']
    print(f'{tag}\tseeds\t{r["seeds"]}')
    print(f'{tag}\tA_up1_after_full_to_own\t{a[0]}\tof_with_next\t{a[1]}\tdowns\t{a[2]}\tnext_any_1q\t{a[3]}')
    print(f'{tag}\tB_col_reversals\t{b[0]}\tof_steps\t{b[1]}\treversals_1q\t{b[2]}')
    print(f'{tag}\tend_nations_col_ne0_per_seed\t{r["end_ne0"] / k:.2f}\ttotal\t{r["end_ne0"]}')
    print(f'{tag}\tsecession_go_rows_per_seed\t{r["sec_go"] / k:.2f}')
    print(f'{tag}\tcolonial_militancy_mean_popweighted\t{r["col_mil"]:.6f}')
    print(f'{tag}\tmigrant_native_steps\t{r["mig_steps"]}')
    for ax, (rv, st, r1) in r['other'].items():
        print(f'{tag}\tother_{ax}_reversals\t{rv}\tof_steps\t{st}\treversals_1q\t{r1}')
    fr = nr[0] / nr[1] if nr[1] else float('nan'); fb = nr[2] / nr[3] if nr[3] else float('nan')
    h = r['held']
    print(f'{tag}\tH_col_held_own_or_full_nation_quarters\t{h[0]}\tof_sampled\t{h[1]}')
    print(f'{tag}\thigh_col_mil_nation_quarters_up_within_4q\t{r["hm"][0]}\tof\t{r["hm"][1]}')
    print(f'{tag}\tA_next_any_1q_per_down\t{a[3] / a[2] if a[2] else float("nan"):.3f}')
    print(f'{tag}\tcol_reversal_near_suffrage_polity_core_4q\t{nr[0]}/{nr[1]}\t{fr:.3f}\tbase_rate_nation_quarters\t{nr[2]}/{nr[3]}\t{fb:.3f}')


def main():
    sys.stdout.reconfigure(newline='\n')   # measurements/ は LF
    base, arm, s0 = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    rb = read_dir(base, s0, n)
    show('base', rb)
    if os.path.abspath(arm) != os.path.abspath(base):
        ra = read_dir(arm, s0, n)
        show('arm', ra)
    else:
        ra = rb
    if rb['seeds'] != n or ra['seeds'] != n:
        print(f'GATE_A\tUNREADABLE\tseeds base {rb["seeds"]} arm {ra["seeds"]} (want {n})')
        return
    # 門の数：全面→自国民のみ の後、次の動きが 1 四半期後（向きを問わない）＝ r347 の 1,065
    ab, aa = rb['A'][3], ra['A'][3]
    hb, ha = rb['held'][0], ra['held'][0]
    ok_a = aa * 2 < ab
    ok_h = ha * 2 >= hb
    ok = ok_a and ok_h
    print(f'GATE_A\t{"PASS" if ok else "FAIL"}\tarm {aa}\tbase {ab}\tline arm*2<base (next_any_1q)\theld arm {ha}\tbase {hb}\tline arm*2>=base\tA {"ok" if ok_a else "ng"}\tH {"ok" if ok_h else "ng"}')


if __name__ == '__main__':
    main()
