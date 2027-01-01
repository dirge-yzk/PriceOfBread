# fx/waterprice の線の読み手（登録 measurements/fx_waterprice_20270102_prereg.txt の [4] と [5]。線は走る前に固定）。読むだけ
#   畳む：python -I -X utf8 fx_waterprice_20270102_read.py fold <生の置き場> <種の始め> <種の終わり> <出力.json>   1 種 4〜8 秒・2 本ずつ同時
#   土台：python -I -X utf8 fx_waterprice_20270102_read.py base <土台.json[,土台2.json]>                     登録の土台の数と並べる。終了：0＝合う・1＝違う・2＝読めない
#   判じ：python -I -X utf8 fx_waterprice_20270102_read.py read <土台.json[,…]> <丙.json[,…]> <丁′.json[,…]>   終了：0＝採る形が在る・3＝どちらも採らない・4＝採る前に止めて読む線を読む・2＝読めない
# 読む表＝sellr_s・prodcap_s・cearn_s・region_s・fiscal_s・epi_s・popyear_s・nationgood_s
import collections as C, json, math, os, statistics as st, sys
from concurrent.futures import ProcessPoolExecutor
YR = (1820, 1830, 1850, 1880, 1900); SEEDS = 20
N9 = ('イギリス', 'フランス', 'ロシア', 'プロイセン', 'オーストリア', 'アメリカ', '日本', '清', 'オスマン')
W, CEM, TECH = '上下水道', 'セメント', '高度労働力'; MATS = (CEM, '鋼', '労働力', TECH, '鉄'); BULK = ('建造物', '住居', CEM)
def num(x):
    try: return float(x)
    except ValueError: return math.nan
def rows(p, cols, keep=None):
    """見出しの名で列を取る（番号で取らない）。無い列は KeyError で止める。keep＝行に在るはずの字（速さのため）"""
    with open(p, 'rb', buffering=1 << 22) as f:
        h = f.readline().decode('utf-8-sig').rstrip('\r\n').split('\t'); miss = [c for c in cols if c not in h]
        if miss: raise KeyError(f'{p} に列が無い：{miss}')
        i = [h.index(c) for c in cols]; m = max(i) + 1; ks = [k.encode() for k in keep] if keep else None
        for l in f:
            if ks and not any(k in l for k in ks): continue
            v = l.decode('utf-8').rstrip('\r\n').split('\t', m); yield [v[k] for k in i]
