# (2341) 報道の法の効きの読み手。使い方：python -I -X utf8 pr_read.py <生のフォルダ> <種の初め> <種の終わり> [calc]
# calc＝新しい列の無い生（着手前の木）から、州ごとの届き（rule_s×admrule_s）と新聞の届き（nationgood_s）で新しい式の値を計算する。
# calc なし＝ideology_s の新しい列（newsReadableShare・newsFillLiterateMeanShare）から門を読む。国の間の重みは 人口×識字（popK×reform_s の literacyShare）。
import sys, os, collections as C, statistics as S
B, A0, A1 = sys.argv[1].rstrip('/') + '/', int(sys.argv[2]), int(sys.argv[3]); CALC = 'calc' in sys.argv[4:]
def F(x):
    try: return float(x)
    except ValueError: return float('nan')
def rd(t, s, cols):
    with open(f'{B}{t}_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(c) for c in cols]
        for l in f:
            r = l.rstrip('\r\n').split('\t')
            if r[0] == h[0] or len(r) <= max(ix): continue
            yield [r[i] for i in ix]
def head(t, s):
    with open(f'{B}{t}_s{s}.tsv', encoding='utf-8-sig') as f: return f.readline().rstrip('\r\n').split('\t')
P = lambda y: '1783-99' if y < 1800 else '1800-49' if y < 1850 else '1850-99' if y < 1900 else '1900-50'
PS = ['1783-99', '1800-49', '1850-99', '1900-50']
FAM = dict(Traditionalism=0, Reactionism=0, Liberalism=1, Republicanism=1, Nationalism=0, Socialism=2, Communism=2, Anarchism=2, Imperialism=0, Fascism=0, Royalism=0)
nan = float('nan'); LAW = {0: '国営のみ', 1: '検閲', 2: '自由報道'}
seeds = range(A0, A1 + 1)
law_n = C.Counter(); gov_n = C.Counter()
cons = C.defaultdict(lambda: [0., 0., 0.])   # (種, 期, 段) -> 人口×意識・人口・人口×識字
acc = C.defaultdict(lambda: C.defaultdict(float))
seedgate = C.defaultdict(lambda: [0., 0., 0.])   # (種, 期) 国営のみ：重み・読める分・届き
pol = C.Counter(); polseed = C.Counter(); t1 = C.Counter(); steps = C.Counter(); rev = C.Counter(); nat = C.defaultdict(lambda: C.defaultdict(list)); cap = C.Counter(); open_ = C.defaultdict(list)
lastpop = {}; natn = C.Counter()   # (種, 年) -> 年末に人の居る国の数
ratio = C.defaultdict(lambda: [0., 0.]); gate2 = C.Counter()
for s in seeds:
    cen = {}; pc = {}; lastp = {}
    for q, y, n, c, p, pk in rd('scalars', s, ['quarter', 'year', 'nation', 'censorship', 'polityCode', 'popK']):
        if not q.isdigit(): continue
        q = int(q); cen[n, q] = int(F(c)); pc[n, q] = p; y = int(y)
        if q % 4 == 3:
            if n in lastp and lastp[n] != p: pol['1815年まで' if y <= 1815 else '1816年から'] += 1; pol[P(y)] += 1; polseed[s] += 1
            lastp[n] = p; lastpop[s, y] = lastpop.get((s, y), 0) + F(pk); natn[s, y] += F(pk) > 0
    lit = {(n, int(q)): F(l) for q, n, l in rd('reform', s, ['quarter', 'nation', 'literacyShare'])}
    gov = {(n, int(q)): int(F(g)) for q, n, g in rd('sf', s, ['quarter', 'nation', 'governingParty'])}
    for y, q, t in ((int(y), n, g) for y, n, g in rd('crownpc', s, ['year', 'term1SupportGateFlag', 'term1CoerceGateFlag'])):
        if q == '1': t1[P(y), '支持の門'] += 1
        if q == '1' and t == '1': t1[P(y), '両方の門'] += 1
    last = {}
    for q, y, u, ax, a, b in rd('lawstep', s, ['quarter', 'year', 'nationUid', 'axis', 'fromStage', 'toStage']):
        if ax not in ('Censorship', 'Suffrage'): continue
        d = F(b) - F(a); steps[ax, P(int(y))] += 1
        if (u, ax) in last and d * last[u, ax] < 0: rev[ax, P(int(y))] += 1
        last[u, ax] = d
    H = head('ideology', s); names = [h[len('ideoPopMean'):-5] for h in H if h.startswith('ideoPopMean')]
    new = 'newsReadableShare' in H
    if CALC:
        adm = {}; mult = C.defaultdict(dict); wy = {}
        for q, n, a in rd('admrule', s, ['quarter', 'nation', 'adminFillShare']):
            if int(q) % 4 == 3 or q == '0': adm[n, int(q)] = F(a)
        rr = C.defaultdict(lambda: [0., 0., 0., 0.])   # 本国：人口・人口×届き、植民地：同
        # 州の行政の充足は nowRuleDelivery＝中央×(0.7＋0.3×充足)＋0.7×在地 から戻す（設計の台本 p1 と同じ）
        for q, n, t, p, r0, r1, d in rd('rule', s, ['quarter', 'nation', 'tier', 'popK', 'ruleStateShare', 'ruleLocalShare', 'nowRuleDelivery']):
            q = int(q)
            if q % 4 != 3: continue
            p, r0, r1, d = F(p), F(r0), F(r1), F(d); x = (d - .7 * r0 - .7 * r1) / .3
            if not p > 0 or x != x: continue
            v = rr[n, q]; i = 2 if t == 'Colonial' else 0; v[i] += p; v[i + 1] += p * x
        lh = {(n, int(q)): F(l) for q, n, l in rd('lawgate', s, ['quarter', 'nation', 'literacyHome'])}
        news = {}
        for y, n, g, dq, sh in rd('nationgood', s, ['year', 'nation', 'good', 'demandQty', 'shortageQty']):
            if g == '新聞': news[n, int(y)] = F(dq) - F(sh)
        popl = {(n, int(y)): (F(pk), lit.get((n, int(q)), nan)) for q, y, n, pk in rd('ideology', s, ['quarter', 'year', 'nation', 'popK']) if int(q) % 4 == 3}
        nfl = {k: min(1, max(0, v) / (popl[k][0] * .06 * popl[k][1])) for k, v in news.items() if k in popl and popl[k][0] * popl[k][1] > 0}
        NY = sorted({z for _, z in news}); near = {y: min(NY, key=lambda z: (abs(z - y), z)) for y in range(1783, 1951)}
    ex = ['newsReadableShare', 'newsFillLiterateMeanShare', 'consciousnessMeanShare'] if new else []
    for r in rd('ideology', s, ['quarter', 'year', 'nation', 'popK', 'nationalWeightSumIndex'] + ['ideoPopMean' + x + 'Share' for x in names] + ex):
        q, y, n = int(r[0]), int(r[1]), r[2]; pk, w = F(r[3]), F(r[4]); c = cen.get((n, q)); l = lit.get((n, q), nan)
        if q == 0: open_[n].append((c, w / pk))
        if q % 4 != 3 or c is None or not pk > 0 or not l > 0: continue
        p = P(y); law_n[p, c] += 1; g = gov.get((n, q))
        if c == 1: gov_n[g] += 1
        for k in ((s, p, c), (s, p, 'all')):
            v = cons[k]; v[0] += w; v[1] += pk; v[2] += pk * l
        f = [0., 0., 0.]
        for x, v in zip(names, r[5:5 + len(names)]): f[FAM[x]] += F(v)
        if CALC:
            if (n, q) not in rr: continue
            nf = nfl.get((n, near[y]))   # 新聞の表は 18 の年だけ＝その年の値か、いちばん近い表の年の値
            if nf is None: continue
            v = rr[n, q]; tot = v[0] + v[2]
            re = (v[1] + v[3]) / tot; rh = v[1] / v[0] if v[0] > 0 else re; rc = v[3] / v[2] if v[2] > 0 else re
            hw = min(1, v[0] / tot * lh.get((n, q), l) / l) if v[2] > 0 else 1.0   # 読める人のうち本国の割合
            rl = hw * rh + (1 - hw) * rc; opp = 1 - f[g] / sum(f) if g in (0, 1, 2) and sum(f) > 0 else 1.0
            ban = (1.0, opp, 0.0)[c]; rdv = nf * (1 - rl * ban); old = .75 + .5 * (0, .6, 1)[c] * (.3 + .7 * nf); adf = adm.get((n, q), nan)
            mult[n][y] = (.75 + .5 * rdv) / old; wy[n, y] = (w, c)
            if near[y] != y: continue
        else:
            if not new: continue
            rdv, nf = F(r[-3]), F(r[-2]); re = rl = 1 - rdv / nf if nf > 0 else nan; opp = nan; old = nan; adf = nan
            if rdv != rdv or nf != nf: continue
        wt = pk * l
        for k in ((p, c), (p, 'all')):
            a = acc[k]; a['n'] += 1; a['w'] += wt; a['pw'] += pk; a['nf'] += wt * nf; a['rd'] += wt * rdv; a['rdp'] += pk * rdv; a['old'] += wt * old; a['re'] += pk * re; a['adf'] += pk * adf; a['opp'] += wt * opp; a['nfp'] += pk * nf
        if c == 0: v = seedgate[s, p]; v[0] += wt; v[1] += wt * rdv; v[2] += wt * nf
        if y in (1790, 1850, 1913): nat[n][y].append((c, nf, rl, .75 + .5 * nf * (1 - rl)))
    if CALC:   # 比 ρ：開幕は新しい式の寄り切った値（k＝1）、後は年 1−0.985^4 で M＝新÷今 へ寄る（Clamp01 と動き返しは入れない）
        rho = {}
        for n, m in mult.items():
            x = None
            for y in sorted(m):
                x = m[y] if x is None else x + (1 - .985 ** 4) * (m[y] - x); rho[n, y] = x; w, c = wy[n, y]
                for k in ((s, P(y), 'all'), (s, P(y), c)): ratio[k][0] += w; ratio[k][1] += w * x
        for y, n, g1, mob, co in rd('crownpc', s, ['year', 'nation', 'term1SupportGateFlag', 'mobilizationIndex', 'effectiveCoerceIndex']):
            y = int(y)
            if g1 != '1' or (n, y) not in rho: continue
            if F(mob) > F(co): gate2[P(y), '今'] += 1
            if F(mob) * rho[n, y] > F(co): gate2[P(y), '後'] += 1
print('生', B, '種', A0, A1, '計算' if CALC else '列')
print('\n# 段の数（国と年・期ごと 国営のみ/検閲/自由）'); [print(p, [law_n[p, c] for c in (0, 1, 2)]) for p in PS]; print('検閲の国の与党', dict(gov_n))
print('\n# 倍率（重み 人口×識字）：件・新聞の届き・州の届き（人口の重み）・充足・反対の割合・今の倍率・新しい倍率・新しい倍率（人口の重み）・1−読める分÷届き')
for p in PS:
    for c in (0, 1, 2, 'all'):
        a = acc.get((p, c))
        if a: print(p, LAW.get(c, '全て'), int(a['n']), *(round(x, 3) for x in (a['nf'] / a['w'], a['re'] / a['pw'], a['adf'] / a['pw'], a['opp'] / a['w'], a['old'] / a['w'], .75 + .5 * a['rd'] / a['w'], .75 + .5 * a['rdp'] / a['pw'], 1 - a['rd'] / a['nf'] if a['nf'] > 0 else nan)), sep='\t')
print('\n# 門①②：種ごと（国営のみ） 門①＝1850-99 の 0.75＋0.5×読める分／門②＝1−読める分÷届き の 1783-99 と 1850-99')
for s in seeds:
    a, b = seedgate[s, '1783-99'], seedgate[s, '1850-99']
    if a[0] > 0 and b[0] > 0: print(s, round(.75 + .5 * b[1] / b[0], 4), round(1 - a[1] / a[2], 4), round(1 - b[1] / b[2], 4), sep='\t')
print('\n# 意識（人口の平均）と 意識÷識字（人口×識字の重み）：期・段・種の平均・種の標準偏差・種ごと')
for p in PS:
    for c in (0, 1, 2, 'all'):
        v = [cons[s, p, c] for s in seeds if cons[s, p, c][1] > 0]
        if not v: continue
        a = [x[0] / x[1] for x in v]; b = [x[0] / x[2] for x in v]
        print(p, LAW.get(c, '全て'), '意識', round(S.mean(a), 4), round(S.pstdev(a), 4), '意識÷識字', round(S.mean(b), 4), round(S.pstdev(b), 4), [round(x, 3) for x in b], sep='\t')
print('\n# 政体の入れ替え（年末どうしの差）', dict(pol), '計', sum(polseed.values()), '種ごと', [polseed[s] for s in seeds])
print('# 議会の圧力の門（四半期）', {f'{p} {g}': t1[p, g] for p in PS for g in ('支持の門', '両方の門')}, '計', sum(v for (p, g), v in t1.items() if g == '両方の門'))
print('# 段の動きと向きの返り', {f'{ax} {p}': (steps[ax, p], rev[ax, p]) for ax in ('Censorship', 'Suffrage') for p in PS}, '返りの計', {ax: sum(v for (x, p), v in rev.items() if x == ax) for ax in ('Censorship', 'Suffrage')})
print('# 世界の人口（百万・1850 と最後の年・種の平均）', round(S.mean(lastpop.get((s, 1850), nan) for s in seeds) / 1000, 1), round(S.mean(lastpop.get((s, max(y for z, y in lastpop if z == s)), nan) for s in seeds) / 1000, 1))
print('# 開幕（四半期 0）の段と意識'); print({n: (v[0][0], round(S.mean(x[1] for x in v), 4)) for n, v in open_.items() if v[0][0] != 0})
print('# 国ごと（国営のみを置いた時の倍率）')
for n in ('フランス', 'イギリス', 'プロイセン', 'ロシア', '清', '日本', 'オーストリア', 'アメリカ'):
    print(n, {y: tuple(round(S.mean(x[i] for x in v), 2) for i in (1, 2, 3)) + (dict(C.Counter(x[0] for x in v)),) for y, v in sorted(nat[n].items())})
if CALC:
    print('# 寄りを入れた意識の比（新÷今・上の端＝Clamp01 と動き返しは入れない）と種の幅')
    for p in PS:
        for c in (0, 1, 2, 'all'):
            v = [ratio[s, p, c][1] / ratio[s, p, c][0] for s in seeds if ratio[s, p, c][0] > 0]
            if v: print(p, LAW.get(c, '全て'), round(S.mean(v), 3), round(min(v), 3), round(max(v), 3), sep='\t')
    print('# 議会の圧力の門（支持の門が開いた四半期のうち動員>抑え）今→後', {p: (gate2[p, '今'], gate2[p, '後']) for p in PS}, sum(gate2[p, '今'] for p in PS), sum(gate2[p, '後'] for p in PS))
else:   # 門と止めて読む線（事前登録 m2341_20261227_prereg_pr.txt の [3]。基線 m2339 の数・10 種の計）
    M = A0 <= 10; k = len(seeds) / 10
    b3 = .8752 if M else .8764; bc = (.0553, .2771, .5222, .5163) if M else (.0551, .2774, .5226, .5110)
    w = lambda p, i: S.mean(seedgate[s, p][i] / seedgate[s, p][0] for s in seeds)
    c2 = lambda p: S.mean(1 - seedgate[s, p][1] / seedgate[s, p][2] for s in seeds)
    g1 = .75 + .5 * w('1850-99', 1); a2, z2 = c2('1783-99'), c2('1850-99'); g3 = S.mean(cons[s, '1850-99', 0][0] / cons[s, '1850-99', 0][2] for s in seeds) / b3
    print('# 前提の確認（①②＝世界の数・破れたら原因を読んで記録の先頭に書いて採る）と門（③＝狙いの量・決めるのは M の種 1〜10。単体の T1〜T8 と合わせて採否を決める）')
    print('①', round(g1, 4), '0.88〜1.00', '通る' if .88 <= g1 <= 1 else '破れ'); print('②', round(a2, 4), '→', round(z2, 4), '0.05〜0.25 → 0.35〜0.65', '通る' if .05 <= a2 <= .25 and .35 <= z2 <= .65 and z2 > a2 else '破れ')
    print('③', round(g3, 4), '1.10〜1.35', '通る' if 1.10 <= g3 <= 1.35 else '破れ')
    print('# 止めて読む線（世界の数・超えたら読んで記録の先頭に書く）')
    for p, b in zip(PS, bc):
        x = S.mean(cons[s, p, 'all'][0] / cons[s, p, 'all'][1] for s in seeds) / b; print('意識の平均÷基線', p, round(x, 3), '超えた' if x > 1.35 else '内')
    for n, x, b in (('入れ替え 1815 年まで', pol['1815年まで'], 297 if M else 299), ('入れ替え 全期間', sum(polseed.values()), 1359 if M else 1399), ('報道の返り', sum(v for (a, p), v in rev.items() if a == 'Censorship'), 3076 if M else 2981), ('参政権の返り', sum(v for (a, p), v in rev.items() if a == 'Suffrage'), 2010 if M else 1995)):
        print(n, x, '÷基線', round(x / (b * k), 2), '超えた' if x > 2 * b * k else '内')
    for n, y, b in (('1850 年', lambda s: 1850, 1295.8 if M else 1297.8), ('最後の年', lambda s: max(y for z, y in lastpop if z == s), 1502.9 if M else 1512.4)):
        x = S.mean(lastpop.get((s, y(s)), nan) for s in seeds) / 1000; print('世界の人口（百万）', n, round(x, 1), '÷基線', round(x / b, 3), '内' if x >= .9 * b else '0.9 倍未満')
    for n, y, b in (('1850 年', lambda s: 1850, 56.5 if M else 57.3), ('最後の年', lambda s: max(y for z, y in lastpop if z == s), 56.3 if M else 57.1)):
        v = [natn[s, y(s)] for s in seeds]; print('年末に人の居る国の数（線なし・並べる）', n, round(S.mean(v), 1), '基線', b, '種ごと', v)
    x = sum(v for (p, g), v in t1.items() if g == '両方の門'); b = 4853 if M else 5038; print('議会の圧力の門が両方開いた四半期（線なし・並べる）', x, '÷基線', round(x / (b * k), 2))
