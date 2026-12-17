# (1935) c273ff 食の線 F の前読み（シミュなし・基線の計器の表だけを読む）。
# 使い方：python -I -X utf8 preread_ff.py <基線の計器の出力（例 D:/PoB_work/keep_1934/base_ins）> [種の数 10]
# 読む物：spend（区間 8＝四半期 400 から末まで・階級×財の払いと量・階級の行の払い＝流れの予算の代わり・階級の行の量＝人口千人）、
#         nationgood（財の値段の比＝肉がパンより高い国×年の数）、pstaple（1900 年のパンの上乗せの根）。
# 代理（〈推〉）：L≒階級の月の払いの和・N＝主食の BaseNeed の和×人口・自給 sub≒max(0, N−市場で買えた主食の量)（食が満ちている仮定）・
#   c_r≒主食の払い÷量の最小・買い値 p_j≒財ごとの払い÷量・b≒L（手元の額の代わり）。
# 籠：栄養が正の 8 財。e は goods の BaseNeed（缶詰は区間の中で量が正の国だけ入れる＝発見の門の代わり）。
import sys, os, math, csv
from collections import defaultdict

base = sys.argv[1]
nseed = int(sys.argv[2]) if len(sys.argv) > 2 else 10
E = {'パン': 0.55, '米': 0.20, '野菜': 0.25, 'ジャガイモ': 0.06, 'トウモロコシ': 0.04, '加工肉': 0.12, '干物': 0.10, '缶詰': 0.10}
STAPLE = ['パン', '米', '野菜', 'ジャガイモ', 'トウモロコシ']
MEAT = ['加工肉', '干物', '缶詰']
NSTAPLE = sum(E[g] for g in STAPLE)
NATIONS = ['イギリス', 'フランス', 'ロシア', '清']
UPPER = {'資本家', '貴族'}
LOWER = {'農民', '工場労働者'}


def shares(P, px):
    goods = [g for g in px if px[g] > 0]
    pmin = min(px[g] for g in goods)
    if P <= 0:
        cheap = [g for g in goods if px[g] == pmin]
        es = sum(E[g] for g in cheap)
        return {g: (E[g] / es if g in cheap else 0.0) for g in goods}
    w = {g: E[g] * math.exp(-(px[g] - pmin) / P) for g in goods}
    sw = sum(w.values())
    return {g: w[g] / sw for g in goods}


def cost(P, px):
    s = shares(P, px)
    return sum(s[g] * px[g] for g in s)