def seed(a):
    D, s = a; X = C.defaultdict(float); p = lambda t: f'{D}/{t}_s{s}.tsv'
    S = {}; qs = {}
    for y, q, r, n, g, D_, im, M, S_, P, I in rows(p('sellr'), ('year', 'q', 'region', 'ownerNation', 'good', 'lastDemand', 'prevImportAll', 'lastProduced', 'stock', 'price', 'inputPricePerUnit'), [f'\t{g}\t' for g in (W, *MATS, *BULK)]):
        y = int(y)
        if y not in YR: continue
        S[int(q), r, g] = (n, num(D_), num(im), num(M), num(S_), num(P), num(I)); qs[int(q)] = y
        if g == '鋼': X[f'鋼作|{y}'] += num(M); X[f'鋼注|{y}'] += num(D_)
        if g in BULK: X[f's{g}|{y}'] += num(M)
    cap = {}
    for q, r, g, c, fl, pf in rows(p('prodcap'), ('q', 'region', 'good', 'capacity', 'lastInputFill', 'profitFactor'), [f'\t{W}\t']):
        if g == W and int(q) in qs: cap[int(q), r] = (num(c), num(fl), num(pf))
    need = {}
    for q, n, r, t, pop, ru in rows(p('region'), ('quarter', 'nation', 'region', 'tier', 'populationK', 'ruralPopulationK')):
        if int(q) in qs: need[int(q), r] = (n, t, .04 * (num(pop) - num(ru)))
    cp = {}
    for q, r, c in rows(p('cearn'), ('quarter', 'region', 'costPriceLevel')):
        if int(q) in qs: cp[int(q), r] = num(c)
    rev = {}; F = {}; last = {}
    for m, n, y, w, rv, pay, dc in rows(p('fiscal'), ('monthIndex', 'nation', 'year', 'claimInfraPerMonth', 'revenueBasePerMonth', 'payRateShare', 'defaultCount')):
        m = int(m); y = int(y); pay = num(pay); z = F.setdefault((n, y), [0, 0., 0., 0.]); z[0] += 1; z[1] += num(w); z[2] += num(rv); z[3] += pay if pay == pay else 1.; last[n, y] = num(dc)
        if m % 3 == 0 and m // 3 - 2 in qs: rev[m // 3 - 2, n] = num(rv)   # 断面の 3 か月後の月＝登録の土台の数え方（fix2_waterprice/cmp3.py）のまま
    paid = C.defaultdict(float)
    for (q, r, g), (_, O, im, M, S_, P, I) in S.items():
        if g != W or (q, r) not in need or (q, r) not in cp: continue
        n, t, nd = need[q, r]; y = qs[q]
        if not nd > 0: continue
        mt = {k: S.get((q, r, k)) for k in MATS}
        if None in mt.values(): X[f'欠材|{y}'] += nd; continue
        got = O if S_ > 1e-6 else min(O, M); fl, pf = cap.get((q, r), (0, math.nan, math.nan))[1:]; cem, tec = mt[CEM], mt[TECH]; own = .06 * cp[q, r]
        X[f'必|{y}'] += nd; X[f'水注|{y}'] += O; X[f'届|{y}'] += got; X[f'払|{y}'] += got * P; X[f'費|{y}'] += got * (own + I); paid[n, q] += got * P
        if pf <= 0: X[f'採0欠|{y}'] += O - got
        plan = got / fl if fl > 1e-9 else cem[1] / .4
        for tag in ('',) + (('植',) if t != 'Core' else ()):
            X[f'{tag}技得|{y}'] += max(0, tec[1] - .2 * plan) * min(1, tec[3] / max(1e-12, tec[1])); X[f'{tag}技注|{y}'] += tec[1] - .2 * plan
        X[f'取技|{y}'] += .2 * plan; X[f'技作|{y}'] += tec[3]
        X[f'セ値|{y}'] += cem[1] * cem[5]; X[f'セ費|{y}'] += cem[1] * (own + cem[6]); X[f'セ作|{y}'] += cem[3]
    for (n, q), v in paid.items():
        if n in N9 and rev.get((q, n), 0) > 0: X[f'払歳|{n}|{qs[q]}'] = v / rev[q, n]
    for y in (1820, 1830, 1850, 1900):
        v = [F[n, y][1] / F[n, y][2] for n in N9 if (n, y) in F and F[n, y][2] > 0]; X[f'請歳|{y}'] = max(v) if v else math.nan
    for a, b in ((1784, 1849), (1850, 1899)):
        k = [(n, y) for n, y in F if a <= y <= b]; X[f'払える<1|{a}'] = sum(F[z][3] / F[z][0] < .999 for z in k) / max(1, len(k))
        X['不履行'] += sum(max(0, last[n, y] - last.get((n, y - 1), last[n, y])) for n, y in k)
    for y, d in rows(p('epi'), ('year', 'deadK')):
        if 1784 <= int(y) <= 1849: X['疫病'] += num(d)
    for y, pop, d in rows(p('popyear'), ('year', 'populationK', 'deathsFamineK')):
        y = int(y); d = num(d); X['飢え早'] += d * (1784 <= y <= 1849); X['飢え30'] += d * (1830 <= y <= 1849); X['飢え50'] += d * (1850 <= y <= 1899)
        if y in (1849, 1899, 1949): X[f'人口|{y}'] += num(pop)
    for y, g, m in rows(p('nationgood'), ('year', 'good', 'producedQty'), [f'\t{g}\t' for g in BULK]):
        if int(y) in YR and g in BULK: X[f'n{g}|{y}'] += num(m)
    X['行'] = len(S); X['終わりの年'] = max(y for _, y in F)
    return str(s), dict(X)
def fold(D, a, b, out):
    with ProcessPoolExecutor(2) as e: O = dict(e.map(seed, [(D, s) for s in range(a, b + 1)]))
    json.dump(O, open(out, 'w', encoding='utf-8', newline='\n'), ensure_ascii=False); print('畳んだ種', *O)
