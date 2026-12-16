#!/usr/bin/env python3
"""opjump（lx 2026-12-16）の集計。使い方：agg_oj.py <runs のフォルダ> <出力のフォルダ>
腕＝runs の下の <腕>_q<四半期> フォルダ。種＝その下の s<N>。
出所：ins/（計器 pxgoods・class・stock・factory）・mk/market.tsv（砂場の市場の記録）・fl/flows.tsv（砂場の移りの記録）・wo/wo_nation.tsv（腕 3 の記録）。"""
import csv, glob, math, os, re, statistics, sys

RUNS, OUT = sys.argv[1], sys.argv[2]
ARM_ORDER = ['W20', 'A3F', 'W20F', 'A3FK', 'A3FKU']
INS9 = ['清', 'ロシア', 'オスマン', 'フランス', 'イギリス', 'プロイセン', 'オーストリア', '日本', 'アメリカ']
NAT5 = ['清', 'オスマン', '日本', 'フランス', 'イギリス']
YEARS = list(range(1783, 1798))
TIERS = ['原料', '中間', '最後', '役務', '資本財', '労働']
MID4 = ['綿布', '製材', '小麦粉', '帆布']
RAW5 = ['綿花', '木', '麦', '麻', '染料']
csv.field_size_limit(10 ** 9)


