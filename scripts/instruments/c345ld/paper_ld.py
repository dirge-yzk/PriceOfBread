"""(2232) c345ld 紙の計算：国債の金利から兌換と議会の割引を消し、水準を置き直した時の 1 段目（波及なし）。
使い方：python -I -X utf8 paper_ld.py <計器の生のフォルダ> <種の数>
読む表：nation_s（四半期×国の金利の内訳）だけ。基線（割引つき）の列が在る生だけに当てる（線の後の生には当てない）。"""
import sys, os
from collections import defaultdict
D, N = sys.argv[1], int(sys.argv[2])
B0, B1, CAP = 0.04, 0.024, 0.30
PER = [(1783, 1787), (1788, 1799), (1800, 1849), (1850, 1899), (1900, 1950)]
per = lambda y: next(i for i, (a, b) in enumerate(PER) if a <= y <= b)
PN = [f'{a}-{b}' for a, b in PER]
BIG = ['イギリス', 'フランス', 'オーストリア', 'ロシア帝国', 'ロシア', 'ネーデルラント', 'プロイセン']
def num(x):
    try: return float(x)
    except ValueError: return float('nan')
A = [defaultdict(float) for _ in PER]
snap = defaultdict(list); paths = [0, 0, 0, 0]; defaults = []; perseed = []
for s in range(1, N + 1):
    track = defaultdict(list)
    with open(os.path.join(D, f'nation_s{s}.tsv'), encoding='utf-8-sig') as f:
        h = {n: i for i, n in enumerate(f.readline().rstrip('\r\n').split('\t'))}
        for l in f:
            r = l.rstrip('\r\n').split('\t'); g = lambda k: num(r[h[k]])
            if not g('bondMonthsCount') > 0: continue
            y = int(r[h['year']]); q = int(r[h['quarter']]); na = r[h['nation']]
            cf, rf = g('bondConvertibilityDiscountMeanFactor'), g('bondRepresentationDiscountMeanFactor')
            d = g('bondDebtToGdpYearMeanRatio'); dist = g('bondDistrustTermPerYear') / cf
            old = g('bondRateMeanPerYear')
            und = (g('bondBaseTermPerYear') + g('bondDebtTermPerYear') + g('bondInflationExpectationTermPerYear') + g('bondPolicyRateTermPerYear')) / cf
            new = min(CAP, 0.6 * und + dist)
            if not (old == old and new == new): A[per(y)]['nan'] += 1; continue
            a = A[per(y)]; debt = g('govDebtStock') if g('govDebtStock') == g('govDebtStock') else 0
            dd = g('sovereignDefaultCumulativeCount'); track[r[h['nationUid']]].append((q, y, na, old, new, debt, g('interestMeanPerMonth'), g('revenueBaseMeanPerMonth'), g('interestShareOver067MonthsCount'), dd if dd == dd else 0))
            a['n'] += 1; a['ratio'] += new / old; a['debt'] += debt; a['dr'] += debt * new / old
            a['conv'] += cf <= 0.7 ; a['rep'] += rf
            if cf > 0.7: a['nc'] += 1; a['ncr'] += new / old
            a['ab0'] += old > B0; a['ab1'] += new > B1
            a['cr0'] += 1.5 * max(0, old - B0); a['cr1'] += 1.5 * max(0, new - B1)
            a['fc0'] += min(1, max(0, 1 - 1.5 * max(0, old - B0))); a['fc1'] += min(1, max(0, 1 - 1.5 * max(0, new - B1)))
            l0 = 0.5 * max(0, 1 - B0 / old) * min(1, max(0, d)); l1 = 0.5 * max(0, 1 - B1 / new) * min(1, max(0, d))
            a['bl0'] += l0; a['bl1'] += l1; a['b10a'] += l0 > .1; a['b10b'] += l1 > .1
            a['fp'] += (B1 / new) / (B0 / old)
            if na in BIG and y in (1784, 1789, 1800, 1850, 1900) and q % 4 == 0:
                snap[(na, y)].append([d, old, new, 1.5 * max(0, old - B0), 1.5 * max(0, new - B1), l0, l1])
    # 四半期の道（nation_s＝全ての国。fiscal_s は大国 5 つしか無い）：平均クーポンを旧の金利・新の金利で 1 本ずつ作り直し、その比を実の利払いに掛ける
    hi = [set(), set(), set(), set()]; dc = 0
    for uid, L in track.items():
        z = None
        for (q, y, na, old, new, debt, it, rev, m67, de) in sorted(L):
            if z is None: z = [B0, B1, B0, debt] if q == 0 else [old, new, new, debt]   # 開幕の国だけ：旧 0.04・イ 0.024・ロ 0.04。途中で生まれた国は市場の金利から
            add = max(0.0, debt - z[3])
            for k, rt in ((0, old), (1, new), (2, new)):
                z[k] = 0.99 ** 3 * z[k] + (1 - 0.99 ** 3) * rt
                if debt > 1e-9 and add > 0: z[k] = ((debt - add) * z[k] + add * rt) / debt
            z[3] = debt
            if m67 > 0: hi[3].add(uid)
            if rev > 1e-9 and it > 0:
                sh = [it / rev, it / rev * z[1] / z[0], it / rev * z[2] / z[0]]
                a = A[per(y)]; a['w'] += it; a['w1'] += it * z[1] / z[0]; a['w2'] += it * z[2] / z[0]
                for k in range(3):
                    if sh[k] >= 0.67: hi[k].add(uid)
                if na in BIG and y in (1784, 1789, 1800, 1850, 1900) and q % 4 == 0: snap[(na, y, 'i')].append(sh + z[:3])
        dc += max(x[9] for x in L)
    perseed.append([len(x) for x in hi] + [dc])
