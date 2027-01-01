# (2406) 診療の作り方＋開幕の元の人口（線 dp）の読み手。基線の表（計器つきの M と S11 が必ず書く表）だけから、止める線 4・5・6・7・9・10・11・12 と、線 2 の弱い版、読む線 r1・r4・r5 を読む。
#   python -I -X utf8 dp_read.py <M の生> <S11 の生> [--base <基準の M> <基準の S11>] [--cost <M の .cost> <S11 の .cost>] [--fold <置き場>]
#   (2451) --base を省くと基準は D:/PoB_work/keep_2451/base_ins と D:/PoB_work/keep_2451/a11（今の基線。替わった合流がこの行と既定を直す・その keep が外れたら必ず --base を渡す）。--fold は 1 本ごとの畳みの置き場（同じ置き場は、元の表の大きさと時刻が畳みの印と同じ時だけ使い回す）。
#   --cost は線 7 の計算量の読みに要る：M と S11 の .cost の〈推定の計算量（1試合）〉の平均が 280 秒（MultiNationSim.cs の BudgetLimitEstSeconds の写し）を超えたら保留。渡さない時は線 7 を読まず、結びの末尾に〈決められない：線 7〉と書いて終了 2（保留の線に当たれば 1 が先）。
#   両方の経路の確かめは check_cost.sh（渡す側＝終了 0 と線 7 の行・渡さない側＝終了 2 と〈--cost が無い〉）。
#   元＝E:/PoB_work/popfix80/arms80_read.py（線・数え方・終了の番号は同じ）。計器の列が違うので、読む元だけを替えた：
#     国の人口の年の平均＝nation_s の四半期の終わりの 4 つの平均（元は stack_s の月の平均）／飢えの死＝popyear_s（全ての国）／疫病の死＝epi_s／払いが足りない月＝nation_s の payRateBelowOneMonths／
#     細菌学を知った年＝engineer_s の〈E の行の年〉と〈T の行で knownFlag が 1 の最初の年〉の早い方／診療の量＝mbilln_s の doctorCareQ×popK（住民が買えた量。作った量の年の表は無い）／
#     線 2 の弱い版＝mbilln_s の healthcareQ（医療の項の年の平均）が、その種で最初にどこかの国が知った年より前の全ての国×年で 0。
#   読まない線：1 のうち破綻・行き詰まり・異常＝成績表の頭／2 の月ごとの最大・3・8＝単体の試験（HealthcareLiteracyGateTests・OpeningCapacityTests）／r2＝an_h2.py（読み手の一式）／r3＝成績表の硬性の門。
#   決めに使う比は〈線の側の中央÷基準の中央〉（同じ番号の種を対にしない・事前登録の追記 2）。同じ番号どうしの比の中央は〈対の比〉として並べるだけ。
# 【終了の番号】1＝保留にする線（1・2・6・7）か、線の側の走りが 668 四半期に満たない／4＝世界の数の線（4・5・9〜12）だけ＝記録の先頭に書いて訳を読む／3＝読む線だけ／0＝当たらない／2＝決められない（基準の側の欠け・数でない値、線 11 の国が 10 種に満たない、--cost を渡していない）
import csv, json, math, os, re, statistics as st, sys
from multiprocessing import Pool
sys.stdout.reconfigure(encoding='utf-8', newline='\n')
YS = (1819, 1849, 1899, 1949); ERA = ((1783, 1819), (1820, 1849), (1850, 1899), (1900, 1949)); GERM = '細菌学'
med = lambda v: st.median(v) if v else math.nan

def rows(D, t, s, cols):
    with open(f'{D}/{t}_s{s}.tsv', encoding='utf-8-sig', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); ix = [h.index(c) for c in cols]
        for v in r:
            if len(v) != len(h): raise SystemExit(f'{t}_s{s}：列の数が違う {len(v)}／{len(h)}')
            yield [v[i] for i in ix]

