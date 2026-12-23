"""(2236) 波345 の 2 本の挙動の線の世界の数を、基準と腕で並べる（記録・門でない）。
python -I -X utf8 world_ldlt.py <基準の生> <腕の生> <種の起点 1|11>
c345ld（国債の金利から兌換と議会の割引を消した）：W1 踏み倒し・W2a と W2b（利払い÷歳入 0.67 に届く国の道）・0.67 以上の国×四半期の数（反証の中）・借入の門が閉じた月・切り下げの額と回数・切り下げの上乗せ（兌換の高低で分ける＝fiscal_s の 9 か国だけ）・貸出（pxmonth_s は助走と 1784 年まで）。
c345lt（自国の関税が自国の売りを減らす因子を消した）：反証の中の〈開幕の国内の側〉＝trnation_s の国内の運賃（1784 年の行）・pxmonth_s の日用品の相対の値段と物価（最後の点 qm23）。
消した因子の列では割り戻さない（paper_ld.py を線の後の生に当てない）。国は nationUid で追う（9＝蘭の生の名はネーデルラント）。0.67 の数え方は paper_ld.py の〈旧〉と同じ interestMeanPerMonth÷revenueBaseMeanPerMonth。"""
import sys, os, math, statistics as st
from collections import defaultdict
BASE, ARM, SB = sys.argv[1], sys.argv[2], int(sys.argv[3])
UID = {'1': '仏', '3': '英', '8': '墺', '9': '蘭'}
PER = [(1783, 1787), (1788, 1799), (1800, 1849), (1850, 1899), (1900, 1950)]
def pi(y): return next((i for i, (a, b) in enumerate(PER) if a <= y <= b), None)
def f(x):
    try: return float(x)
    except ValueError: return float('nan')
def rows(d, t, s, cols):
    p = os.path.join(d, f'{t}_s{s}.tsv')
    if not os.path.exists(p): return
    with open(p, encoding='utf-8-sig') as fh:
        h = fh.readline().rstrip('\r\n').split('\t')
        if any(c not in h for c in cols): return
        ix = [h.index(c) for c in cols]; mx = max(ix)
        for l in fh:
            v = l.rstrip('\r\n').split('\t')
            if len(v) > mx: yield [v[i] for i in ix]
