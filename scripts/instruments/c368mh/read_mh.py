# (2347) c368mh の世界の数（記録だけ・門でない）：python -I -X utf8 read_mh.py <基線の生> <線の生> <種の始> <種の終>
# armsfill_s と equipden_s を（四半期・国）で合わせる。種ごとの値を出し、組の平均の差と、両側 5% の揺れの幅（種を対にしない 2 組の t）を並べる。
# 必要＝WantQty÷戦時の倍率（WantQty は (2347) の後も戦時の規模×比のまま）。産出・値段・予算は挙げた 9 国の全ての四半期、ほかは戦時の行だけ。
import csv, sys, math, statistics as st
B, L, A, Z = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
if B.rstrip('/\\') == L.rstrip('/\\'): print('同じ生を 2 度渡している', file=sys.stderr); sys.exit(2)
G = {'rifle': '小銃', 'ammo': '弾薬', 'artillery': '火砲', 'horse': '馬'}
def f(s): return float(s) if s not in ('nan', '') else float('nan')
def rows(R, t, s): return csv.DictReader(open(f'{R}/{t}_s{s}.tsv', encoding='utf-8'), delimiter='\t')
def one(R, s):
    war = {(r['quarter'], r['nation']): f(r['warMultRatio']) for r in rows(R, 'equipden', s)}
    d = {}; got = dict.fromkeys(G, 0.0); over = dict.fromkeys(G, 0.0); inn = dict.fromkeys(G, 0.0); need = dict.fromkeys(G, 0.0); out = dict.fromkeys(G, 0.0); pr = {g: [] for g in G}
    fill = []; ready = []; pru = []; bud = 0.0
    for r in rows(R, 'armsfill', s):
        for g in G:
            out[g] += f(r[g + 'NationOutputQty']); p = f(r[g + 'CapitalPriceOverRefLevelRatio'])
            if p == p: pr[g].append(p)
        bud += f(r['budgetQty']); m = war.get((r['quarter'], r['nation']))
        if m is None: continue
        for g in G:
            q = f(r[g + 'GotQty']); n = f(r[g + 'WantQty']) / m; got[g] += q; need[g] += n; over[g] += max(0.0, q - n); inn[g] += min(q, n)
        x = f(r['engineEquipFillShare']); fill.append(x); ready.append(f(r['readinessShare']))
        if r['nation'] == 'プロイセン': pru.append(x)
    d['戦時の行（9 国）'] = len(fill)
    for g in ('ammo', 'horse'): d[G[g] + '：買えた量のうち必要を超えた割合'] = over[g] / got[g] if got[g] > 0 else float('nan')
    for g in G: d[G[g] + '：戦時の納入÷平時の必要'] = got[g] / need[g] if need[g] > 0 else float('nan')
    for g in ('ammo', 'horse'): d[G[g] + '：必要までの納入÷平時の必要'] = inn[g] / need[g] if need[g] > 0 else float('nan')
    d['戦時の充足の平均'] = st.mean(fill); d['戦時の即応度の平均'] = st.mean(ready); d['プロイセンの戦時の充足'] = st.mean(pru) if pru else float('nan')
    for g in G: d[G[g] + '：産出の和'] = out[g]
    for g in G: d[G[g] + '：首都の値段÷参照の中央'] = st.median(pr[g])
    d['陸の装備の予算の和'] = bud
    return d
X = [one(B, s) for s in range(A, Z + 1)]; Y = [one(L, s) for s in range(A, Z + 1)]
T = {9: 2.262, 18: 2.101, 38: 2.024}
print('数\t基線の平均\t線の平均\t比\t差\t揺れの幅（両側 5%）\t読み\t基線の種ごと\t線の種ごと')
for k in X[0]:
    a = [x[k] for x in X if x[k] == x[k]]; b = [y[k] for y in Y if y[k] == y[k]]
    if len(a) < 2 or len(b) < 2: continue
    ma, mb = st.mean(a), st.mean(b); w = T.get(len(a) + len(b) - 2, 2.1) * math.sqrt(st.variance(a) / len(a) + st.variance(b) / len(b))
    print(k, f'{ma:.4g}', f'{mb:.4g}', f'{mb / ma:.3f}' if ma else '-', f'{mb - ma:+.4g}', f'{w:.4g}', '幅の外' if abs(mb - ma) > w else '幅の内', ' '.join(f'{v:.3g}' for v in a), ' '.join(f'{v:.3g}' for v in b), sep='\t')
