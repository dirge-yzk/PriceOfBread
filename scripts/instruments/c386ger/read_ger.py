# (2421) 細菌学の広がりの線（c386ger）の、合流の M（種 1〜10）と S11（種 11〜20）の読み。数え方は前の本番の読み手 E:/PoB_work/germspread90/arms90_read.py の字のまま（事前登録 measurements/germspread_20261230_prereg.txt [5]・[6]・[10]〜[12]）。決めは全て〈AI の推奨・確認待ち〉
#   ① 生を畳む（基線と線で 4 回・1 回 1〜2 分）：python -I -X utf8 scripts/instruments/c386ger/fold_ger.py <生> <畳んだ物の置き場>
#   （M が先に出た時は、線 S11 の 2 つ〔畳み・成績表〕と基線 S11 の畳みを - にすると種 1〜10 だけの先読み。終了の番号は同じ式で出すが、採否には使わない）
#   ② 読む：python -I -X utf8 scripts/instruments/c386ger/read_ger.py <基線 M の畳み> <基線 S11 の畳み> <線 M の畳み> <線 S11 の畳み> <線 M の成績表> <線 S11 の成績表> [<基線 M の成績表> <基線 S11 の成績表>]   成績表の隣の .cost も読む。基線の成績表の既定は m2420。2 つをまとめた口＝read_ger.sh
# 【止める線・全 20 種で読む】1 最初の国が知る四半期まで（含む）、国・人口・発見の表（nation・pop・disc・engineer・idn、増えた 3 列を除く）が基線と 1 ビットでも違う／2 知っている国が 0 の四半期に到達が 0 でない国／3 1899 年に知る国の中央 < 20／
#   4 最初の国から 4 四半期後に知っている国の中央 > 10／4b 1889 年の終わりの中央 > 36／5 世界の人口の比 1899 年 > 1.12・1949 年 > 1.18・1949 年 < 1.00、新しく知る国の組の比 1949 年 > 1.50／
#   6 知った翌々年の診療の足りが前の年の半分を割る国が 3 割超／7 飢えの死（1884〜1949 年）が世界か新しく知る国の組で 1.25 倍超かつ千人あたり 1 年 .005 人より多く増える／8 名簿の行を知る国の数の中央が .75 倍を割る／
#   9 1 人あたりの実の産出 1949 年が世界で .93 倍未満か、新しく知る国の組で .80 倍未満／10 推定が M か S11 のどちらかで 280 秒超／11 破綻・行き詰まり・異常・数でない値（決定論と保存則は合流の全試験）
# 【終了の番号】1＝線 1・2・3・4・4b・10・11 の当たり（採らない）／2＝決められない（欠け・違う木・基線の側の壊れ・線 6 の国が 4 つに満たない）／3＝種 1〜10 か 11〜20 の片方だけの当たり（訳を読んで書く。その後の決めは事前登録 [14]b＝線 3 なら採らない・ほかは訳が式の誤りでなければ記録の先頭に書いて採る。最後の行に字で出す）／4＝線 5〜9 の当たり（世界の数＝記録の先頭に書いて採る）／0＝どれにも当たらない。欠けが無ければ 1・2・3・4・0 の順
import csv, json, math, os, re, statistics as st, sys
sys.stdout.reconfigure(encoding='utf-8'); H = os.path.dirname(os.path.abspath(__file__)); A = sys.argv[1:]; R0 = f'{H}/../../../measurements/'; A += [R0 + 'b10_20261230_m2420_ins', R0 + 'b10s11_20261230_m2420_ins'] if len(A) == 6 else []; ONLY = A[1] == '-'; SEEDS = tuple(str(k) for k in range(1, 11 if ONLY else 21)); PART = {'M': SEEDS[:10]} if ONLY else {'M': SEEDS[:10], 'S': SEEDS[10:]}; SRC = {'main_M': (A[0], A[6]), 'main_S': (A[1], A[7]), 'line_M': (A[2], A[4]), 'line_S': (A[3], A[5])}; READ = {'種 1〜10': SEEDS} if ONLY else {'全 20 種': SEEDS, '種 1〜10': SEEDS[:10], '種 11〜20': SEEDS[10:]}; ALL = next(iter(READ)); ARMS = ('main', 'line'); NM = {'main': '基線', 'line': 'この線'}; GERM = '細菌学'
LIST = ('ソルベー法', '帝国主義', '石油ケロシン', '蒸気機関', 'ダイナマイト', '機関車', 'ルブラン法', '甜菜糖', '機関銃', '転炉鋼', 'キニーネの単離', '黄鉄鉱法', 'ガス灯', '鋳鉄の骨組み')   # 基線 m2409 の 20 種の 18 種以上で開く行。基線 m2412 で数え直しても同じ 14 行〈測・kit/base90.py〉
T88 = ('nation', 'pop', 'disc', 'engineer', 'idn'); BAD = []; HIT = {}; OPEN = []; med = lambda v: st.median(v) if v else math.nan; rng = lambda v, d=3: f'{med(v):.{d or 1}f}〔{min(v):.{d}f}〜{max(v):.{d}f}〕' if v else '−'
END = lambda y: (y - 1783) * 4 + 3; YR = lambda q: 1783 + q // 4; hit = lambda k, t, z=ALL: HIT.setdefault(k, {}).setdefault(z, []).append(t)
INT = {'q', 'year', 'rows', 'nations', 'known', 'reachPos', 'lastQ', 'quarters', 'badN'}; STR = {'s', 'table', 'sha', 'uid', 'nation', 'row', 'good', 'badCols'}
rd = lambda p: open(p, encoding='utf-8', errors='replace').read(); X = {}; TT = ('hsh', 'kn', 'grm', 'nat', 'fam', 'car', 'lit', 'liv', 'prc', 'chk'); FLAT = {}; COST = {}
def load(n, arm, Z):
    d, card = SRC[n]; lost = [p for p in (card, card + '.cost', *(f'{d}/{t}.tsv' for t in TT)) if not os.path.exists(p)]
    if lost: BAD.append(f'{n} の {lost} が無い'); return
    b, c = rd(card), rd(card + '.cost')
    e = lambda p, t: (lambda m: m[1] if m else None)(re.search(p, t)); v = [e(rf'破綻（未完走）: (\d+)/{len(Z)}\b', b), e(rf'デッドロック発生: (\d+)/{len(Z)}\b', b), e(r'異常総数: (\d+)', b)]; k = e(r'推定の計算量（1試合）: ([\d.]+) 秒', c)
    if None in v or k is None: BAD.append(f'{n} の成績表か計算量の行が無い'); return
    FLAT[n] = [int(x) for x in v]; COST[n] = float(k)
    for l in [l for l in b.split('\n') if l.startswith('異常の行')][:5]: print('   ', n, l[:200])
    try:
        R = {}
        for t in TT:
            with open(f'{d}/{t}.tsv', encoding='utf-8-sig', newline='') as z: r = csv.reader(z, delimiter='\t'); hd = next(r); R[t] = [{k: x if k in STR else int(x) if k in INT else float(x) for k, x in zip(hd, w, strict=True)} for w in r if w]
        gone = [t for t in TT if not R.get(t)]
        if gone: BAD.append(f'{n}：畳んだ表 {gone} が無いか空'); return
        if sorted(x['s'] for x in R['chk']) != sorted(Z) or any((x['lastQ'], x['quarters']) != (667, 668) for x in R['chk']): BAD.append(f'{n}：種か長さが足りない'); return
        for s in Z:
            if {x['q'] for x in R['grm'] if x['s'] == s} != set(range(668)) or {x['year'] for x in R['nat'] if x['s'] == s} != set(range(1783, 1950)) or {x['year'] for x in R['fam'] if x['s'] == s} != set(range(1783, 1950)) or {x['year'] for x in R['car'] if x['s'] == s} != set(range(1783, 1950)): BAD.append(f'{n}：種 {s} の四半期か年に欠け')
            if any({x['q'] for x in R['hsh'] if x['s'] == s and x['table'] == t} != set(range(668)) for t in ('nation', 'pop', 'idn')): BAD.append(f'{n}：種 {s} の指紋に欠け')
        X[n] = R
    except (OSError, KeyError, ValueError, StopIteration) as q: BAD.append(f'{n} の畳んだ表：{q!r}')
