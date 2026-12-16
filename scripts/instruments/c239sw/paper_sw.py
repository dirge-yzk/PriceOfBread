# -*- coding: utf-8 -*-
"""(1803) c239sw 紙の台本：席を減らす道を傷みと戦災だけにする線（丁の前半）の予言と記録の数え。

使い方: python -I -X utf8 paper_sw.py <生のフォルダ> <種の起点> <種の終わり> [<名札>]
  合流は M（種 1〜10）と S11（種 11〜20）に同じ台本をそのまま掛ける。基線（keep_1802）と腕を同じ数え方で並べる。
  表が無い種は飛ばす（S11 の名簿に capvan_s は無いので、この台本は capvan_s を読まない）。

数える物（全て記録と予言・採否の門にしない）:
  A maint/cons    資本家の払い〈インフラ保守〉÷〈建設の材料と工賃〉（spend_s の kind=extra・payPerMonth×monthsCount の和・全ての国と区間）
                  腕の予言＝0（枠 2 は欠番＝0 の行は書かれない）
  B railcoal<=    鉄道の石炭の需要の上界÷石炭の需要（nationgood_s の demandQty の国の平均の和）。上界＝国の保守の月の払い×0.22÷(P_セメント+0.4P_技師+0.3P_労働+0.22P_石炭)
                  （値段は nationgood_s の priceMeanGold の国の平均＝金建て・払いは自国の通貨なので為替の分だけ粗い＝桁の読み・機関車の発見の門は 1 と置く＝上界）。腕の予言＝0
  C depr5y        大恐慌の始まり（国の名目 GDP が自分のそれまでの最大の 0.8 倍を下回った最初の四半期・nation_s）から 20 四半期後の席の和
                  （fslot_s の scaleSum の国の和）÷始まりの席の和。件数と中央値。予言＝腕の中央値が基線より上
  D war           戦争の州×四半期（region_s の warIntensity>0）で、次の四半期の州の席（fslot_s の scaleSum）÷この四半期の席。
                  件数・平均・中央値と、戦争でない州×四半期の中央値。予言＝腕の戦争の州の比が基線より下（今は戦災が席を削らない）
  E jointstock    〔(1931) c272js で株式会社の行は発見の表から消えた＝それ以降の木の生では 0 件・旧の木の生を読む時だけ意味がある〕株式会社の発見（disc_s の kind=E・行〈株式会社〉）の、1783 年の最初の四半期の後の最初の年・見つけた国の数（種ごと）
  F realgdp       世界の実質 GDP（nation_s の realGdpPerYear の国の和の年の平均）の 1950÷1850
払えない資本家の割合は scripts/instruments/m1802/rec_fc.py を同じ種に掛ける（この台本では数えない）。
"""
import sys, csv, os, collections, statistics as st

base, s0, s1 = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
tag = sys.argv[4] if len(sys.argv) > 4 else os.path.basename(base.rstrip('/'))


def rd(p):
    f = open(p, encoding='utf-8', newline='')
    r = csv.reader(f, delimiter='\t')
    h = next(r)
    return {k: i for i, k in enumerate(h)}, r


def fl(x):
    try:
        v = float(x)
        return v if v == v else None
    except ValueError:
        return None


def med(v):
    return st.median(v) if v else float('nan')


