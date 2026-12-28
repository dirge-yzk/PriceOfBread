# 43 回目の畳む台本（Linux の中で走る）：1 種ごとの大きい生の表を、読み手 arms43_read.py が要る小さい表へ畳む。使い方：python3 post.py <生の置き場> <出力の頭> [種,種…]
# 【年の札】生の四半期の表は、毎年の第 4 四半期の行に翌年の札が付く（四半期 3＝1783 年の 10〜12 月の札は 1784）。10 年おきの断面（四半期 27・67・…）も前の年の末の断面に翌年の札。ここでは札を使わず、四半期の番号から年を出す＝1783＋番号÷4。断面だけは札の年で呼ぶ（1790＝1789 年の末）。
# 【滅んだ国】国が滅ぶと、国の行も階級の行も消える。9 国の表 nat は、どの年にも必ず 1 行を書き、国の行が在った四半期の数を alive に書く。alive 0＝滅んだ（または まだ無い）国で、表の欠けではない。行そのものが無ければ表の欠け。断面の表 doc も同じ（sites＝医者の作り手の数）。
# 額は使わない（人・量・割合だけ）＝通貨をまたいで足す所は、実質の産出（元の表の実質の値の和）だけ。
#   wld  年：実質の産出（年額の 4 四半期の平均）・人口・飢えの死（千人・全ての格の州の和）・日用の届いた量と必要・食の届き×人口・医者の人数（家族込み・千人・4 四半期の平均）・払えない月と国の月・国の数（年の末）・工場の倒産の数（年の末・全ての国の和・記録）
#   cls  期×階級：人年・飢えの死（千人）（階級の表の phase 0＝普通の四半期の行だけ）
#   nat  選んだ年×主な 9 国：alive・人口・医者の人数・飢えの死・実質の産出
#   doc  断面×（世界・9 国）：医者の作り手の数・診られる量（能力）・診た量（作り手の表の output＝その月に作った量。届いた比はもう入っているので掛けない）・能力×届いた比・医療の需要・足りた量（州ごとに min(需要, 作った量)）・値段の帯の端に張り付いた需要（州の値段が 基準 0.6×州の物価 の 2.2 倍超）・物価の行が在った需要・届きの需要の重みの和・石鹸と薬の棚が 9 割未満の需要
#   mat  断面×（石鹸・医薬品）：世界の需要・作った量・作り手の能力・作り手の数・止まった作り手（作った量 0）の数
#   close 種ごと：最後の四半期・人口の帳（行・残差の最大・1e-6 を超えた行）・州の数・空洞化した州・うち例外の名簿の外・頂点の 1/2 を割った州・数でない値・飢えの死の 2 つの表の差
#   hol  人口が頂点の 1/2 を割って終わった州
import sys, os, re, glob, math, json, collections as C
from multiprocessing import Pool
N9 = ('イギリス', 'フランス', 'プロイセン', 'オーストリア', 'ロシア', '日本', 'アメリカ', '清', 'オスマン'); S9 = set(N9)
P5 = ((1784, 1799), (1800, 1815), (1816, 1849), (1850, 1899), (1900, 1949)); P4 = ((1784, 1815),) + P5[2:]
NY = (1789, 1799, 1809, 1819, 1829, 1839, 1849, 1899, 1949); SQ = {27: 1790, 67: 1800, 107: 1810, 147: 1820, 187: 1830, 227: 1840, 267: 1850, 467: 1900, 667: 1950}; SQ0 = {3: 1784, **SQ}   # 1784 の断面は作り手の表だけに在る（売り手の表は 1790 から）
CLS = ('貴族', '農民', '工場労働者', '資本家', '技師', '兵士', '聖職者', '教師', '官僚', '医者', '商人', '職人', '使用人')
HEAD = {'wld': ('year', 'realGdp', 'popK', 'famineK', 'dailyMet', 'dailyTotal', 'foodMetPop', 'doctorK', 'payBelowMonths', 'nationMonths', 'nations', 'bankrupt'),
        'cls': ('period', 'class', 'personYearsK', 'famineK'), 'nat': ('year', 'nation', 'alive', 'popK', 'doctorK', 'famineK', 'realGdp'),
        'doc': ('snap', 'scope', 'sites', 'capacity', 'made', 'capFill', 'demand', 'met', 'pinned', 'priced', 'fillDemand', 'soapShort', 'medShort'),
        'mat': ('snap', 'good', 'demand', 'made', 'capacity', 'makers', 'stopped'), 'close': ('lastQ', 'rows', 'maxRel', 'over', 'regions', 'hollow', 'hollowOut', 'half', 'nonfinite', 'famineGap'),
        'hol': ('region', 'nation', 'tier', 'lat', 'firstK', 'peakK', 'lastK', 'hollow', 'exempt')}
