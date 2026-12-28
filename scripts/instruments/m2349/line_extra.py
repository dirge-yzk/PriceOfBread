# (2349) 合流（波368）の足し（反証役の読みを腕の前に足した物・全て〈世界の数〉＝採否に使わない）：python -I -X utf8 line_extra.py <生> <種の初め> <種の終わり>
#  ① cg：外資の残高（nation_s の foreignCapitalIn×fxRate の世界の和・金建て）＝四半期 0・1799・1815・1849 年末と、四半期 0 の上位 5 国の分け前・為替の幅（1815 年まで）
#  ② cg：外資の配当と逃げの受け渡し（invfin_s・M だけ・助走こみ・金建て）＝1783〜99・1800〜15・1816〜49 年
#  ③ mh：陸の装備の予算の区分（A 平時の必要の費用に届かない・B 間・C 上乗せまで届く）ごとの、戦時の行の充足の平均と払い÷平時の必要の費用
#     区分は AffordShare から戻す：弾薬と小銃の AffordShare が同じ生（(2347) より前）は 予算＝倍率×必要の費用×AffordShare（1 なら C）・違う生は 必要の割り＝弾薬の AffordShare×倍率、上乗せの割り＝(小銃の AffordShare×倍率−必要の割り)÷(倍率−1)
#  ④ mh：平時の行と戦時の行の、納入の和÷平時の必要の和（弾薬・馬・小銃・火砲）
# (2377) ③ は (2377) より前の生だけに使う：(2377) から armsfill_s の AffordShare の分母は必要の費用でなく望む量の費用（必要×値段の門×値段）＝止まらずに走るが区分 A・B・C の意味が変わる
import csv, os, sys, collections as C, statistics as st
from concurrent.futures import ProcessPoolExecutor
REF = dict(rifle=1.9834, ammo=1.486, artillery=4.077345, horse=0.894); DUR = ('rifle', 'artillery'); QS = {0: '四半期0', 67: '1799末', 131: '1815末', 267: '1849末'}
def f(s):
    try: return float(s)
    except ValueError: return float('nan')
