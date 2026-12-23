"""(2222) c343mb 世界の数の読み手（読むだけ）。
使い方：python -I -X utf8 read_mb.py <生のフォルダ> <種の並び 例 1-10> [--src <SimCore の道>] [--base <基線の出力>] > 出力
 --base を渡すと、当たりの種の数と止める線イ・ウの判定（事前登録 [6][7] と追記 2）を最後に書く
年の区切りは 1784〜1850 年と 1851〜1913 年。国の組は〈全〉（全ての国）と〈清抜き〉（清を除く）。種ごとの値と、10 種の平均・標準偏差・最小の変化を出す。
 飢え    ：商人の飢えの死（年・％）＝4×Σ飢えの死÷Σ四半期の人数（clsflow_s）
 飢本/飢植：食の充足（年の平均）が 0.6 未満の商人の人数の割り（marryin_s・本国の格と編入の格／植民地の格）・飢人＝全部の格
 農工    ：農民と工員の充足（人数で重みづけた平均）・農工低＝0.75 未満の人の割り
 輸入    ：越境の輸入の額（nation_s の importsPerClearing×3・金建ての帳簿の額・期の和・百万）
 商人の借り率：商人の層の借り（cearn_s の merchantDebt の国の和・ほかの層が継いだ借りは入らない）÷貯金の和が 2% を超える国と四半期の割り・％
 商人比  ：商人の人数÷全ての人数（clsflow_s・その年の平均・％）
 税・相続・没収：商人の払った額÷商人の稼ぎ（flow_s＝国を絞った表。種の番号でなく字で行を探すので --src に腕の木を渡す）
 金融    ：資本家でない投資家から国際金融へ出た額（invfin_s の oth の 4 列・金建て・百万）。配当 9 割＝配当が投資家の貯金の 9 割を超えて取った国と四半期の割り・％
 読み方① 手取り0以下：1 年の額面（marryin_s の earnedSum）が荷の払い（cearn_s の importPaidPerQuarter の年の和）以下の商人の人数の割り・％
 読み方② 返し残し：商人の居る州の清算のうち、返し残した清算（billBlockedClearings）の割り・％（四半期の最後の清算の頭に商人が居た州×四半期・1 四半期 3 回）
 読み方④ 商人0人：商人の人数が 0 の州×四半期（importPayerKind＝2）の割り・％。0人の借り＝そのうち借りが残る物の割り・％
 読み方⑤ 商人の元手：商人の 1 人の（貯金−借り）÷同じ国の全ての層の 1 人の（貯金−借り）（cpop_s＝絞った国の表・商人の人数で重みづけた平均・商人が 1 人以上の国と四半期）。他層の借り＝全ての層の借りのうち商人でない層の割り・％（同じ表）
"""
import sys, collections, math, re, os
B = sys.argv[1].rstrip('/\\') + '/'; a, _, b = sys.argv[2].partition('-'); SEEDS = range(int(a), int(b or a) + 1)
SRC = sys.argv[sys.argv.index('--src') + 1] if '--src' in sys.argv else None
P = ((1784, 1850), (1851, 1913)); Q = '清'; G = ('全', '清抜き')
def q(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if math.isfinite(v) else 0.0
def rows(t, s, cols):
    p = f'{B}{t}_s{s}.tsv'
    if not os.path.exists(p): return
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); I = [h.index(c) for c in cols]
        for l in f:
            v = l.rstrip('\n').split('\t'); yield [v[i] for i in I]
per = lambda y: next((k for k, (u, w) in enumerate(P) if u <= y <= w), None)
grp = lambda n: G if n != Q else G[:1]
def line_of(fn, text):
    if not SRC: return None
    for i, l in enumerate(open(f'{SRC}/{fn}', encoding='utf-8-sig'), 1):
        if text in l: return str(i)