def load(ps):
    O = {}
    for p in ps.split(','): O.update(json.load(open(p, encoding='utf-8')))
    if sorted(map(int, O)) != list(range(1, SEEDS + 1)): print(f'読めない：{ps} の種 {sorted(map(int, O))}（1〜{SEEDS} が要る）'); sys.exit(2)
    if any(x['終わりの年'] < 1949 for x in O.values()): print(f'読めない：{ps} に 1949 年まで届かない種'); sys.exit(2)
    return [O[str(s)] for s in range(1, SEEDS + 1)]
def div(a, b): return lambda x: x.get(a, 0.) / x[b] if x.get(b) else math.nan
def g(k): return lambda x: x.get(k, 0.)
Q = {   # 名 → 種 1 つの量
 **{f'届いた水÷必要 {y}': div(f'届|{y}', f'必|{y}') for y in YR}, 'F3 採算 0 の州の欠け 1820': div('採0欠|1820', '必|1820'),
 'S1 疫病の死': g('疫病'), 'S2 飢えの死 1784〜1849': g('飢え早'), 'R4 飢えの死 1830〜49': g('飢え30'), 'R4 飢えの死 1850〜99': g('飢え50'), **{f'人口 {y}': g(f'人口|{y}') for y in (1849, 1899, 1949)},
 'S8 払える率 <1 1784〜1849': g('払える<1|1784'), 'S8 払える率 <1 1850〜99': g('払える<1|1850'), 'R1 鋼の作÷注 1820': div('鋼作|1820', '鋼注|1820'),
 'R2 建造物 1850': g('n建造物|1850'), 'R3 住居 1850': g('n住居|1850'), 'R5 セメント 1850': g('セ作|1850'), 'R6 ほかの技師 1820': div('技得|1820', '技注|1820'), 'R7 植民地の技師 1820': div('植技得|1820', '植技注|1820'),
 **{f'R8 セメントの値÷費 {y}': div(f'セ値|{y}', f'セ費|{y}') for y in (1820, 1830, 1850)}, **{f'R9 請求÷歳入 {y}': g(f'請歳|{y}') for y in (1820, 1830, 1850)},
 **{f'記録 払い÷届いた分の費用 {y}': div(f'払|{y}', f'費|{y}') for y in YR}, **{f'記録 世界の払い {y}': g(f'払|{y}') for y in YR}, **{f'記録 取る技師÷作 {y}': div(f'取技|{y}', f'技作|{y}') for y in YR}}
# 登録の [4] の土台の数（20 種の平均・種の標準偏差）
REG = {'届いた水÷必要 1820': (.055, .009), '届いた水÷必要 1850': (.356, .053), 'F3 採算 0 の州の欠け 1820': (.879, .067), 'S1 疫病の死': (51910, 3350), 'S2 飢えの死 1784〜1849': (2600, 341),
 '人口 1849': (1078000, 4970), '人口 1899': (1342000, 8300), '人口 1949': (1487000, 13700), '届いた水÷必要 1880': (.790, .038), '届いた水÷必要 1900': (.688, .055), 'S8 払える率 <1 1784〜1849': (.0003, .0009), 'S8 払える率 <1 1850〜99': (.0001, .0005),
 'R1 鋼の作÷注 1820': (.359, .144), 'R2 建造物 1850': (94710, .12 * 94710), 'R3 住居 1850': (11960, .06 * 11960), 'R4 飢えの死 1830〜49': (820, 138), 'R4 飢えの死 1850〜99': (350, 35), 'R5 セメント 1850': (2988, 721), 'R6 ほかの技師 1820': (.749, .011), 'R7 植民地の技師 1820': (.782, .066),
 'R8 セメントの値÷費 1820': (1.62, .20), 'R8 セメントの値÷費 1830': (1.41, .20), 'R8 セメントの値÷費 1850': (1.32, .13), 'R9 請求÷歳入 1820': (.199, .018), 'R9 請求÷歳入 1830': (.198, .018), 'R9 請求÷歳入 1850': (.174, .016)}
REGNAT = {1900: (.154, '清', 20), 1850: (.103, 'ロシア', 20), 1820: (.028, 'ロシア', 10)}   # 右端＝何種の中央か。1820 年の .028 は種 1〜10 の中央だった（20 種の中央は .0247。登録の [9]。線 .12 は動かない）
def mean(A, k): v = [Q[k](x) for x in A]; return st.mean(v), st.stdev(v)
def nine(A, y):   # 国ごとに種の中央 → 9 国の最大
    m = {n: st.median(v) for n in N9 if (v := [x[f'払歳|{n}|{y}'] for x in A if f'払歳|{n}|{y}' in x])}; n = max(m, key=m.get); return m[n], n, m
