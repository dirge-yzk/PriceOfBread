"""(2257) c350fm の門と世界の数の読み手（事前登録 [6][7]・腕の前に固定）。設計の文書 D:/PoB_work/spare_1205/root1224_bd_money.md の〈10 種で読む物と止める線〉の表を、同じ数え方で基準と腕に当てる。
使い方：python -I -X utf8 fm_read.py <生のフォルダ> <種の起点> [<比べる基準の生> <その種の起点>]
基準を渡すと、比と両側 5% の幅（種を対にしない平均の比・ウェルチの t）を並べ、止める線（1783〜1849 年）を判じる。cearn_s が無ければ人頭税の請求の行を飛ばす（S11）。
数え方：全ての国を nation_s から数える（fiscal_s は 9 国だけ）：支払い率 1 未満＝payRateBelowOneMonths の和・不履行＝sovereignDefaultCumulativeCount の増え・借入＝borrowedMeanPerMonth×3 の和・社会保障の請求だけ fiscal_s の 9 国・借金÷GDP＝nation_s の govDebtStock÷nominalGdpPerYear の国×四半期の上位 1 割の境・段＝nation_s の国×四半期の平均・輸出＝exportsPerClearing の和・港＝builtCapacity の和。10 種の和か、種の中央（表の印のとおり）。"""
import sys, os, math, statistics as st, collections as C
from concurrent.futures import ProcessPoolExecutor
P = ('1783-1807', '1808-49', '1850-1913', '1914-50')
N8 = set('イギリス フランス オーストリア プロイセン ロシア オスマン 日本 アメリカ'.split())
def per(y): return P[0] if y < 1808 else P[1] if y < 1850 else P[2] if y < 1914 else P[3]
def rows(p, cols):
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(c) for c in cols]
        for l in f:
            x = l.rstrip('\r\n').split('\t'); yield [x[i] for i in ix]
def F(s):
    try: return float(s)
    except ValueError: return math.nan
def one(a):
    D, s = a; R = C.defaultdict(float); note = []
    prev = {}
    for y, wel in rows(f'{D}/fiscal_s{s}.tsv', ('year', 'claimWelfarePerMonth')):
        w = F(wel); R['社会保障の請求（9 国）', per(int(y))] += 0 if w != w else w
    q = C.defaultdict(list); lt = C.defaultdict(list); pt = C.defaultdict(list)
    for y, qq, n, r, b, d, debt, g, rg, ex, l, p, pop in rows(f'{D}/nation_s{s}.tsv', ('year', 'quarter', 'nation', 'payRateBelowOneMonths', 'borrowedMeanPerMonth', 'sovereignDefaultCumulativeCount', 'govDebtStock', 'nominalGdpPerYear', 'realGdpPerYear', 'exportsPerClearing', 'landTaxEndShare', 'pollTaxEndShare', 'totalPopulationK')):
        t = per(int(y)); r, b, d, debt, g, rg, ex, l, p, pop = map(F, (r, b, d, debt, g, rg, ex, l, p, pop))
        R['支払い率 1 未満の国×月', t] += 0 if r != r else r; R['借入の和', t] += 0 if b != b else 3 * b; R['国の不履行', t] += 0
        if d > prev.get(n, 0): R['国の不履行', t] += d - prev.get(n, 0); note.append(f'種 {s} 不履行 {y} 年 {n} 四半期 {qq}')
        if d == d: prev[n] = d
        if g > 0 and debt == debt: q[t].append(debt / g)
        if l == l: lt[t].append(l)
        if p == p: pt[t].append(p)
        if ex == ex: R['輸出', t] += ex
        for k, v in (('実質の産出', rg), ('人口（人年千人×4）', pop)):
            if v == v: R[f"{k} {'清' if n == '清' else '清の外の全て'}", t] += v; R[f'{k} 残り 8 国', t] += v if n in N8 else 0
    for t in q:
        z = sorted(q[t]); R['借金÷GDP の上位 1 割の境', t] = z[min(len(z) - 1, int(0.9 * len(z)))]; R['地租の段', t] = st.mean(lt[t]); R['人頭税の段', t] = st.mean(pt[t])
    for y, b, c, g in rows(f'{D}/port_s{s}.tsv', ('year', 'builtCapacity', 'capitalPaidMoneyAtQuarterEnd', 'statePaidMoneyAtQuarterEnd')):
        t = per(int(y)); b, m = F(b), F(c) + F(g)
        if b == b and m == m: R['港の建った量', t] += b; R['港へ払ったお金', t] += m
    p = f'{D}/cearn_s{s}.tsv'
    if os.path.exists(p):
        last = {}; cur = {}; cq = None; seen = set(); known = None
        def close(cq):
            nonlocal last, cur, known
            now = {v[0] for v in cur.values()}
            if known is not None:
                for n in now - known:   # この四半期に現れた国＝建国。前の四半期に同じ州が払っていた請求と比べる
                    rs = [r for r, v in cur.items() if v[0] == n and r in last]
                    a, b = sum(last[r][1] for r in rs), sum(cur[r][1] for r in rs)
                    if rs: note.append(f"種 {s} 建国 四半期 {cq} {last[rs[0]][0]}→{n} 州 {len(rs)} 人頭税の請求 {a:.4g}→{b:.4g}（{b / a - 1 if a else math.nan:+.1%}） 物価水準 {last[rs[0]][2]:.3f}→{cur[rs[0]][2]:.3f}")
            known = now if known is None else known | now; last = cur; cur = {}
        for qq, y, n, r, c, k in rows(p, ('quarter', 'year', 'nation', 'region', 'pollClaimPerMonth', 'costPriceLevel')):
            if qq != cq:
                if cq is not None: close(cq)
                cq = qq
            c, k = F(c), F(k)
            if c != c or k != k: continue
            t = per(int(y)); R['人頭税の請求', t] += c; R['人頭税の請求×物価', t] += c * k; o = cur.get(r); cur[r] = (n, c + (o[1] if o else 0), k)
        close(cq)
    return dict(R), note
