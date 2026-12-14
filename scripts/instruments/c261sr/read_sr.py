# (1885) c261sr 船の買いの減耗の埋め（海運の容量の不動点を目標へ）の記録の台本（基線の生・腕の生・種の起点を引数で受ける）。
# 使い方: python -I -X utf8 read_sr.py <基線の生> [<腕の生>] [--seed0 1] [--seeds 10]
#   基線だけ: 紙の予言（基線の生から推す）。腕も渡す: 腕の実測と、同じ数え方の基線を並べる（腕÷基線）。
# エンジンの関数は呼ばない（表だけを読む）。数は [9]（史実の桁の線＝門・作者 2026-11-16 ①）のほかは全て〈記録〉＝門にしない。
# 読む表: trnation・port・osolve・region・trrail・nation・trroute（全て measurements/m1849_s11_tables.txt にある）。
import csv, sys, os, statistics as st
from collections import defaultdict

csv.field_size_limit(10**9)
args = list(sys.argv[1:])
seed0, nseeds = 1, 10
if '--seed0' in args: i = args.index('--seed0'); seed0 = int(args[i + 1]); del args[i:i + 2]
if '--seeds' in args: i = args.index('--seeds'); nseeds = int(args[i + 1]); del args[i:i + 2]
BASE = args[0]; ARM = args[1] if len(args) > 1 else None
SEEDS = list(range(seed0, seed0 + nseeds))
YEARS = (1784, 1850, 1900)
R_, D_ = 0.15, 0.02   # Coefficients.p04_trade.cs:70 TransportBuildRate・:67 TransportDecay（既定・腕で変えない）
OLD_FP = R_ / (1 - (1 - R_) * (1 - D_))   # 旧の不動点の倍（0.898）
RAIL_FP = R_ / (1 - (1 - R_ + D_) * (1 - D_))   # 鉄道の形（候補 (b)）の不動点の倍（1.018）


def rows(d, t, s):
    p = os.path.join(d, f'{t}_s{s}.tsv')
    if not os.path.exists(p): return
    with open(p, encoding='utf-8', newline='') as f:
        yield from csv.DictReader(f, delimiter='\t')


def fl(x):
    try:
        v = float(x); return v if v == v else None
    except (TypeError, ValueError): return None


def med(xs):
    xs = [x for x in xs if x is not None]
    return st.median(xs) if xs else float('nan')


def mean(xs):
    xs = [x for x in xs if x is not None]
    return st.mean(xs) if xs else float('nan')


def g(x): return 'nan' if x is None or x != x else f'{x:.4g}'


def read_dir(d):
    R = {}
    for s in SEEDS:
        tn = {}
        for r in rows(d, 'trnation', s): tn[(int(r['year']), r['nation'])] = r
        ports = set(); built = defaultdict(int); gate = defaultdict(int)
        for r in rows(d, 'port', s):
            ports.add((r['nation'], r['region'])); y = int(r['year'])
            if (fl(r.get('builtCapacity')) or 0) > 0: built[y] += 1; built['all'] += 1
            if r['congestedGate'] == '1': gate[y] += 1
        yq = defaultdict(int); reg = defaultdict(list)
        for r in rows(d, 'region', s):
            q = int(r['quarter']); y = int(r['year']); yq[y] = max(yq[y], q)
            if y in YEARS: reg[(q, y)].append((r['nation'], r['region'], fl(r.get('regionShareEnd')), fl(r.get('transportCapEnd')), fl(r.get('tradeThrottleEnd'))))
        os_ = {r['nation']: r for r in rows(d, 'osolve', s)}
        rail = defaultdict(float)
        for r in rows(d, 'trrail', s): rail[(int(r['year']), r['nation'])] += fl(r['railTrackEnd']) or 0.0
        gdp = {}
        for r in rows(d, 'nation', s):
            y = int(r['year'])
            if y in YEARS and int(r['quarter']) == yq.get(y): gdp[(y, r['nation'])] = fl(r['nominalGdpPerYear'])
        cross = defaultdict(float)
        for r in rows(d, 'trroute', s):
            y = int(r['year'])
            if y not in YEARS or r['sellerNation'] == r['buyerNation']: continue
            v = fl(r['valueGoldPerYear']) or 0.0
            cross[(y, r['sellerNation'])] += v; cross[(y, r['buyerNation'])] += v
        if not os.path.exists(os.path.join(d, f'trroute_s{s}.tsv')): cross = None   # 表が無い生（a11 ほか）は開放度を nan にする
        R[s] = dict(tn=tn, ports=ports, built=built, gate=gate, yq=yq, reg=reg, os=os_, rail=rail, gdp=gdp, cross=cross)
    return R


