# (2313) c361ff 食の代金を先に残す線の読み手。引数＝腕の生 基線の生 種の始 種の終 [gate]。gate なら狙いの量の門の破れで終了 1。
# 門（狙いの量・f2_s の国×四半期の行ごと）：W1 注文に取られて代金に足りない額 ordHeldShortMoney ≦ 食の代金 foodBillMoney×1e-9。W2 unmetOrdHeldQty＝0。
#   列が無い・行が無い・代金の和が 0・頼んだ額の和が 0・取った額の和が 0・払った額の和が 0・数でない値も破れ（何も数えていない生と、注文を常に 0 にした形で通さない）。
#   この門が見るのは〈注文が食の代金を取りすぎない事〉だけ。残しすぎ（代金を 2 倍で引く・自給の分も残す）は単体の G1・G3・G5 が見る。代金はエンジンの値を受け取る＝代金の式の誤りも、この門には見えない（単体の手の式が見る）。
# ほかの行は記録だけ：組どうし（同じ番号の種を対にしない）で、基線の平均・腕の平均・比・両側 5% の幅（基線との比）と、種ごとの値を並べる。
# 期は年の札（1784＝1783 年第 4 四半期から）。capvan_s は種 11〜20 に無い＝その行は欠け。
import sys, os, math, collections, statistics as st
from concurrent.futures import ProcessPoolExecutor
PER = (('1784〜99', 1784, 1799), ('1800〜15', 1800, 1815), ('1816〜49', 1816, 1849), ('全期', 1784, 1949)); YE = (1829, 1849, 1913)
FF = ('ordWantMoney', 'ordHeldMoney', 'ordPaidMoney', 'ordFoodCutMoney', 'foodBillMoney', 'ordHeldShortMoney', 'unmetOrdHeldQty', 'unmetBillMetQty', 'unmetBillMetStockQty', 'unmetFarmerQty', 'unmetWorkerQty', 'unmetServantQty', 'inputZeroN', 'inputZeroNoOrdN', 'restartN', 'restartNoOrdN')
def rows(p, cols):
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = [h.index(c) if c in h else -1 for c in cols]; m = max(ix) + 1
        for l in f:
            c = l.rstrip('\n').split('\t', m); yield [c[i] if i >= 0 else None for i in ix]
def num(x):
    try: v = float(x)
    except (TypeError, ValueError): return 0.0
    return v if math.isfinite(v) else 0.0
def one(a):
    d, s = a; O = collections.defaultdict(float); bad = []; n = 0; mx = (0.0, ''); uo = 0.0; tot = [0.0] * 4; has = False
    P = lambda y: [k for k, lo, hi in PER if lo <= y <= hi]
    for y, q, na, un, nd, *v in rows(f'{d}/f2_s{s}.tsv', ('year', 'q', 'nation', 'unmetFoodQty', 'marketNeedQty') + FF):
        n += 1; has = has or v[0] is not None
        for k in P(int(y)):
            O['食べ足りない量 ' + k] += num(un)
            if na == 'スペイン': O['食べ足りない量 スペイン ' + k] += num(un)
        if v[0] is None: continue
        w = []
        for c, x in zip(FF, v):
            try: z = float(x)
            except ValueError: z = math.nan
            if not math.isfinite(z): bad.append(f'{y} 年・通しの四半期 {q}・{na} {c}={x}'); z = 0.0
            w.append(z)
        tot[0] += w[0]; tot[1] += w[4]; tot[2] += w[1]; tot[3] += w[2]; uo += w[6]
        r = w[5] / w[4] if w[4] > 0 else (math.inf if w[5] > 0 else 0.0)
        if r > mx[0]: mx = (r, f'{y} 年・通しの四半期 {q}・{na}')
        for k in P(int(y)):
            for c, z in zip(FF, w):
                if c.endswith(('Qty', 'N')): O[c + ' ' + k] += z
    for ph, q, y, na, c, z, f in rows(f'{d}/clsflow_s{s}.tsv', ('phase', 'quarter', 'year', 'nation', 'className', 'sizeK', 'deathsFamineK')):
        if ph == '1' or q == '-1': continue
        for k in P(int(y)):
            for g in ('世界', 'スペイン', '清'):
                if g == '世界' or na == g:
                    O[f'飢えの死 {g} {k}'] += num(f)
                    if c == '工場労働者': O[f'飢えの死 {g}の工場労働者 {k}'] += num(f)
            if c == '農民': O['飢えの死 世界の農民 ' + k] += num(f)
    F = collections.defaultdict(lambda: [0.0, 0.0])
    for q, y, na, p, fm, g in rows(f'{d}/nation_s{s}.tsv', ('quarter', 'year', 'nation', 'populationK', 'foodMetShare', 'realGdpPerYear')):
        y = int(y)
        for k in P(y):
            for x in ('世界', 'スペイン', '清'):
                if x == '世界' or na == x: t = F[f'食の充足 {x} {k}']; t[0] += num(p) * num(fm); t[1] += num(p)
        if y in YE and int(q) % 4 == 3:
            O[f'実質の産出 世界 {y - 1} 年末'] += num(g)
            if na == '清': O[f'実質の産出 清 {y - 1} 年末'] += num(g)
    for k, (a_, b_) in F.items(): O[k] = a_ / b_ if b_ else math.nan
    for y, mk in rows(f'{d}/region_s{s}.tsv', ('year', 'stapleProducedPerMonth')):
        for k in P(int(y)): O['主食の産出 ' + k] += 3 * num(mk)
    if os.path.exists(f'{d}/capvan_s{s}.tsv'):
        for y, v in rows(f'{d}/capvan_s{s}.tsv', ('year', 'lkN')):
            for k in P(int(y)): O['止まった作り手×月 ' + k] += num(v)
    return dict(O), (has, n, mx, uo, tot, bad)