def read(d, s):
    R = defaultdict(float); dflt = defaultdict(float); dev = defaultdict(float); roadA = set(); roadB = set(); key = {}
    # 四半期×国の最後の 1 行だけ（四半期 0 に助走の行が重なる表のため）
    last = {}
    for r in rows(d, 'nation', s, ['quarter', 'year', 'nationUid', 'interestMeanPerMonth', 'revenueBaseMeanPerMonth', 'borrowGateClosedMonths', 'sovereignDefaultCumulativeCount', 'ledgerDevalueCumulative', 'bondDistrustTermPerYear', 'bondRateMeanPerYear', 'nation', 'nominalGdpPerYear', 'bondMonthsCount']):
        last[(int(r[0]), r[2])] = r
    prevdev = {}; rate = defaultdict(list); dist = defaultdict(list)
    for (q, u), r in sorted(last.items()):
        y = int(r[1]); p = pi(y)
        if p is None: continue
        it, rv = f(r[3]), f(r[4]); g = f(r[5]); key[(q, r[10])] = f(r[8])
        dflt[u] = max(dflt[u], f(r[6]) if f(r[6]) == f(r[6]) else 0)
        if it > 0 and rv > 0:
            x = it / rv
            if x >= 0.67:
                (roadA if y <= 1799 else roadB).add(u); R[f'0.67 以上の国×四半期 {PER[p][0]}〜'] += 1
                if u in UID and y >= 1800: R[f'0.67 以上の四半期 {UID[u]} {PER[p][0]}〜'] += 1
            if x >= 1: R[f'利払いが歳入以上の国×四半期 {PER[p][0]}〜'] += 1
        elif it > 0:   # 歳入 0 で利払いがある四半期は 0.67 以上に数える
            (roadA if y <= 1799 else roadB).add(u); R[f'0.67 以上の国×四半期 {PER[p][0]}〜'] += 1
        if u in UID and g == g: R[f'借入の門が閉じた月 {UID[u]} {PER[p][0]}〜'] += g
        dv = f(r[7])
        if dv == dv:
            inc = max(0.0, dv - prevdev.get(u, 0.0)); prevdev[u] = dv
            if inc > 0:
                R[f'切り下げの起きた国×四半期 {PER[p][0]}〜'] += 1
                gd = f(r[11])
                if gd > 0: R[f'切り下げの額÷年の GDP の和 {PER[p][0]}〜'] += inc / gd
        if f(r[12]) > 0 and f(r[9]) == f(r[9]): rate[p].append(f(r[9]))
    for p, v in rate.items(): R[f'国債の金利の平均（%） {PER[p][0]}〜'] = 100 * st.mean(v)
    R['W1 踏み倒しの回数'] = sum(dflt.values()); R['W2a 0.67 に届く国の道（1783〜99 年）'] = len(roadA); R['W2b 0.67 に届く国の道（1800 年から後）'] = len(roadB)
    conv = {}
    for m, n, c in rows(d, 'fiscal', s, ['monthIndex', 'nation', 'convertibilityShare']): conv[((int(m) - 1) // 3, n)] = f(c)
    for (q, n), z in key.items():
        c = conv.get((q, n))
        if c is not None and z > 0 and 1783 + q // 4 >= 1800:
            k = '高い（0.75 以上）' if c >= 0.75 else '低い'; dist[k].append(z)
    for k in ('高い（0.75 以上）', '低い'):
        R[f'切り下げの上乗せが立つ四半期（9 か国・1800 年から・兌換が{k}）'] = len(dist[k]); R[f'その上乗せの中央（%点・兌換が{k}）'] = 100 * st.median(dist[k]) if dist[k] else 0.0
    for t, n, lo, dl, px in rows(d, 'pxmonth', s, ['time', 'nation', 'outstandingLoansStock', 'dailyRelPriceMedianRatio', 'priceLevelIndex']):
        if t == 'qm23' and n in ('イギリス', 'フランス', '日本', '清'):
            R[f'貸出の残高 {n} 1784 年末'] = f(lo); R[f'日用品の相対の値段 {n} 1784 年末'] = f(dl); R[f'物価 {n} 1784 年末'] = f(px)
    for y, n, v in rows(d, 'trnation', s, ['year', 'nation', 'freightPaidDomesticGoldPerYear']):
        if y == '1784' and n in ('日本', '朝鮮', '清'): R[f'国内の運賃 {n} 1784 年'] = f(v)
    return R
def tp(t, df):   # 両側の p（t 分布・数値積分）
    t = abs(t); n = 4000; c = math.exp(math.lgamma((df + 1) / 2) - math.lgamma(df / 2)) / math.sqrt(df * math.pi)
    g = lambda x: c * (1 + x * x / df) ** (-(df + 1) / 2)
    h = t / n; return max(0.0, 1 - 2 * (h / 3) * (g(0) + g(t) + sum((4 if i % 2 else 2) * g(i * h) for i in range(1, n))))
A = [read(BASE, s) for s in range(SB, SB + 10)]; B = [read(ARM, s) for s in range(SB, SB + 10)]
K = []
for r in A + B:
    for k in r:
        if k not in K: K.append(k)
print(f'基準 {BASE}\n腕 {ARM}\n種 {SB}〜{SB + 9}（起きた種の数は 0 より大きい種・p は 10 対 10 の Welch・両側・同じ番号の種を対にしない）')
print('量\t基準の和\t腕の和\t基準の平均\t腕の平均\t比\tp\t起きた種 基準\t起きた種 腕\t基準の種ごと\t腕の種ごと')
for k in sorted(K):
    a = [r.get(k, 0.0) for r in A]; b = [r.get(k, 0.0) for r in B]
    ma, mb = st.mean(a), st.mean(b); va, vb = st.variance(a) / 10, st.variance(b) / 10
    if va + vb > 0: p = tp((mb - ma) / math.sqrt(va + vb), (va + vb) ** 2 / ((va ** 2 + vb ** 2) / 9))
    else: p = float('nan')
    print(k, f'{sum(a):.6g}', f'{sum(b):.6g}', f'{ma:.5g}', f'{mb:.5g}', f'{mb / ma:.3f}' if ma else '-', f'{p:.3f}', sum(x > 0 for x in a), sum(x > 0 for x in b), ' '.join(f'{x:.4g}' for x in a), ' '.join(f'{x:.4g}' for x in b), sep='\t')
