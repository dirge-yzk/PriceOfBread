# (2263) c351lc の読み手：昇格に掛かる政体の近代度と少数派の割引を消す線。SimCore を読まない（計測の生だけ）。
# 使い方: python -I -X utf8 read_lc.py <生の置き場> <先頭の種> <種の数> [paper]
#   paper＝着手前の生に、m を 1 に替えた時の人数の当てはめ（紙の台本）も出す。cpop_s（州ごと）が無い組（S11）では州の行を飛ばす。
# 読む表：clsflow_s（国×層の流れ）・class_s（国×層の人数と稼ぎ）・scalars_s（政体と教育の法）・cpop_s（州×層の人数と稼ぎ）
import sys, os, collections, statistics as st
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
out = collections.defaultdict(list)   # 名 → 種ごとの値
fill = lambda n: [0.0] * n
for s in range(s0, s0 + ns):
    pol = {}; edu = {}
    for q, n, p, e in rows('scalars', s, ['quarter', 'nation', 'polityCode', 'educationLaw']): pol[int(q), n] = int(p); edu[int(q), n] = int(e)
    # 1) 国×層：昇格の流れと m（国の平均）
    size = {}; promo = {}; yr = {}; sh = {}   # sh＝工場労働者から昇格で抜けた割合＝promoOutK÷(sizeK＋promoOutK)（元が千人以上）
    for q, y, n, c, k, po in rows('clsflow', s, ['quarter', 'year', 'nation', 'classId', 'sizeK', 'promoOutK']):
        q = int(q)
        if q < 0: continue
        size.setdefault((q, n), {})[int(c)] = fl(k); promo[q, n] = promo.get((q, n), 0.0) + fl(po); yr[q] = int(y)
        if int(c) == 2 and fl(k) + fl(po) >= 1.0: sh[q, n] = fl(po) / (fl(k) + fl(po))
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
    # 3) 州：止めて読む線 ア（工場労働者の層が 1 四半期に 1 割を超えて減る州）と紙の当てはめ
    if not os.path.exists(os.path.join(root, f'cpop_s{s}.tsv')): continue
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
        for i in range(5): out[f'行き先が 0 人の州×四半期の割合（%）{NAME[c]} {PER[i]}'].append(100 * Z[i, c][0] / max(1, Z[i, c][1]))
    for key, d in R.items():
        for q in d:
            if q + 1 in d:
                a, b = d[q].get(2, (0, 0))[0], d[q + 1].get(2, (0, 0))[0]
                if a >= 1.0 and b < 0.9 * a: drop[per(yr[q + 1])] += 1; regs.add(key)
    out['止めて読む線ア：工場労働者が 1 四半期に 1 割を超えて減った州の数（1 度でも・元が千人以上）'].append(len(regs))
    for i in range(5): out[f'  その州×四半期の件数 {PER[i]}'].append(drop[i])
    if not paper: continue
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
            for c in PRO: out[f'紙の当てはめ 人数の比 {NAME[c]} {y}（稼ぎは人数の −{eps:g} 乗）'].append(tot[y, c] / max(1e-9, org[y, c]))
    X = collections.defaultdict(lambda: [0.0, 0.0])
    for (n, r, q, c), z in base.items():
        i = per(yr[q])
        if i is not None: X[i, c][0] += z[0] * (z[1] > 1); X[i, c][1] += z[0]
    for c in PRO:
        for i in range(5): out[f'点より上（x＞1）に居る人の割合 {NAME[c]} {PER[i]}'].append(X[i, c][0] / max(1e-9, X[i, c][1]))
print(f'# {root} 種 {s0}〜{s0 + ns - 1}')
print('値の名\t中央\t平均\t標準偏差\t種ごと')
for k, v in out.items():
    print(f'{k}\t{st.median(v):.5g}\t{st.mean(v):.5g}\t{(st.stdev(v) if len(v) > 1 else 0):.3g}\t' + ' '.join(f'{x:.4g}' for x in v))
