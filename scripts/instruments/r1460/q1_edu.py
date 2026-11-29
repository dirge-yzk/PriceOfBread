# (1460) c157ed 問い 1・2：義務教育へ上がらない理由の切り分け（読むだけ）
# 使い方: python q1_edu.py <生のフォルダ> <種の最初> <種の最後> <出力ファイル>
# 読む表: monlaw・modsig・aib・lawdir・lawstep・lawgate・reform（在る物だけ）
import csv, sys, os, statistics as st, collections

base, s0, s1, outp = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), sys.argv[4]
seeds = range(s0, s1 + 1)
out = open(outp, 'w', encoding='utf-8', newline='\n')
def P(*a):
    out.write(' '.join(str(x) for x in a) + '\n')

def rd(t, s):
    p = os.path.join(base, f'{t}_s{s}.tsv')
    if not os.path.exists(p):
        return
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        h = next(r)
        ix = {k: i for i, k in enumerate(h)}
        for row in r:
            if len(row) >= len(h) - 2:
                yield ix, row

def fl(x):
    try:
        return float(x)
    except Exception:
        return float('nan')

def med(v):
    return st.median(v) if v else float('nan')

MAJ = ['イギリス', 'フランス', 'プロイセン', 'ドイツ', 'アメリカ', '日本', 'ロシア', 'オーストリア', '清']
P('# (1460) q1_edu 生:', base, '種', s0, '〜', s1)

# ---- A. monlaw：法と目標の組（全ての国・全ての四半期） ----
P('\n## A. monlaw の (EducationLaw, EducationLawTarget) の組＝国×四半期の数')
tot = collections.Counter(); comp1910 = []; anyTarget3 = []; nat1910 = []
for s in seeds:
    c = collections.Counter(); n3 = 0; nn = 0; seen = False
    for ix, r in rd('monlaw', s):
        seen = True
        k = (r[ix['EducationLaw']], r[ix['EducationLawTarget']])
        c[k] += 1
        if r[ix['year']] == '1910' and int(r[ix['quarter']]) % 4 == 3:
            nn += 1
            n3 += r[ix['EducationLaw']] == '3'
    if not seen:
        continue
    tot.update(c); comp1910.append(n3); nat1910.append(nn)
    anyTarget3.append(sum(v for k, v in c.items() if k[1] == '3'))
    P(' 種', s, dict(sorted(c.items())), '1910 年末: 国', nn, '義務教育', n3)
P(' 合計', dict(sorted(tot.items())))
P(' 義務教育の国の数（1910 年末）: 中央', med(comp1910), '幅', min(comp1910), '〜', max(comp1910), '・国の数の中央', med(nat1910))
P(' 目標が 3 の国×四半期: 種ごと', anyTarget3)

# ---- B. modsig：構え（0 Modernize 1 Industrialize 2 Welfare 3 Fiscal 4 Militarize・-1 記録なし） ----
P('\n## B. modsig の stance の数（計器の国×四半期）と returnShare の最小')
stot = collections.Counter(); stance = {}; minret = []
bynat = collections.defaultdict(collections.Counter)
for s in seeds:
    c = collections.Counter(); mr = 9e9
    for ix, r in rd('modsig', s):
        v = r[ix['stance']]; c[v] += 1
        stance[(s, r[ix['nation']], int(r[ix['quarter']]))] = v
        bynat[r[ix['nation']]][v] += 1
        x = fl(r[ix['returnShare']])
        if x == x: mr = min(mr, x)
    stot.update(c); minret.append(round(mr, 6))
    P(' 種', s, dict(sorted(c.items())))
P(' 合計', dict(sorted(stot.items())), '・returnShare の最小（種ごと）', minret)
for n in MAJ:
    if n in bynat: P('  ', n, dict(sorted(bynat[n].items())))

