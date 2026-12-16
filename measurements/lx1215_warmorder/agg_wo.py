#!/usr/bin/env python3
"""warmorder（lx 2026-12-15）の集計。使い方：agg_wo.py <作業フォルダ> <出力のフォルダ> <world.json>"""
import csv, json, math, os, statistics, sys

W, OUT, WJ = sys.argv[1], sys.argv[2], sys.argv[3]
ARMS = [a for a in ['W20', 'A1', 'A2', 'A3'] if os.path.isdir(os.path.join(W, a))]
INS9 = ['清', 'ロシア', 'オスマン', 'フランス', 'イギリス', 'プロイセン', 'オーストリア', '日本', 'アメリカ']
os.makedirs(OUT, exist_ok=True)


CAP = {n['provinces'][0]['city']: n['name'] for n in json.load(open(WJ, encoding='utf-8-sig'))['nations']}   # 記録の国の名は首都の州の名＝国の名へ読み替える


def rows(p):
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r)
        for x in r:
            d = dict(zip(h, x))
            if 'wo_nation' in p and d.get('nation') in CAP:
                d['nation'] = CAP[d['nation']]
            yield d


def num(s):
    try:
        return float(s)
    except (TypeError, ValueError):
        return math.nan


def fmt(x):
    if isinstance(x, float):
        return 'nan' if math.isnan(x) else f'{x:.6g}'
    return str(x)


def write(name, hdr, data):
    with open(os.path.join(OUT, name), 'w', encoding='utf-8', newline='\n') as f:
        f.write('\t'.join(hdr) + '\n')
        for r in data:
            f.write('\t'.join(fmt(x) for x in r) + '\n')


def q(v, p):
    v = sorted(x for x in v if not math.isnan(x))
    if not v:
        return math.nan
    k = (len(v) - 1) * p; lo, hi = math.floor(k), math.ceil(k)
    return v[lo] + (v[hi] - v[lo]) * (k - lo)


# ---- A：清算ごと・解きの前後の国の数 ----
a_out, zero_out = [], []
for arm in ARMS:
    p = os.path.join(W, arm, 'log', 'wo_nation.tsv')
    if not os.path.exists(p):
        continue
    grp = {}
    for r in rows(p):
        grp.setdefault((int(r['clear']), r['event'], r['phase'], int(r['gameQ']), int(r['dayInQ'])), []).append(r)
    for key in sorted(grp, key=lambda k: (k[0], ['beforeStock', 'afterStock', 'beforeCredit', 'afterCredit', 'beforeShip', 'afterShip', 'clear1', 'open'].index(k[1]) if k[1] != 'clear1' else -1)):
        rs = grp[key]
        inv = [r for r in rs if int(r['investorRegions']) > 0]
        a_out.append([arm, *key, len(rs),
                      sum(num(r['latentSum']) > 1e-9 for r in rs),
                      sum(num(r['shipCapacity']) > 1e-9 for r in rs),
                      len(inv), sum(num(r['shipCapacity']) > 1e-9 for r in inv), sum(num(r['latentSum']) > 1e-9 for r in inv),
                      sum(int(r['portFrozen']) for r in rs), sum(int(r['portRegions']) for r in rs),
                      sum(num(r['latentSum']) for r in rs), sum(num(r['shipCapacity']) for r in rs),
                      sum(num(r['bankLoans']) for r in rs if not math.isnan(num(r['bankLoans']))),
                      sum(num(r['creditTarget']) for r in rs if not math.isnan(num(r['creditTarget']))),
                      sum(num(r['capInvestorLastEarnedPerMonth']) <= 1e-9 for r in rs if not math.isnan(num(r['capInvestorLastEarnedPerMonth'])))])
        if key[1] in ('afterShip', 'open') or (arm == 'W20' and key[1] == 'open'):
            for r in inv:
                if not (num(r['shipCapacity']) > 1e-9):
                    zero_out.append([arm, key[1], r['nation'], r['latentSum'], r['latentPosRegions'], r['regions'], r['portRegions'], r['portFrozen'], r['investorRegions']])
write('A_nations_by_clearing.tsv', ['腕', '清算の番号', '時点', '段', 'ゲームの四半期', '日', '国の数', '潜在量が正の国', '船腹が正の国', '投資家の州のある国', 'そのうち船腹が正', 'そのうち潜在量が正',
                                     '凍った港の州（和）', '港のある州（和）', '潜在量の和', '船腹の和', '銀行の貸しの和', '貸しの目標の和', '首都の投資家の稼ぎが0の国'], a_out)
write('A2_zero_ship_nations.tsv', ['腕', '時点', '国', '潜在量の和', '潜在量が正の州', '州の数', '港のある州', '凍った港の州', '投資家の州'], zero_out)