def rows(path):
    with open(path, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t')
        h = next(r)
        for x in r:
            yield dict(zip(h, x))


def fl(x):
    try:
        v = float(x)
        return v if math.isfinite(v) else None
    except ValueError:
        return None


out = []
P_by_class = defaultdict(list)
agg = defaultdict(lambda: [0.0, 0.0, 0.0, 0.0])   # nation → [popK, f の人口, 最安に届かない人口, 籠が開いた人口]
g2 = defaultdict(int); g3 = defaultdict(int); g6 = defaultdict(int)
meat_new = defaultdict(list); meat_old = defaultdict(list); bread_new = defaultdict(list)
qty_old = defaultdict(float); qty_new = defaultdict(float)   # (国, 財) → 家計の市場の量（基線の買えた量・新の式の 1 回目の欲しい量）
for s in range(1, nseed + 1):
    p = os.path.join(base, f'spend_s{s}.tsv')
    if not os.path.exists(p):
        continue
    cls = {}
    good = defaultdict(dict)
    for x in rows(p):
        if x['bucket'] != '8' or x['nation'] not in NATIONS:
            continue
        key = (x['nation'], x['className'])
        if x['kind'] == 'class':
            cls[key] = (fl(x['payPerMonth']) or 0.0, fl(x['qtyPerMonth']) or 0.0)
        elif x['kind'] == 'good' and x['slotName'] in E:
            good[key][x['slotName']] = (fl(x['payPerMonth']) or 0.0, fl(x['qtyPerMonth']) or 0.0)
    for nat in NATIONS:
        res = {}
        for (n, c), (L, popK) in cls.items():
            if n != nat or popK <= 0:
                continue
            gd = good.get((n, c), {})
            px = {g: pay / q for g, (pay, q) in gd.items() if q > 0 and pay > 0}
            if not any(g in px for g in STAPLE):
                continue
            N = NSTAPLE * popK
            stq = sum(gd[g][1] for g in STAPLE if g in gd)
            meatq = sum(gd[g][1] for g in MEAT if g in gd)
            foodq = stq + meatq
            sub = max(0.0, N - stq)
            cr = min(px[g] for g in STAPLE if g in px)
            M = max(0.0, N - sub)
            P = (L + sub * cr) / N
            pmin = min(px.values())
            s_new = shares(P, px)
            # 籠の 1 単位の費用が手元の額 b≒L を超えるか（M×c(P)＞b）・最安の籠にも届かないか（b＜M×p_min）
            over = M > 0 and M * cost(P, px) > L
            below = M > 0 and L < M * pmin
            a = agg[nat]
            a[0] += popK
            if M > 0:
                a[3] += popK
            if over:
                a[1] += popK
            if below:
                a[2] += popK
            for g in E:
                qty_old[(nat, g)] += gd[g][1] if g in gd else 0.0
                qty_new[(nat, g)] += M * s_new.get(g, 0.0)
            mshare_new = sum(s_new.get(g, 0) for g in MEAT)
            mshare_old = meatq / foodq if foodq > 0 else 0.0
            # 層の割合は〈市場で買えた量＋自給〉が分母（③-8）：新の籠は M の量だけ・自給は主食
            mnew = M * mshare_new / (M + sub) if M + sub > 0 else 0.0
            mold = meatq / (foodq + sub) if foodq + sub > 0 else 0.0
            res[c] = (P, mnew, mold, M * s_new.get('パン', 0) / (M + sub) if M + sub > 0 else 0.0, popK, L / max(popK, 1e-9))
            P_by_class[c].append(P)
            meat_new[(nat, c)].append(mnew); meat_old[(nat, c)].append(mold); bread_new[(nat, c)].append(res[c][3])
        up = [res[c] for c in res if c in UPPER]; lo = [res[c] for c in res if c in LOWER]
        if up and lo:
            def wavg(v, i):
                return sum(x[i] * x[4] for x in v) / sum(x[4] for x in v)
            if wavg(up, 1) > wavg(lo, 1):
                g2[nat] += 1
        cs = sorted(res.values(), key=lambda x: x[0])
        if len(cs) >= 3:
            # 順位の相関（スピアマン）：P と肉の割合
            n = len(cs)
            rp = {id(x): i for i, x in enumerate(cs)}
            cm = sorted(cs, key=lambda x: x[1]); rm = {id(x): i for i, x in enumerate(cm)}
            d2 = sum((rp[id(x)] - rm[id(x)]) ** 2 for x in cs)
            rho = 1 - 6 * d2 / (n * (n * n - 1))
            if rho > 0:
                g3[nat] += 1

print('== ②-4 前読み（区間 8＝1883〜1950 の平均・代理は注のとおり〈推〉）')
for nat in NATIONS:
    a = agg[nat]
    if a[0] > 0:
        print(f'{nat}\t籠の費用＞手元の額の人口の割合 f={a[1]/a[0]:.3f}\t最安の籠にも届かない割合={a[2]/a[0]:.3f}\t市場の必要のある人口の割合={a[3]/a[0]:.3f}')
print('== 階級ごとの P（種と 4 国をまとめた 10・50・90 分位）')
for c, v in sorted(P_by_class.items(), key=lambda kv: sorted(kv[1])[len(kv[1]) // 2]):
    v = sorted(v)
    q = lambda t: v[min(len(v) - 1, int(t * len(v)))]
    print(f'{c}\tn={len(v)}\tP10={q(0.1):.3f}\tP50={q(0.5):.3f}\tP90={q(0.9):.3f}')
print('== 予言の元：肉の割合（新の式を基線の値段で解いた値・旧＝基線の買えた量）と新のパンの割合（4 国・種の平均）')
for nat in NATIONS:
    for c in ['農民', '工場労働者', '資本家', '貴族']:
        k = (nat, c)
        if meat_new.get(k):
            mn = sum(meat_new[k]) / len(meat_new[k]); mo = sum(meat_old[k]) / len(meat_old[k]); bn = sum(bread_new[k]) / len(bread_new[k])
            print(f'{nat}\t{c}\t肉 新={mn:.3f}\t旧={mo:.3f}\tパン 新={bn:.3f}')
print('== 家計の市場の量の 新÷旧（区間 8・種の和・値段は基線のまま＝値段の戻りを入れない一次の見込み〈推〉）')
for nat in NATIONS:
    cells = []
    for g in list(E) + ['肉3財']:
        o = sum(qty_old[(nat, k)] for k in MEAT) if g == '肉3財' else qty_old[(nat, g)]
        n_ = sum(qty_new[(nat, k)] for k in MEAT) if g == '肉3財' else qty_new[(nat, g)]
        cells.append(f'{g}={n_/o:.2f}' if o > 0 else f'{g}=-')
    print(nat + '\t' + '\t'.join(cells))
print('== G2・G3 を基線の値段に新の式を当てた紙の数（種の数／' + str(nseed) + '）')
for nat in NATIONS:
    print(f'{nat}\tG2 上の層の肉＞下の層={g2[nat]}\tG3 P と肉の割合の順位の相関＞0={g3[nat]}')

# 肉（加工肉・干物）がパンより高い国×年（nationgood の priceMeanGold の比・同じ行の通貨の比なので単位は消える）
tot = 0; hi_any = 0; hi_both = 0; hi4 = defaultdict(int); n4 = defaultdict(int)
for s in range(1, nseed + 1):
    p = os.path.join(base, f'nationgood_s{s}.tsv')
    if not os.path.exists(p):
        continue
    px = defaultdict(dict)
    for x in rows(p):
        if x['good'] in ('パン', '加工肉', '干物'):
            v = fl(x['priceMeanGold'])
            if v and v > 0:
                px[(x['year'], x['nation'])][x['good']] = v
    for (y, nat), d in px.items():
        if len(d) < 3:
            continue
        tot += 1
        a = d['加工肉'] > d['パン']; b = d['干物'] > d['パン']
        hi_any += a or b; hi_both += a and b
        if nat in NATIONS and y == '1900':
            n4[nat] += 1; hi4[nat] += a and b
print(f'== 肉がパンより高い国×年（{nseed} 種・全ての国×年 {tot} 組）：どちらか={hi_any}（{hi_any/max(tot,1):.3f}）・両方={hi_both}（{hi_both/max(tot,1):.3f}）')
for nat in NATIONS:
    print(f'{nat}\t1900 年に両方がパンより高い種={hi4[nat]}/{n4[nat]}')

# ①-6 の前読み 2：パンの上乗せの根（pstaple の 1900 年・人口で均す）
print('== パンの上乗せ（1900 年・pstaple・人口で均した パン÷(小麦粉＋0.201) と パン÷小麦粉の単位の費用）')
for nat in NATIONS:
    vals = []
    for s in range(1, nseed + 1):
        p = os.path.join(base, f'pstaple_s{s}.tsv')
        if not os.path.exists(p):
            continue
        w = 0.0; a1 = 0.0; a2 = 0.0
        for x in rows(p):
            if x['year'] != '1900' or x['nation'] != nat:
                continue
            k = fl(x['popK']); bp = fl(x['breadPrice']); fp = fl(x['flourPrice']); fu = fl(x['flourUnitCost'])
            if not (k and bp and fp):
                continue
            w += k; a1 += k * bp / (fp + 0.201); a2 += k * (bp / (fu + 0.201) if fu else 0)
        if w > 0:
            vals.append((a1 / w, a2 / w))
    if vals:
        print(f'{nat}\tn={len(vals)}\tパン÷(小麦粉＋0.201)={sum(v[0] for v in vals)/len(vals):.2f}\tパン÷(小麦粉の単位の費用＋0.201)={sum(v[1] for v in vals)/len(vals):.2f}')