for a in ARMS:
    for p, Z in PART.items(): load(f'{a}_{p}', a, Z)
if not BAD:   # M と S11 を 1 本の腕に束ねる
    for a in ARMS:
        P = [f'{a}_{p}' for p in PART]; X[a] = {t: [x for n in P for x in X[n][t]] for t in X[P[0]]}; FLAT[a] = [sum(FLAT[n][i] for n in P) for i in range(3)]
        for n in P: del X[n]
if not BAD:
    if any(x['known'] != -1 for x in X['main']['grm']): BAD.append('基線の表に、増えた 3 列が在る（違う木）')
    if any(x['known'] < 0 for x in X['line']['grm']): BAD.append('線の表に、増えた 3 列が無い（違う木）')
    nb = sum(x['badN'] for x in X['main']['chk'])
    if any(FLAT['main']) or nb: BAD.append(f'基線の側の壊れ {FLAT["main"]}・数でない値 {nb}')
    for s in SEEDS:
        if not any(x['s'] == s and x['row'] == GERM for x in X['main']['kn']): BAD.append(f'main の種 {s} で細菌学を 1 国も知らない（比べる四半期が決まらない）')
if BAD: print('決められない：' + '／'.join(BAD)); sys.exit(2)
# 知った国（国の番号で 1 つに数える・最初の行）
KN = {a: {s: {} for s in SEEDS} for a in ARMS}
for a in ARMS:
    for x in X[a]['kn']: KN[a][x['s']].setdefault(x['row'], {}).setdefault(x['uid'], x)