# ---- C. aib：国庫÷FiscalBufferOf（TryBuildFacility の入口・資金の比が 1 以上の四半期だけ） ----
P('\n## C. aib の treasuryEntryStock ÷ bufferEntryMean（門 :919 は 3 を超える）')
ratio = {}
cc = collections.Counter(); dec = collections.defaultdict(collections.Counter)
natc = collections.defaultdict(collections.Counter)
for s in seeds:
    for ix, r in rd('aib', s):
        b = fl(r[ix['bufferEntryMean']]); t = fl(r[ix['treasuryEntryStock']])
        key = (s, r[ix['nation']], int(r[ix['quarter']]))
        calls = fl(r[ix['calls']]); retf = fl(r[ix['returnFundingCount']])
        if not (b == b and b > 0) or calls <= 0 or retf >= calls:
            cc['読めない(資金の比<1 か入口なし)'] += 1; ratio[key] = None
            dec[int(r[ix['year']]) // 20 * 20]['na'] += 1; natc[r[ix['nation']]]['na'] += 1
            continue
        x = t / b; ratio[key] = x
        k = '>3' if x > 3 else '1〜3' if x > 1 else '<=1'
        cc[k] += 1; dec[int(r[ix['year']]) // 20 * 20][k] += 1; natc[r[ix['nation']]][k] += 1
P(' 合計', dict(cc))
for d in sorted(dec): P('  ', d, '年代から 20 年', dict(dec[d]))
for n in MAJ:
    if n in natc: P('  ', n, dict(natc[n]))

# ---- D. lawdir：EducationLaw の純支持（計器の国・年末） ----
P('\n## D. lawdir の EducationLaw の行：今の段(levelShare)と上げの純支持 netUpUsedIndex')
stock = {}
for s in seeds:
    for ix, r in rd('reform', s):
        stock[(s, r[ix['nation']], int(r[ix['quarter']]))] = (fl(r[ix['mandateStockIndex']]), fl(r[ix['mandateMaxIndex']]), fl(r[ix['legitimacyShare']]) - fl(r[ix['mandateSpentNewIndex']]))
dc = collections.Counter(); lv = collections.Counter(); three = collections.Counter()
natd = collections.defaultdict(collections.Counter)
for s in seeds:
    for ix, r in rd('lawdir', s):
        if r[ix['axis']] != 'EducationLaw': continue
        lv[r[ix['levelShare']][:5]] += 1
        nu = fl(r[ix['netUpUsedIndex']])
        key = (s, r[ix['nation']], int(r[ix['quarter']]))
        ms, mx, av = stock.get(key, (float('nan'), float('nan'), float('nan')))   # ms＝使った量 S・mx＝上限・av＝正統性−この四半期に使った量
        cost = -nu * 0.5 if nu < 0 else 0.0
        if nu >= 0: g = '純支持>=0(通る)'
        elif ms == ms and ms + cost <= mx: g = '純支持<0・S+代価<=上限(通る・近似)'
        elif ms == ms and ms <= 0 and av > 0 and cost <= av ** 2: g = '純支持<0・正統性の道(通る・近似)'
        else: g = '純支持<0・代価>政治資本(通らない見込み・近似)'
        dc[g] += 1; natd[r[ix['nation']]]['通る' if not g.endswith('(通らない見込み・近似)') else '通らない'] += 1
        # 3 つの理由の重ね：構え・国庫・法の門
        stv = stance.get(key); rt = ratio.get(key)
        a = '構え=Modernize' if stv == '0' else '構え≠Modernize'
        b = '国庫>3倍' if (rt is not None and rt > 3) else '国庫<=3倍' if rt is not None else '国庫 読めない'
        c3 = '法の門 通る' if not g.endswith('(通らない見込み・近似)') else '法の門 通らない'
        three[(a, b, c3)] += 1
P(' 段の分布', dict(lv)); P(' 法の門', dict(dc))
for n in MAJ:
    if n in natd: P('  ', n, dict(natd[n]))
P('\n## E. 3 つの理由の重ね（計器の国×年末・lawdir の行）')
for k, v in sorted(three.items(), key=lambda x: -x[1]): P('  ', k, v)

# ---- F. lawstep：EducationLaw の段の動き ----
P('\n## F. lawstep の EducationLaw の行 (from,to,writerCode,aiTarget) と年・通った時の netUp')
lc = collections.Counter(); yrs = []; nus = []
for s in seeds:
    for ix, r in rd('lawstep', s):
        if r[ix['axis']] != 'EducationLaw': continue
        lc[(r[ix['fromStage']], r[ix['toStage']], r[ix['writerCode']], r[ix['aiTargetStage']])] += 1
        yrs.append(int(r[ix['year']])); nus.append(fl(r[ix['netUpIndex']]))
P(' ', dict(lc))
if yrs:
    P(' 年: 最小', min(yrs), '中央', med(yrs), '最大', max(yrs), '・1790 年より後', sum(y > 1790 for y in yrs))
    v = [x for x in nus if x == x]
    if v: P(' 通った一歩の netUp: 最小', round(min(v), 3), '中央', round(med(v), 3), '最大', round(max(v), 3), '・負で通った', sum(x < 0 for x in v), '/', len(v))

# ---- G. lawgate：本国の識字 ----
P('\n## G. lawgate の literacyHome（年末）種の中央 [最小〜最大]')
lh = collections.defaultdict(lambda: collections.defaultdict(list))
for s in seeds:
    for ix, r in rd('lawgate', s):
        y = int(r[ix['year']])
        if y in (1790, 1850, 1870, 1910, 1949) and int(r[ix['quarter']]) % 4 == 3:
            lh[r[ix['nation']]][y].append(fl(r[ix['literacyHome']]))
for n in MAJ:
    if n in lh:
        P('  ', n, ' '.join(f"{y}:{med(lh[n][y]):.3f}[{min(lh[n][y]):.3f}〜{max(lh[n][y]):.3f}]n{len(lh[n][y])}" for y in sorted(lh[n])))
out.close()
