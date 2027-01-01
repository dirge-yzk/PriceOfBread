"""(2242) c347lx 世界の数と狙いの量の読み手（読むだけ・事前登録 measurements/m2242_20261224_prereg_lx.txt の [6][7]）。
使い方：python -I -X utf8 read_lx.py <生のフォルダ> <種の並び 例 1-10> [--base <基線の出力>] > 出力
 --base を渡すと、止2（狙いの量＝外れたら採らない）・止3 止4（世界の数＝外れたら記録の先頭）・読0〜読5 と予言の幅を判定する。渡さなければ量と〈値段〉の行だけを出す。
読む表：nation・nationgood・clsflow・cearn・mintcap・class・lux（lux は新しい木だけ）・marryin（種 1 の使用人の州の表だけ）。
量の定義
 産出 y：Σ realGdpPerYear（四半期の平均）｜日用の産出 y・贅沢の産出 y：Σ producedQty×その年と財の値段（基線の 10 種の平均・需要の重み・金建て）
 贅沢の注文 y：Σ demandQty×priceMeanGold（贅沢の財・その腕の値段）｜家事奉仕の注文 y 同じ｜家事奉仕の値段 y：需要の重みの平均（金建て）
 使用人・商人 y：その年の四半期の平均の人数（百万人）｜飢え <層> 期：4×Σ飢えの死÷Σ四半期の人数（年・％）
 輸入額 期：Σ importsPerClearing×3（金建て・百万）｜返残÷荷 期：Σ heirDebtAfterSettleSum÷Σ importPaidPerQuarter
 兌換停止 回・国：mintcap_s の onGold が 1→0 で、その四半期の貨幣の法が 0 でない回数と、起きた国の数（1913 年まで・1949 年まで）
 狙い <層> 期（止2・9 か国×年の中央）：左−右−切れた額。左＝(手取り−税−払い−港の払い)÷手取り〔払いは class_s＝割り当てと別の口〕・右＝((注文−払った贅沢)−切った負の額＋建てたいが切られた額＋船の代金と乗組の見込み shipDue)÷手取り・切れた額＝luxCutByCash÷手取り
 届いた割合 <層> 期＝払った贅沢÷注文
 内訳（追記 2）：狙いの量は、式を開くと〈見込み−実の払い〉だけ（手取りと税は左右で消える＝税の誤りは見えない）。必需＝needPaid−needActual・建設＝construction−(払い−needActual−luxPaid)・港＝port−portPaid・買う物なし＝allotNoGood（どれも÷手取り・和が狙いの量）
 船（線 fx/shiplux）：割り当ては船の見込みも引くが、船の払いは class_s の払いに入らない（貯蓄だけが減る）＝右へ足し戻す。列の無い古い生は 0。見込みと実の払いの差は、ここでは見えない（fxshiplux/read_w1.py が見る）
 税の差 <層> 期＝(tax−taxTaken)÷手取り の絶対値の中央・税の比＝Σtax÷ΣtaxTaken（taxTaken は徴税の環が実際に取った額）
 船の国：スペイン・ポルトガル・ネーデルラントの商人の 貯蓄÷月の手取り（class_s の年の断面の中央）と、国の借り÷四半期の荷の払い（cearn_s・商人の借りの和÷払いの和・M だけ）"""