G = {a: {s: KN[a][s].get(GERM, {}) for s in SEEDS} for a in ARMS}; F = {a: {s: min((x['q'] for x in G[a][s].values()), default=None) for s in SEEDS} for a in ARMS}
cnt = lambda a, s, q, row=GERM: sum(x['q'] <= q for x in KN[a][s].get(row, {}).values()); who = lambda a, s: '・'.join(x['nation'] for x in G[a][s].values() if x['q'] == F[a][s])
for a in ARMS: print(f'{NM[a]}：〔破綻・行き詰まり・異常〕{FLAT[a]}（{len(SEEDS)} 種）・数でない値 {sum(x["badN"] for x in X[a]["chk"])}・最初の四半期 ' + '・'.join(f'種{s} {F[a][s]}（{YR(F[a][s])} 年 {who(a, s)}）' if F[a][s] is not None else f'種{s} 出ない' for s in SEEDS))
# 線 11
nb = sum(x['badN'] for x in X['line']['chk'])
if any(FLAT['line']) or nb: hit('11', f'破綻・行き詰まり・異常 {FLAT["line"]}・数でない値 {nb} {[x["badCols"] for x in X["line"]["chk"] if x["badN"]]}')
HS = lambda n, s: {(x['table'], x['q']): (x['rows'], x['sha']) for x in X[n]['hsh'] if x['s'] == s}
print('線 11：決定論と保存則はここでは読まない（合流の全試験が見る）')
# 線 1・2
for s in SEEDS:
    m, l = HS('main', s), HS('line', s); d = sorted((q, t) for t, q in m.keys() | l.keys() if m.get((t, q)) != l.get((t, q))); q0 = min(F['main'][s], F['line'][s] if F['line'][s] is not None else 10**9); e = [x for x in d if x[0] <= q0]
    print(f'線 1：種{s} 最初の国の四半期 main {F["main"][s]}・線 {F["line"][s]}・違いの始まり {d[0] if d else "無し（全部同じ）"}・その四半期までの違い {len(e)}')
    if F['main'][s] != F['line'][s] or e: hit('1', f'種{s}：' + (f'最初の四半期が違う {F["main"][s]}→{F["line"][s]}' if F['main'][s] != F['line'][s] else f'四半期 {e[0][0]} の表 {e[0][1]}'))
