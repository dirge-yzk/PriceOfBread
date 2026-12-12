# -*- coding: utf-8 -*-
"""(1814) c242js 紙：株式会社の必要性の比の候補 F・Fc・H の時系列と錠の環の数え（エンジンの関数を呼ばない・生の表だけを読む）。
使い方: python -I -X utf8 paper_f.py <生> <種の起点> <種の数> [k]
  k＝席 1 つの束の数×(1＋工賃の率)（既定 11.5＝(1810) の紙で開幕の needTerm から解いた中央）。
F  ＝席 1 つの値段 P÷資本家の 1 人あたりの持ち金。P＝k×Σ州×財 scaleSum×bundleCostMean÷Σ scaleSum（国の席で重みを付けた州の束の費用・fslot_s）。
     持ち金と人数＝class_s の q 行の〈資本家〉（savingsStock・sizeK）。
Fc ＝資本家の人数で重みを付けた席 1 つの値段÷資本家の 1 人あたりの持ち金＝k×Σ州 N_r×bc_r÷Σ州 S_r（cpop_s の州×層・bc_r は fslot_s の州の値）。
H  ＝一つの作り手（州×財の行）の民間の席の値打ち〔k×(scaleSum−min(built,scaleSum))×bc〕の国の中の中央と最大÷資本家の 1 人あたりの持ち金。
錠の環（②）：disc_s の株式会社の最初の年（開幕の四半期を除く E 行）が 1830 年より後の国×種だけで、F が 1784→1830 年に下がるか。
"""
import csv, os, sys, statistics as st, collections

csv.field_size_limit(1 << 30)
Q = {3: 1783, 7: 1784, 71: 1800, 111: 1810, 151: 1820, 191: 1830, 271: 1850, 351: 1870, 471: 1900, 551: 1920}   # 年末の四半期（class_s の資本家の行が全ての国にある四半期）


def load(d, s, K):
    sab = collections.defaultdict(float); sa = collections.defaultdict(float); bcr = {}
    hrow = collections.defaultdict(list)
    with open(os.path.join(d, f'fslot_s{s}.tsv'), encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
        for r in rd:
            q = int(r[ix['quarter']])
            if q not in Q:
                continue
            a = float(r[ix['scaleSum']]); b = float(r[ix['builtScaleSum']]); bc = float(r[ix['bundleCostMean']])
            if not (bc == bc):
                continue
            bcr[(r[ix['nation']], r[ix['region']], q)] = bc
            if not a > 0:
                continue
            k = (r[ix['nation']], q); sab[k] += a * bc; sa[k] += a
            pv = a - min(a, b)
            if pv > 0:
                hrow[k].append(K * pv * bc)
    cap = {}; capn = {}
    with open(os.path.join(d, f'class_s{s}.tsv'), encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t'); next(rd)
        for r in rd:
            if not r[0].startswith('q'):
                continue
            q = int(r[0][1:])
            if q in Q and r[4] == '資本家':
                cap[(r[1], q)] = float(r[6]); capn[(r[1], q)] = float(r[5])
    fcn = collections.defaultdict(float); fcs = collections.defaultdict(float)
    p = os.path.join(d, f'cpop_s{s}.tsv')
    if os.path.exists(p):
        with open(p, encoding='utf-8', newline='') as f:
            rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
            for r in rd:
                if r[ix['className']] != '資本家':
                    continue
                q = int(r[ix['quarter']])
                if q not in Q:
                    continue
                bc = bcr.get((r[ix['nation']], r[ix['region']], q))
                n = float(r[ix['popK']]); sv = float(r[ix['savings']])
                if bc is None or not n > 0:
                    continue
                k = (r[ix['nation']], q); fcn[k] += n * K * bc
                if sv > 0:
                    fcs[k] += sv
    first = {}
    with open(os.path.join(d, f'disc_s{s}.tsv'), encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
        for r in rd:
            if r[ix['kind']] == 'E' and r[ix['row']] == '株式会社':
                first[r[ix['nation']]] = 0 if r[ix['quarter']] == '0' else int(r[ix['year']])
    return sab, sa, hrow, cap, capn, fcn, fcs, first


def main():
    d, sb, n = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    K = float(sys.argv[4]) if len(sys.argv) > 4 else 11.5
    rows = collections.defaultdict(lambda: collections.defaultdict(list))
    lock = collections.Counter(); late = 0
    print(f'# k={K}・生 {d}・種 {sb}〜{sb + n - 1}')
    for s in range(sb, sb + n):
        if not os.path.exists(os.path.join(d, f'fslot_s{s}.tsv')):
            continue
        sab, sa, hrow, cap, capn, fcn, fcs, first = load(d, s, K)
        F = {}
        for k, v in sab.items():
            c = cap.get(k, 0); cn = capn.get(k, 0)
            if sa[k] > 0 and c > 0 and cn > 0:
                a = c / cn
                F[k] = K * v / sa[k] / a
                rows['F'][k[1]].append(F[k]); rows['P_seat'][k[1]].append(K * v / sa[k]); rows['a_capPerHead'][k[1]].append(a)
                if k[0] == 'イギリス':
                    rows['F_英'][k[1]].append(F[k])
                if hrow.get(k):
                    rows['H_med'][k[1]].append(st.median(hrow[k]) / a); rows['H_max'][k[1]].append(max(hrow[k]) / a)
        for k, v in fcn.items():
            if fcs.get(k, 0) > 0:
                rows['Fc'][k[1]].append(v / fcs[k])
        nats = {k[0] for k in F}
        for nat in nats:
            f0, f1, f2 = F.get((nat, 7)), F.get((nat, 71)), F.get((nat, 191))
            if None in (f0, f1, f2):
                continue
            fy = first.get(nat)
            grp = 'late' if fy is not None and fy > 1830 else 'never' if fy is None else 'early'
            lock[(grp, 'n')] += 1
            lock[(grp, 'down1830')] += f2 < f0
            lock[(grp, 'mono_down')] += f0 > f1 > f2
            lock[(grp, 'up1830')] += f2 > f0
            rows[f'Fgrp_{grp}'][7].append(f0); rows[f'Fgrp_{grp}'][71].append(f1); rows[f'Fgrp_{grp}'][191].append(f2)
    print('形\t年\t国×種\t中央\t下10%\t上10%\t0.5以上の割合')
    for name, byq in rows.items():
        for q, y in Q.items():
            v = sorted(byq.get(q, []))
            if not v:
                continue
            print(f'{name}\t{y}\t{len(v)}\t{st.median(v):.3g}\t{v[int(0.1 * (len(v) - 1))]:.3g}\t{v[int(0.9 * (len(v) - 1))]:.3g}\t{sum(1 for t in v if t >= 0.5) / len(v):.2f}')
    print('錠の環（F が 1784→1830 年・最初の年の群ごと：late＝1830 年より後・early＝1830 年まで〔開幕を含む〕・never＝入らない）')
    for g in ('late', 'early', 'never'):
        print(f'lock\t{g}\tn={lock[(g, "n")]}\t1830<1784={lock[(g, "down1830")]}\t単調に下がる={lock[(g, "mono_down")]}\t1830>1784={lock[(g, "up1830")]}')


if __name__ == '__main__':
    main()
