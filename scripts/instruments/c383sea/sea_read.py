# (2410) c383sea 海の荷に距離と港の待ちを持たせた線の読み手（枝 fx/seahaul の本番の読み手 arms73_read.py と同じ止める線・同じ記録。読む元を M と S11 の生の畳みへ替えた）
#   python -I -X utf8 sea_read.py <線の M の畳み> <線の S11 の畳み> --base <基準の M の畳み> <基準の S11 の畳み> [--cost <M の .cost> <S11 の .cost>] [--selftest]
#   畳み＝fold_sea.py <生> <先>。まとめて回すのは read_sea.sh。基準＝基線 m2409（keep_2409）。
# 【止める線】（事前登録 measurements/m2410_20261230_prereg_sea.txt の [6]。結果の後に動かさない。L1 は保留の線、L2・L4・L5 は狙いの量の線＝1 つでも当たれば採らない）
#   L1 破綻・行き詰まり・非有限の値・異常が線に 1 つでも在る（異常は、損失 financing の率の旗の行を除いた数＝元の登録 14 の読み。除いた試合の数は記録に並べる）。計算の推定（1 試合）が M か S11 で 280 秒を超える（セーブ・保存・漏れは全試験が読む）
#   L2 単体の盤か突然変異が期待どおりでない＝ここでは読まない（全試験と measurements/m2410_20261230_mut_sea.tsv）
#   L4 四半期 268（1850 年）の清の植民地格の州が、線の種の平均で 5 を超える
#   L5 ①開幕の解きの後の船腹÷目標が、1 から 1e-6 より離れる国が線に在る（本体と計器の式の突き合わせ＝作りの上で 1。機構が働いた証拠に数えない）　②1790 年（年の札）の世界の海の成約の重さの 線÷基準 が 0.8〜1.2 の外。〈種の平均どうしの比〉と〈同じ番号の種どうしの比の平均〉（元の登録の読み）の両方で読み、どちらかが外なら当たり
#   L4 と L5②は、種 1〜10 と種 1〜20 の両方で読み、どちらかで当たれば当たり
# 【種 1〜20 の弱さ】積む力 55 を決めるのに使った種の番号＝L5②は独立の確かめにならない（独立の側は種 131〜135 の 1.042〔arms72〕）
# 【採る前に調べる】（止める線ではない・終了の番号に入れない）①1830〜72 年に始まる戦争の数の倍の 95% の幅の下の端が 1 を超える→船の在庫との因果を 1 回調べる　②海で通らなかった重さ÷海の荷の重さが、1850 年か 1870 年に同じく 1 を超える→船の取り分の線（fx/shipshare）へ数を足す
# 【採否に使わない】汽船が出たか・買われたか、産出の増減、帆船の値段、詰まった州の数、戦争の数、予言の当たり外れ
# 【単位】海の容量は、基準では重さ（港の設備を含む）、線では帆船の時間＝割らない。船腹は 1 隻 30→55 の重さ＝隻数は 30 と 55 で割って比べる。商船の買いの列も単位が違うので、割合だけを並べる
# 【幅】同じ番号の種を対にしない＝2 組の平均の差（比は自然対数で）±2.024×標準誤差（自由度 38 の 95% の t）。幅が 1（差なら 0）を含む時は〈見えない〉。多く並べるので、効きが無くても 20 に 1 つは外れる
# 【終了の番号】1＝止める線に当たった（採らない）／2＝決められない（欠け・違う木・壊れた表）／3＝--cost が無い／0＝ここで読む線（L1・L4・L5）に当たらない
import collections as C, json, math, os, re, statistics as st, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from fold_sea import HEAD, N12, WH, NQ
SEEDS = tuple(range(1, 21)); T10 = SEEDS[:10]; T95 = 2.024; NM = {'sb': '基準', 'ss': '線'}; LQ, QS = '667', '668'
COST = ('清算：見た買い手行', '清算：着値の充填', '清算：着値の下界を評価した売り手')
BAD = []; HIT = []; ASK = []; bad = BAD.append; UK, QN = 'イギリス', '清'
ERA = (('1829 年まで', 1783, 1829), ('1830〜72 年', 1830, 1872), ('1873 年から', 1873, 1950))
def num(x):
    try: return float(x)
    except (TypeError, ValueError): return math.nan
def text(p): return open(p, encoding='utf-8', errors='replace').read()
def read(d, who, want):
    """畳みの置き場 → 種 → {表: 行の一覧}。欠けは BAD へ"""
    X = {s: {t: [] for t in HEAD} for s in want}; M = {t: text(f'{d}/{t}.tsv') if os.path.exists(f'{d}/{t}.tsv') else '' for t in HEAD}
    for t in HEAD:
        L = M.get(t, '').rstrip('\n').split('\n')
        if L[0].split('\t') != HEAD[t]: bad(f'{who} の表 {t} が無いか、見出しが違う'); continue
        for l in L[1:]:
            v = l.split('\t')
            if len(v) != len(HEAD[t]): bad(f'{who} の表 {t} の行の列の数が違う'); break
            if v[0].isdigit() and int(v[0]) in X: X[int(v[0])][t].append(v)
            else: bad(f'{who} の表 {t} に、要らない種 {v[0]}'); break
    return X