w = [x for x in X['line']['grm'] if x['known'] == 0 and x['reachPos'] > 0]; print(f'線 2：知っている国が 0 の種×四半期 {sum(x["known"] == 0 for x in X["line"]["grm"])}・そのうち到達が 0 でない {len(w)}')
if w: hit('2', f'種{w[0]["s"]} 四半期 {w[0]["q"]}・{w[0]["reachPos"]} 国（最大 {w[0]["reachMax"]:.3g}）ほか {len(w) - 1}')
# 線 3〜10：同じ式を、全 20 種・種 1〜10・種 11〜20 で読む
c4 = {s: cnt('line', s, F['line'][s] + 4) if F['line'][s] is not None else 0 for s in SEEDS}; c89, c99 = ({s: cnt('line', s, END(y)) for s in SEEDS} for y in (1889, 1899))
for n, c, t in (('線 3：1899 年に知る国', c99, '20 以上'), ('線 4：最初の国から 4 四半期後', c4, '10 以下'), ('線 4b：1889 年の終わり', c89, '36 以下')): print(f'{n}（線 {t}）' + '・'.join(f'{z} 中央 {med([c[s] for s in Z]):g}' for z, Z in READ.items()) + f'・種の順 {list(c.values())}')
for z, Z in READ.items():
    if med([c99[s] for s in Z]) < 20: hit('3', f'{med([c99[s] for s in Z]):g} 国', z)
    if med([c4[s] for s in Z]) > 10: hit('4', f'{med([c4[s] for s in Z]):g} 国', z)
    if med([c89[s] for s in Z]) > 36: hit('4b', f'{med([c89[s] for s in Z]):g} 国', z)
# 組：今知っている国＝main で 1949 年までに開く・新しく知る国＝main で開かず線で開く（両方の腕で同じ名簿）
OLD = {s: {x['nation'] for x in G['main'][s].values()} for s in SEEDS}; NEW = {s: {x['nation'] for x in G['line'][s].values()} - OLD[s] for s in SEEDS}; N = {a: {} for a in ARMS}
for a in ARMS:
    for x in X[a]['nat']: N[a].setdefault((x['s'], x['year']), {})[x['nation']] = x
GRP = {'世界': lambda s, g: True, '今知っている国': lambda s, g: g in OLD[s], '新しく知る国': lambda s, g: g in NEW[s], '知らないままの国': lambda s, g: g not in OLD[s] and g not in NEW[s]}
su = lambda a, s, y, c, z: sum(x[c] for g, x in N[a][s, y].items() if GRP[z](s, g)); have = lambda y, z, Z: [s for s in Z if su('main', s, y, 'popK', z) > 0]
pop = lambda y, z, Z=SEEDS: [su('line', s, y, 'popK', z) / su('main', s, y, 'popK', z) for s in have(y, z, Z)]; pc = lambda y, z, Z=SEEDS: [(su('line', s, y, 'gdp', z) / su('line', s, y, 'popK', z) if su('line', s, y, 'popK', z) > 0 else 0) / (su('main', s, y, 'gdp', z) / su('main', s, y, 'popK', z)) for s in have(y, z, Z)]
print('\n組の国の数 ' + '・'.join(f'種{s} 今 {len(OLD[s])}・新しく {len(NEW[s])}' for s in SEEDS) + '\n' + '\n'.join(f'　{z} 1949 年に片方の腕にだけ居る国 ' + '・'.join(str(sum(GRP[z](s, g) for g in N['main'][s, 1949].keys() ^ N['line'][s, 1949].keys())) for s in SEEDS) for z in ('今知っている国', '新しく知る国')))
print('人口の比（同じ種どうし・中央〔幅〕）\n年\t' + '\t'.join(GRP))
for y in (1883, 1889, 1899, 1913, 1930, 1949): print(f'{y}\t' + '\t'.join(rng(pop(y, z)) for z in GRP))
for z, Z in READ.items():
    v = {y: med(pop(y, '世界', Z)) for y in (1899, 1949)}; n = med(pop(1949, '新しく知る国', Z)); print(f'線 5 {z}：世界 1899 年 {v[1899]:.3f}（線 1.12）・1949 年 {v[1949]:.3f}（線 1.00〜1.18）・新しく知る国 1949 年 {n:.3f}（線 1.50）')
    if v[1899] > 1.12: hit('5', f'世界 1899 年 {v[1899]:.3f}', z)
    if not 1.00 <= v[1949] <= 1.18: hit('5', f'世界 1949 年 {v[1949]:.3f}', z)
    if n > 1.50: hit('5', f'新しく知る国 1949 年 {n:.3f}', z)
