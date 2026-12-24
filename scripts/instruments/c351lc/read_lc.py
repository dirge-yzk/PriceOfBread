# (2263) c351lc の読み手：昇格に掛かる政体の近代度と少数派の割引を消す線。SimCore を読まない（計測の生だけ）。
# 使い方: python -I -X utf8 read_lc.py <生の置き場> <先頭の種> <種の数> [paper]
#   paper＝着手前の生に、m を 1 に替えた時の人数の当てはめ（紙の台本）も出す。cpop_s（州ごと）が無い組（S11）では州の行を飛ばす。
# 読む表：clsflow_s（国×層の流れ）・class_s（国×層の人数と稼ぎ）・scalars_s（政体と教育の法）・cpop_s（州×層の人数と稼ぎ）
# (2266) 合流が腕の前に直した所（反証の高 2 件・中）：①scalars_s は大国 9 つの外を年末の四半期しか書かない＝行の無い四半期は直前の行の政体と教育法で補う（前は絶対君主と読んでいた）
#   ②cpop_s は植民地格の州だけ＝その行に〈植民地格の州だけ〉と名乗り、全世界の紙の当てはめ（国×層の平均・低めに出る）を別に出す ③労働者が空く州は merch_s（本土と植民地・M と S11）で読む
#   ④昇格で抜けた割合の上端は行き先 4 つ（研究者の層は休眠）で 1−0.96^4＝15.1%・分母は前の四半期末の人数・割譲の在る国×四半期を除く ⑤種ごとに並べて回す（5 本）
import sys, os, collections, statistics as st
from concurrent.futures import ProcessPoolExecutor
root, s0, ns = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
paper = 'paper' in sys.argv[4:]
POL = [0.1, 0.3, 0.1, 0.5, 0.6, 0.5, 0.7, 0.35, 0.1]   # 消した表（着手前の Meritocracy.PolityModernity・polityCode の順）
MODERN = {3, 4, 7, 8, 9, 10}; PRO = [4, 7, 8, 9]; NAME = {4: '技師', 7: '教師', 8: '官僚', 9: '医者'}
PER = [(1783, 1807), (1808, 1849), (1850, 1899), (1900, 1913), (1914, 1950)]
YEARS = [1790, 1800, 1822, 1850, 1900, 1949]
def per(y):
    for i, (a, b) in enumerate(PER):
        if a <= y <= b: return i
    return None
def rows(t, s, cols):
    f = open(os.path.join(root, f'{t}_s{s}.tsv'), encoding='utf-8')
    h = f.readline().rstrip('\n').split('\t'); ix = [h.index(c) for c in cols]
    for l in f:
        v = l.rstrip('\n').split('\t')
        yield [v[i] for i in ix]
