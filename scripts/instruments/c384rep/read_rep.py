# (2413) 国のお金の束（AI は払えなくなる前に専売を 1 段上げる＋賠償は国庫に在る分だけ現金で払い、残りは国債）の合流の読み：線の M（種 1〜10）と S11（種 11〜20）を基線 m2412 と比べる。
#   python -I -X utf8 read_rep.py <線の M の生> <線の S11 の生> <M の成績表> <S11 の成績表> <畳みの置き場> [--base <基線の M の生> <基線の S11 の生> <基線の M の成績表> <基線の S11 の成績表>]
#   畳みは fold.py（畳みの置き場の base と line）。read_rep.sh が畳みと読みを 1 回で回す。畳みの印の生の道が渡した生と違えば決められない。
# 元＝E:/PoB_work/taxrep87/arms87_read.py（本番 taxrep87 の読み）。線・数え方・終了の番号・式は変えていない。替えたのは読み口（種ごとの畳み・成績表の道）と、合流に無い腕の行だけ。
# 【当て方】種 1〜10 と 11〜20 の 2 組で別に基線と比べ、〈両方の組で〉同じ物が線を越えた時に当たる（線 2・3・4・8・10）。6・7 は 20 種の和、9 は 20 種の平均、1 は 1 件で当たる。
# 【止める線】
#   1 破綻・行き詰まり・異常・数でない値・人口の帳のずれが 1 つでも（同じ木の 2 回の違い＝決定論は、この読みに無い。合流の savetest と腕 Z が見る）
#   2 世界の飢えの死（1784〜1949 年の和）が 1.12 倍を超える
#   3 世界の人口が 1849 年 .985 倍未満・1899／1913／1949 年 .97 倍未満のどれか、か、世界の食の届きが同じ 4 つの年のどれかで .995 倍未満（組の中の和の比）
#   4 国ごとの害：飢えの死（1784〜1949 年の和）が オーストリア 1.56・オスマン 1.54・フランス 1.66・ネーデルラント 2.07 倍を超える か、人口（1849・1899・1913・1949 年）が PL の表の倍率を割る
#   5 給料と値段の腕どうしの借りの和＝合流に腕が無いので読めない
#   6 9 国の〈月初の負の国庫の額÷その月の歳入〉の和が基線の .1 倍を超える ／ 7 9 国の切り下げの和（各国の通貨の額をそのまま足す）が基線の .2 倍を超える
#   8 国債の不履行が起きた種（9 国）が、各組で基線より 3 種以上多い ／ 9 推定の計算量（20 種の平均）が 280 秒を超える
#   10 arms52 の止める線の全部（arms52_read.py の関数を 1 字も変えずに呼ぶ・同じ種どうしの比の中央・両方の組）
# 【線の分け方】（登録の追記 2）保留の線＝1・9／狙いの量＝6・7（6 は乙・7 は主に乙）／世界の数だが、この回の指示が〈止める〉と名指した線＝2・3・4・8・10。どれも当たれば終了 1＝採らない。結びの行で 3 つに分けて出す。線 8 に届かない不履行は記録の先頭に書いて採る。
# 【甲が働いたか】9 国で甲が立って段が上がった決めが 0 なら、止める線の内でも終了 3（甲だけの腕が無く、線 6・7 はほぼ乙だけで内に入りうる）。立った回数は、段が変わらない決めも含む。
# 【訳を読むまで採らない】世界の飢えの死が、線 2 には当たらなくても、20 種の和で 1.12 倍を超える。甲だけの腕は合流に無い＝〈甲だけがフランスの線を両方の組で越えたら〉の決めは読めない。
# 【止めて読む】arms52 の読む線を両方の組で越えた＝終了 3（採否は決めない・報告に書く）
# 【終了の番号】0＝どれにも当たらない／3＝止める線は内・上の決めに当たった／1＝止める線のどれか／2＝決められない（列や表の欠け・違う生の畳み・基線の側の壊れ・基線の分母が 0）
# 【数え方】人口・兵・食の届き＝四半期の平均（食は人口の重み）・無くなった国は 0。飢えの死＝計器 clsflow_s（phase 0）。和の比＝10 種の和どうし。終了 0 は〈フランスに害が無い〉の証拠ではない（2 倍に届かない害はほとんど鳴らない）。
# 【意味の替わった列】cpeace_s の支払い率と賠償の列（現金÷賠償）は基線と直に比べない：賠償の表は、基線の側は〈率を掛けた後の額÷率〉で元の額へ戻して並べる。cpeace_s は S11 の束に無い＝種 1〜10 だけ。
import collections as C, csv, importlib.util, json, math, os, re, sys
sys.stdout.reconfigure(encoding='utf-8'); H = os.path.dirname(os.path.abspath(__file__)); f = float
sp = importlib.util.spec_from_file_location('r52', f'{H}/arms52_read.py'); R5 = importlib.util.module_from_spec(sp); sp.loader.exec_module(R5)
A = sys.argv[1:]; B = ['D:/PoB_work/keep_2412/base_ins', 'D:/PoB_work/keep_2412/a11', f'{H}/../../../measurements/b10_20261230_m2412_ins', f'{H}/../../../measurements/b10s11_20261230_m2412_ins']
if '--base' in A: i = A.index('--base'); B = A[i + 1:i + 5]; A = A[:i] + A[i + 5:]
if len(A) != 5 or len(B) != 4: print('決められない：渡す物は〈線の M の生・S11 の生・M の成績表・S11 の成績表・畳みの置き場〉'); sys.exit(2)
RAW = {'m': B[:2], 'kr': A[:2]}; TAB = {'m': B[2:], 'kr': A[2:4]}; FOLD = {'m': os.environ.get('REP_BASEFOLD') or A[4] + '/base', 'kr': A[4] + '/line'}; norm = lambda p: os.path.normcase(os.path.abspath(p)).replace('\\', '/')
ARMS = ('m', 'kr'); NM = {'m': '基線', 'kr': '線'}; ALL = tuple(range(1, 21)); GP = (tuple(range(1, 11)), tuple(range(11, 21))); FR = 'フランス'
N9 = (FR, 'イギリス', '清', '日本', 'ロシア', 'プロイセン', 'アメリカ', 'オーストリア', 'オスマン'); YS = (1849, 1899, 1913, 1949); PW = {1849: .985, 1899: .97, 1913: .97, 1949: .97}; FOOD = .995; FW = 1.12
FL = {'オーストリア': 1.56, 'オスマン': 1.54, FR: 1.66, 'ネーデルラント': 2.07}
PL = {'オーストリア': (.941, .896, .902, .915), 'オスマン': (.956, .955, .950, .948), FR: (.905, .896, .893, .902), 'ネーデルラント': (.707, .703, .701, .698)}; NEG = .1; DEV = .2; DFT = 3; COST = 280.0
ERA = ((1784, 1819), (1820, 1849), (1850, 1899), (1900, 1949)); WHOLE = (1784, 1949); SY = (1789, 1799, 1810, 1819, 1849, 1850, 1870, 1899, 1900, 1913, 1938, 1949); WY = (1799, 1819, *YS); era = lambda y: next((i for i, (a, b) in enumerate(ERA) if a <= y <= b), None)
BAD = []; OPEN = []; HIT = {}; READ = {}; TEXT = {'badCols', 'nation', 'cls', 'loser', 'region', 'tier', 's'}; NEED = {'fis', 'nat', 'doc', 'fam', 'reg', 'rep', 'wld', 'chk'}
rd = lambda p: open(p, encoding='utf-8', errors='replace').read(); FLAT = {a: [0, 0, 0] for a in ARMS}; CO = {a: [] for a in ARMS}; NAN = C.Counter(); NCOL = {a: [] for a in ARMS}; OVER = C.Counter(); RED = {a: set() for a in ARMS}
# 種ごとに畳んだ数（読みながら足す＝表の行は持たない）
V = {a: C.defaultdict(float) for a in ARMS}   # (名, 種, 国など…) → 和
JH = []; REP = {a: [] for a in ARMS}; SUM52 = {a: {} for a in ARMS}; NEWS = {a: C.defaultdict(set) for a in ARMS}
def take(a, t, x):
    v, s, n, y = V[a], int(x['s']), x.get('nation'), int(x['year']) if 'year' in x else None
    if t == 'nat':
        if y in WY or y in SY: v['pop', s, n, y] += x['popK'] * x['quarters'] / 4; v['sold', s, n, y] += x['soldK'] * x['quarters'] / 4
        if y in (1849, 1899, 1949): v['debt', s, n, y] += x['debtEnd']
        v['hitAll', s, n] += x['hits']; v['t3All', s, n] += x['tier3'] + x['tier4']
        if y >= 1784:
            for c in ('hits', 'tier3', 'tier4', 'tierUp', 'tierDown', 'shortMonths'):
                if x[c]: v[c, s, n] += x[c]; v[c + 'E', s, n, era(y)] += x[c]
    elif t == 'fis':
        for c in ('devalued', 'borrowed', 'negMonths', 'negShare', 'negNoRev', 'shortMonths'): v['f.' + c, s, n] += x[c]
        if x['defaults'] > 0: NEWS[a]['dft'].add((s, n))
        if x['shortMonths'] > 0 and y >= 1784: NEWS[a]['short'].add((s, n))
        if x['devalued'] > .3 * x['revenue'] > 0: v['f.dev30', s, n] += 1
    elif t == 'doc':
        if y >= 1784:
            for c in ('doctorsK', 'careMade', 'capacityK'): v[c, s, n] += x[c]
    elif t == 'fam':
        if y >= 1784:
            e = era(y); v['fam', s, n, e] += x['famineK']; v['fam', s, None, e] += x['famineK']; v['cls', s, None, x['cls']] += x['famineK']
            if n in FL: v['clsE', s, n, x['cls'], e] += x['famineK']; v['dec', s, n, y // 10 * 10] += x['famineK']
    elif t == 'reg':
        if y >= 1784: v['reg', s, n, x['region'], x['tier'] == 'Colonial'] += x['famineK']
    elif t == 'wld':
        y = 1783 + int(x['q']) // 4; NEWS[a]['q', s].add(int(x['q'])); v['wp', s, y] += x['popK'] / 4; v['wf', s, y] += x['foodPop'] / 4; v['ws', s, y] += x['soldK'] / 4
    elif t == 'hit': JH.append((s, int(x['q']), n, x['formula'], x['short'], x['up']))
    elif t == 'rep': REP[a].append((s, x['loser'], x['claimOrOld'], x['moved'], x['payFirst']))
    if t in ('nat', 'fis'):
        NEWS[a][t, s].add(y)
        if t == 'fis' and y == 1783: NEWS[a]['open', s].add(n)
def band(a, i):
    """成績表と .cost：10 種の束の先頭の数"""
    p = TAB[a][i]
    if not (os.path.exists(p) and os.path.exists(p + '.cost')): BAD.append(f'{p} か .cost が無い'); return
    b, c = rd(p), rd(p + '.cost'); e = lambda p, t: (lambda m: m[1] if m else None)(re.search(p, t)); v = [e(r'破綻（未完走）: (\d+)/10\b', b), e(r'デッドロック発生: (\d+)/10\b', b), e(r'異常総数: (\d+)', b)]; q = e(r'推定の計算量（1試合）: ([\d.]+) 秒', c)
    if None in v or q is None or '=== ゲート0' not in b: BAD.append(f'{p} の成績表か計算量の行が無い'); return
    if f'seeds {1 + 10 * i}..{10 + 10 * i}' not in c: BAD.append(f'{p}.cost の種が違う')
    FLAT[a] = [x + int(y) for x, y in zip(FLAT[a], v)]; CO[a].append(f(q)); RED[a] |= {m.strip() for m in re.findall(r'^ +★赤 ([^:：]+)[:：]', b[b.index('=== ゲート0'):], re.M)}
    for l in [l for l in b.split('\n') if l.startswith('異常の行')][:5]: print('   ', NM[a], l[:200])
def seed(a, s):
    d = f'{FOLD[a]}/s{s}'; i = (s - 1) // 10
    try: k = json.load(open(f'{d}/fold.done', encoding='utf-8'))
    except (OSError, ValueError): BAD.append(f'{NM[a]} 種 {s}：畳みが無い'); return
    if k.get('raw') != norm(RAW[a][i]): BAD.append(f'{NM[a]} 種 {s}：違う生の畳み（{k.get("raw")}）'); return
    try:
        for t in ('chk', 'nat', 'fis', 'doc', 'fam', 'reg', 'rep', 'wld', *(('hit',) if a == 'kr' else ())):
            with open(f'{d}/{t}.tsv', encoding='utf-8') as q:
                r = csv.reader(q, delimiter='\t'); h = next(r)
                for w in r:
                    if len(w) != len(h): raise ValueError(f'{t} に欠けた行')
                    x = {k: (u if k in TEXT else f(u)) for k, u in zip(h, w)}; w = [k for k, u in x.items() if k not in TEXT and not math.isfinite(u) and k != 'minTreasuryAtClaim']
                    if int(x['s']) != s: raise ValueError(f'{t} に種 {x["s"]}')
                    if w: NAN[a] += len(w); NCOL[a] += w; x.update({k: 0.0 for k in w})
                    if t == 'chk':
                        if (x['lastQ'], x['quarters'], x['fisMonths']) != (667, 668, 2003): raise ValueError('長さが足りない')
                        NEWS[a]['chk'].add(s); NAN[a] += int(x['badN']); NCOL[a] += [x['badCols']] * (x['badN'] > 0)
                    else: take(a, t, x)
        R5.BAD.clear(); T = {t: R5.table(f'{d}/x_{t}.tsv', t) for t in ('wld', 'nat', 'cls', 'svc', 'close')}; k = T['close'].get(s, {}).get(())
        if not k or k['lastQ'] != 667 or any((y, u) not in T['nat'].get(s, {}) for y in range(1783, 1950) for u in N9) or not T['svc'].get(s): BAD.append(f'{NM[a]} 種 {s}：arms52 の表の欠け'); return
        NAN[a] += int(k['nonfinite']); NCOL[a] += ['arms52 の表'] * (k['nonfinite'] > 0); OVER[a] += int(k['over']); SUM52[a][s] = R5.summary(T, s); BAD.extend(f'{NM[a]} 種 {s}：{x}' for x in R5.BAD[:3])
    except (OSError, KeyError, ValueError, StopIteration, ZeroDivisionError) as q: BAD.append(f'{NM[a]} 種 {s}：{q!r}')
for a in ARMS:
    for i in (0, 1): band(a, i)
    for s in ALL: seed(a, s)
if not BAD:
    for a in ARMS:
        if NEWS[a]['chk'] != set(ALL): BAD.append(f'{a}：種が足りない {sorted(set(ALL) - NEWS[a]["chk"])}')
        for s in ALL:
            if NEWS[a]['q', s] != set(range(668)): BAD.append(f'{a} 種 {s}：世界の表に四半期の欠け')
            BAD += [f'{a} 種 {s}：{t} に無い年' for t in ('nat', 'fis') if NEWS[a][t, s] != set(range(1783, 1950))]
            if set(N9) - NEWS[a]['open', s]: BAD.append(f'{a} 種 {s}：財政の表に開幕の国が無い {sorted(set(N9) - NEWS[a]["open", s])}')
    if any(FLAT['m']) or NAN['m'] or OVER['m']: BAD.append(f'基線の側の壊れ {FLAT["m"]}・数でない値 {NAN["m"]}・人口の帳 {OVER["m"]}')
    if len(JH) != sum(v for k, v in V['kr'].items() if k[0] == 'hitAll' and k[2] in N9): BAD.append(f'甲の決めの表 {len(JH)} 行と、国の表の甲が立った四半期の数が違う')
if BAD: print('決められない：' + '／'.join(BAD[:30])); print('結び：決められない'); sys.exit(2)
print('〔破綻・行き詰まり・異常〕と数でない値と人口の帳のずれ：' + '｜'.join(f'{NM[a]} {FLAT[a]}・{NAN[a]}・{OVER[a]}' for a in ARMS) + '｜硬性の門の赤：' + '｜'.join(f'{NM[a]} {sorted(RED[a]) or "無し"}' for a in ARMS))
for a in ('kr',):
    if any(FLAT[a]) or NAN[a] or OVER[a]: HIT.setdefault(1, []).append(f'{NM[a]} の破綻・行き詰まり・異常 {FLAT[a]}・数でない値 {NAN[a]} {sorted(set(NCOL[a]))[:3]}・人口の帳 {OVER[a]}')
# ---- 物差し
div = lambda p, q: p / q if q > 0 else (math.inf if p > 0 else 1.0); sh = lambda v: f'{v:.3f}'; sm = lambda a, c, S, *k: math.fsum(V[a].get((c, s, *k), 0.0) for s in S)
fam = lambda a, g, S=ALL, e=None: math.fsum(sm(a, 'fam', S, g, i) for i in (range(4) if e is None else (e,))); many = lambda a, c, G, S=ALL: math.fsum(sm(a, c, S, g) for g in G)
NAT = sorted({k[2] for a in ARMS for k in V[a] if k[0] in ('hits', 'tier3', 'tier4', 'tierUp', 'tierDown', 'shortMonths', 'fam', 'f.borrowed') and k[2]}); COSTM = {a: math.fsum(CO[a]) / len(CO[a]) for a in ARMS}
def pair(o, H, n, name, w, over, show='', fmt=sh):
    """2 組の比 w を線に当てる：両方の組で越えたら当たり・片方だけは △"""
    b = [over(x) for x in w]; o.append(('★ ' if all(b) else '△ ' if any(b) else '　 ') + f'線 {n} {name} ' + '・'.join(fmt(x) for x in w) + show)
    if all(b): H.setdefault(n, []).append(name + ' ' + '・'.join(fmt(x) for x in w))
def nation4(a, o, H, only=None):
    for g, l in FL.items():
        if only and g != only: continue
        pair(o, H, 4, f'{g} の飢えの死', [div(fam(a, g, S), fam('m', g, S)) for S in GP], lambda x: x > l, f'（線 {l} 超・20 種 {fam("m", g):.1f}→{fam(a, g):.1f} 千人）')
        for y, p in zip(YS, PL[g]): pair(o, H, 4, f'{g} の人口 {y} 年', [div(sm(a, 'pop', S, g, y), sm('m', 'pop', S, g, y)) for S in GP], lambda x: x < p, f'（線 {p} 未満）')
def judge(a, H):
    o = []; pair(o, H, 2, '世界の飢えの死', [div(fam(a, None, S), fam('m', None, S)) for S in GP], lambda x: x > FW, f'（線 {FW} 超）')
    for y in YS:
        w = [sm(a, 'wp', S, y) / sm('m', 'wp', S, y) for S in GP]; pair(o, H, 3, f'世界の人口 {y} 年', w, lambda x: x < PW[y], f'（線 {PW[y]} 未満）')
        pair(o, H, 3, f'食の届き {y} 年', [sm(a, 'wf', S, y) / sm(a, 'wp', S, y) / (sm('m', 'wf', S, y) / sm('m', 'wp', S, y)) for S in GP], lambda x: x < FOOD, f'（線 {FOOD} 未満）', lambda x: f'{x:.4f}')
    nation4(a, o, H)
    for n, c, l, t in ((6, 'f.negShare', NEG, '月初の負の国庫÷歳入 の和（9 国・20 種の和）'), (7, 'f.devalued', DEV, '切り下げの和（9 国・20 種の和）')):
        b, u = many('m', c, N9), many(a, c, N9); o.append(('★ ' if b > 0 and u > l * b else '　 ') + f'線 {n} {t} {b:.4g}→{u:.4g}（m の {sh(div(u, b))} 倍・線 {l} 超）')
        if not b > 0: OPEN.append(f'線 {n}（基線の側が 0）') if a == 'kr' else None
        elif u > l * b: H[n] = [f'{t} m の {sh(u / b)} 倍']
    d = {x: [len({s for s, g in NEWS[x]['dft'] if g in N9 and s in S}) for S in GP] for x in ('m', a)}; pair(o, H, 8, '不履行の在る種の増え（9 国）', [p - q for p, q in zip(d[a], d['m'])], lambda x: x >= DFT, f'（線 {DFT} 種以上・基線 {d["m"]}→{d[a]}）', lambda x: f'{x:+d}')
    o.append(('★ ' if COSTM[a] > COST else '　 ') + f'線 9 推定の計算量 {COSTM["m"]:.1f}→{COSTM[a]:.1f} 秒（線 280 超）')
    if COSTM[a] > COST: H[9] = [f'{COSTM[a]:.1f} 秒']
    return o
def lines52(a, H, R):
    L = [R5.lines([SUM52[a][s] for s in S], [SUM52['m'][s] for s in S]) for S in GP]; o = []
    for kind, T, n in (('止', H, 10), ('読', R, 'arms52 の読む線')):
        for k in L[0]:
            if L[0][k][0] != kind: continue
            b = [x[k][1] for x in L]
            if all(b): T.setdefault(n, []).append(k)
            if kind == '止' or any(b): o.append(('★ ' if all(b) else '△ ' if any(b) else '　 ') + (f'線 10 ' if kind == '止' else '読む線 ') + k + '：' + ' ｜ '.join(x[k][2] for x in L))
    return o
print('\n【止める線】線÷基線 m2412（種 1〜10・種 11〜20。★＝当たり・△＝片方の組だけ）'); print('\n'.join(judge('kr', HIT))); print('　 線 5 イギリスとオスマンの借りの和（給料と値段の腕どうし）＝この 3 腕では読めない'); print('\n'.join(lines52('kr', HIT, READ)))
print('　 〈甲だけがフランスの線を両方の組で越えたら訳を読むまで採らない〉の決め＝甲だけの腕が無いので読めない')
S20 = div(fam('kr', None), fam('m', None)); F2 = S20 > FW and 2 not in HIT; print(('\n★ ' if S20 > FW else '\n　 ') + f'世界の飢えの死・20 種の和（線） {sh(S20)}（{FW} 超なら、線 2 に当たらなくても訳を読むまで採らない）')
if F2: READ['世界の飢えの死が 20 種の和で線を越えた'] = [sh(S20)]
UP = sum(x[5] for x in JH)
def jh(L): K = [x for x in L if x[4] >= 0]; b = sum(x[4] for x in K); return f'立った決め {len(L)}・段が上がった {sum(x[5] for x in L):g}・続く 3 か月に本当に足りない月が在った {b:g}/{len(K)}（{100 * b / len(K):.0f}%）・式を引き直しても足りない {sum(x[3] for x in K):g}/{len(K)}' if K else f'立った決め {len(L)}・段が上がった {sum(x[5] for x in L):g}・割合は数えられない'
print(('★ ' if not UP else '　 ') + '甲が働いたか（9 国・種 1〜20）：' + jh(JH) + '。段を上げた後の数なので、基線の 79%（302 のうち 240）より低くなりうる')
for g in N9:
    if L := [x for x in JH if x[2] == g]: print(f'　　 {g}：在る種 {len({x[0] for x in L})}・{jh(L)}')
if not UP: READ['甲で段が上がった決めが 0（甲が働いていない）'] = ['0']
# ---- 必ず並べる
three = lambda h: '\t'.join(h(a) for a in ARMS); bar = '\t'.join(NM[a] for a in ARMS)
print('\n【必ず並べる】飢えの死（千人・20 種の和）：世界と国ごと × 期間'); print('国\t期間\t' + bar + '\t線÷基線')
G = sorted({k[2] for a in ARMS for k in V[a] if k[0] == 'fam' and k[2]}, key=lambda n: -max(fam(a, n) for a in ARMS)); show = [None, *G[:14], *[g for g in (*N9, 'ネーデルラント', '教皇領', 'ジェノヴァ') if g not in G[:14]]]
for g in show:
    for e in (None, *range(4)): v = [fam(a, g, ALL, e) for a in ARMS]; w = WHOLE if e is None else ERA[e]; print(f'{g or "世界"}\t{w[0]}〜{w[1]}\t' + '\t'.join(f'{x:.1f}' for x in v) + f'\t{div(v[1], v[0]):.2f}')
print('種ごとの世界の和：' + '｜'.join(f'{NM[a]} ' + '・'.join(f'{fam(a, None, (s,)):.0f}' for s in ALL) for a in ARMS))
cl = {c: [sm(a, 'cls', ALL, None, c) for a in ARMS] for c in {k[3] for a in ARMS for k in V[a] if k[0] == 'cls'}}; print('階級ごと（世界）：' + '、'.join(f'{c} ' + '→'.join(f'{x:.0f}' for x in v) for c, v in sorted(cl.items(), key=lambda z: -max(z[1]))[:8]))
up = sorted(((g, fam('m', g), fam('kr', g)) for g in G), key=lambda z: z[1] - z[2])[:8]; print('線で増えた国（千人）：' + '、'.join(f'{g} {b:.1f}→{c:.1f}' for g, b, c in up if c > b))
print('\n【訳を読む材料】線 4 を置いた 4 国の飢えの死（千人・20 種の和・基線→線）')
for g in FL:
    print(f'{g}：種ごと ' + '｜'.join(f'{NM[a]} ' + '・'.join(f'{fam(a, g, (s,)):.1f}' for s in ALL) for a in ARMS))
    print('　自国で甲が立った四半期・種ごと（1783 年から・基線は計器が無いので 0） ' + '｜'.join(f'{NM[a]} ' + '・'.join(f'{sm(a, "hitAll", (s,), g):g}' for s in ALL) for a in ARMS)); print('　専売 3 段目以上の四半期・種ごと ' + '｜'.join(f'{NM[a]} ' + '・'.join(f'{sm(a, "t3All", (s,), g):g}' for s in ALL) for a in ARMS))
    for a in ('kr',):
        w = {s: div(fam(a, g, (s,)), fam('m', g, (s,))) for s in ALL}; u = [s for s in ALL if w[s] > 1]; hs = [s for s in ALL if sm(a, 'hitAll', (s,), g)]; z = sorted(w.values()); mx = max(ALL, key=lambda s: fam(a, g, (s,)))
        print(f'　{NM[a]}÷基線：増えた種 {len(u)}/20・種ごとの比の中央 {(z[9] + z[10]) / 2:.2f}・自国で甲が立った種 {len(hs)}（そのうち増えた種 {len(set(u) & set(hs))}）・一番大きい種 {mx} が和の {100 * div(fam(a, g, (mx,)), fam(a, g)):.0f}%')
    ds = sorted({k[3] for a in ARMS for k in V[a] if k[0] == 'dec' and k[2] == g}); print('　10 年ごと ' + '、'.join(f'{y} 年代 ' + '→'.join(f'{sm(a, "dec", ALL, g, y):.1f}' for a in ARMS) for y in ds))
    cs = sorted({k[3:5] for a in ARMS for k in V[a] if k[0] == 'clsE' and k[2] == g}, key=lambda c: -max(sm(a, 'clsE', ALL, g, *c) for a in ARMS))[:6]; print('　階級と期間 ' + '、'.join(f'{c} {ERA[e][0]}〜{ERA[e][1]} ' + '→'.join(f'{sm(a, "clsE", ALL, g, c, e):.1f}' for a in ARMS) for c, e in cs))
    rs = sorted({k[3:5] for a in ARMS for k in V[a] if k[0] == 'reg' and k[2] == g}, key=lambda c: -max(sm(a, 'reg', ALL, g, *c) for a in ARMS))[:8]; print('　州 ' + '、'.join(f'{r}{"（植民地）" if c else ""} ' + '→'.join(f'{sm(a, "reg", ALL, g, r, c):.1f}' for a in ARMS) for r, c in rs))
print('\n【必ず並べる】切り下げ・借り・月初の負の国庫・足りない月（9 国・20 種の和・各国の通貨）'); print('国\t数\t' + bar)
for g in (N9, *((n,) for n in N9)):
    for c, n in (('devalued', '切り下げ'), ('dev30', '切り下げが歳入の 3 割を超えた国×年'), ('borrowed', '借り'), ('negMonths', '負で始まる月'), ('negShare', '負の額÷歳入の和'), ('shortMonths', '足りない月')): print(f'{"9 国の和" if len(g) > 1 else g[0]}\t{n}\t' + three(lambda a: f'{many(a, "f." + c, g):.4g}'))
two = ('イギリス', 'オスマン'); print('負の月のうち歳入が正でなくて数えられない月：' + three(lambda a: f'{many(a, "f.negNoRev", N9):g}') + '｜イギリスとオスマンの借りの和の比：' + '・'.join(f'{NM[a]} ' + sh(div(many(a, 'f.borrowed', two), many('m', 'f.borrowed', two))) for a in ('kr',)))
print('足りない月の在る種（9 国・イギリス・オスマン）：' + three(lambda a: '・'.join(str(len({s for s, g in NEWS[a]['short'] if g in Q})) for Q in (N9, ('イギリス',), ('オスマン',)))))
top = lambda a, c, k=8: '、'.join(f'{g} {v:g}' for g, v in sorted(((g, sm(a, c, ALL, g)) for g in NAT), key=lambda z: -z[1])[:k] if v); print('全ての国の足りない月：' + '｜'.join(f'{NM[a]} {many(a, "shortMonths", NAT):g}（{top(a, "shortMonths")}）' for a in ARMS))
print('不履行の在った国（全ての国）：' + '｜'.join(f'{NM[a]} ' + ('、'.join(f'種{s} {g}' for s, g in sorted(NEWS[a]['dft'])[:20]) or '無し') for a in ARMS))
print('\n【必ず並べる】兵の和（千人・20 種の平均）と基線との比（種 1〜10・種 11〜20）'); print('年\t世界 ' + bar + '\t線÷基線\t英米オスマン（線÷基線）')
for y in SY:
    r = lambda a, h: '・'.join(sh(div(h(a, S), h('m', S))) for S in GP); W3 = lambda a, S: math.fsum(sm(a, 'sold', S, g, y) for g in ('イギリス', 'アメリカ', 'オスマン')); w = lambda a, S: sm(a, 'ws', S, y); print(f'{y}\t' + three(lambda a: f'{w(a, ALL) / 20:.0f}') + f'\t{r("kr", w)}\t{r("kr", W3)}')
print('\n【必ず並べる】甲が立った四半期（1784 年から・20 種の和）・専売 3 段目・4 段目以上の四半期（国ごと・全ての国）。基線の列は計器の口が無く、いつも 0')
names = sorted((g for g in NAT if any(sm(a, c, ALL, g) for a in ARMS for c in ('hits', 'tier4'))), key=lambda g: -max(sm(a, 'hits', ALL, g) + sm(a, 'tier4', ALL, g) for a in ('kr',))); print('　\t甲が立った ' + bar + '\t3 段目 ' + bar + '\t4 段目以上 ' + bar)
for n, g in (('全ての国', NAT), ('9 国', N9), *((g, (g,)) for g in names[:25])): print(f'{n}\t' + '\t'.join(three(lambda a: f'{many(a, c, g):g}') for c in ('hits', 'tier3', 'tier4')))
print(f'ほかに立った国 {max(0, len(names) - 25)}・段の上げ／下げの回数（全ての国）：' + '｜'.join(f'{NM[a]} {many(a, "tierUp", NAT):g}／{many(a, "tierDown", NAT):g}' for a in ARMS))
for g in (*FL, 'イギリス'): print(f'{g}：期間ごとの 3 段目以上の四半期 ' + '、'.join(f'{b[0]}〜{b[1]} ' + '→'.join(f'{sm(a, "tier3E", ALL, g, e) + sm(a, "tier4E", ALL, g, e):g}' for a in ARMS) for e, b in enumerate(ERA)))
print('\n【必ず並べる】甲が立った国の、医者の数・診療の量・扶養力（1784〜1949 年の和の 線÷基線）と人口'); print('国\t医者\t診療\t扶養力\t人口 1849\t人口 1949')
for g in [g for g in names if sm('kr', 'hits', ALL, g)][:20]: print(f'{g}\t' + '\t'.join(f'{div(sm("kr", c, ALL, g), sm("m", c, ALL, g)):.2f}' for c in ('doctorsK', 'careMade', 'capacityK')) + '\t' + '\t'.join(f'{div(sm("kr", "pop", ALL, g, y), sm("m", "pop", ALL, g, y)):.2f}' for y in (1849, 1949)))
print('\n【必ず並べる】賠償（敗者の通貨・種 1〜10 の和＝cpeace_s は S11 の束に無い）：回数・賠償の額・現金・国債に回った額')
def reps(a, g):
    w = [z for z in REP[a] if z[1] in g and z[4] >= 0]; return len(w), math.fsum(z[2] if a == 'kr' else (z[3] / z[4] if z[4] > 0 else 0.0) for z in w), math.fsum(z[3] for z in w)   # 基線の列は支払い率を掛けた後の額＝率で戻す・率 0 の行は 0
for g in (N9, *((n,) for n in N9)): v = {a: reps(a, g) for a in ARMS}; print(f'{"9 国の和" if len(g) > 1 else g[0]}\t' + three(lambda a: f'{v[a][0]} 回・{v[a][1]:.4g}・{v[a][2]:.4g}・{v[a][1] - v[a][2]:.4g}'))
print('9 国の年末の国債（1849・1899・1949 年・20 種の和の 線÷基線）：' + '、'.join(f'{g} ' + '・'.join(f'{div(sm("kr", "debt", ALL, g, y), sm("m", "debt", ALL, g, y)):.2f}' for y in (1849, 1899, 1949)) for g in N9))
print('\n世界の人口（億・20 種の平均）：' + '・'.join(f'{y} 年 ' + '→'.join(f'{sm(a, "wp", ALL, y) / 20e5:.2f}' for a in ARMS) for y in WY))
print('\n予言（決めには使わない・事前登録 m2413_20261230_prereg_rep.txt の [5]）')
def row(n, v, lo, hi): print(f'{n}｜{v:.3f}（{lo}〜{hi}）→{"内" if lo <= v <= hi else "外れ"}')
r9 = lambda c: div(many('kr', c, N9), many('m', c, N9))
row('甲が立つ四半期（9 国・20 種の和）', many('kr', 'hits', N9), 5, 60); row('専売 4 段目以上の四半期（9 国・20 種の和）', many('kr', 'tier4', N9), 0, 45); row('負の国庫÷歳入 の和÷基線', r9('f.negShare'), 0, .05); row('切り下げの和÷基線', r9('f.devalued'), 0, .05); row('世界の飢えの死÷基線', div(fam('kr', None), fam('m', None)), .95, 1.12)
for y in (1849, 1899, 1949): row(f'世界の人口 {y} 年÷基線', sm('kr', 'wp', ALL, y) / sm('m', 'wp', ALL, y), .99, 1.01)
row('フランスの飢えの死÷基線', div(fam('kr', FR), fam('m', FR)), .8, 2.0); row('不履行の在る種（9 国）の増え', len({s for s, g in NEWS['kr']['dft'] if g in N9}) - len({s for s, g in NEWS['m']['dft'] if g in N9}), -2, 2); row('計算の時間の増え（秒・揺れる機械の上の数）', COSTM['kr'] - COSTM['m'], -3.3, 3.3)
st = lambda T: '／'.join(f'{k}（{"・".join(v[:6])}{f" ほか {len(v) - 6}" if len(v) > 6 else ""}）' for k, v in sorted(T.items(), key=lambda z: str(z[0]).zfill(3)))
print('終了 0 でも〈フランスに害が無い〉とは書かない：上の【訳を読む材料】の、増えた種の数と種ごとの比の中央を報告に書く')
CLS = (('保留の線', (1, 9)), ('狙いの量', (6, 7)), ('世界の数・この回の指示が止めると名指した線', (2, 3, 4, 8, 10))); print('当たった線の分け：' + ('｜'.join(f'{t} ' + '・'.join(str(n) for n in g if n in HIT) for t, g in CLS if set(g) & set(HIT)) or '無し'))
print('結び：' + ('当たった線 ' + st(HIT) if HIT else '止める線に当たらない（線 5 は読めない）') + ('｜決められない：' + '・'.join(OPEN) if OPEN else '') + ('｜★訳を読むまで採らない' if F2 else '') + ('｜止めて読む ' + st(READ) if READ else '')); sys.exit(1 if HIT else 2 if OPEN else 3 if READ else 0)