# 線 6
C = {(x['s'], x['nation'], x['year']): x['care'] for x in X['line']['car']}; KA = []; out = {s: 0 for s in SEEDS}
for s in SEEDS:
    for x in G['line'][s].values():
        y = YR(x['q']); a, b, c = (C.get((s, x['nation'], y + k)) for k in (-1, 1, 2))
        if a is None or c is None or not a > 0: out[s] += 1
        else: KA.append((s, x['nation'], y, (b if b is not None else 0) / a, c / a))
for z, Z in READ.items():
    K = [k for k in KA if k[0] in Z]; h = [k for k in K if k[4] < .5]; print(f'線 6 {z}：数えた国 {len(K)}・数えない国 {sum(out[s] for s in Z)}・診療の足り（知る前の年＝1）翌年 {med([k[3] for k in K]):.2f}・翌々年 {med([k[4] for k in K]):.2f}・翌々年に半分を割る国 {len(h)}（{"・".join(f"種{k[0]} {k[1]} {k[2]} 年 {k[4]:.2f}" for k in h[:10]) or "無い"}・線 3 割）')
    if len(K) < 4: OPEN.append(f'線 6 の数えられる国が {len(K)}（{z}）')
    elif len(h) > .3 * len(K): hit('6', f'{len(h)}/{len(K)}', z)
# 線 7
FA = {a: {} for a in ARMS}
for a in ARMS:
    for x in X[a]['fam']:
        if 1884 <= x['year'] <= 1949:
            for z in GRP:
                if GRP[z](x['s'], x['nation']): e = FA[a].setdefault((x['s'], z), [0.0, 0.0, 0.0]); e[0] += x['famineK']; e[1] += x['popK']; e[2] += x['hungerPMK']
rate = lambda a, s, z: 1e3 * FA[a][s, z][0] / FA[a][s, z][1] if FA[a].get((s, z), (0, 0))[1] > 0 else 0.0; hun = lambda a, z, Z: med([FA[a][s, z][2] / 12 / FA[a][s, z][1] for s in Z if FA[a].get((s, z), (0, 0))[1] > 0])
print('線 7：飢えの死 1884〜1949 年（千人あたり 1 年・中央）と、飢えの層の人月の割合')
for w, Z in READ.items():
    for z in GRP:
        m, l = ([rate(a, s, z) for s in Z] for a in ARMS); q = med([b / a if a > 0 else math.inf if b > 0 else 1.0 for a, b in zip(m, l)]); d = med([b - a for a, b in zip(m, l)]); print(f'　{w}\t{z}\t{med(m):.4f}→{med(l):.4f}\t比 {q:.2f}\t差 {d:+.4f}\t飢えの層 {hun("main", z, Z):.3f}→{hun("line", z, Z):.3f}\t増えた種 {sum(b > a for a, b in zip(m, l))}/{len(Z)}')
        if z in ('世界', '新しく知る国') and q > 1.25 and d > .005: hit('7', f'{z} {q:.2f} 倍・{d:+.4f}', w)
for z in ('世界', '新しく知る国'):   # 書き方（事前登録 [11]c・記録だけ・終了の番号に入れない）
    m, l = ([rate(a, s, z) for s in SEEDS] for a in ARMS); q = med([b / a if a > 0 else math.inf if b > 0 else 1.0 for a, b in zip(m, l)]); n = sum(b > a for a, b in zip(m, l)); print(f'　書き方（記録だけ）{z}：比の中央 {q:.2f}・増えた種 {n}/{len(SEEDS)} → ' + ('〈飢えの死は増えた〉と報告の頭に書く' if q > 1.25 and n >= 15 else '〈増えた〉の決めには届かない。比と種の数をそのまま書く'))
# 線 8
print('線 8：1949 年までに知る国の数（中央・' + '｜'.join(READ) + '）')
for row in LIST:
    o = []
    for z, Z in READ.items():
        m, l = (med([cnt(a, s, 667, row) for s in Z]) for a in ARMS); o.append(f'{m:g}→{l:g}\t{l / m if m > 0 else math.nan:.2f}')
        if m > 0 and l / m < .75: hit('8', f'{row} {m:g}→{l:g}', z)
    print(f'　{row}\t' + '\t｜'.join(o))