import sys, os, math, collections
from concurrent.futures import ProcessPoolExecutor
B = sys.argv[1].rstrip('/\\') + '/'; _a, _, _b = sys.argv[2].partition('-'); SEEDS = list(range(int(_a), int(_b or _a) + 1))
P3 = {'1784-1823': (1784, 1823), '1824-50': (1824, 1850), '1851-1913': (1851, 1913), '1914-49': (1914, 1949)}
PI = {'1784-1850': (1784, 1850), '1851-1913': (1851, 1913)}
P5 = {'1784-92': (1784, 1792), '1796-1820': (1796, 1820), '1824-40': (1824, 1840), '1844-80': (1844, 1880), '1884-1914': (1884, 1914)}
at = lambda P, y: [k for k, (u, w) in P.items() if u <= y <= w]
YS = (1784, 1790, 1800, 1830, 1850, 1880, 1913, 1949); YG = (1790, 1800, 1830, 1850, 1880, 1913)   # nationgood は 10 年ごとと 1913 年だけ
AIM = ('貴族', '資本家', '商人'); SHIP = ('スペイン', 'ポルトガル', 'ネーデルラント'); PART = ('必需', '建設', '港', '買う物なし')
def q(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if math.isfinite(v) else 0.0
def rows(t, s, cols):
    with open(f'{B}{t}_s{s}.tsv', encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); I = [-1 if c == 'shipDue' and c not in h else h.index(c) for c in cols]   # shipDue の無い古い生は 0
        for l in f:
            v = l.rstrip('\n').split('\t'); yield ['0' if i < 0 else v[i] for i in I]
d = lambda u, v: u / v if v > 0 else float('nan')
def med(v):
    v = sorted(v); n = len(v); return float('nan') if not n else (v[n // 2] if n % 2 else (v[n // 2 - 1] + v[n // 2]) / 2)
def one(s):
    z = collections.defaultdict(float); nq = collections.defaultdict(set); o = {}
    for t, y, c, sz, dk in rows('clsflow', s, ('quarter', 'year', 'className', 'sizeK', 'deathsFamineK')):
        y = int(y); sz, dk = q(sz), q(dk)
        if y in YS: nq[y].add(t); z['人', y, c] += sz
        for p in at(P3, y):
            for k in ('全', '使用人' if c == '使用人' else '使用人のほか'): z['S', p, k] += sz; z['D', p, k] += dk
    for t, y, im, g, pk in rows('nation', s, ('quarter', 'year', 'importsPerClearing', 'realGdpPerYear', 'populationK')):
        y = int(y)
        for p in at(PI, y): z['imp', p] += 3 * q(im) / 1e6
        if y in YS: z['gdp', y] += q(g); z['pop', y] += q(pk)
    if os.path.exists(f'{B}cearn_s{s}.tsv'):   # S11 の表の組には無い
     for y, n, db, im, md in rows('cearn', s, ('year', 'nation', 'heirDebtAfterSettleSum', 'importPaidPerQuarter', 'merchantDebt')):
        if 1884 <= int(y) <= 1914: z['hd'] += q(db); z['im'] += q(im)
        if n in SHIP:
            for p in at(PI, int(y)): z['md', n, p] += q(md); z['mi', n, p] += q(im)
    sv = collections.defaultdict(list); paid = collections.defaultdict(float)
    for y, n, c, sa, er, pp in rows('class', s, ('year', 'nation', 'className', 'savingsStock', 'earnedPerMonth', 'paidPerMonth')):
        paid[y, n, c] += 3 * q(pp)
        if c == '商人' and n in SHIP and q(er) > 0:
            for p in at(PI, int(y)): sv[n, p].append(q(sa) / q(er))
    for n in SHIP:
        for p in PI: o[f'船の国 貯蓄÷手取り {n} {p}'] = med(sv[n, p]); o[f'船の国 借り÷荷 {n} {p}'] = d(z['md', n, p], z['mi', n, p])
    qty, pr = {}, collections.defaultdict(lambda: [0.0, 0.0])
    for y, g, tier, mk, dq, px in rows('nationgood', s, ('year', 'good', 'tier', 'producedQty', 'demandQty', 'priceMeanGold')):
        y = int(y)
        if y not in YG: continue
        mk, dq, px = q(mk), q(dq), q(px); x = pr[y, g]; x[0] += px * dq; x[1] += dq
        if tier in ('Daily', 'Luxury'): qty[y, g, tier] = qty.get((y, g, tier), 0.0) + mk
        if tier == 'Luxury': z['lo', y] += dq * px
        if g == '家事奉仕': z['so', y] += dq * px; z['sq', y] += dq
    gp, stop = {}, []
    for y, t, n, law, onGold in rows('mintcap', s, ('year', 'q', 'nation', 'law', 'onGold')):
        if gp.get(n) == '1' and onGold == '0' and law != '0': stop.append((int(y), n))
        gp[n] = onGold
    for y in YS:
        k = max(1, len(nq[y])); o[f'産出 {y}'] = z['gdp', y] / k; o[f'人口 {y}'] = z['pop', y] / k / 1e3
        for c in ('使用人', '商人'): o[f'{c} {y}'] = z['人', y, c] / k / 1e3
        if y in YG: o[f'贅沢の注文 {y}'] = z['lo', y]; o[f'家事奉仕の注文 {y}'] = z['so', y]; o[f'家事奉仕の値段 {y}'] = d(z['so', y], z['sq', y])
    for p in P3:
        for c in ('全', '使用人', '使用人のほか'): o[f'飢え {c} {p}'] = 400 * d(z['D', p, c], z['S', p, c])
    for p in PI: o[f'輸入額 {p}'] = z['imp', p]
    o['返残÷荷 1884-1914'] = d(z['hd'], z['im'])
    for Y in (1913, 1949): w = [n for y, n in stop if y <= Y]; o[f'兌換停止 回 {Y}まで'] = len(w); o[f'兌換停止 国 {Y}まで'] = len(set(w))
    bad = []; mt = {}
    if os.path.exists(f'{B}lux_s{s}.tsv'):
        C = ('earned', 'tax', 'portPaid', 'luxOrdered', 'luxPaid', 'cutNegative', 'conGap', 'luxCutByCash', 'allot', 'luxWanted', 'allotNoGood', 'popDupMonths', 'wantGapMonths', 'nonFiniteMonths', 'popMonths', 'port', 'needPaid', 'construction', 'needActual', 'taxTaken', 'shipDue')
        L = collections.defaultdict(lambda: [0.0] * len(C))
        for y, n, c, *v in rows('lux', s, ('year', 'nation', 'className', *C)):
            x = L[y, n, c]
            for i, a in enumerate(v): x[i] += q(a)
        H = collections.defaultdict(list); D = collections.defaultdict(list); NM = collections.defaultdict(list); G = collections.defaultdict(list)
        for (y, n, c), v in L.items():
            g = dict(zip(C, v))
            for k in ('popDupMonths', 'wantGapMonths', 'nonFiniteMonths', 'popMonths'): mt[k] = mt.get(k, 0.0) + g[k]
            if c not in AIM or not g['earned'] > 0 or (y, n, c) not in paid: continue
            e = g['earned']; cut = g['luxCutByCash'] / e; lr = (e - g['tax'] - paid[y, n, c] - g['portPaid'] - (g['luxOrdered'] - g['luxPaid'] - g['cutNegative'] + g['conGap'] + g['shipDue'])) / e
            pt = ((g['needPaid'] - g['needActual']) / e, (g['construction'] - (paid[y, n, c] - g['needActual'] - g['luxPaid'])) / e, (g['port'] - g['portPaid']) / e, g['allotNoGood'] / e)
            for p in at(P5, int(y)): H[c, p].append((lr - cut, lr, cut)); G[c, p].append((g['luxPaid'], g['luxOrdered'])); D[c, p].append((*pt, (g['tax'] - g['taxTaken']) / e, g['tax'], g['taxTaken'])); NM[c, p, n].append(lr - cut)
        for c in AIM:
            for p in P5:
                v = H[c, p]; o[f'狙い {c} {p}'] = med([a for a, _, _ in v]); o[f'左−右 {c} {p}'] = med([a for _, a, _ in v]); o[f'切れた額 {c} {p}'] = med([a for _, _, a in v])
                o[f'届いた割合 {c} {p}'] = med([a / b for a, b in G[c, p] if b > 0])
                w = D[c, p]; over = [(a, x) for (a, _, _), x in zip(v, w) if not abs(a) <= .02]
                for i, k in enumerate(PART): o[f'内訳 {k} {c} {p}'] = med([x[i] for x in w]); o[f'外れの主 {k} {c} {p}'] = sum(1 for _, x in over if max(range(4), key=lambda j: abs(x[j])) == i)
                o[f'内訳の和の合わなさ {c} {p}'] = max([abs(a - sum(x[:4])) for (a, _, _), x in zip(v, w)], default=float('nan')); o[f'外れた国×年 {c} {p}'] = len(over); o[f'国×年 {c} {p}'] = len(v)
                o[f'税の差 {c} {p}'] = med([abs(x[4]) for x in w]); o[f'税の比 {c} {p}'] = d(sum(x[5] for x in w), sum(x[6] for x in w))
                for n in sorted({k[2] for k in NM if k[:2] == (c, p)}): o[f'国ごと {c} {p} {n}'] = med(NM[c, p, n])
    return o, qty, {k: d(*v) for k, v in pr.items()}, stop, mt
mean = lambda v: sum(v) / len(v) if v else float('nan')
def servants(s):   # 種 1 の使用人の州の表（marryin_s）：期ごとに、稼ぎ÷国の使用人の平均の 5・50・95% 点（人の重み）と、食の届き 0.6 未満の人の割り
    acc = collections.defaultdict(list); tot = collections.defaultdict(lambda: [0.0, 0.0])
    for y, n, r, c, m, w, e, ff in rows('marryin', s, ('year', 'nation', 'province', 'class', 'months', 'popSumK', 'earnedSum', 'foodFillSum')):
        if CLS.get(c) != '使用人' or not q(w) > 1e-5: continue
        for p in at(P3, int(y)): acc[p].append((n, y, q(e), q(w), q(ff) / max(1.0, q(m))))
        t = tot[n, y]; t[0] += q(e); t[1] += q(w)
    for p, v in acc.items():
        x = sorted((d(e / w, d(*tot[n, y])), w, f) for n, y, e, w, f in v if tot[n, y][0] > 0); W = sum(w for _, w, _ in x); out = []; c = 0.0; k = 0
        for r, w, _ in x:
            c += w
            while k < 3 and c >= (.05, .5, .95)[k] * W: out.append(r); k += 1
        print(f"  {p}：州の稼ぎ÷国の平均 5・50・95% 点 {'・'.join(f'{a:.2f}' for a in out)}・食の届き 0.6 未満の人 {100 * d(sum(w for _, w, f in x if f < .6), W):.1f}%・州×年 {len(x)}")
CLS = {}
if __name__ == '__main__':
    with ProcessPoolExecutor(min(5, len(SEEDS))) as ex: R = list(ex.map(one, SEEDS))
    base, price = {}, {}
    BF = sys.argv[sys.argv.index('--base') + 1] if '--base' in sys.argv else None
    if BF:
        for l in open(BF, encoding='utf-8'):
            v = l.rstrip('\n').split('\t')
            if v[0] == '値段': price[int(v[1]), v[2]] = float(v[3])
            elif len(v) > 4 and v[0] == '量': base[v[1]] = [float(i) for i in v[4:]]
    else:
        for k in sorted({k for r in R for k in r[2]}):
            v = [r[2][k] for r in R if k in r[2] and r[2][k] == r[2][k]]
            if v: price[k] = mean(v)
    for o, qty, *_ in R:
        for y in YG:
            for nm, t in (('日用', 'Daily'), ('贅沢', 'Luxury')): o[f'{nm}の産出 {y}'] = sum(v * price.get(k[:2], 0.0) for k, v in qty.items() if k[0] == y and k[2] == t)
    arm = {k: [r[0].get(k, float('nan')) for r in R] for k in R[0][0]}
    print('種別\t量\t平均\t標準偏差\t' + '\t'.join(f's{s}' for s in SEEDS))
    for k, v in arm.items():
        m = mean(v); sd = math.sqrt(sum((i - m) ** 2 for i in v) / (len(v) - 1)) if len(v) > 1 else float('nan')
        print('量', k, f'{m:.6g}', f'{sd:.3g}', *(f'{i:.8g}' for i in v), sep='\t')
    for s, r in zip(SEEDS, R):
        print('停止', s, ' '.join(f'{y}{n}' for y, n in r[3]) or 'なし', sep='\t')
    if not BF:
        for (y, g), v in price.items(): print('値段', y, g, f'{v:.8g}', sep='\t')
        sys.exit()
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'tools'))
    from statkit import perm_p
    A = lambda k: mean(arm.get(k, [])); Z = lambda k: mean(base[k]); r = lambda k: A(k) / Z(k); P = lambda k: perm_p(arm[k], base[k], 'two')[0]
    def width(k):   # 基線の種を引き直した時の、10 種の平均どうしの差の幅（両側 5%・平均に対する割合）
        v = base[k]; m = mean(v); n = len(v); sd = math.sqrt(sum((i - m) ** 2 for i in v) / (n - 1)); return 2.101 * sd * math.sqrt(2 / n) / m
    print('\n== 止2（狙いの量・外れたら採らない）：左−右−切れた額 の中央が ±0.02 の内（÷手取り・9 か国×種×年）')
    if not any(k.startswith('狙い') for k in arm): print('止2：★表 lux_s が無い＝落ちる（採らない）')
    else:
        for c in AIM:
            for p in P5:
                v = A(f'狙い {c} {p}'); print(f"止2 {c} {p}：{v:+.4f}（左−右 {A(f'左−右 {c} {p}'):+.4f}・切れた額 {A(f'切れた額 {c} {p}'):.4f}・届いた割合 {A(f'届いた割合 {c} {p}'):.3f}・種ごとの最小と最大 {min(arm[f'狙い {c} {p}']):+.4f} {max(arm[f'狙い {c} {p}']):+.4f}）→ {'通る' if abs(v) <= .02 else '★採らない'}")
        for k in ('wantGapMonths', 'popDupMonths', 'nonFiniteMonths'):
            v = [x[4].get(k, 0.0) for x in R]; print(f"止2 {k}：{sum(v):.0f}（種ごとの最大 {max(v):.0f}・見た層×月 {sum(x[4].get('popMonths', 0.0) for x in R):.0f}）→ {'通る' if sum(v) == 0 else '★採らない'}")
    if any(k.startswith('狙い') for k in arm):
        print('\n== 止2 の内訳（読むだけ・判定は変えない）：見込み−実の払い÷手取り の中央〔必需・建設・港・買う物なし〕／外れた国×年と、その一番大きい項／内訳の和の合わなさ')
        for c in AIM:
            for p in P5:
                S = lambda k: sum(arm[f'{k} {c} {p}']); print(f"内訳 {c} {p}：" + '・'.join(f"{k} {A(f'内訳 {k} {c} {p}'):+.4f}" for k in PART) + f"／外れ {S('外れた国×年'):.0f}/{S('国×年'):.0f}（" + '・'.join(f"{k} {S(f'外れの主 {k}'):.0f}" for k in PART) + f"）／{max(arm[f'内訳の和の合わなさ {c} {p}']):.1e}")
        for p in P5: print(f'商人の国ごと {p}：' + '・'.join(f"{k.split()[3]} {A(k):+.3f}" for k in arm if k.startswith(f'国ごと 商人 {p} ')))
    print('\n== 止3・止4（世界の数・外れたら記録の先頭）。〈幅〉＝基線の種を引き直した時の平均の差（両側 5%）')
    for nm in ('産出', '日用の産出'):
        for y in (1790, 1800, 1850): k = f'{nm} {y}'; print(f"止3 {k}：{r(k):.3f} 倍（線 0.9・幅 ±{width(k):.3f}・p={P(k):.4f}）→ {'★記録の先頭' if r(k) < .9 else '通る'}")
    for p in list(P3)[:3]: k = f'飢え 全 {p}'; print(f"止4 {p}：{A(k):.4f}%（基線 {Z(k):.4f}・{r(k):.3f} 倍・幅 ±{width(k):.3f}・p={P(k):.4f}）→ {'★記録の先頭' if r(k) > 1 and P(k) < .05 else '通る'}")
    print('\n== 止めて読む線（訳を書いてから採る）')
    see = lambda nm, ok, txt: print(f"{nm}：{txt} → {'通る' if ok else '★読む'}")   # 条件は〈通る〉の側＝値が無い（nan）時は〈読む〉
    see('読0 値段', r('家事奉仕の値段 1800') >= 2, f"1800 年の家事奉仕の値段 {r('家事奉仕の値段 1800'):.2f} 倍（線 2）")
    see('読1 1824-50', A('飢え 使用人 1824-50') <= 1.4, f"使用人の飢え {A('飢え 使用人 1824-50'):.3f}%（線 1.4）"); see('読1 1851-1913', A('飢え 使用人 1851-1913') <= .85, f"{A('飢え 使用人 1851-1913'):.3f}%（線 0.85）")
    for y in (1850, 1913): see(f'読2 {y}', r(f'使用人 {y}') >= .5, f"使用人 {r(f'使用人 {y}'):.3f} 倍（線 0.5）")
    see('読3', sum(arm['兌換停止 国 1913まで']) <= 30, f"1913 年までに兌換停止が起きた国×種 {sum(arm['兌換停止 国 1913まで']):.0f}（線 30・回 {sum(arm['兌換停止 回 1913まで']):.0f}・基線 {sum(base['兌換停止 国 1913まで']):.0f} と {sum(base['兌換停止 回 1913まで']):.0f}。引き金は成績表の〈うちカバー率割れ〉の行）")
    see('読4', A('返残÷荷 1884-1914') <= .38, f"返し残しの和÷荷 {A('返残÷荷 1884-1914'):.3f}（線 0.38・基線 {Z('返残÷荷 1884-1914'):.3f}）")
    if any(k.startswith('届いた割合') for k in arm):
        for p, u in zip(P5, (.46, .62, .75, .77, .74)): see(f'読5 {p}', A(f'届いた割合 貴族 {p}') >= u - .1, f"貴族の届いた割合 {A(f'届いた割合 貴族 {p}'):.2f}（腕 {u}・線 −0.1）・資本家 {A(f'届いた割合 資本家 {p}'):.2f}・商人 {A(f'届いた割合 商人 {p}'):.2f}")
        for c in AIM:
            for p in P5: see(f'読6 {c} {p}', A(f'税の差 {c} {p}') <= .02 and abs(A(f'税の比 {c} {p}') - 1) <= .1, f"引いた税と先月に取られた税：差の中央 {A(f'税の差 {c} {p}'):.4f}（÷手取り・線 0.02）・和の比 {A(f'税の比 {c} {p}'):.3f}（線 1±0.1）")
    print('\n== 船と線路の代金を引いていない国の商人（読むだけ・追記 2 の (d)）')
    for n in SHIP:
        for p in PI:
            for k in ('貯蓄÷手取り', '借り÷荷'): x = f'船の国 {k} {n} {p}'; print(f"{x}：{A(x):.3f}（基線 {mean(base.get(x, [])):.3f}）")
    print('\n== 予言の幅（世界の数・外れは記録の先頭）')
    for l in open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'pred_lx.tsv'), encoding='utf-8'):
        if l[0] == '#': continue
        k, kind, lo, mid, hi = l.rstrip('\n').split('\t')[:5]; v = r(k) if kind == '倍' else sum(arm[k]) if kind == '計' else A(k); print(f"{k}\t{kind}\t{v:.4g}\t予言 {mid}（{lo}〜{hi}）\t基線 {(sum(base[k]) if kind == '計' else Z(k)):.4g}\t幅 ±{width(k) if Z(k) else float('nan'):.3f}\t{'○' if float(lo) <= v <= float(hi) else '×'}")
    if 1 in SEEDS:
        for c, n in {(a, b) for a, b in rows('class', 1, ('classId', 'className'))}: CLS[c] = n
        print('\n== 種 1 の使用人の州の表（読1・幅の内でも必ず読む）'); servants(1)