rows = []
for s in range(s0, s1 + 1):
    P = lambda t: os.path.join(base, f'{t}_s{s}.tsv')
    if not os.path.exists(P('fslot')):
        continue
    out = {'seed': s}
    # A・B
    maint = cons = 0.0
    maintN = collections.defaultdict(float); moN = collections.defaultdict(float)
    ix, r = rd(P('spend'))
    for row in r:
        if row[ix['kind']] != 'extra' or row[ix['className']] != '資本家':
            continue
        pay, mo = fl(row[ix['payPerMonth']]), fl(row[ix['monthsCount']])
        if pay is None or mo is None:
            continue
        if row[ix['slotName']] == 'インフラ保守':
            maint += pay * mo; maintN[row[ix['nation']]] += pay * mo; moN[row[ix['nation']]] += mo
        elif row[ix['slotName']] == '建設の材料と工賃':
            cons += pay * mo
    out['A_maint/cons'] = maint / cons if cons > 0 else float('nan')
    px = collections.defaultdict(list); dem = collections.defaultdict(list)
    ix, r = rd(P('nationgood'))
    for row in r:
        g = row[ix['good']]
        if g not in ('セメント', '高度労働力', '労働力', '石炭'):
            continue
        p = fl(row[ix['priceMeanGold']])
        if p is not None:
            px[(row[ix['nation']], g)].append(p)
        if g == '石炭':
            d = fl(row[ix['demandQty']])
            if d is not None:
                dem[row[ix['nation']]].append(d)
    coalDem = sum(sum(v) / len(v) for v in dem.values() if v)
    rail = 0.0
    for n, m in maintN.items():
        pr = {g: (sum(px[(n, g)]) / len(px[(n, g)]) if px[(n, g)] else None) for g in ('セメント', '高度労働力', '労働力', '石炭')}
        if any(v is None for v in pr.values()):
            continue
        unit = pr['セメント'] + 0.4 * pr['高度労働力'] + 0.3 * pr['労働力'] + 0.22 * pr['石炭']
        if unit > 0:
            rail += m / moN[n] * 0.22 / unit   # 月の払い（自国の通貨）÷金建ての単価＝為替の分だけ粗い（桁の読み）
    out['B_railcoal<='] = rail / coalDem if coalDem > 0 else float('nan')
    # 席の和（国×四半期・州×四半期）
    seatN = collections.defaultdict(float)
    seatR = {}
    ix, r = rd(P('fslot'))
    for row in r:
        q = int(row[ix['quarter']]); sc = fl(row[ix['scaleSum']])
        if sc is None:
            continue
        seatN[(row[ix['nation']], q)] += sc
        seatR[(row[ix['nation']], row[ix['region']], q)] = sc
    # C
    ix, r = rd(P('nation'))
    gdp = collections.defaultdict(dict)
    real = collections.defaultdict(lambda: collections.defaultdict(list))
    for row in r:
        q = int(row[ix['quarter']]); n = row[ix['nation']]
        g = fl(row[ix['nominalGdpPerYear']])
        if g is not None:
            gdp[n][q] = g
        rg = fl(row[ix['realGdpPerYear']])
        if rg is not None:
            real[int(row[ix['year']])][q].append(rg)
    dep = []
    for n, ser in gdp.items():
        peak = 0.0; inDep = False
        for q in sorted(ser):
            g = ser[q]
            if g >= peak:
                peak = g; inDep = False; continue
            if not inDep and g < 0.8 * peak:
                inDep = True
                a, b = seatN.get((n, q)), seatN.get((n, q + 20))
                if a and b is not None and a > 0:
                    dep.append(b / a)
    out['C_deprN'] = len(dep); out['C_depr5y_med'] = med(dep)
    # D
    war, calm = [], []
    ix, r = rd(P('region'))
    for row in r:
        q = int(row[ix['quarter']]); wi = fl(row[ix['warIntensity']])
        k0 = (row[ix['nation']], row[ix['region']], q); k1 = (k0[0], k0[1], q + 1)
        a, b = seatR.get(k0), seatR.get(k1)
        if wi is None or not a or b is None or a <= 0:
            continue
        (war if wi > 0 else calm).append(b / a)
    out['D_warN'] = len(war); out['D_war_mean'] = sum(war) / len(war) if war else float('nan')
    out['D_war_med'] = med(war); out['D_calm_med'] = med(calm)
    # E
    yrs = []; nats = set()
    ix, r = rd(P('disc'))
    for row in r:
        if row[ix['kind']] != 'E' or row[ix['row']] != '株式会社':   # (1931) 以降の木では行が無い＝0 件
            continue
        q = int(row[ix['quarter']])
        if q == 0:
            continue   # 開幕の四半期（英）は数えない
        yrs.append(int(row[ix['year']])); nats.add(row[ix['nation']])
    out['E_first'] = min(yrs) if yrs else -1; out['E_nations'] = len(nats)
    # F
    def yr(y):
        qs = real.get(y)
        if not qs:
            return None
        return sum(sum(v) for v in qs.values()) / len(qs)
    a, b = yr(1850), yr(1950) or yr(1949)
    out['F_real1950/1850'] = b / a if a and b else float('nan')
    rows.append(out)

keys = ['A_maint/cons', 'B_railcoal<=', 'C_deprN', 'C_depr5y_med', 'D_warN', 'D_war_mean', 'D_war_med', 'D_calm_med', 'E_first', 'E_nations', 'F_real1950/1850']
print('tag\tseed\t' + '\t'.join(keys))
for o in rows:
    print(tag + '\t' + str(o['seed']) + '\t' + '\t'.join(f'{o[k]:.6g}' for k in keys))
if rows:
    print(tag + '\tmedian\t' + '\t'.join(f'{med([o[k] for o in rows if o[k] == o[k]]):.6g}' for k in keys))