# 線 9・10
print('1 人あたりの実の産出の比\n年\t' + '\t'.join(GRP))
for y in (1899, 1913, 1949): print(f'{y}\t' + '\t'.join(rng(pc(y, z)) for z in GRP))
for z, Z in READ.items():
    v, n = med(pc(1949, '世界', Z)), med(pc(1949, '新しく知る国', Z)); k = {a: st.mean(COST[f'{a}_{p}'] for p, w in PART.items() if w[0] in Z) for a in ARMS}; print(f'線 9 {z}：1949 年 世界 {v:.3f}（線 .93）・新しく知る国 {n:.3f}（線 .80）｜線 10：推定 {k["line"]:.1f} 秒（main {k["main"]:.1f}・線 280）')
    if v < .93: hit('9', f'世界 {v:.3f}', z)
    if n < .80: hit('9', f'新しく知る国 {n:.3f}', z)
for p in PART:
    if COST[f'line_{p}'] > 280: hit('10', f'{dict(M="M", S="S11")[p]} {COST[f"line_{p}"]:.1f} 秒')
med2 = lambda f: med([f('line', s) for s in SEEDS]) / m if (m := med([f('main', s) for s in SEEDS])) > 0 else math.nan   # 対にしない読み（記録だけ・[12]d）
print('対にしない読み（20 種の中央どうしの比・記録だけ）' + '・'.join(f'{n} {med2(f):.3f}' for n, f in (('世界の人口 1899 年', lambda a, s: su(a, s, 1899, 'popK', '世界')), ('1949 年', lambda a, s: su(a, s, 1949, 'popK', '世界')), ('1 人あたりの実の産出 1949 年', lambda a, s: su(a, s, 1949, 'gdp', '世界') / su(a, s, 1949, 'popK', '世界')), ('飢えの死', lambda a, s: rate(a, s, '世界')))))
# 飢えの死を国ごとに（記録。線ではない）
NF = {a: {} for a in ARMS}
for a in ARMS:
    for x in X[a]['fam']:
        if 1884 <= x['year'] <= 1949: e = NF[a].setdefault(x['nation'], {}).setdefault(x['s'], [0.0, 0.0]); e[0] += x['famineK']; e[1] += x['popK']
def nr(a, g, Z): p = sum(NF[a].get(g, {}).get(s, (0, 0))[1] for s in Z); return 1e3 * sum(NF[a].get(g, {}).get(s, (0, 0))[0] for s in Z) / p if p > 0 else 0.0
rt = lambda a, b: f'{b / a:.2f}' if a > 0 else '−' if b == 0 else '0 から'; dk = lambda a, g: sum(v[0] for v in NF[a].get(g, {}).values()) / len(SEEDS); W = sorted(NF['main'].keys() | NF['line'].keys(), key=lambda g: dk('main', g) - dk('line', g)); quiet = [g for g in W if dk('main', g) == dk('line', g) == 0]
print('\n【飢えの死・国ごと】1884〜1949 年・千人あたり 1 年（種を束ねた和どうし）・死の増えの大きい順。★＝両方の組で 1.25 倍超かつ +.005 超（印だけ・線ではない）\n国\t組（新しく知る種の数）\tmain→線（全 20 種）\t比\t差\t種 1〜10 の比・差\t種 11〜20 の比・差\t増えた種\t1 種の死（千人）')
for g in W:
    if g in quiet: continue
    v = {z: (nr('main', g, Z), nr('line', g, Z)) for z, Z in READ.items()}; m, l = v[ALL]; o = [v[z] for z in READ if z != ALL]; star = bool(o) and all(b - a > .005 and b > 1.25 * a for a, b in o)
    up = sum(NF['line'].get(g, {}).get(s, (0, 0))[0] * NF['main'].get(g, {}).get(s, (0, 0))[1] > NF['main'].get(g, {}).get(s, (0, 0))[0] * NF['line'].get(g, {}).get(s, (0, 0))[1] for s in SEEDS)
    print(f'{"★" if star else "　"}{g}\t{sum(g in NEW[s] for s in SEEDS)}\t{m:.4f}→{l:.4f}\t{rt(m, l)}\t{l - m:+.4f}\t' + '\t'.join(f'{rt(a, b)}・{b - a:+.4f}' for a, b in o) + f'\t{up}\t{dk("main", g):.1f}→{dk("line", g):.1f}')
