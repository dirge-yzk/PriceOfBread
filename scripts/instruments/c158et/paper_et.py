# (1465) c158et 紙の台本：教育法の目標を〈国庫の余裕 R＝国庫−FiscalBufferOf〉と〈就学の不足を国が買う月額 G〉の比で決めた時の見込み
# 引数: 生のフォルダ 種の最初 種の最後 出力
# 読む表: ed・aib・fiscal・lawdir・reform・monlaw（在る物だけ）
# G の近似（国×四半期の集計）: max(0, need − min(私費の需要, 供給) − 国の買い) × priceMean
#   エンジンの式（州×POP の need×(1−EducationFill)×州の値段）を国の集計で近似した物＝〈近似〉
# R の近似 1（aib）: treasuryEntryStock − bufferEntryMean（施設の入口の四半期だけ＝支払い率 1 未満を含まない）
# R の近似 2（fiscal）: 四半期の最後の月の treasuryAtClaimStock − 5×(利払い＋行政＋陸軍＋海軍の月の請求)
import sys, os, collections
root, s0, s1, outp = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), sys.argv[4]
STATE_BACK = len(sys.argv) > 5 and sys.argv[5] == 'state-back'   # 反証の高の直し：国の買いを引かない（G＝家計の不足）
seeds = range(s0, s1 + 1)
out = open(outp, 'w', encoding='utf-8', newline='\n')
def P(*a): out.write(' '.join(str(x) for x in a) + '\n')
def rd(t, s):
    p = os.path.join(root, f'{t}_s{s}.tsv')
    if not os.path.exists(p): return
    with open(p, encoding='utf-8', newline='') as f:
        hdr = f.readline().rstrip('\r\n').split('\t'); ix = {h: i for i, h in enumerate(hdr)}
        for line in f:
            yield ix, line.rstrip('\r\n').split('\t')
def fl(x):
    try: return float(x)
    except: return float('nan')
MAJ = ['アメリカ', 'イギリス', 'プロイセン', 'フランス', '日本', '清', 'ロシア', 'オーストリア']
MONTHS = 5.0   # FiscalStressBufferMonths（Coefficients.cs:104 の既定）
gap = {}
for s in seeds:
    for ix, r in rd('ed', s):
        need = fl(r[ix['needPerMonth']]); pv = fl(r[ix['privateDemandPerMonth']]); av = fl(r[ix['availablePerMonth']])
        st = fl(r[ix['stateTakePerMonth']]); pr = fl(r[ix['priceMean']])
        if not (need == need and pr == pr): continue
        g = max(0.0, need - min(pv, av) - (0.0 if STATE_BACK else st)) * pr
        gap[(s, r[ix['nation']], int(r[ix['quarter']]))] = (g, int(r[ix['year']]))
P('# (1465) c158et 紙の台本の出力（今の盤面', root, '種', s0, '〜', s1, '）')
P('ed の国×四半期:', len(gap))

