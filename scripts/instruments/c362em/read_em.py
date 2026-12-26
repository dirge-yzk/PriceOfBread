# (2318) c362em 商人の居ない州の輸入の読み手。引数＝腕の生 基線の生 種の始 種の終 [gate]。
# 終了：0＝狙いの量の門を通る（世界の数の門 4 の破れは印字だけ）・1＝狙いの量の門の破れ・2＝決められない（列が無い・全部 0・母集合が空・欠けた種・読みが合わない）。gate を付けない時はいつも 0。
# 門（1783〜1849 年の札・種の和）：
#   門 1〈狙いの量〉人口の帳の残差 ≦ 1e-6（popclose_s）・相続の段の後に空の層へ残った借り 0 件（cearn_s emptyDebtAfterEstate・全期）。お金の和と〈家計の与信＝借りの和〉は表に無い＝完走（本体の見張り）と試験（ConservationTests・leakhunt）が見る。
#   門 2〈狙いの量〉商人 0 の州の清算のうち枠を使い切った割り ≦ 8%。門 3〈狙いの量〉返した後の借りが州の貯蓄の半分を超える割り ≦ 10%。
#   門 5〈狙いの量〉商人 0 の州×四半期のうち輸入の払いが 0 の割り ≦ 10%。
#   門 4〈世界の数〉empty0_m2316.txt の州（基線の種 1〜10 の半分以上で開幕に商人 0）の 1850 年の札の人口の和が、基線の組の平均の 0.90 倍以上（組どうし・種を対にしない）。
# 記録の行（採否に使わない）：商人 0 の州の飢え（充足 0.6 未満）を層の借りで分けた割り（借り 0／貯蓄の半分まで／半分超・四半期の末の値・M だけ）と、商人が入った州で住民に前の借りが残る清算（cearn_s の billWithHeirDebtClearings・heirDebtAfterSettleSum）。
# 引数が tables <名簿> だけの時は、S11 の表の名簿に門の要る表が在るかだけを見る（欠けたら終了 2）。
# 開幕の商人 0 の州は merch_s（M にも S11 にも在る）の四半期 0 の merchantEmpty。cpop_s は M だけ＝S11 では飢えの割りの行が欠ける。
# 年は表の札（札 1784 は通しの四半期 3＝1783 年第 4 四半期から）。
import sys, os, math, collections, statistics as st
from concurrent.futures import ProcessPoolExecutor
H = os.path.dirname(os.path.abspath(__file__)); LAST = 667
PER = (('1783', 1783, 1783), ('1784〜99', 1784, 1799), ('1800〜15', 1800, 1815), ('1816〜49', 1816, 1849), ('1850〜1913', 1850, 1913), ('1914〜49', 1914, 1949)); PN = [p[0] for p in PER]; EARLY = PN[:4]
YP = {y: k for k, lo, hi in PER for y in range(lo, hi + 1)}
NEW = ('noMerchantClearings', 'noMerchantFrameSpentClearings', 'noMerchantDebtOverHalfClearings')
SHIPN = ('イギリス', 'スペイン', 'ネーデルラント', 'フランス', 'ポルトガル')
TABS = ('cearn', 'merch', 'region', 'clsflow', 'nation', 'trnation', 'popclose')
def rows(p, need, opt=()):
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(c) for c in need] + [h.index(c) if c in h else -1 for c in opt]; m = max(ix) + 1
        for l in f:
            v = l.rstrip('\r\n').split('\t', m); yield [v[i] if i >= 0 else None for i in ix]