print(f'どちらの腕でも飢えの死が 0 の国 {len(quiet)}：' + '・'.join(quiet))
L18 = sorted(r for r in {r for s in SEEDS for r in KN['main'][s]} if r != GERM and sum(r in KN['main'][s] for s in SEEDS) >= .9 * len(SEEDS)); print('線 8 の名簿と、基線の 18 種以上で開く行の違い（記録だけ）：' + ('・'.join(sorted(set(L18) ^ set(LIST))) or '無し'))
# 記録
print('\n【記録】知った国の数（年の終わり・20 種・中央〔幅〕）\n年\t' + '\t'.join(NM[a] for a in ARMS) + '\t線の年の終わりに居る国の数\t知る国の人口の割合（線）')
for y in (*range(1883, 1900), 1905, 1913, 1920, 1930, 1940, 1949):
    pk = [sum(N['line'][s, y][x['nation']]['popK'] for x in G['line'][s].values() if x['q'] <= END(y) and x['nation'] in N['line'][s, y]) / su('line', s, y, 'popK', '世界') for s in SEEDS]
    print(f'{y}\t' + '\t'.join(rng([cnt(a, s, END(y)) for s in SEEDS], 0) for a in ARMS) + f'\t{med([len(N["line"][s, y]) for s in SEEDS]):g}\t{med(pk):.2f}')
print('年の終わりに居て知っている国（8 四半期ごと・親から写した国も入る・中央）' + '・'.join(f'{y} 年 {med([sum(x["known"] for x in X["main"]["liv"] if x["s"] == s and x["year"] == y) for s in SEEDS]):g}→{med([sum(x["known"] for x in X["line"]["liv"] if x["s"] == s and x["year"] == y) for s in SEEDS]):g}' for y in (1884, 1890, 1900, 1914, 1948)))
B = {s: {} for s in SEEDS}
for s in SEEDS:
    for x in G['line'][s].values(): B[s][YR(x['q'])] = B[s].get(YR(x['q']), 0) + 1
print('1 年に開く国の最大 ' + '・'.join(f'種{s} {max(B[s].values(), default=0)}' for s in SEEDS)); late = [x for s in SEEDS for x in G['line'][s].values() if x['q'] > F['line'][s]]
print(f'後から開いた国の点の中央：技術 {med([x["tech"] for x in late]):.1f}・必要 {med([x["need"] for x in late]):.1f}・伝わり {med([x["trans"] for x in late]):.1f}（予言 25〜45）')
print('主な国の年（main→線・種の順）'); A = lambda a, s, g: next((str(YR(x['q'])) for x in G[a][s].values() if x['nation'] == g), '−')
for g in '清 マラータ同盟 イギリス フランス ロシア 日本 プロイセン オーストリア オスマン スペイン アメリカ エチオピア アシャンティ王国 西山朝 ラヘジ ハワイ王国 ダホメ王国'.split(): print(f'　{g}\t' + '・'.join(f'{A("main", s, g)}→{A("line", s, g)}' for s in SEEDS))
print('電動機（同じく到達を読む行）を 1949 年までに知る国の数（種の順）main ' + '・'.join(str(cnt('main', s, 667, '電動機')) for s in SEEDS) + '｜線 ' + '・'.join(str(cnt('line', s, 667, '電動機')) for s in SEEDS))
nv = {}
for s in SEEDS:
    for g in N['line'][s, 1949]:
        if g not in OLD[s] | NEW[s]: nv[g] = nv.get(g, 0) + 1