SRC = ('nation', 'popyear', 'epi', 'engineer', 'mbilln')
def stamp(D, s): return {t: [(q := os.stat(p)).st_size, q.st_mtime_ns] for t in SRC if os.path.exists(p := f'{D}/{t}_s{s}.tsv')}   # (2419) 元の表の大きさと時刻。無い表は印に出ない
def cached(p, k):
    try: o = json.load(open(p, encoding='utf-8'))
    except (OSError, ValueError): return None
    return o if o.get('stamp') == k else None   # 印の無い古い畳みは 1 度だけ畳み直す
def fold(a):
    D, s, cache = a
    p = f'{cache}/{re.sub(r"[^A-Za-z0-9]+", "_", D)}_s{s}.json' if cache else None; mark = stamp(D, s)   # (2453) 名は mark（下の繰り返しが k を上書きする）
    if p and os.path.exists(p) and (c := cached(p, mark)) is not None: return s, c
    bad = [0]
    def F(x):
        v = float(x)
        if math.isfinite(v): return v
        bad[0] += 1; return 0.0
    W = {}; N = {}; G = {}; SH = {}; J = [0, 0]
    for q, g, p1, so, gd, no, sm in rows(D, 'nation', s, ('quarter', 'nation', 'populationK', 'soldierK', 'realGdpPerYear', 'nominalGdpPerYear', 'payRateBelowOneMonths')):
        q = int(q)
        if q < 0: continue
        y = 1783 + q // 4; w = W.setdefault(q, [0.0, 0.0, 0.0]); p1, so, gd, no = F(p1), F(so), F(gd), F(no)
        w[0] += p1; w[1] += gd; w[2] += so; N.setdefault(f'{y}|{g}', []).append(p1); SH[g] = SH.get(g, 0) + F(sm)
        z = G.get(g, (-9, 0.0)); J[0] += z[0] == q - 1 and z[1] > 0 and gd > 0 and max(gd / z[1], z[1] / gd) >= 100; J[1] += no == 0; G[g] = (q, gd)
    fam = {}; ep = {}
    for y, g, d in rows(D, 'popyear', s, ('year', 'nation', 'deathsFamineK')): fam[f'{y}|{g}'] = fam.get(f'{y}|{g}', 0) + F(d)
    if os.path.exists(f'{D}/epi_s{s}.tsv'):
        for q, d in rows(D, 'epi', s, ('quarter', 'deadK')):
            if int(q) >= 0: k = str(1783 + int(q) // 4); ep[k] = ep.get(k, 0) + F(d)
    kn = {}; ratio = {}
    for k, y, g, r, fl in rows(D, 'engineer', s, ('kind', 'year', 'nation', 'row', 'knownFlag')):
        if r == GERM and (k == 'E' or fl == '1'): kn[g] = min(kn.get(g, 9999), int(y))
    care = {}; term = {}; doc = {}; over = 0   # mbilln_s の値は年の四半期の和＝四半期の数で割って平均にする
    for y, g, q, p1, d, c, h, cap in rows(D, 'mbilln', s, ('year', 'nation', 'quarters', 'popK', 'doctorK', 'doctorCareQ', 'healthcareQ', 'capacityQ')):
        q = int(q)
        if q > 0: care[f'{y}|{g}'] = F(c) / q * F(p1) / q; term[f'{y}|{g}'] = F(h) / q; doc[y] = doc.get(y, 0) + F(d) / q; over += y == '1783' and F(p1) > F(cap)
    o = {'quarters': len(W), 'last': max(W), 'W': {str(1783 + q // 4): v for q, v in W.items() if q % 4 == 3}, 'N': {k: sum(v) / len(v) for k, v in N.items()}, 'short': SH, 'jump': J, 'fam': fam, 'epi': ep,
         'known': kn, 'care': care, 'term': term, 'doc': doc, 'over': over, 'bad': bad[0], 'stamp': mark}
    if stamp(D, s) != mark: raise SystemExit(f'種 {s}：畳む間に生が変わった')
    if p:   # (2453) 一時の名へ書いてから置き換える
        tmp = f'{p}.tmp{os.getpid()}'
        with open(tmp, 'w', encoding='utf-8') as f: json.dump(o, f, ensure_ascii=False)
        os.replace(tmp, p)
    return s, o

def main():
    A = sys.argv[1:]; opt = {}
    for k in ('--base', '--cost', '--fold'):
        if k in A: i = A.index(k); n = 1 if k == '--fold' else 2; opt[k] = A[i + 1:i + 1 + n]; del A[i:i + 1 + n]
    MI, SI = A; BM, BS = opt.get('--base', ['D:/PoB_work/keep_2451/base_ins', 'D:/PoB_work/keep_2451/a11']); cache = opt.get('--fold', [None])[0]
    if cache: os.makedirs(cache, exist_ok=True)
    job = [(D, s, cache) for D, Z in ((BM, range(1, 11)), (BS, range(11, 21)), (MI, range(1, 11)), (SI, range(11, 21))) for s in Z]
    with Pool(int(os.environ.get('DP_POOL', '4'))) as p: R = p.map(fold, job, chunksize=1)
    B = {s: o for s, o in R[:20]}; X = {s: o for s, o in R[20:]}; T = {'main': B, 'pop': X}; SEEDS = tuple(range(1, 21)); NM = {'main': '基準', 'pop': '線 dp'}
    cut = {a: [f'{NM[a]} 種{s}：四半期 {o["quarters"]}・最後 {o["last"]}' for s, o in T[a].items() if (o['quarters'], o['last']) != (668, 667)] for a in T}; BAD = cut['main']
    if any(o['bad'] for o in B.values()): BAD.append('基準に数でない値')
    if BAD: print('決められない：' + '／'.join(BAD)); return 2
    if cut['pop']: print('線 1：線の側の走りが途中で終わっている（ほかの線は読んでいない）：' + '／'.join(cut['pop'])); return 1
    HIT = {}; READ = {}; OPEN = []; Y = str
    if any(o['bad'] for o in X.values()): HIT[1] = [f'数でない値 種{s} {o["bad"]}' for s, o in X.items() if o['bad']]
    pw = lambda a, s, y: T[a][s]['W'][Y(y)][0] / 1e5; pc = lambda a, s, y: T[a][s]['W'][Y(y)][1] / T[a][s]['W'][Y(y)][0]; so = lambda a, s, y: T[a][s]['W'][Y(y)][2]
    rat = lambda h, y, Z=SEEDS: med([h('pop', s, y) / h('main', s, y) for s in Z if h('main', s, y) > 0]); mid = lambda h, y, Z=SEEDS: med([h('pop', s, y) for s in Z]) / med([h('main', s, y) for s in Z])
    tw = lambda h: f'〔種 1〜10 {h(SEEDS[:10]):.3f}・11〜20 {h(SEEDS[10:]):.3f}〕'; P = lambda a, y: med([pw(a, s, y) for s in SEEDS])
    # 線 2（弱い版）・知った国
    kn = {(s, g): y for s in SEEDS for g, y in X[s]['known'].items()}
    w0 = {s: min((y for (z, _), y in kn.items() if z == s), default=9999) for s in SEEDS}   # その種で最初にどこかの国が知った年
    early = [(abs(v), s, k) for s in SEEDS for k, v in X[s]['term'].items() if int(k.split('|')[0]) < w0[s]]
    m = max(early, default=(0.0, 0, '-')); print(f'線 2（弱い版・年の平均）：その種で最初に知った年より前の医療の項の最大 {m[0]:.3g}（種{m[1]} {m[2]}・見た国×年 {len(early)}）')
    late = [(v, f'種{s} {k}') for s in SEEDS for k, v in X[s]['term'].items() if int(k.split('|')[0]) >= w0[s] and int(k.split('|')[0]) < kn.get((s, k.split('|')[1]), 9999) and abs(v) > 1e-12]
    print(f'　記録：最初に知った年から後、表の上では知らない国×年に項が 0 でない行 {len(late)}（州を継いだ国は、知った印の行が 2 年おきの表に遅れて出る）' + '・'.join(x for _, x in late[:6]))
    if m[0] > 1e-12: HIT[2] = [f'{m[0]:.3g} 種{m[1]} {m[2]}']
    # 線 4・5・10・r1
    print('線 4・5：世界の人口（億）' + '・'.join(f'{y} 年 {P("main", y):.2f}→{P("pop", y):.2f}' for y in YS))
    if P('pop', 1819) > 12.0: HIT[4] = [f'{P("pop", 1819):.2f}']
    v = [f'{y} 年 {P("pop", y):.2f}' for y, l in ((1819, 9.3), (1849, 9.5), (1899, 10.5)) if P('pop', y) < l]
    if v: HIT[5] = v
    # 線 6
    C = []; out = []
    for (s, g), y in sorted(kn.items()):
        v = [X[s]['care'].get(f'{y + d}|{g}') for d in (-1, 0, 1, 2)]
        if None in v or not v[0] > 0: out.append(f'種{s} {g} {y}')
        else: C.append((s, g, y, [z / v[0] for z in v[1:]]))
    half = [n for n in C if n[3][1] < .5 and n[3][2] < .5]
    print(f'線 6：知った国 {len(kn)}・数えた国 {len(C)}・戻らない国 {len(half)}（{"・".join(f"種{n[0]} {n[1]} {n[2]}" for n in half[:12]) or "無い"}）・診療の買えた量の中央 その年 {med([n[3][0] for n in C]):.2f}・翌年 {med([n[3][1] for n in C]):.2f}・翌々年 {med([n[3][2] for n in C]):.2f}' + ('・決められない（数えられる国が 4 つ未満・止めない）' if len(C) < 4 else '') + (f'・数えない国 {"、".join(out)}' if out else ''))
    if len(C) >= 4 and len(half) > len(C) / 4: HIT[6] = [f'{len(half)}/{len(C)}']
    # 線 7
    if '--cost' in opt:
        ct = [float(re.search(r'推定の計算量（1試合）: ([\d.]+) 秒', open(f, encoding='utf-8-sig').read())[1]) for f in opt['--cost']]; print(f'線 7：推定 {sum(ct) / 2:.1f} 秒（M と S11 {ct}・線 280）')
        if sum(ct) / 2 > 280: HIT[7] = [f'{sum(ct) / 2:.1f} 秒']
    else: print('線 7：--cost が無い＝読んでいない'); OPEN.append('線 7（--cost が無い＝読んでいない）')
    # 線 9
    nat = lambda a, s, y: {k.split('|')[1]: v for k, v in T[a][s]['N'].items() if k.startswith(f'{y}|')}
    def fall(a, s): p, r = nat(a, s, 1783), nat(a, s, 1819); b = [g for g in p if g in r and p[g] > 0]; d = [g for g in b if r[g] < p[g]]; return len(b), d, sum(p[g] for g in d) / sum(p[g] for g in b)
    FL = {a: {s: fall(a, s) for s in SEEDS} for a in T}
    for a in T: print(f'線 9：{NM[a]}：減る国 {"・".join(f"{len(x[1])}/{x[0]}" for x in FL[a].values())}（中央 {med([len(x[1]) for x in FL[a].values()]):g}・{tw(lambda Z: med([len(FL[a][s][1]) for s in Z]))}・線は 13 以上）・開幕の人口の割合の中央 {med([x[2] for x in FL[a].values()]):.3f}')
    for a in T:
        nm = {}
        for x in FL[a].values():
            for g in x[1]: nm[g] = nm.get(g, 0) + 1
        print(f'　{NM[a]}の減る国（種の数）：' + '、'.join(f'{g} {k}' for g, k in sorted(nm.items(), key=lambda z: -z[1])))
    # 記録：減る国の訳（事前登録の追記 2・線 13 とは別）。anchor_s の最初の行と 1819 年の最後の行を比べ、①州の数が減ったか耕地の和が .9 倍未満＝州を失った ②最初から元の人口が 0 の州を持つ ③そのほか、の順に 1 つへ入れる
    for a, Ds in (('main', (BM, BS)), ('pop', (MI, SI))):
        tot = [0, 0, 0, 0]; who = [{}, {}, {}, {}]
        for s in SEEDS:
            fst = {}; end = {}
            for q, g, rn, ar, land in rows(Ds[s > 10], 'anchor', s, ('quarter', 'nation', 'regionsN', 'anchorRegionsN', 'arableSum')):
                if 0 <= int(q) <= 147: v = (float(rn), float(ar), float(land)); fst.setdefault(g, v); end[g] = v
            for g in FL[a][s][1]:
                if g not in fst: print(f'　anchor_s に無い国 種{s} {g}'); continue
                f, e = fst[g], end[g]; k = 0 if e[0] < f[0] or e[2] < .9 * f[2] else 1 if f[1] < f[0] else 2; both = [k] + [3] * (k == 0 and f[1] < f[0])
                for i in both: tot[i] += 1; who[i][g] = who[i].get(g, 0) + 1
        print(f'　{NM[a]}の減る国の訳（国×種の和）：' + '｜'.join(f'{n} {tot[i]}（' + '、'.join(f'{g} {k}' for g, k in sorted(who[i].items(), key=lambda z: -z[1])[:8]) + '）' for i, n in enumerate(('州を失った', '元の人口が 0 の州を持つ', 'そのほか', '〔再掲〕州を失い、元の人口が 0 の州も持つ'))))
    n9 = med([len(x[1]) for x in FL['pop'].values()])
    if n9 >= 13: HIT[9] = [f'{n9:g} 国']
    v10 = {y: mid(pw, y) for y in YS}; print('線 10：世界の人口の中央どうしの比 ' + '・'.join(f'{y} 年 {v:.3f}（{tw(lambda Z, y=y: mid(pw, y, Z))}・対の比 {rat(pw, y):.3f}）' for y, v in v10.items()))
    if any(v > 1.10 for v in v10.values()): HIT[10] = [f'{y} 年 {v:.3f}' for y, v in v10.items() if v > 1.10]
    for y, l in zip(YS, (11.13, 12.00, 14.03, 14.77)):
        if P('pop', y) > l: READ.setdefault('r1', []).append(f'{y} 年 {P("pop", y):.2f}（線 {l}）')
    # 線 11
    def nr(g, y): return [X[s]['N'][f'{y}|{g}'] / B[s]['N'][f'{y}|{g}'] for s in SEEDS if f'{y}|{g}' in X[s]['N'] and f'{y}|{g}' in B[s]['N']]
    side = lambda a, g, y: [T[a][s]['N'][f'{y}|{g}'] for s in SEEDS if f'{y}|{g}' in T[a][s]['N']]; nc = lambda g, y: med(side('pop', g, y)) / med(side('main', g, y))   # 国の人口の中央どうしの比（在る種だけ・片側に 1 種も無ければ数でない値）
    v11 = {g: (nc(g, 1819), min(len(side(a, g, 1819)) for a in T)) for g in ('清', 'ロシア', '日本')}; print('線 11：1819 年の中央どうしの比 ' + '・'.join(f'{g} {v:.3f}（{n} 種・対の比 {med(nr(g, 1819)):.3f}）' for g, (v, n) in v11.items()))
    o11 = [f'{g} {v:.3f}' for g, (v, n) in v11.items() if n >= 10 and not .90 <= v <= 1.10]; few = [g for g, (v, n) in v11.items() if n < 10]
    if len(o11) >= 2: HIT[11] = o11
    elif few and len(o11) + len(few) >= 2: OPEN.append('線 11（' + '・'.join(few) + ' が 10 種に満たない）')
    v12 = {y: mid(pc, y) for y in (1849, 1899)}; print('線 12：1 人あたりの実の産出の中央どうしの比 ' + '・'.join(f'{y} 年 {v:.3f}（{tw(lambda Z, y=y: mid(pc, y, Z))}・対の比 {rat(pc, y):.3f}）' for y, v in v12.items()) + '（線 .95）')
    if any(v < .95 for v in v12.values()): HIT[12] = [f'{y} 年 {v:.3f}' for y, v in v12.items() if v < .95]
    # 記録
    print('\n年\t世界の人口（億・種の中央〔最小〜最大〕）基準\t線 dp\t比')
    for y in (1783, 1799, 1810, 1819, 1849, 1870, 1899, 1913, 1938, 1949): print(f'{y}\t' + '\t'.join(f'{P(a, y):.2f}〔{min(pw(a, s, y) for s in SEEDS):.2f}〜{max(pw(a, s, y) for s in SEEDS):.2f}〕' for a in T) + f'\t{mid(pw, y):.3f}')
    print('\n期間\t死（百万人・種の中央〔最小〜最大〕／千人あたり年）基準\t線 dp\t千人あたりの比')
    def dead(a, s, c, y0, y1): return sum(v for k, v in T[a][s][c].items() if y0 <= int(k.split('|')[0]) <= y1)
    for c, n in (('fam', '飢え'), ('epi', '疫病')):
        for y0, y1 in ERA:
            o = []; k = {}
            for a in T:
                v = [dead(a, s, c, y0, y1) for s in SEEDS]; k[a] = med([1e3 * d / sum(T[a][s]['W'][Y(y)][0] for y in range(y0, y1 + 1)) for s, d in zip(SEEDS, v)]); o.append(f'{med(v) / 1e3:.2f}〔{min(v) / 1e3:.2f}〜{max(v) / 1e3:.2f}〕／{k[a]:.4f}')
            q = k['pop'] / k['main'] if k['main'] > 0 else math.inf if k['pop'] > 0 else 1.0; print(f'{n} {y0}〜{y1}\t' + '\t'.join(o) + f'\t{q:.2f}')
            if c == 'fam' and q > 1.25: READ.setdefault('r4', []).append(f'{y0}〜{y1} 年 {q:.2f} 倍')
    jm = {a: [sum(o['jump'][i] for o in T[a].values()) for i in (0, 1)] for a in T}; print(f'\n1 四半期に産出が 100 倍以上動いた国・名目の産出が 0 の国×四半期：基準 {jm["main"]}｜線 dp {jm["pop"]}')
    if any(jm['pop'][i] > jm['main'][i] for i in (0, 1)): READ['r5'] = [f'{jm["main"]}→{jm["pop"]}']
    print('兵の和（万人・年末）と比：' + '・'.join(f'{y} 年 {med([so("main", s, y) for s in SEEDS]) / 10:.0f}→{med([so("pop", s, y) for s in SEEDS]) / 10:.0f}（{mid(so, y):.2f}）' for y in (1789, 1799, 1810, 1819, 1849, 1870, 1899, 1913, 1938, 1949)))
    print('医者（千人・年の平均の和）と比：' + '・'.join(f'{y} 年 {med([B[s]["doc"][Y(y)] for s in SEEDS]):.0f}→{med([X[s]["doc"][Y(y)] for s in SEEDS]):.0f}（{med([X[s]["doc"][Y(y)] for s in SEEDS]) / med([B[s]["doc"][Y(y)] for s in SEEDS]):.2f}）' for y in (1783, 1819, 1849, 1899, 1949)))
    for a in T:
        gs = {}; m = [int(sum(o['short'].values())) for o in T[a].values()]
        for o in T[a].values():
            for g, k in o['short'].items(): gs[g] = gs.get(g, 0) + int(k)
        print(f'払いが足りない月：{NM[a]} 在る種 {sum(k > 0 for k in m)}/20・国×月の和 {sum(m)}（種ごと {"・".join(map(str, m))}）・多い国 ' + '、'.join(f'{g} {k}' for g, k in sorted(gs.items(), key=lambda z: -z[1])[:8] if k))
    cnt = [sum(y <= 1913 for (z, _), y in kn.items() if z == s) for s in SEEDS]; fst = [min((y for (z, _), y in kn.items() if z == s), default=None) for s in SEEDS]; gk = {}
    for (s, g), y in kn.items(): gk.setdefault(g, []).append(y)
    print(f'細菌学：1913 年までに知った国の数 {"・".join(map(str, cnt))}・最初の年 {"・".join(str(y or "出ない") for y in fst)}・1 国も知らない種 {sum(y is None for y in fst)}・国ごと（種の数・年の中央）' + '、'.join(f'{g} {len(v)}・{med(v):.0f}' for g, v in sorted(gk.items(), key=lambda z: -len(z[1]))))
    print('1783 年に人口が扶養力を超える国（mbilln_s の年の平均どうし・種の中央）：' + '・'.join(f'{NM[a]} {med([o["over"] for o in T[a].values()]):g}' for a in T))
    print('4 国の人口の中央どうしの比（1819・1849・1899・1949 年）：' + '／'.join(f'{g} ' + '・'.join(f'{nc(g, y):.2f}' for y in YS) for g in ('ロシア', 'アメリカ', 'スペイン', '日本')))
    print('\n国（開幕の人口の大きい順）\t1783 年（万）\t1819÷1783 基準\t線 dp\t1819 年の比\t' + '\t'.join(f'飢え {y0}〜{y1}（千人）基準→線 dp' for y0, y1 in ERA))
    big = {}
    for s in SEEDS:
        for g, v in nat('pop', s, 1783).items(): big.setdefault(g, []).append(v)
    def g19(a, g): return [T[a][s]['N'][f'1819|{g}'] / T[a][s]['N'][f'1783|{g}'] for s in SEEDS if f'1819|{g}' in T[a][s]['N'] and f'1783|{g}' in T[a][s]['N']]
    show = lambda v: f'{med(v):.2f}〔{min(v):.2f}〜{max(v):.2f}〕{len(v)}' if v else '—0'
    famg = lambda a, g, y0, y1: med([sum(T[a][s]['fam'].get(f'{y}|{g}', 0) for y in range(y0, y1 + 1)) for s in SEEDS])
    for g in sorted(big, key=lambda g: -med(big[g])): print(f'{g}\t{med(big[g]) / 10:.0f}\t{show(g19("main", g))}\t{show(g19("pop", g))}\t{nc(g, 1819):.2f}\t' + '\t'.join(f'{famg("main", g, y0, y1):.0f}→{famg("pop", g, y0, y1):.0f}' for y0, y1 in ERA))
    if 'r1' in READ: print('★読む線 r1 が鳴った＝ロシア・アメリカ・スペイン・日本の人口を読み終えるまで採らない')
    sh = lambda Q: '／'.join(f'{k}（{"・".join(v[:6])}）' for k, v in sorted(Q.items(), key=lambda z: str(z[0]).zfill(3)))
    stop = {k: v for k, v in HIT.items() if k in (1, 2, 6, 7)}; world = {k: v for k, v in HIT.items() if k not in stop}
    print('結び：' + ('保留にする線 ' + sh(stop) if stop else '読んだ保留の線（2 の弱い版・6・7）に当たらない') + ('｜世界の数の線（記録の先頭に書いて訳を読む） ' + sh(world) if world else '｜世界の数の線（4・5・9〜12）にも当たらない') + ('｜決められない：' + '・'.join(OPEN) if OPEN else '') + ('｜止めて読む ' + sh(READ) if READ else '｜読む線 r1・r4・r5 も鳴らない'))
    return 1 if stop else 2 if OPEN else 4 if world else 3 if READ else 0
if __name__ == '__main__': sys.exit(main())
