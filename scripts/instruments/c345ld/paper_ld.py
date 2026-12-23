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
snap = defaultdict(list); perseed = []; early = []; gate = defaultdict(float); op = defaultdict(list)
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
            dd = g('sovereignDefaultCumulativeCount'); track[r[h['nationUid']]].append((q, y, na, old, new, debt, g('interestMeanPerMonth'), g('revenueBaseMeanPerMonth'), g('interestShareOver067MonthsCount'), dd if dd == dd else 0, 0.6 * (g('bondBaseTermPerYear') + g('bondDebtTermPerYear') + g('bondPolicyRateTermPerYear')) / cf, g('borrowGateClosedMonths')))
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
    # 四半期の道（全ての国）：本編の始まりのクーポンを生の利払い÷国債から取り（助走 60 か月の乗り換えの後の値）、旧と新の金利で 1 本ずつ進め、その比を実の利払いに掛ける。
    # 新の 3 通り：今＝残高の式の金利（期待インフレと切り下げは 0）・前＝構築子の 0.024 から助走を通す（前半の形）・残＝構築子の 0.04 から助走を通す
    # 助走の間の旧の金利はクーポンから逆算し、旧の割引の平均 0.84（兌換が 0→0.64 へ上がる途中）を外して 0.6 を掛ける〈推定〉
    hi = [set() for _ in range(5)]; lo = [set() for _ in range(5)]; dc = 0; K = 0.99 ** 60
    for uid, L in track.items():
        z = None
        for (q, y, na, old, new, debt, it, rev, m67, de, opn, closed) in sorted(L):
            if z is None:
                if q == 0 and debt > 1e-9 and it > 0:
                    z0 = 12 * it / debt; w = (z0 - K * B0) * 0.6 / 0.84
                    z = [z0, opn, K * B1 + w, K * B0 + w, debt]; op[na].append(z[:4] + [it / rev])
                else: z = [old, new, new, new, debt]
            else:
                add = max(0.0, debt - z[4])
                for k, rt in enumerate((old, new, new, new)):
                    z[k] = 0.99 ** 3 * z[k] + (1 - 0.99 ** 3) * rt
                    if debt > 1e-9 and add > 0: z[k] = ((debt - add) * z[k] + add * rt) / debt
                z[4] = debt
            H = lo if y < 1800 else hi
            if m67 > 0: H[4].add(uid)
            if rev > 1e-9 and it > 0:
                sh = [it / rev * z[k] / z[0] for k in range(4)]
                a = A[per(y)]; a['w'] += it
                for k in (1, 2, 3): a[f'w{k}'] += it * z[k] / z[0]
                for k in range(4):
                    if sh[k] >= 0.67: H[k].add(uid)
                if na in BIG and y in (1784, 1789, 1800, 1850, 1900) and q % 4 == 0: snap[(na, y, 'i')].append(sh + z[:4])
                if na in BIG[:2] + ['ネーデルラント'] and y < 1800:
                    b = '1783-87' if y < 1788 else '1788-99'
                    gate[(na, b, 'm')] += closed if closed == closed else 0
                    for k in range(4): gate[(na, b, k)] += 3 * (sh[k] >= 0.67)
        dc += max(x[9] for x in L)
    perseed.append([len(x) for x in hi] + [dc]); early.append([len(x) for x in lo])
print('期間\t国×四半期\t兌換 0.75 以上の割合\t議会の因子の平均\t金利の倍（新÷旧・単純）\t同（国債の重み）\t不換の側の倍\t基礎を超える割合 旧→新\t投資の障壁の足し分 旧→新\t外国の信用の金利の項 旧→新\t銀行の信頼を下げる評価損の平均 旧→新\t評価損 0.1 超の割合 旧→新\t外国の池の倍\t利払いの倍 今（残高の式）\t同 前（0.024 から助走）\t同 残（0.04 から助走）')
for p, a in zip(PN, A):
    n = a['n']
    print(p, int(n), f"{a['conv']/n:.4f}", f"{a['rep']/n:.4f}", f"{a['ratio']/n:.4f}", f"{a['dr']/a['debt']:.4f}", f"{a['ncr']/a['nc'] if a['nc'] else float('nan'):.3f}", f"{a['ab0']/n:.3f}→{a['ab1']/n:.3f}", f"{a['cr0']/n:.4f}→{a['cr1']/n:.4f}", f"{a['fc0']/n:.4f}→{a['fc1']/n:.4f}", f"{a['bl0']/n:.4f}→{a['bl1']/n:.4f}", f"{a['b10a']/n:.4f}→{a['b10b']/n:.4f}", f"{a['fp']/n:.3f}", *[f"{a[f'w{k}']/a['w']:.3f}" for k in (1, 2, 3)], sep='\t')
HD = '種\t旧\t新・今（残高の式）\t新・前（0.024 から助走）\t新・残（0.04 から助走）\t旧の月の計器（interestShareOver067MonthsCount）'
for t, X in (('1783〜1799 年', early), ('1800 年から後（前に届いていても数える）', perseed)):
    print(f'\n利払い÷歳入（四半期の平均）が 0.67 に届く国の道：{t}\n' + HD + ('\t踏み倒しの累計' if X is perseed else ''))
    for i, x in enumerate(X, 1): print(i, *[int(v) for v in x], sep='\t')
    print('計', *[int(sum(x[k] for x in X)) for k in range(len(X[0]))], sep='\t')
mean = lambda L, k: sum(x[k] for x in L) / len(L)
print('\n本編の始まりの平均クーポン（種の平均）\n国\t旧（生の利払い÷国債）\t今\t前\t残\t今の倍\t利払い÷歳入 旧（最初の四半期）')
for na, X in op.items(): print(na, *[f'{mean(X,k):.4f}' for k in range(4)], f'{mean(X,1)/mean(X,0):.2f}', f'{mean(X,4):.3f}', sep='\t')
print('\n借入の門が閉じる月（1 種あたり・利払い÷歳入 0.67 以上の四半期×3）\n国\t期間\t生の borrowGateClosedMonths\t旧\t今\t前\t残')
for na in BIG[:2] + ['ネーデルラント']:
    for b in ('1783-87', '1788-99'): print(na, b, *[f'{gate[(na, b, k)]/N:.1f}' for k in ('m', 0, 1, 2, 3)], sep='\t')
print('\n国\t年\t債務÷年 GDP\t金利 旧→新\t投資の障壁の足し分 旧→新\t評価損 旧→新\t貸出の目標の倍（信頼の目標の比）\t利払い÷歳入 旧→今→前→残\t平均クーポン 旧→今→前→残')
for y in (1784, 1789, 1800, 1850, 1900):
    for na in BIG:
        L, I = snap.get((na, y)), snap.get((na, y, 'i'))
        if not L or not I: continue
        print(na, y, f'{mean(L,0):.2f}', f'{mean(L,1):.4f}→{mean(L,2):.4f}', f'{mean(L,3):.4f}→{mean(L,4):.4f}', f'{mean(L,5):.3f}→{mean(L,6):.3f}', f'{(1-mean(L,6))/(1-mean(L,5)):.2f}', '→'.join(f'{mean(I,k):.3f}' for k in range(4)), '→'.join(f'{mean(I,k):.4f}' for k in range(4, 8)), sep='\t')