print('1949 年に居て、自分では知らないままの国（種の数・親から写した国も入る）' + '、'.join(f'{g} {k}' for g, k in sorted(nv.items(), key=lambda z: -z[1])[:20]))
LT = {(x['s'], x['nation'], x['year']): x for x in X['line']['lit']}; print('知った国ごと：知った前の年の識字・新聞の足り、開いた時の点（線・20 種の中央・知った順）\n国\t種\t年\t識字\t新聞\t積\t技術\t必要\t伝わり'); Q = {}
for s in SEEDS:
    for x in G['line'][s].values(): l = LT.get((s, x['nation'], YR(x['q']) - 1)); Q.setdefault(x['nation'], []).append((YR(x['q']), l['literacy'] if l else math.nan, l['news'] if l else math.nan, x['tech'], x['need'], x['trans']))
for g, v in sorted(Q.items(), key=lambda z: med([x[0] for x in z[1]])):
    m = [med([x[i] for x in v if x[i] == x[i]]) for i in range(6)]; print(f'{g}\t{len(v)}\t{m[0]:.0f}\t{m[1]:.2f}\t{m[2]:.2f}\t{m[1] * m[2]:.2f}\t{m[3]:.0f}\t{m[4]:.0f}\t{m[5]:.0f}')
print('兵の和（万人・中央・main→線）' + '・'.join(f'{y} 年 {med([su("main", s, y, "soldK", "世界") for s in SEEDS]) / 10:.0f}→{med([su("line", s, y, "soldK", "世界") for s in SEEDS]) / 10:.0f}' for y in (1899, 1913, 1938, 1949)))
fall = lambda a, s: sum(N[a][s, 1949][g]['popK'] < x['popK'] for g, x in N[a][s, 1883].items() if g in N[a][s, 1949]); print('1883→1949 年に人口が減る国の数 main ' + '・'.join(str(fall('main', s)) for s in SEEDS) + '｜線 ' + '・'.join(str(fall('line', s)) for s in SEEDS))
P = {a: {(x['s'], x['year'], x['good']): x for x in X[a]['prc']} for a in ARMS}
for g in ('石鹸', '医薬品'): print(f'{g}（世界・main に対する比の中央）' + '・'.join(f'{y} 年 値段 {med([P["line"][s, y, g]["priceGold"] / P["main"][s, y, g]["priceGold"] for s in SEEDS if (s, y, g) in P["line"] and P["main"].get((s, y, g), {"priceGold": 0})["priceGold"] > 0]):.2f} 量 {med([P["line"][s, y, g]["made"] / P["main"][s, y, g]["made"] for s in SEEDS if (s, y, g) in P["line"] and P["main"].get((s, y, g), {"made": 0})["made"] > 0]):.2f}' for y in sorted({x['year'] for x in X['main']['prc']}) if y >= 1890))
J = lambda z: (int(re.match(r'\d+', z[0])[0]), z[0]); show = lambda D: '／'.join(f'{k}（{"・".join(f"{z}：" + "・".join(t) for z, t in v.items())}）' for k, v in sorted(D.items(), key=J)) or '無し'; STOP = {k: v for k, v in HIT.items() if ALL in v}; PART3 = {k: v for k, v in HIT.items() if ALL not in v}
print('\n当たった線：' + show(STOP) + '｜組だけの当たり：' + show(PART3) + (f'｜決められない：{"・".join(OPEN)}' if OPEN else ''))
HARD = [k for k in STOP if k in ('1', '2', '3', '4', '4b', '10', '11')]; rc = 1 if HARD else 2 if OPEN else 3 if PART3 else 4 if STOP else 0
print(('【M だけの先読み＝採否は S11 をそろえた全 20 種で決める】' if ONLY else '') + '終了 ' + str(rc) + '：' + ('どの線にも当たらない', f'採らない（線 {"・".join(HARD)}）', '決められない', '片方の組だけの当たり＝' + ('採らない（線 3 が組だけで当たり・[14]b）' if '3' in PART3 else '訳を読んで書き、訳が式の誤りでなければ記録の先頭に書いて採る（[14]b）'), '世界の数の線だけの当たり＝記録の先頭に書いて採る')[rc] + '〈AI の推奨・確認待ち〉。線 5〜9 を記録の扱いにしたのは、m2412 の上の本番の結果を見た後の決めで、登録より緩い（[12]b）。線 7 は組だけの当たりでも偶然と読み捨てない・当たらなくても〈飢えの死は増えていない〉と書かない（[11]a・b）'); sys.exit(rc)
