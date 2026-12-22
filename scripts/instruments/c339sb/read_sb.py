"""(2203) c339sb 国営の工事の記録の読み手（門ではない・世界の数の記録だけ）。
使い方：python -I -X utf8 read_sb.py <生の夾> <出力> [種の始め 種の終わり] [束の参照の費用]
読む表：aib_s・nation_s・fiscal_s・fslot_s・nationgood_s（10 年ごとの断面）。束の参照の費用の既定 3.8279363 は基線 m2202 の木の BundleRef（建造物 2.3969×1.327＋機械 0.15×4.315）。aib_s の列 pendAffordLowCount（前の基線）と buildingSlowCount（この線の後）はどちらか在る方を読む。
進みの率（割り振り）＝fslot_s の束の費用（州×年・工賃 0.67 込み）÷(束の参照の費用×1.67) を半減点 2.5・急さ 4 の式へ入れた値。aib_s の工事中の数を、その年の国営の席（無い国の年は席の全部、それも無ければ等分）で州へ割り振る。
前の基線と比べる工事の数は〈工事中＋床で待つ数〉（この線の後は床が無い＝工事中だけ）。建った量は件数でなく〈国営の席〉と〈国営の席の不足〉（fslot_s の builtScaleSum と stateSeatGap）で読む。"""
import sys, os
from collections import defaultdict
D, OUT = sys.argv[1:3]; S0, S1 = (int(sys.argv[3]), int(sys.argv[4])) if len(sys.argv) > 4 else (1, 10); REF = float(sys.argv[5]) if len(sys.argv) > 5 else 3.8279363
ERA = [(1783, 1819), (1820, 1849), (1850, 1879), (1880, 1913), (1914, 1950)]
def era(y): return next(i for i, (a, b) in enumerate(ERA) if y <= b)
def fl(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if v == v and abs(v) != float('inf') else 0.0
def rows(t, s, cols, opt=()):
    if not os.path.exists(os.path.join(D, f'{t}_s{s}.tsv')): print('表が無い', t, s); return   # 表を選んだ短い走り
    with open(os.path.join(D, f'{t}_s{s}.tsv'), encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(c) for c in cols] + [h.index(c) if c in h else -1 for c in opt]
        for l in f:
            v = l.rstrip('\r\n').split('\t'); yield [v[i] if 0 <= i < len(v) else '' for i in ix]
K = ['enter', 'room', 'pick', 'skip', 'bld', 'slow', 'low', 'a_n', 'a_sum', 'a_low', 'done', 'stt', 'pay', 'payn', 'debt', 'gdp', 'cb', 'ct', 'outl', 'pb', 'pm', 'pn', 'seat', 'gap']
acc = defaultdict(lambda: defaultdict(float)); byseed = defaultdict(lambda: defaultdict(float)); newcol = False
def add(s, n, y, k, v):
    e = era(y)
    for key in ((n, e), (n, 9), ('全て', e), ('全て', 9)): acc[key][k] += v
    byseed[s][k] += v
for s in range(S0, S1 + 1):
    w = defaultdict(list)
    for y, n, bc, bs, ss, sg in rows('fslot', s, ['year', 'nation', 'bundleCostMean', 'builtScaleSum', 'scaleSum', 'stateSeatGap']):
        add(s, n, int(y), 'seat', fl(bs)); add(s, n, int(y), 'gap', fl(sg))
        x = fl(bc) / (REF * 1.67)
        if x > 0: add(s, n, int(y), 'xb', x); add(s, n, int(y), 'xn', 1)
        if x > 0: w[(int(y), n)].append((1 / (1 + (x / 2.5) ** 4), fl(bs), fl(ss)))
    av = {}
    for k, L in w.items():
        W = [a[1] for a in L] if sum(a[1] for a in L) > 0 else [a[2] for a in L] if sum(a[2] for a in L) > 0 else [1.0] * len(L)
        t = sum(W); av[k] = (sum(a[0] * z for a, z in zip(L, W)) / t, sum(z for a, z in zip(L, W) if a[0] < 0.15) / t)
    for y, n, c, rf, rr, st, sk, bld, out, old, new in rows('aib', s, ['year', 'nation', 'calls', 'returnFundingCount', 'returnRoomCount', 'startedCount', 'skipRoomCount', 'stateProdBuildingCount', 'buildingOutlayPerMonth'], ['pendAffordLowCount', 'buildingSlowCount']):
        y = int(y); b = fl(bld)
        for k, v in (('enter', fl(c) - fl(rf)), ('room', fl(rr)), ('pick', fl(st)), ('skip', fl(sk)), ('bld', b), ('low', fl(old)), ('slow', fl(new)), ('outl', fl(out))): add(s, n, y, k, v)
        newcol |= new != ''
        if (y, n) in av and b > 0:
            a, lo = av[(y, n)]; add(s, n, y, 'a_n', b); add(s, n, y, 'a_sum', a * b); add(s, n, y, 'a_low', lo * b)
    for y, n, st, dn, pr, db, g in rows('nation', s, ['year', 'nation', 'stateFacilityStartedCount', 'stateFacilityCompletedCount', 'payRateMeanShare', 'govDebtStock', 'nominalGdpPerYear']):
        y = int(y)
        for k, v in (('stt', fl(st)), ('done', fl(dn)), ('debt', fl(db)), ('gdp', fl(g))): add(s, n, y, k, v)
        if pr not in ('', 'nan'): add(s, n, y, 'pay', fl(pr)); add(s, n, y, 'payn', 1)
    for y, n, cb, ct in rows('fiscal', s, ['year', 'nation', 'claimStateConstructionPerMonth', 'claimTotalPerMonth']):
        add(s, n, int(y), 'cb', fl(cb)); add(s, n, int(y), 'ct', fl(ct))
    for y, n, g, p in rows('nationgood', s, ['year', 'nation', 'good', 'priceMeanGold']):
        if g == '建造物' and fl(p) > 0: add(s, n, int(y), 'pb', fl(p)); add(s, n, int(y), 'pn', 1)
        elif g == '機械' and fl(p) > 0: add(s, n, int(y), 'pm', fl(p)); add(s, n, int(y), 'pmn', 1)
def r(a, b): return a / b if b else float('nan')
H = ['母集合', '時代', '着工', '工事中（四半期の断面の和）', '完成', '床で待つ数', '待ち÷工事中', '進みの率の平均（割り振り）', '0.15 未満（割り振り）', '0.15 未満（計器の列）', '上の端＝(割り振りの数＋待ち)÷(工事中＋待ち)', '出費が枠を超えた四半期', '枠で飛ばした数', '支払い率', '国債÷年の名目GDP', '請求に占める工賃', '束の費用÷参照（州と年の平均）', '建造物の値段（金建て）', '機械の値段（金建て）', '工事中＋床で待つ数', '国営の席（州×年の和・千席）', '国営の席の不足（州×年の和・千席）', '不足÷(席＋不足)']
def line(lab, e, a):
    f = lambda v: 'nan' if v != v else f'{v:.4g}' if abs(v) < 1 else f'{v:,.3f}' if abs(v) < 100 else f'{v:,.0f}'
    return '\t'.join([lab, e, f(a['stt']), f(a['bld']), f(a['done']), 'なし' if newcol else f(a['low']), 'なし' if newcol else f(r(a['low'], a['bld'])), f(r(a['a_sum'], a['a_n'])), f(r(a['a_low'], a['a_n'])), f(r(a['slow'], a['bld'])) if newcol else 'なし',
        'なし' if newcol else f(r(a['a_low'] + a['low'], a['a_n'] + a['low'])), f(r(a['room'], a['enter'])), f(a['skip']), f(r(a['pay'], a['payn'])), f(r(a['debt'], a['gdp'])), f(r(a['cb'], a['ct'])), f(r(a['xb'], a['xn'])), f(r(a['pb'], a['pn'])), f(r(a['pm'], a['pmn'])), f(a['bld'] + a['low']), f(a['seat'] / 1000), f(a['gap'] / 1000), f(r(a['gap'], a['seat'] + a['gap']))])
EN = [f'{a}〜{b}' for a, b in ERA]
with open(OUT, 'w', encoding='utf-8', newline='\n') as o:
    o.write(f'# read_sb.py {D} 種 {S0}〜{S1}・束の参照の費用 {REF}\n' + '\t'.join(H) + '\n')
    for i in range(5): o.write(line('全ての国', EN[i], acc[('全て', i)]) + '\n')
    o.write(line('全ての国', '全期間', acc[('全て', 9)]) + '\n\n## 国ごと（全期間・工事中の多い順）\n')
    N = sorted({k[0] for k in acc if k[0] != '全て' and k[1] == 9}, key=lambda n: (-acc[(n, 9)]['bld'], n))
    for n in N: o.write(line(n, '全期間', acc[(n, 9)]) + '\n')
    o.write('\n## 国ごと（1783〜1819）\n')
    for n in N:
        if acc[(n, 0)]['bld'] + acc[(n, 0)]['low'] > 0: o.write(line(n, EN[0], acc[(n, 0)]) + '\n')
    o.write('\n## 種ごと（全ての国・全期間）\n')
    for s in sorted(byseed): o.write(line(f'種 {s}', '全期間', byseed[s]) + '\n')