def tally(name, rows):
    cc = collections.Counter(); nat = collections.defaultdict(collections.Counter); dec = collections.defaultdict(collections.Counter)
    for (s, n, q), (R, G, y) in rows.items():
        k = 'R>5G' if R > MONTHS * G else 'R<=5G'
        cc[k] += 1; nat[n][k] += 1; dec[y // 20 * 20][k] += 1
    tot = sum(cc.values())
    P(f'\n## {name}: 目標 Compulsory（R>5G）の国×四半期', cc['R>5G'], '/', tot, f'({cc["R>5G"]/max(1,tot):.3f})')
    for d in sorted(dec): P('  ', d, '年から 20 年', dict(dec[d]))
    for n in MAJ:
        if n in nat:
            t = sum(nat[n].values()); P('  ', n, nat[n]['R>5G'], '/', t, f'({nat[n]["R>5G"]/max(1,t):.3f})')

# 近似 1: aib
rowsA = {}
for s in seeds:
    for ix, r in rd('aib', s):
        if fl(r[ix['calls']]) <= 0: continue
        key = (s, r[ix['nation']], int(r[ix['quarter']]))
        if key not in gap: continue
        R = fl(r[ix['treasuryEntryStock']]) - fl(r[ix['bufferEntryMean']])
        if R != R: continue
        rowsA[key] = (R, gap[key][0], gap[key][1])
tally('近似 1（aib の国庫とバッファ・施設の入口の四半期）', rowsA)

# 近似 2: fiscal（全ての四半期）
rowsF = {}
for s in seeds:
    for ix, r in rd('fiscal', s):
        m = int(r[ix['monthIndex']])
        if m % 3 != 2: continue
        key = (s, r[ix['nation']], m // 3)
        if key not in gap: continue
        buf = max(1.0, MONTHS * (fl(r[ix['claimInterestPerMonth']]) + fl(r[ix['claimAdminPerMonth']]) + fl(r[ix['claimArmyPerMonth']]) + fl(r[ix['claimNavyPerMonth']])))
        R = fl(r[ix['treasuryAtClaimStock']]) - buf
        if R != R: continue
        rowsF[key] = (R, gap[key][0], gap[key][1])
tally('近似 2（fiscal の四半期の最後の月）', rowsF)

# 振れ: 近似 2 の系列で目標の上げ下げの往復（国×種ごとの切り替えの数）
flips = collections.Counter(); natfl = collections.defaultdict(list)
series = collections.defaultdict(list)
for (s, n, q), (R, G, y) in rowsF.items(): series[(s, n)].append((q, R > MONTHS * G))
for (s, n), v in series.items():
    v.sort(); f = sum(1 for i in range(1, len(v)) if v[i][1] != v[i - 1][1])
    flips[f // 10 * 10] += 1; natfl[n].append(f)
P('\n## 振れ（近似 2・旧の軌道の上で目標が切り替わる数／国×種・帰還の効き〔義務教育の支出が国庫を減らす〕は入らない）')
P(' 切り替えの数の 10 刻みの分布', dict(sorted(flips.items())))
for n in MAJ:
    if n in natfl: v = sorted(natfl[n]); P('  ', n, '種ごと', v)

# 法の門（lawdir の年末の行・(1460) q1 と同じ近似）を、近似 2 で目標が Compulsory の国×年末に重ねる
stock = {}
for s in seeds:
    for ix, r in rd('reform', s):
        stock[(s, r[ix['nation']], int(r[ix['quarter']]))] = (fl(r[ix['mandateStockIndex']]), fl(r[ix['mandateMaxIndex']]), fl(r[ix['legitimacyShare']]) - fl(r[ix['mandateSpentNewIndex']]))
gc = collections.Counter(); natg = collections.defaultdict(collections.Counter)
for s in seeds:
    for ix, r in rd('lawdir', s):
        if r[ix['axis']] != 'EducationLaw': continue
        key = (s, r[ix['nation']], int(r[ix['quarter']]))
        if key not in rowsF: continue
        R, G, y = rowsF[key]
        if not R > MONTHS * G: gc['目標 Public'] += 1; continue
        nu = fl(r[ix['netUpUsedIndex']]); ms, mx, av = stock.get(key, (float('nan'),) * 3)
        cost = -nu * 0.5 if nu < 0 else 0.0
        ok = nu >= 0 or (ms == ms and ms + cost <= mx) or (ms == ms and ms <= 0 and av > 0 and cost <= av ** 2)
        k = '目標 Compulsory・門が通る見込み' if ok else '目標 Compulsory・門が閉じる見込み'
        gc[k] += 1; natg[r[ix['nation']]][k] += 1
P('\n## 法の門（lawdir の年末×近似 2・(1460) q1 の近似）', dict(gc))
for n in MAJ:
    if n in natg: P('  ', n, dict(natg[n]))

# 旗 0 の確かめ: 今の盤面で目標 3 の国×四半期（monlaw の EducationLawTarget）
c3 = collections.Counter()
for s in seeds:
    for ix, r in rd('monlaw', s):
        c3[(r[ix['EducationLaw']], r[ix['EducationLawTarget']])] += 1
P('\n## 旗 0（今の盤面）の (法, 目標) の数', dict(c3))
out.close()