if __name__ == '__main__':
    A, B, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]); gate = sys.argv[5:] == ['gate']; R = range(s0, s1 + 1)
    with ProcessPoolExecutor(4) as ex: a, b = (list(ex.map(one, [(d, s) for s in R])) for d in (A, B))
    print(f'腕 {A}・基線 {B}・種 {s0}〜{s1}'); hit = False
    for nm, X in (('腕', a), ('基線', b)):
        for s, (_, (has, n, mx, uo, tot, bad)) in zip(R, X):
            why = [] if has else ['列が無い']
            if has:
                if not n: why.append('行が無い')
                if bad: why.append(f'数でない値 {len(bad)} 件（{bad[0]}）')
                if not tot[1] > 0: why.append('食の代金の和が 0')
                if not tot[0] > 0: why.append('頼んだ注文の額の和が 0')
                if not tot[2] > 0: why.append('取った額の和が 0')
                if not tot[3] > 0: why.append('払った額の和が 0')
                if mx[0] > 1e-9: why.append('W1 の破れ')
                if uo != 0: why.append('W2 の破れ')
            if nm == '腕' and why: hit = True
            print(f'門（狙いの量）{nm} 種 {s}：行 {n}・W1 足りない額÷食の代金の最大 {mx[0]:.2e}（{mx[1] or "-"}）・W2 取られて食べ足りない量 {uo:.6g}・取った額÷頼んだ額 {tot[2] / tot[0] if tot[0] > 0 else 0:.3f}・払った額÷取った額 {tot[3] / tot[2] if tot[2] > 0 else 0:.3f}・' + ('★' + '・'.join(why) if why else '通る'))
    print('門のまとめ：' + ('★腕が破れ＝採らない' if hit else '腕は W1・W2 とも通る'))
    A_, B_ = [x[0] for x in a], [x[0] for x in b]
    print('記録（組どうし・対にしない・採否に使わない）\t基線の平均\t腕の平均\t腕÷基線\t両側 5% の幅（基線との比）\t基線の種ごと\t腕の種ごと')
    for k in list(dict.fromkeys([*B_[0], *A_[0]])):
        x, y = [r[k] for r in A_ if k in r], [r[k] for r in B_ if k in r]; f = lambda v: ' '.join(f'{z:.4g}' for z in v)
        if len(x) < 2 or len(y) < 2: print(k, f'{st.mean(y):.6g}' if y else '欠け', f'{st.mean(x):.6g}' if x else '欠け', '-', '-', f(y), f(x), sep='\t'); continue
        my = st.mean(y); w = 2.101 * math.sqrt((st.variance(x) + st.variance(y)) / len(y)); r = st.mean(x) / my if my else math.nan
        print(k, f'{my:.6g}', f'{st.mean(x):.6g}', f'{r:.4f}' + ('*' if abs(st.mean(x) - my) > w else ''), f'{w / my:.3f}' if my else '-', f(y), f(x), sep='\t')
    sys.exit(1 if gate and hit else 0)
