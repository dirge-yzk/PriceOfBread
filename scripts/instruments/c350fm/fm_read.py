"""(2257) c350fm の門と世界の数の読み手（事前登録 [6][7]・腕の前に固定）。設計の文書 D:/PoB_work/spare_1205/root1224_bd_money.md の〈10 種で読む物と止める線〉の表を、同じ数え方で基準と腕に当てる。
使い方：python -I -X utf8 fm_read.py <生のフォルダ> <種の起点> [<比べる基準の生> <その種の起点> [<S11 の生> <種の起点> <S11 の基準の生> <その種の起点>]]
8 つ渡すと、最後に合わせた 20 種の比と 20 種で計算し直した幅を足す（事前登録の追記 2）。腕は新しい式（物価を掛ける）・基準は旧い式と読む。
基準を渡すと、比と両側 5% の幅（種を対にしない平均の比・ウェルチの t）を並べ、止める線（1783〜1849 年）を判じる。cearn_s が無ければ人頭税の請求の行を飛ばす（S11）。
数え方：全ての国を nation_s から数える（fiscal_s は 9 国だけ）：支払い率 1 未満＝payRateBelowOneMonths の和・不履行＝sovereignDefaultCumulativeCount の増え・借入＝borrowedMeanPerMonth×3 の和・社会保障の請求だけ fiscal_s の 9 国・借金÷GDP＝nation_s の govDebtStock÷nominalGdpPerYear の国×四半期の上位 1 割の境・段＝nation_s の国×四半期の平均・輸出＝exportsPerClearing の和・港＝builtCapacity の和。10 種の和か、種の中央（表の印のとおり）。"""
import sys, os, math, statistics as st, collections as C
from concurrent.futures import ProcessPoolExecutor
P = ('1783-1807', '1808-49', '1850-1913', '1914-50')
E0 = '1783-1849'; PX = (P[0], P[1], E0, P[2], P[3])   # E0＝前の 2 期間の和（和で読む量だけ）
POLL, WELF, MASS = 0.15, 0.6, 0.85   # 人頭税と社会保障の 1 人あたりの額（係数の値）・大衆の割合（近似）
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
    D, s, new = a; R = C.defaultdict(float); note = []; S = {}; dfl = []; steps = []
    prev = {}
    q = C.defaultdict(list); lt = C.defaultdict(list); pt = C.defaultdict(list)
    for y, qq, n, r, b, d, debt, g, rg, ex, l, p, pop, sol, pl, ss, dt, it, sf, pay in rows(f'{D}/nation_s{s}.tsv', ('year', 'quarter', 'nation', 'payRateBelowOneMonths', 'borrowedMeanPerMonth', 'sovereignDefaultCumulativeCount', 'govDebtStock', 'nominalGdpPerYear', 'realGdpPerYear', 'exportsPerClearing', 'landTaxEndShare', 'pollTaxEndShare', 'totalPopulationK', 'soldierK', 'priceLevel', 'socialSecurityEndShare', 'directTaxNetMeanPerMonth', 'interestMeanPerMonth', 'shortfallMeanPerMonth', 'payRateMeanShare')):
        t = per(int(y)); r, b, d, debt, g, rg, ex, l, p, pop = map(F, (r, b, d, debt, g, rg, ex, l, p, pop))
        R['支払い率 1 未満の国×月', t] += 0 if r != r else r; R['借入の和', t] += 0 if b != b else 3 * b; R['国の不履行', t] += 0
        # 国×四半期の控え：[年, 直接税の手取り, 利払い, 不足（借りる前）, 借入, 支払い率, 人口, 段, 失った人頭税（下で cearn_s から書き直す）, 物価, 近似か]。不足と借入は四半期の月平均
        ap = POLL * p * (pop - F(sol)); k = F(pl)
        S[n, int(qq)] = [int(y), F(dt), F(it), F(sf), b, F(pay), pop, F(ss), ap * (1 - k), k, True]
        if d > prev.get(n, 0): R['国の不履行', t] += d - prev.get(n, 0); dfl.append((n, int(qq))); note.append(f'種 {s} 不履行 {y} 年 {n} 四半期 {qq}')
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
        last = {}; cur = {}; cq = None; known = None; pc = C.defaultdict(float); pk = {}
        def close(cq):
            nonlocal last, cur, known
            now = {v[0] for v in cur.values()}
            if known is not None:
                for n in now - known:   # この四半期に現れた国＝建国。前の四半期に同じ州が払っていた請求と比べる
                    rs = [r for r, v in cur.items() if v[0] == n and r in last]
                    a, b = sum(last[r][1] for r in rs), sum(cur[r][1] for r in rs)
                    if rs and a: steps.append((int(cq), b / a - 1))
                    if rs: note.append(f"種 {s} 建国 四半期 {cq} {last[rs[0]][0]}→{n} 州 {len(rs)} 人頭税の請求 {a:.4g}→{b:.4g}（{b / a - 1 if a else math.nan:+.1%}） 物価水準 {last[rs[0]][2]:.3f}→{cur[rs[0]][2]:.3f}")
            known = now if known is None else known | now; last = cur; cur = {}
        for qq, y, n, r, c, k in rows(p, ('quarter', 'year', 'nation', 'region', 'pollClaimPerMonth', 'costPriceLevel')):
            if qq != cq:
                if cq is not None: close(cq)
                cq = qq
            c, k = F(c), F(k)
            if c != c or k != k: continue
            t = per(int(y)); R['人頭税の請求', t] += c; R['人頭税の請求×物価', t] += c * k; pc[n, int(qq)] += c; pk[n, int(qq)] = k; o = cur.get(r); cur[r] = (n, c + (o[1] if o else 0), k)
        close(cq)
        for i, k in pk.items():   # 失った人頭税＝新しい式の請求×(1/物価−1)
            if i in S and k > 0: S[i][8:11] = [pc[i] * (1 / k - 1), k, False]
    for m, y, n, wel in rows(f'{D}/fiscal_s{s}.tsv', ('monthIndex', 'year', 'nation', 'claimWelfarePerMonth')):
        w = F(wel); t = per(int(y)); R['社会保障の請求（9 国）', t] += 0 if w != w else w
        v = S.get((n, max(0, (int(m) - 4) // 3)))   # 月 13〜24＝四半期 3〜6
        if v and w > 0 and v[7] > 1e-6: R['社会保障の請求が正の国×月（9 国）', t] += 1; R['うち歳入の枠に当たった国×月（9 国）', t] += w < 0.98 * WELF * (v[9] if new else 1) * v[7] * MASS * v[6]
    for n, t in [k for k in R if k[0].startswith(('実質の産出', '人口', '人頭税の請求', '輸出', '港'))]:
        if t in P[:2]: R[n, E0] += R[n, t]
    return dict(R), note, S, dfl, steps
def tcrit(df): z = 1.959964; return z + (z**3 + z) / (4 * df) + (5 * z**5 + 16 * z**3 + 3 * z) / (96 * df * df)
def load(D, s0, new):
    with ProcessPoolExecutor(5) as ex: L = list(ex.map(one, [(D, s, new) for s in range(s0, s0 + 10)]))
    return [x[0] for x in L], [n for x in L for n in x[1]], [(s0 + i, x[2], x[3], x[4]) for i, x in enumerate(L)]
SUM = {'支払い率 1 未満の国×月', '国の不履行', '借入の和', '社会保障の請求（9 国）', '社会保障の請求が正の国×月（9 国）', 'うち歳入の枠に当たった国×月（9 国）'}
def ratio(x, z):
    m, vx, vz = st.mean(z), st.variance(x) / len(x), st.variance(z) / len(z)
    if not (m and vx + vz): return None
    return st.mean(x) / m, tcrit((vx + vz)**2 / (vx**2 / (len(x) - 1) + vz**2 / (len(z) - 1))) * math.sqrt(vx + vz) / abs(m)
def win(S, n, q): return [S[n, i] for i in range(q - 7, q + 1) if (n, i) in S]   # 不履行の四半期を含む 8 四半期
def defaults(X, XB):
    """不履行の原因の読み（追記 2）：8 四半期に失った人頭税の和÷不足の和が 0.5 以上なら〈歳入の減りから〉。1850 年より前だけが止める線。手取りの幅（同じ国・同じ期間・基準の 8 四半期の平均）は記録。"""
    band = C.defaultdict(list); bad = 0
    want = {n for _, _, d, _ in X for n, _ in d}
    for _, S, _, _ in XB or []:
        for n, q in S:
            if n in want:
                w = win(S, n, q)
                if len(w) == 8: band[n, per(S[n, q][0])].append(st.mean(v[1] for v in w))
    for s, S, d, _ in X:
        for n, q in d:
            w = win(S, n, q); y = S[n, q][0]; lost, sf, br = (3 * sum(v[i] for v in w if v[i] == v[i]) for i in (8, 3, 4)); tax, it, pay = (st.mean(v[i] for v in w) for i in (1, 2, 5))
            b = band.get((n, per(y))); h = lost / sf if sf > 0 else math.nan; stop = y < 1850 and (h >= 0.5 or h != h); bad += stop
            print(f"{'止める＝歳入の減りから（不足が読めない時もこちら）' if stop else '歳入の減りでない' if y < 1850 else '記録だけ'}\t種 {s} {y} 年 {n} 四半期 {q}\t四半期の数 {len(w)}\t手取り/月 {tax:.4g}（基準の幅 {f'{min(b):.4g}〜{max(b):.4g}' if b else '無し'}）\t利払い/月 {it:.4g}\t支払い率 {pay:.3f}\t借入の和 {br:.4g}\t不足の和 {sf:.4g}\t失った人頭税の和 {lost:.4g}{'（近似）' if w[-1][10] else ''}\t÷不足 {h:.3f}")
    print(f'1850 年より前で〈歳入の減りから〉：{bad} 件')
if __name__ == '__main__':
    A, na, XA = load(sys.argv[1], int(sys.argv[2]), True); B = XB = None
    if len(sys.argv) > 3: B, nb, XB = load(sys.argv[3], int(sys.argv[4]), False)
    keys = sorted({k for r in A + (B or []) for k in r}, key=lambda k: (k[0], PX.index(k[1])))
    stat = lambda L, k: (sum if k[0] in SUM else st.median)([r.get(k, 0.0) for r in L])
    print('量\t期間\t読み\t腕\t腕の幅' + ('\t基準\t平均の比\t両側5%の幅' if B else ''))
    for k in keys:
        x = [r.get(k, 0.0) for r in A]; l = f"{k[0]}\t{k[1]}\t{'10 種の和' if k[0] in SUM else '種の中央'}\t{stat(A, k):.5g}\t{min(x):.4g}〜{max(x):.4g}"
        if B:
            v = ratio(x, [r.get(k, 0.0) for r in B]); l += f'\t{stat(B, k):.5g}' + (f'\t{v[0]:.3f}\t±{v[1]:.3f}' if v else '\t-\t-')
        print(l)
    pr = [(r.get(('人頭税の請求×物価', t), 0) / r[('人頭税の請求', t)] - 1, t) for r in A for t in P if r.get(('人頭税の請求', t))]
    for t in P:
        z = [v for v, u in pr if u == t]
        if z: print(f'Σ請求×物価÷Σ請求−1（基準の生に当てた時だけ予言になる）\t{t}\t種の中央\t{st.median(z):+.1%}\t{min(z):+.1%}〜{max(z):+.1%}')
    print('--- 止める線（1783〜1849 年・値は基線 m2246 から引いて固定・動かさない）')
    pre = lambda n: sum(stat(A, (n, t)) for t in P[:2])
    for n, v, lim in (('支払い率 1 未満の国×月（10 種の和）', pre('支払い率 1 未満の国×月'), 327), ('国の不履行（10 種の和・1 件でも出たら原因を読む）', pre('国の不履行'), 0), ('借入の和（10 種の和）', pre('借入の和'), 4.16e6),
                      ('借金÷GDP の上位 1 割の境 1783-1807（種の中央）', stat(A, ('借金÷GDP の上位 1 割の境', P[0])), 0.464), ('借金÷GDP の上位 1 割の境 1808-49（種の中央）', stat(A, ('借金÷GDP の上位 1 割の境', P[1])), 0.209)):
        print(f"{('原因を下で読む' if n.startswith('国の不履行') else '破れ') if v > lim else '触れない'}\t{n}\t{v:.5g}\t線 {lim:g}")
    print('--- 国の不履行の原因の読み'); defaults(XA, XB)
    z = [v for _, S, _, u in XA for q, v in u if q < 267]   # 四半期 267＝1850 年の頭
    print('--- 建国の四半期の人頭税の請求の段差（1850 年より前）'); print(f'{len(z)} 件' + (f' 中央 {st.median(z):+.1%} 幅 {min(z):+.1%}〜{max(z):+.1%}・±2% の外 {sum(abs(v) > 0.02 for v in z)} 件' if z else ''))
    print('--- 出来事'); print('\n'.join(na) or '無し')
    if len(sys.argv) > 7:
        A2, _, X2 = load(sys.argv[5], int(sys.argv[6]), True); B2, _, Y2 = load(sys.argv[7], int(sys.argv[8]), False)
        print('--- 合わせた 20 種（種を対にしない平均の比・幅は 20 種で計算し直した両側 5%。〈動いた〉＝2 つの組が同じ向きで、20 種の比が幅の外）'); print('量\t期間\tM の比\tS11 の比\t20 種の比\t20 種の幅\t読み')
        for k in keys:
            if k[0].startswith('人頭税の請求'): continue   # S11 に請求の表が無い
            g = lambda L: [r.get(k, 0.0) for r in L]
            u, v, w = ratio(g(A), g(B)), ratio(g(A2), g(B2)), ratio(g(A + A2), g(B + B2))
            if u and v and w: print(f"{k[0]}\t{k[1]}\t{u[0]:.3f}\t{v[0]:.3f}\t{w[0]:.3f}\t±{w[1]:.3f}\t{('増えた' if w[0] > 1 else '減った') if (u[0] - 1) * (v[0] - 1) > 0 and abs(w[0] - 1) > w[1] else '見分けられない'}")
        print('--- S11 の国の不履行の原因の読み（請求の表が無いので失った額は 0.15×段×兵を除く人口×(1−値段の水準) の近似・記録だけ）'); defaults(X2, Y2)
