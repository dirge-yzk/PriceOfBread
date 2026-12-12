# -*- coding: utf-8 -*-
"""(1810) c241js 紙：今の株式会社の比（sw の形＝国の席の値打ち÷国の年の所得）と候補 A・B・C の時系列を生から近似で数える（エンジンの関数を呼ばない）。
使い方: python -I -X utf8 paper_sw_ratio.py <生> <種の起点> <種の数> [k の値＝開幕に株式会社を持つ国が無い生（n1 など）で渡す]
近似：席の値打ち∝Σ州 scaleSum×bundleCostMean（fslot_s）・民間の席∝Σ(scaleSum−min(builtScaleSum,scaleSum))×bundleCostMean・
年の所得＝12×Σ層 earnedPerMonth の正（class_s の q 行）・資本家の持ち金と人数＝class_s の〈資本家〉。
比例の定数 k（席 1 つの束の数×(1＋工賃の率)÷1）は、開幕の四半期の disc_s の株式会社の needTerm（Saturate の逆＝s=0.5·t/(70−t)）と
同じ四半期の生の比で、開幕に株式会社を持つ国ごとに k=s÷生の比 を出し、その中央を使う（k の国ごとの散らばりも書く）。
"""
import csv, os, sys, statistics as st, collections

csv.field_size_limit(1 << 30)
Q = {0: 1783, 4: 1784, 68: 1800, 188: 1830, 268: 1850, 348: 1870, 468: 1900}


def load(d, s):
    sv = collections.defaultdict(float); pv = collections.defaultdict(float); seats = collections.defaultdict(float)
    with open(os.path.join(d, f'fslot_s{s}.tsv'), encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
        for r in rd:
            q = int(r[ix['quarter']])
            if q not in Q:
                continue
            a = float(r[ix['scaleSum']]); b = float(r[ix['builtScaleSum']]); bc = float(r[ix['bundleCostMean']])
            if not (bc == bc) or not a > 0:
                continue
            k = (r[ix['nation']], q); sv[k] += a * bc; pv[k] += (a - min(a, b)) * bc; seats[k] += a
    earn = collections.defaultdict(float); cap = {}; capn = {}
    with open(os.path.join(d, f'class_s{s}.tsv'), encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t'); next(rd)
        for r in rd:
            if not r[0].startswith('q'):
                continue
            q = int(r[0][1:])
            if q not in Q:
                continue
            k = (r[1], q)
            e = float(r[8]) if r[8] != 'nan' else 0.0
            if e > 0:
                earn[k] += e
            if r[4] == '資本家':
                cap[k] = float(r[6]); capn[k] = float(r[5])
    js0 = {}
    p = os.path.join(d, f'disc_s{s}.tsv')
    with open(p, encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
        for r in rd:
            if r[ix['kind']] == 'E' and r[ix['row']] == '株式会社' and r[ix['quarter']] == '0':
                t = float(r[ix['needTerm']]); js0[r[ix['nation']]] = 0.5 * t / (70.0 - t)
    return sv, pv, seats, earn, cap, capn, js0


def main():
    d, sb, n = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    ks = []; rows = collections.defaultdict(lambda: collections.defaultdict(list))
    data = []
    for s in range(sb, sb + n):
        if not os.path.exists(os.path.join(d, f'fslot_s{s}.tsv')):
            continue
        L = load(d, s); data.append(L)
        sv, pv, seats, earn, cap, capn, js0 = L
        for nat, sj in js0.items():
            k = (nat, 0)
            if earn.get(k, 0) > 0 and sv.get(k, 0) > 0:
                ks.append(sj / (sv[k] / (12 * earn[k])))
    if len(sys.argv) > 4:
        ks = [float(sys.argv[4])]
    if not ks:
        print('k を出せない'); return
    K = st.median(ks)
    print(f'# k の中央 {K:.4g}（国×種 {len(ks)}・最小 {min(ks):.4g}・最大 {max(ks):.4g}）')
    for sv, pv, seats, earn, cap, capn, js0 in data:
        for (nat, q), v in sv.items():
            e = earn.get((nat, q), 0); c = cap.get((nat, q), 0); cn = capn.get((nat, q), 0)
            if e > 0:
                rows['now_A'][q].append(K * v / (12 * e))
                rows['B_priv'][q].append(K * pv[(nat, q)] / (12 * e))
            if c > 0 and cn > 0 and seats[(nat, q)] > 0:
                rows['C_P_per_capWealthPerHead'][q].append((K * v / seats[(nat, q)]) / (c / cn))
            if c > 0:
                rows['D_SV_per_capSav'][q].append(K * v / c)
                rows['E_privSV_per_capSav'][q].append(K * pv[(nat, q)] / c)
    print('形\t年\t国×種\t中央\t下10%\t上10%\t0.5以上の割合')
    for name, byq in rows.items():
        for q, y in Q.items():
            v = sorted(byq.get(q, []))
            if not v:
                continue
            print(f'{name}\t{y}\t{len(v)}\t{st.median(v):.3g}\t{v[int(0.1 * (len(v) - 1))]:.3g}\t{v[int(0.9 * (len(v) - 1))]:.3g}\t{sum(1 for t in v if t >= 0.5) / len(v):.2f}')


if __name__ == '__main__':
    main()