def one(a):
    D, s = a; o = {}
    F = C.Counter(); top = C.Counter(); lo, hi = 9.0, 0.0
    with open(f'{D}/nation_s{s}.tsv', encoding='utf-8', newline='') as h:
        r = csv.reader(h, delimiter='\t'); H = next(r); ix = [H.index(c) for c in ('quarter', 'year', 'nation', 'foreignCapitalIn', 'fxRate')] if 'nation' in H else [H.index(c) for c in ('quarter', 'year', 'displayName', 'foreignCapitalIn', 'fxRate')]
        for x in r:
            q, y, n, k, e = (x[i] for i in ix); q = int(q.lstrip('q')); e = f(e); v = f(k) * e
            if int(float(y)) <= 1815: lo = min(lo, e); hi = max(hi, e)
            if q in QS: F[q] += v
            if q == 0: top[n] += v
    o['F'] = {q: F[q] for q in QS}; o['top'] = top; o['fx'] = (lo, hi)
    p = f'{D}/invfin_s{s}.tsv'; T = C.Counter()
    if os.path.exists(p):
        with open(p, encoding='utf-8', newline='') as h:
            for x in csv.DictReader(h, delimiter='\t'):
                y = int(float(x['year'])); b = 0 if y < 1800 else 1 if y <= 1815 else 2 if y < 1850 else 3
                if b == 3: continue
                e = f(x['fxRate']); T['div', b] += -(f(x['capDivPaidInCall']) + f(x['othDivPaidInCall'])) * e; T['fl', b] += -(f(x['capFlightGotInCall']) + f(x['othFlightGotInCall'])) * e
        o['T'] = T
    W = {(r['quarter'], r['nation']): f(r['warMultRatio']) for r in csv.DictReader(open(f'{D}/equipden_s{s}.tsv', encoding='utf-8'), delimiter='\t')}
    rows = list(csv.DictReader(open(f'{D}/armsfill_s{s}.tsv', encoding='utf-8'), delimiter='\t')); seg = C.defaultdict(lambda: [0, 0.0, 0.0, 0.0]); G = C.Counter()
    new = any(abs(f(r['rifleAffordShare']) - f(r['ammoAffordShare'])) > 1e-6 for r in rows if (r['quarter'], r['nation']) in W)
    for r in rows:
        w = W.get((r['quarter'], r['nation'])); war = w is not None; m = w or 1.0
        for g in REF:
            q, n = f(r[g + 'GotQty']), f(r[g + 'WantQty'])
            if q == q and n == n: G[war, g, 0] += q; G[war, g, 1] += n / m
        if not war or not m > 1: continue
        P = {g: f(r[g + 'CapitalPriceOverRefLevelRatio']) * REF[g] for g in REF}; need = {g: f(r[g + 'WantQty']) / m for g in REF}
        NC = sum(need[g] * P[g] for g in REF if need[g] > 0); X = sum((m - 1) * need[g] * P[g] for g in DUR if need[g] > 0)
        if not NC > 0: continue
        ra, aa = f(r['rifleAffordShare']), f(r['ammoAffordShare'])
        if new: f1 = aa * m; f2 = (ra * m - f1) / (m - 1); k = 'A' if f1 < 1 - 1e-6 else 'C' if f2 > 1 - 1e-6 else 'B'
        else: B = m * NC * ra; k = 'C' if ra > 1 - 1e-9 else 'A' if B < NC else 'C' if B >= NC + X else 'B'
        z = seg[k]; z[0] += 1; z[1] += f(r['engineEquipFillShare']); z[2] += sum(f(r[g + 'GotQty']) * P[g] for g in REF if need[g] > 0); z[3] += NC
    o['new'] = new; o['seg'] = {k: tuple(v) for k, v in seg.items()}; o['G'] = G
    return o
if __name__ == '__main__':
    D, A, B = sys.argv[1].rstrip('/'), int(sys.argv[2]), int(sys.argv[3])
    with ProcessPoolExecutor(5) as ex: R = list(ex.map(one, [(D, s) for s in range(A, B + 1)]))
    m = lambda v: f'{st.mean(v):.4g}（{min(v):.4g}〜{max(v):.4g}）'
    print('#', D, A, B, '割りが 2 つの生' if any(r['new'] for r in R) else '割りが 1 つの生')
    for q in QS: print('外資の残高', QS[q], m([r['F'][q] for r in R]), sep='\t')
    t = C.Counter()
    for r in R: t.update(r['top'])
    print('四半期0 の上位', ' '.join(f'{n} {v / sum(t.values()):.3f}' for n, v in t.most_common(5)), sep='\t')
    print('為替の幅 1815 年まで', f"{min(r['fx'][0] for r in R):.3f}〜{max(r['fx'][1] for r in R):.3f}", sep='\t')
    if all('T' in r for r in R):
        for k, nm in (('div', '配当'), ('fl', '逃げ')): print(nm, *(f'{p} ' + m([r['T'][k, i] for r in R]) for i, p in enumerate(('1783-99', '1800-15', '1816-49'))), sep='\t')
    for k in 'ABC':
        v = [r['seg'].get(k, (0, 0, 0, 0)) for r in R]; n = sum(x[0] for x in v)
        if n: print('区分 ' + k, f'行 {n}', f'充足の平均 {sum(x[1] for x in v) / n:.4f}', f'払い÷平時の必要の費用 {sum(x[2] for x in v) / sum(x[3] for x in v):.4f}', sep='\t')
    for w in (False, True): print('戦時の行' if w else '平時の行', *(f"{g} {sum(r['G'][w, g, 0] for r in R) / sum(r['G'][w, g, 1] for r in R):.4f}" for g in REF), sep='\t')
