# 日用の買い方の線の、合流の読み手：D:/PoB_work/preview_1223/arms40_read.py（sha1 a45ae208）の写し。base＝食の線が入った後の基線・goods＝合流の腕。種 1〜10＝M・種 11〜20＝S11。
#   替えたのは、走りの分け方（5 種ずつ 4 つ→10 種ずつ 2 つ）・木の sha の置き場・S11 で工房と 4 財の節を飛ばす事だけ。止める線 11 本・働いた事の線・検定・式は 1 字も替えていない。
#   足したのは、束の線 2 本（LINE2）と、必ず書く行（more）。元の 20 種を見た後・合流の結果の前に固定した（2026-12-28）。決めは全て〈AI の推奨・確認待ち〉。
#   使い方：python -I -X utf8 read_gb.py <fold_gb.py の出力>。終了コードは下のとおり（表 reg が無ければ 2）。
#   環境の値（写しの確かめ用・合流では付けない）：GB_NP＝1 つの走りの種の数・GB_NOS4＝表 s4cost の無い種・GB_OLD=1＝足した所を出さない。GB_NP=5 GB_NOS4= GB_OLD=1 で元の走り（out_arms40）を読むと read_all.txt と同じ字が出る（reader_check.txt）。
#   下の〈予言〉の数は元の走りの前の物。合流の予言は席の文書 §5 と PRE2 に在る。
# 40 回目の読み：base（fx/nextfood3＝食の代金を残す線）・goods（その上に日用の財の買い方の線 fx/goodsbuy）。線・予言・読み方は走りの前に固定（2026-12-28）。決めは全て〈AI の推奨・確認待ち〉。元の決め：root1228_goodsbuy.md §7 と〈実装の記録〉
#   python -I -X utf8 arms40_read.py <pv-out/arms40 を開いた置き場>
#   終了コード：0＝止める線は鳴らない・1＝採らない・2＝決められない（列が無い・全部 0・母集合が空・数でない値・違う木・読み手が途中で止まった）・3＝止めて読む。2 つ以上なら 採らない＞決められない＞止めて読む の重い方。表が崩れている時は、線を読まずに 2。
# 【腕】2 つとも種 1〜20・668 四半期・同じ計器の表。種 1〜10 と 11〜20 を別々に、同じ種の比（goods÷base）の幾何平均で判じる。どちらかの組で超えたら破れ。10 種の全部で比が出なければ決められない。
# 【止める線 11 本】LINES。見る物は設計 §7 のまま。数は、この元（食の線の後）の種 21〜40 の違う種どうしの対を 8,000 回組み直した 1% 点（外側へ 2 桁に丸めた）に置き直した。
#   訳：設計の数は m2344 の揺れから出した物で、この元に当てると 11 本のどれかが、効きが無くても 23% で鳴る（arms40/noise40.txt）。線 9（日用の充足）だけは設計の 0.88 のまま（予言 0.92〜0.97 が 1% 点より下に在るため）。線 10 は設計の 1.41 より厳しい。
#   設計の元の数に当たるかも必ず並べて書く（採否は変えない）。
# 【働いた事の線】1850〜90 年の 5 つの写し（sellr_s・全ての格の州）で、衣料・家具・革製品・石鹸の需要が 1 か月で 2 倍以上か半分以下に跳ねた州の割合が、どれも 3% 以下。超えたら〈読みが違う〉として採らない。base がどれも 3% を超えていなければ決められない。
# 【揺れでは鳴らない線】完走しない種・異常・デッドロック・人口の帳の残差 1e-6 超が 1 件でも・例外の名簿の外の州の空洞化が base より 1 つでも多い（設計 §7）・推定の計算量が（組の平均で）280 秒を超える（39 回目から引き継ぐ）。
# 【止めて読む】国庫の足りない月の増えが並べ替えの検定（片側）で 5% 未満・ハーネス不合格の種が base より 2 つ以上多い（どちらも 39 回目から引き継ぐ。検定は効きが無くても 5% で鳴る）。
# 【弱い所】工場労働者の線は粗い（種の散り 0.25／0.37）。食の線を入れた元は m2344 より散りが大きいので、置き直した線は設計の線より害を見逃しやすい（線 5 は 1.28→1.37）。
import collections as C, json, math, os, random, re, sys
HERE = os.path.dirname(os.path.abspath(__file__)); NAN = float('nan'); GP = (('1〜10', range(1, 11)), ('11〜20', range(11, 21))); S20 = range(1, 21); NP = int(os.environ.get('GB_NP', '10')); NOS4 = {int(x) for x in os.environ.get('GB_NOS4', ','.join(map(str, range(11, 21)))).split(',') if x}; OLD = os.environ.get('GB_OLD') == '1'; PARTS = 'abcd'[:20 // NP]; HALF = len(PARTS) // 2; ARMS = ('base', 'goods'); QN = 668
N9 = ['イギリス', 'フランス', 'プロイセン', 'オーストリア', 'ロシア', '日本', 'アメリカ', '清', 'オスマン']; N6 = ['イギリス', 'フランス', 'ロシア', 'プロイセン', '清', 'アメリカ']   # N6＝帯の報告の〈6 大国〉と同じ並び（SelfPlay.TradeGdpMajorNames）
CLS = ['貴族', '農民', '工場労働者', '資本家', '技師', '兵士', '聖職者', '教師', '官僚', '医者', '商人', '職人', '使用人']; F3 = ('1816-1849', '1850-1899', '1900-1949'); F4 = ('1784-1815',) + F3; P5 = ('1784-1815', '1816-1849', '1850-1899', '1900-1929', '1930-1949'); G4 = ('衣料', '家具', '革製品', '陶磁器'); R3 = ('衣料', '家具', '革製品')
KEY = {'wld': ('year',), 'nat': ('year', 'nation'), 'cls': ('period', 'scope', 'class'), 'art': ('period', 'scope'), 'evt': ('period',), 'hand': ('year', 'scope'), 'good': ('year', 'scope', 'good'), 'sol': ('year', 'class'), 'fis': ('period', 'nation'), 'dft': ('period',), 'close': (), 'arty': ('year', 'scope'), 'run': ('period', 'scope', 'length'), 'hol': ('region',), 'sfm': ('period', 'nation'), 'qing': ('year',), 'jmp': ('year', 'good'), 'day': ('start', 'nation', 'class'), 'sav': ('year', 'nation', 'class'), 'und': ('year', 'good'), 'hhg': ('start', 'good'), 'dis': ('year',), 'mon': ('year', 'nation')}
MUST = {'wld': ('realGdp', 'popK', 'soldierK', 'famineK', 'foodMetPop', 'regions', 'dailyMet', 'dailyTotal', 'facRef', 'facRefQ4', 'slots', 'artisanK'), 'nat': ('realGdp', 'nominalGdp', 'popK', 'foodMet', 'soldierK', 'famineK', 'adminFill', 'stateReach', 'tradeGdp'), 'cls': ('personYearsK', 'famineK'), 'art': ('personYearsK', 'famineK', 'shortCash', 'shortEarn', 'shortSav'),
        'evt': ('events', 'wK', 'before', 'at', 'after'), 'hand': ('artisanK', 'capacity', 'output', 'capProfit', 'capInput', 'ratioNum', 'ratioDen', 'rawNum', 'rawDen'), 'good': ('qShop', 'qHome', 'qFactory', 'valueReal', 'factoryValueReal', 'factoryProfitReal', 'shopRef', 'valueGold', 'shopReal'), 'sol': ('popK', 'eatenQty', 'metK'), 'fis': ('months', 'claimWelfare', 'claimMonths', 'revenue', 'claimOverGdpSum'), 'dft': ('nationQuarters', 'defaults', 'payBelow1Months', 'shortfallMonths'), 'close': ('lastQ', 'rows', 'maxRel', 'over', 'regions', 'hollow', 'half', 'nonfinite', 'famineGap', 'hollowOut'),
        'arty': ('personYearsK', 'famineK', 'deficit', 'famineAfterDeficit', 'shortEarn', 'shortCash', 'earnSum', 'billSum', 'inK', 'outK', 'cashSum', 'cashK'), 'run': ('personMonthsK', 'famineK'), 'hol': ('firstK', 'peakK', 'lastK', 'hollow', 'exempt'), 'sfm': ('nationQuarters', 'shortfallMonths', 'payBelow1Months'), 'qing': ('adminFill', 'bureaucratK', 'artisanMonthsK', 'reachMonthsK', 'bill', 'shortfall', 'claim', 'asked'),
        'jmp': ('states', 'jump', 'up', 'demand'), 'day': ('pay', 'qty', 'refQty', 'payAll', 'receipt'), 'sav': ('sizeK', 'savings', 'earned', 'paid'), 'und': ('demand', 'shortage', 'ref'), 'hhg': ('qty',), 'dis': ('massK', 'discontent', 'militancy'), 'mon': ('value',)}   # 要る列。種ごとに列の和が正でなければ〈全部 0〉（ZERO の列は 0 が当たり前）
ZERO = {'defaults', 'payBelow1Months', 'shortfallMonths', 'maxRel', 'over', 'hollow', 'half', 'nonfinite', 'famineGap', 'hollowOut', 'hollow', 'exempt', 'reachMonthsK', 'claim', 'asked', 'shortfall', 'jump', 'up'}; TEXT = {'nation', 'tier'}
if not OLD: KEY['reg'] = ('period', 'region'); MUST['reg'] = ('firstIn9', 'famineIn9', 'famineOut9', 'popYearsIn9', 'popYearsOut9')
WHY = []   # （重さ・文）0＝採らない・1＝決められない・2＝止めて読む
def say(w, t): WHY.append((w, t)); print(('★★採らない ', '★★決められない ', '★止めて読む ')[w] + t)
def F(x):
    try: return float(x)
    except (TypeError, ValueError): return NAN
fin = lambda x: x == x and abs(x) != math.inf
def med(l): l = sorted(l); n = len(l); return (l[n // 2] + l[(n - 1) // 2]) / 2 if n else NAN
gm = lambda l: math.exp(sum(map(math.log, l)) / len(l)) if l else NAN   # 比の幾何平均
def load(D, arms):
    """走りの頭（表がそろうか・走った木・畳む台本・種・最後の四半期・列・全部 0・数でない値）を確かめて、表を返す"""
    p = next((a[6:] for a in sys.argv if a.startswith('--sha=')), os.path.join([a for a in sys.argv[1:] if not a.startswith('--')][0], 'sha.json')); SHA = json.load(open(p, encoding='utf-8')); T = {a: {t: C.defaultdict(dict) for t in KEY} for a in arms}; H = {a: {} for a in arms}; print('== 0 走りの頭')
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
                        r = dict(zip(hd, l.rstrip('\n').split('\t'))); s = int(r.pop('seed')); k = tuple(r.pop(x) for x in KEY[t]); v = {x: F(y) for x, y in r.items() if not (t == 'hol' and x in TEXT or x == 'firstNation')}; lab = {x: r[x] for x in r if t == 'hol' and x in TEXT or x == 'firstNation'}
                        if len(v) + len(lab) + len(k) + 1 != len(hd) or not all(map(fin, v.values())): say(1, f'{n}_{t}.tsv 種 {s} {k} に数でない値か、欠けた列')
                        T[a][t][s][k] = {**v, **lab}
            for s in range(1 + NP * i, 1 + NP * (i + 1)):
                k = T[a]['close'].get(s, {}).get(())
                if not k: say(1, f'{a} 種 {s} が無い'); continue
                if k['lastQ'] != QN - 1 and q['完走しない種'] == 0: say(1, f'{a} 種 {s} が最後の四半期まで無い（{k["lastQ"]:g}）')
                if k['nonfinite']: say(1, f'{a} 種 {s} の読む列に数でない値 {k["nonfinite"]:g} 件')
                if k['famineGap'] > 1e-4: say(1, f'{a} 種 {s} の飢えの死が 2 つの表で合わない（階級の和と州の和の差 {k["famineGap"]:.2g}）')
                for t in KEY:
                    if t in ('hol', 'mon') or (t in ('hand', 'good') and s in NOS4): continue   # 専売の在る国が無い種も空で正しい・ 半分を割った州が 1 つも無い種は空で正しい（数は close と照らす）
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
def rline(T, me, nm, f, op, L, pre=None, bs='base', old=None):
    """比の線：同じ種の比の幾何平均が L を超える（op='>'）か割る（'<'）と鳴る"""
    for gn, S in GP: ring(nm, gn, pair(T, me, f, S, bs), op, L, f'（中央 {mid(T, bs, f, S):.4g}→{mid(T, me, f, S):.4g}）' + (f'・設計の元の数 {old} には{"当たる" if (gm(pair(T, me, f, S, bs)) > old if op == ">" else gm(pair(T, me, f, S, bs)) < old) else "当たらない"}' if old else ''), pre=pre)
def common(T, H, me):
    """完走・異常・デッドロック・人口の帳・計算量（止める）／空洞化・ハーネス・国庫の足りない月（止めて読む）"""
    print('\n== 揺れでは鳴らない線と、止めて読む線')
    for a in ('base', me):
        q = {k: sum(x[k] for x in H[a].values()) for k in ('完走しない種', '異常', 'デッドロック')}; K = [T[a]['close'][s][()] for s in S20]; ov = sum(r['over'] for r in K); t = f'{a}：' + '・'.join(f'{k} {v:g}' for k, v in q.items()) + f'・人口の帳の残差が 1e-6 を超える行 {ov:g}'; print(f'  {t}（最大 {max(r["maxRel"] for r in K):.2g}）')
        if any(q.values()) or ov: say(1 if a == 'base' else 0, t)
    v = {a: [sum(H[a][g]['計算量'] for g in gg) / len(gg) for gg in (PARTS[:HALF], PARTS[HALF:])] for a in ('base', me)}; print('  推定の計算量（秒・上限 280）：' + '　'.join(f'{a} 種1〜10 {x:.1f}・種11〜20 {y:.1f}' for a, (x, y) in v.items()))
    if max(v[me]) > 280: say(0, f'推定の計算量が 280 秒を超える（{v[me][0]:.1f}・{v[me][1]:.1f}）')
    for gn, S in GP:
        gg = PARTS[:HALF] if gn == '1〜10' else PARTS[HALF:]; ho, hi, ha = ([sum(T[a]['close'][s][()][c] for s in S) for a in ('base', me)] for c in ('hollowOut', 'hollow', 'half')); hf = [sum(H[a][g]['ハーネス不合格'] for g in gg) for a in ('base', me)]
        print(f'  種{gn}：空洞化した州（例外の名簿の外）{ho[0]:g}→{ho[1]:g}・名簿の内も入れて {hi[0]:g}→{hi[1]:g}・頂点の 1/2 を割った州（記録）{ha[0]:g}→{ha[1]:g}・ハーネス不合格の種 {hf[0]:g}→{hf[1]:g}')
        if ho[1] > ho[0]: say(0, f'例外の名簿の外の州の空洞化が増えた 種{gn}（{ho[0]:g}→{ho[1]:g}）')
        if hf[1] >= hf[0] + 2: say(2, f'ハーネス不合格の種が 2 つ以上増えた 種{gn}（{hf[0]:g}→{hf[1]:g}）')
    for a in ('base', me):
        for s in S20:
            for (n,), h in T[a]['hol'].get(s, {}).items():
                if h['hollow']: print(f'    空洞化 {a} 種 {s}：{n}（{h["nation"]}・{h["tier"]}・緯度 {h["lat"]:.1f}）初め {h["firstK"]:,.1f}・頂点 {h["peakK"]:,.1f}→終わり {h["lastK"]:,.2f} 千人・例外の名簿の{"内" if h["exempt"] else "外"}')
    def perm(ps):
        d = [sum(cell(T, me, 'dft', s, (p,), 'shortfallMonths') - cell(T, 'base', 'dft', s, (p,), 'shortfallMonths') for p in ps) for s in S20]
        if not all(map(fin, d)): return NAN, NAN
        rnd = random.Random(40); t = sum(d); n = 20000 if ps == P5 else 4000; return t, (1 + sum(sum(x if rnd.random() < .5 else -x for x in d) >= t for _ in range(n))) / (n + 1)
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
sm = lambda k, c, a_, b_: lambda T, a, s: sum(cell(T, a, k, s, (str(y),), c) for y in range(a_, b_ + 1))
LINES = [('1 死の数・世界の全ての層 1816〜1949 年の和', deaths(1816, 1949), '>', 1.16, (.88, 1.05), 1.14), ('2 死の数・世界の全ての層 1784〜1815 年', deaths(1784, 1815), '>', 1.14, (.95, 1.05), 1.10), ('3 死の数・世界の全ての層 1816〜49 年', deaths(1816, 1849), '>', 1.21, (.90, 1.12), 1.20),
         ('4 死の数・世界の全ての層 1850〜99 年', deaths(1850, 1899), '>', 1.28, (.85, 1.08), 1.23), ('5 死の数・世界の全ての層 1900〜49 年', deaths(1900, 1949), '>', 1.37, (.85, 1.10), 1.28), ('6 死の率・職人 1816〜49 年', rate('1816-1849', ['職人']), '>', 1.29, (.80, 1.20), 1.21),
         ('7 世界の実質の産出 1850 年', wld(1850, 'realGdp'), '<', .97, (.99, 1.02), .97), ('8 世界の実質の産出 1900 年', wld(1900, 'realGdp'), '<', .96, (.98, 1.02), .96), ('9 日用の充足（量の割合）1850〜99 年', div(sm('wld', 'dailyMet', 1850, 1899), sm('wld', 'dailyTotal', 1850, 1899)), '<', .88, (.92, .97), .88),
         ('10 死の率・工場労働者 1816〜49 年', rate('1816-1849', ['工場労働者']), '>', 1.32, (.85, 1.25), 1.41), ('11 死の率・工場労働者 1850〜99 年', rate('1850-1899', ['工場労働者']), '>', 1.51, (.85, 1.25), 1.50)]
WORK = ('衣料', '家具', '革製品', '石鹸'); JY = (1850, 1860, 1870, 1880, 1890); ALLJ = ('衣料', '家具', '革製品', '石鹸', '紙', '煙草', '陶磁器', '医薬品', '酒', '灯油', '茶', 'コーヒー', '新聞', '書籍', 'チーズ', 'ガス', '住居')
def jump(T, a, S, g, ys): n = sum(cell(T, a, 'jmp', s, (str(y), g), 'states') for s in S for y in ys); return 100 * sum(cell(T, a, 'jmp', s, (str(y), g), 'jump') for s in S for y in ys) / n if n > 0 else NAN
def lines(T, H, me):
    print(f'\n== {me}÷base：止める線 11 本（設計 §7・数はこの元に合わせた）')
    for L in LINES: rline(T, me, L[0], *L[1:4], pre=L[4], old=L[5])
    print('\n== 働いた事の線：1850〜90 年の写しで、需要が 1 か月で 2 倍以上か半分以下に跳ねた州の割合 %（10 種と 5 年の和で割る・線 3% 以下）')
    for g in WORK:
        for gn, S in GP:
            b, m = (jump(T, a, S, g, JY) for a in ('base', me)); print(f'  {g} 種{gn}：{b:.2f}→{m:.2f}%' + ('　★鳴る' if m > 3 else ''))
            if b != b or m != m: say(1, f'{g} の跳ねの割合が読めない 種{gn}')
            elif m > 3: say(0, f'働いていない：{g} の需要の跳ねが 3% を超える 種{gn}（{m:.2f}%）')
            elif not b > 3: say(1, f'base の {g} の跳ねが 3% を超えない＝減った事を見分けられない 種{gn}（{b:.2f}%）')
    common(T, H, me)
# ---- 日用の払いと貯え：国の中の同じ通貨の比を、base の人数で平均する（通貨の違う額を国をまたいで足さない）
NEAR = {1783: 1790, 1784: 1790, 1785: 1790, 1793: 1800, 1823: 1820, 1830: 1830, 1840: 1840, 1850: 1860, 1883: 1910}
def inn(T, me, S, t, k0, cl, f, wy):
    """種ごとに Σ(人数×比)÷Σ人数。国は base と腕の両方で値が正の物だけ"""
    o = []
    for s in S:
        n = d = 0.0
        for nat in N9:
            A, B = (T[a][t].get(s, {}).get((str(k0), nat, cl)) for a in ('base', me)); w = cell(T, 'base', 'sav', s, (str(wy), nat, cl), 'sizeK')
            if not A or not B or not fin(w): continue
            x, y = f(A), f(B)
            if fin(x) and fin(y) and x > 0 and y > 0: n += w * y / x; d += w
        if d > 0: o.append(n / d)
    return o
def reads(T, me):
    print('\n== 必ず読む行と予言（同じ種の比の幾何平均〔最小〜最大〕。予言が外れても線に当たらなければ採否は変えない。外れは報告の先頭に書く）')
    def ratio(nm, f, pre=None):
        for gn, S in GP: r = pair(T, me, f, S); print(f'  {nm} 種{gn}：{gm(r):.3f} 倍{rng(r)}・増えた種 {sum(x > 1 for x in r)}/{len(r)}（中央 {mid(T, "base", f, S):.4g}→{mid(T, me, f, S):.4g}）{out(gm(r), pre)}')
    ratio('職人の赤字の人月の割合 1816〜49 年', red(1816, 1849), (.70, 1.50)); ratio('職人の赤字の人月の割合 1850〜99 年', red(1850, 1899), (.45, 1.10)); ratio('職人の飢えの率 1820〜29 年', div(aty(1820, 1829, 'famineK'), aty(1820, 1829, 'personYearsK')), (.85, 1.40)); ratio('職人の月初めの手持ち÷食の代金 1816〜49 年', div(aty(1816, 1849, 'cashSum'), aty(1816, 1849, 'cashK')), (1.00, 1.10)); ratio('同 1850〜99 年', div(aty(1850, 1899, 'cashSum'), aty(1850, 1899, 'cashK')), (1.00, 1.10))
    for gn, S in GP:
        a, b, c = (gm(pair(T, me, f, S)) for f in (red(1816, 1849), div(aty(1816, 1849, 'cashSum'), aty(1816, 1849, 'cashK')), rate('1816-1849', ['職人'])))
        if c < 1 and a >= 1 and b > 1: print(f'  ★注意 種{gn}：赤字は減らず（{a:.3f} 倍）手持ちだけ増えて（{b:.3f} 倍）職人の飢えが減った（{c:.3f} 倍）＝〈跳ねが消えたから〉とは書かない')
    print('  -- 階級ごとの飢えの死：数＝人数の分×1 人あたりの率の分（世界。率は年 %・10 種の中央。比が出ない種は抜くので種の数を見る）')
    for lab, cl in (('全ての層', None), ('農民', ['農民']), ('工場労働者', ['工場労働者']), ('職人', ['職人']), ('商人', ['商人']), ('使用人', ['使用人']), ('資本家', ['資本家']), ('医者と教師', ['医者', '教師'])):
        for p in ('1784-1815', '1816-1849', '1820-1835', '1850-1899', '1900-1949'):
            for gn, S in GP: d, n = fam(p, '世界', cl), fam(p, '世界', cl, 'personYearsK'); g = [s for s in S if pair(T, me, d, [s])]; r = pair(T, me, d, g); print(f'  {lab} {p} 種{gn}：数 {gm(r):.3f}{rng(r)}＝人数 {gm(pair(T, me, n, g)):.3f}×率 {gm(pair(T, me, div(d, n), g)):.3f}・増えた種 {sum(x > 1 for x in r)}/{len(r)}（千人 {mid(T, "base", d, S):,.2f}→{mid(T, me, d, S):,.2f}・率 {mid(T, "base", div(d, n), S, 100):.5f}→{mid(T, me, div(d, n), S, 100):.5f}%）')
    print('  -- m2344（食の線の前の基線・同じ種 1〜20）からの積み上げ：飢えの率の比（食の線だけ＝base÷m2344／2 本＝腕÷m2344）')
    M = C.defaultdict(dict)
    with open(os.environ.get('GB_M2344', 'D:/PoB_work/preview_1223/arms40/m2344_cls.tsv'), encoding='utf-8') as f:
        hd = f.readline().rstrip('\n').split('\t')
        for l in f: r = dict(zip(hd, l.rstrip('\n').split('\t'))); M[int(r['seed'])][r['period'], r['scope'], r['class']] = {k: F(r[k]) for k in ('famineK', 'personYearsK')}
    TT = {**T, 'm2344': {'cls': M}}
    for lab in ('工場労働者', '職人', '商人', '農民'):
        for p in ('1816-1849', '1850-1899', '1900-1949'):
            for gn, S in GP: x, y = (pair(TT, a, rate(p, [lab]), S, 'm2344') for a in ('base', me)); print(f'  {lab} {p} 種{gn}：食の線だけ {gm(x):.3f}{rng(x)}／2 本 {gm(y):.3f}{rng(y)}（種 {len(x)}・{len(y)}）')
    print('  -- 人口が頂点の半分を割って終わった州'); hv = lambda a, s: T[a]['close'][s][()]['half']; d = [hv(me, s) - hv('base', s) for s in S20]; rnd = random.Random(41); p = (1 + sum(sum(x if rnd.random() < .5 else -x for x in d) >= sum(d) for _ in range(20000))) / 20001
    for gn, S in GP: print(f'  種{gn}：' + '→'.join(f'{sum(hv(a, s) for s in S):g}' for a in ('base', me)) + '（種ごと ' + '・'.join(f'{hv("base", s):g}→{hv(me, s):g}' for s in S) + '）')
    print(f'  20 種の和の増え {sum(d):+g}・種の対の符号を入れ替える並べ替えの検定（片側・増える側）p={p:.3f}（記録）'); N = {a: C.Counter(k[0] for s in S20 for k in T[a]['hol'].get(s, {})) for a in ('base', me)}
    print('  半分を割った種の数が 2 つ以上動いた州：' + ('・'.join(f'{r} {N["base"][r]}→{N[me][r]}' for r in sorted({*N['base'], *N[me]}, key=lambda r: N['base'][r] - N[me][r]) if abs(N[me][r] - N['base'][r]) >= 2) or 'なし'))
    print('  -- 日用（食を除く）に払えた額：主な 9 国の国の中の比を、base の人数で平均。額（通貨のまま）・参照の値段で数えた量・全部の払いに占める割合　予言 額 0.95〜1.00')
    for k0 in (1793, 1823, 1830, 1840, 1850, 1883):
        for cl in ('農民', '工場労働者', '使用人', '職人', '商人', '官僚', '資本家'):
            for gn, S in GP: v = [gm(inn(T, me, S, 'day', k0, cl, f, NEAR[k0])) for f in (lambda r: r['pay'], lambda r: r['refQty'], lambda r: r['pay'] / r['payAll'] if r['payAll'] > 0 else NAN)]; print(f'  {k0} 年から {cl} 種{gn}：額 {v[0]:.3f}・量 {v[1]:.3f}・割合 {v[2]:.3f}{out(v[0], (.95, 1.00))}')
    print('  -- 家計の貯え（1 人あたり・主な 9 国の国の中の比を base の人数で平均）　予言 1.00〜1.10')
    for y in (1820, 1850, 1880, 1900, 1949):
        for gn, S in GP: v = {cl: gm(inn(T, me, S, 'sav', y, cl, lambda r: r['savings'] / r['sizeK'] if r['sizeK'] > 0 else NAN, y)) for cl in CLS}; print(f'  {y} 年 種{gn}：' + '・'.join(f'{cl} {x:.3f}{"" if .995 <= x <= 1.105 else "＝外れ"}' for cl, x in v.items()))
    print('  -- 職人の 4 財（工房）の売り上げ：作った量×値段÷その国の物価。世界と清・比')
    for y in (1800, 1820, 1830, 1840, 1850, 1870, 1900):
        for gn, S in GP: print(f'  {y} 年 種{gn}：' + '　'.join(f'{z} 売り上げ {gm(pair(T, me, good(y, z, "shopReal"), S)):.3f}・1 人あたり {gm(pair(T, me, div(good(y, z, "shopReal"), hnd(y, h, "artisanK")), S)):.3f}' for z, h in (('世界', '全部'), ('清', '清'))) + '　財ごと（世界）' + '・'.join(f'{g} {gm(pair(T, me, good(y, "世界", "shopReal", (g,)), S)):.3f}' for g in G4))
    print('  -- 跳ねの割合 %（州の全部の需要・10 種の和で割る・base→腕）。表には作り手の在る州だけが載る＝茶とコーヒーは産地だけで、設計の〈コーヒーの跳ねは変わらない〉はこの走りでは読めない')
    for ys, lab in (((1820, 1830, 1840), '1820〜40 年'), (JY, '1850〜90 年'), ((1900, 1910, 1913, 1920, 1930, 1940), '1900〜40 年')):
        for gn, S in GP: print(f'  {lab} 種{gn}：' + '・'.join(f'{g} {jump(T, "base", S, g, ys):.1f}→{jump(T, me, S, g, ys):.1f}' for g in ALLJ))
    print('  -- 9 国の家計が買った量（1850〜82 年の平均）と、州の全部の需要（1850〜90 年の写しの和）の比'); PG = {'医薬品': (.70, .88), '石鹸': (1.05, 1.20), '陶磁器': (.78, .92), '新聞': (1.08, 1.25)}
    for g in ALLJ:
        for gn, S in GP: a = gm(pair(T, me, lambda T, a, s: cell(T, a, 'hhg', s, ('1850', g), 'qty'), S)); b = gm(pair(T, me, lambda T, a, s: sum(cell(T, a, 'jmp', s, (str(y), g), 'demand') for y in JY), S)); print(f'  {g} 種{gn}：家計の買い {a:.3f}・全部の需要 {b:.3f}{out(b if g in ("陶磁器", "新聞") else a, PG.get(g))}')
    print('  -- 届かない注文の割合 %（食でない日用の財・参照の値段で重み・全ての国の和・base→腕）')
    for gn, S in GP: print(f'  種{gn}：' + '　'.join(f'{y} 年 ' + '→'.join(f'{100 * sum(r["shortage"] * r["ref"] for s in S for (yy, g), r in T[a]["und"][s].items() if yy == str(y)) / q:.1f}' if (q := sum(r['demand'] * r['ref'] for s in S for (yy, g), r in T[a]['und'][s].items() if yy == str(y))) > 0 else '—' for a in ('base', me)) for y in (1800, 1820, 1830, 1850, 1870, 1890, 1900, 1940)))
    ratio('不満度の平均（全ての国の大衆）1850〜99 年', div(sm('dis', 'discontent', 1850, 1899), sm('dis', 'massK', 1850, 1899)), (.90, 1.03)); ratio('闘争度の平均 同', div(sm('dis', 'militancy', 1850, 1899), sm('dis', 'massK', 1850, 1899)), (.90, 1.12))
    print('  -- 専売の歳入（両方の腕に在る国だけ・国の中の比・10 種の中央と国の数）')
    for y in (1820, 1850, 1880, 1900):
        for gn, S in GP: v = [T[me]['mon'][s][k]['value'] / r['value'] for s in S for k, r in T['base']['mon'].get(s, {}).items() if k[0] == str(y) and k in T[me]['mon'].get(s, {}) and abs(r['value']) > 1e-9]; print(f'  {y} 年 種{gn}：{med(v):.3f}（{len(v)} 件）')
    print('  -- 職人の年ごと（10 種の和で割る）：人年 千人・死 千人・赤字の人月 %・赤字の次の月の死 %・稼ぎの足りない %・手元の足りない %・入り−出 千人')
    for sc in ('世界', '清', '清の外'):
        for gn, S in GP:
            for y in (*range(1816, 1840), *range(1840, 1950, 10)):
                def z(a, c): return sum(cell(T, a, 'arty', s, (str(y), sc), c) for s in S)
                q = lambda a, c, d: 100 * z(a, c) / x if (x := z(a, d)) > 0 else NAN; print(f'  {sc} {y} 種{gn}：' + '　'.join(f'{a} {z(a, "personYearsK") / 10:,.0f}・{z(a, "famineK") / 10:,.1f}・{q(a, "deficit", "personYearsK"):.2f}・{q(a, "famineAfterDeficit", "famineK"):.0f}・{q(a, "shortEarn", "personYearsK"):.1f}・{q(a, "shortCash", "personYearsK"):.1f}・{(z(a, "inK") - z(a, "outK")) / 10:+,.0f}' for a in ('base', me)))
# ---- 足した線と行（元の 20 種を見た後・合流の結果の前に固定）
Q4 = ('1784-1815', '1816-1849', '1850-1899', '1900-1949'); OUT9 = lambda p, c=None, k='famineK': (lambda T, a, s: fam(p, '世界', c, k)(T, a, s) - fam(p, '9国', c, k)(T, a, s))
LINE2 = [('12 清の飢えの死 1816〜49 年', fam('1816-1849', '清'), 1.90, 1.53), ('13 9 国の外の飢えの死 1784〜1815 年（その時の持ち主で数える）', OUT9('1784-1815'), 1.50, 1.28)]   # （名・式・線・元の 20 種の束の比）＝どちらも〈今より大きく悪くなった時だけ止める線〉。害が無い事の確かめではない
PRE2 = {('清', '1816-1849'): (1.2, 1.8), ('清', '1850-1899'): (.85, 1.45), ('清', '1900-1949'): (1.1, 3.0), ('9 国の外', '1784-1815'): (1.10, 1.45), ('9 国の外', '1816-1849'): (.55, .90), ('9 国の外', '1850-1899'): (.60, .95), ('9 国の外', '1900-1949'): (.80, 1.30)}   # 20 種の束の比
def two(T, me, nm, f, pre=None):
    v = [pair(T, me, f, S) for _g, S in GP]; al = [x for r in v for x in r]; n = len(al); b = gm(al); sd = (sum((math.log(x) - math.log(b)) ** 2 for x in al) / (n - 1)) ** .5 if n > 1 else NAN
    tot = [sum(x for s in S20 if (x := f(T, a, s)) == x) for a in ('base', me)]
    print(f'  {nm}：{gm(v[0]):.3f}／{gm(v[1]):.3f} 倍・束 {b:.3f}・増えた種 {sum(x > 1 for x in al)}/{n}・t={math.log(b) / (sd / n ** .5) if n > 1 and sd > 0 else 0:.1f}・20 種の和 {tot[0]:,.4g}→{tot[1]:,.4g}{out(b, pre)}'); return b, n
def more(T, me):
    print('\n== 足した止める線 2 本（20 種の束の幾何平均・今より大きく悪くなった時だけ止める線）')
    for nm, f, L, was in LINE2:
        b, n = two(T, me, f'{nm}　線 {L} 倍超　元の 20 種では {was}', f)
        if n < 20 or b != b: say(1, f'{nm} の比が 20 種で出ない（{n}）')
        elif b > L: say(0, f'{nm}（{b:.3f} 倍）')
    print('\n== 必ず書く行（足した分）')
    for sc, f in (('清', lambda p: fam(p, '清')), ('9 国の外', OUT9), ('清を除く世界', lambda p: lambda T, a, s: fam(p, '世界')(T, a, s) - fam(p, '清')(T, a, s))):
        for p in Q4: two(T, me, f'{sc}の飢えの死 {p}', f(p), PRE2.get((sc, p)))
    for sc, f in (('清', lambda p, c: fam(p, '清', [c])), ('9 国の外', lambda p, c: OUT9(p, [c]))):
        for p in Q4:
            for c in ('工場労働者', '職人', '使用人'): two(T, me, f'  {sc} {c} {p}', f(p, c))
    two(T, me, '清の職人の飢えの率 1826〜30 年', lambda T, a, s: x / y if (y := sum(cell(T, a, 'arty', s, (str(k), '清'), 'personYearsK') for k in range(1826, 1831))) > 0 and (x := sum(cell(T, a, 'arty', s, (str(k), '清'), 'famineK') for k in range(1826, 1831))) == x else NAN)
    print('  -- 9 国の外を、州の持ち主の入れ替わりと分ける：初めの持ち主が 9 国の外だった州を固定して、誰の物になっても数える')
    RG = lambda T, a, s, p: {k[1]: r for k, r in T[a]['reg'].get(s, {}).items() if k[0] == p}
    fx = lambda p, keep=lambda n: True: lambda T, a, s: sum(r['famineIn9'] + r['famineOut9'] for n, r in RG(T, a, s, p).items() if not r['firstIn9'] and keep(n))
    for a in ('base', me):
        for s in S20:
            for p in Q4:
                x, y = sum(r['famineIn9'] + r['famineOut9'] for r in RG(T, a, s, p).values()), fam(p, '世界')(T, a, s)
                if not abs(x - y) <= 1e-3 * y: say(1, f'{a} 種 {s} {p} の州の死の和と階級の死の和が合わない（{x:.5g}・{y:.5g}）')
    for p in Q4: two(T, me, f'初めの持ち主が 9 国の外の州 {p}', fx(p))
    def side(T, s, p):
        """9 国の物だった割合（人口の年で）が両腕で 5 割より多く違う州＝持ち主が替わった州"""
        x = [RG(T, a, s, p) for a in ('base', me)]; q = lambda r: r['popYearsIn9'] / t if r and (t := r['popYearsIn9'] + r['popYearsOut9']) > 0 else NAN
        return {n for n in {*x[0], *x[1]} if not abs(q(x[0].get(n)) - q(x[1].get(n))) <= .5}
    for p in Q4[:2]:
        W = {s: side(T, s, p) for s in S20}; N = C.Counter(n for w in W.values() for n in w)
        for lab, k in (('持ち主が替わった州', True), ('持ち主が同じ州', False)):
            v = [sum(r['famineIn9'] + r['famineOut9'] for s in S20 for n, r in RG(T, a, s, p).items() if not r['firstIn9'] and (n in W[s]) == k) for a in ('base', me)]; print(f'    {p} {lab}：20 種の和 {v[0]:,.0f}→{v[1]:,.0f}（{v[1] / v[0] if v[0] > 0 else NAN:.2f} 倍）')
        print('    替わった種の数が多い州：' + '・'.join(f'{n} {c}' for n, c in N.most_common(12)))
    print('  -- 場所（20 種の和・全ての州）'); reg = lambda k: lambda p: lambda T, a, s: sum(r['famineIn9'] + r['famineOut9'] for n, r in RG(T, a, s, p).items() if k in n)
    for p in Q4: two(T, me, f'ベンガル（名に入る州） {p}', reg('ベンガル')(p))
    for p in Q4:
        d = C.Counter()
        for sg, a in ((-1, 'base'), (1, me)):
            for s in S20:
                for n, r in RG(T, a, s, p).items(): d[n] += sg * (r['famineIn9'] + r['famineOut9'])
        l = d.most_common(); print(f'    {p} 増えた州 ' + '・'.join(f'{n} {x:+,.0f}' for n, x in l[:8]) + '　減った州 ' + '・'.join(f'{n} {x:+,.0f}' for n, x in l[::-1][:8]))
    print('  -- 貯えは稼ぎの何か月分か（主な 9 国・base の人数で平均した月の数・種の中央）と、国の中の比の幾何平均')
    for y in (1850, 1900, 1949):
        for cl in ('工場労働者', '農民', '教師', '職人', '商人', '官僚', '資本家'):
            o = {a: [] for a in ('base', me)}; g = []
            for s in S20:
                w = [(cell(T, 'base', 'sav', s, (str(y), n, cl), 'sizeK'), *(cell(T, a, 'sav', s, (str(y), n, cl), 'savings') / e if (e := cell(T, a, 'sav', s, (str(y), n, cl), 'earned')) > 0 else NAN for a in ('base', me))) for n in N9]; w = [x for x in w if all(map(fin, x)) and x[0] > 0 and x[1] > 0 and x[2] > 0]
                if not w: continue
                t = sum(x[0] for x in w); g.append(math.exp(sum(x[0] * math.log(x[2] / x[1]) for x in w) / t))
                for i, a in enumerate(('base', me)): o[a].append(sum(x[0] * x[1 + i] for x in w) / t)
            print(f'    {y} 年 {cl}：{med(o["base"]):.1f}→{med(o[me]):.1f} か月・比 {gm(g):.3f}')
def main():
    a = [x for x in sys.argv[1:] if not x.startswith('--')]
    if len(a) != 1: print('使い方：arms40_read.py <置き場>'); return 2
    try:
        T, H = load(a[0].rstrip('/\\'), ARMS)
        if WHY: show('走りの頭', 1, sorted(WHY)); return 2
        lines(T, H, 'goods')
        if not OLD: more(T, 'goods')
        w = list(WHY); reads(T, 'goods'); record(T, 'goods'); assert len(WHY) == len(w), '読む行か記録の節が判じを変えた'
        k = min((x for x, _t in w), default=3); show('goods（食の線＋日用の買い方）', k, sorted(w)); return (1, 2, 3, 0)[k]
    except Exception as e: print(f'\n== 判じ：★★決められない　読み手が表を読めない：{type(e).__name__} {e}'); return 2   # 途中で止まった読みを、終了コード 1（採らない）と取り違えない
def show(me, k, w):
    print(f'\n== 判じ {me}：' + ('★★採らない', '★★決められない', '★止めて読む', '止める線は鳴らない')[k]); G = C.Counter(t.split(' 種')[0] for q, t in w if q != 1)
    for q, t in w[:40]: print('   ・', ('採らない', '決められない', '止めて読む')[q], t + ('' if q == 1 or ' 種' not in t else '　' + ('両方の組' if G[t.split(' 種')[0]] > 1 else '片方の組だけ')))
if __name__ == '__main__': sys.exit(main())
