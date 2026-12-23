# (2223) c343cg の紙：清の聖職者と教師の人数、教育の作った量を、基線の生から国の粒で解く（種 1〜10 の平均）。
# 使い方：python -I -X utf8 paper_cg.py <基線の生>
# 人数の模型は設計（root1223_clergypop.md §8・w_clergypop_ref2/b2.py〈固〉）の写し：貴族の測った出生と死だけを入れ、聖職者の出生・出・転落は式から。
#   1 人の支出は基線と同じ（1840 年より後は 1823〜33 年の平均を下回らない）・稼ぎの総額は基線と同じ。
#   設計との違い：分母に凍る産む力を、助走で入った人（大人の女は半分）を混ぜた割合で置く。設計は女 1 割のまま。
# 教育の模型は c341sb/paper_sb.py の写し：国を 1 つの州と見て、値段の日ごとの動きと 2 行（教師・聖職者）の採算を解く。注文の弾力 0.8。
import sys, math, collections
D = sys.argv[1]; QN = '清'; YS = [1790, 1800, 1820, 1830, 1840, 1850, 1870, 1900]; Q = lambda y: (y - 1783) * 4
lo = [0,1,6,11,16,21,31,41,51,61,71]; wd = [1,5,5,5,5,10,10,10,10,10,0]; P = [.03,.1317,.115,.1005,.0903,.1568,.1273,.1025,.077,.0474,.0215]
W = [0 if b == 10 else max(0, min(50, lo[b] + wd[b]) - max(15, lo[b])) / wd[b] for b in range(11)]
mu = []; inf = .035
for b in range(11):
    o = P[b] / wd[b] if b < 10 else 0
    mu.append(max(0, (inf - o) / P[b] - .005)); inf = o
def std(f): return [[P[b]*(.5 if b < 5 else 1-f), P[b]*(.5 if b < 5 else f)] for b in range(11)]
fert = lambda a: 2 * min(sum(W[b]*a[b][0] for b in range(11)), sum(W[b]*a[b][1] for b in range(11)))
idx = lambda a: sum(mu[b]*(a[b][0]+a[b][1]) for b in range(11))
def step(a, br, dr):
    i = idx(a); n = [[a[b][s]*(1-dr*mu[b]/i) for s in (0,1)] for b in range(11)]
    for b in range(10):
        for s in (0,1):
            o = a[b][s]/(12*wd[b]); n[b][s] -= o; n[b+1][s] += o
    n[0][0] += br/2; n[0][1] += br/2; t = sum(map(sum, n)); return [[x/t for x in y] for y in n]
F0 = fert(std(.5))
def fl(x):
    try: return float(x)
    except ValueError: return float('nan')
