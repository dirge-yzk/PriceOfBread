# (2367) c373ao 紙の台本：基線の armsfill_s の首都の行へ新しい割り（望む量の費用で割る）を当てる。跳ね返りなし（値段と配り率は基線のまま）。
# 使い方：python -I -X utf8 paper_ao.py <生のフォルダ> <種の始> <種の終>
# 名目の物価の水準は列に無いので、割りが 1 に届かない行だけで 予算÷(割り×費用) から戻す（割りが満額の行は新旧で基本段の注文が同じ＝水準は要らない）。
import sys, collections, statistics as st
D, a, b = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
REF = {'rifle': 1.9834, 'ammo': 1.486, 'artillery': 4.077345, 'horse': 0.894}; WEAR = {'rifle': .02, 'artillery': .02, 'ammo': 1.0, 'horse': 1.0}
G = list(REF); PER = [(1783, 1816), (1816, 1850), (1850, 1900), (1900, 1951)]
def f(x):
    try: return float(x)
    except ValueError: return float('nan')
def per(y): return next((i for i, (l, h) in enumerate(PER) if l <= y < h), None)
acc = collections.defaultdict(lambda: collections.defaultdict(float)); over = collections.Counter(); seedrow = collections.defaultdict(dict)
for s in range(a, b + 1):
    ss = collections.defaultdict(float)
    with open(f'{D}/armsfill_s{s}.tsv', encoding='utf-8') as fh:
        h = fh.readline().rstrip('\n').split('\t'); ix = {n: i for i, n in enumerate(h)}
        for line in fh:
            c = line.rstrip('\n').split('\t'); v = lambda n: f(c[ix[n]])
            p = per(v('year'));
            if p is None: continue
            peace = {g: v(g + 'ArmoryTargetQty') * WEAR[g] for g in G}; want = {g: v(g + 'WantQty') for g in G}
            if not all(peace[g] > 0 for g in G): over['必要 0 の財'] += 1; continue
            gate = {g: v(g + 'PriceGateShare') for g in G}; rat = {g: v(g + 'CapitalPriceOverRefLevelRatio') for g in G}
            m = want['rifle'] / peace['rifle']; war = m > 1 + 1e-9
            C = v('budgetCeilingQty'); B = v('budgetQty')
            n = sum(peace[g] * rat[g] * REF[g] for g in G); x = sum((m - 1) * peace[g] * rat[g] * REF[g] for g in G if WEAR[g] < 1)
            nd = sum(peace[g] * rat[g] * REF[g] * gate[g] for g in G); xd = sum((m - 1) * peace[g] * rat[g] * REF[g] * gate[g] for g in G if WEAR[g] < 1)
            f1 = v('ammoAffordShare') * want['ammo'] / peace['ammo']
            f2 = (v('rifleAffordShare') * m - f1) / (m - 1) if war else 0.0
            other = v('otherWantQty') > 0
            k = (p, '戦' if war else '平'); A = acc[k]; A['行'] += 1
            if other: A['車のある行'] += 1
            if f1 < 1 - 1e-6: C0 = f1 * n; A['必要に届かない'] += 1
            elif war and f2 < 1 - 1e-6: C0 = n + f2 * x; A['上乗せに届かない'] += 1
            else: C0 = None; A['満額'] += 1
            if C0 is None: g1, g2 = f1, f2
            else:
                g1 = min(1.0, C0 / nd) if nd > 0 else 0.0; g2 = min(1.0, max(0.0, C0 - nd) / xd) if xd > 0 else 0.0
                old = f1 * nd + f2 * xd; new = g1 * nd + g2 * xd
                A['割りが足りない行の使い残し旧'] += 1 - old / C0 if C0 > 0 else 0; A['同新'] += 1 - new / C0 if C0 > 0 else 0; A['c'] += 1
                if nd + xd >= C0: A['新しい割りも足りない'] += 1
            for g in ('ammo', 'horse'):
                A[g + '旧'] += f1 * gate[g]; A[g + '新'] += g1 * gate[g]
                A[g + '届旧'] += min(1, f1 * gate[g] * v(g + 'RationShare')); A[g + '届新'] += min(1, g1 * gate[g] * v(g + 'RationShare'))
            for g in ('rifle', 'artillery'):
                A[g + '旧'] += (f1 + (m - 1) * f2) * gate[g] / m; A[g + '新'] += (g1 + (m - 1) * g2) * gate[g] / m
            if p == 0: ss['旧'] += f1 * gate['ammo']; ss['新'] += g1 * gate['ammo']; ss['行'] += 1
            # 払いが割り当て（MilitaryBudget）を超えるか：上限（Ceiling）のほうが大きい行で、物価の水準が分かる行
            if B < C * (1 - 1e-9):
                A['割り当て<上限'] += 1
                if C0:
                    b0 = C0 * B / C; A['新の払い>割り当て'] += g1 * nd + g2 * xd > b0 * (1 + 1e-9); A['旧の払い>割り当て'] += f1 * nd + f2 * xd > b0 * (1 + 1e-9)
    seedrow[s] = ss
print('飛ばした行', dict(over))
for k in sorted(acc):
    A = acc[k]; N = A['行']; q = lambda n: A[n] / N; e = lambda n: A[n] / A['c'] if A['c'] else float('nan')
    print(f"{PER[k[0]]} {k[1]} 行 {N:.0f}｜必要に届かない {q('必要に届かない'):.3f}・上乗せに届かない {q('上乗せに届かない'):.3f}・新しい割りも足りない {q('新しい割りも足りない'):.3f}｜足りない行の使い残し {e('割りが足りない行の使い残し旧'):.3f}→{e('同新'):.3f}")
    print('   注文÷必要（戦時の銃砲は÷戦時の必要）' + '・'.join(f"{g} {q(g + '旧'):.3f}→{q(g + '新'):.3f}" for g in G) + '｜届き ' + '・'.join(f"{g} {q(g + '届旧'):.3f}→{q(g + '届新'):.3f}" for g in ('ammo', 'horse')) + f"｜割り当て<上限 {q('割り当て<上限'):.3f}・払い>割り当て {q('旧の払い>割り当て'):.4f}→{q('新の払い>割り当て'):.4f}")
print('種ごと 1783〜1815 年の弾薬の注文÷必要（全ての行）旧→新：' + ' '.join(f"{s}:{d['旧'] / d['行']:.3f}→{d['新'] / d['行']:.3f}" for s, d in seedrow.items() if d['行']))