print('期間\t国×四半期\t兌換 0.75 以上の割合\t議会の因子の平均\t金利の倍（新÷旧・単純）\t同（国債の重み）\t不換の側の倍\t基礎を超える割合 旧→新\t投資の障壁の足し分 旧→新\t外国の信用の金利の項 旧→新\t銀行の信頼を下げる評価損の平均 旧→新\t評価損 0.1 超の割合 旧→新\t外国の池の倍\t利払いの倍（開幕のクーポンも基礎から）\t利払いの倍（開幕のクーポン 0.04 のまま）')
for p, a in zip(PN, A):
    n = a['n']
    print(p, int(n), f"{a['conv']/n:.4f}", f"{a['rep']/n:.4f}", f"{a['ratio']/n:.4f}", f"{a['dr']/a['debt']:.4f}", f"{a['ncr']/a['nc'] if a['nc'] else float('nan'):.3f}", f"{a['ab0']/n:.3f}→{a['ab1']/n:.3f}", f"{a['cr0']/n:.4f}→{a['cr1']/n:.4f}", f"{a['fc0']/n:.4f}→{a['fc1']/n:.4f}", f"{a['bl0']/n:.4f}→{a['bl1']/n:.4f}", f"{a['b10a']/n:.4f}→{a['b10b']/n:.4f}", f"{a['fp']/n:.3f}", f"{a['w1']/a['w']:.3f}", f"{a['w2']/a['w']:.3f}", sep='\t')
print('\n種ごと：利払い÷歳入が 0.67 に届く国の道 旧（四半期の平均）・新（イ 開幕のクーポンも基礎から）・新（ロ 0.04 のまま）・旧（interestShareOver067MonthsCount が正の月がある）・踏み倒しの累計')
for i, x in enumerate(perseed, 1): print(i, *[int(v) for v in x], sep='\t')
print('計', *[int(sum(x[k] for x in perseed)) for k in range(5)], sep='\t')
print('\n国\t年\t債務÷年 GDP\t金利 旧→新\t投資の障壁の足し分 旧→新\t評価損 旧→新\t利払い÷歳入 旧→イ→ロ\t平均クーポン 旧→イ→ロ')
mean = lambda L, k: sum(x[k] for x in L) / len(L)
for y in (1784, 1789, 1800, 1850, 1900):
    for na in BIG:
        L, I = snap.get((na, y)), snap.get((na, y, 'i'))
        if not L or not I: continue
        print(na, y, f'{mean(L,0):.2f}', f'{mean(L,1):.4f}→{mean(L,2):.4f}', f'{mean(L,3):.4f}→{mean(L,4):.4f}', f'{mean(L,5):.3f}→{mean(L,6):.3f}', f'{mean(I,0):.3f}→{mean(I,1):.3f}→{mean(I,2):.3f}', f'{mean(I,3):.4f}→{mean(I,4):.4f}→{mean(I,5):.4f}', sep='\t')