def one(a):
    d, s, R = a; O = collections.defaultdict(float); G = collections.defaultdict(float); why = []; bad = collections.Counter(); ex = lambda t: os.path.exists(f'{d}/{t}_s{s}.tsv')
    def num(x, t):
        try: v = float(x)
        except (TypeError, ValueError): v = math.nan
        if math.isfinite(v): return v
        bad[t] += 1; return 0.0
    for t in TABS[1:]:
        if not ex(t): return dict(O), dict(G), [f'{t}_s が無い'], set()
    G['cearn'] = float(ex('cearn')); E = set(); K = {}
    for q, y, r, p, e in rows(f'{d}/merch_s{s}.tsv', ('quarter', 'year', 'region', 'popK', 'merchantEmpty')):
        k = YP.get(int(y)); G['last'] = max(G['last'], int(q))
        if k is None: continue
        G['allq ' + k] += 1; em = e == '1' and num(p, 'merch') > 1e-9
        G['emptyq ' + k] += em
        if em: K[q, r] = 1
        if em and q == '0': E.add(r)
    if ex('cearn'):
        for q, y, r, p, kd, paid, md, left, sv, bb, hc, hs, *nw in rows(f'{d}/cearn_s{s}.tsv', ('quarter', 'year', 'region', 'popK', 'importPayerKind', 'importPaidPerQuarter', 'merchantDebt', 'emptyDebtAfterEstate', 'savings', 'billBlockedClearings', 'billWithHeirDebtClearings', 'heirDebtAfterSettleSum'), NEW):
            k = YP.get(int(y)); p = num(p, 'cearn')
            if k is None or not p > 1e-9: continue
            G['left'] += num(left, 'cearn')
            if nw[0] is not None:
                G['has'] = 1.0
                for c, x in zip(('clr ', 'spent ', 'debt '), nw): G[c + k] += num(x, 'cearn')
            if kd == '1':   # 人の居る商人の州：清算の頭で返した後に住民の借りが残る（商人の返し残しは billBlocked で除く）
                G['mclr ' + k] += 3; hc = num(hc, 'rec'); G['heir ' + k] += hc
                if hc > 0 and num(bb, 'rec') == 0: G['heirD ' + k] += num(hs, 'rec') / hc; G['heirS ' + k] += num(sv, 'rec'); G['heirHeavy ' + k] += num(hs, 'rec') / hc > .5 * num(sv, 'rec')
            if kd != '2': continue
            G['rq ' + k] += 1; z = not num(paid, 'cearn') > 0; G['zero ' + k] += z; G['lock ' + k] += z and num(md, 'cearn') > 1e-9
    P = collections.defaultdict(float)
    for q, y, r, p in rows(f'{d}/region_s{s}.tsv', ('quarter', 'year', 'region', 'populationK')):
        if y in ('1802', '1850', '1913', '1949'): p = num(p, 'region') / 4; P['世界', y] += p; P['固定の州', y] += p * (r in R)
    for (g, y), v in P.items(): O[f'人口（千人） {g} {y}'] = v
    if ex('cpop'):
        N = collections.defaultdict(float)
        for q, y, r, c, p, f, sv, db in rows(f'{d}/cpop_s{s}.tsv', ('quarter', 'year', 'region', 'classId', 'popK', 'foodFill', 'savings', 'debt')):
            k = YP.get(int(y))
            if k is None: continue
            p = num(p, 'cpop')
            if not p > 1e-12: continue
            h = p * (num(f, 'cpop') < .6)
            for g, on in (('植民地格', 1), ('固定の州', r in R), ('植民地格の工場労働者', c == '2'), ('商人 0 の州の兵士', c == '5' and (q, r) in K)):
                if on: N[g, k, 0] += h; N[g, k, 1] += p
            if (q, r) in K:
                sv, db = num(sv, 'cpop'), num(db, 'cpop'); w = '借り 0' if not db > 1e-9 else '借り 貯蓄の半分まで' if db <= .5 * sv else '借り 半分超'
                for g in ('商人 0 の州の全ての層', *(['商人 0 の州の工場労働者'] if c == '2' else [])): N[g + '・' + w, k, 0] += h; N[g + '・' + w, k, 1] += p; N[g, k, 2] += p
        for g, k, j in list(N):
            if j == 1 and '・借り' in g: O[f'人数の割り {g} {k}'] = N[g, k, 1] / N[g.split('・')[0], k, 2]
            if j == 1: O[f'飢えの割り（充足 0.6 未満） {g} {k}'] = N[g, k, 0] / N[g, k, 1]
    for ph, q, y, na, c, z, f in rows(f'{d}/clsflow_s{s}.tsv', ('phase', 'quarter', 'year', 'nation', 'className', 'sizeK', 'deathsFamineK')):
        k = YP.get(int(y))
        if ph == '1' or q == '-1' or k is None: continue
        f = num(f, 'clsflow'); O['飢えの死（千人） 世界 ' + k] += f
        if c == '工場労働者': O['飢えの死（千人） 世界の工場労働者 ' + k] += f
        if na == 'スペイン': O['飢えの死（千人） スペイン ' + k] += f
    for q, y, g in rows(f'{d}/nation_s{s}.tsv', ('quarter', 'year', 'realGdpPerYear')):
        if y in ('1850', '1913') and int(q) % 4 == 3: O[f'実質の産出 世界 {y}'] += num(g, 'nation')
    for y, na, c in rows(f'{d}/trnation_s{s}.tsv', ('year', 'nation', 'shipCapacityEnd')):
        if y in ('1784', '1802', '1850', '1913') and c != 'nan':
            c = num(c, 'trnation'); O[f'船の容量 世界 {y}'] += c
            if y in ('1784', '1802') and na in SHIPN: O[f'船の容量 {na} {y}'] += c
    for p0, x in rows(f'{d}/popclose_s{s}.tsv', ('prevPopulationK', 'residualClosedK')):
        G['closeN'] += 1; p0 = num(p0, 'popclose 前の人口') if p0 not in ('nan', '') else 0.0
        if p0 > 0: x = abs(num(x, 'popclose')) / p0; G['maxRel'] = max(G['maxRel'], x); G['over'] += x > 1e-6
    for k in PN: O['商人 0 の州の割り ' + k] = G['emptyq ' + k] / G['allq ' + k] if G['allq ' + k] else math.nan
    for k in PN:
        if G['mclr ' + k]: O['商人の居る州の清算のうち住民に借りが残る割り ' + k] = G['heir ' + k] / G['mclr ' + k]
        if G['heirS ' + k] > 0: O['その州×四半期の住民の借り÷貯蓄（和の比） ' + k] = G['heirD ' + k] / G['heirS ' + k]; O['その州×四半期のうち借りが貯蓄の半分超の数 ' + k] = G['heirHeavy ' + k]
    O['開幕に商人 0 の州の数'] = float(len(E))
    if G['last'] != LAST: why.append(f'最後の四半期が {G["last"]:.0f}')
    if not G['closeN'] > 1e5 or not G['maxRel'] > 0: why.append(f'人口の帳 {G["closeN"]:.0f} 行・残差の最大 {G["maxRel"]:.2g}')
    if bad['popclose'] or bad['cearn']: why.append(f'数でない値 {dict(bad)}')
    if not E: why.append('開幕に商人 0 の州が 0')
    if not O['飢えの死（千人） 世界 ' + EARLY[1]] > 0: why.append('飢えの死が 0')
    return dict(O), dict(G), why, E
