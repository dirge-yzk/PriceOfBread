# (2410) c383sea 海の荷の線の読み手の 1 段目＝計器の生 13 表を年×国の表へ畳む（枝 fx/seahaul の本番の台本 post73.py の写し。数え方は同じ）。使い方：python -I -X utf8 fold_sea.py <生の置き場> <先の場所> [種,種…]
#   旧い木（m2409 まで）と線の木のどちらの列の名でも読む（seaCapEnd／seaCapSailTimeEnd。線の木だけの列は無ければ nan）。
#   年は生の表の年の札のまま（四半期の番号 q の札＝1783＋(q＋1)÷4。1783 年は 3 四半期・最後の年は 1 四半期）。国の並び＝世界と N12（計器の 9 国＋スペイン・ネーデルラント・ポルトガル）。無い列は nan。
#   ny  種×年×国：国の数の平均・実質の産出（年額）の平均・人口の平均・汽船の割合の平均（世界は国の単純平均）
#   sh  種×年×国：年の終わりの船腹・計器の船の目標・運賃の受け取り・商船の買いの 7 列・船の力・海の潜在量・海の運び・港で待つ重さ（右の 4 つは線の木だけ・世界は和）
#   sc  種×年×国：海の容量の和・州の数・植民地格の州の数・海が詰まった州（律速率 < 1）の数・国の海の容量の和が 0 で詰まった州が在る国×四半期の数（世界は国の和・平均でなく和）。ほかは四半期の平均
#   js  種×年×国：年の終わりの四半期（番号 4×(年−1783)−1＝trnation_s の年の行と同じ時）の、詰まった州の数・国の船腹が計器の目標に届かない国の分・届いている国の分・年の行が無い国の分（世界は全ての国の和）
#       海の容量の単位は木で違う（基準＝重さ・港の設備を含む／線＝帆船の時間）＝2 つの木で割らない
#   sk  種×年×国：清算の突き合わせ capskip_s の、海の成約の重さ・陸の成約の重さ・海から陸へ替えた重さ・海で通らなかった重さ（売り手・買い手）の和と、誤りの 6 列の最大・残りの無い海の成約の数
#   pt  種×年×国：港の表 port_s の、設備の平均の和・潜在量の平均の和・設備が潜在量に届いた港の数・投資家か国庫が払った港の数（どちらも四半期の平均）・建てた設備の和
#   os  種×国：開幕の船の解き（解いたか・前の船腹・目標・後の船腹） ／ no 種×国（全ての国）：国の海の容量の和が 0 で詰まった州が在る四半期の数・そのうち取り分も全部 0（全ての港が凍った）・取り分が在るのに 0（船が無い）・初めの四半期
#   cp  種×四半期×国（全ての国）：州の数・植民地格の州の数・植民地格の州の名（清だけ） ／ hol 種：開幕の州のうち、HQ の人口が開幕の 1/10 未満の州の数と、開幕の州の数 ／ hp 種：HQ の人口が頂点の 1/10 未満の州の名・国・格・頂点・終わり（例外の名簿の州も入る）
#   ng  種×年（10 年おき）×国×（船と魚と石炭）：作った量・欲しい量・足りない量・在庫・欲しい量の重みの金建ての値段×量の和 ／ al 種×年×国：国をまたぐ輸入の額と輸出の額（全ての財）
#   tr  種×年（10 年おき）×国（買い手の国）×道（0＝陸だけ・1＝海を通る・残り＝計器が名指ししない組）：組の数・額・重さ・運賃・重さ×海の km
#   dsc 種：発見の行 ／ cn 種：運河の行 ／ war 種：戦争の行 ／ iv 種：侵略の行 ／ we 種×年×国：標的の試しのうち、通った数・船が不足で断られた数・陸の余りで断られた数 ／ chk 種：最後の四半期・四半期の数・表ごとの行の数・数でない値
import collections as C, glob, json, math, os, re, sys
from multiprocessing import Pool
N12 = ('清', 'ロシア', 'オスマン', 'フランス', 'イギリス', 'プロイセン', 'オーストリア', '日本', 'アメリカ', 'スペイン', 'ネーデルラント', 'ポルトガル'); WH = '世界'; NQ = (0, 80, 148, 208, 268, 340, 388, 520, 664); HQ = 664
GOODS = ('帆船', '汽船', '軍艦', '帆布', '漁獲', '干物', '石炭'); BUY = ('shipWantCapPerYear', 'shipBoughtOwnCapPerYear', 'shipBoughtOtherCapPerYear', 'shipShortMoneyCapPerYear', 'shipShortStockCapPerYear', 'shipBoughtSailCapPerYear', 'shipBoughtSteamCapPerYear')
SKW = ('seaWeight', 'landWeight', 'seaToLandWeight', 'seaCutSellerWeight', 'seaCutBuyerWeight'); SKE = ('seaCapOverMaxShare', 'seaLeftErrMaxShare', 'landPotErrMaxShare', 'landHaulErrMaxShare', 'seaPotShortMaxShare', 'seaHaulErrMaxShare')
RAW = ('nation', 'region', 'trnation', 'nationgood', 'trroute', 'disc', 'canal', 'wars', 'invade', 'warentry', 'capskip', 'osolve', 'port')
HEAD = {'ny': ['s', 'year', 'nation', 'nations', 'gdp', 'popK', 'steam'], 'sh': ['s', 'year', 'nation', 'cap', 'target', 'freight', 'want', 'own', 'other', 'shortMoney', 'shortStock', 'sail', 'steamBuy', 'power', 'pot', 'haul', 'wait'],
        'sc': ['s', 'year', 'nation', 'seaCap', 'regions', 'colonies', 'jammed', 'noShip'], 'sk': ['s', 'year', 'nation', 'sea', 'land', 'toLand', 'cutSell', 'cutBuy', 'over', 'left', 'landPot', 'landHaul', 'potShort', 'haulErr', 'noRoom'],
        'pt': ['s', 'year', 'nation', 'built', 'pot', 'full', 'paid', 'added'], 'os': ['s', 'nation', 'solved', 'before', 'target', 'after'], 'js': ['s', 'year', 'nation', 'jam', 'short', 'share', 'noRow'], 'no': ['s', 'nation', 'quarters', 'ice', 'zero', 'firstQ'], 'cp': ['s', 'q', 'nation', 'regions', 'colonies', 'names'], 'hol': ['s', 'hollow', 'open'], 'hp': ['s', 'region', 'nation', 'tier', 'peakK', 'endK'],
        'ng': ['s', 'year', 'nation', 'good', 'made', 'demand', 'shortage', 'stock', 'priceDemand'], 'al': ['s', 'year', 'nation', 'importValue', 'exportValue'], 'tr': ['s', 'year', 'nation', 'route', 'pairs', 'value', 'weight', 'freight', 'weightSeaKm'],
        'dsc': ['s', 'q', 'nation', 'tech', 'uid'], 'cn': ['s', 'canal', 'q', 'year'], 'war': ['s', 'startYear', 'civil', 'sideA', 'sideB', 'months', 'deadK'], 'iv': ['s', 'year', 'invader', 'target', 'isNation', 'submitted'], 'we': ['s', 'year', 'nation', 'ok', 'noShip', 'noSurplus'],
        'chk': ['s', 'lastQ', 'quarters', 'regQuarters', *(t + 'Rows' for t in RAW), 'badN', 'badCols']}