def inland_bind(D, s, y):
    """【推】港でない州のうち船の側（shipEff）が縛る割合：州の容量÷(国の年末の海運の容量×州の取り分) の比が、国の港でない州の最大の比の 0.995 倍以上なら船の側。
    船の負担 b は表に無い＝国の中で船が縛る州の比は同じ 1÷(1＋b)＝最大の比で代える（国に船が縛る州が 1 つも無いと全てを船と数える＝上に偏る）。港の容量は港でない州で 0 と置く。
    戻り値＝(船が縛る州の数, 港でない州の数, 船が縛る州の律速の平均, 陸が縛る州の律速の平均, 予言の上界の律速の平均＝船が縛る州だけ ×1÷0.898〔1 で止める〕)。"""
    q = D[s]['yq'].get(y)
    if q is None: return None
    byn = defaultdict(list)
    for (n, rg, sh, cap, thr) in D[s]['reg'].get((q, y), []):
        if (n, rg) in D[s]['ports']: continue
        ship = fl(D[s]['tn'].get((y, n), {}).get('shipCapacityEnd'))
        if sh is None or cap is None or thr is None or ship is None or not (sh > 1e-9) or not (ship > 1e-9): continue
        byn[n].append((cap / (ship * sh), thr))
    nb = nt = 0; ts, tl, tp = [], [], []; u0 = u1 = 0
    for n, xs in byn.items():
        m = max(x for x, _ in xs)
        for x, t in xs:
            nt += 1
            u0 += t < 1.0
            if x >= 0.995 * m: nb += 1; ts.append(t); tp.append(min(1.0, t / OLD_FP)); u1 += t / OLD_FP < 1.0
            else: tl.append(t); tp.append(t); u1 += t < 1.0
    return nb, nt, mean(ts), mean(tl), mean(tp), u0, u1


