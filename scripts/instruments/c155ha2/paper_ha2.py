# (1443) c155ha2 紙の台本：今の盤面（基線 m1439 の生 keep_1439/base_ins）で、職の空きの換算を飽和の形へ替え（旗 A）、越境の上限を国内と同じ〈行き先の空き〉の形へ替える（旗 B）ときの一次の見込み。
# 生の region_s（arableLand・ruralPopulationK・populationK・landFactor・housingFactor）と migcap_s（foodFillSmoothed・domPlanNewKPerMonth・domCapKPerMonth・xbPlanNewKPerQuarter・xbCapKPerQuarter）を読むだけ。エンジンを呼ばない。
# 旗 A：旧の職の空き JR＝heads×s÷o・新 JR'＝heads×s÷(o＋s)＝JR×heads÷(heads＋JR)。heads は生に無い＝上の端 heads≦人口（JR' の上の端）・下の端 JR'≧0（農村の空きだけ）。
#   旧 JR＝domCap÷(月の率×(F·H)^2)−農村の空き（F＝食の充足 clamp01・H＝住居の充足＝2×housingFactor−1 clamp01・月の率＝0.012÷3）。
# 旗 B：越境の上限 xbCapB＝xbCap×空き÷(人口×L²)（法の上限と (F·H)^2 は打ち消し合う）。空き＝農村の空き＋JR'（上の端と下の端）。
# 一次＝計画の量を固定して min(計画, 上限) を足す（帰り道〔計画の変化〕は数えない）。
import sys, collections
d = sys.argv[1].rstrip('/') + '/'
seeds = range(1, 11) if len(sys.argv) < 3 else [int(x) for x in sys.argv[2].split(',')]
RM = 0.012 / 3.0
WATCH = [('イギリス','ロンドン'),('イギリス','マンチェスター'),('アメリカ','ニューヨーク'),('アメリカ','西部'),('アメリカ','セントポール')]
def c01(x): return 0.0 if not (x > 0) else (1.0 if x > 1 else x)
A = collections.Counter()
seedrow = {}
usd = collections.defaultdict(lambda: [0.0]*4)   # seed -> 実の越境の流入(region_s) 1850-1913, 一次 旧, B 上, B 下
watch = collections.defaultdict(lambda: [0.0]*6)
dommax = (0.0, None); jrmax = (0.0, None)
for s in seeds:
    reg = {}
    with open(d + f'region_s{s}.tsv', encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for line in f:
            a = line.rstrip('\n').split('\t')
            try: reg[(a[ix['quarter']], a[ix['nation']], a[ix['region']])] = (float(a[ix['arableLand']]), float(a[ix['ruralPopulationK']]), float(a[ix['populationK']]), float(a[ix['landFactor']]), float(a[ix['housingFactor']]), float(a[ix['crossBorderInKPerQuarter']]))
            except (ValueError, IndexError): pass
    t = [0.0]*10   # dom: 旧の実, A 上, A 下 / xb: 旧の実, B上(A上), B下 / 行: domBind旧, domBindA上, xbBind旧, xbBindB上
    with open(d + f'migcap_s{s}.tsv', encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for line in f:
            a = line.rstrip('\n').split('\t')
            try:
                y = int(a[ix['year']]); F = float(a[ix['foodFillSmoothed']])
                dp = float(a[ix['domPlanNewKPerMonth']]); dc = float(a[ix['domCapKPerMonth']])
                xp = float(a[ix['xbPlanNewKPerQuarter']]); xc = float(a[ix['xbCapKPerQuarter']])
            except (ValueError, IndexError): continue
            k = (a[ix['quarter']], a[ix['nation']], a[ix['region']]); g = reg.get(k)
            if g is None: continue
            ar, ru, pop, L, hf, xin = g
            land = ar if ar >= 1e8 else max(0.0, ar - ru)
            H = c01(2.0 * hf - 1.0) if pop >= 1.0 else 1.0
            fh2 = (c01(F) * H) ** 2
            if dc > dommax[0]: dommax = (dc, (s, a[ix['year']], a[ix['nation']], a[ix['region']], pop))
            jr = dc / (RM * fh2) - land if fh2 > 0 else 0.0
            if jr < 0: jr = 0.0
            A['rows'] += 1
            if jr > 0: A['jr>0'] += 1
            if jr > pop: A['jr>pop'] += 1
            if jr > 10 * pop: A['jr>10pop'] += 1
            if jr > jrmax[0]: jrmax = (jr, (s, a[ix['year']], a[ix['nation']], a[ix['region']], pop))
            jrU = jr * pop / (pop + jr) if pop + jr > 0 else 0.0
            dcU = RM * (land + jrU) * fh2; dcL = RM * land * fh2
            if dp > 0:
                t[0] += min(dp, dc); t[1] += min(dp, dcU); t[2] += min(dp, dcL)
                t[6] += dp > dc; t[7] += dp > dcU
            xU = xc * (land + jrU) / (pop * L * L) if pop > 0 and L > 0 else 0.0
            xL = xc * land / (pop * L * L) if pop > 0 and L > 0 else 0.0
            if xp > 0:
                t[3] += min(xp, xc); t[4] += min(xp, xU); t[5] += min(xp, xL)
                t[8] += xp > xc; t[9] += xp > xU
                A['xbPlanRows'] += 1
                if xc > 0 and dc > 0: A['xb/dom3_le1'] += xc <= 3 * dc
            if a[ix['nation']] == 'アメリカ' and 1850 <= y <= 1913:
                u = usd[s]; u[0] += xin
                if xp > 0: u[1] += min(xp, xc); u[2] += min(xp, xU); u[3] += min(xp, xL)
            wk = (a[ix['nation']], a[ix['region']])
            if wk in WATCH:
                w = watch[(wk[0], wk[1], y // 50 * 50)]
                if dp > 0: w[0] += min(dp, dc); w[1] += min(dp, dcU)
                if xp > 0: w[2] += min(xp, xc); w[3] += min(xp, xU); w[4] += xc; w[5] += xU
    seedrow[s] = t
print('== 種ごと（KPerMonth・KPerQuarter の行の和）: 種 国内の旧の実 A上 A下 A上÷旧 A下÷旧 | 越境の旧の実 B上 B下 B上÷旧 B下÷旧 | 国内の律速の行 旧 A上 | 越境の律速の行 旧 B上')
for s, t in seedrow.items():
    r = lambda a, b: round(a / b, 3) if b > 0 else 'na'
    print(s, round(t[0]), round(t[1]), round(t[2]), r(t[1], t[0]), r(t[2], t[0]), '|', round(t[3]), round(t[4]), round(t[5]), r(t[4], t[3]), r(t[5], t[3]), '|', int(t[6]), int(t[7]), '|', int(t[8]), int(t[9]))
print('== 件数:', dict(A))
print('== domCap の最大:', dommax)
print('== 旧 JR の最大（千人）:', jrmax)
print('== 米 1850-1913 越境の流入（千人）: 種 実(region_s) 一次の旧 B上 B下 B上÷旧 B下÷旧')
for s in sorted(usd):
    u = usd[s]; print(s, round(u[0]), round(u[1]), round(u[2]), round(u[3]), round(u[2] / u[1], 3) if u[1] > 0 else 'na', round(u[3] / u[1], 3) if u[1] > 0 else 'na')
print('== 見張りの州（半世紀ごと・10 種の和）: 国 州 半世紀 国内の旧の実 A上 越境の旧の実 B上 越境の旧の上限 B上の上限')
for k in sorted(watch): v = watch[k]; print(*k, *[round(x, 1) for x in v])
