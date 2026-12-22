# (2199) c338sp 兵の給与に食の分を足した時の、紙の計算（基線の生に式を当てる・兵の数と値段は動かさない）。記録だけ・門ではない。
# 使い方：python -I -X utf8 paper_pay.py <生のフォルダ> [種の数=10] [--arm]
#   --arm＝もう食の分が入った腕の生を読む：〈今〉が腕の実の値（〈後〉は〈今〉と同じ値を書く）。
# 食の分 s＝marryin_s（州×階級×年）の農民と都市労働者の自給の値の和÷同じ層の人数の和（どちらも 12 か月の和＝1 人 1 か月）。
#   marryin_s の 1 マスは同じ階級の層の和＝負と NaN の守り（正の値だけ足す）は見えない。兵は階級 5 の行。
# 給与の今の値＝兵の受け取り（基本＋幹部・支払い率の後）÷兵の人数の月の和。後の値＝今の値＋s（どちらの充足も 1 の時の式。充足は下で別に数える）。
# 席＝conscripttgt_s の器÷(1 人の費用＋国の s) と人口の側の小さい方（国の s は年の平均・四半期ごとに当てる）。
# 請求＝fiscal_s の claimSoldierPayPerMonth（基本＋幹部）。後の請求＝今の請求＋Σ兵×s。
# 基本の充足＜1 の数え方（腕の生 --arm・事前登録の追記 2 で直した）：陸と艦の請求の和が兵の給与の請求の 1e-6 倍以下の月（fiscal_s）が 1 つでもある国×四半期（兵が居る四半期だけ）。
#   基本の給与が器を使い切った月は装備に残る器が 0＝陸も艦も請求 0（Simulation.MonthSettle の equipRoom）。器と請求の時刻のずれも、訓練の充足の丸めの残りも読まない。器が 0 の月（給与の請求も 0）も数える。
# 基本の充足＜1 の数え方（基線の生）：基本の満額≒請求の半分（幹部の割合 1 で両方満額の時）＋Σ兵×s ＞器 の国×四半期。
import sys, statistics as st
ARM = '--arm' in sys.argv; A_ = [a for a in sys.argv[1:] if a != '--arm']
D = A_[0].rstrip('/') + '/'; NS = int(A_[1]) if len(A_) > 1 else 10
N5 = ['イギリス', 'フランス', 'プロイセン', '清', 'ロシア']; YS = [1784, 1790, 1800, 1820, 1850, 1880, 1910, 1940]
def rd(name, s):
    with open(f'{D}{name}_s{s}.tsv', encoding='utf-8') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for l in f: yield ix, l.rstrip('\r\n').split('\t')