def rows(path):
    with open(path, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        hdr = next(r)
        for x in r:
            yield dict(zip(hdr, x))


def num(s):
    try:
        return float(s)
    except (TypeError, ValueError):
        return math.nan


def q(vals, p):
    v = sorted(x for x in vals if not math.isnan(x))
    if not v:
        return math.nan
    k = (len(v) - 1) * p
    lo, hi = math.floor(k), math.ceil(k)
    return v[lo] + (v[hi] - v[lo]) * (k - lo)


def mmm(vals):
    v = [x for x in vals if not math.isnan(x)]
    if not v:
        return (math.nan,) * 3
    return statistics.median(v), min(v), max(v)


def fmt(x):
    if isinstance(x, float):
        return 'nan' if math.isnan(x) else f'{x:.6g}'
    return str(x)


def write(name, hdr, data):
    with open(os.path.join(OUT, name), 'w', encoding='utf-8', newline='\n') as f:
        f.write('\t'.join(hdr) + '\n')
        for r in data:
            f.write('\t'.join(fmt(x) for x in r) + '\n')


def lg(a, b):
    return abs(math.log(b / a)) if a > 0 and b > 0 and not math.isnan(a) and not math.isnan(b) else math.nan


os.makedirs(OUT, exist_ok=True)
arms = {}
for d in sorted(glob.glob(os.path.join(RUNS, '*_q*'))):
    arm = os.path.basename(d).split('_q')[0]
    ss = {}
    for sd in glob.glob(os.path.join(d, 's*')):
        if os.path.exists(os.path.join(sd, 'done.txt')):
            ss[int(os.path.basename(sd)[1:])] = sd
    if ss:
        arms[arm] = dict(sorted(ss.items()))
ARMS = [a for a in ARM_ORDER if a in arms]


def ins(sd, s, t):
    return os.path.join(sd, 'ins', f'{t}_s{s}.tsv')


class Acc:
    """項目 -> 種ごとの値の列。"""
    def __init__(self):
        self.d = {}

    def put(self, k, v):
        self.d.setdefault(k, []).append(v)

    def out(self, arm):
        return [[arm, *k, len(v), *mmm(v)] for k, v in self.d.items()]


def chain_moves(series, labels_prev, k):
    """series: key -> {label: value}。k 番目の動き（k=0：q0÷助走の最後）。"""
    out = []
    for key, d in series.items():
        if k == 0:
            ws = sorted(int(t[1:]) for t in d if t.startswith('w'))
            a = d.get(f'w{ws[-1]}') if ws else d.get(labels_prev)
        else:
            a = d.get(f'q{k - 1}')
        b = d.get(f'q{k}')
        if a is None or b is None:
            continue
        out.append(lg(a, b))
    return [x for x in out if not math.isnan(x)]


def put_moves(acc, label, series, prev_label=None):
    ms = {k: chain_moves(series, prev_label, k) for k in range(8)}
    allm = [x for k in range(8) for x in ms[k]]
    rest = [x for k in range(2, 8) for x in ms[k]]
    for nm, v in [('q0（÷助走の最後）', ms[0]), ('q1', ms[1]), ('q2〜q7', rest), ('q0〜q7 通し', allm)]:
        acc.put((label, nm, '中央値'), q(v, .5))
        acc.put((label, nm, '90百分位'), q(v, .9))
        acc.put((label, nm, '数'), float(len(v)))


# ---- 1：値段の跳ね（pxgoods＝warmprobe と同じ作り）と 2：内訳（market.tsv・全財）----
t1, t2, judge_px = [], [], {}
for arm in ARMS:
    a1, a2 = Acc(), Acc()
    for s, sd in arms[arm].items():
        ser = {}
        for r in rows(ins(sd, s, 'pxgoods')):
            if num(r['activeRegions']) > 0:
                ser.setdefault((r['nation'], r['goodName']), {})[r['time']] = num(r['priceMean'])
        put_moves(a1, '値段（消費の財・pxgoods）', ser)
        bynat, bytier, alls = {}, {}, {}
        # 段の札：記録は国を読んだ順に「原料」を埋めたので、早い行で「中間」と付いた原料がある。どこかで「原料」と付いた財は全て「原料」にする。
        rawset = {r['good'] for r in rows(os.path.join(sd, 'mk', 'market.tsv')) if r['tier'] == '原料'}
        for r in rows(os.path.join(sd, 'mk', 'market.tsv')):
            if r['good'] in rawset:
                r['tier'] = '原料'
            if r['good'] == '__ship' or not (num(r['activeRegions']) > 0):
                continue
            v = num(r['priceMean'])
            key = (r['nation'], r['good'])
            alls.setdefault(key, {})[r['label']] = v
            bynat.setdefault(r['nation'], {}).setdefault(key, {})[r['label']] = v
            bytier.setdefault(r['tier'], {}).setdefault(key, {})[r['label']] = v
        put_moves(a2, '全財', alls)
        for t, sr in bytier.items():
            put_moves(a2, '段：' + t, sr)
        for n, sr in bynat.items():
            put_moves(a2, '国：' + n, sr)
    t1 += a1.out(arm)
    t2 += a2.out(arm)
    judge_px[arm] = a1.d
write('1_price_moves.tsv', ['腕', '項目', '範囲', '統計', '種の数', '中央値', '最小', '最大'], t1)
write('2_price_moves_breakdown.tsv', ['腕', '内訳', '範囲', '統計', '種の数', '中央値', '最小', '最大'], t2)

# ---- 3：量の跳ね（階級の人数・層の貯蓄の和・兵・国庫・船腹・凍った港）----
t3, t3b = [], []
for arm in ARMS:
    a = Acc()
    frozen = {}
    for s, sd in arms[arm].items():
        size, sav = {}, {}
        for r in rows(ins(sd, s, 'class')):
            if r['nation'] not in INS9 or r['time'] == 'open':
                continue
            tl = 'w0' if r['time'] == 'warm' else r['time']
            size.setdefault((r['nation'], r['className']), {})[tl] = num(r['sizeK'])
            sav.setdefault((r['nation'], r['className']), {})[tl] = num(r['savingsStock'])
        sol, tre = {}, {}
        for r in rows(ins(sd, s, 'stock')):
            if r['nation'] not in INS9 or r['time'] == 'open':
                continue
            tl = 'w0' if r['time'] == 'warm' else r['time']
            sol.setdefault(r['nation'], {})[tl] = num(r['soldierK'])
            tre.setdefault(r['nation'], {})[tl] = num(r['treasuryStock'])
        ship, frz = {}, {}
        for r in rows(os.path.join(sd, 'wo', 'wo_nation.tsv')):
            if r['nation'] not in INS9:
                continue
            if r['phase'] == 'warm' and r['event'] == 'open':
                tl = 'w0'
            elif r['phase'] == 'game' and r['event'] == 'clear1':
                tl = 'q' + r['gameQ']
            else:
                continue
            ship.setdefault(r['nation'], {})[tl] = num(r['shipCapacity'])
            frz.setdefault(r['nation'], {})[tl] = num(r['portFrozen'])
        put_moves(a, '階級の人数（国×階級）', size)
        put_moves(a, '層の貯蓄の和（国×階級）', sav)
        put_moves(a, '兵の数（国）', sol)
        put_moves(a, '国庫（国）', tre)
        put_moves(a, '船腹（国・各四半期の最初の清算の後）', ship)
        for n, d in frz.items():
            for tl, v in d.items():
                frozen.setdefault((n, tl), []).append(v)
    t3 += a.out(arm)
    for (n, tl), v in sorted(frozen.items(), key=lambda x: (INS9.index(x[0][0]), x[0][1] != 'w0', x[0][1])):
        t3b.append([arm, n, '開く時' if tl == 'w0' else tl, len(v), *mmm(v)])
write('3_quantity_moves.tsv', ['腕', '項目', '範囲', '統計', '種の数', '中央値', '最小', '最大'], t3)
write('3b_frozen_ports.tsv', ['腕', '国', '時', '種の数', '凍った港の数の中央値', '最小', '最大'], t3b)

# ---- 4：階級の割合（年の最初の四半期・分母＝その国の全階級の和）----
t4, judge_w = [], {}
for arm in ARMS:
    acc = {}
    for s, sd in arms[arm].items():
        byt = {}
        for r in rows(ins(sd, s, 'class')):
            if r['nation'] not in NAT5:
                continue
            byt.setdefault((r['time'], r['nation']), []).append((r['className'], num(r['sizeK']), num(r['year'])))
        first = {}
        for (tm, n), lst in byt.items():
            if tm.startswith('q'):
                y = int(lst[0][2]); k = int(tm[1:])
                if y not in first or k < first[y]:
                    first[y] = k
        pick = [('構築の直後（open）', 'open'), ('開く時（warm）', 'warm')] + [(str(y), f'q{first[y]}') for y in YEARS if y in first]
        for lab, tm in pick:
            for n in NAT5:
                lst = byt.get((tm, n))
                if not lst:
                    continue
                tot = sum(v for _, v, _ in lst)
                for c, v, _ in lst:
                    acc.setdefault((lab, n, c), []).append(v / tot if tot else math.nan)
    for k, v in acc.items():
        t4.append([arm, *k, len(v), *mmm(v)])
    judge_w[arm] = acc.get(('1790', '清', '工場労働者'), [])
write('4_class_share_years.tsv', ['腕', '時', '国', '階級', '種の数', '割合の中央値', '最小', '最大'], t4)

# ---- 5：移り（農村と都市の向きごと・社会移動の組ごと）----
t5a, t5b = [], []
for arm in ARMS:
    acc_u, acc_m = {}, {}
    for s, sd in arms[arm].items():
        cname = {}
        for r in rows(ins(sd, s, 'class')):
            if r['time'] == 'q0':
                cname[r['classId']] = r['className']
        su, sm = {}, {}
        for r in rows(os.path.join(sd, 'fl', 'flows.tsv')):
            if r['nation'] not in NAT5:
                continue
            lab = r['label']
            if lab.startswith('w'):
                lab = '助走の和'
            elif not (lab.isdigit() and int(lab) in YEARS):
                continue
            v = num(r['K'])
            if r['kind'] in ('ru', 'ur'):
                k = (r['nation'], lab)
                e = su.setdefault(k, [0.0, 0.0])
                e[0 if r['kind'] == 'ru' else 1] += v
            else:
                k = (r['nation'], lab, cname.get(r['fromCls'], r['fromCls']), cname.get(r['toCls'], r['toCls']))
                sm[k] = sm.get(k, 0) + v
        labs = ['助走の和'] + [str(y) for y in YEARS]
        for n in NAT5:
            for lab in labs:
                e = su.get((n, lab), [0.0, 0.0])
                acc_u.setdefault((n, lab), []).append(e)
        for k, v in sm.items():
            acc_m.setdefault(k, []).append(v)
    nseed = len(arms[arm])
    for (n, lab), lst in acc_u.items():
        ru = [x[0] for x in lst]; ur = [x[1] for x in lst]; net = [x[0] - x[1] for x in lst]
        t5a.append([arm, n, lab, len(lst), mmm(ru)[0], mmm(ur)[0], *mmm(net)])
    for k, v in acc_m.items():
        v = v + [0.0] * (nseed - len(v))
        md = statistics.median(v)
        if md >= 1.0:
            t5b.append([arm, *k, nseed, md, min(v), max(v)])
t5a.sort(key=lambda r: (ARMS.index(r[0]), NAT5.index(r[1]), r[2] != '助走の和', r[2]))
t5b.sort(key=lambda r: (ARMS.index(r[0]), NAT5.index(r[1]), r[2] != '助走の和', r[2], -r[7]))
write('5a_rural_urban_flows.tsv', ['腕', '国', '年', '種の数', '農村→都市（千人）中央値', '都市→農村（千人）中央値', '純（農村→都市が正）中央値', '純の最小', '純の最大'], t5a)
write('5b_social_moves.tsv', ['腕', '国', '年', '出る階級', '入る階級', '種の数', '年の総量（千人）中央値', '最小', '最大'], t5b)

# ---- 6：清の財（年ごと・四半期の平均）と 7：清の工場の縛りと原料 ----
t6, t7 = [], []
for arm in ARMS:
    acc = {}
    for s, sd in arms[arm].items():
        per = {}
        RAWALL = {r['good'] for r in rows(os.path.join(sd, 'mk', 'market.tsv')) if r['tier'] == '原料'}
        for r in rows(os.path.join(sd, 'mk', 'market.tsv')):
            if r['nation'] != '清' or r['good'] == '__ship':
                continue
            lab = r['label']
            y = '開く前（助走の最後）' if lab.startswith('w') else r['year']
            if not lab.startswith('w') and int(r['year']) not in YEARS:
                continue
            per.setdefault((r['good'], '原料' if r['good'] in RAWALL else r['tier'], y), []).append(r)
        last_w = {}
        for (g, t, y), lst in per.items():
            if y == '開く前（助走の最後）':
                lst = [max(lst, key=lambda r: int(r['label'][1:]))]
            nf = statistics.mean(num(r['nFactories']) for r in lst)
            if not (nf > 0 or g in MID4 or g in RAW5):
                continue
            def m(c):
                return statistics.mean(num(r[c]) for r in lst)
            des = m('facDesired')
            vals = {
                '作った量': m('produced'), '需要': m('demand'), '値段÷参照': m('priceMean') / m('refPrice') if m('refPrice') > 0 else math.nan,
                '在庫': m('stock'), '工場の能力': m('facCapacity'), '工場の産出': m('facOutput'),
                '工場の投入の充足': m('facFilled') / des if des > 0 else math.nan,
                '工場の原料の充足': m('facMatFilled') / des if des > 0 else math.nan,
                '縛り：人（失う量）': m('lossLabor'), '縛り：原料（失う量）': m('lossMaterial'), '縛り：その他＝買う金ほか（失う量）': m('lossOther'),
                '職人の産出': m('artisanOutput'), '他の産出（農地・鉱山・家）': m('otherOutput'),
            }
            for c, v in vals.items():
                acc.setdefault((g, t, y, c), []).append(v)
    for (g, t, y, c), v in acc.items():
        row = [arm, g, t, y, c, len(v), *mmm(v)]
        (t7 if g in RAW5 or c.startswith('縛り') else t6).append(row)
key6 = lambda r: (ARMS.index(r[0]), r[1] not in MID4, r[2], r[1], r[3] != '開く前（助走の最後）', r[3], r[4])
t6.sort(key=key6); t7.sort(key=key6)
write('6_qing_goods_years.tsv', ['腕', '財', '段', '年', '項目', '種の数', '中央値', '最小', '最大'], t6)
write('7_qing_bind_and_raw.tsv', ['腕', '財', '段', '年', '項目', '種の数', '中央値', '最小', '最大'], t7)

# 7b：清の工場全体の縛り（計器 factory 表・四半期 0〜7 と年の最初の四半期）
t7b = []
cols = ['factoryActiveCount', 'capacityRefValuePerMonth', 'desiredRefValuePerMonth', 'filledRefValuePerMonth', 'inputFillShare', 'materialFillShare',
        'laborBoundLossRefValuePerMonth', 'otherBoundLossRefValuePerMonth', 'unmatchedBoundLossRefValuePerMonth', 'factoryLaborPopK']
for arm in ARMS:
    acc = {}
    for s, sd in arms[arm].items():
        rs = [r for r in rows(ins(sd, s, 'factory')) if r['nation'] == '清']
        first = {}
        for r in rs:
            y, k = int(r['year']), int(r['quarter'])
            if y not in first or k < first[y]:
                first[y] = k
        want = {k: f'q{k}' for k in range(8)}
        for y, k in first.items():
            if y in YEARS and k >= 8:
                want[k] = f'{y} の頭（q{k}）'
        for r in rs:
            k = int(r['quarter'])
            if k in want:
                for c in cols:
                    acc.setdefault((want[k], k, c), []).append(num(r[c]))
    for (lab, k, c), v in sorted(acc.items(), key=lambda x: (x[0][1], cols.index(x[0][2]))):
        t7b.append([arm, lab, c, len(v), *mmm(v)])
write('7b_qing_factory_bind.tsv', ['腕', '時', '列（計器 factory）', '種の数', '中央値', '最小', '最大'], t7b)

# ---- 8：船腹（開く時・q0・q7）と清の帆船 ----
t8 = []
for arm in ARMS:
    acc = {}
    for s, sd in arms[arm].items():
        for r in rows(os.path.join(sd, 'mk', 'market.tsv')):
            lab = r['label']
            if r['good'] == '__ship':
                acc.setdefault((r['nation'], '船腹', lab), []).append(num(r['priceMean']))
            elif r['nation'] == '清' and r['good'] == '帆船':
                acc.setdefault(('清', '帆船の作った量', lab), []).append(num(r['produced']))
    for (n, c, lab), v in acc.items():
        if lab.startswith('w'):
            ws = sorted({int(l[1:]) for (n2, c2, l) in acc if n2 == n and c2 == c and l.startswith('w')})
            if int(lab[1:]) != ws[-1]:
                continue
            show = '助走の最後'
        elif lab in ('q0', 'q7'):
            show = lab
        else:
            continue
        t8.append([arm, n, c, show, len(v), *mmm(v)])
t8.sort(key=lambda r: (ARMS.index(r[0]), r[2], INS9.index(r[1]) if r[1] in INS9 else 99, r[3]))
write('8_ships.tsv', ['腕', '国', '項目', '時', '種の数', '中央値', '最小', '最大'], t8)

# ---- 0：止める線 ----
t0 = []
for arm in ARMS:
    d = judge_px[arm]
    md = d.get(('値段（消費の財・pxgoods）', 'q0〜q7 通し', '中央値'), [])
    p9 = d.get(('値段（消費の財・pxgoods）', 'q0〜q7 通し', '90百分位'), [])
    ok1 = bool(md) and statistics.median(md) <= 0.05 and statistics.median(p9) <= 0.5
    t0.append([arm, '開幕 8 四半期の値段の跳ね（q0〜q7 通し・種の中央値）', f'中央値 {statistics.median(md):.4f}（≦0.05）・90百分位 {statistics.median(p9):.4f}（≦0.5）', '通った' if ok1 else '通らない',
               f'種ごとに通った数 {sum(1 for a, b in zip(md, p9) if a <= 0.05 and b <= 0.5)}/{len(md)}'])
    w = judge_w[arm]
    ok2 = bool(w) and 0.006 <= statistics.median(w) <= 0.06
    t0.append([arm, '1790 年の清の工場労働者の割合（分母＝全階級の和・年の最初の四半期）', f'{statistics.median(w):.4f}（0.006〜0.06）' if w else 'nan', '通った' if ok2 else '通らない',
               f'種ごとに通った数 {sum(1 for x in w if 0.006 <= x <= 0.06)}/{len(w)}'])
write('0_stop_lines.tsv', ['腕', '線', '値', '判定', '種ごと'], t0)
print('arms', ARMS, {a: list(arms[a]) for a in ARMS})