def tcrit(df): z = 1.959964; return z + (z**3 + z) / (4 * df) + (5 * z**5 + 16 * z**3 + 3 * z) / (96 * df * df)
def load(D, s0):
    with ProcessPoolExecutor(5) as ex: L = list(ex.map(one, [(D, s) for s in range(s0, s0 + 10)]))
    return [x[0] for x in L], [n for x in L for n in x[1]]
SUM = {'支払い率 1 未満の国×月', '国の不履行', '借入の和', '社会保障の請求（9 国）'}
if __name__ == '__main__':
    A, na = load(sys.argv[1], int(sys.argv[2])); B = None
    if len(sys.argv) > 3: B, nb = load(sys.argv[3], int(sys.argv[4]))
    keys = sorted({k for r in A + (B or []) for k in r}, key=lambda k: (k[0], P.index(k[1])))
    stat = lambda L, k: (sum if k[0] in SUM else st.median)([r.get(k, 0.0) for r in L])
    print('量\t期間\t読み\t腕\t腕の幅' + ('\t基準\t平均の比\t両側5%の幅' if B else ''))
    for k in keys:
        x = [r.get(k, 0.0) for r in A]; l = f"{k[0]}\t{k[1]}\t{'10 種の和' if k[0] in SUM else '種の中央'}\t{stat(A, k):.5g}\t{min(x):.4g}〜{max(x):.4g}"
        if B:
            z = [r.get(k, 0.0) for r in B]; m, vx, vz = st.mean(z), st.variance(x) / 10, st.variance(z) / 10
            if m and vx + vz: l += f"\t{stat(B, k):.5g}\t{st.mean(x) / m:.3f}\t±{tcrit((vx + vz)**2 / ((vx**2 + vz**2) / 9)) * math.sqrt(vx + vz) / abs(m):.3f}"
            else: l += f'\t{stat(B, k):.5g}\t-\t-'
        print(l)
    pr = [(r.get(('人頭税の請求×物価', t), 0) / r[('人頭税の請求', t)] - 1, t) for r in A for t in P if r.get(('人頭税の請求', t))]
    for t in P:
        z = [v for v, u in pr if u == t]
        if z: print(f'Σ請求×物価÷Σ請求−1（基準の生に当てた時だけ予言になる）\t{t}\t種の中央\t{st.median(z):+.1%}\t{min(z):+.1%}〜{max(z):+.1%}')
    print('--- 止める線（1783〜1849 年・値は基線 m2246 から引いて固定・動かさない）')
    pre = lambda n: sum(stat(A, (n, t)) for t in P[:2])
    for n, v, lim in (('支払い率 1 未満の国×月（10 種の和）', pre('支払い率 1 未満の国×月'), 327), ('国の不履行（10 種の和・1 件でも出たら原因を読む）', pre('国の不履行'), 0), ('借入の和（10 種の和）', pre('借入の和'), 4.16e6),
                      ('借金÷GDP の上位 1 割の境 1783-1807（種の中央）', stat(A, ('借金÷GDP の上位 1 割の境', P[0])), 0.464), ('借金÷GDP の上位 1 割の境 1808-49（種の中央）', stat(A, ('借金÷GDP の上位 1 割の境', P[1])), 0.209)):
        print(f"{'破れ' if v > lim else '触れない'}\t{n}\t{v:.5g}\t線 {lim:g}")
    print('--- 出来事'); print('\n'.join(na) or '無し')
