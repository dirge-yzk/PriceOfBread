#!/usr/bin/env python3
# (2174) c333lg 紙の台本：正統性へ書く出来事の一回の加算 7 行を組で消す線の止める線と記録の数。
# 使い方：python -I -X utf8 lg_paper.py <基線の生> <腕の生> [種の起点=1] [種の数=10]
#   合流は M（種 1〜10）と S11（種 11〜20 なら起点 11）にそのまま掛ける。
# 読む表（列は名で引く＝版の違いに強い）：
#   coupgate_s<k>.tsv  quarter・nation・route（3＝首都の蜂起・5＝政体の入れ替え〔Politics.cs の CoupRoute〕）
#   scalars_s<k>.tsv   quarter・nation・legitimacy（正統性の平均＝記録）
#   nation_s<k>.tsv    quarter・nation・sovereignDefaultCumulativeCount（不履行の四半期＝累計が増えた四半期）
# 止める線（事前登録 measurements/m2174_20261222_prereg_lg.txt の L1・L2）：
#   L1 首都の蜂起（route 3）の 10 種の和が基線の半分未満 → 止める
#   L2 政体の入れ替え（route 5）の 10 種の和が基線の半分未満 → 止める
# 記録：不履行の後 8 四半期（q+1〜q+8）の route 3・5 の数・正統性の平均（組の平均の差と両側 5% の幅）。
import sys, os, csv, math

def read(path):
    with open(path, 'r', encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        h = next(r)
        ix = {n: i for i, n in enumerate(h)}
        for row in r:
            yield ix, row

def seed_stats(d, k):
    st = {'r3': 0, 'r5': 0, 'leg_sum': 0.0, 'leg_n': 0, 'defaults': 0, 'post3': 0, 'post5': 0, 'coups': []}
    p = os.path.join(d, f'coupgate_s{k}.tsv')
    coups = []
    for ix, row in read(p):
        rt = row[ix['route']]
        if rt in ('3', '5'):
            q = int(row[ix['quarter']]); n = row[ix['nation']]
            coups.append((n, q, rt))
            st['r' + rt] += 1
    for ix, row in read(os.path.join(d, f'scalars_s{k}.tsv')):
        v = float(row[ix['legitimacy']])
        if math.isfinite(v):
            st['leg_sum'] += v; st['leg_n'] += 1
    last = {}
    dq = []
    for ix, row in read(os.path.join(d, f'nation_s{k}.tsv')):
        n = row[ix['nation']]; q = int(row[ix['quarter']])
        c = float(row[ix['sovereignDefaultCumulativeCount']])
        if n in last and c > last[n]:
            dq.append((n, q))
        last[n] = c
    st['defaults'] = len(dq)
    for n, q in dq:
        for cn, cq, rt in coups:
            if cn == n and q < cq <= q + 8:
                st['post' + rt] += 1
    return st

def group(d, s0, ns):
    return [seed_stats(d, k) for k in range(s0, s0 + ns)]

def mean_ci(a, b):
    # 組の平均の差（b−a）と両側 5% の幅（組の中の揺れから・対にしない＝統計の物差し 二）
    ma = sum(a) / len(a); mb = sum(b) / len(b)
    va = sum((x - ma) ** 2 for x in a) / (len(a) - 1); vb = sum((x - mb) ** 2 for x in b) / (len(b) - 1)
    se = math.sqrt(va / len(a) + vb / len(b))
    return mb - ma, 2.101 * se   # t(18, 0.975)≒2.101（10 種と 10 種）

def main():
    sys.stdout.reconfigure(newline='\n')   # measurements/ は LF
    base, arm = sys.argv[1], sys.argv[2]
    s0 = int(sys.argv[3]) if len(sys.argv) > 3 else 1
    ns = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    B, A = group(base, s0, ns), group(arm, s0, ns)
    print(f'# lg_paper 基線={base} 腕={arm} 種={s0}..{s0 + ns - 1}')
    print('seed\tb_r3\ta_r3\tb_r5\ta_r5\tb_def\ta_def\tb_post3\ta_post3\tb_post5\ta_post5\tb_leg\ta_leg')
    for i in range(ns):
        b, a = B[i], A[i]
        print(f"{s0 + i}\t{b['r3']}\t{a['r3']}\t{b['r5']}\t{a['r5']}\t{b['defaults']}\t{a['defaults']}\t{b['post3']}\t{a['post3']}\t{b['post5']}\t{a['post5']}\t{b['leg_sum'] / max(1, b['leg_n']):.4f}\t{a['leg_sum'] / max(1, a['leg_n']):.4f}")
    def tot(G, key): return sum(g[key] for g in G)
    br3, ar3, br5, ar5 = tot(B, 'r3'), tot(A, 'r3'), tot(B, 'r5'), tot(A, 'r5')
    l1 = ar3 < 0.5 * br3; l2 = ar5 < 0.5 * br5
    print(f'L1 首都の蜂起 基線 {br3} 腕 {ar3} 線 {0.5 * br3:g} → {"止める" if l1 else "通る"}')
    print(f'L2 政体の入れ替え 基線 {br5} 腕 {ar5} 線 {0.5 * br5:g} → {"止める" if l2 else "通る"}')
    bp = tot(B, 'post3') + tot(B, 'post5'); ap = tot(A, 'post3') + tot(A, 'post5')
    print(f'記録 不履行 基線 {tot(B, "defaults")} 腕 {tot(A, "defaults")}・不履行の後 8 四半期の政変（3＋5） 基線 {bp} 腕 {ap}' + ('（基線 0＝止める線に使わない）' if bp == 0 else ''))
    lb = [g['leg_sum'] / max(1, g['leg_n']) for g in B]; la = [g['leg_sum'] / max(1, g['leg_n']) for g in A]
    d, w = mean_ci(lb, la)
    print(f'記録 正統性の平均 基線 {sum(lb) / ns:.4f} 腕 {sum(la) / ns:.4f} 差 {d:+.4f} 両側 5% の幅 ±{w:.4f}（最小の変化の行）')
    d3, w3 = mean_ci([g['r3'] + g['r5'] for g in B], [g['r3'] + g['r5'] for g in A])
    print(f'記録 政変（3＋5）の種ごとの平均の差 {d3:+.2f} 幅 ±{w3:.2f}（総数の変化は止める理由にしない・A113）')
    print('判定 ' + ('止める' if (l1 or l2) else '止める線に当たらない'))

if __name__ == '__main__':
    main()