def world(T, who, s):
    """1 つの世界の表 → 読む数の辞書 {(名, 年か四半期, 国): 値}"""
    line = who.startswith('ss')
    if len(T['chk']) != 1: bad(f'{who} 種 {s}：札の行が {len(T["chk"])}'); return None
    c = dict(zip(HEAD['chk'], T['chk'][0]))
    if (c['lastQ'], c['quarters'], c['regQuarters']) != (LQ, QS, QS): bad(f'{who} 種 {s}：四半期が足りない（{c["lastQ"]}・{c["quarters"]}・{c["regQuarters"]}）'); return None
    if c['badN'] != '0': (HIT if line else BAD).append(f'L1 {who} 種 {s}：数でない値 {c["badN"]}（{c["badCols"]}）')
    o = {}
    for t in ('ny', 'sh', 'sc', 'sk', 'pt', 'al', 'we', 'js'):
        for v in T[t]:
            for h, x in zip(HEAD[t][3:], v[3:]): o[t + '.' + h, int(v[1]), v[2]] = num(x)
    for v in T['cp']: o['cp.col', int(v[1]), v[2]] = num(v[4]); o['cp.names', int(v[1]), v[2]] = v[5]
    for v in T['ng']:
        for h, x in zip(HEAD['ng'][4:], v[4:]): o['ng.' + v[3] + '.' + h, int(v[1]), v[2]] = num(x)
    o['os'] = [(v[1], v[2], num(v[4]), num(v[5])) for v in T['os']]; o['no'] = {v[1]: [int(x) for x in v[2:5]] for v in T['no']}
    o['dsc'] = [(int(v[1]), v[2], v[3]) for v in T['dsc']]; o['cn'] = {v[1]: int(v[2]) for v in T['cn']}
    o['war'] = [(int(v[1]), v[2] == '1', v[3], v[4]) for v in T['war']]; o['iv'] = [v[4] for v in T['iv']]; o['hp'] = {v[1]: v[2:] for v in T['hp']}
    o['live'] = {q: {v[2] for v in T['cp'] if int(v[1]) == q} for q in NQ}
    if any(not o.get(k, 0) > 0 for k in (('sk.sea', 1790, WH), ('ny.gdp', 1850, WH), ('ny.gdp', 1949, WH), ('sh.cap', 1790, WH), ('sh.cap', 1850, WH))): bad(f'{who} 種 {s}：1790・1850・1949 年の行が欠けている'); return None
    if not o['os'] or not any(x[1] == '1' for x in o['os']): bad(f'{who} 種 {s}：開幕の船の解きの行が無い'); return None
    if line != math.isfinite(o['sh.power', 1850, WH]) or line != math.isfinite(o['sk.haulErr', 1850, WH]): bad(f'{who} 種 {s}：船の時間の列の在る無しが、木と合わない＝違う木'); return None
    if not o['live'][0] or not o['live'][268] or not o['live'][664]: bad(f'{who} 種 {s}：四半期 0・268・664 の国の行が無い'); return None
    if QN not in o['live'][268]: o['cp.col', 268, QN] = 0.0; o['cp.names', 268, QN] = '（清が無い）'
    return o
def odd(b):
    """成績表の字 → (異常の数〔損失 financing の率の旗を除く〕, 損失 financing の試合の数)。SelfPlay は、率が閾値を超えた試合ごとに異常を 1 行だけ足し、同じ条件の試合の数を要注意フラグに書く。残りが負（字の食い違い）なら None"""
    t = re.search(r'異常総数: (\d+)', b); m = re.search(r'損失financing率が高い：(\d+)/\d+ 試合', b); k = int(m[1]) if m else 0
    return (int(t[1]) - k if t and int(t[1]) >= k else None), k
def sheet(p, who):
    """成績表と計算量の台帳 → (並べる 1 行, 3 行の {名: (件数, 秒)}, 推定の秒)"""
    if not os.path.exists(p): bad(f'{who}：{p} が無い'); return '', {}, math.nan
    c = text(p); g = lambda q, t: (lambda m: m[1] if m else None)(re.search(q, t)); k = p[:-5]; b = text(k) if os.path.exists(k) else ''; line = who.startswith('ss')
    B = {x: g(q, b) for x, q in (('破綻', r'破綻（未完走）: (\d+)/'), ('行き詰まり', r'デッドロック発生: (\d+)/'), ('ハーネス不合格の試合', r'ハーネス不合格を含む試合: (\d+)/'))}
    B['異常'], loss = odd(b)
    if None in B.values(): bad(f'{who} の成績表に、要る行が無い（{k}）')
    elif int(B['破綻']) or int(B['行き詰まり']) or int(B['異常']): (HIT if line else BAD).append(f'L1 {who}：破綻 {B["破綻"]}・行き詰まり {B["行き詰まり"]}・異常 {B["異常"]}')
    if f'各{QS}四半期' not in c: bad(f'{who}：計算量の台帳の条件が {QS} 四半期でない')
    R = {}
    for l in c.split('\n'):
        v = [x.strip() for x in l.split('\t') if x.strip()]
        for t in COST:
            if len(v) >= 4 and v[0].startswith(t): R[t] = (num(v[1]), num(v[3]))
    e = num(g(r'推定の計算量（1試合）: ([\d.]+) 秒', c))
    if not e > 0 or len(R) != len(COST): bad(f'{who}：計算量の推定か清算の 3 行が無い')
    elif line and e > 280: HIT.append(f'L1 {who}：計算の推定 {e:.1f} 秒 > 280')
    return '・'.join(f'{x} {v}' for x, v in B.items()) + f'・損失 financing の率の旗 {loss} 試合（記録だけ）・推定 {e:.1f} 秒', R, e