EST = line_of('Simulation.cs', 'World.LastEstateDutyPerMonth = World.Transfer(')
OUT = collections.OrderedDict()
def put(name, s, v): OUT.setdefault(name, {})[s] = v
for s in SEEDS:
    z = collections.defaultdict(float); tot = collections.defaultdict(float)
    for y, n, c, sz, d in rows('clsflow', s, ('year', 'nation', 'className', 'sizeK', 'deathsFamineK')):
        y = int(y); k = per(y)
        if y in (1850, 1900):
            for g in grp(n): tot[g, y, 'all'] += q(sz); tot[g, y, 'm'] += q(sz) * (c == '商人')
        if c != '商人' or k is None: continue
        for g in grp(n): z[g, k, 'n'] += q(sz); z[g, k, 'd'] += q(d)
    for y, n, tier, c, m, w, ff in rows('marryin', s, ('year', 'nation', 'tier', 'class', 'months', 'popSumK', 'foodFillSum')):
        k = per(int(y)); w = q(w)
        if k is None or c not in ('1', '2', '10') or not w > 1e-5: continue
        f = q(ff) / q(m)
        for g in grp(n):
            if c == '10':
                t = '植' if tier == 'Colonial' else '本'
                for u in (t, '人'): z[g, k, u + 'n'] += w; z[g, k, u + 'l'] += w * (f < .6)
            else: z[g, k, '農n'] += w; z[g, k, '農f'] += w * f; z[g, k, '農l'] += w * (f < .75)
    for y, n, im in rows('nation', s, ('year', 'nation', 'importsPerClearing')):
        k = per(int(y))
        if k is not None:
            for g in grp(n): z[g, k, 'imp'] += 3 * q(im)
    C = collections.defaultdict(lambda: [0.0, 0.0])
    paid = collections.defaultdict(float)
    for t, y, n, r, sv, db, kd, bb, im in rows('cearn', s, ('quarter', 'year', 'nation', 'region', 'savings', 'merchantDebt', 'importPayerKind', 'billBlockedClearings', 'importPaidPerQuarter')):
        k = per(int(y))
        if k is None: continue
        x = C[n, int(t), k]; x[0] += q(sv); x[1] += q(db); paid[r, y] += q(im)
        for g in grp(n):
            z[g, k, 'rq'] += 1; z[g, k, 'r0'] += kd == '2'; z[g, k, 'r0d'] += kd == '2' and q(db) > 1e-9
            if kd == '1': z[g, k, 'bc'] += 3; z[g, k, 'bb'] += q(bb)
    for y, n, r, c, w, e in rows('marryin', s, ('year', 'nation', 'province', 'class', 'popSumK', 'earnedSum')):
        k = per(int(y)); w = q(w)
        if k is None or c != '10' or not w > 1e-5: continue
        for g in grp(n): z[g, k, 'hn'] += w; z[g, k, 'hl'] += w * (q(e) <= paid[r, y])
    N = collections.defaultdict(lambda: [0.0] * 5)
    for t, y, n, c, w, sv, db in rows('cpop', s, ('quarter', 'year', 'nation', 'classId', 'popK', 'savings', 'debt')):
        k = per(int(y))
        if k is None: continue
        x = N[n, t, k]; w, a, db = q(w), q(sv) - q(db), q(db); x[0] += w; x[1] += a; x[4] += db
        if c == '10': x[2] += w; x[3] += a
        for g in grp(n): z[g, k, 'da'] += db; z[g, k, 'do'] += db * (c != '10')
    for (n, t, k), x in N.items():
        if x[2] > 1e-3 and x[1] > 0:
            for g in grp(n): z[g, k, 'kn'] += x[2]; z[g, k, 'k'] += x[3] / (x[1] / x[0])
    for (n, t, k), x in C.items():
        if x[0] > 1e-6:
            for g in grp(n): z[g, k, 'cn'] += 1; z[g, k, 'ch'] += x[1] > .02 * x[0]
    for y, n, c, kd, fn, ln, am in rows('flow', s, ('year', 'nation', 'classId', 'kind', 'sourceFile', 'sourceLine', 'amountPerMonth')):
        k = per(int(y))
        if k is None or c != '10': continue
        am = 3 * q(am)
        for g in grp(n):
            if kd == 'giveIncome': z[g, k, 'e'] += am
            if kd == 'take' and fn == 'Politics.cs': z[g, k, 'conf'] -= am
            if kd == 'take' and fn == 'Simulation.cs' and ln == EST: z[g, k, 'est'] -= am
            if kd == 'take' and fn == 'Fiscal.cs': z[g, k, 'tax'] -= am
            if kd == 'take' and fn == 'BilateralMarket.cs': z[g, k, 'paid'] -= am
    for y, n, fx, sv, dv, dw, fl, nw in rows('invfin', s, ('year', 'nation', 'fxRate', 'invSavPosPreStock', 'othDivPaidInCall', 'capDivPaidInCall', 'othFlightGotInCall', 'othNewFlowNetInCall')):
        k = per(int(y))
        if k is None or not q(sv) > 1e-9: continue
        for g in grp(n):
            z[g, k, 'fin'] += (q(dv) + q(fl) - min(0.0, q(nw))) * q(fx); z[g, k, 'fn'] += 1; z[g, k, 'f9'] += q(dv) + q(dw) > .9 * q(sv)
    d = lambda u, v: u / v if v > 0 else float('nan')
    for g in G:
        for k, (u, w) in enumerate(P):
            x = lambda c: z[g, k, c]; h = f'{g}\t{u}-{w}\t'
            put(h + '飢え%/年', s, 400 * d(x('d'), x('n')))
            for t in ('人', '本', '植'): put(h + f'食<0.6 {t}%', s, 100 * d(x(t + 'l'), x(t + 'n')))
            put(h + '農工の充足', s, d(x('農f'), x('農n'))); put(h + '農工<0.75%', s, 100 * d(x('農l'), x('農n')))
            put(h + '輸入 百万', s, x('imp') / 1e6); put(h + '商人の借り率>2%の国期%', s, 100 * d(x('ch'), x('cn')))
            put(h + '金融へ 百万', s, x('fin') / 1e6); put(h + '配当9割の国期%', s, 100 * d(x('f9'), x('fn')))
            put(h + '荷の払い(絞った国) 百万', s, x('paid') / 1e6); put(h + '税÷荷の払い%', s, 100 * d(x('tax'), x('paid')))
            put(h + '相続税 百万', s, x('est') / 1e6 if EST else float('nan')); put(h + '没収 百万', s, x('conf') / 1e6)
            put(h + '①手取り0以下%', s, 100 * d(x('hl'), x('hn'))); put(h + '②返し残し%', s, 100 * d(x('bb'), x('bc')))
            put(h + '④商人0人の州期%', s, 100 * d(x('r0'), x('rq'))); put(h + '④0人の借り%', s, 100 * d(x('r0d'), x('r0')))
            put(h + '⑤商人の元手÷国の平均', s, d(x('k'), x('kn'))); put(h + '⑤他層の借り%', s, 100 * d(x('do'), x('da')))
        for y in (1850, 1900): put(f'{g}\t{y}\t商人比%', s, 100 * d(tot[g, y, 'm'], tot[g, y, 'all']))
