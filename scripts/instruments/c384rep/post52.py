# 52 回目の畳む台本（Linux の中で走る）：専門職の入りを職人・商人と同じ 1 本の式にした枝（job＝fx/jobrule2）の本番の腕。使い方：python3 post.py <生の置き場> <出力の頭> [種,種…]
# 年は四半期の番号から出す（1783＋番号÷4）。jobentry は表の年の札（同じ年）・nationgood も表の札（1850＝1849 年の末の四半期）。
#   wld  年：世界の実質の産出（年額・4 四半期の平均）・人口（千人）・食の届き（人口で重み）・飢えの死（千人・州の和）・そのうち植民地の格の州・国の数（年の末）
#   nat  年×主な 9 国：実質の産出・人口・食の届き・行政の足り具合・歳入の月平均・兵・戦争中の月（年の和）・ふつうの死（千人・年の和・本国の格の州と植民地の格の州の別）・払いが足りない月
#   cls  年×9 国×階級（工員・農民・技師・教師・官僚・医者・商人・職人）：人数・識字・1 人の月の稼ぎ
#   mov  年×9 国：専門職 4 つの社会移動の入り（全部）・工場労働者から専門職と資本家でない上への出（promoOutK）・落ちた商人と職人の出と、そのうち中流へ入った分
#   svc  年×9 国×役務：作った量・足りない量
#   job  年×組（9 国の本国の格の州・植民地＝全ての国の植民地の格の州）：工員の人数・識字・男の割合・労働の足りない割合・4 職の人数と空いている席・官僚が 1 人未満の州の人口・人口・行政の足り具合（人口で重み）
#   col  取った植民地の州の、取って 20 年目と 40 年目：州の数・行政の足り具合の平均と中央・0.02 未満の州の数・官僚が 1 人未満の州の数（取った年＝1784 年より後に初めて植民地の格で現れた年）
#   close 走りの揃い
import sys, os, re, glob, math, collections as C
from multiprocessing import Pool
N9 = ('フランス', 'イギリス', '清', '日本', 'ロシア', 'プロイセン', 'アメリカ', 'オーストリア', 'オスマン'); YS = range(1783, 1950)
CL = {'2': '工員', '1': '農民', '4': '技師', '7': '教師', '8': '官僚', '9': '医者', '10': '商人', '11': '職人'}; PRO = ('4', '7', '8', '9'); GD = ('教育', '医療', '行政', '高度労働力')
HEAD = {'wld': ('year', 'realGdp', 'popK', 'foodMet', 'famineK', 'famineColK', 'nations'),
        'nat': ('year', 'nation', 'realGdp', 'popK', 'foodMet', 'adminFill', 'revenue', 'soldierK', 'warMonths', 'deathK', 'deathColK', 'shortMonths'),
        'cls': ('year', 'nation', 'cls', 'sizeK', 'lit', 'earn'), 'mov': ('year', 'nation', 'proInK', 'promoOutK', 'sideOutK', 'sideMidK'),
        'svc': ('year', 'nation', 'good', 'made', 'lack'),
        'job': ('year', 'group', 'workerK', 'workerLit', 'menShare', 'laborLack', *(f'{j}{x}' for j in ('eng', 'tea', 'bur', 'doc') for x in ('K', 'OpenK')), 'noBurPopK', 'popK', 'adminFill'),
        'col': ('age', 'regions', 'meanFill', 'medianFill', 'below02', 'noBur'),
        'close': ('lastQ', 'rows', 'maxRel', 'over', 'nonfinite', 'jobRows')}
yr = lambda q: 1783 + q // 4; NF = C.Counter()
def fl(x, tag):
    try: v = float(x)
    except ValueError: v = math.nan
    if v == v and abs(v) < 1e30: return v
    NF[tag] += 1; return 0.0
def path(D, t, s):
    for d in D.split('|'):
        p = f'{d}/{t}_s{s}.tsv'
        if os.path.exists(p): return p
    raise FileNotFoundError(f'{t}_s{s}')
