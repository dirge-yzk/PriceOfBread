# 日用の買い方の線の、合流の畳む台本：D:/PoB_work/preview_1223/arms40/post.py（sha1 2ca648df）の写し。替えたのは 2 つ＝表 s4cost の無い生（S11）で工房と 4 財の節（hand・good）を飛ばす・州ごとの飢えの死の表 reg を足す。回すのは fold_gb.py。
#   reg  期×州：初めの持ち主の国・初めの持ち主が 9 国か・死（千人・9 国の物だった四半期／9 国の外の物だった四半期）・人口（千人年・同じ分け方）（popclose_s＝全ての格の州）
# 40 回目（arms39/post.py に表を足した物・前から在る列の計算は 1 字も変えない）：1 種ごとの大きい生の表を、読み手 arms40_read.py が要る小さい表へ畳む（Linux の中で走る）。使い方：python3 post.py <生の置き場> <出力の頭>
# 出す表（どれも先頭の列が seed）。額は国の通貨のまま国をまたいで足さない（工房と工場の額は、その国の費用の物価 costPriceLevel で割ってから足す＝実質。fxRate を掛けた金の値段は記録だけ）：
#   wld  年：実質の産出（年額）・人口・兵・飢えの死（popclose_s＝全ての格の州）・食の届き×人口・州の数・日用の届いた量 dailyMet と必要 dailyTotal（satneeds_s・財の格の決まった重みの量）・工場の産出（factory_s の参照の値段・4 四半期の平均と第 4 四半期）・工場のスロット（fslot_s の scaleSum の 4 四半期の平均）・職人の人数（第 4 四半期・clsflow_s）
#   nat  選んだ年×主な 9 国：実質と名目の産出・人口・食の届き・兵・飢えの死・行政の足り具合 adminFillShare・国の届き stateReachShare・貿易÷GDP（scalars_s）・植民地格の州の数
#   cls  期（重なる窓も）×（世界・9国・清）×階級：人年・飢えの死（千人）（clsflow_s の phase 0＝全ての格の州）
#   art  期×（世界・9国・清）：職人の人年・飢えの死・手持ちが食の代金に足りない・稼ぎが足りない・貯蓄が 1 か月分に足りない人年（artfam_s＝職人が居る全ての州の月ごと）
#   evt  期×世界：食の単価が前の月の 1.3 倍を超えた州×月の数と、その前の月・その月・次の月の、職人の食の外の届き needFill（人で重み・同じ重み）
#   hand 年×（全部・本国・植民地・清）：職人の人数・工房の能力と作った量・能力×採算・能力×素材の届き・稼ぎの比の分子と分母（職人の手取りの和・工員の稼ぎ×職人の人数の和。その国の費用の物価で割ってから足す）・通貨のままの和（設計の m1.py と同じ・照らし用）
#   good 年×（世界・清）×4 財：作った量を 工房・家内工業・工場 に分けた物・額÷物価・工場の儲け÷物価・工房の参照の値段の産出・金の値段の額
#   sol  10 年ごとの第 4 四半期（f2c_s）×階級：人数・食べた量（自給も入る）・国ごとに 1 で切った届き×人数（兵と農民の食を読む）
#   fis  期×主な 9 国（fiscal_s）：月・給付の請求・請求の在る月・歳入・借り・不履行・支払い率が 1 を切る月・請求÷名目の月の産出の和
#   dft  期×全ての国の和：国の四半期・国債の不履行の回数・支払い率が 1 を切る月・足りない月
#   close 種ごと：最後の四半期・人口の帳（行・残差の最大・1e-6 を超えた行・前の人口が無い行）・州の数・人口が頂点の 1/10〔1/2〕を割って終わった州・読んだ列に在った数でない値の数・飢えの死の 2 つの表の差
#   arty 年×（世界・清・清の外）：職人の人年・死・赤字（稼ぎ＜0）の人年・赤字の次の月の死・稼ぎの足りない人年・手元の足りない人年・稼ぎの和と食の代金の和（通貨のまま＝清だけで割る。世界の行は fold.py との照らし用）・入りと出（merch_s）
#   run  期×（世界・清）×続いた長さ（0＝稼ぎが食の代金に足りた月・1・2・3-6・7+＝足りない月の何か月目か）：職人の人月と死
#   hol  人口が頂点の 1/2 を割って終わった州の名・国・格・緯度・初めの人口・頂点・終わり・空洞化（1/10 を割った）か・例外の名簿（表に初めて出た時の格が植民地格・緯度 55 度以上・初めの人口 2 万人未満）の内か
#   sfm  期×国：国の四半期・足りない月・支払い率が 1 を切る月
#   qing 年（清だけ）：行政の足り具合・官僚の人数・職人への給付（relief_s：人月・届き×人月・食の代金・足りない額・請求・支払い率を掛けた額）
#   ★40 回目に足した表と列：
#   good の列 shopReal＝工房の作った量×値段÷物価（職人の 4 財の売り上げ・届いた投入で作った量＝売れ残りも入る）
#   jmp  選んだ年×食でない日用の財（sellr_s・全ての格の州）：（表には作り手の在る州だけが載る＝茶とコーヒーは産地だけ・家計の買いの跳ねは読めない）先月も今月も需要の在る州の数・2 倍以上か半分以下に跳ねた州の数（lastDemand÷targetStock。targetStock＝先月の需要×1）・うち 2 倍以上・今月の需要の和（量・家計の外の買い手も入る）
#   day  期（spend_s の区切りの始めの年）×主な 9 国×階級：食でない日用の財に払った額（その国の通貨・月）・量・量×参照の値段・全部の払い・受け取り
#   sav  選んだ年の末×主な 9 国×階級（class_s）：人数・貯え・稼ぎ・払い（その国の通貨）
#   und  10 年ごと×食でない日用の財（nationgood_s・全ての国の和・量）：需要・足りない量と参照の値段（pxgoods_s の列。財の参照の値段は走りの中で動かない）
#   hhg  期×食でない日用の財（主な 9 国の家計が買った量の和）
#   mon  選んだ年×国：専売の歳入（treasledger_s の StateMonopoly・その国の通貨・0 の国は出さない）
#   arty の列 cashSum・cashK＝（月初めの手持ち÷食の代金）×人年 の和と、その人年（食の代金が在る月だけ）
#   dis  年（dcont_s・全ての国）：大衆の人数・不満度×人数・闘争度×人数
import sys, os, re, glob, math, json, collections as C
from multiprocessing import Pool
N9 = ('イギリス', 'フランス', 'プロイセン', 'オーストリア', 'ロシア', '日本', 'アメリカ', '清', 'オスマン'); S9 = set(N9); G4 = ('衣料', '家具', '革製品', '陶磁器'); LAB = {'労働力', '農業労働力', '高度労働力'}
P = ((1784, 1815), (1816, 1849), (1850, 1899), (1900, 1949), (1900, 1929), (1930, 1949), (1820, 1850), (1820, 1835), (1826, 1829)); PQ = {y: [f'{a}-{b}' for a, b in P if a <= y <= b] for y in range(1783, 1951)}; P5 = ((1784, 1815), (1816, 1849), (1850, 1899), (1900, 1929), (1930, 1949)); per = lambda y: next((f'{a}-{b}' for a, b in P5 if a <= y <= b), None)
NY = {*range(1790, 1941, 10), 1913, 1949}; HY = {str(y) for y in (1800, 1820, 1830, 1840, 1850, 1860, 1870, 1880, 1900)}
HEAD = {'wld': ('year', 'realGdp', 'popK', 'soldierK', 'famineK', 'foodMetPop', 'regions', 'dailyMet', 'dailyTotal', 'facRef', 'facRefQ4', 'slots', 'artisanK'),
        'nat': ('year', 'nation', 'realGdp', 'nominalGdp', 'popK', 'foodMet', 'soldierK', 'famineK', 'adminFill', 'stateReach', 'tradeGdp', 'colonialRegions'),
        'cls': ('period', 'scope', 'class', 'personYearsK', 'famineK'), 'art': ('period', 'scope', 'personYearsK', 'famineK', 'shortCash', 'shortEarn', 'shortSav'),
        'evt': ('period', 'events', 'wK', 'before', 'at', 'after', 'eBefore', 'eAt', 'eAfter', 'months', 'monthsK'),
        'hand': ('year', 'scope', 'artisanK', 'capacity', 'output', 'capProfit', 'capInput', 'ratioNum', 'ratioDen', 'rawNum', 'rawDen'),
        'good': ('year', 'scope', 'good', 'qShop', 'qHome', 'qFactory', 'valueReal', 'factoryValueReal', 'factoryProfitReal', 'shopRef', 'valueGold', 'shopReal'),
        'sol': ('year', 'class', 'popK', 'eatenQty', 'metK'), 'fis': ('period', 'nation', 'months', 'claimWelfare', 'claimMonths', 'revenue', 'borrowed', 'defaults', 'payBelow1Months', 'claimOverGdpSum'),
        'dft': ('period', 'nationQuarters', 'defaults', 'payBelow1Months', 'shortfallMonths'), 'close': ('lastQ', 'rows', 'maxRel', 'over', 'unread', 'regions', 'hollow', 'half', 'nonfinite', 'famineGap', 'hollowOut'),
        'arty': ('year', 'scope', 'personYearsK', 'famineK', 'deficit', 'famineAfterDeficit', 'shortEarn', 'shortCash', 'earnSum', 'billSum', 'inK', 'outK', 'cashSum', 'cashK'), 'run': ('period', 'scope', 'length', 'personMonthsK', 'famineK'),
        'hol': ('region', 'nation', 'tier', 'lat', 'firstK', 'peakK', 'lastK', 'hollow', 'exempt'), 'sfm': ('period', 'nation', 'nationQuarters', 'shortfallMonths', 'payBelow1Months'),
        'qing': ('year', 'adminFill', 'bureaucratK', 'artisanMonthsK', 'reachMonthsK', 'bill', 'shortfall', 'claim', 'asked'),
        'jmp': ('year', 'good', 'states', 'jump', 'up', 'demand'), 'day': ('start', 'nation', 'class', 'pay', 'qty', 'refQty', 'payAll', 'receipt'), 'sav': ('year', 'nation', 'class', 'sizeK', 'savings', 'earned', 'paid'),
        'und': ('year', 'good', 'demand', 'shortage', 'ref'), 'hhg': ('start', 'good', 'qty'), 'mon': ('year', 'nation', 'value'), 'dis': ('year', 'massK', 'discontent', 'militancy'), 'reg': ('period', 'region', 'firstNation', 'firstIn9', 'famineIn9', 'famineOut9', 'popYearsIn9', 'popYearsOut9')}