print('国の組\t年\t量\t平均\t標準偏差\t最小の変化\t' + '\t'.join(f's{s}' for s in SEEDS))
for name, v in OUT.items():
    x = [v[s] for s in SEEDS]; n = len(x); m = sum(x) / n; sd = math.sqrt(sum((i - m) ** 2 for i in x) / (n - 1)) if n > 1 else float('nan')
    # 10 種どうし・両側 5%・力 80% の近似（statkit と同じ考え：(1.96+0.84)×√(2/n)×標準偏差。種の数が少ないので t の補い 1.07 倍）
    print(name, f'{m:.6g}', f'{sd:.3g}', f'{2.8 * 1.07 * math.sqrt(2 / n) * sd:.3g}', *(f'{i:.6g}' for i in x), sep='\t')
if '--base' in sys.argv:
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'tools'))
    from statkit import perm_p
    base = {}
    for l in open(sys.argv[sys.argv.index('--base') + 1], encoding='utf-8'):
        v = l.rstrip('\n').split('\t')
        if len(v) > 6 and v[0] in G: base['\t'.join(v[:3])] = [float(i) for i in v[6:]]
    arm = {k: [v[s] for s in SEEDS] for k, v in OUT.items()}; mean = lambda v: sum(v) / len(v)
    print('\n判定（線は事前登録 [6][7]・比べは追記 2）')
    hit = []
    for g, lim in (('全', 2.83), ('清抜き', 2.48)):
        k = f'{g}\t1851-1913\t飢え%/年'; hit.append(sum(i <= lim for i in arm[k]))
        print(f'当たりの線 {g}：{lim}% 以下の種 {hit[-1]}/{len(arm[k])}（基線 {sum(i <= lim for i in base[k])}/{len(base[k])}・線 8）')
    print('当たりの線の読み：' + ('当たり' if min(hit) >= 8 else '半分だけ当たり' if max(hit) >= 8 else '外れ'))
    for u, w in P:
        v = arm[f'全\t{u}-{w}\t商人の借り率>2%の国期%']; print(f'止める線イ {u}-{w}：最大の種 {max(v):.4g}%（線 0.5%）→ ' + ('止める' if max(v) > .5 else '通る'))
        k = f'全\t{u}-{w}\t輸入 百万'; r = mean(arm[k]) / mean(base[k]) - 1; p, _, how = perm_p(arm[k], base[k], 'two')
        print(f'止める線ウ {u}-{w}：輸入の平均の変化 {100 * r:+.2f}%・並べ替え（{how}）両側 p={p:.4f} → ' + ('止める' if r < -.05 and p < .05 else '通る（5% より減ったが見分けられない＝記録の先頭）' if r < -.05 else '通る'))
    print('止める線エ（国債の不履行の種 8/10 以上）はここでは数えない＝合流が NG と稀な事の表で数える')
    print('\n基線と並べる（平均・両側の並べ替え p。採否の門ではない）\n国の組\t年\t量\t基線\t腕\tp')
    for k in arm:
        if k in base and all(map(math.isfinite, arm[k] + base[k])): print(k, f'{mean(base[k]):.4g}', f'{mean(arm[k]):.4g}', f"{perm_p(arm[k], base[k], 'two')[0]:.4f}", sep='\t')
