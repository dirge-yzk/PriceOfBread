# (2393) c379ob 貿易の買う量の線の、世界の門の読み手（元＝E:/PoB_work/overbuy67/arms67_read.py。比べる相手を keep_2384 から keep_2392 へ替えた。止める線の数は設計 root1229_overbuy.md §8・§17 のまま 1 つも動かしていない）。決めは全て〈AI の推奨・確認待ち〉。事前登録＝measurements/m2393_20261229_prereg_ob.txt
#   畳む（先に・種 1〜10 と 11〜20 を別々に）：python -I -X utf8 post_ob.py <生の置き場> <先> 1,2,…,10
#   読む：python -I -X utf8 read_ob.py <基線を畳んだ置き場,…> <線を畳んだ置き場,…> [--cost=<素の .cost>,<M の .cost>,<S11 の .cost>] [--rep-base=<基線 M,S11 の成績表> --rep-line=<線 M,S11 の成績表>]（(2396) 前の --rep=甲:乙 は、ドライブの字の後で割れて落ちたので 2 つへ分けた）
#   見込み：python -I -X utf8 read_ob.py --pre <基線を畳んだ置き場,…> [<別の基線を畳んだ置き場,…>]   （基線だけで、効きの無い時と在る時に鳴る率を出す）
# 【畳み方】同じ種どうしの比（④の届かなかった割合は差）を作り、20 種の中央の 1 つの数で読む。種 1〜10・11〜20 の中央と、和どうしの比は並べるだけ。README の〈同じ番号の種を対にしない〉とは違う（段 0 と本番の決まりを変えないため。鳴る率は、別の種どうしの対で出す）。
# 【札】止め＝鳴ったら入れない：⑤ 推定の計算量が 280.0 秒を超える／壊れ（数でない値・1 四半期 1e10 倍）。
#   狙い＝外れたら採らない：商人の手取りが 0 以下の月の割合（merch_s の 2 か月目）が 0.5 倍以下に下がらない。
#   世界＝鳴ったら訳を読み、記録の先頭に書いて採る：③ 世界の輸入の 10 年の点（17 点・第 4 四半期の終わりの 1 か月・基準の値段の重み）が 0.90 倍未満の点が 3 つ以上／④ 届かなかった割合が ＋1 ポイントを超える 10 年が 3 つ以上、または 1850・1900・1949 年の世界の人口のどれかが 0.97 倍未満（③④は設計 §8 の止める線。世界の数なので、README_線の担当 §2 に合わせて走りの前に名乗り直した＝事前登録の追記 2。数は動かしていない）／人口 0.985 倍未満か 1.05 倍超／産出 0.95 倍未満／輸入の量の 10 年の和（全部の月・重みなし）0.90 倍未満が 3 つ以上／飢えの死 1.25 倍超。
#   --cost= に 3 本（素・M・S11）がそろわなければ終了 2（計算量の線を読まずに通さない）。
# 【終了の番号】1＝止めか狙いか壊れ／2＝決められない（表の欠け・基線の側の壊れ）／3＝世界の行が鳴った／0＝どれも鳴らない。
import collections as C, math, os, random, re, statistics as st, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from post_ob import HEAD, N9
SEEDS = range(1, 21); NEED = 1.1
PT = tuple(range(1790, 1951, 10)); DEC = tuple(range(1780, 1950, 10)); PY = (1850, 1900, 1949); GY = (1820, 1850, 1900, 1949); STAPLE = ('パン', '米', '野菜', 'ジャガイモ', 'トウモロコシ')
TH = {'輸': .90, '点数': 3, '欠': 1.0, '人': .97, '秒': 280.0, '人読': .985, '人上': 1.05, '産': .95, '飢': 1.25, '商': .5}
BAD = []; BROKE = []; bad = BAD.append
REF = {"鉄鉱石": 0.54, "石炭": 0.54, "銅鉱": 0.54, "鉛鉱": 0.54, "金": 0.54, "硫黄": 0.54, "塩": 0.54, "石灰石": 0.54, "珪砂": 0.54, "粘土": 0.54, "原油": 0.54, "木": 0.54, "綿花": 0.54, "麻": 0.54, "生糸": 0.54, "麦": 0.54, "果実": 0.54, "染料": 0.54, "葉煙草": 0.54, "畜産": 0.54, "漁獲": 0.54, "生ゴム": 0.54, "パーム油": 0.54, "象牙": 0.54, "サトウキビ": 0.54, "カカオ": 0.54, "香辛料": 0.54, "鉄": 1.4300000000000002, "鋼": 2.185, "銅": 1.295, "鉛": 1.295, "セメント": 1.1600000000000001, "ガラス": 1.2475, "硫酸": 1.1600000000000001, "火薬": 1.025, "製材": 0.8660000000000001, "綿布": 0.8660000000000001, "帆布": 0.8660000000000001, "羊毛": 0.5960000000000001, "毛織物": 0.9220000000000002, "絹織物": 0.8660000000000001, "革": 0.7310000000000001, "小麦粉": 0.776, "肉": 1.5410000000000001, "砂糖": 0.8660000000000001, "ゴム": 1.0010000000000001, "機械": 4.3149999999999995, "蒸気機関": 3.8962499999999998, "線路": 2.511, "衣料": 0.8940000000000001, "高級衣料": 1.1245, "家具": 0.9417500000000001, "高級家具": 1.1105, "紙": 1.32475, "パン": 0.9770000000000001, "加工肉": 2.108, "干物": 2.0085, "缶詰": 1.5890000000000002, "酒": 0.5960000000000001, "ワイン": 0.907875, "灯油": 0.7310000000000001, "煙草": 0.8660000000000001, "革製品": 0.9615, "陶磁器": 0.7310000000000001, "石鹸": 0.9535, "チョコレート": 1.0290000000000001, "茶": 0.54, "コーヒー": 0.54, "防水布": 1.2595, "医薬品": 0.461, "キニーネ": 0.8860000000000001, "電化製品": 2.4121875, "火砲": 4.077344999999999, "小銃": 1.9834, "弾薬": 1.486, "帆船": 1.6250000000000002, "汽船": 2.771125, "軍艦": 4.053672499999999, "電力": 1.239375, "機関車": 3.430625, "宝飾": 0.907875, "時計": 1.67475, "楽器": 0.8940000000000001, "アヘン": 0.54, "労働力": 0.5, "教育": 0.6, "医療": 0.6, "行政": 0.6, "ソーダ灰": 1.4300000000000002, "高度労働力": 0.8, "農業労働力": 0.5, "米": 0.78, "金鶏樹皮": 0.54, "機関銃": 4.718749999999999, "装甲艦": 7.3847974999999995, "チーズ": 0.5960000000000001, "野菜": 0.54, "肥料": 0.8860000000000001, "飼料": 0.5960000000000001, "上下水道": 0.6, "書籍": 0.988375, "ガス": 0.5960000000000001, "建造物": 1.3270000000000002, "ジャガイモ": 0.54, "トウモロコシ": 0.54, "硝石": 0.54, "毛皮": 0.54, "銀": 0.54, "グアノ": 0.54, "戦車": 6.979922499999999, "弩級戦艦": 12.1172975, "家事奉仕": 0.6, "内燃機関": 4.732499999999999, "住居": 0.8940000000000001, "馬": 0.8940000000000001, "自転車": 2.7475, "軍用機": 4.403312499999999, "自動車": 4.034999999999999, "化学兵器": 1.17584375, "新聞": 2.067125, "ラジオ": 2.61084375, "冷蔵庫": 2.8885}   # 財の基準の値段（(2393) 輸入の点の重み・元の読み手の refprice.json と同じ値）
def num(x):
    try: return float(x)
    except (TypeError, ValueError): return math.nan