def rows(t, s, want, key=QN):
    with open(f'{D}/{t}_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(w) for w in want]
        for l in f:
            if key in l:
                v = l.rstrip('\r\n').split('\t'); yield [v[i] if i < len(v) else '' for i in ix]
def run(R, C, f0, N0, S0):
    A = std(f0); B = std(.5); den = fert(A); N = N0; S = S0; o = {0: N}; ex_ = {}; H = []
    for q in range(0, 480):
        m, m1, t, c = R[q, 6], R[q+1, 6], R[q, 't'], R[q, 'c']; b = C[q+1, 0]; bn, dn = b[1]/b[0]/3, b[2]/b[0]/3; tb = td = 0
        for _ in range(3):
            bc = bn*(fert(A)/den)/(fert(B)/F0); dc = dn*idx(A)/idx(B); A = step(A, bc, dc); B = step(B, bn, dn); tb += bc; td += dc
        y = 3*m1[2]; h = (y-(m1[1]-m[1]))/m[0]
        if 160 <= q <= 200: H.append(h)
        if q > 200: h = max(h, sum(H)/len(H))
        S = max(0, S+y-h*N); pc = S/N; av = t[1]/t[0]; cm = c[1]/c[0]; ann = 4*y/N
        ex = .004*max(0, 1-pc/av); anc = .8*(.7*cm+.3*ann); fa = .02*max(0, min(1, (anc-pc)/anc)) if N > .002*t[0] else 0
        ex_[q+1] = ex*N; N *= 1+tb-td-ex-fa; o[q+1] = N
    return o, ex_
def teach(C, ex):   # 聖職者の離脱だけを替える。上＝ほかの入りは今のまま・下＝ほかの入りから、上の層の転落で入る分を最大まで引く
    out = []
    for hi in (1, 0):
        T = C[0, 7][0]; o = {}
        for q in range(0, 480):
            x, c = C[q+1, 7], C[q+1, 6]; oth = max(0, x[3]-c[5]); fall = min(oth, c[6])
            T = max(0, T*(1+(x[1]-x[2]-x[4])/x[0])+oth-(0 if hi else fall)+ex[q+1]); o[q+1] = T
        out.append(o)
    return out
EPS = 0.8; LC = math.log(3.0); LF = math.log(2.0); ADJ = 0.48/30
def soft(P, r):
    u = math.log(P/r); L = LC if u >= 0 else LF; t = u/L; return r*math.exp(L*t/(1+abs(t)**8)**(1/8))
pf = lambda P, m: 0.0 if P <= m else min(1.0, (P-m)/(m*.5))
def solve(P0, D0, wrp, rw):
    P = P0; out = [c*f*pf(P0, m) for c, m, f in rw]; ps = []; os = []
    for mo in range(600):
        for i, (c, m, f) in enumerate(rw): out[i] += .15*(c*f*pf(P, m)-out[i])
        S = sum(o*f for o, (c, m, f) in zip(out, rw)); a = ADJ*(D0*(P/P0)**(-EPS)-S)/(D0*(P/P0)**(-EPS)+S+1e-9)
        for d in range(30): P = soft(P*(1+a), wrp)
        if mo >= 480: ps.append(P); os.append([o*f for o, (c, m, f) in zip(out, rw)])
    n = len(ps); return sum(ps)/n, [sum(o[i] for o in os)/n for i in range(len(rw))]
X = collections.defaultdict(list); m = lambda k: sum(X[k])/len(X[k]) if X[k] else float('nan')
g = lambda k: f'{m(k):.4g}（{min(X[k]):.3g}〜{max(X[k]):.3g}）' if X[k] else '-'
for s in range(1, 11):
    C = collections.defaultdict(lambda: [0.0]*7); R = collections.defaultdict(lambda: [0.0]*3)
    for q, n, c, z, b, d, i, o, e, pm, fm in rows('clsflow', s, ['quarter','nation','classId','sizeK','birthsK','deathsK','moveInK','moveOutK','clergyExitOutK','fallPlacedMiddleK','fallForcedMiddleK']):
        if n == QN and c in '067' and int(q) >= 0:
            u = C[int(q), int(c)]; u[0] = fl(z)
            for k, v in enumerate((fl(b), fl(d), fl(i), fl(o), fl(e), fl(pm)+fl(fm))): u[k+1] += v
    for t, n, c, z, sv, e in rows('class', s, ['time','nation','classId','sizeK','savingsStock','earnedPerMonth']):
        if n != QN or t[0] != 'q': continue
        q = int(t[1:]); c = int(c)
        for k in ([6] if c == 6 else [])+['t']+([] if c in (0,6) else ['c']):
            u = R[q, k]; u[0] += fl(z); u[1] += max(0, fl(sv)); u[2] += fl(e) if e != 'nan' else 0
    N1, S1 = R[0, 6][0], R[0, 6][1]; join = N1-5600.0
    cases = {'今の式・設計の置き方（女 1 割）': (.1, N1, S1), '今の式・助走の入りを混ぜる': ((560+.5*join)/N1, N1, S1),
             'この線・設計の置き方（女 1 割）': (.1, 1000+join, S1-13.8e6), 'この線・助走の入りを混ぜる': ((100+.5*join)/(1000+join), 1000+join, S1-13.8e6)}
    uc2 = {}; pc = {}; fi = collections.defaultdict(lambda: [0, 0])
    for y, n, dq, p, rl in rows('pcost', s, ['year','nation','demandQty','priceDemW','refTimesPlDemW'], '\t教育\t'):
        if n == QN and y.isdigit() and int(y) in YS: pc[int(y)] = [fl(v) for v in (dq, p, rl)]
    for y, n, k, u in rows('recipeout', s, ['year','nation','recipe','unitCostOutW'], '\t教育\t'):   # 作り手ごとの 1 単位の費用（教師の行・聖職者の行）
        if n == QN and int(y) in YS: uc2[int(y), k == '教会の学校'] = fl(u)
    for y, n, gd, c, f in rows('prodcap', s, ['year','ownerNation','good','capacity','lastInputFill'], '\t教育\t'):
        if n == QN and int(y) in YS and fl(f) == fl(f): fi[int(y)][0] += fl(c); fi[int(y)][1] += fl(c)*fl(f)
    for y in YS: X['測', '聖職者', y].append(R[Q(y), 6][0]); X['測', '教師', y].append(C[Q(y), 7][0])
    for lab, a in cases.items():
        o, ex = run(R, C, *a); X[lab, '産む力', 0].append(fert(std(a[0]))/F0); X[lab, '開幕', 0].append(a[1])
        th, tl = teach(C, ex)
        for y in YS:
            X[lab, '聖職者', y].append(o[Q(y)]); X[lab, '教師 上', y].append(th[Q(y)]); X[lab, '教師 下', y].append(tl[Q(y)])
        if lab != 'この線・助走の入りを混ぜる': continue
        for y in YS:
            e = pc[y]; T, N = C[Q(y), 7][0], R[Q(y), 6][0]; ct, cc = uc2[y, False], uc2[y, True]; ft = fi[y][1]/fi[y][0] if fi[y][0] else .9
            X['教育', '値段÷聖職者の費用', y].append(e[1]/cc)
            for tag, t2, n2 in (('今', T, N), ('教師 同じ', T, o[Q(y)]), ('教師 上', th[Q(y)], o[Q(y)]), ('教師 下', tl[Q(y)], o[Q(y)])):
                P2, w = solve(e[1], e[0], e[2], [(5*t2, ct, ft), (2*n2, cc, .95)])
                X['教育', tag+' 値段', y].append(P2); X['教育', tag+' 量', y].append(sum(w)); X['教育', tag+' 聖職者の割合', y].append(w[1]/(2*n2)/.95); X['教育', tag+' 聖職者の量', y].append(w[1])
print('種 1〜10 の平均（最小〜最大）・千人・清・各年の最初の四半期の末')
for lab in ['測']+list(cases):
    print('##', lab, '' if lab == '測' else f'開幕 {g((lab, "開幕", 0))}・凍る産む力÷半々の時 {m((lab, "産む力", 0)):.3f}（出生の倍の上限 {1/m((lab, "産む力", 0)):.2f}）')
    for k in (['聖職者', '教師'] if lab == '測' else ['聖職者', '教師 下', '教師 上']): print('  ', k, ' / '.join(f'{y} {g((lab, k, y))}' for y in YS))
print('## 教育（国を 1 つの州と見た模型。人数は〈この線・助走の入りを混ぜる〉）')
for y in YS:
    print(' ', y, '値段÷聖職者の費用', g(('教育', '値段÷聖職者の費用', y)))
    for t in ('今', '教師 同じ', '教師 上', '教師 下'): print('     ', t, '｜量', g(('教育', t+' 量', y)), '内 聖職者', f"{m(('教育', t+' 聖職者の量', y)):.4g}", '｜聖職者の教える割合', f"{m(('教育', t+' 聖職者の割合', y)):.3f}", '｜値段', f"{m(('教育', t+' 値段', y)):.3f}")