def rows(D, t, s, need):
    """名で選んだ列だけ（列が無ければ止まる）"""
    with open(path(D, t, s), encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) for c in need]; m = max(I) + 1
        for l in f: v = l.rstrip('\r\n').split('\t', m); yield [v[i] for i in I]
med = lambda v: 0.0 if not v else (sorted(v)[len(v) // 2] + sorted(v)[(len(v) - 1) // 2]) / 2
def one(a):
    D, s = a; NF.clear(); lastq = -1; W = {y: [0.0] * 6 for y in YS}; N = {(y, n): [0.0] * 10 for y in YS for n in N9}
    for q, n, g, p, f, ad, rv, so, pm, wm in rows(D, 'nation', s, ('quarter', 'nation', 'realGdpPerYear', 'populationK', 'foodMetShare', 'adminFillMeanShare', 'revenueBaseMeanPerMonth', 'soldierK', 'payRateBelowOneMonths', 'atWarMonths')):
        q = int(q)
        if q < 0: continue
        lastq = max(lastq, q); y = yr(q); g, p, f = fl(g, 'nation.産出') / 4, fl(p, 'nation.人口'), fl(f, 'nation.食'); w = W[y]; w[0] += g; w[1] += p / 4; w[2] += p * f; w[5] += q % 4 == 3
        if n in N9: v = N[y, n]; v[0] += g; v[1] += p / 4; v[2] += p * f; v[3] += p * fl(ad, 'nation.行政'); v[4] += fl(rv, 'nation.歳入') / 4; v[5] += fl(so, 'nation.兵') / 4; v[6] += fl(pm, 'nation.払い'); v[7] += fl(wm, 'nation.戦争')
    K = C.defaultdict(lambda: [0.0, 0.0, 0.0])
    for sc, q, n, c, k, l in rows(D, 'pop', s, ('scope', 'quarter', 'nation', 'classId', 'popK', 'nEduLitShare')):
        if sc == 'C' and n in N9 and c in CL and int(q) >= 0: v = K[yr(int(q)), n, c]; k = fl(k, 'pop.人数'); v[0] += k / 4; v[1] += k * (fl(l, 'pop.識字') if k > 0 else 0)
    for t, n, c, k, e in rows(D, 'class', s, ('time', 'nation', 'classId', 'sizeK', 'earnedPerMonth')):
        if t[0] == 'q' and t[1:].isdigit() and n in N9 and c in CL: K[yr(int(t[1:])), n, c][2] += fl(e, 'class.稼ぎ')
    M = {(y, n): [0.0] * 4 for y in YS for n in N9}
    for q, n, c, mi, po, mo, mm, ph in rows(D, 'clsflow', s, ('quarter', 'nation', 'classId', 'moveInK', 'promoOutK', 'midFallOutK', 'midFallPlacedMiddleK', 'phase')):
        if ph != '0' or n not in N9 or int(q) < 0: continue
        v = M[yr(int(q)), n]
        if c in PRO: v[0] += fl(mi, 'clsflow')
        elif c == '2': v[1] += fl(po, 'clsflow')
        elif c in ('10', '11'): v[2] += fl(mo, 'clsflow'); v[3] += fl(mm, 'clsflow')
    cl = [0, 0.0, 0]
    for q, n, ti, b, dn, fa, z in rows(D, 'popclose', s, ('quarter', 'nation', 'tier', 'prevPopulationK', 'deathsNormalK', 'deathsFamineK', 'residualClosedK')):
        q = int(q); w = W[yr(q)]; fa = fl(fa, 'popclose.飢えの死'); w[3] += fa; w[4] += fa * (ti == 'Colonial'); cl[0] += 1
        if n in N9: N[yr(q), n][8 + (ti == 'Colonial')] += fl(dn, 'popclose.ふつうの死')
        if b in ('nan', ''): continue      # その四半期に初めて国の物になった州＝前の人口が無い
        if z in ('nan', '', 'inf', '-inf'): NF['popclose.残差'] += 1
        elif float(b) > 0: x = abs(float(z)) / float(b); cl[1] = max(cl[1], x); cl[2] += x > 1e-6
    S = [(int(y), n, g, fl(m, 'nationgood'), fl(l, 'nationgood')) for y, n, g, m, l in rows(D, 'nationgood', s, ('year', 'nation', 'good', 'producedQty', 'shortageQty')) if g in GD and n in N9]
    J = C.defaultdict(lambda: [0.0] * 15); first = {}; AGE = {20: [], 40: []}; jr = 0
    if not os.environ.get('POST_NO_JOB'):   # 手元の基線には計器 jobentry_s が無い（Linux では渡さない）
        jj = ('eng', 'tea', 'bur', 'doc')
        for v in rows(D, 'jobentry', s, ('year', 'nation', 'region', 'tier', 'popK', 'workerK', 'workerLitShare', 'workerMenShare', 'laborLackShare', 'adminFillShare', *(f'{j}{x}' for j in jj for x in ('K', 'OpenK')))):
            y, n, r, ti = int(v[0]), v[1], v[2], v[3]; col = ti == 'Colonial'; jr += 1; p, k = fl(v[4], 'jobentry'), fl(v[5], 'jobentry'); g = '植民地' if col else n; ad = 0.0 if v[9] == 'nan' else fl(v[9], 'jobentry')
            nob = v[14] == 'nan' or float(v[14]) < .001
            if col and r not in first: first[r] = y
            if col and first[r] > 1784 and y - first[r] in AGE: AGE[y - first[r]].append((ad, nob))
            if not col and n not in N9: continue
            o = J[y, g]; o[0] += k; o[12] += p * nob; o[13] += p; o[14] += p * ad
            if k > 0: o[1] += k * fl(v[6], 'jobentry'); o[2] += k * (0.5 if v[7] == 'nan' else fl(v[7], 'jobentry')); o[3] += k * fl(v[8], 'jobentry')
            for i in range(8): o[4 + i] += 0.0 if v[10 + i] == 'nan' else fl(v[10 + i], 'jobentry')
    dv = lambda a, b: a / b if b > 0 else 0.0
    O = {'wld': [(y, w[0], w[1], dv(w[2], 4 * w[1]), w[3], w[4], w[5]) for y, w in W.items()],
         'nat': [(*k, v[0], v[1], dv(v[2], 4 * v[1]), dv(v[3], 4 * v[1]), v[4], v[5], v[7], v[8], v[9], v[6]) for k, v in N.items()],
         'cls': [(y, n, CL[c], v[0], dv(v[1], 4 * v[0]), dv(v[2], 4 * v[0])) for (y, n, c), v in sorted(K.items())], 'mov': [(*k, *v) for k, v in M.items()], 'svc': S,
         'job': [(*k, o[0], dv(o[1], o[0]), dv(o[2], o[0]), dv(o[3], o[0]), *o[4:14], dv(o[14], o[13])) for k, o in sorted(J.items())],
         'col': [(g, len(v), dv(sum(a for a, _ in v), len(v)), med([a for a, _ in v]), sum(a < .02 for a, _ in v), sum(b for _, b in v)) for g, v in AGE.items()], 'close': [(lastq, *cl, sum(NF.values()), jr)]}
    return s, O, dict(NF)
if __name__ == '__main__':
    D, OUT = sys.argv[1:3]; S = sorted({int(re.search(r'_s(\d+)\.tsv$', p).group(1)) for d in D.split('|') for p in glob.glob(d + '/nation_s*.tsv')}); S = [s for s in S if len(sys.argv) < 4 or str(s) in sys.argv[3].split(',')]; assert S, '生が無い'
    F = {k: open(f'{OUT}_{k}.tsv', 'w', encoding='utf-8', newline='\n') for k in HEAD}
    for k, f in F.items(): f.write('\t'.join(('seed', *HEAD[k])) + '\n')
    with Pool(int(os.environ.get('POST_POOL', '3'))) as p:
        for s, O, nf in p.imap(one, [(D, s) for s in S]):
            for k, f in F.items(): f.write(''.join('\t'.join([str(s), *('%.8g' % x if isinstance(x, float) else str(x) for x in v)]) + '\n' for v in O[k])); f.flush()
            print('種', s, {k: len(v) for k, v in O.items()}, '数でない値', nf or 0, flush=True)