def base(A):
    bad = 0; print('量\t登録の平均（偏差）\t数えた平均（偏差）\t合うか')
    near = lambda a, b, r: abs(a - b) <= max(r, .006 * abs(a))   # 登録は 2〜4 桁に丸めた数
    for k, (m, sd) in REG.items():
        a, b = mean(A, k); r = .00006 if m < .01 else .0006 if m < 1 else .006 if m < 10 else 6; ok = near(m, a, r) and near(sd, b, max(r, .05 * sd)); bad += not ok
        print(k, f'{m:g}（{sd:.3g}）', f'{a:.4g}（{b:.3g}）', '合う' if ok else '★違う', sep='\t')
    for y, (m, who, c) in REGNAT.items(): a, n, _ = nine(A[:c], y); ok = near(m, a, .0006) and n == who; bad += not ok; print(f'S5・R10 払い÷歳入の 9 国の最大 {y}（種 1〜{c} の中央）', f'{m:g}（{who}）', f'{a:.4g}（{n}）', '合う' if ok else '★違う', f'20 種の中央 {nine(A, y)[0]:.4g}', sep='\t')
    d = sum(x['不履行'] for x in A); bad += d != 0; print('S7 不履行 20 種の和', 0, d, '合う' if d == 0 else '★違う', sep='\t')
    print('材料の行が欠けて数えなかった必要', *(f'{y}:{sum(x.get(f"欠材|{y}", 0) for x in A) / SEEDS:.3g}' for y in YR)); return 1 if bad else 0