def stop():
    for x in BAD[:40]: print('★★決められない ' + x)
    for x in HIT[:20]: print('（線の側で見えている当たり）' + x)
    print(f'## 結び（終了 2）：決められない（{len(BAD)} 件）＝線は読まない〈AI の推奨・確認待ち〉'); return 2
# --- 数
def get(W, s, k): return W[s].get(k, 0.0)
def ci(x, y): m = st.mean(x) - st.mean(y); h = T95 * math.sqrt(st.variance(x) / len(x) + st.variance(y) / len(y)); return m, m - h, m + h   # 2 組の平均の差（対にしない）
def geo(v):
    """(線, 基準) の組の並び → 2 組の幾何平均の比と幅（対にしない）。比を作れない種が在れば None"""
    if any(not (math.isfinite(a) and math.isfinite(b) and a > 0 and b > 0) for a, b in v): return None
    return tuple(math.exp(x) for x in ci([math.log(a) for a, _ in v], [math.log(b) for _, b in v]))
def rs(r): return '出せない' if r is None else f'{r[0]:.3f}［{r[1]:.3f}〜{r[2]:.3f}］'
def lines(A, B, K, E):
    print('\n== 3 止める線（線 ss 対 基準 sb）')
    print('  ' + ('★' if any(x.startswith('L1') for x in HIT) else '○') + f' L1：上の札。計算の推定の大きい方 {max(E["ss"], default=math.nan):.1f} 秒（線 280 を超える・M と S11 の平均 基準 {st.mean(E["sb"] or [math.nan]):.1f}→線 {st.mean(E["ss"] or [math.nan]):.1f}）')
    for lab, S in (('種 1〜10', T10), ('種 1〜20', SEEDS)):
        c, d = ([get(W, s, ('cp.col', 268, QN)) for s in S] for W in (A, B)); m = st.mean(c); h = m > 5
        print(f'  {"★" if h else "○"} L4 {lab}：1850 年の清の植民地の州の平均 {m:.2f}（線 5 を超える・基準 {st.mean(d):.2f}・種ごと {" ".join(f"{x:.0f}" for x in c)}）'); h and HIT.append(f'L4 {lab} {m:.2f}')
        p, q = ([get(W, s, ('sk.sea', 1790, WH)) for s in S] for W in (A, B)); v = [x / y for x, y in zip(p, q)]; m = st.mean(p) / st.mean(q); r = st.mean(v); h = not .8 <= m <= 1.2 or not .8 <= r <= 1.2
        print(f'  {"★" if h else "○"} L5 ② {lab}：1790 年の世界の海の荷の重さ 線÷基準 平均どうし {m:.3f}・同じ番号の種の比の平均 {r:.3f}（線 0.8〜1.2 の外・種ごと {" ".join(f"{x:.2f}" for x in v)}）'); h and HIT.append(f'L5② {lab} {m:.3f}・{r:.3f}')
    print('    （この種は 55 を決めるのに使った＝独立の確かめでない。主に読むのは種 131〜135 の 1.042〔arms72〕）')
    x = [(abs(v / t - 1) if t > 0 else abs(v), s, n) for s in SEEDS for n, ok, t, v in A[s]['os'] if ok == '1']; w = max(x); h = not w[0] <= 1e-6
    print(f'  {"★" if h else "○"} L5 ①（本体と計器の式の突き合わせ）：開幕の船腹÷目標−1 の一番大きい国 {w[0]:.2g}（種 {w[1]}・{w[2]}・線 1e-6・解いた国 {len(x) / len(SEEDS):.0f}）'); h and HIT.append(f'L5① {w[2]} {w[0]:.2g}')
    if K: a, b = (sum(K[w][t][1] for t in COST) for w in ('ss', 'sb')); print(f'  記録（L6 は短い走りの線）：清算の 3 行の秒の和 基準 {b:.2f}→線 {a:.2f}＝{a / b:.3f} 倍｜' + '・'.join(f'{t} 件数 {K["ss"][t][0] / K["sb"][t][0]:.3f} 倍' for t in COST))
