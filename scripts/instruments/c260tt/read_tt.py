# (1881) c260tt 運びの目標の線の記録の台本（基線の生・腕の生・種の起点を引数で受ける）。
# 使い方: python -I -X utf8 read_tt.py <基線の生> [<腕の生>] [--seed0 1] [--seeds 10]
#   基線だけ: 紙の予言（基線の生から目標の新しい形を推す）。腕も渡す: 腕の実測と、同じ数え方の基線を並べる。
# エンジンの関数は呼ばない（表だけを読む）。数は全て〈記録〉＝門にしない。
import csv, sys, os, statistics as st
from collections import defaultdict

csv.field_size_limit(10**9)
args = [a for a in sys.argv[1:]]
seed0, nseeds = 1, 10
if '--seed0' in args: i = args.index('--seed0'); seed0 = int(args[i + 1]); del args[i:i + 2]
if '--seeds' in args: i = args.index('--seeds'); nseeds = int(args[i + 1]); del args[i:i + 2]
BASE = args[0]; ARM = args[1] if len(args) > 1 else None
SEEDS = list(range(seed0, seed0 + nseeds))
PORTCAP_TO_THROUGHPUT = 1.0   # Coefficients.p05_port_insurance.cs:12（既定・腕で変えない）
SIX = ['プロイセン', 'アメリカ', 'ロシア', 'イギリス', '清', '日本']
BALTIC = ['スウェーデン', 'ロシア', 'プロイセン', 'デンマーク']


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


def g(x): return 'nan' if x is None or x != x else f'{x:.4g}'


def read_dir(d):
    R = {}
    for s in SEEDS:
        tn = {}   # (year, nation) -> row
        for r in rows(d, 'trnation', s): tn[(int(r['year']), r['nation'])] = r
        # 州の取り分と潜在量（港の州だけ）から国の潜在量の和を推す：Σpot＝pot_r÷share_r（取り分の最大の港）
        share = {}
        yq = defaultdict(int)
        for r in rows(d, 'region', s):
            q = int(r['quarter']); y = int(r['year']); yq[y] = max(yq[y], q)
            share[(q, r['nation'], r['region'])] = (fl(r.get('regionShareEnd')), fl(r.get('transportCapEnd')))
        pot = {}; best = {}; thr = defaultdict(list); gate = defaultdict(int)
        for r in rows(d, 'port', s):
            q = int(r['quarter']); y = int(r['year']); n = r['nation']
            t = fl(r['tradeThrottleIndex']); thr[y].append(t)
            if r['congestedGate'] == '1': gate[y] += 1
            sh, cap = share.get((q, n, r['region']), (None, None))
            p = fl(r['tradePotentialWeight']); pc = fl(r['portCapacityEnd'])
            if sh is None or sh < 1e-6 or p is None: continue
            k = (q, n)
            if k not in best or sh > best[k][0]: best[k] = (sh, p / sh, cap, pc)
        for k, (sh, tot, cap, pc) in best.items(): pot[k] = (tot, sh, cap, pc)
        rail = defaultdict(float)
        ustr = defaultdict(float)
        for r in rows(d, 'trrail', s):
            rail[int(r['year'])] += fl(r['railTrackEnd']) or 0.0
            if r['nation'] == 'アメリカ': ustr[int(r['year'])] += fl(r['railTrackEnd']) or 0.0
        gdp = {}
        for r in rows(d, 'nation', s):
            y = int(r['year']); q = int(r['quarter'])
            if q == yq.get(y): gdp[(y, r['nation'])] = fl(r['nominalGdpPerYear'])
        cross = defaultdict(float)
        for r in rows(d, 'trroute', s):
            if r['sellerNation'] == r['buyerNation']: continue
            v = fl(r['valueGoldPerYear']) or 0.0; y = int(r['year'])
            cross[(y, r['sellerNation'])] += v; cross[(y, r['buyerNation'])] += v
        pay = {}; spikes = 0
        for r in rows(d, 'soldiervac', s):
            v = fl(r.get('seatPayRate')); n = r['nation']
            if v is not None and v > 0 and n in pay and pay[n] > 0 and (v / pay[n] >= 2 or v / pay[n] <= 0.5): spikes += 1
            if v is not None: pay[n] = v
        R[s] = dict(ustr=ustr, tn=tn, pot=pot, yq=yq, thr=thr, gate=gate, rail=rail, gdp=gdp, cross=cross, spikes=spikes)
    return R


def potsum_year(D, s, y, n, qsel='end'):
    yq = D[s]['yq'];
    if y not in yq: return None
    v = D[s]['pot'].get((yq[y], n))
    return v


