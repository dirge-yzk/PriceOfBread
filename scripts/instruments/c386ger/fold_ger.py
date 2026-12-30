# (2421) 線 c386ger の畳む台本（前の本番 E:/PoB_work/germspread90/kit/post88.py の写し。変えたのはこの頭の 2 行だけ＝数え方は事前登録 [6] のまま）。使い方：python -I -X utf8 fold_ger.py <生の置き場（M か S11）> <先の場所> [種,種…]　畳んだ物は read_ger.py が読む
#   年は四半期の番号から出す（1783＋番号÷4）。生の表の年の札は使わない（年ごとの表 popyear・mbilln・nationgood だけは札が本当の年）。
#   hsh 種×表×四半期：行の数と指紋（idn は増えた 3 列を除き、四半期の札を 1 戻す）／kn 種×解禁の行（disc の E）／grm 種×四半期：国の数・細菌学を知る国・到達が 0 でない国・到達の最大（main の木では −1）
#   nat 種×年×国（年の最後の四半期）：人口・実の産出・兵／fam 種×年×国：飢えの死・飢えの層の人月・生まれ／car 種×年×国：診療の足り・医者／lit 種×年×国（1875〜）：識字・新聞の足り・到達・伝わりの点（最後の四半期）
#   liv 種×年×国：細菌学を知っているか（engineer の T・8 四半期ごと）／prc 種×年×財：作った量・欲しい量・金建ての値段／chk 種：最後の四半期・四半期の数・数でない値
import collections as C, glob, hashlib, json, math, os, re, sys
from multiprocessing import Pool
NEW = ('knownGerm', 'reachGerm', 'transGerm'); GERM = '細菌学'
HEAD = {'hsh': ['s', 'table', 'q', 'rows', 'sha'], 'kn': ['s', 'q', 'uid', 'nation', 'row', 'tech', 'need', 'trans'], 'grm': ['s', 'q', 'nations', 'known', 'reachPos', 'reachMax'], 'nat': ['s', 'year', 'nation', 'popK', 'gdp', 'soldK'],
        'fam': ['s', 'year', 'nation', 'popK', 'famineK', 'hungerPMK', 'birthsK'], 'car': ['s', 'year', 'nation', 'quarters', 'care', 'doctorK'], 'lit': ['s', 'year', 'nation', 'literacy', 'news', 'reach', 'trans'],
        'liv': ['s', 'year', 'nation', 'known'], 'prc': ['s', 'year', 'good', 'made', 'demand', 'priceGold'], 'chk': ['s', 'lastQ', 'quarters', 'badN', 'badCols']}