def wars(W):
    """戦争の数を始まりの年で 3 つに分ける。攻めた国・同じ組の繰り返し・消えた国（設計の予言に無い動き）"""
    two = ('sb', 'ss'); print('-- 戦争（設計の予言に無い動き）')
    for lab, a, b in ERA:
        c = {w: [sum(a <= x[0] <= b for x in W[w][s]['war']) for s in SEEDS] for w in two}; v = {w: st.mean(sum(a <= x[0] <= b and x[1] for x in W[w][s]['war']) for s in SEEDS) for w in two}
        r = geo(list(zip(c['ss'], c['sb']))); d = ci(c['ss'], c['sb'])
        print(f'  {lab}に始まる戦争：1 試合 {st.mean(c["sb"]):.1f}→{st.mean(c["ss"]):.1f} 件（内戦 {v["sb"]:.1f}→{v["ss"]:.1f}）・倍 {rs(r)}・差 {d[0]:+.1f}［{d[1]:+.1f}〜{d[2]:+.1f}］・種ごと ' + ' '.join(map(str, c['sb'])) + '→' + ' '.join(map(str, c['ss'])))
        if a == 1830 and (r[1] > 1 if r else d[1] > 0): ASK.append(f'1830〜72 年に始まる戦争が増えた（倍 {rs(r)}・差 {d[0]:+.1f} 件）→採る前に、船の在庫（遠征に使える船）との因果を 1 回調べる')
        X = {w: [[x[2:] for x in W[w][s]['war'] if a <= x[0] <= b and not x[1]] for s in SEEDS] for w in two}; t = {w: C.Counter(x[0] for v in X[w] for x in v) for w in two}
        print('    攻めた国（20 種の和）：' + '・'.join(f'{n} {t["sb"][n]}→{k}' for n, k in t['ss'].most_common(12)))
        P = {w: [C.Counter('対'.join(sorted(x)) for x in v) for v in X[w]] for w in two}; print('    同じ組の繰り返し（件数÷組の数）：' + '→'.join(f'{sum(sum(p.values()) for p in P[w]) / max(1, sum(map(len, P[w]))):.2f}' for w in two) + '・一番多い組（線）：' + '・'.join(f'{n} {k} 回（種{s}）' for k, s, n in sorted(((k, s, n) for s, p in zip(SEEDS, P['ss']) for n, k in p.items()), reverse=True)[:5]))
    for lab, a, b in ERA: print(f'  標的の試し（{lab}・1 試合）：' + '・'.join(f'{t} ' + '→'.join(f'{st.mean(sum(get(W[w], s, (k, y, WH)) for y in range(a, b + 1)) for s in SEEDS):.0f}' for w in two) for t, k in (('通った', 'we.ok'), ('船が不足', 'we.noShip'), ('陸の余りが無い', 'we.noSurplus'))))
    for q in (148, 268, 388, 664):
        g = {w: [W[w][s]['live'][0] - W[w][s]['live'][q] for s in SEEDS] for w in two}; d = ci([len(x) for x in g['ss']], [len(x) for x in g['sb']]); n = {w: C.Counter(x for v in g[w] for x in v) for w in two}
        print(f'  開幕の国のうち {1783 + q // 4} 年までに消えた数（1 試合）：{st.mean(map(len, g["sb"])):.2f}→{st.mean(map(len, g["ss"])):.2f}・差 {d[0]:+.2f}［{d[1]:+.2f}〜{d[2]:+.2f}］｜線で多い国 ' + '・'.join(f'{x} {n["sb"][x]}→{k}' for x, k in n['ss'].most_common(8)))