# ---- A3：首都の投資家の稼ぎと貸しの目標（計器の 9 国・解きの前後と開く時）----
c_out = []
for arm in ARMS:
    p = os.path.join(W, arm, 'log', 'wo_nation.tsv')
    if not os.path.exists(p):
        continue
    for r in rows(p):
        if r['nation'] in INS9 and r['event'] in ('beforeCredit', 'afterCredit', 'open') or (r['nation'] in INS9 and r['event'] == 'clear1' and r['phase'] == 'warm'):
            c_out.append([arm, r['clear'], r['event'], r['phase'], r['nation'], r['capInvestorLastEarnedPerMonth'], r['creditTarget'], r['creditRepayable'], r['creditMaxLoans'], r['bankLoans'], r['shipCapacity'], r['latentSum'], r['portFrozen']])
write('A3_credit_ship_ins9.tsv', ['腕', '清算の番号', '段', '時点', '国', '首都の投資家の LastEarnedPerMonth', '貸しの目標', '返せる上限', '準備の上限', '銀行の貸し', '船腹', '潜在量の和', '凍った港の州'], c_out)

# ---- B：清算ごとの財（世界の和）----
b_out, bq_out = [], []
for arm in ARMS:
    p = os.path.join(W, arm, 'log', 'wo_good.tsv')
    if not os.path.exists(p):
        continue
    agg = {}
    for r in rows(p):
        if r['scope'] != 'ALL':
            continue
        k = (int(r['clear']), r['phase'], int(r['gameQ']))
        a = agg.setdefault(k, {'goods': 0, 'noSellerGoods': 0})
        a['goods'] += 1
        if int(r['sellersListed']) == 0:
            a['noSellerGoods'] += 1
        for c in ['sellersListed', 'rows', 'idle', 'noNeed', 'budget0', 'scan', 'dealtCross', 'dealtDomOnly', 'noDeal', 'xSoldOut', 'xCap', 'xWedge', 'xPass', 'sogStockLeTarget', 'endPriceHigh', 'endXPriceSmall', 'endXNeedSmall', 'endYZero', 'endBudget', 'endCapMid', 'endDealt', 'endGuard']:
            a[c] = a.get(c, 0) + int(r[c])
        bq_out.append([arm, *k, r['good'], r['sellersListed'], r['rows'], r['idle'], r['noNeed'], r['budget0'], r['dealtCross'], r['noDeal'], r['xSoldOut'], r['xCap'], r['xWedge'], r['sogStockLeTarget']])
    for k in sorted(agg):
        a = agg[k]
        b_out.append([arm, *k, a['goods'], a['noSellerGoods'], a['sellersListed'], a['rows'], a['idle'], a['noNeed'], a['budget0'], a['scan'], a['dealtCross'], a['dealtDomOnly'], a['noDeal'],
                      a['xSoldOut'], a['xCap'], a['xWedge'], a['xPass'], a['sogStockLeTarget'], a['endPriceHigh'], a['endXPriceSmall'], a['endXNeedSmall'], a['endYZero'], a['endBudget'], a['endCapMid'], a['endDealt'], a['endGuard']])
write('B_goods_by_clearing.tsv', ['腕', '清算の番号', '時点', 'ゲームの四半期', '財の数', '売り手の無い財', '売り手の数', '買い手の行', '行：休み', '行：要らない', '行：予算0', '行：探した', '行：国外と成約', '行：国内だけ',
                                   '行：成約なし', '組：売り切れ', '組：容量', '組：楔', '組：通った', '売り手：在庫≦目標', '終わり：値が高い', '終わり：x値小', '終わり：x要り小', '終わり：y0', '終わり：予算', '終わり：容量', '終わり：成約', '終わり：番人'], b_out)
write('B2_goods_detail.tsv', ['腕', '清算の番号', '時点', 'ゲームの四半期', '財', '売り手の数', '買い手の行', '休み', '要らない', '予算0', '国外と成約', '成約なし', '売り切れ', '容量', '楔', '売り手：在庫≦目標'], bq_out)

# ---- C：開幕の 8 四半期の値段の動き（pxgoods・計器の 9 国×財）----
c2_out = []
for arm in ARMS:
    p = os.path.join(W, arm, 'ins', 'pxgoods_s1789.tsv')
    if not os.path.exists(p):
        continue
    ser = {}
    for r in rows(p):
        if not (r['time'].startswith('w') or r['time'] in [f'q{k}' for k in range(8)]):
            continue
        ser.setdefault((r['nation'], r['goodName']), {})[r['time']] = (num(r['priceMean']), num(r['activeRegions']))
    for k in range(8):
        mv = []
        for key, d in ser.items():
            cur = d.get(f'q{k}')
            if k == 0:
                ws = sorted(int(t[1:]) for t in d if t.startswith('w'))
                prev = d.get(f'w{ws[-1]}') if ws else None
            else:
                prev = d.get(f'q{k-1}')
            if cur and prev and cur[0] > 0 and prev[0] > 0 and cur[1] > 0:
                mv.append(abs(math.log(cur[0] / prev[0])))
        c2_out.append([arm, f'q{k}', 'q0÷助走の最後' if k == 0 else f'q{k}÷q{k-1}', len(mv), q(mv, .5), q(mv, .9)])
