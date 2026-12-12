# (1826) c246rw 紙の台本：兵の給与の単価を、所得の欄から〈募集の 2 階級の人力の労働の作り手の売れた量×州の労働の値段〉へ置き換えた線の、
#   事前登録 measurements/m1826_20261213_prereg_rw.txt の 4 つの量を、基線の生と腕の生で同じ数え方で並べる（記録だけ・門にしない）。
#   使い方: python -I -X utf8 read_rw.py base=<基線の生> arm=<腕の生> sb=<種の起点 1 か 11>
#   ① fiscal_s の claimSoldierPayPerMonth が、前後 3 か月（前 3・後 3 の 6 つ・自分を除く）の中央の 5 倍を超える国×月の件数を、
#      月の番号（monthIndex・1 始まり＝最初の行は 2）を 3 で割った余り別に数える。中央が 0 以下の月は数えない（母数に入れない）。
#   ② soldiervac_s の recruitWageLaborPriceUnit÷recruitWageEarnedUnit の中央（国×四半期・両方＞0 の行だけ）＝同じ盤面の新÷旧。列が無ければ〈列なし〉。
#   ③ 兵の給与の総額÷名目 GDP（1820・1870・1913）＝Σ国 Σその年の月 claimSoldierPayPerMonth ÷ Σ国（その年の四半期の nation_s nominalGdpPerYear の平均）。種ごとの値の中央。
#   ④ conscripttgt_s の soldierK の和（その年の第 4 四半期・全ての国）と、軍事費の器に当たった国×四半期の数（econLimitK＜manLimitK・seatsK＞0）。
#   エンジンの関数を呼ばない・表を自分で読む。
import csv, os, sys, statistics

args = dict(a.split('=', 1) for a in sys.argv[1:])
BASE, ARM, SB = args['base'], args['arm'], int(args.get('sb', '1'))
SEEDS = range(SB, SB + 10)
YEARS = (1820, 1870, 1913)
csv.field_size_limit(1 << 30)


def fl(x):
    try:
        v = float(x)
        return v if v == v else 0.0
    except Exception:
        return 0.0


def rows(d, table, s):
    p = os.path.join(d, f'{table}{s}.tsv')
    if not os.path.exists(p):
        return None, None
    f = open(p, encoding='utf-8', newline='')
    r = csv.reader(f, delimiter='\t')
    h = next(r)
    return h, r


def spikes(d, s):
    h, r = rows(d, 'fiscal_s', s)
    if h is None:
        return None
    im, ina, ic, iy = h.index('monthIndex'), h.index('nation'), h.index('claimSoldierPayPerMonth'), h.index('year')
    ser = {}
    minm = None
    for row in r:
        if len(row) < len(h):
            continue
        m = int(row[im]); minm = m if minm is None or m < minm else minm
        ser.setdefault(row[ina], {})[m] = (fl(row[ic]), int(row[iy]))
    cnt = [0, 0, 0]; den = [0, 0, 0]
    for nat, sr in ser.items():
        for m, (v, _) in sr.items():
            nb = [sr[k][0] for k in (m - 3, m - 2, m - 1, m + 1, m + 2, m + 3) if k in sr]
            if len(nb) < 6:
                continue
            med = statistics.median(nb)
            if not (med > 0):
                continue
            den[m % 3] += 1
            if v > 5 * med:
                cnt[m % 3] += 1
    return cnt, den, minm, ser


def ratio_new_old(d, s):
    h, r = rows(d, 'soldiervac_s', s)
    if h is None:
        return None
    if 'recruitWageLaborPriceUnit' not in h:
        return '列なし'
    a, b = h.index('recruitWageLaborPriceUnit'), h.index('recruitWageEarnedUnit')
    v = []
    for row in r:
        if len(row) < len(h):
            continue
        x, y = fl(row[a]), fl(row[b])
        if x > 0 and y > 0:
            v.append(x / y)
    return v


def unsold(d, s):
    h, r = rows(d, 'soldiervac_s', s)
    if h is None or 'laborUnsoldShare' not in h:
        return None
    a = h.index('laborUnsoldShare')
    return [fl(row[a]) for row in r if len(row) >= len(h)]