def one(a):
    D, s = a; bad = C.Counter(); cnt = C.Counter()
    def rows(t):
        with open(f'{D}/{t}_s{s}.tsv', encoding='utf-8-sig') as f:   # 改行は \r\n（手元）と \n（Linux）のどちらでも同じに読む
            k = {c: i for i, c in enumerate(f.readline().rstrip('\r\n').split('\t'))}
            for l in f:
                v = l.rstrip('\r\n').split('\t'); cnt[t] += 1
                if len(v) != len(k): raise SystemExit(f'{t}_s{s} の行の列の数が違う（{len(v)}・見出しは {len(k)}）')
                yield k, v
    def num(x, c):
        try: v = float(x)
        except ValueError: v = math.nan
        if math.isfinite(v): return v
        bad[c] += 1; return 0.0
    add = lambda e, w: [e.__setitem__(i, e[i] + x) for i, x in enumerate(w)]
    who = lambda n: (WH, n) if n in N12 else (WH,)
    Y = {}; yq = C.defaultdict(set); last = -1
    for k, v in rows('nation'):
        q = int(v[k['quarter']])
        if q < 0: continue
        last = max(last, q); y = int(v[k['year']]); yq[y].add(q); w = (1, *(num(v[k[c]], 'nation.' + c) for c in ('realGdpPerYear', 'populationK', 'shipSteamShare')))
        for g in who(v[k['nation']]): add(Y.setdefault((y, g), [0, 0.0, 0.0, 0.0]), w)
    S = {}; TG = {}
    for k, v in rows('trnation'):
        if v[k['shipCapacityEnd']] == 'nan': continue   # 年の終わりに国が無い行＝計器の決まり
        w = [num(v[k[c]], 'trnation.' + c) for c in ('shipCapacityEnd', 'shipTargetIndex', 'freightReceivedGoldPerYear')] + [num(v[k[c]], 'trnation.' + c) if c in k else math.nan for c in BUY]
        if 'shipPowerSailTimeEnd' in k:
            p = num(v[k['seaPotentialWeightEnd']], 'trnation.pot'); w += [num(v[k['shipPowerSailTimeEnd']], 'trnation.power'), p, num(v[k['seaHaulKmIndex']], 'trnation.haul'), p * num(v[k['seaPortWaitShareEnd']], 'trnation.wait') if p > 0 else 0.0]   # 荷の無い国の待ちの割合は nan＝計器の決まり
        else: w += [math.nan] * 4
        TG[int(v[k['year']]), v[k['nation']]] = w[0] < w[1] * (1 - 1e-9)   # 国の船腹が目標に届かないか
        for g in who(v[k['nation']]): add(S.setdefault((int(v[k['year']]), g), [0.0] * 14), w)
    R = {}; P = {}; NM = {}; rq = set(); O = {}; E = {}; F = {}; J = {}; PK = {}; EN = {}
    for k, v in rows('region'):
        q = int(v[k['quarter']]); cap = 'seaCapSailTimeEnd' if 'seaCapSailTimeEnd' in k else 'seaCapEnd'
        if q < 0: continue
        rq.add(q); n, col, p = v[k['nation']], v[k['tier']] == 'Colonial', num(v[k['populationK']], 'region.pop'); w = (num(v[k[cap]], 'region.seaCap'), 1, int(col), int(num(v[k['tradeThrottleEnd']], 'region.throttle') < 1))
        for g in who(n): add(R.setdefault((int(v[k['year']]), g), [0.0, 0, 0, 0, 0]), (*w, 0))
        e = F.setdefault((int(v[k['year']]), q, n), [0.0, 0, 0.0]); e[0] += w[0]; e[1] += w[3]; e[2] += num(v[k['regionShareEnd']], 'region.share')
        if p > PK.get(v[k['region']], -1.0): PK[v[k['region']]] = p
        if q == HQ: EN[v[k['region']]] = (n, v[k['tier']], p)
        if w[3] and q == 4 * (int(v[k['year']]) - 1783) - 1:
            lack = TG.get((int(v[k['year']]), n)); who_ = (1, int(lack is True), int(lack is False), int(lack is None))
            for g in who(n): add(J.setdefault((int(v[k['year']]), g), [0] * 4), who_)
        if q in NQ:
            add(P.setdefault((q, n), [0, 0]), (1, int(col)))
            if col and n == '清': NM.setdefault(q, []).append(v[k['region']])
        if q == 0: O[v[k['region']]] = p
        if q == HQ: E[v[k['region']]] = p
    NO = {}
    for (y, q, n), (free, jam, share) in sorted(F.items(), key=lambda x: x[0][1]):
        if free <= 1e-9 and jam:
            e = NO.setdefault(n, [0, 0, 0, q]); e[0] += 1; e[1] += share <= 1e-12; e[2] += share > 1e-12
            for g in who(n): R[y, g][4] += 1
    K = {}
    for k, v in rows('capskip'):
        if int(v[k['quarter']]) < 0: continue
        w = [num(v[k[c]], 'capskip.' + c) for c in SKW]; e = [num(v[k[c]], 'capskip.' + c) if c in k else math.nan for c in SKE]
        for g in who(v[k['nation']]):
            r = K.setdefault((int(v[k['year']]), g), [0.0] * 12); add(r, w); r[11] += num(v[k['seaDealsNoRoom']], 'capskip.noRoom')
            for i, x in enumerate(e, 5): r[i] = max(r[i], x) if x == x else math.nan
    PT = {}
    for k, v in rows('port'):
        if int(v[k['quarter']]) < 0: continue
        b, p = num(v[k['portCapacityEnd']], 'port.cap'), num(v[k['tradePotentialWeight']], 'port.pot'); w = (b, p, int(b >= p > 0), int(num(v[k['capitalPaidMoneyAtQuarterEnd']], 'port.capital') + num(v[k['statePaidMoneyAtQuarterEnd']], 'port.state') > 0), num(v[k['builtCapacity']], 'port.built'))
        for g in who(v[k['nation']]): add(PT.setdefault((int(v[k['year']]), g), [0.0, 0.0, 0, 0, 0.0]), w)
    OS = [(v[k['nation']], v[k['teSolvedFlag']], *(num(v[k[c]], 'osolve.' + c) for c in ('teCapacityBeforeStock', 'teTargetPredStock', 'teCapacityAfterStock'))) for k, v in rows('osolve')]
    G = {}; A = {}
    for k, v in rows('nationgood'):
        y = int(v[k['year']]); g, d, p = v[k['good']], num(v[k['demandQty']], 'nationgood.demand'), v[k['priceMeanGold']]
        for x in who(v[k['nation']]): add(A.setdefault((y, x), [0.0, 0.0]), (num(v[k['crossImportValue']], 'nationgood.imp'), num(v[k['crossExportValue']], 'nationgood.exp')))
        if g not in GOODS: continue
        w = (num(v[k['producedQty']], 'nationgood.made'), d, num(v[k['shortageQty']], 'nationgood.short'), num(v[k['stockQty']], 'nationgood.stock'), d * num(p, 'nationgood.price') if d > 0 and p != 'nan' else 0.0)   # 値段の nan は売り買いの無い国×財＝計器の決まり
        for x in who(v[k['nation']]): add(G.setdefault((y, x, g), [0.0] * 5), w)
    T = {}
    for k, v in rows('trroute'):
        y = int(v[k['year']]); rt = v[k['routeCode']]; val, wt, fr = (num(v[k[c]], 'trroute.' + c) for c in ('valueGoldPerYear', 'weightUnitsPerYear', 'freightGoldPerYear'))
        if rt == '': add(T.setdefault((y, WH, '残り'), [0] + [0.0] * 4), (1, val, wt, fr, 0.0)); continue
        for g in who(v[k['buyerNation']]): add(T.setdefault((y, g, rt), [0] + [0.0] * 4), (1, val, wt, fr, wt * num(v[k['realSeaKm']], 'trroute.sea')))
    W = {}
    for k, v in rows('warentry'):
        w = [num(v[k[c]], 'warentry.' + c) for c in ('r_ok', 'r_ship', 'r_surplus')]
        for g in who(v[k['nation']]): add(W.setdefault((int(v[k['year']]), g), [0.0] * 3), w)
    ev = [(int(v[k['quarter']]), v[k['nation']], v[k['row']], v[k['nationUid']]) for k, v in rows('disc') if v[k['kind']] == 'E']
    cn = [(v[k['canalId']], v[k['openedQuarter']], v[k['openedYear']]) for k, v in rows('canal')]
    war = [tuple(v[k[c]] for c in ('startYear', 'civilWarFlag', 'sideA', 'sideB', 'months', 'deadK')) for k, v in rows('wars')]
    iv = [tuple(v[k[c]] for c in ('year', 'invader', 'target', 'targetIsNation', 'submitted')) for k, v in rows('invade')]
    m = lambda e, y: [x / len(yq[y]) for x in e]; L = lambda D: [(*k, *v) for k, v in sorted(D.items())]
    return s, {'ny': [(*k, *(x / len(yq[k[0]]) for x in v[:3]), v[3] / v[0]) for k, v in sorted(Y.items())], 'sh': L(S), 'sc': [(*k, *m(v[:4], k[0]), v[4]) for k, v in sorted(R.items())], 'sk': L(K), 'pt': [(*k, *m(v[:4], k[0]), v[4]) for k, v in sorted(PT.items())], 'os': OS, 'js': L(J), 'no': [(n, *v) for n, v in sorted(NO.items())],
               'cp': [(*k, *v, '・'.join(sorted(NM.get(k[0], []))) or '-' if k[1] == '清' else '-') for k, v in sorted(P.items())], 'hol': [(sum(E.get(r, 0.0) < .1 * p for r, p in O.items() if p > 0), sum(p > 0 for p in O.values()))], 'hp': [(r, *EN[r][:2], PK[r], EN[r][2]) for r in sorted(EN) if EN[r][2] < .1 * PK[r]],
               'ng': [x for x in L(G) if x[0] % 10 == 0], 'al': L(A), 'tr': [x for x in L(T) if x[0] % 10 == 0], 'dsc': ev, 'cn': cn, 'war': war, 'iv': iv, 'we': L(W),
               'chk': [(last, sum(map(len, yq.values())), len(rq), *(cnt[t] for t in RAW), sum(bad.values()), json.dumps(dict(bad), ensure_ascii=False)[:300] if bad else '-')]}
if __name__ == '__main__':
    D, OUT = sys.argv[1:3]; Z = sorted(int(re.search(r'_s(\d+)\.tsv$', p).group(1)) for p in glob.glob(D + '/nation_s*.tsv')); Z = [s for s in Z if len(sys.argv) < 4 or str(s) in sys.argv[3].split(',')]; assert Z, '生が無い'; os.makedirs(OUT, exist_ok=True)
    O = {t: open(f'{OUT}/{t}.tsv', 'w', encoding='utf-8', newline='\n') for t in HEAD}
    for t, f in O.items(): f.write('\t'.join(HEAD[t]) + '\n')
    with Pool(int(os.environ.get('POST_POOL', '4'))) as p:
        for s, R in p.imap(one, [(D, s) for s in Z]):
            for t, f in O.items(): f.write(''.join('\t'.join([str(s), *('%.12g' % x if isinstance(x, float) else str(x) for x in v)]) + '\n' for v in R[t]))
            print('種', s, {t: len(v) for t, v in R.items()}, '札', R['chk'][0], flush=True)