def records(A, B):
    Y = (1790, 1810, 1830, 1850, 1870, 1890, 1900, 1910, 1930, 1940); G = (1790, 1820, 1850, 1870, 1900, 1913, 1949); W = {'sb': B, 'ss': A}; two = ('sb', 'ss')
    seq = lambda f, p='.1f': '→'.join(format(st.mean(f(W[w], s) for s in SEEDS), p) for w in two); row = lambda f, Y: '・'.join(f'{y} {f(y)}' for y in Y); mx = lambda k: max(get(A, s, (k, y, WH)) for s in SEEDS for y in range(1784, 1951))
    val = lambda k, n: (lambda w, s, y: get(w, s, (k, y, n))); rat = lambda f: (lambda y: geo([(f(A, s, y), f(B, s, y)) for s in SEEDS])); div = lambda a, b: a / max(1e-9, b); R = lambda k, n=WH: (lambda y: rs(rat(val(k, n))(y)))
    print('\n== 4 記録の先頭：州の空洞化（終わりが頂点の 1/10 未満・例外の名簿の州も入る）')
    new = [(s, r, v) for s in SEEDS for r, v in A[s]['hp'].items() if r not in B[s]['hp']]; print('  空洞の州（20 種の和）：' + '→'.join(str(sum(len(W[w][s]['hp']) for s in SEEDS)) for w in two) + '｜線だけで空洞になった州：' + ('★' + '・'.join(f'種{s} {r}（{v[0]}・{v[1]}・頂点 {num(v[2]):.0f}→{num(v[3]):.1f} 千人）' for s, r, v in new[:30]) if new else '無し'))
    print('\n== 5 予言との照らし（予言は設計 §12・§18 のまま・採否に使わない）')
    need = lambda s, y, n: div(get(A, s, ('sh.haul', y, n)) / 4430 + get(A, s, ('sh.wait', y, n)) * .55, get(A, s, ('sh.pot', y, n)))   # 線の木の要る帆船の時間÷潜在量（年の終わり）
    f = lambda y, n: st.mean(need(s, y, n) / need(s, 1790, WH) for s in SEEDS)
    print(f'  要る船の時間÷荷の重さ（1790 年の世界＝1）：世界 1830 年 {f(1830, WH):.2f}（予言 0.68）・1850 年 {f(1850, WH):.2f}（0.53）・1900 年 {f(1900, WH):.2f}（0.50）｜イギリス 1850 年 {f(1850, UK):.2f}（0.52）｜清 1850 年 {f(1850, QN):.2f}（0.47）')
    print('  世界の船腹 線÷基準：' + row(R('sh.cap'), Y) + '（予言 1790 年 約 1.8〔55 を決めた種＝独立でない〕・1850 年 約 1.0）')
    print('  世界の船の隻数 線÷基準：' + row(lambda y: f'{st.mean(get(A, s, ("sh.cap", y, WH)) for s in SEEDS) / 55 / (st.mean(get(B, s, ("sh.cap", y, WH)) for s in SEEDS) / 30):.2f}', Y) + '（予言 1790 年 1.0・1850 年 0.53・1900 年 0.50）')
    p = rat(val('pt.built', WH))(1850); print('  港の設備 線÷基準：' + row(R('pt.built'), Y) + '（予言 減る側＝1850 年で' + ('出せない' if p is None else '当たり' if p[2] < 1 else '★外れ・向きが逆' if p[1] > 1 else '見えない') + '）')
    print('    設備÷潜在量：' + row(lambda y: seq(lambda w, s: div(get(w, s, ('pt.built', y, WH)), get(w, s, ('pt.pot', y, WH))), '.2f'), Y) + '｜設備が潜在量に届いた港：' + row(lambda y: seq(lambda w, s: get(w, s, ('pt.full', y, WH))), Y) + '｜投資家か国庫が払った港：' + row(lambda y: seq(lambda w, s: get(w, s, ('pt.paid', y, WH))), Y))
    pr = lambda w, s, y: div(get(w, s, ('ng.帆船.priceDemand', y, WH)), get(w, s, ('ng.帆船.demand', y, WH))); med = lambda *V: div(st.median(pr(A, s, y) for s in SEEDS for y in V), st.median(pr(B, s, y) for s in SEEDS for y in V)); m = med(1830, 1840, 1850, 1860)
    print(f'  帆船の値段（1830〜60 年の 4 点・20 種の中央どうし）：{m:.3f} 倍（予言 下がる＝' + ('当たり' if m < 1 else '外れ') + '）｜' + row(lambda y: f'{med(y):.3f}', Y))
    f = {w: sum(any(t == '汽船' for _, _, t in W[w][s]['dsc']) for s in SEEDS) for w in two}; print(f'  汽船の出る種：基準 {f["sb"]}→線 {f["ss"]}（/20・予言 減る＝' + ('当たり' if f['ss'] < f['sb'] else '外れ') + '）')
    print('\n== 6 海が詰まった州と、海で通らなかった荷（基準→線・採否に使わない）')
    print('  詰まった州の数（世界・四半期の平均）：' + row(lambda y: seq(lambda w, s: get(w, s, ('sc.jammed', y, WH))), range(1790, 1950, 10)))
    print('  年の終わりの詰まった州＝国の船が足りない＋国の船は余るが州の取り分が足りない（基準では港の設備も州の容量に入る）')
    js = lambda n: (lambda y: '→'.join('{:.1f}＝{:.1f}＋{:.1f}'.format(*(st.mean(get(W[w], s, ('js.' + k, y, n)) for s in SEEDS) for k in ('jam', 'short', 'share'))) for w in two))
    for n in (WH, UK, QN, 'フランス', '日本', 'スペイン', 'アメリカ'): print(f'    {n}：' + row(js(n), (1790, 1830, 1850, 1870, 1900, 1930)))
    print(f'    年の行が無くて分けられない州（20 種・2 つの世界の和）：{sum(get(W[w], s, ("js.noRow", y, WH)) for w in two for s in SEEDS for y in range(1784, 1951)):.0f}')
    for n in (WH, UK):
        cut = lambda w, s, y: div(get(w, s, ('sk.cutBuy', y, n)), get(w, s, ('sk.sea', y, n))); print(f'  海で通らなかった重さ（買い手の側）÷海の荷の重さ（{n}）：' + row(lambda y: seq(lambda w, s: cut(w, s, y), '.3f') + f'＝{rs(rat(cut)(y))}', Y))
        h = [(y, r) for y in (1850, 1870) for r in [rat(cut)(y)] if n == WH and r and r[1] > 1]; h and ASK.append('海で通らなかった重さ÷海の荷が増えた（' + '・'.join(f'{y} 年 {rs(r)}' for y, r in h) + '）→船の取り分の線（fx/shipshare）へ数を足す')
    for w in two:
        c = C.Counter(); z = [0, 0, 0]
        for s in SEEDS:
            for n, v in W[w][s]['no'].items(): c[n] += v[0]; z = [a + b for a, b in zip(z, v)]
        print(f'  海の容量の和が 0 で詰まった 国×四半期（{NM[w]}・20 種の和）：{z[0]}＝全ての港が凍った {z[1]}＋船が無い {z[2]}' + ('（' + '・'.join(f'{n} {k}' for n, k in c.most_common(12)) + '）' if c else ''))
    print('  船腹÷目標：' + '｜'.join(f'{n} ' + row(lambda y: seq(lambda w, s: div(get(w, s, ('sh.cap', y, n)), get(w, s, ('sh.target', y, n))), '.2f'), (1790, 1830, 1850, 1870, 1900, 1930)) for n in (WH, *N12)))
    print('\n== 7 そのほかの記録（倍の幾何平均［95% の幅］・採否に使わない）'); wars(W); print('-- 荷と経済')
    for lab, k in (('海の荷の重さ', 'sk.sea'), ('陸の荷の重さ', 'sk.land'), ('国をまたぐ輸入の額', 'al.importValue')): print(f'  {lab}：' + row(R(k), Y))
    for lab, k in (('産出', 'ny.gdp'), ('人口', 'ny.popK')): print(f'  世界の{lab}：' + row(R(k), G))
    for n in N12: print(f'  {n}：産出 ' + row(R('ny.gdp', n), (1850, 1900, 1949)) + '｜運賃の受け取り % ' + row(lambda y: seq(lambda w, s: 100 * div(get(w, s, ('sh.freight', y, n)), get(w, s, ('sh.freight', y, WH)))), (1790, 1850, 1900)))
    print('  港で待つ荷の割合（線・世界）：' + row(lambda y: f'{st.mean(div(get(A, s, ("sh.wait", y, WH)), get(A, s, ("sh.pot", y, WH))) for s in SEEDS):.2f}', Y) + '｜荷の平均の海の km（通らなかった荷も）：' + row(lambda y: f'{st.mean(2 * div(get(A, s, ("sh.haul", y, WH)), get(A, s, ("sh.pot", y, WH))) for s in SEEDS):,.0f}', Y))
    for g in ('帆船', '汽船', '軍艦', '漁獲', '石炭'): print(f'  {g}の作った量：' + row(R(f'ng.{g}.made'), (1790, 1810, 1830, 1850, 1870, 1900, 1930)))
    print('  帆船の市場の在庫（遠征が買う船の元）：' + row(R('ng.帆船.stock'), (1790, 1810, 1830, 1840, 1850, 1860, 1870, 1900)) + '｜帆船の足りない量÷欲しい量：' + row(lambda y: seq(lambda w, s: div(get(w, s, ('ng.帆船.shortage', y, WH)), get(w, s, ('ng.帆船.demand', y, WH))), '.2f'), (1790, 1830, 1850, 1870, 1900)))
    t = lambda w, k, y: sum(get(W[w], s, ('sh.' + k, z, WH)) for s in SEEDS for z in range(y, y + 10)); print('  商船の欲しい量の行き先（割合・10 年の和）：' + '｜'.join(f'{y} 年代 ' + '・'.join(f'{lab} ' + '→'.join(f'{div(t(w, k, y), t(w, "want", y)):.2f}' for w in two) for lab, k in (('金が足りない', 'shortMoney'), ('在庫が無い', 'shortStock'), ('汽船', 'steamBuy'))) for y in (1790, 1820, 1840, 1860, 1880, 1900, 1930)))
    for n in (QN, UK, 'スペイン', 'ネーデルラント', '日本'): print(f'  {n}の植民地の州：' + '・'.join(f'{1783 + q // 4} ' + seq(lambda w, s: get(w, s, ('cp.col', q, n))) for q in NQ) + '｜世界の産出に占める % ' + row(lambda y: seq(lambda w, s: 100 * get(w, s, ('ny.gdp', y, n)) / get(w, s, ('ny.gdp', y, WH)), '.2f'), (1820, 1850, 1913)))
    print('  侵略の件数（1 試合）：国の無い土地 ' + seq(lambda w, s: w[s]['iv'].count('0')) + '・国のある標的 ' + seq(lambda w, s: len(w[s]['iv']) - w[s]['iv'].count('0')))
    for t in ('汽船', '装甲艦', '弩級戦艦'):
        for w in two: h = [x for x in (min(((a, n) for a, n, x in W[w][s]['dsc'] if x == t), default=None) for s in SEEDS) if x]; print(f'  {t}（{NM[w]}）：出た種 {len(h)}/20' + (f'・初めの年の中央 {1783 + st.median(x[0] for x in h) / 4:.0f}・' + '・'.join(f'{n} {c}' for n, c in C.Counter(x[1] for x in h).most_common(5)) if h else ''))
    for w in two:
        v = []
        for s in SEEDS:
            q = min(((a, n) for a, n, x in W[w][s]['dsc'] if x == '汽船'), default=None)
            if q and q[1] in N12: y = 1783 + q[0] // 4; z = [W[w][s]['ny.steam', k, q[1]] for k in range(y + 11, min(y + 20, 1950) + 1) if ('ny.steam', k, q[1]) in W[w][s]]; v += [st.mean(z)] if z else []
        h = [x for x in (W[w][s]['cn'].get('suez', -1) for s in SEEDS) if x >= 0]; print(f'  {NM[w]}：最初に見つけた国の 11〜20 年後の、船腹の内の汽船の割合（計器の国だけ） ' + (f'{len(v)} 種・中央 {100 * st.median(v):.1f}%' if v else '読める種が無い') + f'｜スエズの開いた種 {len(h)}/20' + (f'・年の中央 {1783 + st.median(h) / 4:.0f}' if h else ''))
    print('  清算の突き合わせの最大（線・1784〜1950 年・正しければ 0 か丸めの大きさ）：' + '・'.join(f'{lab} {mx("sk." + k):.2g}' for lab, k in (('容量の超え', 'over'), ('海の残り', 'left'), ('陸の潜在量', 'landPot'), ('陸の運び', 'landHaul'), ('海の潜在量の不足', 'potShort'), ('海の運び', 'haulErr'))) + f'・残りの無い海の成約 {sum(get(A, s, ("sk.noRoom", y, WH)) for s in SEEDS for y in range(1783, 1951)):.0f}')
    print('  清の植民地の州の名（線・1850 年）：' + ('・'.join(f'種{s} {A[s]["cp.names", 268, QN]}' for s in SEEDS if get(A, s, ('cp.col', 268, QN)) > 0) or '無し'))