def one(a):
    D, s = a; bad = C.Counter(); R = {t: [] for t in HEAD if t != 'chk'}; qs = set()
    def rows(t):
        with open(f'{D}/{t}_s{s}.tsv', encoding='utf-8-sig') as f:
            k = {c: i for i, c in enumerate(f.readline().rstrip('\r\n').split('\t'))}
            for l in f:
                l = l.rstrip('\r\n'); v = l.split('\t')
                if len(v) != len(k): raise SystemExit(f'{t}_s{s} の行の列の数が違う（{len(v)}・見出しは {len(k)}）')
                yield k, v, l
    def num(x, c):
        try: v = float(x)
        except ValueError: v = math.nan
        if math.isfinite(v): return v
        bad[c] += 1; return 0.0
    H = {}
    def mark(t, q, l):
        e = H.setdefault((t, q), [0, hashlib.sha1()]); e[0] += 1; e[1].update(l.encode() + b'\n')
    N = {}
    for k, v, l in rows('nation'):
        q = int(v[k['quarter']]); mark('nation', q, l)
        if q < 0: continue
        qs.add(q); p, g, m = (num(v[k[c]], 'nation.' + c) for c in ('populationK', 'realGdpPerYear', 'soldierK'))
        if q % 4 == 3: e = N.setdefault((1783 + q // 4, v[k['nation']]), [0.0] * 3); e[0] += p; e[1] += g; e[2] += m
    R['nat'] = [(*k, *v) for k, v in sorted(N.items())]
    for k, v, l in rows('pop'): mark('pop', int(v[k['quarter']]), l)
    for k, v, l in rows('disc'):
        q = int(v[k['quarter']]); mark('disc', q, l)
        if v[k['kind']] == 'E': R['kn'].append((q, v[k['nationUid']], v[k['nation']], v[k['row']], *(num(v[k[c]], 'disc.' + c) for c in ('techTerm', 'needTerm', 'transmitTerm'))))
    for k, v, l in rows('engineer'):
        q = int(v[k['quarter']]); mark('engineer', q, l)
        if v[k['kind']] == 'T' and v[k['row']] == GERM: R['liv'].append((1783 + q // 4, v[k['nation']], int(v[k['knownFlag']])))
    G = {}; L = {}; has = None
    for k, v, l in rows('idn'):
        if has is None: has = all(c in k for c in NEW); cut = {k[c] for c in NEW if c in k}
        q = int(v[k['quarter']]) - 1; mark('idn', q, '\t'.join(x for i, x in enumerate(v) if i not in cut) if cut else l)
        e = G.setdefault(q, [0, 0, 0, 0.0] if has else [0, -1, -1, -1.0]); e[0] += 1
        if has:
            r = num(v[k['reachGerm']], 'idn.reachGerm'); e[1] += v[k['knownGerm']] == '1'; e[2] += r != 0; e[3] = max(e[3], r)
            if q % 4 == 3 and q >= 368: L.setdefault((1783 + q // 4, v[k['nation']]), [0.0, 0, 0.0, 0, 0.0, 0.0])[4:] = [r, num(v[k['transGerm']], 'idn.transGerm')]
    R['grm'] = [(q, *v) for q, v in sorted(G.items())]
    for t, c, i in (('reform', 'literacyShare', 0), ('ideology', 'newsFillLiterateMeanShare', 2)):
        for k, v, l in rows(t):
            q = int(v[k['quarter']])
            if q >= 368 and v[k[c]] != 'nan': e = L.setdefault((1783 + q // 4, v[k['nation']]), [0.0, 0, 0.0, 0, 0.0, 0.0]); e[i] += num(v[k[c]], t + '.' + c); e[i + 1] += 1
    R['lit'] = [(*k, e[0] / e[1] if e[1] else 0.0, e[2] / e[3] if e[3] else 0.0, e[4], e[5]) for k, e in sorted(L.items())]
    for k, v, l in rows('popyear'): R['fam'].append((int(v[k['year']]), v[k['nation']], *(num(v[k[c]], 'popyear.' + c) for c in ('populationK', 'deathsFamineK', 'hungerPersonMonthsK', 'birthsK'))))
    for k, v, l in rows('mbilln'):
        n = num(v[k['quarters']], 'mbilln.quarters'); R['car'].append((int(v[k['year']]), v[k['nation']], n, num(v[k['doctorCareQ']], 'mbilln.doctorCareQ') / n if n > 0 else 0.0, num(v[k['doctorK']], 'mbilln.doctorK')))
    P = {}
    for k, v, l in rows('nationgood'):
        if v[k['good']] in ('石鹸', '医薬品'):
            e = P.setdefault((int(v[k['year']]), v[k['good']]), [0.0, 0.0, 0.0]); d = num(v[k['demandQty']], 'nationgood.demand'); e[0] += num(v[k['producedQty']], 'nationgood.made'); e[1] += d
            if d > 0: e[2] += d * num(v[k['priceMeanGold']], 'nationgood.price')
    R['prc'] = [(*k, v[0], v[1], v[2] / v[1] if v[1] > 0 else 0.0) for k, v in sorted(P.items())]
    R['hsh'] = [(t, q, n, h.hexdigest()[:16]) for (t, q), (n, h) in sorted(H.items()) if q >= 0]
    R['chk'] = [(max(qs), len(qs), sum(bad.values()), json.dumps(dict(bad), ensure_ascii=False)[:300] if bad else '-')]
    return s, R
if __name__ == '__main__':
    D, OUT = sys.argv[1:3]; Z = sorted(int(re.search(r'_s(\d+)\.tsv$', p)[1]) for p in glob.glob(D + '/nation_s*.tsv')); Z = [s for s in Z if len(sys.argv) < 4 or str(s) in sys.argv[3].split(',')]; assert Z, '生が無い'; os.makedirs(OUT, exist_ok=True)
    O = {t: open(f'{OUT}/{t}.tsv', 'w', encoding='utf-8', newline='\n') for t in HEAD}
    for t, f in O.items(): f.write('\t'.join(HEAD[t]) + '\n')
    with Pool(int(os.environ.get('POST_POOL', '4'))) as p:
        for s, R in p.imap(one, [(D, s) for s in Z]):
            for t, f in O.items(): f.write(''.join('\t'.join([str(s), *('%.12g' % x if isinstance(x, float) else str(x) for x in v)]) + '\n' for v in R[t]))
            print('種', s, {t: len(v) for t, v in R.items()}, '札', R['chk'][0], flush=True)