med = lambda v: st.median(v) if v else float('nan')
def F(v, d=2): return f'{v:.{d}f}' if v == v else '-'
acc = {}   # (名, 国, 年) -> 種ごとの値
PER = lambda y: 0 if y <= 1800 else 1 if y <= 1850 else 2
def put(k, n, y, v): acc.setdefault((k, n, y), []).append(v)
low1801 = 0; nq1801 = 0; low_by = {}; low_pre = {}; tail = []; seatq = {}; warq = {}; per3 = {}; short = {}; vanish = []; dflt = {}
for s in range(1, NS + 1):
    P = {}   # 国, 年, 州 -> [階級1+2 の人数, 自給, 稼ぎ, 農民の人数, 農民の稼ぎ＋自給, 兵の人数, 兵の受け取り, 格]
    for ix, x in rd('marryin', s):
        n = x[ix['nation']]
        if n not in N5: continue
        k = int(x[ix['class']])
        if k not in (1, 2, 5): continue
        y = int(x[ix['year']]); a = P.setdefault((n, y), {}).setdefault(x[ix['province']], [0.0] * 7 + [''])
        p = float(x[ix['popSumK']]); e = float(x[ix['earnedSum']]); u = float(x[ix['subsistenceValueSum']])
        a[7] = x[ix['tier']]
        if k == 5: a[5] += p; a[6] += e
        else:
            a[0] += p; a[1] += u; a[2] += e
            if k == 1: a[3] += p; a[4] += e + u
    SN = {}; SF = {}
    for (n, y), R in P.items():
        f = sum(a[1] for a in R.values()); h = sum(a[0] for a in R.values()); SN[n, y] = f / h if h > 0 else 0.0
        fc = 0.0
        for nm, a in R.items():
            if a[0] > 0:
                c = a[5] / 12 * a[1] / a[0]; fc += c
                if a[1] / a[0] > 10 and a[5] > 0.012: tail.append((a[1] / a[0], n, y, nm, s, a[5] / 12))
        SF[n, y] = fc
        if y not in YS: continue
        for g, sel in (('本国', lambda t: t != 'Colonial'), ('海外', lambda t: t == 'Colonial'), ('国', lambda t: True)):
            A = [a for a in R.values() if sel(a[7])]; so = sum(a[5] for a in A)
            if so <= 0.12: continue
            put('兵 ' + g, n, y, so / 12)
            w = sum(a[6] for a in A) / so; fs = sum(a[5] * a[1] / a[0] for a in A if a[0] > 0) / so
            fi = sum(a[5] * a[4] / a[3] for a in A if a[3] > 0) / so
            put('食の分 ' + g, n, y, fs); put('給与 今 ' + g, n, y, w); put('給与 後 ' + g, n, y, w + (0 if ARM else fs))
            if fi > 0: put('農民比 今 ' + g, n, y, w / fi); put('農民比 後 ' + g, n, y, (w + (0 if ARM else fs)) / fi)
        hc = sum(a[5] / 12 * a[1] / a[0] for a in R.values() if a[0] > 0 and a[1] / a[0] > 10)
        put('値の尾の州の割合', n, y, hc / fc if fc > 0 else 0.0)
        Z = [a for a in R.values() if a[0] > 0 and a[1] / a[0] <= 10]; so = sum(a[5] for a in Z)   # 食の分が 10 を超える州を除いた国（値段の側の不具合の尾を外す）
        if so > 0.12:
            w = sum(a[6] for a in Z) / so; fs = sum(a[5] * a[1] / a[0] for a in Z) / so
            put('尾を除く 食の分', n, y, fs); put('尾を除く 給与 今', n, y, w); put('尾を除く 給与 後', n, y, w + (0 if ARM else fs))
    claim = {}; tot = {}; gear = {}
    for ix, x in rd('fiscal', s):
        n = x[ix['nation']]; mo = int(x[ix['monthIndex']]); dflt[n, s] = mo
        if n not in N5: continue
        sf = SF.get((n, int(x[ix['year']])))
        if sf is not None:
            pb = float(x[ix['payableBeforeBorrowStock']]); ct = float(x[ix['claimTotalPerMonth']]); z = short.setdefault((n, 0 if int(x[ix['year']]) <= 1800 else 1), [0, 0, 0])
            z[0] += 1; z[1] += pb < ct; z[2] += pb < ct + (0 if ARM else sf)
        q = (int(x[ix['monthIndex']]) - 1) // 3
        gear.setdefault((n, q), []).append((float(x[ix['claimArmyPerMonth']]), float(x[ix['claimNavyPerMonth']])))
        claim.setdefault((n, q), []).append(float(x[ix['claimSoldierPayPerMonth']])); tot.setdefault((n, q), []).append(float(x[ix['claimTotalPerMonth']]))
    tf = {}; sc = {}
    for ix, x in rd('stock', s):
        if x[ix['nation']] in N5 and x[ix['time']][:1] == 'q' and x[ix['time']][1:].isdigit(): tf[x[ix['nation']], int(x[ix['time']][1:])] = (float(x[ix['trainingFillShare']]), float(x[ix['capitalEquipFillShare']]), float(x[ix['fleetUnitsStock']]))
    for ix, x in rd('score', s):
        if x[ix['nation']] in N5: sc.setdefault((x[ix['nation']], PER(int(x[ix['year']]))), []).append((float(x[ix['share2MilitarySpend']]), float(x[ix['rankShare']])))
    for (n, k), v in sc.items(): per3.setdefault((n, k), {}).setdefault('score', []).append((st.mean(a[0] for a in v), st.mean(a[1] for a in v)))
    for ix, x in rd('conscripttgt', s):
        n = x[ix['nation']]
        if n not in N5: continue
        q = int(x[ix['quarter']]); y = int(float(x[ix['year']])); env = float(x[ix['envelopePerMonth']]); per = float(x[ix['perSoldierCostPerMonth']]); man = float(x[ix['manLimitK']])
        sn = SN.get((n, y))
        if sn is None: continue
        if ARM: sn = 0.0
        o = float(x[ix['seatsK']]); nw = min(env / (per + sn), man)
        if o > 0: seatq.setdefault((n, y), []).append((nw / o, o, nw, float(x[ix['soldierK']]), 1 if env / per < man else 0, 1 if env / (per + sn) < man else 0))
        fr = float(x[ix['warFracMaxShare']])
        if fr > 0:
            t0 = max(o, min(env / per, fr * man / 0.04)); t1 = max(nw, min(env / (per + sn), fr * man / 0.04))
            if t0 > 0: warq.setdefault((n, y // 20 * 20), []).append(t1 / t0)
        c = claim.get((n, q))
        if c and env > 0:
            c0 = sum(c) / len(c); add = 0.0 if ARM else SF[n, y]
            if y in YS: put('請求÷器 今 %', n, y, 100 * c0 / env); put('請求÷器 後 %', n, y, 100 * (c0 + add) / env); put('国の請求の増え %', n, y, 100 * add / (sum(tot[n, q]) / len(tot[n, q])))
            bad = (float(x[ix['soldierK']]) > 0 and any(a + b <= 1e-6 * p for (a, b), p in zip(gear[n, q], c))) if ARM else c0 / 2 + add > env
            t = tf.get((n, q))
            if t:
                g = per3.setdefault((n, PER(y)), {}); ga = st.mean(a for a, _ in gear[n, q]); gn = st.mean(b for _, b in gear[n, q]); full = t[0] < 1 - 1e-9
                for k, v in (('full', full), ('army', ga), ('navy', gn), ('train', t[0]), ('equip', t[1]), ('fleet', t[2])): g.setdefault(k, []).append(v)
                if t[0] <= 1e-9 and ga + gn > 0: g.setdefault('cut', []).append(100 * min(add, ga + gn) / (ga + gn))
                if not full: g.setdefault('more', []).append(100 * add / (sum(tot[n, q]) / len(tot[n, q]))); g.setdefault('mil', []).append(100 * add / (c0 + ga + gn))
            if y > 1801:
                nq1801 += 1; low1801 += bad
                if bad: low_by[n, s] = low_by.get((n, s), 0) + 1
            elif bad: low_pre[n, y] = low_pre.get((n, y), 0) + 1
print('# 紙の計算（基線の生・', D, '・種 1〜%d の中央値・兵の数と値段は今のまま）' % NS)
for k in ['兵 国', '兵 本国', '兵 海外', '食の分 本国', '食の分 海外', '給与 今 本国', '給与 後 本国', '給与 今 海外', '給与 後 海外', '農民比 今 国', '農民比 後 国', '農民比 今 本国', '農民比 後 本国', '農民比 今 海外', '農民比 後 海外', '請求÷器 今 %', '請求÷器 後 %', '国の請求の増え %', '値の尾の州の割合']:
    print('## ' + k + '\t' + '\t'.join(map(str, YS)))
    for n in N5: print(n + '\t' + '\t'.join(F(med(acc.get((k, n, y), []))) for y in YS))
print('## 開幕の席（四半期の中央値：後÷今・今の千人・後の千人・兵の千人・器で決まる四半期の割合 今→後）')
for n in N5:
    for y in list(range(1783, 1796)) + [1800, 1820, 1850, 1900, 1940]:
        v = seatq.get((n, y))
        if v: print(n, y, F(med([a[0] for a in v]), 3), F(med([a[1] for a in v]), 1), F(med([a[2] for a in v]), 1), F(med([a[3] for a in v]), 1), F(sum(a[4] for a in v) / len(v)), '→', F(sum(a[5] for a in v) / len(v)), sep='\t')
print('## 戦時の徴募の目標（徴兵の法で交戦中の四半期・後÷今の中央・四半期の数）：人口の側の割合は MaxSoldierFraction 0.04 で割り戻す')
for n in N5: print(n + '\t' + '\t'.join(f'{y}〜 {F(med(v), 3)}（{len(v)}）' for (m, y), v in sorted(warq.items()) if m == n))
print('## 払える額（借りる前の在庫）＜国の請求 の国×月：1800 年まで と 1801 年から（国×月・今・後）。後は今の在庫のまま請求だけ足す＝足りなさの積もりを見ない下限')
for n in N5: print(n + '\t' + '\t'.join(str(short.get((n, k))) for k in (0, 1)))
END = max(dflt.values()); van = [(n, s, m) for (n, s), m in dflt.items() if m < END]
print('## 国の消滅（fiscal_s の 9 か国で最後の月まで行が無い国×種）', len(van), van)
RUN = {}; TOTD = {}
for s in range(1, NS + 1):
    last = {}; hit = {}
    for ix, x in rd('nation', s):
        n = x[ix['nation']]; q = int(x[ix['quarter']]); d = float(x[ix['sovereignDefaultCumulativeCount']] or 0)
        if d > last.get(n, 0): hit.setdefault(n, []).append((q, x[ix['year']], d))
        last[n] = d
    for n, h in hit.items():
        TOTD[n, s] = h
        if any(b[0] - a[0] <= 40 for a, b in zip(h, h[1:])): RUN[n, s] = h
print('## 国債の不履行の国×種（全ての国・nation_s の累計が増えた四半期）', len(TOTD), TOTD, '・不履行の連続（40 四半期の内に 2 回目）', len(RUN))
print('## 基本の充足＜1 の見込み：1802 年から', low1801, '／', nq1801, '国×四半期', low_by, '・1801 年まで', low_pre)
tail.sort(reverse=True)
for k in ['尾を除く 食の分', '尾を除く 給与 今', '尾を除く 給与 後']:
    print('## ' + k + '（食の分が 10 を超える州を除いた国）\t' + '\t'.join(map(str, YS)))
    for n in N5: print(n + '\t' + '\t'.join(F(med(acc.get((k, n, y), []))) for y in YS))
print('## 器が満杯の国×四半期（訓練の充足＜1）と装備：国・時期・四半期の数・満杯の割合・陸の請求の中央・艦の請求の中央・訓練の充足の平均・装備の充足の平均・艦の数の中央・軍事費の点の割合の平均・点の順位の平均（種の平均の平均）' + ('' if ARM else '・紙：訓練 0 の四半期の陸と艦の請求の減り %（中央）・満杯でない四半期の国の請求の増え %（中央）・同じ四半期の軍の請求の増え %（中央）'))
for n in N5:
    for k, nm in enumerate(('1783-1800', '1801-1850', '1851-1949')):
        g = per3.get((n, k))
        if not g or 'full' not in g: continue
        z = g.get('score', [])
        row = [n, nm, len(g['full']), F(st.mean(g['full'])), F(med(g['army']), 1), F(med(g['navy']), 1), F(st.mean(g['train']), 3), F(st.mean(g['equip']), 3), F(med(g['fleet']), 0), F(st.mean(a[0] for a in z), 4) if z else '-', F(st.mean(a[1] for a in z)) if z else '-']
        if not ARM: row += [F(med(g.get('cut', [])), 1), F(med(g.get('more', [])), 1), F(med(g.get('mil', [])), 1)]
        print(*row, sep='\t')
print('## 食の分が 10 を超える州（兵 1 人以上・国×年×州×種）', len(tail)); [print(*t, sep='\t') for t in tail[:12]]
