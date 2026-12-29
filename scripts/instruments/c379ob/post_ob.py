# (2393) c379ob 貿易の買う量の線の、生を畳む台本（元＝E:/PoB_work/overbuy67/arms67/post67.py。足したのは表 me と fd だけ・ほかの数え方は 1 字も変えない）。使い方：python -I -X utf8 post_ob.py <生の置き場> <先の場所> [種,種…]
#   年の札＝1783＋(q＋1)÷4（第 4 四半期は翌年の札・1783 年は 3 四半期）。10 年の区切り＝1783＋q÷4 の暦の年（1780 年代は 1783 年から）。番号が負の行（助走）は読まない。
#   wq  種×四半期の世界の和：国の数・実質の産出（年額）・人口・戦時月・内戦月・食の届かなかった量と人×月（f2_s・四半期の 3 か月の和）・越境の輸入の量（tb_s・3 か月の和・財の重みなし）
#   ny  種×年の札×主な 9 国：同じ物（産出と人口は四半期の和＝読む側が quarters で割る）
#   fam 種×年の札の世界：飢えの死・出生・自然の死・暴力の死
#   ng  種×表の在る年×財の世界の和（nationgood_s＝10 年ごとと 1913 年の、第 4 四半期の終わりの 1 か月）：作った量・欲しい量・足りない量・越境の輸入の量と額
#   hol 種×州：終わりの人口が頂点の 1/10 未満の州（頂点 1 千人以上）と、初めの人口 ／ jmp 種：国の実質の産出が 1 四半期で 100 倍を超えた行
#   me  種×10 年の世界の和：本国の州の商人の人数と、そのうち先月の手取り（merch_s の merchSettledPerMonth・四半期の 2 か月目の 1 か月ぶん）が 0 以下の人数。測りの枝の計器 overbuy_s の 2 か月目の列の近い数（人数の重み・元は字の読める人の重み）
#   fd  種×10 年の世界の和（記録だけ・腕の前の反証の指摘で足した）：州×四半期の行の数（前の人口 1 千人以上・初めて出た行〔fresh＝1・前の人口が無い〕は除く）・そのうち飢えの死が前の人口の 0.25% と 1% を超えた数・飢えの死（千人）。値段で数える〈深い飢饉の州×月〉（計器 overbuy_s）とは別の数
#   ob  種×10 年の世界の和：計器 overbuy_s（測りの枝だけ・無ければ行が 0） ／ chk 種：表ごとの四半期の数・数でない値
import collections as C, glob, json, math, os, re, sys
from multiprocessing import Pool
N9 = ('清', 'ロシア', 'オスマン', 'フランス', 'イギリス', 'プロイセン', 'オーストリア', '日本', 'アメリカ')
OB = ('hitRows', 'hitMoved', 'noBuyRows', 'merchReadK', 'merchReadNegK1', 'merchReadNegK2', 'merchReadNegK3', 'impRef', 'arrRef', 'foodNeed', 'foodShort', 'thinReadK', 'thinNegK', 'famineN', 'famineNeed', 'famineShort', 'closeRows', 'closeLeft', 'closeLeftRef')
HEAD = {'wq': ['s', 'q', 'nations', 'gdp', 'popK', 'war', 'civ', 'unmet', 'popMonths', 'impQ'], 'ny': ['s', 'year', 'nation', 'quarters', 'gdp', 'popK', 'war', 'unmet', 'popMonths', 'impQ'],
        'fam': ['s', 'year', 'famineK', 'birthsK', 'deathsK', 'killedK'], 'ng': ['s', 'year', 'good', 'made', 'demand', 'shortage', 'importQty', 'importValue'],
        'hol': ['s', 'region', 'nation', 'tier', 'lastQ', 'peakQ', 'firstK', 'peakK', 'endK'], 'jmp': ['s', 'q', 'nation', 'before', 'after'], 'ob': ['s', 'decade', *OB], 'me': ['s', 'decade', 'merchK', 'merchNegK'], 'fd': ['s', 'decade', 'rows', 'over025', 'over1', 'famineK'],
        'chk': ['s', 'lastQ', 'quarters', 'foodQuarters', 'tbQuarters', 'popQuarters', 'goodYears', 'obQuarters', 'nominalZeroN', 'badN', 'badCols']}
