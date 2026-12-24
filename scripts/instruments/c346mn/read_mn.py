"""(2237) c346mn 世界の数の読み手（読むだけ・事前登録 measurements/m2237_20261224_prereg_mn.txt の [6][7]）。
使い方：python -I -X utf8 read_mn.py <生のフォルダ> <種の並び 例 1-10> [--base <基線の出力>] > 出力
 --base を渡すと、止4（狙いの量＝外れたら採らない）・止2 止3 止5 止6（世界の数＝外れたら記録の先頭に書いて採る。事前登録の追記 2）・読1〜読3 の判定と、予言の幅の当たり外れを最後に書く（止1 と 読4 は合流の共通の表で読む）。
読む表：clsflow・cearn・marryin・nation・nationgood。量の定義
 商人 y        ：その年の四半期の平均の人数（百万人・clsflow の sizeK）
 飢え <層> 期   ：4×Σ飢えの死÷Σ四半期の人数（年・％・clsflow）。〈全〉＝全ての層・〈ほか〉＝商人のほか
 中流の出 期    ：4×Σ midFallOutK÷Σ人数（商人・年・％）
 食0.6未満 期   ：食の充足（年の平均）が 0.6 未満の商人の人数の割り（％・marryin）
 返残÷荷 期     ：Σ heirDebtAfterSettleSum÷Σ importPaidPerQuarter（cearn・全ての行。商人の居る州だけの値も並べる）
 返残清算 期    ：Σ billBlockedClearings÷(3×行)（％・importPayerKind＝1 の行だけ）
 毎月返残 期    ：1 年の返し残した清算が 12 回で、その年の四半期が全部 importPayerKind＝1 の州の数（1 種 1 年）
 輸入額 期      ：Σ importsPerClearing×3（nation・金建ての帳簿の額・期の和・百万）
 輸入量 年の組  ：Σ crossImportQty×（その年と財の値段＝基線の 10 種の平均・需要の重み・金建て）（nationgood）。--base の時は基線の出力の値段の行を読む
 産出・人口 y   ：Σ realGdpPerYear・Σ populationK（その年の四半期の平均・nation）
〔記録だけ・追記 2〕
 奢侈0 人数 期・奢侈0 層 期：所得が 0 以下で奢侈の倍率が 0 になる人の割り（÷3×人口）と層×月の割り（％・nation の累計の列の四半期ごとの差・国の最初の行は差が取れないので捨てる）
 商人の入り÷出 期：Σ moveInK÷Σ midFallOutK（clsflow）・商人の入り 期：4×Σ moveInK÷Σ人数（年・％）
 商人0の借り 期 ：importPayerKind＝2 で merchantDebt か emptyDebtAfterEstate が 1e-9 を超える州×四半期÷4÷年（1 種 1 年の州の数・cearn）"""