def spread(A, B):
    """前の波の教訓：効きの開く発見を、いつ知るかと、何か国へ渡るかで 1949 年まで。4 国の人口。汽船を知った国と知らない国の船腹"""
    print('\n== 8 発見の広がり・4 国の人口（採否に使わない）'); W = {'sb': B, 'ss': A}; two = ('sb', 'ss'); Y = (1850, 1880, 1900, 1913, 1930, 1949)
    for t in ('汽船', '装甲艦', '弩級戦艦'):
        for w in two:
            K = {s: {} for s in SEEDS}
            for s in SEEDS:
                for q, n, x in W[w][s]['dsc']:
                    if x == t: K[s][n] = min(K[s].get(n, 9999), 1783 + (q + 1) // 4)
            f = [min(v.values()) for v in K.values() if v]
            print(f'  {t}（{NM[w]}）：出た種 {len(f)}/20' + (f'・最初の年の中央 {st.median(f):g}（{min(f)}〜{max(f)}）' if f else '') + '・知った国の数の中央（幅） ' + '・'.join(f'{y} 年 {st.median(c):g}（{min(c)}〜{max(c)}）' for y in Y for c in [[sum(k <= y for k in v.values()) for v in K.values()]]) + '・出た種だけの中央 1949 年 ' + (f'{st.median(len(v) for v in K.values() if v):g}' if f else '-'))
            if t == '汽船': X = K if w == 'ss' else None
    for w in two: c = sorted(1783 + (q + 1) // 4 for q in (W[w][s]['cn'].get('suez', -1) for s in SEEDS) if q >= 0); print(f'  スエズ運河（{NM[w]}）：開いた種 {len(c)}/20' + (f'・年の中央 {st.median(c):g}（{c[0]}〜{c[-1]}）・年ごとの開いた種 ' + '・'.join(f'{y} 年 {sum(k <= y for k in c)}' for y in Y) if c else ''))
    for lab, g in (('知った', True), ('知らない', False)): print(f'  線の汽船を 1913 年までに{lab}国（計器の 12 国×種）の、1930 年の船腹 線÷基準（和どうし）：' + (lambda p: f'{sum(a for a, _ in p) / max(1e-9, sum(b for _, b in p)):.3f}（{len(p)} 件）' if p else '無し')([(get(A, s, ('sh.cap', 1930, n)), get(B, s, ('sh.cap', 1930, n))) for s in SEEDS for n in N12 if (X[s].get(n, 9999) <= 1913) == g and get(A, s, ('sh.cap', 1930, n)) > 0 and get(B, s, ('sh.cap', 1930, n)) > 0]))
    for n in ('ロシア', 'アメリカ', 'スペイン', '日本', WH): print(f'  {n}の人口 線÷基準：' + '・'.join(f'{y} 年 {rs(geo([(get(A, s, ("ny.popK", y, n)), get(B, s, ("ny.popK", y, n))) for s in SEEDS]))}' for y in (1819, 1849, 1899, 1949)))
def main(v, base, cost):
    print('== 1 走りの札'); K = {}; E = {'sb': [], 'ss': []}
    if cost:
        for w, P in (('sb', BCOST), ('ss', cost)):
            R = [sheet(p, f'{w} {n}') for p, n in zip(P, ('M', 'S11'))]; E[w] = [e for _, _, e in R]; [print(f'  {NM[w]} {n}：{t}') for (t, _, _), n in zip(R, ('M', 'S11'))]
            if all(k for _, k, _ in R): K[w] = {t: tuple(st.mean(k[t][i] for _, k, _ in R) for i in (0, 1)) for t in COST}
        if len(K) != 2: K = {}
    else: print('  未読（--cost が無い）')
    W = {}
    for w, D in (('sb', base), ('ss', v)):
        W[w] = {}
        for d, S in zip(D, (SEEDS[:10], SEEDS[10:])): X = read(d, f'{w} {d}', S); W[w].update({s: world(X[s], w, s) for s in S})
    if BAD: return stop()
    lines(W['ss'], W['sb'], K, E); records(W['ss'], W['sb']); spread(W['ss'], W['sb']); print()
    for x in ASK: print('★採る前に調べる（止める線ではない） ' + x)
    if HIT:
        for x in HIT[:20]: print('★当たり ' + x)
        print(f'\n## 結び（終了 1）：止める線に当たった（{len(HIT)} 件）＝この形では採らない〈AI の推奨・確認待ち〉'); return 1
    print(f'\n## 結び（終了 {0 if cost else 3}）：ここで読んだ線（{"L1・" if cost else ""}L4・L5）には当たらない。L2 は全試験と突然変異の表で読む〈AI の推奨・確認待ち〉'); return 0 if cost else 3
def selftest(base):
    """基準の畳みから線の木の形の作り物を作り、止める線が鳴る事・鳴らない事を見る（世界の数ではない）"""
    import copy
    W = {}
    for d, S in zip(base, (SEEDS[:10], SEEDS[10:])): X = read(d, 'sb', S); W.update({s: world(X[s], 'sb', s) for s in S})
    assert not BAD, BAD[:3]
    def run(ch):
        HIT.clear(); ASK.clear(); A = copy.deepcopy(W); ch(A)
        import contextlib, io
        with contextlib.redirect_stdout(io.StringIO()): lines(A, W, {}, {'ss': [], 'sb': []}); records(A, W); spread(A, W)
        return [x.split(' ')[0] for x in HIT]
    def col(n): return lambda A: [A[s].__setitem__(('cp.col', 268, QN), n) for s in SEEDS]
    def sea(m, S=SEEDS): return lambda A: [A[s].__setitem__(('sk.sea', 1790, WH), m * W[s]['sk.sea', 1790, WH]) for s in S]
    def os1(k): return lambda A: A[3]['os'].__setitem__(0, ('作り物', '1', 100.0, 100.0 * (1 + k)))
    T = (('そのまま', lambda A: None, set()), ('清 5 州', col(5.0), set()), ('清 5.1 州', col(5.1), {'L4'}), ('海の荷 1.19 倍', sea(1.19), set()), ('海の荷 1.21 倍', sea(1.21), {'L5②'}), ('海の荷 0.79 倍', sea(.79), {'L5②'}), ('種 1〜10 だけ 1.3 倍', sea(1.3, T10), {'L5②'}), ('開幕 1e-7 のずれ', os1(1e-7), set()), ('開幕 1e-5 のずれ', os1(1e-5), {'L5①'}))
    ok = 0
    for n, f, want in T: got = set(run(f)); ok += got == want; print(('○' if got == want else '★'), n, '期待', want or '鳴らない', '実際', got or '鳴らない')
    U = (('異常 0', '異常総数: 0\n', (0, 0)), ('損失の旗だけ 2', '異常総数: 2\n  ⚠ 損失financing率が高い：2/10 試合（ピーク率', (0, 2)), ('損失 2 とほかの異常 1', '異常総数: 3\n  ⚠ 損失financing率が高い：2/10 試合（ピーク率', (1, 2)), ('ほかの異常 1', '異常総数: 1\n', (1, 0)), ('字の食い違い', '異常総数: 1\n  ⚠ 損失financing率が高い：2/10 試合', (None, 2)), ('行が無い', '', (None, 0)))
    for n, b, want in U: got = odd(b); ok += got == want; print(('○' if got == want else '★'), '異常の数え', n, '期待', want, '実際', got)
    print(f'自己の試し {ok}/{len(T) + len(U)}'); return 0 if ok == len(T) + len(U) else 1
if __name__ == '__main__':
    R = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'measurements')); BCOST = [f'{R}/b10_20261230_m2409_ins.cost', f'{R}/b10s11_20261230_m2409_ins.cost']
    a = sys.argv[1:]; take = lambda k: ([a.pop(a.index(k) + 1) for _ in (0, 1)], a.remove(k))[0] if k in a else None
    base, cost = take('--base'), take('--cost'); sys.exit(selftest(base) if '--selftest' in a else main(a, base, cost))