def burden_est(D, s, y, n):
    v = potsum_year(D, s, y, n); r = D[s]['tn'].get((y, n))
    if v is None or r is None: return None
    tot, sh, cap, pc = v; ship = fl(r.get('shipCapacityEnd'))
    if cap is None or pc is None or ship is None: return None
    eff = cap - PORTCAP_TO_THROUGHPUT * pc
    if not (eff > 1e-9): return None
    nat = eff / sh
    return max(0.0, ship / nat - 1.0)


def report(name, D, other=None):
    print(f'## {name}（種 {SEEDS[0]}〜{SEEDS[-1]}）')
    print('[1] 1784 年の国ごと（種の中央）：旧の目標 railTargetIndex・脅威の倍・推した潜在量の和 Σpot・推した船の負担 b・新の目標の推し Σpot×(1+b)・新÷旧（推）・年末の海運の容量')
    for n in SIX:
        old = []; thm = []; ps = []; bs = []; nt = []; ship = []
        for s in SEEDS:
            r = D[s]['tn'].get((1784, n));
            if r is None: continue
            o = fl(r['railTargetIndex']); nt0 = fl(r.get('railTargetNoThreatIndex'))
            old.append(o); thm.append(o / nt0 if o and nt0 else None); ship.append(fl(r.get('shipCapacityEnd')))
            v = potsum_year(D, s, 1784, n); b = burden_est(D, s, 1784, n)
            if v: ps.append(v[0])
            bs.append(b)
            if v and b is not None: nt.append(v[0] * (1 + b))
        mo, mn = med(old), med(nt)
        print(f'  {n}\t旧 {g(mo)}\t脅威の倍 {g(med(thm))}\tΣpot {g(med(ps))}\tb {g(med(bs))}\t新(推) {g(mn)}\t新÷旧(推) {g(mn / mo if mo == mo and mo else None)}\t容量 {g(med(ship))}')
    print('[2] 脅威の倍の中央（61 国×種）：', end='')
    for y in (1784, 1800, 1850, 1900, 1913):
        xs = []
        for s in SEEDS:
            for (yy, n), r in D[s]['tn'].items():
                if yy != y: continue
                o = fl(r['railTargetIndex']); nt0 = fl(r.get('railTargetNoThreatIndex'))
                xs.append(o / nt0 if o and nt0 else None)
        print(f' {y} {g(med(xs))}', end='')
    print()
    print('[3] 港の律速率（港×四半期）の中央・0.9 未満の割合：', end='')
    for y in (1784, 1850, 1900):
        xs = [x for s in SEEDS for x in D[s]['thr'].get(y, []) if x is not None]
        print(f' {y} 中央 {g(med(xs))}・0.9 未満 {g(sum(1 for x in xs if x < 0.9) / len(xs) if xs else None)}', end='')
    print()
    print('[4] 港の拡張の門が開いた港×四半期の数（種の平均）：', end='')
    for y in (1784, 1850, 1900, 1913):
        print(f' {y} {g(st.mean(D[s]["gate"].get(y, 0) for s in SEEDS))}', end='')
    print()
    print('[5] 鉄道の総延長（世界の railTrackEnd の和・種の平均）：', end='')
    for y in (1850, 1870, 1890, 1913):
        print(f' {y} {g(st.mean(D[s]["rail"].get(y, 0.0) for s in SEEDS))}', end='')
    print()
    print('[6] 英÷露の海運の容量（種の中央）：', end='')
    for y in (1850, 1875, 1900):
        xs = []
        for s in SEEDS:
            a = D[s]['tn'].get((y, 'イギリス')); b = D[s]['tn'].get((y, 'ロシア'))
            if a and b:
                va, vb = fl(a.get('shipCapacityEnd')), fl(b.get('shipCapacityEnd'))
                xs.append(va / vb if va is not None and vb else None)
        print(f' {y} {g(med(xs))}', end='')
    print()
    print('[7] 交易の開放度の中央（国の越境の成約の額÷名目 GDP・国×種）：', end='')
    for y in (1820, 1850, 1900):
        xs = []
        for s in SEEDS:
            for (yy, n), v in D[s]['gdp'].items():
                if yy == y and v and v > 0: xs.append(D[s]['cross'].get((y, n), 0.0) / v)
        print(f' {y} {g(med(xs))}', end='')
    print()
    print(f'[8] 兵の給与（seatPayRate）の四半期の 2 倍以上・半分以下の跳ねの件数（全種の和）：{sum(D[s]["spikes"] for s in SEEDS)}')
    print('[9] バルト海の国の潜在量の和（推）の年の中の四半期の最小÷最大（1784〜1913 年の中央・種の中央）・腕の列 targetMonthMinMaxShare の中央：')
    for n in BALTIC:
        xs = []; cs = []
        for s in SEEDS:
            yq = D[s]['yq']; P = D[s]['pot']
            for y in range(1784, 1914):
                if y not in yq: continue
                vals = [P[(q, n)][0] for q in range(yq[y] - 3, yq[y] + 1) if (q, n) in P]
                if len(vals) == 4 and max(vals) > 0: xs.append(min(vals) / max(vals))
                r = D[s]['tn'].get((y, n))
                if r is not None and 'targetMonthMinMaxShare' in r: cs.append(fl(r['targetMonthMinMaxShare']))
        print(f'  {n}\t推 {g(med(xs))}\t列 {g(med(cs)) if cs else "列なし"}')
    s1 = SEEDS[0]
    print(f'[10] 陸の道の運賃の取り分（種 {s1}・世界の freightPaidLandPart÷freightPaid）：', end='')
    for y in (1800, 1850, 1880, 1913):
        a = b = 0.0
        for (yy, n), r in D[s1]['tn'].items():
            if yy == y: a += fl(r['freightPaidLandPartGoldPerYear']) or 0.0; b += fl(r['freightPaidGoldPerYear']) or 0.0
        print(f' {y} {g(a / b if b > 0 else None)}', end='')
    print()
    print('[12] 史実の桁の線（記録・種の中央）：英の海運の容量 1850÷1800', end='')
    xs = []
    for s in SEEDS:
        a = D[s]['tn'].get((1850, 'イギリス')); b = D[s]['tn'].get((1800, 'イギリス'))
        if a and b:
            va, vb = fl(a.get('shipCapacityEnd')), fl(b.get('shipCapacityEnd'))
            xs.append(va / vb if va is not None and vb else None)
    print(f' {g(med(xs))}（線 0.19〜19）', end='')
    for y in (1850, 1900):
        xs = []
        for s in SEEDS:
            tot = sum(fl(r.get('shipCapacityEnd')) or 0.0 for (yy, n), r in D[s]['tn'].items() if yy == y)
            a = D[s]['tn'].get((y, 'イギリス'))
            xs.append((fl(a.get('shipCapacityEnd')) or 0.0) / tot if a and tot > 0 else None)
        print(f'・英の世界の海運の取り分 {y} {g(med(xs))}', end='')
    tr = []
    for s in SEEDS:
        a = D[s]['ustr'].get(1913); b = D[s]['rail'].get(1913, 0.0)
        tr.append(a / b if a is not None and b > 0 else None)
    print(f'・米の世界の線路の取り分 1913 {g(med(tr))}（線 0.037〜1）')
    print('[13] 運賃の受け取り÷支払い（freightReceived÷freightPaid・種の中央）：', end='')
    for n in ('イギリス', 'プロイセン', 'ロシア'):
        for y in (1850, 1900):
            xs = []
            for s in SEEDS:
                r = D[s]['tn'].get((y, n))
                if r:
                    a, b = fl(r.get('freightReceivedGoldPerYear')), fl(r.get('freightPaidGoldPerYear'))
                    xs.append(a / b if a is not None and b else None)
            print(f' {n}{y} {g(med(xs))}', end='')
    print()
    cols = ['inlandPotentialShare', 'targetMonthMinMaxShare', 'throttleMeanShare', 'portGateOpenCount', 'throttleInlandMeanShare', 'throttlePortMeanShare']
    has = any(c in r for s in SEEDS for r in list(D[s]['tn'].values())[:1] for c in cols)
    if has:
        print('[11] 腕の足した列の中央（国×種）：', end='')
        for y in (1784, 1850, 1900):
            print(f' {y}:', end='')
            for c in cols:
                print(f' {c} {g(med([fl(r.get(c)) for s in SEEDS for (yy, n), r in D[s]["tn"].items() if yy == y]))}', end='')
        print()


B = read_dir(BASE)
report('基線 ' + BASE, B)
if ARM:
    A = read_dir(ARM)
    report('腕 ' + ARM, A)
    print('## 腕÷基線：1784 年の海運の容量（種の中央）')
    for n in SIX:
        xs = []
        for s in SEEDS:
            a = A[s]['tn'].get((1784, n)); b = B[s]['tn'].get((1784, n))
            if a and b:
                va, vb = fl(a.get('shipCapacityEnd')), fl(b.get('shipCapacityEnd'))
                xs.append(va / vb if va is not None and vb else None)
        print(f'  {n}\t{g(med(xs))}')