def fl(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if v == v else 0.0
fill = lambda n: [0.0] * n
def one(s):
    out = collections.defaultdict(list)   # 名 → この種の値
    pol = {}; edu = {}
    for q, n, p, e in rows('scalars', s, ['quarter', 'nation', 'polityCode', 'educationLaw']): pol[int(q), n] = int(p); edu[int(q), n] = int(e)
    # 1) 国×層：昇格の流れと m（国の平均）
    size = {}; promo = {}; yr = {}; wk = {}; sh = {}   # sh＝工場労働者から昇格で抜けた割合＝promoOutK÷(sizeK＋promoOutK)（元が千人以上）
    for q, y, n, c, k, po, xo in rows('clsflow', s, ['quarter', 'year', 'nation', 'classId', 'sizeK', 'promoOutK', 'xferOutK']):
        q = int(q)
        if q < 0: continue
        size.setdefault((q, n), {})[int(c)] = fl(k); promo[q, n] = promo.get((q, n), 0.0) + fl(po); yr[q] = int(y)
        if int(c) == 2: wk[q, n] = (fl(k), fl(po), fl(xo))
        if int(c) == 2 and fl(k) + fl(po) >= 1.0: sh[q, n] = fl(po) / (fl(k) + fl(po))
    byn = collections.defaultdict(list)
    for q, n in size: byn[n].append(q)
    for n, qs in byn.items():   # 直前の行の値で補う（最初の行より前は最初の値）
        qs.sort(); have = [q for q in qs if (q, n) in pol]
        if not have: continue
        a, b = pol[have[0], n], edu[have[0], n]
        for q in qs:
            if (q, n) in pol: a, b = pol[q, n], edu[q, n]
            else: pol[q, n] = a; edu[q, n] = b
    hi = [po / wk[q - 1, n][0] for (q, n), (k, po, xo) in wk.items() if xo <= 1e-9 and wk.get((q - 1, n), (0,))[0] >= 1.0]
    out['上端の見張り：昇格で抜けた人÷前の四半期末の工場労働者 が 15.1% を超えた国×四半期の数（割譲の無い時）'].append(sum(v > 0.151 for v in hi))
    out['  同じ割合の最大（%）'].append(100 * max(hi))
    out['止めて読む線ア′（追記 3）：工場労働者から昇格で 1 割を超えて抜けた国×四半期の数'].append(sum(v > 0.10 for v in sh.values()))
    out['  同じく 5% を超えた国×四半期の数'].append(sum(v > 0.05 for v in sh.values()))
    out['  抜けた割合の最大（%）'].append(100 * max(sh.values()))
    for i in range(5): out[f'  抜けた割合の最大（%）{PER[i]}'].append(100 * max([v for (q, n), v in sh.items() if per(yr[q]) == i], default=0))
    P = [fill(5) for _ in range(6)]   # 0 昇格 1 人口 2 m×人口 3 昇格÷m 4 専門職
    cnt = collections.defaultdict(float); lastq = {}
    for q, y in yr.items(): lastq[y] = q
    for (q, n), d in size.items():
        i = per(yr[q]); t = sum(d.values())
        if i is None or t <= 0: continue
        m = min(1.0, POL[pol.get((q, n), 0)] + 0.8 * sum(v for c, v in d.items() if c in MODERN) / t)
        if paper and (q, n) in sh: sh[q, n] /= m
        P[0][i] += promo[q, n]; P[1][i] += t; P[2][i] += m * t; P[3][i] += promo[q, n] / m
        if yr[q] in YEARS and lastq[yr[q]] == q:
            for c in PRO: cnt[yr[q], c] += d.get(c, 0.0)
            cnt[yr[q], 'all'] += t
    if paper:
        out['紙：抜けた割合÷m が 1 割を超える国×四半期の数（人数の戻りを入れない＝多めに出る）'].append(sum(v > 0.10 for v in sh.values()))
        out['紙：抜けた割合÷m の最大（%）'].append(100 * max(sh.values()))
        for i in range(5): out[f'  紙：1 割を超える数 {PER[i]}'].append(sum(v > 0.10 for (q, n), v in sh.items() if per(yr[q]) == i))
    for i in range(5):
        out[f'昇格（人口千人あたり四半期・人）{PER[i]}'].append(1000 * P[0][i] / max(1e-9, P[1][i]))
        out[f'm の平均（人口の重み）{PER[i]}'].append(P[2][i] / max(1e-9, P[1][i]))
        out[f'昇格の流れの 1/m の平均（流れの重み）{PER[i]}'].append(P[3][i] / max(1e-12, P[0][i]))
    for y in YEARS:
        for c in PRO: out[f'世界の人数（千人）{NAME[c]} {y}'].append(cnt[y, c])
        for c in PRO: out[f'世界の人口に対する割合（%・家族を含む）{NAME[c]} {y}'].append(100 * cnt[y, c] / max(1e-9, cnt[y, 'all']))
    # 2) 止めて読む線 イ：専門職 4 層の和の 1 人あたりの稼ぎ÷工場労働者 が 1 を割ったまま 20 四半期続く国
    ser = {}
    for tm, n, y, c, k, e in rows('class', s, ['time', 'nation', 'year', 'classId', 'sizeK', 'earnedPerMonth']):
        if not tm.startswith('q'): continue
        c = int(c)
        if c in PRO or c == 2:
            a = ser.setdefault(n, {}).setdefault(int(tm[1:]), {}); a[c] = (fl(k), fl(e)); 
    long_n = 0; long_1 = collections.Counter(); ratio = collections.defaultdict(lambda: [0.0] * 4)
    for n, d in ser.items():
        best = run = 0; r1 = collections.Counter(); b1 = collections.Counter()
        for q in sorted(d):
            a = d[q]; w = a.get(2, (0, 0)); wy = w[1] / w[0] if w[0] > 1e-3 else 0
            sk = sum(a[c][0] for c in PRO if c in a); se = sum(a[c][1] for c in PRO if c in a)
            low = wy > 0 and sk > 1e-3 and se / sk < wy
            run = run + 1 if low else 0; best = max(best, run)
            i = per(yr.get(q, 0))
            for c in PRO:
                if c not in a: continue
                l = wy > 0 and a[c][0] > 1e-3 and a[c][1] / a[c][0] < wy
                r1[c] = r1[c] + 1 if l else 0; b1[c] = max(b1[c], r1[c])
                if i is not None: z = ratio[i, c]; z[0] += a[c][0]; z[1] += a[c][1]; z[2] += a[c][0] * wy
        long_n += best >= 20
        for c in PRO: long_1[c] += b1[c] >= 20
    out['止めて読む線イ：専門職 4 層の和が労働者の 1 倍を割ったまま 20 四半期続く国の数'].append(long_n)
    for c in PRO:
        out[f'  層ごとの同じ数 {NAME[c]}'].append(long_1[c])
        for i in range(5): out[f'1 人あたりの稼ぎ÷労働者（人数の重み）{NAME[c]} {PER[i]}'].append(ratio[i, c][1] / max(1e-9, ratio[i, c][2]))
    # 2b) 全ての州の工場労働者（merch_s・本土と植民地格）
    if os.path.exists(os.path.join(root, f'merch_s{s}.tsv')):
        pv = {}; pk = {}; low = {'本土': set(), '植民地': set()}; cn = {'本土': set(), '植民地': set()}; dp = {'本土': set(), '植民地': set()}; nq = {'本土': fill(5), '植民地': fill(5)}
        for q, y, n, rg, tr, p, w in rows('merch', s, ['quarter', 'year', 'nation', 'region', 'tier', 'popK', 'workerK']):
            q = int(q); w = fl(w); i = per(int(y)); g = '植民地' if tr == 'Colonial' else '本土'
            if q < 0 or i is None: continue
            if w >= 1.0: cn[g].add((n, rg))
            o = pv.get((n, rg))
            if o and o[0] == q - 1 and o[1] >= 1.0 and w < 0.9 * o[1]: dp[g].add((n, rg)); nq[g][i] += 1
            pv[n, rg] = (q, w); pk[rg] = max(pk.get(rg, 0), w)
            if pk[rg] >= 1.0 and fl(p) >= 1.0 and w < 0.1 * pk[rg]: low[g].add(rg)
        for g in ('本土', '植民地'):
            out[f'全ての州（merch_s）{g}：工場労働者が 1 四半期に 1 割を超えて減った州の数'].append(len(dp[g]))
            out[f'  {g}：数えられる州（労働者が千人以上の四半期がある州）'].append(len(cn[g]))
            out[f'  {g}：人口が千人以上のまま労働者がピークの 1/10 未満になった州の数'].append(len(low[g]))
            for i in range(5): out[f'  {g}：1 割減の州×四半期の件数 {PER[i]}'].append(nq[g][i])
    # 2c) 紙：全世界の人数の比（国×層の平均・国の中の州の散らばりが入らない＝低めに出る）
    if paper:
        G = {0: 0.0, 1: 0.05}; A = collections.defaultdict(lambda: [0.0, 0.0]); base = {}
        for n, d in ser.items():
            for q, a in d.items():
                if q not in yr or (q, n) not in pol or (q, n) not in size: continue
                w = a.get(2, (0, 0)); t = sum(size[q, n].values())
                if w[0] <= 1e-6 or w[1] <= 0 or t <= 0: continue
                m = min(1.0, POL[pol[q, n]] + 0.8 * sum(v for c, v in size[q, n].items() if c in MODERN) / t); pt = 1.5 * w[1] / w[0]; g = G.get(edu[q, n], 1.0)
                for c in PRO:
                    k, e = a.get(c, (0, 0))
                    if k <= 1e-6: continue
                    x = e / k / pt; gg = 1.0 if c in (7, 8) else g; base[n, q, c] = (k, x, 0.04 * w[0] * gg, m); A[n, yr[q] // 10][0] += 0.04 * w[0] * gg * m * min(max(x - 1, 0), 1)
        for (q, n), v in promo.items(): A[n, yr[q] // 10][1] += v
        for eps in (1.0, 2.0):
            tot = collections.defaultdict(float); org = collections.defaultdict(float); ea = collections.defaultdict(lambda: [0.0, 0.0])
            for n, d in ser.items():
                for c in PRO:
                    k1 = None
                    for q in sorted(d):
                        z = base.get((n, q, c))
                        if z is None: k1 = None; continue
                        k, x, cap, m = z
                        if k1 is None: k1 = k
                        y = yr[q]
                        if y in YEARS and lastq.get(y) == q: tot[y, c] += k1; org[y, c] += k
                        aa = A[n, y // 10]; ql = min(1.0, aa[1] / aa[0]) if aa[0] > 0 else 0.0
                        x1 = x * (k / k1) ** eps if k1 > 0 else x; i = per(y)
                        if i is not None: ea[i, c][0] += k1 * x1 * 1.5; ea[i, c][1] += k1
                        nx = base.get((n, q + 1, c))
                        if nx is None: continue
                        pin = cap * ql * m * min(max(x - 1, 0), 1); ex = 0.03 * max(0, 1 - x) * k
                        pin1 = cap * ql * min(max(x1 - 1, 0), 1); ex1 = 0.03 * max(0, 1 - x1) * k1
                        k1 = max(1e-9, k1 * max(0.0, (nx[0] - pin + ex) / k) + pin1 - ex1)
            for y in YEARS:
                for c in PRO: out[f'紙・全世界（国の平均）人数の比 {NAME[c]} {y}（稼ぎは人数の −{eps:g} 乗）'].append(tot[y, c] / max(1e-9, org[y, c]))
            for c in PRO: out[f'紙・全世界（国の平均）稼ぎ÷労働者 {NAME[c]} {PER[0]}（−{eps:g} 乗）'].append(ea[0, c][0] / max(1e-9, ea[0, c][1]))
    # 3) 植民地格の州だけ（cpop_s は植民地格の州の行しか書かない）：止めて読む線 ア（工場労働者の層が 1 四半期に 1 割を超えて減る州）と紙の当てはめ
    if not os.path.exists(os.path.join(root, f'cpop_s{s}.tsv')): return dict(out)
    R = {}
    for q, y, n, r, c, k, e in rows('cpop', s, ['quarter', 'year', 'nation', 'region', 'classId', 'popK', 'earnedSettlePerQuarter']):
        q = int(q)
        if q < 0: continue
        a = R.setdefault((n, r), {}).setdefault(q, {}); c = int(c); o = a.get(c, (0.0, 0.0)); a[c] = (o[0] + fl(k), o[1] + fl(e)); yr[q] = int(y)
    drop = fill(5); regs = set(); can = set(); Z = collections.defaultdict(lambda: [0, 0])   # Z＝労働者が千人以上の州×四半期のうち行き先が 0 人の数
    for key, d in R.items():
        for q, a in d.items():
            i = per(yr[q])
            if a.get(2, (0, 0))[0] < 1.0 or i is None: continue
            can.add(key)
            for c in PRO: Z[i, c][0] += a.get(c, (0, 0))[0] <= 1e-9; Z[i, c][1] += 1
    out['  線アの数えられる州の数（労働者が千人以上の四半期がある州＝線アの天井）'].append(len(can))
    for c in PRO:
        for i in range(5): out[f'植民地格の州だけ：行き先が 0 人の州×四半期の割合（%）{NAME[c]} {PER[i]}'].append(100 * Z[i, c][0] / max(1, Z[i, c][1]))
    for key, d in R.items():
        for q in d:
            if q + 1 in d:
                a, b = d[q].get(2, (0, 0))[0], d[q + 1].get(2, (0, 0))[0]
                if a >= 1.0 and b < 0.9 * a: drop[per(yr[q + 1])] += 1; regs.add(key)
    out['植民地格の州だけ・記録：旧の線ア：工場労働者が 1 四半期に 1 割を超えて減った州の数（1 度でも・元が千人以上）'].append(len(regs))
    for i in range(5): out[f'  その州×四半期の件数 {PER[i]}'].append(drop[i])
    for y in YEARS:   # 世界の数と並べる元（この線の予言 [7] の表は植民地格の州だけ）
        for c in PRO: out[f'植民地格の州の人数（千人）{NAME[c]} {y}'].append(sum(d[lastq[y]].get(c, (0, 0))[0] for d in R.values() if lastq.get(y) in d))
    if not paper: return dict(out)
    # 紙の当てはめ：読み書き×就学×少数派の積 q は、国の昇格の実測÷Σ州・層 0.04×m×人数×教育の門×min(x−1,1) から逆に出す（国×10 年の比の和）
    G = {0: 0.0, 1: 0.05}
    A = collections.defaultdict(lambda: [0.0, 0.0]); base = {}
    for (n, r), d in R.items():
        for q, a in d.items():
            if (q, n) not in pol: continue
            w = a.get(2, (0, 0)); t = sum(v[0] for v in a.values())
            if w[0] <= 1e-6 or w[1] <= 0 or t <= 0: continue
            m = min(1.0, POL[pol[q, n]] + 0.8 * sum(v[0] for c, v in a.items() if c in MODERN) / t); pt = 1.5 * w[1] / w[0]
            g = G.get(edu[q, n], 1.0)
            for c in PRO:
                k, e = a.get(c, (0, 0))
                if k <= 1e-6: continue
                x = e / k / pt; gg = 1.0 if c in (7, 8) else g
                base[n, r, q, c] = (k, x, 0.04 * w[0] * gg, m)
                A[n, yr[q] // 10][0] += 0.04 * w[0] * gg * m * min(max(x - 1, 0), 1)
    for (q, n), v in promo.items(): A[n, yr[q] // 10][1] += v
    for eps in (1.0, 2.0):
        tot = collections.defaultdict(float); org = collections.defaultdict(float)
        for (n, r), d in R.items():
            for c in PRO:
                k1 = None
                for q in sorted(d):
                    z = base.get((n, r, q, c))
                    if z is None: k1 = None; continue
                    k, x, cap, m = z
                    if k1 is None: k1 = k
                    y = yr[q]
                    if y in YEARS and lastq.get(y) == q: tot[y, c] += k1; org[y, c] += k
                    aa = A[n, y // 10]; ql = min(1.0, aa[1] / aa[0]) if aa[0] > 0 else 0.0
                    nx = base.get((n, r, q + 1, c))
                    if nx is None: continue
                    pin = cap * ql * m * min(max(x - 1, 0), 1); ex = 0.03 * max(0, 1 - x) * k
                    x1 = x * (k / k1) ** eps if k1 > 0 else x
                    pin1 = cap * ql * min(max(x1 - 1, 0), 1); ex1 = 0.03 * max(0, 1 - x1) * k1
                    k1 = max(1e-9, k1 * max(0.0, (nx[0] - pin + ex) / k) + pin1 - ex1)
        for y in YEARS:
            for c in PRO: out[f'紙の当てはめ（植民地格の州だけ）人数の比 {NAME[c]} {y}（稼ぎは人数の −{eps:g} 乗）'].append(tot[y, c] / max(1e-9, org[y, c]))
    X = collections.defaultdict(lambda: [0.0, 0.0])
    for (n, r, q, c), z in base.items():
        i = per(yr[q])
        if i is not None: X[i, c][0] += z[0] * (z[1] > 1); X[i, c][1] += z[0]
    for c in PRO:
        for i in range(5): out[f'点より上（x＞1）に居る人の割合 {NAME[c]} {PER[i]}'].append(X[i, c][0] / max(1e-9, X[i, c][1]))
    return dict(out)
def main():
    out = collections.defaultdict(list)
    with ProcessPoolExecutor(5) as ex:
        for o in ex.map(one, range(s0, s0 + ns)):
            for k, v in o.items(): out[k] += v
    print(f'# {root} 種 {s0}〜{s0 + ns - 1}')
    print('値の名\t中央\t平均\t標準偏差\t種ごと')
    for k, v in out.items():
        print(f'{k}\t{st.median(v):.5g}\t{st.mean(v):.5g}\t{(st.stdev(v) if len(v) > 1 else 0):.3g}\t' + ' '.join(f'{x:.4g}' for x in v))
if __name__ == '__main__': main()