def gsum(X, k, ps=EARLY): return sum(x[1].get(f'{k} {p}', 0.0) for x in X for p in ps)
if __name__ == '__main__':
    if sys.argv[1] == 'tables':
        lack = [t + '_s' for t in TABS if t + '_s' not in open(sys.argv[2], encoding='utf-8-sig').read().replace('\n', ',').replace('\r', '').split(',')]
        print('名簿に無い表：' + '・'.join(lack) + '＝走りを起こさない' if lack else '門の要る表は全て名簿に在る'); sys.exit(2 if lack else 0)
    A, B, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]); gate = sys.argv[5:] == ['gate']; S = list(range(s0, s1 + 1))
    R = {l.split('\t')[0] for l in open(os.path.join(H, 'empty0_m2316.txt'), encoding='utf-8') if l.strip() and l[0] != '#'}
    with ProcessPoolExecutor(5) as px: a, b = (list(px.map(one, [(d, s, R) for s in S])) for d in (A, B))
    print(f'腕 {A}・基線 {B}・種 {s0}〜{s1}・固定の州 {len(R)}'); und = []; hit = []
    pc = lambda x, y: x / y if y else math.nan
    for nm, X in (('腕', a), ('基線', b)):
        for s, x in zip(S, X):
            G = x[1]; und += [f'{nm} 種 {s}：{w}' for w in x[2]]
            print(f'{nm} 種 {s}：開幕に商人 0 の州 {len(x[3])}・商人 0 の州×四半期 {gsum([x], "rq"):.0f}・輸入 0 {pc(gsum([x], "zero"), gsum([x], "rq")):.4f}・うち空の商人に借り {gsum([x], "lock"):.0f}・清算 {gsum([x], "clr"):.0f}・枠を使い切った {pc(gsum([x], "spent"), gsum([x], "clr")):.4f}・借りが貯蓄の半分超 {pc(gsum([x], "debt"), gsum([x], "clr")):.4f}・空の層に残った借り {G.get("left", 0):.0f} 件・人口の帳の残差の最大 {G.get("maxRel", 0):.2g}（1e-6 超え {G.get("over", 0):.0f} 行）')
    for s, x in zip(S, a):
        G = x[1]; at = f'腕 種 {s}：'
        if not G.get('cearn'): und.append(at + 'cearn_s が無い'); continue
        if not G.get('has'): und.append(at + '足した 3 列が無い'); continue
        c, r = gsum([x], 'clr'), gsum([x], 'rq')
        if not c > 0 or not r > 0: und.append(at + '商人 0 の州の母集合が空')
        elif abs(c / 3 - r) > .15 * r: und.append(at + f'清算の数 {c:.0f}÷3 と州×四半期 {r:.0f} が合わない')
        if gsum([x], 'spent') > c or gsum([x], 'debt') > c: und.append(at + '数えが清算の数を超える')
        if G.get('over'): hit.append(at + f'門 1 人口の帳の残差 {G["maxRel"]:.2g}')
        if G.get('left'): hit.append(at + f'門 1 空の層に残った借り {G["left"]:.0f} 件')
    if a[0][1].get('has'):
        for g in (a[:5], a[5:]):
            if not g: continue
            for k, w in (('spent', '枠の使い切り'), ('debt', '借りの重さ')):
                if not gsum(g, k) > 0: und.append(f'腕 5 種の組：{w}の数えが全部 0')
            if not gsum(g, 'zero') < gsum(g, 'rq'): und.append('腕 5 種の組：商人 0 の州の輸入の払いが 1 度も無い')
        for nm, k, d, line in (('門 2 枠を使い切った割り', 'spent', 'clr', .08), ('門 3 借りが州の貯蓄の半分を超える割り', 'debt', 'clr', .10), ('門 5 輸入が 0 の割り', 'zero', 'rq', .10)):
            v = pc(gsum(a, k), gsum(a, d)); print(f'{nm}〈狙いの量〉：{v:.4f}（線 {line}）・期ごと ' + ' '.join(f'{p}={pc(gsum(a, k, [p]), gsum(a, d, [p])):.4f}' for p in PN))
            if not v <= line: hit.append(f'{nm} {v:.4f}')
    if b[0][1].get('cearn'):
        v = pc(gsum(b, 'zero'), gsum(b, 'rq')); lf = sum(x[1].get('left', 0) for x in b); print(f'基線の対照：輸入が 0 の割り {v:.4f}・空の層に残った借り {lf:.0f} 件')
        if not b[0][1].get('has') and (not v > .5 or not lf > 0): und.append('基線の生で的の不具合が見えない＝読みか木が違う')
    else: print('基線の対照：cearn_s が無い（m2316 の S11 は書いていない）＝門 2・3・5 は腕だけで読む')
    k = '人口（千人） 固定の州 1850'; x, y = [r[0].get(k, math.nan) for r in a], [r[0].get(k, math.nan) for r in b]
    if not sum(y) > 0 or not sum(x) > 0: und.append('門 4 の人口が読めない')
    else: v = sum(x) / sum(y); print(f'門 4 固定の州の 1850 年の人口〈世界の数〉：{v:.4f}（線 0.90）' + ('' if v >= .9 else '★破れ＝記録の先頭に書く'))
    print('門のまとめ：' + ('★決められない ' + ' ／ '.join(und[:20]) if und else '') + ('★狙いの量の門の破れ ' + ' ／ '.join(hit[:20]) if hit else '') + ('狙いの量の門 1・2・3・5 を通る' if not und and not hit else ''))
    A_, B_ = [x[0] for x in a], [x[0] for x in b]; f = lambda v: ' '.join(f'{z:.4g}' for z in v)
    print('記録（組どうし・対にしない・採否に使わない）\t基線の平均\t腕の平均\t腕÷基線（*＝幅の外）\t両側 5% の幅（基線との比）\t基線の種ごと\t腕の種ごと')
    for k in list(dict.fromkeys([k for r in B_ + A_ for k in r])):
        x, y = [r[k] for r in A_ if k in r], [r[k] for r in B_ if k in r]
        if len(x) < 2 or len(y) < 2: print(k, f'{st.mean(y):.6g}' if y else '欠け', f'{st.mean(x):.6g}' if x else '欠け', '-', '-', f(y), f(x), sep='\t'); continue
        my = st.mean(y); w = 2.101 * math.sqrt(st.variance(x) / len(x) + st.variance(y) / len(y)); r = st.mean(x) / my if my else math.nan
        print(k, f'{my:.6g}', f'{st.mean(x):.6g}', f'{r:.4f}' + ('*' if abs(st.mean(x) - my) > w else ''), f'{w / my:.3f}' if my else '-', f(y), f(x), sep='\t')
    sys.exit((2 if und else 1 if hit else 0) if gate else 0)