write('C_price_moves.tsv', ['腕', '四半期', '比べ', '市場の数', '中央値', '90百分位'], c2_out)

# ---- D：開幕の形（階級の割合・world.json と並べる）と工場の能力 ----
wj = {n['name']: n for n in json.load(open(WJ, encoding='utf-8-sig'))['nations']}
KEYS = {'貴族': 'nobility', '農民': 'peasant', '工場労働者': 'worker', '資本家': 'bourgeois', '技師': 'professional', '商人': 'merchant', '職人': 'artisan'}
d_out = []
for arm in ARMS:
    p = os.path.join(W, arm, 'ins', 'class_s1789.tsv')
    if not os.path.exists(p):
        continue
    sz = {}
    for r in rows(p):
        if r['time'] in ('open', 'warm') and r['nation'] in INS9:
            sz.setdefault((r['time'], r['nation']), {})[r['className']] = sz.get((r['time'], r['nation']), {}).get(r['className'], 0) + num(r['sizeK'])
    for n in INS9:
        o, w = sz.get(('open', n), {}), sz.get(('warm', n), {})
        to7 = sum(o.get(c, 0) for c in KEYS); tw7 = sum(w.get(c, 0) for c in KEYS)
        tj = sum(wj[n].get(v, 0) for v in KEYS.values())
        for c, v in KEYS.items():
            d_out.append([arm, n, c, wj[n].get(v, 0) / tj if tj else math.nan, o.get(c, 0) / to7 if to7 else math.nan, w.get(c, 0) / tw7 if tw7 else math.nan, o.get(c, math.nan), w.get(c, math.nan)])
write('D_class_open_vs_worldjson.tsv', ['腕', '国', '階級', 'world.json の割合（7 階級の中）', '構築の直後 open の割合（同じ 7 階級の中）', '開く時 warm の割合（同じ 7 階級の中）', 'open の千人', 'warm の千人'], d_out)
f_out = []
for arm in ARMS:
    p = os.path.join(W, arm, 'ins', 'factory_s1789.tsv')
    if not os.path.exists(p):
        continue
    for r in rows(p):
        if r['quarter'] == '0' and r['nation'] in INS9:
            f_out.append([arm, r['nation'], r['factoryCount'], r['factoryActiveCount'], r['capacityRefValuePerMonth'], r['filledRefValuePerMonth'], r['outputRefValuePerMonth']])
write('D2_factory_q0.tsv', ['腕', '国', 'factoryCount', 'factoryActiveCount', 'capacityRefValuePerMonth', 'filledRefValuePerMonth', 'outputRefValuePerMonth'], f_out)

# ---- E：清の道（1800 年まで）----
e_out, e2_out = [], []
for arm in ARMS:
    p = os.path.join(W, arm, 'ins', 'nation_s1789.tsv')
    if os.path.exists(p):
        for r in rows(p):
            if r['nation'] == '清':
                e_out.append([arm, r['quarter'], r['year'], r['totalPopulationK'], r['nominalGdpPerYear'], num(r['exportsPerClearing']) * num(r['clearingsPerYear']), num(r['importsPerClearing']) * num(r['clearingsPerYear'])])
    p = os.path.join(W, arm, 'ins', 'pxgoods_s1789.tsv')
    if os.path.exists(p):
        for r in rows(p):
            if r['nation'] == '清' and (r['time'].startswith('q') or r['time'].startswith('w')):
                dem = num(r['lastDemandQty']); sh = num(r['lastShortageQty'])
                e2_out.append([arm, r['time'], r['year'], r['goodName'], r['priceMean'], r['refPriceIndex'], r['lastProducedQty'], r['lastDemandQty'], r['lastSoldQty'], sh / dem if dem > 0 else math.nan, r['lastExportQty'], r['lastImportQty'], r['stockQty']])
write('E_qing_nation.tsv', ['腕', '四半期', '年', '人口（千人）', '名目GDP（年）', '輸出の額（年）', '輸入の額（年）'], e_out)
write('E2_qing_goods.tsv', ['腕', '時', '年', '財', '値段', '参照の値段', '作った量', '需要', '売れた量', '品不足÷需要', '輸出の量', '輸入の量', '在庫'], e2_out)
print('ok', ARMS)