def load(P, who, put):
    X = {}
    for D in P.split(','):
        T = C.defaultdict(lambda: {t: [] for t in HEAD})
        for t, h in HEAD.items():
            with open(f'{D}/{t}.tsv', encoding='utf-8') as f:
                if f.readline().rstrip('\n').split('\t') != h: bad(f'{who} の表 {t} の見出しが違う'); continue
                for l in f: r = dict(zip(h, l.rstrip('\n').split('\t'))); T[int(r['s'])][t].append(r)
        for s, x in T.items():
            if s in X: bad(f'{who} の種 {s} が 2 度在る')
            X[s] = world(x, who, s, put)
    if sorted(X) != list(SEEDS): bad(f'{who} の種が 1〜20 でない：{sorted(X)}')
    return X
def world(T, who, s, put):
    """1 つの世界の表 → 読む数の辞書。put＝この側の壊れの入れ先"""
    if len(T['chk']) != 1: bad(f'{who} 種 {s}：札の行が {len(T["chk"])}'); return None
    c = T['chk'][0]; want = {'lastQ': 667, 'quarters': 668, 'foodQuarters': 668, 'tbQuarters': 668, 'popQuarters': 668, 'goodYears': 18}; off = [f'{k} {c[k]}' for k, v in want.items() if c[k] != str(v)]
    if off: bad(f'{who} 種 {s}：表の長さがおかしい（{"・".join(off)}）'); return None
    if c['badN'] != '0': put(f'{who} 種 {s}：数でない値 {c["badN"]}（{c["badCols"]}）')
    if len(T['wq']) != 668: bad(f'{who} 種 {s}：世界の四半期の行が {len(T["wq"])}'); return None
    o = C.defaultdict(float); lab = lambda q: 1783 + (q + 1) // 4; n = C.Counter(lab(q) for q in range(668)); need = C.defaultdict(float)
    for r in T['wq']:
        q = int(r['q']); y, d = lab(q), (1783 + q // 4) // 10 * 10; o['人', y] += num(r['popK']) / n[y]; o['産', y] += num(r['gdp']) / n[y]; o['和', d] += num(r['impQ']); o['欠', d] += num(r['unmet']); need[d] += NEED * num(r['popMonths']); o['戦', d] += num(r['war'])
    for d in DEC: o['欠', d] = 100 * o['欠', d] / need[d] if need[d] > 0 else math.nan
    for r in T['ng']:
        y, x = int(r['year']), num(r['importQty']); o['点', y] += x * REF[r['good']]
        if r['good'] in STAPLE: o['点食', y] += x * REF[r['good']]
    for r in T['fam']: o['飢'] += num(r['famineK']); o['生'] += num(r['birthsK'])
    for r in T['ny']:
        y = int(r['year'])
        if y in GY: k = int(r['quarters']); o['国人', r['nation'], y] += num(r['popK']) / k; o['国産', r['nation'], y] += num(r['gdp']) / k
    for r in T['me']: d = int(r['decade']); o['商数'] += num(r['merchK']); o['商赤'] += num(r['merchNegK']); o['商', d] = num(r['merchNegK']) / num(r['merchK'])
    for r in T['fd']: d = int(r['decade']); o['深', d], o['深1', d], o['飢', d] = num(r['over025']), num(r['over1']), num(r['famineK'])
    o['商'] = o['商赤'] / o['商数'] if o['商数'] > 0 else math.nan
    o['空'] = [(r['region'], r['nation'], int(r['peakQ']), num(r['peakK']), num(r['endK'])) for r in T['hol']]; o['跳'] = [(int(r['q']), r['nation'], num(r['after']) / num(r['before'])) for r in T['jmp']]; o['名0'] = int(c['nominalZeroN'])
    for q, g, x in o['跳']:
        if x >= 1e10: put(f'{who} 種 {s}：{g} の産出が四半期 {q} に {x:.3g} 倍')
    core = [('点', y) for y in PT] + [('和', d) for d in DEC] + [('欠', d) for d in DEC] + [('人', y) for y in PY] + [('産', y) for y in GY] + ['飢', '商']; miss = [k for k in core if k not in o or not math.isfinite(o[k]) or k[0] != '欠' and not o[k] > 0]
    if miss: bad(f'{who} 種 {s}：読む数が無いか、0 以下（{miss[:4]}）'); return None
    return dict(o)
# --- 線
def med(A, B, k, dif=False):
    r = [a[k] - b[k] if dif else a[k] / b[k] for a, b in zip(A, B) if k in a and k in b and (dif or b[k] > 0)]; return st.median(r) if len(r) >= 5 else math.nan
def lines(A, B, est=None):   # 種類＝止め（鳴ったら入れない）・狙い（狙いの量・外れたら採らない）・世界（鳴ったら訳を読み、記録の先頭に書いて採る）
    """[(名, 種類, 当たったか, 字)]。A＝推す形・B＝main の種ごとの数（同じ並び）"""
    L = []; s3 = lambda P, f='.3f': '・'.join(f'{y} {v:{f}}' for y, v in P)
    P = [(y, med(A, B, ('点', y))) for y in PT]; h = [y for y, v in P if v < TH['輸']]; L.append(('③ 世界の輸入の量（基準の値段の重み・10 年ごとの点。0.90 倍未満が 3 点以上・設計 §8 の線）', '世界', len(h) >= TH['点数'], f'0.90 未満 {len(h)} 点｜{s3(P)}'))
    P = [(d, med(A, B, ('欠', d), True)) for d in DEC]; h = [d for d, v in P if v > TH['欠']]; L.append(('④ 食の届かなかった割合の差（＋1 ポイント超の 10 年が 3 つ以上・設計 §8 の線）', '世界', len(h) >= TH['点数'], f'＋1 超 {len(h)} 個｜{s3(P, "+.3f")}'))
    P = [(y, med(A, B, ('人', y))) for y in PY]; L.append(('④ 世界の人口 1850・1900・1949 年（0.97 倍未満・設計 §8 の線）', '世界', any(v < TH['人'] for _, v in P), s3(P)))
    v = med(A, B, '商'); L.append(('商人の手取りが 0 以下の月（2 か月目の近い数・1783〜1949 年の和の割合の比。0.5 倍を超えたら外れ）', '狙い', not v <= TH['商'], f'{v:.3f}'))
    if est: L.append(('⑤ 計算量の推定（280.0 秒超）', '止め', any(v > TH['秒'] for _, v in est), '・'.join(f'{g} {v:.1f} 秒' for g, v in est)))
    L.append(('人口（0.985 倍未満か 1.05 倍超）', '世界', any(v < TH['人読'] or v > TH['人上'] for _, v in P), s3(P)))
    P = [(y, med(A, B, ('産', y))) for y in GY]; L.append(('世界の実質の産出 1820・1850・1900・1949 年（0.95 倍未満）', '世界', any(v < TH['産'] for _, v in P), s3(P)))
    P = [(d, med(A, B, ('和', d))) for d in DEC]; h = [d for d, v in P if v < TH['輸']]; L.append(('輸入の量の 10 年の和（全部の月・重みなし。0.90 倍未満が 3 つ以上）', '世界', len(h) >= TH['点数'], f'0.90 未満 {len(h)} 個｜{s3(P)}'))
    v = med(A, B, '飢'); L.append(('飢えの死 1783〜1949 年の和（1.25 倍超）', '世界', v > TH['飢'], f'{v:.3f}')); return L
def stop():
    for x in BAD[:40]: print('★★決められない ' + x)
    print(f'## 結び（終了 2）：決められない（{len(BAD)} 件）＝線は読まない〈AI の推奨・確認待ち〉'); return 2
def show(L):
    for name, k, h, t in L: print(f'  {"★" if h else "○"}［{k}］{name}：{t}')
def cost(p):
    m = re.search(r'推定の計算量（1試合）: ([\d.]+) 秒', open(p, encoding='utf-8-sig').read()); v = num(m[1]) if m else math.nan
    if not v > 0: bad(f'{p} に計算量の推定の行が無い')
    return v
def tgdp(p):
    m = re.search(r'6大国の終局 貿易/GDP 平均 ([\d.]+) %', open(p, encoding='utf-8-sig').read()); return num(m[1]) if m else math.nan
def rec(A, B, rep):
    print('\n== 記録（分かれ道にしない）'); m = lambda k, S, dif=False: med([A[s] for s in S], [B[s] for s in S], k, dif); G1, G2 = range(1, 11), range(11, 21); tot = lambda k: sum(A[s].get(k, 0) for s in SEEDS) / max(1e-300, sum(B[s].get(k, 0) for s in SEEDS))
    three = lambda k, y: f'{y} {m((k, y), G1):.3f}/{m((k, y), G2):.3f}/{tot((k, y)):.3f}'
    print('-- 種 1〜10 の中央／種 11〜20 の中央／20 種の和どうしの比'); print('  輸入の点 ' + '・'.join(three('点', y) for y in PT)); print('  主食だけの輸入の点（和の比） ' + '・'.join(f'{y} {tot(("点食", y)):.2f}' for y in PT))
    print('  人口 ' + '・'.join(three('人', y) for y in PY) + '｜産出 ' + '・'.join(three('産', y) for y in GY)); print('  届かなかった割合の中央 % ' + '・'.join(f'{d} {st.median(B[s]["欠", d] for s in SEEDS):.3f}→{st.median(A[s]["欠", d] for s in SEEDS):.3f}' for d in DEC))
    print('-- 商人の手取りが 0 以下の月（2 か月目）の割合 % ' + '・'.join(f'{d} {100 * st.median(B[s]["商", d] for s in SEEDS):.2f}→{100 * st.median(A[s]["商", d] for s in SEEDS):.2f}' for d in DEC) + f'｜種 1〜10 {m("商", G1):.3f}・種 11〜20 {m("商", G2):.3f}｜種ごと ' + ' '.join(f'{A[s]["商"] / B[s]["商"]:.2f}' for s in SEEDS))
    print(f'-- 飢えの死（千人・種の中央）{st.median(B[s]["飢"] for s in SEEDS):,.0f}→{st.median(A[s]["飢"] for s in SEEDS):,.0f}｜出生の比 {m("生", SEEDS):.3f}｜戦時月の和の比 ' + '・'.join(f'{d} {tot(("戦", d)):.2f}' for d in DEC if sum(B[s].get(('戦', d), 0) for s in SEEDS) > 0))
    for k, t in (('深', '飢えの死が前の人口の 0.25% を超えた州×四半期'), ('深1', '同 1% を超えた')): print(f'-- {t}（値段で数える深い飢饉の州×月とは別の数・種の中央・括弧は和の比と起きた種の数） ' + '・'.join(f'{d} {st.median(B[s][k, d] for s in SEEDS):.0f}→{st.median(A[s][k, d] for s in SEEDS):.0f}（{tot((k, d)):.2f}・{sum(B[s][k, d] > 0 for s in SEEDS)}→{sum(A[s][k, d] > 0 for s in SEEDS)}/20）' for d in DEC))
    print('-- 飢えの死の 10 年ごとの和の比 ' + '・'.join(f'{d} {tot(("飢", d)):.2f}' for d in DEC))
    rnd = random.Random(2393); q = lambda k: st.median(A[s][k] for s in SEEDS) / st.median(B[s][k] for s in SEEDS) if st.median(B[s][k] for s in SEEDS) > 0 else math.nan
    def band(k, n=2000):
        v = [B[s][k] for s in SEEDS]; r = sorted(st.median(rnd.choices(v, k=20)) / max(1e-300, st.median(rnd.choices(v, k=20))) for _ in range(n)); return r[int(.025 * n)], r[int(.975 * n) - 1]
    print('-- 対にしない読み：線の 20 種の中央÷基線の 20 種の中央［基線だけを 2,000 回引き直した時の両側 5% の幅］。＊＝幅の外')
    for t, K in (('輸入の点', [('点', y) for y in PT]), ('人口', [('人', y) for y in PY]), ('産出', [('産', y) for y in GY]), ('輸入の和', [('和', d) for d in DEC]), ('届かなかった割合', [('欠', d) for d in DEC]), ('商人', ['商']), ('飢えの死', ['飢'])):
        print(f'  {t} ' + '・'.join(f'{k[1] if type(k) is tuple else ""} {v:.3f}{"" if lo <= v <= hi else "＊"}［{lo:.3f}〜{hi:.3f}］' for k in K for v in [q(k)] for lo, hi in [band(k)]))
    print('-- 主な 9 国（人口／産出の比の中央・1820・1850・1900・1949 年）'); [print(f'  {n} ' + '・'.join(f'{m(("国人", n, y), SEEDS):.3f}/{m(("国産", n, y), SEEDS):.3f}' for y in GY)) for n in N9]
    if rep: b, a = ([tgdp(p) for p in x.split(',')] for x in rep); print('-- 6 大国の終わりの貿易÷GDP %：' + '・'.join(f'{x:.2f}→{y:.2f}' for x, y in zip(b, a)) + '（予言 4.0〜4.8）')
    for w, X in (('基線', B), ('線', A)): n = [s for s in SEEDS if X[s]['空']]; print(f'-- {w}：空洞の州（終わりが頂点の 1/10 未満・例外の州も入る）{sum(len(X[s]["空"]) for s in SEEDS)} 件（種 {len(n)}/20）・1 四半期 100 倍 {sum(len(X[s]["跳"]) for s in SEEDS)} 件・名目 GDP 0 の行 {sum(X[s]["名0"] for s in SEEDS)}')
    print('  線だけで空洞になった州：' + ('・'.join(f'種{s} {r}（{n}・頂点 {1783 + q // 4} 年 {p:.0f}→{e:.1f} 千人）' for s in SEEDS for r, n, q, p, e in A[s]['空'] if r not in {x[0] for x in B[s]['空']}) or '無し'))
def pre(P, P2, n=2000):
    X = load(P, '基線', bad); Y = load(P2, '別の基線', bad) if P2 else None
    if BAD: return stop()
    X = [X[s] for s in SEEDS]; rnd = random.Random(67); print('基線だけ〈測〉。線の結果は無い。')
    if Y: print('== 参考：この基線÷別の基線（同じ種）を同じ線で読むと。効きの無い対ではない＝間に採った線が在る'); show(lines(X, [Y[s] for s in SEEDS]))
    print('== 種ごとの商人の割合 % ' + ' '.join(f'{100 * x["商"]:.2f}' for x in X))
    X = [{k: v for k, v in e.items() if k in ('飢', '商') or type(k) is tuple and k[0] in ('点', '和', '欠', '人', '産') and (k[0] not in ('人', '産') or k[1] in GY)} for e in X]
    def rate(eff, n):
        hit = C.Counter(); U = [{k: v + eff.get('欠', 0) if k[0] == '欠' else v * eff.get(k[0], 1) for k, v in e.items()} for e in X]
        for _ in range(n):
            D = []
            while len(D) < 20:
                i, k = rnd.randrange(20), rnd.randrange(20)
                if i != k: D.append((i, k))
            L = lines([U[i] for i, _ in D], [X[k] for _, k in D]); hit.update({name: int(h) for name, _, h, _ in L})
            for q in ('止め', '世界'): hit[f'＝{q}のどれか'] += any(h for _, k, h, _ in L if k == q)
        return {k: v / n for k, v in hit.items()}
    print(f'== 効きが無い時に鳴る率（{n} 回・別の種どうしの対を 20 組、重ねて引く＝上の側の見込み）〈計算〉'); [print(f'  {k}：{v:.3f}') for k, v in rate({}, n).items()]
    print('== 効きが在る時に鳴る率（全ての年に同じ倍・各 600 回）〈計算〉')
    for lab, key, E, w in (('③ 輸入の点', '点', (.98, .97, .95, .93, .90, .85), '③'), ('④ 人口', '人', (.99, .98, .97, .96, .95), '④ 世界の人口'), ('④ 食（足すポイント）', '欠', (.5, 1.0, 1.1), '④ 食'), ('狙い 商人', '商', (1.0, .7, .6, .55, .5, .45, .4, .35), '商人'), ('産出', '産', (.97, .95, .93), '世界の実質'), ('輸入の和', '和', (.95, .90, .85), '輸入の量の'), ('飢えの死', '飢', (1.1, 1.25, 1.5), '飢え')):
        print(f'  {lab}：' + '・'.join(f'{e} → {next(v for k, v in rate({key: e}, 600).items() if k.startswith(w)):.2f}' for e in E))
    return 0
def main(P, Q, opt):
    B = load(P, '基線', bad); A = load(Q, '線', BROKE.append); est = [(g, cost(p)) for g, p in zip(('素', 'M', 'S11'), opt['cost'].split(','))] if 'cost' in opt else None
    if not est or len(est) != 3: bad('--cost= に素・M・S11 の 3 本が無い＝計算量の線を読めない')
    if BAD: return stop()
    print('== 線（20 種の、同じ種の比の中央）'); L = lines([A[s] for s in SEEDS], [B[s] for s in SEEDS], est); [print('  ★［壊れ］' + x) for x in BROKE[:20]]; show(L)
    rec(A, B, (opt['rep-base'], opt['rep-line']) if 'rep-base' in opt and 'rep-line' in opt else None); h = {k: [n for n, t, x, _ in L if t == k and x] for k in ('止め', '狙い', '世界')}; c = 1 if BROKE or h['止め'] or h['狙い'] else 3 if h['世界'] else 0
    print(f'\n## 結び（終了 {c}）：' + ('｜'.join(([f'壊れ {len(BROKE)} 件'] if BROKE else []) + [f'［{k}］' + '・'.join(v) for k, v in h.items() if v]) or 'どの線も鳴らない') + '〈AI の推奨・確認待ち〉'); return c
if __name__ == '__main__':
    o = dict(a[2:].split('=', 1) for a in sys.argv[1:] if a.startswith('--') and '=' in a); v = [a for a in sys.argv[1:] if not a.startswith('--')]
    if 'rep' in o: print('★★決められない --rep= は使わない（--rep-base= と --rep-line= の 2 つで渡す）'); sys.exit(2)
    try: rc = pre(v[0], v[1] if len(v) > 1 else None) if '--pre' in sys.argv else main(v[0], v[1], o)
    except Exception:   # (2396) 途中で落ちた時に終了 1（採らない）と同じ番号にしない
        import traceback; traceback.print_exc(); print('## 結び（終了 2）：読み手が途中で落ちた＝決められない'); rc = 2
    sys.exit(rc)