def one(a):
    D, s = a; bad = C.Counter(); zero = 0
    def rows(t):
        with open(f'{D}/{t}_s{s}.tsv', encoding='utf-8-sig') as f:   # 改行は \r\n（手元）と \n（Linux）のどちらでも同じに読む
            k = {c: i for i, c in enumerate(f.readline().rstrip('\r\n').split('\t'))}
            for l in f:
                v = l.rstrip('\r\n').split('\t')
                if len(v) != len(k): raise SystemExit(f'{t}_s{s} の行の列の数が違う（{len(v)}・見出しは {len(k)}）')
                yield k, v
    def num(x, c):
        try: v = float(x)
        except ValueError: v = math.nan
        if math.isfinite(v): return v
        bad[c] += 1; return 0.0
    lab = lambda q: 1783 + (q + 1) // 4
    W = {}; Y = {}; J = []; last = {}; Qn = set(); Qf = set(); Qt = set()
    for k, v in rows('nation'):
        q = int(v[k['quarter']])
        if q < 0: continue
        Qn.add(q); n = v[k['nation']]; g, p, w, c = (num(v[k[x]], 'nation.' + x) for x in ('realGdpPerYear', 'populationK', 'atWarMonths', 'civilWarMonths')); zero += not num(v[k['nominalGdpPerYear']], 'nation.nominal') > 0
        e = W.setdefault(q, [0] + [0.0] * 7); e[0] += 1; e[1] += g; e[2] += p; e[3] += w; e[4] += c
        i = v[k['nationIndex']], n; b = last.get(i)
        if b and b[0] == q - 1 and b[1] > 0 and g > 100 * b[1]: J.append((q, n, b[1], g))
        last[i] = (q, g)
        if n in N9: e = Y.setdefault((lab(q), n), [0] + [0.0] * 6); e[0] += 1; e[1] += g; e[2] += p; e[3] += w
    for t, cs, at, S in (('f2', ('unmetFoodQty', 'allPopK'), 0, Qf), ('tb', ('impQ',), 2, Qt)):
        for k, v in rows(t):
            q = int(v[k['q']])
            if q < 0: continue
            S.add(q); n = v[k['nation']]; e = W.setdefault(q, [0] + [0.0] * 7); y = Y.setdefault((lab(q), n), [0] + [0.0] * 6) if n in N9 else None
            for i, c in enumerate(cs):
                x = num(v[k[c]], f'{t}.{c}'); e[5 + at + i] += x
                if y: y[4 + at + i] += x
    F = {}; R = {}; X = {}; Qp = set(); c4 = ('deathsFamineK', 'birthsK', 'deathsNormalK', 'killedViolentK')
    for k, v in rows('popclose'):
        q = int(v[k['quarter']])
        if q < 0: continue
        Qp.add(q); e = F.setdefault(lab(q), [0.0] * 4)
        for i, c in enumerate(c4): e[i] += num(v[k[c]], 'popclose.' + c)
        b, w = 0.0 if v[k['fresh']] == '1' else num(v[k['prevPopulationK']], 'popclose.prev'), num(v[k['deathsFamineK']], 'popclose.famine'); x = X.setdefault((1783 + q // 4) // 10 * 10, [0, 0, 0, 0.0]); x[3] += w
        if b >= 1: x[0] += 1; x[1] += w > .0025 * b; x[2] += w > .01 * b
        p = num(v[k['populationK']], 'popclose.populationK'); r = R.setdefault(v[k['region']], ['', '', 0, 0, p, -1.0, 0.0]); r[0], r[1], r[2], r[6] = v[k['nation']], v[k['tier']], q, p
        if p > r[5]: r[3], r[5] = q, p
    G = {}; c5 = ('producedQty', 'demandQty', 'shortageQty', 'crossImportQty', 'crossImportValue')
    for k, v in rows('nationgood'):
        e = G.setdefault((int(v[k['year']]), v[k['good']]), [0.0] * 5)
        for i, c in enumerate(c5): e[i] += num(v[k[c]], 'nationgood.' + c)
    M = {}
    for k, v in rows('merch'):
        q = int(v[k['quarter']])
        if q < 0 or v[k['tier']] not in ('Core', 'Integrated'): continue
        n = num(v[k['merchantK']], 'merch.merchantK')
        if n > 1e-6: e = M.setdefault((1783 + q // 4) // 10 * 10, [0.0] * 2); e[0] += n; e[1] += 0.0 if num(v[k['merchSettledPerMonth']], 'merch.settled') > 0 else n
    B = {}; Qb = set()
    if os.path.exists(f'{D}/overbuy_s{s}.tsv'):
        for k, v in rows('overbuy'):
            q = int(v[k['quarter']])
            if q < 0: continue
            Qb.add(q); e = B.setdefault((1783 + q // 4) // 10 * 10, [0.0] * len(OB))
            for i, c in enumerate(OB): e[i] += num(v[k[c]], 'overbuy.' + c)
    return s, {'wq': [(q, *e) for q, e in sorted(W.items())], 'ny': [(*k, *e) for k, e in sorted(Y.items())], 'fam': [(y, *e) for y, e in sorted(F.items())], 'ng': [(*k, *e) for k, e in sorted(G.items())],
               'hol': [(r, *e) for r, e in sorted(R.items()) if e[5] >= 1 and e[6] < .1 * e[5]], 'jmp': J, 'ob': [(d, *e) for d, e in sorted(B.items())], 'me': [(d, *e) for d, e in sorted(M.items())], 'fd': [(d, *e) for d, e in sorted(X.items())],
               'chk': [(max(Qn, default=-1), len(Qn), len(Qf), len(Qt), len(Qp), len({y for y, _ in G}), len(Qb), zero, sum(bad.values()), json.dumps(dict(bad), ensure_ascii=False)[:300] if bad else '-')]}
if __name__ == '__main__':
    D, OUT = sys.argv[1:3]; Z = sorted(int(re.search(r'_s(\d+)\.tsv$', p).group(1)) for p in glob.glob(D + '/nation_s*.tsv')); Z = [s for s in Z if len(sys.argv) < 4 or str(s) in sys.argv[3].split(',')]; assert Z, '生が無い'; os.makedirs(OUT, exist_ok=True)
    O = {t: open(f'{OUT}/{t}.tsv', 'w', encoding='utf-8', newline='\n') for t in HEAD}
    for t, f in O.items(): f.write('\t'.join(HEAD[t]) + '\n')
    with Pool(int(os.environ.get('POST_POOL', '4'))) as p:
        for s, R in p.imap(one, [(D, s) for s in Z]):
            for t, f in O.items(): f.write(''.join('\t'.join([str(s), *('%.12g' % x if isinstance(x, float) else str(x) for x in v)]) + '\n' for v in R[t]))
            print('種', s, {t: len(v) for t, v in R.items()}, '札', R['chk'][0], flush=True)