FD = {'加工肉', '干物', '缶詰'}; JY = {str(y) for y in (*range(1790, 1941, 10), 1913, 1949)}   # FD＝日用の格の食（食の塊で買う＝この線の外）
LAT = {x['name']: x['lat'] for x in json.load(open(os.environ.get('POST_PLACES', 'PriceOfBread.SimCore/places.json'), encoding='utf-8'))}   # 州の緯度（走った木のデータ）
REF = {'衣料': .894, '家具': .94175, '革製品': .9615, '陶磁器': .731}   # 参照の値段（Catalog.RefPrices・34c4adfbc の走り keep_2330 の表 pxgoods_s の列 refPriceIndex）。factory_s の outputRefValuePerMonth と同じ物差し
NF = C.Counter(); P4 = {'1784-1815', '1816-1849', '1850-1899', '1900-1949'}
def fl(x, tag):
    """数でない値は 0 にして数える（読み手が〈決められない〉にする）"""
    try: v = float(x)
    except ValueError: v = math.nan
    if v == v and abs(v) < 1e30: return v
    NF[tag] += 1; return 0.0
def rows(D, t, s, need, years=None):
    """名で選んだ列だけ（列が無ければ止まる）。years＝先頭の列が年の表で、読む年の字の集まり"""
    with open(f'{D}/{t}_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) for c in need]; m = max(I) + 1; assert years is None or h[0] == 'year', t
        for l in f:
            if years is not None and l[:4] not in years: continue
            v = l.rstrip('\r\n').split('\t', m); yield [v[i] for i in I]
sc = lambda n: ('世界',) + (('9国',) if n in S9 else ()) + (('清',) if n == '清' else ())
def one(a):
    D, s = a; NF.clear(); O = {k: [] for k in HEAD}; W = C.defaultdict(lambda: [0.0] * 12); N = C.defaultdict(lambda: [0.0] * 10); X = C.defaultdict(lambda: [0.0] * 4); GDP = {}; dflt = {}; SF = C.defaultdict(lambda: [0.0] * 3); QG = C.defaultdict(lambda: [0.0] * 8); AY = C.defaultdict(lambda: [0.0] * 12); RN = C.defaultdict(lambda: [0.0] * 2)
    # --- 国
    for q, y, n, p, r, g, so, fd, col, pb, sm, dc in rows(D, 'nation', s, ('quarter', 'year', 'nation', 'populationK', 'realGdpPerYear', 'nominalGdpPerYear', 'soldierK', 'foodMetShare', 'colonialRegions', 'payRateBelowOneMonths', 'shortfallMonths', 'sovereignDefaultCumulativeCount')):
        y = int(y); p, r, g, so, fd, col, pb, sm, dc = (fl(x, 'nation.' + k) for x, k in zip((p, r, g, so, fd, col, pb, sm, dc), ('人口', '実質の産出', '名目の産出', '兵', '食の届き', '植民地', '1 を切る月', '足りない月', '不履行'))); w = W[y]; w[0] += r / 4; w[1] += p / 4; w[2] += so / 4; w[4] += fd * p / 4
        if n in S9:
            GDP[n, int(q)] = g / 12
            if y in NY: v = N[y, n]; v[0] += r / 4; v[1] += g / 4; v[2] += p / 4; v[3] += fd / 4; v[4] += so / 4; v[9] = col
        if per(y): v = X[per(y)]; v[0] += 1; v[1] += max(0, dc - dflt.get(n, 0)); v[2] += pb; v[3] += sm; v = SF[per(y), n]; v[0] += 1; v[1] += sm; v[2] += pb
        dflt[n] = dc
    for y, n, a_, b_ in rows(D, 'admrule', s, ('year', 'nation', 'adminFillShare', 'stateReachShare')):
        if n in S9 and int(y) in NY: v = N[int(y), n]; v[6] += fl(a_, 'admrule') / 4; v[7] += fl(b_, 'admrule') / 4
    for y, n, a_ in rows(D, 'admrule', s, ('year', 'nation', 'adminFillShare')):
        if n == '清': QG[int(y)][0] += fl(a_, 'admrule') / 4
    for y, n, a_ in rows(D, 'scalars', s, ('year', 'nation', 'tradeToGdpRatio')):
        if n in S9 and int(y) in NY: N[int(y), n][8] += fl(a_, 'scalars') / 4
    for y, m, t in rows(D, 'satneeds', s, ('year', 'dailyMet', 'dailyTotal')): W[int(y)][6] += fl(m, 'satneeds'); W[int(y)][7] += fl(t, 'satneeds')
    for q, y, v in rows(D, 'factory', s, ('quarter', 'year', 'outputRefValuePerMonth')):
        v = fl(v, 'factory'); W[int(y)][8] += v / 4
        if int(q) % 4 == 3: W[int(y)][9] += v
    for y, v in rows(D, 'fslot', s, ('year', 'scaleSum')): W[int(y)][10] += fl(v, 'fslot') / 4
    # --- 人口の帳
    RG = {}; FN = {}; pk = {}; cl = [0, 0.0, 0, 0]; lastq = -1; held = C.Counter(); yq = {}; info = {}
    for q, y, n, r, ti, b, k, fa, z in rows(D, 'popclose', s, ('quarter', 'year', 'nation', 'region', 'tier', 'prevPopulationK', 'populationK', 'deathsFamineK', 'residualClosedK')):
        q, y = int(q), int(y); lastq = max(lastq, q); yq[y] = max(yq.get(y, -1), q); held[q] += 1; k = fl(k, 'popclose.人口'); fa = fl(fa, 'popclose.飢えの死'); W[y][3] += fa
        if n in S9 and y in NY: N[y, n][5] += fa
        FN.setdefault(r, n)
        for p_ in PQ[y]:
            if p_ in P4: g_ = RG.setdefault((p_, r), [0.0] * 4); i_ = n not in S9; g_[i_] += fa; g_[2 + i_] += k / 4
        if r not in info: x = fl(b, 'popclose.初め') if b not in ('nan', '') else 0.0; info[r] = [x if x > 0 else k, n, ti, ti]
        info[r][1:3] = [n, ti]
        m = pk.get(r, (0, 0, 0)); pk[r] = (max(m[0], k), q, k if q != m[1] else m[2] + k); cl[0] += 1
        if b in ('nan', ''): cl[3] += 1      # その四半期に初めて国の物になった州＝前の人口が無い
        elif z in ('nan', '', 'inf', '-inf'): NF['popclose.残差'] += 1
        elif float(b) > 0: x = abs(float(z)) / float(b); cl[1] = max(cl[1], x); cl[2] += x > 1e-6
    for y in yq: W[y][5] = held[yq[y]]
    O['reg'] = [(p_, r, FN[r], int(FN[r] in S9), *v) for (p_, r), v in sorted(RG.items())]
    # --- 階級
    A = C.defaultdict(lambda: [0.0, 0.0]); fam = 0.0
    for q, y, n, c, z, f, ph in rows(D, 'clsflow', s, ('quarter', 'year', 'nation', 'className', 'sizeK', 'deathsFamineK', 'phase')):
        if ph != '0' or q == '-1': continue
        y = int(y); z = fl(z, 'clsflow'); f = fl(f, 'clsflow'); fam += f
        if c == '職人' and int(q) % 4 == 3: W[y][11] += z
        if c == '官僚' and n == '清': QG[y][1] += z / 4
        for p in PQ[y]:
            for g in sc(n): a_ = A[p, g, c]; a_[0] += z / 4; a_[1] += f
    O['cls'] = [(*k, *v) for k, v in sorted(A.items())]
    # --- 職人の月ごと
    A = C.defaultdict(lambda: [0.0] * 5); V = C.defaultdict(lambda: [0.0] * 10); last = {}; pv = {}
    for y, t, n, r, a_, b, cm, u, ea, sv, nf, fd in rows(D, 'artfam', s, ('year', 'tick', 'nation', 'region', 'artisanK', 'b', 'cMin', 'cheapUnit', 'earned', 'savingsEnd', 'needFill', 'famineDeaths')):
        y = int(y); t = int(t); a_, b, cm, u, ea, sv, nf, fd = (fl(x, 'artfam') for x in (a_, b, cm, u, ea, sv, nf, fd))
        for p in PQ[y]:
            for g in sc(n):
                v = A[p, g]; v[0] += a_ / 12; v[1] += fd
                if cm > 0: v[2] += a_ / 12 * (b < cm); v[3] += a_ / 12 * (ea < cm); v[4] += a_ / 12 * (sv < cm)
        if a_ > 0:   # 赤字と、足りない月の続き（人の居る月だけ・fold.py と同じ数え方）
            o = pv.get((n, r)); go = o is not None and t - o[0] == 30; sh = cm > 0 and ea < cm; ln = (o[2] + 1 if go else 1) if sh else 0; pv[n, r] = (t, ea, ln); kb = '0' if ln == 0 else '1' if ln == 1 else '2' if ln == 2 else '3-6' if ln < 7 else '7+'
            for g in ('世界', '清' if n == '清' else '清の外'):
                v = AY[y, g]; v[0] += a_ / 12; v[1] += fd; v[2] += a_ / 12 * (ea < 0); v[3] += fd * (go and o[1] < 0); v[4] += a_ / 12 * sh; v[5] += a_ / 12 * (cm > 0 and b < cm); v[6] += ea; v[7] += cm
                if cm > 0: v[10] += a_ / 12 * b / cm; v[11] += a_ / 12
                if g != '清の外':
                    for p in PQ[y]: v = RN[p, g, kb]; v[0] += a_; v[1] += fd
        for p in PQ[y]: v = V[p]; v[8] += 1; v[9] += a_
        o = last.get((n, r))   # o＝（前の月の番号・単価・届き・跳ねの控え〔前の届き・その月の届き・期〕）
        ev = None
        if o and t - o[0] == 30:
            if o[3]:
                for p in o[3][2]: v = V[p]; v[0] += 1; v[1] += a_; v[2] += a_ * o[3][0]; v[3] += a_ * o[3][1]; v[4] += a_ * nf; v[5] += o[3][0]; v[6] += o[3][1]; v[7] += nf
            if o[1] > 0 and u > 1.3 * o[1]: ev = (o[2], nf, PQ[y])
        last[n, r] = (t, u, nf, ev)
    O['art'] = [(*k, *v) for k, v in sorted(A.items())]; O['evt'] = [(k, *v) for k, v in sorted(V.items())]
    for y, n, i_, o_ in rows(D, 'merch', s, ('year', 'nation', 'artInK', 'artOutK')):
        if i_ == o_ == 'nan': continue   # 職人の出入りの表がまだ無い州と四半期（母集合の外・artK も nan）
        for g in ('世界', '清' if n == '清' else '清の外'): v = AY[int(y), g]; v[8] += fl(i_, 'merch'); v[9] += fl(o_, 'merch')
    with open(f'{D}/relief_s{s}.tsv', encoding='utf-8-sig') as f: h = f.readline().rstrip('\r\n').split('\t'); paid = 'askedTimesRate' if 'askedTimesRate' in h else 'paid'   # (2343) で列の名が替わった（値は同じ）
    for y, n, c, m, re_, pm, bi, sh, c1, c2, c3, pa in rows(D, 'relief', s, ('year', 'nation', 'className', 'months', 'reachSum', 'popMonthsK', 'bill', 'shortfall', 'claimPoor', 'claimUnemployment', 'claimPension', paid)):
        if n != '清' or c != '職人': continue
        m, re_, pm, bi, sh, c1, c2, c3, pa = (fl(x, 'relief') for x in (m, re_, pm, bi, sh, c1, c2, c3, pa)); v = QG[int(y)]; v[2] += pm; v[3] += pm * re_ / m if m > 0 else 0; v[4] += bi; v[5] += sh; v[6] += c1 + c2 + c3; v[7] += pa
    O['arty'] = [(*k, *v) for k, v in sorted(AY.items())]; O['run'] = [(*k, *v) for k, v in sorted(RN.items())]; O['sfm'] = [(*k, *v) for k, v in sorted(SF.items())]; O['qing'] = [(y, *v) for y, v in sorted(QG.items())]
    ex = lambda r: info[r][3] == 'Colonial' or abs(LAT.get(r, 0)) >= 55 or info[r][0] < 20
    O['hol'] = [(r, *info[r][1:3], LAT.get(r, -999), info[r][0], m, k, int(k < m / 10), int(ex(r))) for r, (m, _q, k) in sorted(pk.items()) if m > 0 and k < m / 2]
    # --- 工房と 4 財（10 年ごとの第 4 四半期の 1 か月）
    L = {}; M = {}; PR = {}; OWN = {}; WG = {}; WO = C.defaultdict(float); E = C.defaultdict(float); H = C.defaultdict(lambda: [0.0] * 9); Q = C.defaultdict(lambda: [0.0] * 9)
    S4 = os.path.exists(f'{D}/s4cost_s{s}.tsv')   # S11 の生には費用の物価の表が無い＝工房と 4 財の節だけを飛ばす
    for y, q, n, l, fx in (rows(D, 's4cost', s, ('year', 'q', 'nation', 'costPriceLevel', 'fxRate'), HY) if S4 else ()):
        if int(q) % 4 == 3: L[y, n] = (fl(l, 's4cost'), fl(fx, 's4cost'))
    for q, y, n, r, t, a_, w in (rows(D, 'merch', s, ('quarter', 'year', 'nation', 'region', 'tier', 'artisanK', 'workerK')) if S4 else ()):
        if y in HY and int(q) % 4 == 3: M[y, r] = (t == 'Colonial', fl(a_, 'merch'), fl(w, 'merch'), n)
    RD = {}; U = {}
    for g, ti, rf in rows(D, 'pxgoods', s, ('goodName', 'tier', 'refPriceIndex')):
        if ti == 'Daily' and g not in FD: RD[g] = fl(rf, 'pxgoods')
    for y, g, dm, sh in rows(D, 'nationgood', s, ('year', 'good', 'demandQty', 'shortageQty')):
        if g in RD: u = U.setdefault((int(y), g), [0.0, 0.0]); u[0] += fl(dm, 'nationgood'); u[1] += fl(sh, 'nationgood')
    O['und'] = [(*k, *u, RD[k[1]]) for k, u in sorted(U.items())]; J = C.defaultdict(lambda: [0, 0, 0, 0.0]); SN = set()
    for y, r, g, p, i, dm, ts in rows(D, 'sellr', s, ('year', 'region', 'good', 'price', 'inputPricePerUnit', 'lastDemand', 'targetStock'), HY | JY):
        if g in RD and (y, r, g) not in SN:   # 作り手 1 つに 1 行＝州と財の組で 1 回だけ数える
            SN.add((y, r, g)); dm, ts = fl(dm, 'sellr'), fl(ts, 'sellr'); v = J[int(y), g]; v[3] += dm
            if dm > 0 and ts > 0: v[0] += 1; v[1] += dm >= 2 * ts or dm <= ts / 2; v[2] += dm >= 2 * ts
        if y not in HY: continue
        if g in REF: PR[y, r, g] = (fl(p, 'sellr'), fl(i, 'sellr'))
        elif g == '労働力': WG[y, r] = fl(p, 'sellr')
    miss = 0
    for y, r, n, g, rc, rgo, c, o, i, pf, lr in (rows(D, 'prodcap', s, ('year', 'region', 'ownerNation', 'good', 'recipe', 'isRgo', 'capacity', 'output', 'lastInputFill', 'profitFactor', 'laborRationMin'), HY) if S4 else ()):
        if g == '労働力': WO[y, r] += fl(o, 'prodcap'); continue
        if g not in REF or rgo == '1' or (y, r, g) not in PR: continue
        l, fx = L.get((y, n), (0, 0)); o = fl(o, 'prodcap'); price, inp = PR[y, r, g]
        if not l > 0: miss += 1; continue
        k = 0 if rc == '工房' else 1 if rc == '家内工業' else 2; v = o * price / l; pr = fl(pf or '0', 'prodcap')
        for z in ('世界', '清') if n == '清' else ('世界',):
            u = Q[y, z, g]; u[k] += o; u[3] += v; u[7] += o * price * fx
            if k == 2: u[4] += v; u[5] += v * (1 - 1 / (1 + .5 * pr))
            if k == 0: u[6] += o * REF[g]; u[8] += v
        if k == 0 and (y, r) in M:
            OWN[y, r] = n; c, i = fl(c, 'prodcap'), fl(i or '0', 'prodcap'); E[y, r] += o * (price - inp)
            for z in ('全部', '植民地' if M[y, r][0] else '本国') + (('清',) if n == '清' else ()): h = H[y, z]; h[1] += c; h[2] += o; h[3] += c * pr; h[4] += c * i
    for (y, r), (co, a_, w, n) in M.items():
        zz = ('全部', '植民地' if co else '本国') + (('清',) if n == '清' else ())
        for z in zz: H[y, z][0] += a_
        if a_ > 1e-6 and w > 1e-6 and WG.get((y, r), 0) > 0 and WO[y, r] > 0 and (y, r) in E:
            wage = WO[y, r] * WG[y, r] / w; l = L.get((y, OWN[y, r]), (0, 0))[0]   # l＞0 は上の作り手の輪で確かめ済み
            for z in zz: h = H[y, z]; h[5] += E[y, r] / l; h[6] += a_ * wage / l; h[7] += E[y, r]; h[8] += a_ * wage
    if miss: NF['費用の物価が無い行'] += miss
    O['hand'] = [(*k, *v) for k, v in sorted(H.items())]; O['good'] = [(*k, *v) for k, v in sorted(Q.items())]
    # --- 日用の払い・貯え・不満度
    O['jmp'] = [(*k, *v) for k, v in sorted(J.items())]; V = C.defaultdict(lambda: [0.0] * 5); HG = C.defaultdict(float)
    for q, n, c, kd, sl, ti, pa, qt, re_ in rows(D, 'spend', s, ('firstQuarter', 'nation', 'className', 'kind', 'slotName', 'tier', 'payPerMonth', 'qtyPerMonth', 'receiptPerMonth')):
        if n not in S9: continue
        k = 1783 + int(q) // 4, n, c
        if kd == 'class': V[k][3] += fl(pa, 'spend'); V[k][4] += fl(re_, 'spend')
        elif kd == 'good' and ti == 'Daily' and sl not in FD: pa, qt = fl(pa, 'spend'), fl(qt, 'spend'); v = V[k]; v[0] += pa; v[1] += qt; v[2] += qt * RD[sl]; HG[k[0], sl] += qt
    O['day'] = [(*k, *v) for k, v in sorted(V.items())]; O['hhg'] = [(*k, v) for k, v in sorted(HG.items())]; V = {}
    for tm, n, y, c, z, sv, ea, pa in rows(D, 'class', s, ('time', 'nation', 'year', 'className', 'sizeK', 'savingsStock', 'earnedPerMonth', 'paidPerMonth')):
        if n in S9 and y in JY and tm[:1] == 'q' and int(tm[1:]) % 4 == 3: V[int(y), n, c] = tuple(fl(x, 'class') for x in (z, sv, ea, pa))
    O['sav'] = [(*k, *v) for k, v in sorted(V.items())]; V = C.defaultdict(lambda: [0.0] * 3)
    for y, m, d_, mi in rows(D, 'dcont', s, ('year', 'massPopK', 'discontentMeanShare', 'militancyMeanShare')):
        m = fl(m, 'dcont')
        if m > 0: v = V[int(y)]; v[0] += m / 4; v[1] += m / 4 * fl(d_, 'dcont'); v[2] += m / 4 * fl(mi, 'dcont')
    O['dis'] = [(y, *v) for y, v in sorted(V.items())]; V = C.defaultdict(float)
    for y, n, it, x in rows(D, 'treasledger', s, ('year', 'nation', 'item', 'value')):
        if it == 'StateMonopoly' and y in JY: V[int(y), n] += fl(x, 'treasledger')
    O['mon'] = [(*k, v) for k, v in sorted(V.items()) if v]
    # --- 兵の食・財政
    V = C.defaultdict(lambda: [0.0] * 3); FO = ['qty_' + g for g in ('パン', '米', '野菜', 'ジャガイモ', 'トウモロコシ', '加工肉', '干物', '缶詰')]
    for y, n, c, p, su, *f in rows(D, 'f2c', s, ('year', 'nation', 'className', 'popK', 'subQty', *FO)):
        p = fl(p, 'f2c'); e = fl(su, 'f2c') + sum(fl(x, 'f2c') for x in f); v = V[int(y), c]; v[0] += p; v[1] += e; v[2] += min(p, e / 1.1)   # 食の必要＝1 人 1.1
    O['sol'] = [(*k, *v) for k, v in sorted(V.items())]
    F = C.defaultdict(lambda: [0.0] * 8); dflt = {}; m0 = None
    for m, n, y, cw, re_, bo, dc, pr in rows(D, 'fiscal', s, ('monthIndex', 'nation', 'year', 'claimWelfarePerMonth', 'revenueBasePerMonth', 'ledgerBorrowPerMonth', 'defaultCount', 'payRateShare')):
        m = int(m); m0 = m if m0 is None else m0; cw, re_, bo, dc, pr = (fl(x, 'fiscal') for x in (cw, re_, bo, dc, pr)); g = GDP.get((n, (m - m0) // 3), 0)
        if n in S9 and per(int(y)):
            v = F[per(int(y)), n]
            for i, x in enumerate((1, cw, cw > 0, re_, bo, max(0, dc - dflt.get(n, 0)), pr < 1 - 1e-9, cw / g if g > 0 else 0)): v[i] += x
        dflt[n] = dc
    O['fis'] = [(*k, *v) for k, v in sorted(F.items())]; O['dft'] = [(k, *v) for k, v in sorted(X.items())]; O['wld'] = [(y, *v) for y, v in sorted(W.items())]; O['nat'] = [(*k, *v) for k, v in sorted(N.items())]
    tot = sum(v[3] for v in W.values()); O['close'] = [(lastq, *cl, len(pk), sum(m > 0 and k < m / 10 for m, _q, k in pk.values()), sum(m > 0 and k < m / 2 for m, _q, k in pk.values()), sum(NF.values()), abs(fam - tot) / tot if tot > 0 else 0.0, sum(m > 0 and k < m / 10 and not ex(r) for r, (m, _q, k) in pk.items()))]
    return s, O, dict(NF)
if __name__ == '__main__':
    D, OUT = sys.argv[1:3]; S = sorted(int(re.search(r'_s(\d+)\.tsv$', p).group(1)) for p in glob.glob(D + '/nation_s*.tsv')); S = [s for s in S if len(sys.argv) < 4 or str(s) in sys.argv[3].split(',')]; assert S, '生が無い'
    F = {k: open(f'{OUT}_{k}.tsv', 'w', encoding='utf-8', newline='\n') for k in HEAD}
    for k, f in F.items(): f.write('\t'.join(('seed', *HEAD[k])) + '\n')
    with Pool(int(os.environ.get('POST_POOL', '3'))) as p:
        for s, O, nf in p.imap(one, [(D, s) for s in S]):
            for k, f in F.items(): f.write(''.join('\t'.join([str(s), *('%.7g' % x if isinstance(x, float) else str(x) for x in v)]) + '\n' for v in O[k])); f.flush()
            print('種', s, {k: len(v) for k, v in O.items()}, '数でない値', nf or 0, flush=True)
