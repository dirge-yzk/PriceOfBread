# (2228) c344li の紙の台本 2：外国資本の新しい流れ（CapitalMarket の需要と供給の式）を基線 M の生に当て直す（読むだけ・波及は入れない）。
# 使い方：python -I -X utf8 paper_flow_li.py <base_ins> <CapitalDemandScale> <CapitalExportFrac>
# 需要＝(収益−世界の平均)×月の名目 GDP×為替×scale（収益が上の国）・供給＝(世界の平均−収益)×投資家の貯金×為替×frac（下の国）・流れ＝min(需要の和, 供給の和)×貸し手の気分。
# 気分は法を読まないので、流れの倍は 新の min÷旧の min。旧の式の当てはまりは、国の割りを実測の割りと並べて見る。
import csv, sys, collections
B = sys.argv[1]; SC = float(sys.argv[2]); FR = float(sys.argv[3])
PRESS = {0: 0.5, 1: 0.75, 2: 1.0}
PER = [(1783, 1787), (1788, 1799), (1800, 1849), (1850, 1899), (1900, 1950)]
IND = {'マラータ同盟', 'マイソール', 'ハイデラバード', 'シク連邦', 'デリー', 'アワド'}
def rows(t, s):
    with open(f'{B}/{t}_s{s}.tsv', encoding='utf-8') as f:
        yield from csv.DictReader(f, delimiter='\t')
def fl(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if v == v else 0.0
def last(t, s):   # (2231) 四半期 0 の助走の行を除く＝四半期×国の最後の 1 行だけ
    return {(r['quarter'], r['nation']): r for r in rows(t, s)}.values()
T = collections.defaultdict(lambda: [0.0, 0.0, 0.0]); G = collections.defaultdict(lambda: [0.0, 0.0, 0.0])
for s in range(1, 11):
    law = {(r['quarter'], r['nation']): int(float(r['Censorship'])) for r in rows('monlaw', s)}
    gdp = {(r['quarter'], r['nation']): fl(r['nominalGdpPerYear']) / 12 for r in rows('nation', s)}
    inv = {(r['quarter'], r['nation']): (fl(r['invSavPosEndStock']), fl(r['fxRate']), fl(r['fciNewFlowStockDelta'])) for r in rows('invfin', s)}
    Q = collections.defaultdict(list)
    for r in last('hdroom', s):
        k = (r['quarter'], r['nation'])
        if k not in law or k not in gdp or k not in inv: continue
        f0 = float(r['absorb']); f1 = 0.5 + 0.5 * min(1.0, (f0 - 0.5) / 0.5 / PRESS[law[k]])
        Q[int(r['quarter'])].append((k, int(r['year']), float(r['ret']), float(r['headroomUsedAbs']) * f1 / f0 * float(r['gate']) + float(r['policyTerm'])))
    for v in Q.values():
        p = next(i for i, (a, b) in enumerate(PER) if a <= v[0][1] <= b); res = []
        for j in (2, 3):
            W = sum(x[j] for x in v) / len(v); d = {}; sup = 0.0
            for x in v:
                sv, e, _ = inv[x[0]]
                if x[j] > W: d[x[0][1]] = (x[j] - W) * gdp[x[0]] * e * SC
                else: sup += (W - x[j]) * sv * FR * e
            D = sum(d.values()); t = min(D, sup)
            res.append((t, {n: t * y / D for n, y in d.items()} if D > 0 else {}))
        act = {x[0][1]: inv[x[0]][2] * inv[x[0]][1] for x in v}
        T[p][0] += res[0][0]; T[p][1] += res[1][0]; T[p][2] += sum(act.values())
        for i, m in enumerate((res[0][1], res[1][1], act)):
            for n, y in m.items(): G[p, '印' if n in IND else n][i] += y
for p, (a, b) in enumerate(PER):
    o, n, ac = T[p]
    print(f'{a}-{b}：流れの倍 {n / o:.2f}（旧の式の min÷実測の流れ {o / ac:.2f}＝気分の逆数と、段の中の貯金の動き）')
    print('   国｜実測の割り％｜旧の式の割り％｜新の式の割り％｜額の倍')
    for g in sorted({g for (pp, g) in G if pp == p}, key=lambda g: -max(G[p, g][:2]))[:12]:
        x = G[p, g]; print(f'   {g}｜{100 * x[2] / ac:.1f}｜{100 * x[0] / o:.1f}｜{100 * x[1] / n:.1f}｜' + (f'{x[1] / x[0]:.2f}' if x[0] > 0 else '新しく立つ'))
