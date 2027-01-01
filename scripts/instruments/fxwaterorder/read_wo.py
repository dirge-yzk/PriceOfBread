# fx/waterorder の線の読み手（事前登録 measurements/fx_waterorder_20270101_prereg.txt の [5]。線の数は走る前に固定）。読むだけ。跳ねの線 S1 は同じ置き場の gate2.py
#   畳む：python -I -X utf8 read_wo.py fold <生の置き場> <種の始め> <種の終わり> <出力.json>     1 種 10 秒前後
#   読む：python -I -X utf8 read_wo.py read <土台.json[,土台2.json]> <枝.json[,枝2.json]>         終了：0＝線の内・2＝読めない・3＝止める線・4＝止めて読む線だけ
# 読む表＝popclose_s（死・生まれ・人口）・epi_s（疫病の死。右端の 3 列は枝の計器・土台の腕にも InstrumentsEpi.cs だけを当てる）・region_s（都市の人・州の格）・sellr_s（水・セメント・鋼・技師の断面）・fiscal_s（歳入）・anchor_s（人口÷扶養力・開幕の元の人口）・cpop_s（在る種だけ）
import collections as C, json, math, os, statistics as st, sys
PER = ((1784, 1799), (1800, 1815), (1816, 1829), (1830, 1849), (1850, 1899), (1900, 1949)); NAME = [f'{a}〜{str(b)[2:]}' for a, b in PER]
N9 = ('イギリス', 'フランス', 'ロシア', 'プロイセン', 'オーストリア', 'アメリカ', '日本', '清', 'オスマン')
SHOT = (1790, 1800, 1820, 1830, 1840, 1850, 1860, 1880, 1900, 1940); MARK = {'上下水道': '水', 'セメント': 'セ', '鋼': '鋼', '高度労働力': '技'}
NEED, SOAP, LETHAL = .04, .3, .7   # 都市 1 人の水の必要・石鹸の重み・致死率の重み（本体の InfraNeedPerUrban・SoapSanitationWeight・SanitationMortalityReduction）
per = lambda y: next((i for i, (a, b) in enumerate(PER) if a <= y <= b), None)
def num(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if math.isfinite(v) else 0.0
def rows(p, cols, opt=()):
    with open(p, encoding='utf-8-sig', buffering=1 << 22) as f:
        h = f.readline().rstrip('\r\n').split('\t'); i = [h.index(c) for c in cols] + [h.index(c) if c in h else -1 for c in opt]; m = max(i) + 1
        for l in f:
            v = l.rstrip('\r\n').split('\t', m); yield [v[k] if k >= 0 else None for k in i]
def seed(D, s):
    X = C.defaultdict(float)
    for q, y, n, r, pop, b, d in rows(f'{D}/popclose_s{s}.tsv', ('quarter', 'year', 'nation', 'region', 'populationK', 'birthsK', 'deathsFamineK')):
        y = int(y); k = per(y)
        if k is not None:
            d = num(d); X[f'飢|{k}'] += d; X[f'生|{k}'] += num(b)
            if 'ベンガル' in r: X[f'ベ|{k}'] += d
            if 'メキシコ' in r and '中央' in r: X[f'メ|{k}'] += d
        if y in (1849, 1899, 1913, 1949) and int(q) % 4 == 3: X[f'人|{y}'] += num(pop)
    last = None; X['列'] = 1
    for q, y, n, o, d, w, sp, on in rows(f'{D}/epi_s{s}.tsv', ('quarter', 'year', 'nation', 'origin', 'deadK'), ('infraFillShare', 'soapFillShare', 'nationOnsetMulShare')):
        k = per(int(y)); d = num(d)
        if on is None: X['列'] = 0
        mul = (num(on) if on is not None else 1.0) if o == '0' else 1.0 if o == '1' else (last[1] if last and last[0] == (q, n) else 1.0)   # 2 つ目の州は 1 つ目の行（同じ国・同じ四半期の直前）と同じ起こり方
        own = o == '0' or o == '2' and last is not None and last[0] == (q, n) and last[2]; last = ((q, n), mul, own)   # own＝自前（国の中で起きた流行と、その 2 つ目の州）。残りはよそからうつった流行
        if k is None: continue
        X[f'疫|{k}'] += d; X[f'疫{o}|{k}'] += d; X[f'疫自|{k}'] += d * own
        if on is not None: z = d / ((1 - LETHAL * min(1.0, num(w) + SOAP * num(sp))) * max(mul, 1e-9)); X[f'露|{k}'] += z; X[f'露自|{k}'] += z * own   # 衛生が 0 なら死んだ人数
    want = set(); nat = {}; urb = {}
    with open(f'{D}/sellr_s{s}.tsv', 'rb', buffering=1 << 22) as f:
        h = {c: i for i, c in enumerate(f.readline().decode('utf-8-sig').rstrip('\r\n').split('\t'))}; keys = [f'\t{g}\t'.encode() for g in MARK]; cut = []
        while L := f.readlines(1 << 22): cut += [l for l in L if any(k in l for k in keys)]
    shots = []
    for l in cut:
        v = l.decode('utf-8').rstrip('\r\n').split('\t'); g = v[h['good']]
        if int(v[0]) in SHOT and g in MARK: shots.append((int(v[0]), int(v[1]), v[2], v[3], MARK[g], *(num(v[h[c]]) for c in ('lastDemand', 'lastProduced', 'stock', 'price', 'inputPricePerUnit')))); want.add(int(v[1]))
    for q, y, n, r, t, pop, ru in rows(f'{D}/region_s{s}.tsv', ('quarter', 'year', 'nation', 'region', 'tier', 'populationK', 'ruralPopulationK')):
        if int(q) in want: urb[int(q), r] = (t, NEED * (num(pop) - num(ru)))
    water = {(q, r) for y, q, r, n, g, *_ in shots if g == '水'}
    for y, q, r, n, g, D_, M, S_, P, I in shots:
        if g != '水': X[f'{g}注|{y}'] += D_; X[f'{g}作|{y}'] += M; continue
        if (q, r) not in urb: X['欠州'] += 1; continue
        t, need = urb[q, r]; got = D_ if S_ > 1e-6 else min(D_, M)   # 断面は月の末＝残りが在れば注文は満ちた
        for tag in ('',) + (('植',) if t == 'Colonial' else ()): X[f'{tag}必|{y}'] += need; X[f'{tag}水注|{y}'] += D_; X[f'{tag}届|{y}'] += got
        X[f'払|{n}|{y}'] += got * P; X[f'値|{y}'] += P * got; X[f'費|{y}'] += I * got; X[f'作費|{y}'] += I * M; X[f'超|{y}'] += M > D_ * (1 + 1e-6) and D_ > 0; X[f'値中|{y}'] += P * D_; X[f'費中|{y}'] += I * D_
    for m, n, y, rev in rows(f'{D}/fiscal_s{s}.tsv', ('monthIndex', 'nation', 'year', 'revenueBasePerMonth')):
        q = int(m) // 3
        if q in want and n in N9: X[f'歳|{n}|{q}'] += num(rev) / 3
    for y, q in {(y, q) for y, q, *_ in shots}:
        for n in N9: X[f'歳入|{n}|{y}'] = X.pop(f'歳|{n}|{q}', 0.0)
    for q, y, n, pop, a, cap in rows(f'{D}/anchor_s{s}.tsv', ('quarter', 'year', 'nation', 'popK', 'anchorUsed', 'capacity')):
        if int(q) == 0: X['元の人口'] += num(a)
        if n in ('清', 'ロシア', 'イギリス') and y in ('1830', '1850') and int(q) % 4 == 3 and num(cap) > 0: X[f'込|{n}|{y}'] = num(pop) / num(cap)
    p = f'{D}/cpop_s{s}.tsv'
    if os.path.exists(p):
        key = '\t工場労働者\t'.encode(); col = {k for k, t in ((r, t) for (q, r), (t, _) in urb.items()) if t == 'Colonial'}
        with open(p, 'rb', buffering=1 << 22) as f:
            h = {c: i for i, c in enumerate(f.readline().decode('utf-8-sig').rstrip('\r\n').split('\t'))}; stop = False
            while not stop and (L := f.readlines(1 << 22)):
                for l in L:
                    if key not in l: continue
                    v = l.decode('utf-8').split('\t'); y = int(v[h['year']])
                    if y > 1815: stop = True; break
                    if y in (1799, 1815) and int(v[0]) % 4 == 3 and v[h['region']] in col: X[f'植工|{y}'] += num(v[h['popK']])
    return dict(X)
def fold(D, a, b, out):
    O = {}
    for s in range(a, b + 1): O[str(s)] = seed(D, s); print(s, len(O[str(s)]), flush=True)
    json.dump(O, open(out, 'w', encoding='utf-8', newline='\n'), ensure_ascii=False)
def load(p):
    O = {}
    for q in p.split(','):
        for k, v in json.load(open(q, encoding='utf-8')).items(): assert k not in O, f'種 {k} が 2 度'; O[k] = C.defaultdict(float, v)
    return [O[k] for k in sorted(O, key=int)], sorted(O, key=int)
def read(pb, pa):
    (B, sb), (A, sa) = load(pb), load(pa); hit = {'止める': [], '止めて読む': [], '採れる条件': []}
    if sb != sa: print('★種の組が違う', sb, sa); return 2
    n = len(sb); print(f'種 {sb[0]}〜{sb[-1]}（{n}）' + ('' if n >= 20 else '　★死の線は 20 種でしか判じない＝下の印は目安'))
    mean = lambda X, f: st.fmean(map(f, X)); sd = lambda X, f: st.stdev(map(f, X)) if n > 1 else 0.0
    def line(tag, kind, bad, text): print(f'{tag} {"★" + kind if bad else "内"}：{text}'); bad and hit[kind].append(tag)
    def cmp(f, u=1.0):
        b, a = mean(B, f), mean(A, f); se = math.sqrt((sd(B, f) ** 2 + sd(A, f) ** 2) / n); return b, a, a / b if b else math.nan, (a - b) / u, se / u
    tot = lambda k, a, b: (lambda x: sum(x[f'{k}|{i}'] for i in range(a, b)))
    print('\n== 死と人口（千人・平均・差±標準誤差・比）==')
    for nm, k in (('飢えの死', '飢'), ('疫病の死', '疫'), ('　国の中で起きた', '疫0'), ('　よそからうつった', '疫1'), ('　2 つ目の州', '疫2'), ('生まれ', '生'), ('ベンガルの飢えの死', 'ベ'), ('中央メキシコの飢えの死', 'メ')):
        for i, w in enumerate(NAME + ['1784〜1849 の和', '1784〜1899 の和']):
            b, a, r, d, se = cmp(tot(k, i, i + 1) if i < 6 else tot(k, 0, 4 if i == 6 else 5)); print(f'{nm}\t{w}\t{b:.0f}→{a:.0f}\t{d:+.0f}±{se:.0f}\t{r:.3f}')
    both = lambda a, b: (lambda x: tot('飢', a, b)(x) + tot('疫', a, b)(x))
    for w, a, b in (*((w, i, i + 1) for i, w in enumerate(NAME)), ('1784〜1849 の和', 0, 4), ('1784〜1899 の和', 0, 5)):
        y = cmp(both(a, b)); print(f'飢え＋疫病\t{w}\t{y[0]:.0f}→{y[1]:.0f}\t{y[3]:+.0f}±{y[4]:.0f}\t{y[2]:.3f}')
    for y in (1849, 1899, 1913, 1949): v = cmp(lambda x: x[f'人|{y}']); print(f'世界の人口\t{y}\t{v[0]:.0f}→{v[1]:.0f}\t{v[3]:+.0f}±{v[4]:.0f}\t{v[2]:.4f}')
    print('\n== 水（世界・種の中央）==')
    med = lambda X, f: st.median(map(f, X)); rat = lambda a, b: (lambda x: x[a] / x[b] if x[b] else 0.0)
    for y in SHOT:
        g = lambda a, b: f'{med(B, rat(f"{a}|{y}", f"{b}|{y}")):.2f}→{med(A, rat(f"{a}|{y}", f"{b}|{y}")):.2f}'
        print(f'{y}\t届いた÷必要 {g("届", "必")}（植民地 {g("植届", "植必")}）\t注文÷必要 {g("水注", "必")}\t届いた÷注文 {g("届", "水注")}\t値段÷セメントと鋼の費用 {g("値中", "費中")}\t売上÷セメントと鋼の費用−1 {med(B, lambda x: x[f"値|{y}"] / x[f"作費|{y}"] - 1 if x[f"作費|{y}"] else 0):+.2f}→{med(A, lambda x: x[f"値|{y}"] / x[f"作費|{y}"] - 1 if x[f"作費|{y}"] else 0):+.2f}\t注文より多く作った州 {mean(B, lambda x: x[f"超|{y}"]):.0f}→{mean(A, lambda x: x[f"超|{y}"]):.0f}'
              + ''.join(f'\t{w}の注文 {mean(A, lambda x: x[f"{k}注|{y}"]) / max(1e-9, mean(B, lambda x: x[f"{k}注|{y}"])):.2f} 倍・作÷注 {g(k + "作", k + "注")}' for k, w in (('セ', 'セメント'), ('鋼', '鋼'), ('技', '技師'))))
    print('開幕の元の人口の和', '%.0f→%.0f（%.4f）' % cmp(lambda x: x['元の人口'])[:3], '｜植民地の工場労働者（千人・階級の表の在る種だけ）', *(f'{y} 年 ' + '→'.join(f'{st.fmean([x[f"植工|{y}"] for x in X if x[f"植工|{y}"]] or [0]):.0f}' for X in (B, A)) for y in (1799, 1815)))
    print('人口÷扶養力（種の中央）', *(f'{c} {y} 年 {med(B, lambda x: x[f"込|{c}|{y}"]):.3f}→{med(A, lambda x: x[f"込|{c}|{y}"]):.3f}' for c in ('清', 'ロシア', 'イギリス') for y in (1830, 1850)))
    print('\n== 水の払い÷歳入（種の中央・かっこは最大）==')
    pay = {}
    for y in (1850, 1900, 1940):
        o = []
        for c in N9:   # その年にその名の国が無い種（名乗りが替わった・滅んだ）は数えない
            V = [[x[f'払|{c}|{y}'] / x[f'歳入|{c}|{y}'] for x in X if x[f'歳入|{c}|{y}'] > 0] for X in (B, A)]; pay[c, y] = st.median(V[1]) if V[1] else 0.0
            o.append(f'{c} {st.median(V[0] or [0]):.3f}→{pay[c, y]:.3f}（{max(V[1] or [0]):.3f}・{len(V[1])} 種）')
        print(y, *o, sep='\t')
    print('\n== 線 ==')
    big = max(N9, key=lambda c: pay[c, 1900]); line('S2', '止める', pay[big, 1900] > .25, f'水の払い÷歳入 1900 年の一番大きい国 {big} {pay[big, 1900]:.3f}（線 .25）' + ('　★.15 超＝計算の外：' + '・'.join(c for c in N9 if pay[c, 1900] > .15) if pay[big, 1900] > .15 else ''))
    txt = lambda v: f'{v[0]:.0f}→{v[1]:.0f} 千人（{v[2]:.3f} 倍・差 {v[3]:+.0f}±{v[4]:.0f}）'
    v = cmp(tot('飢', 1, 2)); line('S3', '止める', v[2] >= .9, '飢えの死 1800〜15 ' + txt(v) + '　線 .9 倍' + ('　効きは予言より弱い' if .75 <= v[2] < .9 else ''))
    v = cmp(tot('飢', 0, 4)); line('S4', '止める', v[1] >= v[0], '飢えの死 1784〜1849 ' + txt(v) + '　線 土台' + ('' if v[3] < -2 * v[4] else '　減ったとは言えない（差が標準誤差の 2 倍に届かない）'))
    w = {y: med(A, rat(f'届|{y}', f'必|{y}')) / max(1e-9, med(B, rat(f'届|{y}', f'必|{y}'))) for y in (1820, 1850, 1900)}
    line('S5', '止める', w[1900] < .8, f'届いた水÷必要 1900 年 {w[1900]:.2f} 倍（線 .8）')
    for tag, i in (('R1', 3), ('R2', 4)): v = cmp(tot('飢', i, i + 1)); line(tag, '止めて読む', v[2] > 1.25, f'飢えの死 {NAME[i]} ' + txt(v) + '　線 1.25 倍')
    line('R3', '止めて読む', min(w[1820], w[1850]) < .8, f'届いた水÷必要 1820 年 {w[1820]:.2f} 倍・1850 年 {w[1850]:.2f} 倍（線 .8・当たる見込み）')
    v = cmp(tot('疫', 0, 4)); line('R4', '止めて読む', v[2] > 1.15, '疫病の死 1784〜1849 ' + txt(v) + '　線 1.15 倍')
    v = cmp(both(0, 4)); line('R5', '止めて読む', v[3] >= 3000, '飢え＋疫病 1784〜1849 ' + txt(v) + '　線 +3,000 千人（当たる見込み）')
    for tag, a, b in (('R6 1784〜1849', 0, 4), ('R6 1850〜99', 4, 5)):
        if not all(x['列'] for x in A + B): line(tag, '採れる条件', True, '疫病の表に水と石鹸の列が無い腕が在る＝判じられない'); continue
        d = mean(A, tot('疫', a, b)) / mean(B, tot('疫', a, b)); e = mean(A, tot('露', a, b)) / mean(B, tot('露', a, b)); f = d / e
        line(tag, '採れる条件', d - 1 > 1.3 * max(0.0, f - 1), f'疫病の死 {d:.3f} 倍＝水と石鹸の分 {f:.3f} 倍 × 水の外 {e:.3f} 倍（線 増えが式の増えの 1.3 倍＝{1 + 1.3 * max(0.0, f - 1):.3f} 倍）')
        # 合否に入れない行（登録の 7-2）：R6 が外れた時に、自前とうつった分のどちらが式の外へ出たかを読む
        for w, part in (('自前だけ', lambda k: lambda x: tot(k + '自', a, b)(x)), ('うつった分だけ', lambda k: lambda x: tot(k, a, b)(x) - tot(k + '自', a, b)(x))):
            (db, da), (eb, ea) = [[mean(X, part(k)) for X in (B, A)] for k in ('疫', '露')]
            if min(db, da, eb, ea) > 0: d, e = da / db, ea / eb; f = d / e; print(f'　　{w}：疫病の死 {d:.3f} 倍＝水と石鹸の分 {f:.3f} 倍 × 水の外 {e:.3f} 倍（増えが式の増えの 1.3 倍の{"外" if d - 1 > 1.3 * max(0.0, f - 1) else "内"}・合否に入れない）')
    r = {y: cmp(lambda x: x[f'人|{y}'])[2] for y in (1849, 1899, 1913, 1949)}; line('R7', '止めて読む', r[1849] < .985 or min(r[1899], r[1913], r[1949]) < .97, '世界の人口 ' + '・'.join(f'{y} 年 {x:.4f}' for y, x in r.items()) + '（線 1849 年 .985・ほか .97）')
    v = cmp(tot('飢', 0, 5)); line('R8', '止めて読む', v[1] >= v[0], '飢えの死 1784〜1899 ' + txt(v) + '　線 土台')
    miss = sum(x['欠州'] for x in A + B); print(f'都市の人が取れなかった州の行 {miss:.0f}（数えていない）'); print('結び', {k: x for k, x in hit.items()}, '｜跳ねの線 S1 は gate2.py')
    return 3 if hit['止める'] else 4 if hit['止めて読む'] or hit['採れる条件'] else 0
if __name__ == '__main__':
    if sys.argv[1] == 'fold': fold(sys.argv[2], int(sys.argv[3]), int(sys.argv[4]), sys.argv[5])
    else: sys.exit(read(sys.argv[2], sys.argv[3]))