LAT = {x['name']: x['lat'] for x in json.load(open(os.environ.get('POST_PLACES', 'PriceOfBread.SimCore/places.json'), encoding='utf-8'))}
yr = lambda q: 1783 + q // 4; NF = C.Counter()
def fl(x, tag):
    try: v = float(x)
    except ValueError: v = math.nan
    if v == v and abs(v) < 1e30: return v
    NF[tag] += 1; return 0.0
def rows(D, t, s, need, key='quarter', qs=None):
    """名で選んだ列だけ（列が無ければ止まる）。qs＝読む四半期の番号の集まり（先に四半期だけを見て飛ばす）"""
    with open(f'{D}/{t}_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); k = h.index(key); I = [h.index(c) for c in need]; m = max(I) + 1
        for l in f:
            q = int(l.split('\t', k + 1)[k])
            if q < 0 or qs is not None and q not in qs: continue
            v = l.rstrip('\r\n').split('\t', m); yield (q, *(v[i] for i in I))
def one(a):
    D, s = a; NF.clear(); O = {}; W = {y: [0.0] * 11 for y in range(1783, 1950)}; N = {(y, n): [0.0] * 5 for y in NY for n in N9}; lastq = -1
    for q, n, g, p, b in rows(D, 'nation', s, ('nation', 'realGdpPerYear', 'populationK', 'payRateBelowOneMonths')):
        y = yr(q); lastq = max(lastq, q); g, p, b = fl(g, 'nation.産出'), fl(p, 'nation.人口'), fl(b, 'nation.払えない月'); w = W[y]; w[0] += g / 4; w[1] += p / 4; w[7] += b; w[8] += 3
        if q % 4 == 3: w[9] += 1
        if n in S9 and y in NY: v = N[y, n]; v[0] += 1; v[1] += p / 4; v[4] += g / 4
    for q, m, t, ff, p in rows(D, 'satneeds', s, ('dailyMet', 'dailyTotal', 'foodFillLastMonth', 'popK'), key='q'): w = W[yr(q)]; w[3] += fl(m, 'satneeds'); w[4] += fl(t, 'satneeds'); w[5] += fl(ff, 'satneeds') * fl(p, 'satneeds') / 4
    for q, b in rows(D, 'factory', s, ('factoryBankruptCount',)):   # この表は、第 4 四半期だけ全ての国・ほかの四半期は 9 国だけ
        if q % 4 == 3: W[yr(q)][10] += fl(b, 'factory')
    # --- 人口の帳
    pk = {}; cl = [0, 0.0, 0]; info = {}
    for q, n, r, ti, b, k, fa, z in rows(D, 'popclose', s, ('nation', 'region', 'tier', 'prevPopulationK', 'populationK', 'deathsFamineK', 'residualClosedK')):
        y = yr(q); lastq = max(lastq, q); k = fl(k, 'popclose.人口'); fa = fl(fa, 'popclose.飢えの死'); W[y][2] += fa
        if n in S9 and y in NY: N[y, n][3] += fa
        if r not in info: x = fl(b, 'popclose.初め') if b not in ('nan', '') else 0.0; info[r] = [x if x > 0 else k, n, ti, ti]
        info[r][1:3] = [n, ti]; m = pk.get(r, (0, 0)); pk[r] = (max(m[0], k), k); cl[0] += 1
        if b in ('nan', ''): pass      # その四半期に初めて国の物になった州＝前の人口が無い
        elif z in ('nan', '', 'inf', '-inf'): NF['popclose.残差'] += 1
        elif float(b) > 0: x = abs(float(z)) / float(b); cl[1] = max(cl[1], x); cl[2] += x > 1e-6
    # --- 階級
    A = {(f'{a_}-{b_}', c): [0.0, 0.0] for a_, b_ in P4 for c in CLS}; fam = 0.0; PQ = {y: next((f'{a_}-{b_}' for a_, b_ in P4 if a_ <= y <= b_), None) for y in range(1783, 1950)}
    for q, n, c, z, f, ph in rows(D, 'clsflow', s, ('nation', 'className', 'sizeK', 'deathsFamineK', 'phase')):
        if ph != '0': continue
        y = yr(q); z, f = fl(z, 'clsflow'), fl(f, 'clsflow'); fam += f; p = PQ[y]
        if c == '医者':
            W[y][6] += z / 4
            if n in S9 and y in NY: N[y, n][2] += z / 4
        if p and (p, c) in A: v = A[p, c]; v[0] += z / 4; v[1] += f
        elif p and (z or f): NF['知らない階級 ' + c] += 1
    # --- 断面：医者の作り手・棚
    M = {}; MT = {(y, g): [0.0] * 5 for y in SQ.values() for g in ('石鹸', '医薬品')}; T = {(y, sc): [0.0] * 11 for y in SQ0.values() for sc in ('世界', *N9)}; PL = {}
    for q, r, p in rows(D, 'cearn', s, ('region', 'regionPriceLevel'), qs={*SQ, *(q - 1 for q in SQ)}): PL[q, r] = fl(p, 'cearn')
    for q, r, n, g, dm, mk, px in rows(D, 'sellr', s, ('region', 'ownerNation', 'good', 'lastDemand', 'lastProduced', 'price'), key='q', qs=SQ):
        if g in ('医療', '石鹸', '医薬品') and (q, r, g) not in M:   # 作り手 1 つに 1 行＝州と財の組で 1 回だけ
            d_, m_ = fl(dm, 'sellr'), fl(mk, 'sellr'); M[q, r, g] = (d_, m_, fl(px, 'sellr'), n)
            if g != '医療': v = MT[SQ[q], g]; v[0] += d_; v[1] += m_
    sh = lambda q, r, g: 1.0 if (x := M.get((q, r, g))) is None or not x[0] > 1e-9 else min(1.0, x[1] / x[0]); FI = {}
    for q, r, n, g, cap, o, fi in rows(D, 'prodcap', s, ('region', 'ownerNation', 'good', 'capacity', 'output', 'lastInputFill'), key='q', qs=SQ0):
        if g in ('石鹸', '医薬品') and q in SQ: o = fl(o, 'prodcap'); v = MT[SQ[q], g]; v[2] += fl(cap, 'prodcap'); v[3] += 1; v[4] += not o > 0
        if g != '医療': continue
        cap, o, fi = fl(cap, 'prodcap'), fl(o, 'prodcap'), fl(fi or '1', 'prodcap'); FI[q, r] = fi
        for sc in ('世界', n) if n in S9 else ('世界',): v = T[SQ0[q], sc]; v[0] += 1; v[1] += cap; v[2] += o; v[3] += cap * fi
    for (q, r, g), (dm, mk, px, n) in M.items():
        if g != '医療': continue
        lv = PL.get((q, r)) or PL.get((q - 1, r))
        for sc in ('世界', n) if n in S9 else ('世界',):
            v = T[SQ[q], sc]; v[4] += dm; v[5] += min(dm, mk); v[8] += dm * FI.get((q, r), 0.0); v[9] += dm * (sh(q, r, '石鹸') < .9); v[10] += dm * (sh(q, r, '医薬品') < .9)
            if lv: v[6] += dm * (px / .6 / lv > 2.2); v[7] += dm
    ex = lambda r: info[r][3] == 'Colonial' or abs(LAT.get(r, 0)) >= 55 or info[r][0] < 20
    tot = sum(w[2] for w in W.values()); ho = [r for r, (m, k) in pk.items() if m > 0 and k < m / 10]
    O['wld'] = [(y, *w) for y, w in W.items()]; O['cls'] = [(*k, *v) for k, v in A.items()]; O['nat'] = [(*k, *v) for k, v in N.items()]; O['doc'] = [(*k, *v) for k, v in T.items()]; O['mat'] = [(*k, *v) for k, v in MT.items()]
    O['hol'] = [(r, *info[r][1:3], LAT.get(r, -999), info[r][0], m, k, int(k < m / 10), int(ex(r))) for r, (m, k) in sorted(pk.items()) if m > 0 and k < m / 2]
    O['close'] = [(lastq, *cl, len(pk), len(ho), sum(not ex(r) for r in ho), len(O['hol']), sum(NF.values()), abs(fam - tot) / tot if tot > 0 else 0.0)]
    return s, O, dict(NF)
if __name__ == '__main__':
    D, OUT = sys.argv[1:3]; S = sorted(int(re.search(r'_s(\d+)\.tsv$', p).group(1)) for p in glob.glob(D + '/nation_s*.tsv')); S = [s for s in S if len(sys.argv) < 4 or str(s) in sys.argv[3].split(',')]; assert S, '生が無い'
    F = {k: open(f'{OUT}_{k}.tsv', 'w', encoding='utf-8', newline='\n') for k in HEAD}
    for k, f in F.items(): f.write('\t'.join(('seed', *HEAD[k])) + '\n')
    with Pool(int(os.environ.get('POST_POOL', '3'))) as p:
        for s, O, nf in p.imap(one, [(D, s) for s in S]):
            for k, f in F.items(): f.write(''.join('\t'.join([str(s), *('%.8g' % x if isinstance(x, float) else str(x) for x in v)]) + '\n' for v in O[k])); f.flush()
            print('種', s, {k: len(v) for k, v in O.items()}, '数でない値', nf or 0, flush=True)