import sys, os, math, collections
from concurrent.futures import ProcessPoolExecutor
B = sys.argv[1].rstrip('/\\') + '/'; _a, _, _b = sys.argv[2].partition('-'); SEEDS = list(range(int(_a), int(_b or _a) + 1))
PER = {'1784-1850': (1784, 1850), '1851-1913': (1851, 1913), '1901-13': (1901, 1913), '1904-13': (1904, 1913), '1914-50': (1914, 1950), '1940-49': (1940, 1949)}
PY = {y: [p for p, (u, w) in PER.items() if u <= y <= w] for y in range(1780, 1960)}
YS = (1850, 1880, 1900, 1913, 1930, 1949); VOL = {'1900': (1900,), '1880+1900+1913': (1880, 1900, 1913), '1930+1949': (1930, 1949)}
CL = ('商人', '工場労働者', '官僚')
def q(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if math.isfinite(v) else 0.0
def rows(t, s, cols, opt=()):   # opt＝無くてもよい列（空の字を返す。(2242) c347lx が奢侈の倍率の列を消した＝新しい木では〈奢侈0〉の行は nan）
    with open(f'{B}{t}_s{s}.tsv', encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); I = [h.index(c) if c in h or c not in opt else -1 for c in cols]
        for l in f:
            v = l.rstrip('\n').split('\t'); yield [v[i] if i >= 0 else '' for i in I]
LX = ('luxuryRatioNonPositiveSizeSum', 'luxuryRatioNonPositivePopMonths', 'luxuryRatioPopMonths')
def one(s):
    z = collections.defaultdict(float); nq = collections.defaultdict(set)
    for t, y, c, sz, d, m, mv in rows('clsflow', s, ('quarter', 'year', 'className', 'sizeK', 'deathsFamineK', 'midFallOutK', 'moveInK')):
        y = int(y); sz, d, m = q(sz), q(d), q(m)
        if y in YS and c == '商人': z['人', y] += sz
        if y in YS: nq[y].add(t)
        for p in PY[y]:
            for k in ('全', *((c,) if c in CL else ()), *(('ほか',) if c != '商人' else ())): z['S', p, k] += sz; z['D', p, k] += d
            if c == '商人': z['M', p] += m; z['I', p] += q(mv)
    by = {}
    for y, n, r, k, db, im, kd, md, ed in rows('cearn', s, ('year', 'nation', 'region', 'billBlockedClearings', 'heirDebtAfterSettleSum', 'importPaidPerQuarter', 'importPayerKind', 'merchantDebt', 'emptyDebtAfterEstate')):
        y = int(y); k, db, im = q(k), q(db), q(im); t = by.setdefault((y, n, r), [0.0, set()]); t[0] += k; t[1].add(kd)
        for p in PY[y]:
            z['hd', p] += db; z['im', p] += im
            if kd == '1': z['hd1', p] += db; z['im1', p] += im; z['bb', p] += k; z['bn', p] += 3
            elif kd == '2' and max(q(md), q(ed)) > 1e-9: z['k2', p] += .25
    for (y, _, _), t in by.items():
        if t[0] >= 11.5 and t[1] == {'1'}:
            for p in PY[y]: z['c12', p] += 1
    for y, c, m, w, ff in rows('marryin', s, ('year', 'class', 'months', 'popSumK', 'foodFillSum')):
        w = q(w)
        if c != '10' or not w > 1e-5: continue
        for p in PY[int(y)]: z['fn', p] += w; z['fl', p] += w * (q(ff) / q(m) < .6)
    was = {}
    for t, y, im, g, pk, ni, *lx in rows('nation', s, ('quarter', 'year', 'importsPerClearing', 'realGdpPerYear', 'populationK', 'nationIndex', 'luxuryRatioNonPositiveSizeSum', 'luxuryRatioNonPositivePopMonths', 'luxuryRatioPopMonths'), LX):
        y = int(y); none = '' in lx; lx = [q(v) for v in lx]; o0 = None if none else was.get(ni); was[ni] = lx
        if o0 and lx[2] >= o0[2]:
            for p in PY[y]: z['l0', p] += lx[0] - o0[0]; z['l1', p] += lx[1] - o0[1]; z['l2', p] += lx[2] - o0[2]; z['lp', p] += 3 * q(pk)
        for p in PY[y]: z['imp', p] += 3 * q(im) / 1e6
        if y in YS: z['gdp', y] += q(g); z['pop', y] += q(pk)
    vol = collections.defaultdict(float); pr = collections.defaultdict(lambda: [0.0, 0.0])
    for y, g, iq, dq, px in rows('nationgood', s, ('year', 'good', 'crossImportQty', 'demandQty', 'priceMeanGold')):
        y = int(y)
        if y in YS: vol[y, g] += q(iq); x = pr[y, g]; x[0] += q(px) * q(dq); x[1] += q(dq)
    d = lambda u, v: u / v if v > 0 else float('nan'); o = {}
    for y in YS:
        k = max(1, len(nq[y])); o[f'商人 {y}'] = z['人', y] / k / 1e3; o[f'産出 {y}'] = z['gdp', y] / k; o[f'人口 {y}'] = z['pop', y] / k / 1e3
    for p in PER:
        for c in ('全', 'ほか', *CL): o[f'飢え {c} {p}'] = 400 * d(z['D', p, c], z['S', p, c])
        o[f'中流の出 {p}'] = 400 * d(z['M', p], z['S', p, '商人']); o[f'食0.6未満 {p}'] = 100 * d(z['fl', p], z['fn', p])
        o[f'返残÷荷 {p}'] = d(z['hd', p], z['im', p]); o[f'返残÷荷（商人の居る州） {p}'] = d(z['hd1', p], z['im1', p])
        o[f'返残清算 {p}'] = 100 * d(z['bb', p], z['bn', p]); o[f'毎月返残 {p}'] = z['c12', p] / (PER[p][1] - PER[p][0] + 1); o[f'輸入額 {p}'] = z['imp', p]
        o[f'奢侈0 人数 {p}'] = 100 * d(z['l0', p], z['lp', p]); o[f'奢侈0 層 {p}'] = 100 * d(z['l1', p], z['l2', p]); o[f'商人の入り÷出 {p}'] = d(z['I', p], z['M', p]); o[f'商人の入り {p}'] = 400 * d(z['I', p], z['S', p, '商人']); o[f'商人0の借り {p}'] = z['k2', p] / (PER[p][1] - PER[p][0] + 1)
    return o, dict(vol), {k: d(*v) for k, v in pr.items()}
mean = lambda v: sum(v) / len(v)
if __name__ == '__main__':
    with ProcessPoolExecutor(min(5, len(SEEDS))) as ex: R = list(ex.map(one, SEEDS))
    base, price = {}, {}
    if '--base' in sys.argv:
        for l in open(sys.argv[sys.argv.index('--base') + 1], encoding='utf-8'):
            v = l.rstrip('\n').split('\t')
            if v[0] == '値段': price[int(v[1]), v[2]] = float(v[3])
            elif len(v) > 4 and v[0] == '量': base[v[1]] = [float(i) for i in v[4:]]
    else:
        for k in sorted({k for _, _, p in R for k in p}):
            v = [p[k] for _, _, p in R if k in p and p[k] == p[k]]
            if v: price[k] = mean(v)
    for o, vol, _ in R:
        for nm, ys in VOL.items(): o[f'輸入量 {nm}'] = sum(v * price.get(k, 0.0) for k, v in vol.items() if k[0] in ys)
        for g in ('茶', 'コーヒー'): o[f'輸入の量 {g} 1880+1900+1913'] = sum(v for k, v in vol.items() if k[1] == g and k[0] in (1880, 1900, 1913))
    arm = {k: [o[k] for o, _, _ in R] for k in R[0][0]}
    print('種別\t量\t平均\t標準偏差\t' + '\t'.join(f's{s}' for s in SEEDS))
    for k, v in arm.items():
        m = mean(v); sd = math.sqrt(sum((i - m) ** 2 for i in v) / (len(v) - 1)) if len(v) > 1 else float('nan')
        print('量', k, f'{m:.6g}', f'{sd:.3g}', *(f'{i:.8g}' for i in v), sep='\t')
    if not base:
        for (y, g), v in price.items(): print('値段', y, g, f'{v:.8g}', sep='\t')
        sys.exit()
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'tools'))
    from statkit import perm_p
    r = lambda k: mean(arm[k]) / mean(base[k]); P = lambda k: perm_p(arm[k], base[k], 'two')[0]
    A = lambda k: mean(arm[k])
    print('\n== 止1〜止6（事前登録 [7] と追記 2：止4＝狙いの量で外れたら採らない・ほか＝世界の数で外れたら記録の先頭に書いて採る・止1 は合流の共通の表）')
    def say(nm, hit, txt): print(f"{nm}：{txt} → {('★採らない（狙いの量）' if nm == '止4' else '★記録の先頭（世界の数）') if hit else '通る'}")
    for p in ('1851-1913', '1914-50'): k = f'輸入額 {p}'; say(f'止2 {p}', r(k) < .95 and P(k) < .05, f'輸入の額 {r(k):.3f} 倍・p={P(k):.4f}（0.95 倍未満かつ p<0.05）')
    k = '飢え 全 1851-1913'; say('止3', r(k) > 1 and P(k) < .05, f'全ての層の飢えの死 {A(k):.4f}%（基線 {mean(base[k]):.4f}）・p={P(k):.4f}')
    u, w = A('返残÷荷 1940-49'), A('返残÷荷 1904-13'); say('止4', u > 1.5 * w, f'返し残し÷荷 1940〜49 年 {u:.3f}・1904〜13 年 {w:.3f}＝{u / w:.2f} 倍（線 1.5）')
    u = A('商人 1949') / A('商人 1913'); say('止5', not .5 <= u <= 1.5, f'商人 1949 年÷1913 年 {u:.2f}（0.5〜1.5）')
    for y in (1850, 1900, 1949): k = f'産出 {y}'; say(f'止6 {y}', r(k) < .95 and P(k) < .05, f'実質の産出 {r(k):.3f} 倍・p={P(k):.4f}')
    print('\n== 止めて読む線（読んで訳を書いてから採る）')
    def see(nm, hit, txt): print(f"{nm}：{txt} → {'★読む' if hit else '通る'}")
    for p in ('1901-13', '1914-50'):
        for c in ('全', '工場労働者', '官僚'): k = f'飢え {c} {p}'; see(f'読1 {c} {p}', r(k) > 1.15 and P(k) < .05, f'{A(k):.4f}%・{r(k):.3f} 倍・p={P(k):.4f}')
    k = '輸入量 1880+1900+1913'; see('読2 前', r(k) < .86, f'{r(k):.3f} 倍・p={P(k):.4f}（線 0.86）'); k = '輸入量 1930+1949'; see('読2 後', r(k) < .90 and P(k) < .05, f'{r(k):.3f} 倍・p={P(k):.4f}（線 0.90 かつ p<0.05）')
    see('読3 出', A('中流の出 1851-1913') < .3, f"商人の中流の出 年 {A('中流の出 1851-1913'):.3f}%（線 0.3）"); see('読3 人数', A('商人 1880') > 14.5, f"1880 年の商人 {A('商人 1880'):.2f} 百万人（線 14.5）")
    print('\n== 予言の幅（世界の数・外れは記録の先頭）')
    PRE = [('商人 1850', 15.5, 19.5), ('商人 1880', 9.5, 14.5), ('商人 1913', 8, 13), ('商人 1949', 7, 13), ('飢え 商人 1851-1913', .4, 1.2), ('中流の出 1851-1913', 1.0, 1.8), ('食0.6未満 1851-1913', 1, 4),
           ('飢え 全 1851-1913', .150, .175), ('飢え 全 1901-13', .155, .185), ('飢え 全 1914-50', .155, .20), ('飢え ほか 1851-1913', .142, .172), ('飢え ほか 1901-13', .152, .182), ('飢え ほか 1914-50', .158, .188),
           ('飢え 工場労働者 1901-13', .36, .49), ('飢え 官僚 1901-13', 1.15, 1.65), ('返残÷荷 1851-1913', .18, .33), ('返残÷荷 1914-50', .18, .36), ('返残清算 1851-1913', 24, 35), ('毎月返残 1851-1913', 30, 55)]
    REL = [('輸入額 1851-1913', .93, 1.08), ('輸入額 1914-50', .90, 1.10), ('輸入量 1880+1900+1913', .86, 1.00)] + [(f'産出 {y}', .95, 1.05) for y in (1850, 1900, 1949)] + [(f'人口 {y}', .99, 1.01) for y in (1850, 1900, 1949)]
    for L, f, u in ((PRE, A, ''), (REL, r, ' 倍')):
        for k, lo, hi in L: print(f"{k}\t{f(k):.4g}{u}\t{lo}〜{hi}\t{'○' if lo <= f(k) <= hi else '×'}\t基線 {mean(base[k]):.4g}\tp={P(k):.4f}")
    print('\n== 基線と並べる（全ての量・平均・比・両側の並べ替え）')
    for k in arm:
        if k in base and all(map(math.isfinite, arm[k] + base[k])): print(k, f'{mean(base[k]):.5g}', f'{A(k):.5g}', f'{r(k):.3f}' if mean(base[k]) else 'nan', f'{P(k):.4f}', sep='\t')