def judge(B, H, T):
    m = lambda A, k: mean(A, k)[0]; out = {}
    def one(A, nm):
        r = lambda k: m(A, k) / m(B, k); L = []
        def line(no, kind, k, v, lim, hit, more=''): L.append((no, kind, hit)); print(nm, no, kind, k, f'{v:.4g}', lim, '内' if not hit else '★外れ' if kind == '働き' else '線の外（採否に使わない）' if kind == '記録' else '★当たる', more, sep='\t')
        v = r('届いた水÷必要 1820'); line('F1', '働き' if nm == '丁′' else '記録', '届いた水÷必要 1820 の比', v, '≧1.3', not v >= 1.3)
        v = r('届いた水÷必要 1850'); line('F2', '働き', '届いた水÷必要 1850 の比', v, '≧1.1', not v >= 1.1)
        v = m(A, 'F3 採算 0 の州の欠け 1820'); line('F3', '働き' if nm == '丁′' else '記録', '採算 0 の州の欠け 1820（高さ）', v, '≦.3', not v <= .3)
        v = r('S1 疫病の死'); line('S1', '止める', '疫病の死の比', v, '≦1.05', not v <= 1.05, '.96 以下なら効きが見えた')
        v = r('S2 飢えの死 1784〜1849'); line('S2', '止める', '飢えの死の比', v, '≦1.15', not v <= 1.15)
        v = r('人口 1849'); line('S3', '止める', '人口 1849 の比', v, '≧.985', not v >= .985)
        for y in (1899, 1949): v = r(f'人口 {y}'); line('S4', '止める', f'人口 {y} の比', v, '≧.97', not v >= .97)
        v, n, _ = nine(A, 1900); line('S5', '止める', '払い÷歳入の 9 国の最大 1900', v, '≦.25', not v <= .25, n)
        for y in (1880, 1900): v = r(f'届いた水÷必要 {y}'); line('S6', '止める', f'届いた水÷必要 {y} の比', v, '≧.9', not v >= .9)
        v = sum(x['不履行'] for x in A); line('S7', '止める', '不履行 1784〜1899 の 20 種の和', v, '<3', not v < 3)
        for k in ('S8 払える率 <1 1784〜1849', 'S8 払える率 <1 1850〜99'): v = m(A, k); line('S8', '止める', k[3:], v, '≦.01', not v <= .01)
        v = r('R1 鋼の作÷注 1820'); line('R1', '読む', '鋼の作÷注 1820 の比', v, '≧.8', not v >= .8)
        for no, k in (('R2', 'R2 建造物 1850'), ('R3', 'R3 住居 1850')): v = r(k); line(no, '読む', k[3:] + ' の比', v, '≧.9', not v >= .9)
        for k in ('R4 飢えの死 1830〜49', 'R4 飢えの死 1850〜99'): v = r(k); line('R4', '読む', k[3:] + ' の比', v, '≦1.25', not v <= 1.25)
        v = r('R5 セメント 1850'); line('R5', '読む' if nm == '丁′' else '記録', 'セメント 1850 の比', v, '≧1.3', not v >= 1.3, '当たり＝作り手が育っていない')
        v = r('R6 ほかの技師 1820'); line('R6', '読む', 'ほかの技師の届き 1820 の比', v, '≧.97', not v >= .97)
        v = r('R7 植民地の技師 1820'); line('R7', '読む', '植民地の技師の届き 1820 の比', v, '≧.9', not v >= .9)
        for y in (1820, 1830, 1850): v = m(A, f'R8 セメントの値÷費 {y}'); line(f'R8-{y}', '読む', f'セメントの値段÷費用 {y}（高さ）', v, '≦3', not v <= 3, 'うまくいく時でも当たる見込み' if y < 1850 else '当たり＝作り手が育っていない')
        for y, lim in ((1820, .30), (1830, .30), (1850, .26)): v = m(A, f'R9 請求÷歳入 {y}'); line(f'R9-{y}', '読む', f'請求÷歳入の 9 国の最大 {y}（高さ）', v, f'≦{lim}', not v <= lim, 'うまくいく時でも当たる見込み' if y < 1850 else '')
        for y, lim in ((1820, .12), (1850, .15)): v, n, _ = nine(A, y); line('R10', '読む', f'払い÷歳入の 9 国の最大 {y}', v, f'≦{lim}', not v <= lim, n)
        for k in Q:
            if k.startswith('記録'): print(nm, '記録', '', k[3:], f'{m(A, k):.4g}', f'土台 {m(B, k):.4g}', sep='\t')
        for y in (1820, 1850, 1900): _, _, z = nine(A, y); _, _, z0 = nine(B, y); print(nm, '記録', '', f'払い÷歳入 {y}', '・'.join(f'{n} {z0.get(n, math.nan):.3f}→{z[n]:.3f}' for n in z), sep='\t')
        return L
    print('腕\t番\t種類\t量\t値\t線\t結果\t添え書き'); h, t = one(H, '丙'), one(T, '丁′')
    w = lambda y: m(T, f'届いた水÷必要 {y}') / m(H, f'届いた水÷必要 {y}'); g1, g2 = w(1820), w(1850)
    print('丁′÷丙', 'G1', '丙に勝つ', '届いた水÷必要 1820', f'{g1:.4g}', '≧1.2', '内' if g1 >= 1.2 else '★外れ', sep='\t'); print('丁′÷丙', 'G2', '丙に負けない', '届いた水÷必要 1850', f'{g2:.4g}', '≧.85', '内' if g2 >= .85 else '★外れ', sep='\t')
    stop = lambda L: any(x for _, k, x in L if k == '止める'); work = lambda L, no: not any(x for n, _, x in L if n == no); read = lambda L: [n for n, k, x in L if k == '読む' and x]
    if all(work(t, n) for n in ('F1', 'F2', 'F3')) and g1 >= 1.2 and g2 >= .85 and not stop(t): print('採り方 1：丁′ を採る' + (f'（先に分かれ道を読む：{"・".join(read(t))}）' if read(t) else '')); return 4 if read(t) else 0
    if work(h, 'F2') and m(H, '届いた水÷必要 1820') >= m(B, '届いた水÷必要 1820') and not stop(h): print('採り方 2：丙だけを採る' + (f'（先に読む：{"・".join(read(h))}）' if read(h) else '')); return 4 if read(h) else 0
    print('採り方 3：どちらも採らない'); return 3
if __name__ == '__main__':
    try:
        a = sys.argv[1:]
        if a[0] == 'fold': fold(a[1], int(a[2]), int(a[3]), a[4]); sys.exit(0)
        if a[0] == 'base': sys.exit(base(load(a[1])))
        if a[0] == 'read': sys.exit(judge(*map(load, a[1:4])))
        print('fold・base・read のどれか'); sys.exit(2)
    except (KeyError, OSError, ValueError, IndexError, ZeroDivisionError) as e: print('読めない', type(e).__name__, e); sys.exit(2)
