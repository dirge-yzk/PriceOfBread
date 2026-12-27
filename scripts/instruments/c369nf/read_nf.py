# (2350) c369nf 合流の読み手：D:/PoB_work/preview_1223/arms39_read.py の写し。替えたのは、種の範囲（21〜40→1〜20）・組の名・走りの分け方（5 種ずつ 4 つ→10 種ずつ 2 つ）・木の sha の置き場・S11 の飛ばしだけ。止める線・止めて読む線・検定・式は 1 字も替えていない。
#   使い方：python -I -X utf8 read_nf.py food <fold_nf.py の出力>（food＝合流の腕・base＝keep_2349）。終了コードは下のとおり。
#   環境の値（写しの確かめ用・合流では付けない）：NF_S0＝初めの種・NF_NP＝1 つの走りの種の数・NF_NOS4＝表 s4cost の無い種。元の走り（種 21〜40）を読ませると read_all.txt の候補 1 の節と同じ字が出る（reader_check.txt）。
#   下の〈予言〉の数は種 21〜40 の走りの前の物＝(2350) の予言は事前登録 [6] に在り、read_extra.py が並べる。
# 39 回目の読み：base（main 073170911）・food（base＋買い物の前に翌月の食の代金を残す線）・both（food に職人の手間の線を重ねた頭）。線・予言・読み方は走りの前に固定（2026-12-27）。決めは全て〈AI の推奨・確認待ち〉。元の決め：root1227_arms39_plan.md §4・§5
#   python -I -X utf8 arms39_read.py food|both|all <pv-out/arms39 を開いた置き場>     food＝候補 1（food÷base）・both＝候補 2（both÷base と、1 本目だけ both÷food）・all＝両方を読んで〈結果ごとの決め〉の行を出す
#   終了コード：0＝止める線は鳴らない・1＝採らない・2＝決められない（列が無い・全部 0・母集合が空・数でない値・違う木・読み手が途中で止まった）・3＝止めて読む。2 つ以上なら 採らない＞決められない＞止めて読む の重い方。表が崩れている時は、線を読まずに 2。
#   all の終了コードは候補 1 の物（候補 2 の結果は〈決め〉の行に出す）。ただし、候補 1 だけが当たった時は 3（その場では採らない・止めて読む）、どちらかが決められない時は 2。
# 【腕】3 つとも種 21〜40・668 四半期・同じ計器の表。種 21〜30 と 31〜40 を別々に、同じ種の比の幾何平均で判じる。どちらかの組で超えたら破れ。10 種の全部で比が出なければ決められない。種 1〜20 の値は判じに混ぜない。
# 【止める線 9 本】（世界・全ての格の州）＝LINES。効きが無い時に鳴る率（どちらかの組）は m2330／m2339 の散りから：束で 候補 1 3.3／6.9%・候補 2 4.2／8.6%〈計算・arms39_plan_work/lines.txt〉。
#   死の数は wld（popclose_s）・率は cls（clsflow_s）・産出は 4 四半期の平均。
# 【揺れでは鳴らない線】完走しない種・異常・デッドロック・人口の帳の残差 1e-6 超が 1 件でも。推定の計算量が（組の平均で）280 秒を超える。
# 【候補 2 だけに足す害の線】4 財の値段 1840・1850 年 0.85 倍未満・4 財の工場の儲け 同 0.50 倍未満・工場のスロット 1850 年 0.90 倍未満・農家の 3 財の量 1850 年 世界 0.40 倍と清 0.25 倍未満（設計 §4-4 のまま・統計だけ幾何平均へ揃えた）。
# 【止めて読む】例外の名簿（植民地格・緯度 55 度以上・初めの人口 2 万人未満）でない州の空洞化が base より 1 つでも多い／稼ぎの足りない職人のうち食を買えた目安が 1816〜49 年に 15% 未満（食の仕組みが働いていない）／国庫の足りない月（全ての国・全期間の種ごとの和）の増えが、同じ種の対の符号を入れ替える並べ替えの検定（20 種・片側・2 万回）で 5% 未満／ハーネス不合格の種が base より 2 つ以上多い。
#   検定の期（全期間の和）と片側は文書に無い＝この読み手で決めた〈AI の推奨・確認待ち〉。期ごとの p は並べるだけ。検定は効きが無くても 5% で鳴る。
# 【基準の木】文書の決めは b8b4568d9（m2339）。依頼の〈origin/main の頭から枝を作る〉に従い 073170911 にした。違いは、報道の法の効きの線 (2341) と恒等の線 2 本。3 つの腕が同じ元に載るので比べは成り立つ。揺れの幅は m2330 と m2339 の物。
# 【弱い所】どの期と層を見るかは 38 回目の結果を知って選んだ。1 割までの害は見逃しうる（1 本目は真の比 1.1 倍で 67%・4 本目は 1.2 倍で 46% しか鳴らない）。38 回目に食の線が固定した線に当たって〈採らない〉になった事実は消えない。
import collections as C, json, math, os, random, re, sys
HERE = os.path.dirname(os.path.abspath(__file__)); NAN = float('nan'); S0, NP = int(os.environ.get('NF_S0', '1')), int(os.environ.get('NF_NP', '10')); GP = tuple((f'{a}〜{a + 9}', range(a, a + 10)) for a in (S0, S0 + 10)); S20 = range(S0, S0 + 20); NOS4 = {int(x) for x in os.environ.get('NF_NOS4', ','.join(map(str, range(11, 21)))).split(',') if x}; PARTS = 'abcd'[:20 // NP]; HALF = len(PARTS) // 2; GG = {GP[0][0]: PARTS[:HALF], GP[1][0]: PARTS[HALF:]}; ARMS = ('base', 'food', 'both'); QN = 668
N9 = ['イギリス', 'フランス', 'プロイセン', 'オーストリア', 'ロシア', '日本', 'アメリカ', '清', 'オスマン']; N6 = ['イギリス', 'フランス', 'ロシア', 'プロイセン', '清', 'アメリカ']   # N6＝帯の報告の〈6 大国〉と同じ並び（SelfPlay.TradeGdpMajorNames）
CLS = ['貴族', '農民', '工場労働者', '資本家', '技師', '兵士', '聖職者', '教師', '官僚', '医者', '商人', '職人', '使用人']; F3 = ('1816-1849', '1850-1899', '1900-1949'); F4 = ('1784-1815',) + F3; P5 = ('1784-1815', '1816-1849', '1850-1899', '1900-1929', '1930-1949'); G4 = ('衣料', '家具', '革製品', '陶磁器'); R3 = ('衣料', '家具', '革製品')
KEY = {'wld': ('year',), 'nat': ('year', 'nation'), 'cls': ('period', 'scope', 'class'), 'art': ('period', 'scope'), 'evt': ('period',), 'hand': ('year', 'scope'), 'good': ('year', 'scope', 'good'), 'sol': ('year', 'class'), 'fis': ('period', 'nation'), 'dft': ('period',), 'close': (), 'arty': ('year', 'scope'), 'run': ('period', 'scope', 'length'), 'hol': ('region',), 'sfm': ('period', 'nation'), 'qing': ('year',)}
MUST = {'wld': ('realGdp', 'popK', 'soldierK', 'famineK', 'foodMetPop', 'regions', 'dailyMet', 'dailyTotal', 'facRef', 'facRefQ4', 'slots', 'artisanK'), 'nat': ('realGdp', 'nominalGdp', 'popK', 'foodMet', 'soldierK', 'famineK', 'adminFill', 'stateReach', 'tradeGdp'), 'cls': ('personYearsK', 'famineK'), 'art': ('personYearsK', 'famineK', 'shortCash', 'shortEarn', 'shortSav'),
        'evt': ('events', 'wK', 'before', 'at', 'after'), 'hand': ('artisanK', 'capacity', 'output', 'capProfit', 'capInput', 'ratioNum', 'ratioDen', 'rawNum', 'rawDen'), 'good': ('qShop', 'qHome', 'qFactory', 'valueReal', 'factoryValueReal', 'factoryProfitReal', 'shopRef', 'valueGold'), 'sol': ('popK', 'eatenQty', 'metK'), 'fis': ('months', 'claimWelfare', 'claimMonths', 'revenue', 'claimOverGdpSum'), 'dft': ('nationQuarters', 'defaults', 'payBelow1Months', 'shortfallMonths'), 'close': ('lastQ', 'rows', 'maxRel', 'over', 'regions', 'hollow', 'half', 'nonfinite', 'famineGap', 'hollowOut'),
        'arty': ('personYearsK', 'famineK', 'deficit', 'famineAfterDeficit', 'shortEarn', 'shortCash', 'earnSum', 'billSum', 'inK', 'outK'), 'run': ('personMonthsK', 'famineK'), 'hol': ('firstK', 'peakK', 'lastK', 'hollow', 'exempt'), 'sfm': ('nationQuarters', 'shortfallMonths', 'payBelow1Months'), 'qing': ('adminFill', 'bureaucratK', 'artisanMonthsK', 'reachMonthsK', 'bill', 'shortfall', 'claim', 'asked')}   # 要る列。種ごとに列の和が正でなければ〈全部 0〉（ZERO の列は 0 が当たり前）
ZERO = {'defaults', 'payBelow1Months', 'shortfallMonths', 'maxRel', 'over', 'hollow', 'half', 'nonfinite', 'famineGap', 'hollowOut', 'hollow', 'exempt', 'reachMonthsK', 'claim', 'asked', 'shortfall'}; TEXT = {'nation', 'tier'}
WHY = []   # （重さ・文）0＝採らない・1＝決められない・2＝止めて読む
def a_out(): return [a for a in sys.argv[1:] if not a.startswith('--')][1]
def say(w, t): WHY.append((w, t)); print(('★★採らない ', '★★決められない ', '★止めて読む ')[w] + t)
def F(x):
    try: return float(x)
    except (TypeError, ValueError): return NAN
fin = lambda x: x == x and abs(x) != math.inf
def med(l): l = sorted(l); n = len(l); return (l[n // 2] + l[(n - 1) // 2]) / 2 if n else NAN
gm = lambda l: math.exp(sum(map(math.log, l)) / len(l)) if l else NAN   # 比の幾何平均
def load(D, arms):
    """走りの頭（表がそろうか・走った木・畳む台本・種・最後の四半期・列・全部 0・数でない値）を確かめて、表を返す"""
    p = next((a[6:] for a in sys.argv if a.startswith('--sha=')), os.path.join(a_out(), 'sha.json')); SHA = json.load(open(p, encoding='utf-8')); T = {a: {t: C.defaultdict(dict) for t in KEY} for a in arms}; H = {a: {} for a in arms}; print('== 0 走りの頭')
    for a in arms:
        if not re.fullmatch('[0-9a-f]{40}', SHA.get(a, '')): say(1, f'{a} の木の sha がまだ仮の字（{SHA.get(a)}）＝mkyml.py を本物の sha で回していない')
        for i, g in enumerate(PARTS):
            n = f'{a}_{g}'; e = f'{D}/{n}_error.txt'
            if os.path.exists(e): say(1, f'{n}_error.txt：' + open(e, encoding='utf-8').read()[:200].replace('\n', '／'))
            lost = [t for t in KEY if not os.path.exists(f'{D}/{n}_{t}.tsv')] + [t for t in ('b', 'info', 'cost') if not os.path.exists(f'{D}/{n}_{t}.txt')]
            if lost: say(1, f'{n} の表が無い {lost}'); continue
            j = open(f'{D}/{n}_info.txt', encoding='utf-8').readline().strip(); h = re.search(r'head=([0-9a-f]{40})', j); b = open(f'{D}/{n}_b.txt', encoding='utf-8').read(); c = open(f'{D}/{n}_cost.txt', encoding='utf-8').read()
            q = {k: F(m[1]) if (m := re.search(r, b)) else NAN for k, r in (('完走しない種', r'破綻（未完走）: (\d+)/'), ('異常', r'異常総数: (\d+)'), ('デッドロック', r'デッドロック発生: (\d+)/'), ('ハーネス不合格', r'ハーネス不合格を含む試合: (\d+)/'))}; q['計算量'] = F(m[1]) if (m := re.search(r'推定の計算量（1試合）: ([\d.]+)', c)) else NAN; H[a][g] = q; print(f'  {n} {j}', q)
            for l in b.splitlines():
                if l.startswith('異常の行'): print('    ' + l[:240])
            if not h or h[1] != SHA.get(a): say(1, f'{n} は違う木の走り（{h[1][:9] if h else "sha が無い"}・要るのは {str(SHA.get(a))[:9]}）')
            if not re.search(r'\brc=[01]\b', j): say(1, f'{n} の走りの終了の番号が 0 でも 1 でもない（{j[:40]}）')
            if any(x != x for x in q.values()): say(1, f'{n} の走りの報告か計算量が読めない {q}')
            for t in KEY:
                with open(f'{D}/{n}_{t}.tsv', encoding='utf-8') as f:
                    hd = f.readline().rstrip('\n').split('\t'); lack = [k for k in ('seed', *KEY[t], *MUST[t]) if k not in hd]
                    if lack: say(1, f'{n}_{t}.tsv に列が無い {lack}'); continue
                    for l in f:
                        r = dict(zip(hd, l.rstrip('\n').split('\t'))); s = int(r.pop('seed')); k = tuple(r.pop(x) for x in KEY[t]); v = {x: F(y) for x, y in r.items() if not (t == 'hol' and x in TEXT)}; lab = {x: r[x] for x in r if t == 'hol' and x in TEXT}
                        if len(v) + len(lab) + len(k) + 1 != len(hd) or not all(map(fin, v.values())): say(1, f'{n}_{t}.tsv 種 {s} {k} に数でない値か、欠けた列')
                        T[a][t][s][k] = {**v, **lab}
            for s in range(S0 + NP * i, S0 + NP * (i + 1)):
                k = T[a]['close'].get(s, {}).get(())
                if not k: say(1, f'{a} 種 {s} が無い'); continue
                if k['lastQ'] != QN - 1 and q['完走しない種'] == 0: say(1, f'{a} 種 {s} が最後の四半期まで無い（{k["lastQ"]:g}）')
                if k['nonfinite']: say(1, f'{a} 種 {s} の読む列に数でない値 {k["nonfinite"]:g} 件')
                if k['famineGap'] > 1e-4: say(1, f'{a} 種 {s} の飢えの死が 2 つの表で合わない（階級の和と州の和の差 {k["famineGap"]:.2g}）')
                for t in KEY:
                    if t == 'hol' or (t in ('hand', 'good') and s in NOS4): continue   # NOS4＝表 s4cost の無い生（S11）の種＝工房と 4 財の節は飛ばした。 半分を割った州が 1 つも無い種は空で正しい（数は close と照らす）
                    v = T[a][t].get(s, {})
                    if not v: say(1, f'{a} 種 {s} の表 {t} が空'); continue
                    z = [x for x in MUST[t] if x not in ZERO and not sum(r.get(x, 0) for r in v.values()) > 0]
                    if z: say(1, f'{a} 種 {s} の表 {t} の列が全部 0 {z}')
                h1 = [r for r in T[a]['hol'].get(s, {}).values()]
                if len(h1) != k['half'] or sum(r['hollow'] for r in h1) != k['hollow'] or sum(r['hollow'] and not r['exempt'] for r in h1) != k['hollowOut']: say(1, f'{a} 種 {s} の空洞化した州の名の表と、数の表が合わない')
                for p in F3[:2]:
                    x, y = (T[a][t].get(s, {}).get(u, {}).get('personYearsK', NAN) for t, u in (('art', (p, '世界')), ('cls', (p, '世界', '職人'))))
                    if not .95 * y <= x <= 1.05 * y: say(1, f'{a} 種 {s} の職人の人年 {p} が、月ごとの表と四半期の表で合わない（{x:.4g}・{y:.4g}）')
    return T, H
# ---- 物差し（T, 腕, 種 → 数。読めなければ NAN）
def cell(T, a, t, s, k, c): r = T[a][t].get(s, {}).get(k); return r[c] if r else NAN
wld = lambda y, c: lambda T, a, s: cell(T, a, 'wld', s, (str(y),), c)
def fam(p, sc, cls=None, c='famineK'):
    """期×母集合×階級の飢えの死（人年）の和。頼んだ階級の行が 1 つでも無ければ読めない（基線はどの期・どの母集合も 13 の階級がそろう〈測〉）"""
    def f(T, a, s): return sum(cell(T, a, 'cls', s, (p, sc, x), c) for x in (cls or CLS))
    return f
def div(f, g): return lambda T, a, s: x / y if (y := g(T, a, s)) > 0 and (x := f(T, a, s)) == x else NAN
def add(*fs): return lambda T, a, s: sum(f(T, a, s) for f in fs)
art = lambda p, sc, c: lambda T, a, s: cell(T, a, 'art', s, (p, sc), c)
hnd = lambda y, sc, c: lambda T, a, s: cell(T, a, 'hand', s, (str(y), sc), c)
good = lambda y, sc, c, gs=G4: lambda T, a, s: sum(cell(T, a, 'good', s, (str(y), sc, g), c) for g in gs)
making = lambda y: add(wld(y, 'facRefQ4'), good(y, '世界', 'shopRef'))
eat = lambda k, ys, c: lambda T, a, s: sum(cell(T, a, 'sol', s, (str(y), k), c) for y in ys)
SY = range(1820, 1941, 10); FY = range(1820, 1851, 10); met = lambda k, ys: div(eat(k, ys, 'metK'), eat(k, ys, 'popK')); eaten = lambda k, ys: lambda T, a, s: div(eat(k, ys, 'eatenQty'), eat(k, ys, 'popK'))(T, a, s) / 1.1
shock = lambda c: div(lambda T, a, s: sum(cell(T, a, 'evt', s, (p,), c) for p in F3), lambda T, a, s: sum(cell(T, a, 'evt', s, (p,), 'wK') for p in F3))
work = lambda y, sc: div(hnd(y, sc, 'output'), hnd(y, sc, 'capacity')); wage = lambda y, sc: div(hnd(y, sc, 'ratioNum'), hnd(y, sc, 'ratioDen')); raww = lambda y, sc: div(hnd(y, sc, 'rawNum'), hnd(y, sc, 'rawDen'))
def vals(T, a, f, S, k=1): return [k * x for s in S if fin(x := f(T, a, s))]
def mid(T, a, f, S, k=1): return med(vals(T, a, f, S, k))
def pair(T, me, f, S, bs='base'):
    """同じ種の比（me÷bs）。どちらかが 0 の種と、読めない種は抜く（幾何平均を取るため）"""
    return [y / x for s in S if fin(x := f(T, bs, s)) and fin(y := f(T, me, s)) and x > 0 and y > 0]
def price(T, me, S, c='valueReal', sc='世界', ys=(1840, 1850)):
    """4 財の値段の比（財ごとの単価の比を base の額で重み付け）"""
    o = []
    for s in S:
        n = d = 0.0
        for k in ((str(y), sc, g) for y in ys for g in G4):
            A, B = (T[a]['good'].get(s, {}).get(k) for a in ('base', me)); qa, qb = (sum(r[x] for x in ('qShop', 'qHome', 'qFactory')) if r else 0 for r in (A, B))
            if not (qa > 0 and qb > 0 and A[c] > 0): n = NAN; break
            n += A[c] * (B[c] / qb) / (A[c] / qa); d += A[c]
        if fin(n) and d > 0: o.append(n / d)
    return o
out = lambda m, pre: f'　予言 {pre[0]}〜{pre[1]}{"" if pre[0] <= m <= pre[1] else "＝外れ"}' if pre else ''
rng = lambda v, f='.2f': f'〔{min(v, default=NAN):{f}}〜{max(v, default=NAN):{f}}〕'
def ok(nm, gn, v, need=10):
    """母集合：10 種の全部で読めなければ決められない"""
    if len(v) < need: say(1, f'{nm} 種{gn} は読めない（比か値が出た種が {len(v)}/10）')
    return len(v) >= need
def ring(nm, gn, r, op, L, lv='', w=0, pre=None):
    m = gm(r); h = ok(nm, gn, r) and (m > L if op == '>' else m < L); print(f'  {nm} 種{gn}：{m:.3f} 倍{rng(r)}・増えた種 {sum(x > 1 for x in r)}/{len(r)}{lv}　線 {L} 倍{"超" if op == ">" else "未満"}{out(m, pre)}' + ('　★鳴る' if h else ''))
    if h: say(w, f'{nm} 種{gn}（{m:.3f} 倍）')
def rline(T, me, nm, f, op, L, pre=None, bs='base'):
    """比の線：同じ種の比の幾何平均が L を超える（op='>'）か割る（'<'）と鳴る"""
    for gn, S in GP: ring(nm, gn, pair(T, me, f, S, bs), op, L, f'（中央 {mid(T, bs, f, S):.4g}→{mid(T, me, f, S):.4g}）', pre=pre)
def common(T, H, me):
    """完走・異常・デッドロック・人口の帳・計算量（止める）／空洞化・ハーネス・国庫の足りない月（止めて読む）"""
    print('\n== 揺れでは鳴らない線と、止めて読む線')
    for a in ('base', me):
        q = {k: sum(x[k] for x in H[a].values()) for k in ('完走しない種', '異常', 'デッドロック')}; K = [T[a]['close'][s][()] for s in S20]; ov = sum(r['over'] for r in K); t = f'{a}：' + '・'.join(f'{k} {v:g}' for k, v in q.items()) + f'・人口の帳の残差が 1e-6 を超える行 {ov:g}'; print(f'  {t}（最大 {max(r["maxRel"] for r in K):.2g}）')
        if any(q.values()) or ov: say(1 if a == 'base' else 0, t)
    v = {a: [sum(H[a][g]['計算量'] for g in gg) / len(gg) for gg in GG.values()] for a in ('base', me)}; print('  推定の計算量（秒・上限 280）：' + '　'.join(f'{a} 種{GP[0][0]} {x:.1f}・種{GP[1][0]} {y:.1f}' for a, (x, y) in v.items()))
    if max(v[me]) > 280: say(0, f'推定の計算量が 280 秒を超える（{v[me][0]:.1f}・{v[me][1]:.1f}）')
    for gn, S in GP:
        gg = GG[gn]; ho, hi, ha = ([sum(T[a]['close'][s][()][c] for s in S) for a in ('base', me)] for c in ('hollowOut', 'hollow', 'half')); hf = [sum(H[a][g]['ハーネス不合格'] for g in gg) for a in ('base', me)]
        print(f'  種{gn}：空洞化した州（例外の名簿の外）{ho[0]:g}→{ho[1]:g}・名簿の内も入れて {hi[0]:g}→{hi[1]:g}・頂点の 1/2 を割った州（記録）{ha[0]:g}→{ha[1]:g}・ハーネス不合格の種 {hf[0]:g}→{hf[1]:g}')
        if ho[1] > ho[0]: say(2, f'例外の名簿の外の州の空洞化が増えた 種{gn}（{ho[0]:g}→{ho[1]:g}）')
        if hf[1] >= hf[0] + 2: say(2, f'ハーネス不合格の種が 2 つ以上増えた 種{gn}（{hf[0]:g}→{hf[1]:g}）')
    for a in ('base', me):
        for s in S20:
            for (n,), h in T[a]['hol'].get(s, {}).items():
                if h['hollow']: print(f'    空洞化 {a} 種 {s}：{n}（{h["nation"]}・{h["tier"]}・緯度 {h["lat"]:.1f}）初め {h["firstK"]:,.1f}・頂点 {h["peakK"]:,.1f}→終わり {h["lastK"]:,.2f} 千人・例外の名簿の{"内" if h["exempt"] else "外"}')
    def perm(ps):
        d = [sum(cell(T, me, 'dft', s, (p,), 'shortfallMonths') - cell(T, 'base', 'dft', s, (p,), 'shortfallMonths') for p in ps) for s in S20]
        if not all(map(fin, d)): return NAN, NAN
        rnd = random.Random(39); t = sum(d); n = 20000 if ps == P5 else 4000; return t, (1 + sum(sum(x if rnd.random() < .5 else -x for x in d) >= t for _ in range(n))) / (n + 1)
    for ps in (P5, *((p,) for p in P5)):
        t, p = perm(ps); print(f'  国庫の足りない月（全ての国・20 種の和・{ps[0][:4]}〜{ps[-1][-4:]} 年）の増え {t:+.0f}・並べ替えの検定（片側）p={p:.3f}' + ('' if ps == P5 else '　（記録）'))
        if ps == P5 and p != p: say(1, '国庫の足りない月が読めない')
        if ps == P5 and p < .05: say(2, f'国庫の足りない月が増えた（{t:+.0f} 月・p={p:.3f}）')
def record(T, me):
    print(f'\n== 記録（止めない）：{me}÷base・同じ種の比の幾何平均〔最小〜最大〕'); YS = (1820, 1850, 1880, 1913, 1949)
    def show(nm, f, ys=YS):
        for gn, S in GP: print(f'  {nm} 種{gn}：' + '　'.join(f'{y} 年 ' + (f'{gm(r):.3f}{rng(r)}' if (r := pair(T, me, f(y), S)) else '—') for y in ys))
    nat = lambda y, n, c: lambda T, a, s: cell(T, a, 'nat', s, (str(y), n), c); DY = (1820, 1850, 1900, 1913, 1949)
    show('世界の実質の産出', lambda y: wld(y, 'realGdp')); show('世界の人口', lambda y: wld(y, 'popK')); show('世界の兵の数', lambda y: wld(y, 'soldierK')); show('世界の食の届き', lambda y: div(wld(y, 'foodMetPop'), wld(y, 'popK'))); show('世界の日用の届いた量', lambda y: wld(y, 'dailyMet'), DY); show('工場の産出（参照の値段）', lambda y: wld(y, 'facRef'), DY)
    for c, lab in (('realGdp', '実質の産出'), ('popK', '人口'), ('soldierK', '兵の数')):
        for n in N9: show(f'{n} {lab}', lambda y: nat(y, n, c))
    for c, lab in (('adminFill', '行政の足り具合（adminFillShare）'), ('stateReach', '国の届き（stateReachShare）')):
        for y in YS:
            for gn, S in GP: print(f'  {lab} {y} 年 種{gn}：' + '　'.join(f'{n} {mid(T, "base", nat(y, n, c), S):.3f}→{mid(T, me, nat(y, n, c), S):.3f}' for n in N9))
    six = lambda y: lambda T, a, s: sum(v) / len(v) if (v := [x for n in N6 if fin(x := nat(y, n, 'tradeGdp')(T, a, s))]) else NAN
    for gn, S in GP: print(f'  6 大国の貿易÷GDP %（居る国の平均・種の中央）種{gn}：' + '　'.join(f'{y} 年 {mid(T, "base", six(y), S, 100):.2f}→{mid(T, me, six(y), S, 100):.2f}' for y in YS))
    print('  -- 階級×期の飢えの死（10 種の中央・千人・base→腕・後ろは人年に対する年%）')
    for sc in ('世界', '9国'):
        for p in F4:
            for gn, S in GP: print(f'  {sc} {p} 種{gn}：' + '　'.join(f'{x or "全ての層"} {mid(T, "base", f, S):,.1f}→{mid(T, me, f, S):,.1f}（{mid(T, "base", div(f, n), S, 100):.3f}→{mid(T, me, div(f, n), S, 100):.3f}%）' for x in [None] + CLS for f, n in [(fam(p, sc, x and [x]), fam(p, sc, x and [x], 'personYearsK'))]))
    print('  -- 給付の請求（主な 9 国・国の中だけで割る。10 種の和）')
    for p in P5:
        for gn, S in GP: z = lambda a, n, c: sum(T[a]['fis'][s][p, n][c] for s in S if (p, n) in T[a]['fis'][s]); q = lambda a, n, c, d: 100 * z(a, n, c) / x if (x := z(a, n, d)) > 0 else NAN; print(f'  {p} 種{gn}：' + '　'.join(f'{n} ÷産出 {q("base", n, "claimOverGdpSum", "months"):.3f}→{q(me, n, "claimOverGdpSum", "months"):.3f}%・÷歳入 {q("base", n, "claimWelfare", "revenue"):.2f}→{q(me, n, "claimWelfare", "revenue"):.2f}%' for n in N9))
    print('  -- 国債の不履行と払えない月（全ての国・10 種の和）')
    for p in P5:
        for gn, S in GP: print(f'  {p} 種{gn}：' + '・'.join(lab + ' ' + '→'.join(f'{sum(cell(T, a, "dft", s, (p,), c) for s in S):.0f}' for a in ('base', me)) for lab, c in (('不履行', 'defaults'), ('支払い率が 1 を切る月', 'payBelow1Months'), ('足りない月', 'shortfallMonths'))))
PER = ('1784-1815', '1816-1849', '1826-1829', '1820-1835', '1850-1899', '1900-1949'); WHO = (('全ての層', None), ('職人', ['職人']), ('工場労働者', ['工場労働者']), ('資本家', ['資本家']), ('使用人', ['使用人']), ('医者と教師', ['医者', '教師']))
deaths = lambda a_, b_: lambda T, a, s: sum(cell(T, a, 'wld', s, (str(y),), 'famineK') for y in range(a_, b_ + 1))
rate = lambda p, cl, sc='世界': div(fam(p, sc, cl), fam(p, sc, cl, 'personYearsK'))
aty = lambda a_, b_, c, sc='世界': lambda T, a, s: sum(cell(T, a, 'arty', s, (str(y), sc), c) for y in range(a_, b_ + 1))
fed = lambda p: lambda T, a, s: 100 * (1 - x) if fin(x := div(art(p, '世界', 'shortCash'), art(p, '世界', 'shortEarn'))(T, a, s)) else NAN   # 稼ぎの足りない職人のうち食を買えた目安 %
red = lambda a_, b_: div(aty(a_, b_, 'deficit'), aty(a_, b_, 'personYearsK')); nxt = lambda a_, b_: div(aty(a_, b_, 'famineAfterDeficit'), aty(a_, b_, 'famineK'))
LINES = [('死の数・世界の全ての層 1816〜1949 年の和', deaths(1816, 1949), '>', 1.11, (.70, .92), (1.10, 1.60)), ('死の数・世界の全ての層 1784〜1815 年', deaths(1784, 1815), '>', 1.12, (.95, 1.08), (.93, 1.08)), ('死の数・世界の全ての層 1820〜35 年', deaths(1820, 1835), '>', 1.22, None, None),
         ('死の数・世界の全ての層 1850〜99 年', deaths(1850, 1899), '>', 1.28, (.80, 1.00), (1.2, 2.0)), ('死の数・世界の全ての層 1900〜49 年', deaths(1900, 1949), '>', 1.30, (.65, 1.00), (1.2, 3.0)), ('死の率・職人 1816〜49 年', rate('1816-1849', ['職人']), '>', 1.30, None, None), ('死の率・工場労働者 1816〜49 年', rate('1816-1849', ['工場労働者']), '>', 1.40, None, None),
         ('世界の実質の産出 1850 年', wld(1850, 'realGdp'), '<', .95, None, None), ('世界の実質の産出 1900 年', wld(1900, 'realGdp'), '<', .93, None, None)]
def lines(T, H, me):
    i = 4 if me == 'food' else 5; print(f'\n== {me}÷base：止める線 9 本（文書 §4）')
    for L in LINES: rline(T, me, L[0], *L[1:4], pre=L[i])
    if me == 'both':
        rline(T, me, '〈food と比べて〉' + LINES[0][0], *LINES[0][1:4], bs='food'); print('\n== both÷base：害の線（設計 §4-4）')
        for gn, S in GP: ring('4 財の値段 1840・1850 年 世界（物価で割る）', gn, price(T, me, S), '<', .85)
        for nm, f, x in (('4 財の工場の儲け 1840・1850 年 世界', add(*(good(y, '世界', 'factoryProfitReal') for y in (1840, 1850))), .5), ('工場ぜんぶのスロット 1850 年 世界', wld(1850, 'slots'), .9), ('農家の 3 財の量 1850 年 世界', good(1850, '世界', 'qHome', R3), .4), ('農家の 3 財の量 1850 年 清', good(1850, '清', 'qHome', R3), .25)): rline(T, me, nm, f, '<', x)
    common(T, H, me)
    for gn, S in GP:
        nm = '稼ぎの足りない職人のうち食を買えた目安 1816〜49 年'; v = vals(T, me, fed('1816-1849'), S); m = med(v); h = ok(nm, gn, v) and m < 15; print(f'  {nm}（世界・%・種の中央）種{gn}：{mid(T, "base", fed("1816-1849"), S):.1f}→{m:.1f}{rng(v, ".0f")}　線 15 未満' + ('　★鳴る' if h else ''))
        if h: say(2, f'食の仕組みが働いていない＝{nm} 種{gn}（{m:.1f}%）')
def reads(T, me):
    print(f'\n== 必ず読む行と予言（{me}・外れは報告の先頭に書く・採否は変えない）'); i = me == 'both'
    def ratio(nm, f, pre): [print(f'  {nm} 種{gn}：{(m := gm(r := pair(T, me, f, S))):.3f} 倍{rng(r)}・増えた種 {sum(x > 1 for x in r)}/{len(r)}{out(m, pre[i])}') for gn, S in GP]
    def level(nm, f, pre, k=1): [print(f'  {nm} 種{gn}：{mid(T, "base", f, S, k):.3f}→{(m := mid(T, me, f, S, k)):.3f}{out(m, pre[i])}') for gn, S in GP]
    for p, x in (('1816-1849', ((35, 50), (30, 50))), ('1850-1899', ((12, 25), (15, 45)))): level(f'稼ぎの足りない職人のうち食を買えた目安 % {p}', fed(p), x)
    ratio('全ての層の死の数 1816〜49 年', deaths(1816, 1849), ((.60, .85), (.95, 1.35))); ratio('職人の死の数 1816〜49 年', fam('1816-1849', '世界', ['職人']), ((.35, .70), (.9, 1.6)))
    level('職人の飢えの率 年% 1816〜49 年', rate('1816-1849', ['職人']), ((.12, .22), (.18, .32)), 100); level('職人の飢えの率 年% 1850〜99 年', rate('1850-1899', ['職人']), ((.20, .40), (.08, .22)), 100); ratio('職人の人年 1900〜49 年', fam('1900-1949', '世界', ['職人'], 'personYearsK'), ((1.0, 2.0), (30, 1e9)))
    ratio('赤字の人月の割合 1816〜49 年（予言は食だけ 1.0〜1.2 倍）', red(1816, 1849), ((1.0, 1.2), None)); level('赤字の人月の割合 % 1816〜49 年', red(1816, 1849), (None, (1.2, 2.0)), 100); level('赤字の人月の割合 % 1850〜99 年', red(1850, 1899), (None, (1.0, 2.5)), 100); level('赤字の次の月に出た職人の死の割合 % 1816〜49 年', nxt(1816, 1849), ((30, 55), (50, 75)), 100)
    print('  -- 死の数＝人数の分×1 人あたりの率の分（世界・同じ種の比の幾何平均。比が出ない種は抜くので、種の数を見る）')
    for lab, cl in WHO:
        for p in PER:
            for gn, S in GP: d, n = fam(p, '世界', cl), fam(p, '世界', cl, 'personYearsK'); g = [s for s in S if pair(T, me, d, [s])]; r = pair(T, me, d, g); print(f'  {lab} {p} 種{gn}：数 {gm(r):.3f}{rng(r)}＝人数 {gm(pair(T, me, n, g)):.3f}×率 {gm(pair(T, me, div(d, n), g)):.3f}・増えた種 {sum(x > 1 for x in r)}/{len(r)}（千人 {mid(T, "base", d, S):,.1f}→{mid(T, me, d, S):,.1f}）')
    print('  -- 職人の年ごと（10 種の和で割る）：人年 千人・死 千人・赤字の人月 %・赤字の次の月の死 %・稼ぎの足りない %・手元の足りない %・入り−出 千人')
    for sc in ('世界', '清', '清の外'):
        for gn, S in GP:
            for y in (*range(1816, 1840), *range(1840, 1950, 10)):
                def z(a, c): return sum(cell(T, a, 'arty', s, (str(y), sc), c) for s in S)
                q = lambda a, c, d: 100 * z(a, c) / x if (x := z(a, d)) > 0 else NAN; print(f'  {sc} {y} 種{gn}：' + '　'.join(f'{a} {z(a, "personYearsK") / 10:,.0f}・{z(a, "famineK") / 10:,.1f}・{q(a, "deficit", "personYearsK"):.2f}・{q(a, "famineAfterDeficit", "famineK"):.0f}・{q(a, "shortEarn", "personYearsK"):.1f}・{q(a, "shortCash", "personYearsK"):.1f}・{(z(a, "inK") - z(a, "outK")) / 10:+,.0f}' for a in ('base', me)))
    print('  -- 稼ぎの足りない月の続いた長さごとの、職人の人月（百万）と死（千人）（10 種の平均）')
    for sc in ('世界', '清'):
        for p in F4:
            for gn, S in GP: print(f'  {sc} {p} 種{gn}：' + '　'.join(f'{k} か月目 ' + '→'.join(f'{sum((T[a]["run"].get(s, {}).get((p, sc, k)) or {}).get("personMonthsK", 0) for s in S) / 1e4:,.1f}・{sum((T[a]["run"].get(s, {}).get((p, sc, k)) or {}).get("famineK", 0) for s in S) / 10:,.1f}' for a in ('base', me)) for k in ('0', '1', '2', '3-6', '7+')))
    print('  -- 食の単価の 1.3 倍超の跳ね：起きる率（跳ねの州月÷職人の居る州月 %）と、次の月÷前の月の食の外の届き')
    for p in F3:
        for gn, S in GP: e = lambda a, c: sum(cell(T, a, 'evt', s, (p,), c) for s in S); print(f'  {p} 種{gn}：' + '　'.join(f'{a} {100 * e(a, "events") / e(a, "months"):.3f}%（母数 {e(a, "months"):,.0f} 州月）・{e(a, "after") / e(a, "before") if e(a, "before") > 0 else NAN:.3f}' for a in ('base', me)))
    print('  -- 国庫の足りない月が多い国（全期間・20 種の和・腕の多い順 12）'); N = C.Counter(); M = C.Counter()
    for s in S20:
        for (p, n), v in T[me]['sfm'][s].items(): N[n] += v['shortfallMonths']
        for (p, n), v in T['base']['sfm'][s].items(): M[n] += v['shortfallMonths']
    print('  ' + '・'.join(f'{n} {M[n]:.0f}→{N[n]:.0f}' for n in sorted({*N, *M}, key=lambda n: -max(N[n], M[n]))[:12]))
    print('  -- 清の行政と給付（10 種の中央）：行政の足り具合・官僚 百万人・職人への給付の届き・給付の請求÷足りない額')
    qn = lambda y, c: lambda T, a, s: cell(T, a, 'qing', s, (str(y),), c)
    for gn, S in GP:
        for y in (1816, *range(1820, 1836), 1840, 1850, 1870, 1900): print(f'  {y} 種{gn}：' + '　'.join(f'{a} {mid(T, a, qn(y, "adminFill"), S):.3f}・{mid(T, a, qn(y, "bureaucratK"), S, 1e-3):.2f}・{mid(T, a, div(qn(y, "reachMonthsK"), qn(y, "artisanMonthsK")), S):.3f}・{mid(T, a, div(qn(y, "claim"), qn(y, "shortfall")), S):.3f}' for a in ('base', me)))
def handrec(T, me):
    print('\n== hand の記録（10 種の中央・base→腕）'); X = lambda f, S, k=1, m='.2f': f'{mid(T, "base", f, S, k):{m}}→{mid(T, me, f, S, k):{m}}'; YH = (1800, 1820, 1850, 1870, 1900); al = lambda y, z: add(*(good(y, z, k) for k in ('qShop', 'qHome', 'qFactory')))
    for gn, S in GP:
        for z in ('全部', '本国', '植民地', '清'): print(f'  種{gn} {z}：' + '　'.join(f'{y} 年 職人 {X(hnd(y, z, "artisanK"), S, 1, ",.1f")} 千人・働いた {X(work(y, z), S)}・稼ぎの比 {X(wage(y, z), S)}（和÷和 {X(raww(y, z), S)}）・素材の届き {X(div(hnd(y, z, "capInput"), hnd(y, z, "capacity")), S)}' for y in YH))
        for z in ('世界', '清'): print(f'  種{gn} {z} 4 財の量の割合 %（工房・家内工業・工場）：' + '　'.join(f'{y} 年 ' + '・'.join(X(div(good(y, z, c), al(y, z)), S, 100, '.1f') for c in ('qShop', 'qHome', 'qFactory')) for y in YH))
        for z in ('世界', '9国', '清'): print(f'  種{gn} {z} 職人：' + '　'.join(f'{p} 飢えの死 {X(art(p, z, "famineK"), S, 1, ",.0f")} 千人（年 {X(div(art(p, z, "famineK"), art(p, z, "personYearsK")), S, 100)}%）・手持ちが食に足りない {X(div(art(p, z, "shortCash"), art(p, z, "personYearsK")), S, 100, ".0f")}%' for p in F4))
def judge(T, H, me):
    """候補 1 つを読んで（重さ, 理由の並び）を返す。重さ 0＝採らない・1＝決められない・2＝止めて読む・3＝鳴らない"""
    WHY.clear(); print(f'\n######## 候補 {"1＝食だけ" if me == "food" else "2＝2 本重ね"}（{me}）'); lines(T, H, me); w = list(WHY); reads(T, me)
    if me == 'both': handrec(T, me)
    record(T, me); assert len(WHY) == len(w), '記録の節が判じを変えた'; return min((k for k, _t in w), default=3), sorted(w)
def show(me, k, w):
    print(f'\n== 判じ {me}：' + ('★★採らない', '★★決められない', '★止めて読む', '止める線は鳴らない')[k]); G = C.Counter(t.split(' 種')[0] for q, t in w if q != 1)
    for q, t in w[:40]: print('   ・', ('採らない', '決められない', '止めて読む')[q], t + ('' if q == 1 or ' 種' not in t else '　' + ('両方の組' if G[t.split(' 種')[0]] > 1 else '片方の組だけ')))
def main():
    a = [x for x in sys.argv[1:] if not x.startswith('--')]
    if len(a) != 2 or a[0] not in ('food', 'both', 'all'): print('使い方：arms39_read.py food|both|all <置き場>'); return 2
    try:
        T, H = load(a[1].rstrip('/\\'), ('base', 'food') if a[0] == 'food' else ARMS)
        if WHY: show('走りの頭', 1, sorted(WHY)); return 2
        R = {me: judge(T, H, me) for me in (('food', 'both') if a[0] == 'all' else (a[0],))}
        for me, (k, w) in R.items(): show(me, k, w)
        if a[0] != 'all': return (1, 2, 3, 0)[R[a[0]][0]]
        f, b = R['food'][0], R['both'][0]; print('\n== 結果ごとの決め〈AI の推奨・確認待ち〉')
        if 1 in (f, b): print('  決められない＝表か走りを直してから読む' + ('（候補 1 は線に当たった＝採らない は変わらない）' if f == 0 else '')); return 2
        if f == 0 and b == 0: print('  2 本とも採らない。線も種も足さずに設計へ戻す'); return 1
        if f == 0: print('  候補 1 だけが当たった＝止めて読む（食の害を手間が打ち消した形か、偶然か）。その場では採らない'); return 3
        if f == 2: print('  候補 1 に止めて読む線が在る＝先に読む')
        if b == 0: print('  食だけを合流へ渡す。手間の線は採らず、枝を残して設計へ戻す。次の線は日用の財を安い順に買う形（root1227_artisanfall.md §1）')
        else:
            q = {n: [gm(pair(T, 'both', g, S)) for _gn, S in GP] for n, g in (('職人の死の数 1816〜49 年', fam('1816-1849', '世界', ['職人'])), ('赤字の人月の割合 1816〜49 年', red(1816, 1849)), ('赤字の人年（数・記録）1816〜49 年', aty(1816, 1849, 'deficit')))}; print('  ' + '・'.join(f'{n} {x[0]:.3f}／{x[1]:.3f} 倍' for n, x in q.items())); dn = [max(x) < 1 for x in list(q.values())[:2]]
            print('  ' + ('2 本を渡す' + ('（ただし候補 2 に止めて読む線が在る＝先に読む）' if b == 2 else '') if all(dn) else '食だけを渡す。日用の買い方の線の後で 2 本を測り直す（' + '・'.join(n for n, x in zip(q, dn) if not x) + ' が base より減っていない）'))
        return 3 if f == 2 else 0
    except Exception as e: print(f'\n== 判じ：★★決められない　読み手が表を読めない：{type(e).__name__} {e}'); return 2   # 途中で止まった読みを、終了コード 1（採らない）と取り違えない
if __name__ == '__main__': sys.exit(main())