def pay_gdp(d, s, ser):
    h, r = rows(d, 'nation_s', s)
    if h is None or ser is None:
        return None
    iy, ina, ig = h.index('year'), h.index('nation'), h.index('nominalGdpPerYear')
    g = {}
    for row in r:
        if len(row) < len(h):
            continue
        y = int(row[iy])
        if y in YEARS:
            g.setdefault((y, row[ina]), []).append(fl(row[ig]))
    out = {}
    for y in YEARS:
        pay = sum(v for sr in ser.values() for (v, yy) in sr.values() if yy == y)
        gdp = sum(sum(v) / len(v) for (yy, _), v in g.items() if yy == y)
        out[y] = pay / gdp if gdp > 0 else float('nan')
    return out


def ctgt(d, s):
    h, r = rows(d, 'conscripttgt_s', s)
    if h is None:
        return None
    iq, iy, isk, iec, iml, ise = (h.index(c) for c in ('quarter', 'year', 'soldierK', 'econLimitK', 'manLimitK', 'seatsK'))
    sk = {y: 0.0 for y in YEARS}; lastq = {}
    hit = 0; n = 0
    for row in r:
        if len(row) < len(h):
            continue
        y = int(fl(row[iy])); q = int(row[iq])
        n += 1
        if fl(row[iec]) < fl(row[iml]) and fl(row[ise]) > 0:
            hit += 1
        if y in YEARS:
            lastq.setdefault(y, []).append((q, fl(row[isk])))
    for y, v in lastq.items():
        qm = max(q for q, _ in v)
        sk[y] = sum(x for q, x in v if q == qm)
    return sk, hit, n


def side(d, tag):
    C = [0, 0, 0]; D = [0, 0, 0]; mins = set(); rat = []; uns = []; pg = {y: [] for y in YEARS}; sk = {y: 0.0 for y in YEARS}; hit = 0; nq = 0; miss = []
    col = None
    for s in SEEDS:
        sp = spikes(d, s)
        if sp is None:
            miss.append(s); continue
        c, dn, mn, ser = sp
        mins.add(mn)
        for k in range(3):
            C[k] += c[k]; D[k] += dn[k]
        rr = ratio_new_old(d, s)
        if rr == '列なし':
            col = '列なし'
        elif rr:
            rat += rr
        u = unsold(d, s)
        if u:
            uns += u
        p = pay_gdp(d, s, ser)
        if p:
            for y in YEARS:
                pg[y].append(p[y])
        ct = ctgt(d, s)
        if ct:
            for y in YEARS:
                sk[y] += ct[0][y]
            hit += ct[1]; nq += ct[2]
    print(f'[{tag}] {d}  種 {SEEDS.start}..{SEEDS.stop - 1}  欠け {miss}  monthIndex の最小 {sorted(mins)}')
    tot = sum(C)
    print(f'  ① 跳ね（＞前後 3 か月の中央×5）の件数 余り0={C[0]} 余り1={C[1]} 余り2={C[2]} 計={tot}  母数 {D}  余り1の割合={C[1] / tot if tot else 0:.3f}')
    if col == '列なし':
        print('  ② 新÷旧（同じ盤面）: 列なし')
    elif rat:
        rat.sort()
        print(f'  ② 新÷旧（同じ盤面・国×四半期 {len(rat)} 行）: 中央 {statistics.median(rat):.4g}  p10 {rat[len(rat) // 10]:.4g}  p90 {rat[9 * len(rat) // 10]:.4g}')
    if uns:
        uns.sort()
        print(f'  ②′ 人力の労働の売れ残りの割合（国×四半期 {len(uns)} 行）: 中央 {statistics.median(uns):.4g}  p90 {uns[9 * len(uns) // 10]:.4g}')
    for y in YEARS:
        v = pg[y]
        print(f'  ③ {y} 兵の給与÷名目GDP 種の中央 {statistics.median(v) if v else float("nan"):.4g}  （種 {len(v)}）')
    print(f'  ④ 兵の数（千・第 4 四半期の国の和・種の和） ' + '  '.join(f'{y}={sk[y]:.0f}' for y in YEARS) + f'  器に当たった国×四半期 {hit}/{nq}')
    return C


cb = side(BASE, '基線')
ca = side(ARM, '腕')
b1, a1 = cb[1], ca[1]
print(f'予言① 余り1の跳ね 腕÷基線 = {a1}/{b1} = {a1 / b1 if b1 else float("nan"):.3f}（予言：0.1 未満）')