def report(name, D):
    print(f'## {name}（種 {SEEDS[0]}〜{SEEDS[-1]}）')
    for col in ('shipFillShare', 'throttleInlandMeanShare', 'throttlePortMeanShare', 'portGateOpenCount'):
        print(f'[1] {col} の中央（国×種）：', end='')
        for y in YEARS:
            print(f' {y} {g(med([fl(r.get(col)) for s in SEEDS for (yy, n), r in D[s]["tn"].items() if yy == y]))}', end='')
        print()
    print('[2] 港の拡張の門が開いた港×四半期（種の平均）：' + ''.join(f' {y} {g(mean([D[s]["gate"].get(y, 0) for s in SEEDS]))}' for y in YEARS))
    print('[3] 港の拡張の件数（port_s の builtCapacity＞0 の港×四半期・種の平均）：全期 ' + g(mean([D[s]['built'].get('all', 0) for s in SEEDS]))
          + ''.join(f'・{y} {g(mean([D[s]["built"].get(y, 0) for s in SEEDS]))}' for y in YEARS))
    print('[4] 開幕の海運の容量（osolve の teCapacityAfterStock）÷計器の目標（teTargetPredStock）の中央（国×種・目標＞0）：'
          + g(med([(fl(r['teCapacityAfterStock']) or 0) / fl(r['teTargetPredStock']) for s in SEEDS for r in D[s]['os'].values() if (fl(r['teTargetPredStock']) or 0) > 0])))
    z = sum(1 for s in SEEDS for r in D[s]['tn'].values() if ((fl(r['freightPaidGoldPerYear']) or 0) - (fl(r['freightPaidDomesticGoldPerYear']) or 0)) <= 0)
    print(f'[5] 越境の運賃が 0 の国×年（全種の和）：{z}')
    print('[6] 交易の開放度の中央（越境の成約の額÷名目 GDP・国×種）：', end='')
    for y in YEARS[1:]:
        if any(D[s]['cross'] is None for s in SEEDS): print(f' {y} nan（trroute の表が無い）', end=''); continue
        print(f' {y} {g(med([D[s]["cross"].get((y, n), 0.0) / v for s in SEEDS for (yy, n), v in D[s]["gdp"].items() if yy == y and v and v > 0]))}', end='')
    print()
    print('[7] 鉄道の総延長（世界の railTrackEnd の和・種の平均）と清÷普（種の中央）：', end='')
    for y in (1850, 1900, 1913):
        tot = mean([sum(v for (yy, n), v in D[s]['rail'].items() if yy == y) for s in SEEDS])
        qp = [D[s]['rail'].get((y, '清'), 0.0) / D[s]['rail'][(y, 'プロイセン')] for s in SEEDS if D[s]['rail'].get((y, 'プロイセン'), 0) > 0]
        print(f' {y} 和 {g(tot)}・清÷普 {g(med(qp))}', end='')
    print()
    print('[8]【推】港でない州のうち船の側が縛る割合・律速の平均（船／陸）・船の容量を 1÷0.898 倍にした時の律速の平均の上界・律速＜1 の港でない州の数（今→船の容量を 1÷0.898 倍にした時）：')
    for y in YEARS:
        xs = [inland_bind(D, s, y) for s in SEEDS]; xs = [x for x in xs if x]
        nb = sum(x[0] for x in xs); nt = sum(x[1] for x in xs)
        print(f'  {y}\t船が縛る {nb}/{nt}（{g(nb / nt if nt else None)}）\t律速 船 {g(mean([x[2] for x in xs]))}・陸 {g(mean([x[3] for x in xs]))}\t上界の律速の平均 {g(mean([x[4] for x in xs]))}	律速＜1 の州 今 {sum(x[5] for x in xs)}→上界の下 {sum(x[6] for x in xs)}')
    # [9] 史実の桁の線（門・作者 2026-11-16 ①）：c260tt/read_tt.py [12] の頭と同じ数え方（英の年末の海運の容量 1850÷1800・種の中央・線 0.19〜19）。
    xs = []
    for s in SEEDS:
        a = D[s]['tn'].get((1850, 'イギリス')); b = D[s]['tn'].get((1800, 'イギリス'))
        if a and b:
            va, vb = fl(a.get('shipCapacityEnd')), fl(b.get('shipCapacityEnd'))
            xs.append(va / vb if va is not None and vb else None)
    m9 = med(xs)
    v9 = 'nan' if m9 is None or m9 != m9 else ('内' if 0.19 <= m9 <= 19 else '外')
    print(f'[9] 史実の桁の線（門）：英の海運の容量 1850÷1800 の中央 {g(m9)}（線 0.19〜19・Mitchell 約 1.9 倍）→ 線の{v9}')
    # [10] 1 の下への貼り付き（反証役の低②）：港でない州×年末の四半期のうち律速が 0.999 以上 1 未満の数と、1 ちょうど以上の数（全種の和）。
    print('[10] 港でない州の律速の 1 の下への貼り付き（年末の四半期・全種の和）：', end='')
    for y in YEARS:
        near = one = tot = 0
        for s in SEEDS:
            q = D[s]['yq'].get(y)
            if q is None: continue
            for (n, rg, sh, cap, thr) in D[s]['reg'].get((q, y), []):
                if (n, rg) in D[s]['ports'] or thr is None: continue
                tot += 1; near += 0.999 <= thr < 1.0; one += thr >= 1.0
        print(f' {y} 0.999〜1 未満 {near}・1 以上 {one}／{tot}', end='')
    print()
    return


print(f'# 紙の数：旧の不動点の倍 r÷(1−(1−r)(1−d))＝{OLD_FP:.6f}・候補 (a)〈沈んだ分＋r×(目標−月の初めの容量)〉＝1・候補 (b)〈鉄道の形〉＝{RAIL_FP:.6f}・(a)÷旧＝{1 / OLD_FP:.6f}')
B = read_dir(BASE)
report('基線', B)
if ARM:
    A = read_dir(ARM)
    report('腕', A)
    print('## 腕÷基線：開幕の海運の容量（osolve の teCapacityAfterStock・国×種の中央）：', end='')
    xs = []
    for s in SEEDS:
        for n, r in A[s]['os'].items():
            b = B[s]['os'].get(n)
            if b and (fl(b['teCapacityAfterStock']) or 0) > 0: xs.append((fl(r['teCapacityAfterStock']) or 0) / fl(b['teCapacityAfterStock']))
    print(g(med(xs)))
