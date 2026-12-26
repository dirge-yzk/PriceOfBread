# 線 fx/bigset（使用人の組＋外国の利子＋商人の 4 本＋工場を儲けから建てる 3 本）の読み手。線の数と母集合は、手元の測りの結果の前に固定（2026-12-27）。決めは全て〈AI の推奨・確認待ち〉。読み方の全文＝事前登録（元は spare_1205/root1227_bigset_gate.md）。相手＝基線 m2326 の M と S11（同じ木）＝元の写しに在った m2316 の下駄（植民地格の兵の食）の行だけ外した。
#   python -I -X utf8 read_bs.py <腕の生> <相手の生> <種の始> <種の終> [--folds <畳みの置き場>]　／　read_bs.py tables <S11 の表の名簿>（要る表が名簿に在るかだけ）
# 終了：0＝通る・1＝狙いの量の門か止める線の破れ（〈門のまとめ〉の行が出ている時だけ破れと読む）・2＝決められない（表か列が無い・全部 0・母集合が空・数でない値・欠けた種・途中で切れた表・表どうしが合わない）。
# 種は 1〜10（M）か 11〜20（S11）だけ。比べは同じ種どうし。線の数は arms32〜35 の物をそのまま使う（どの回の線かは行の右）。
# 【年の札】labor・class・clsflow・nation・nationgood は四半期の末に年が明けた後の札（通しの四半期 3 から 1784）。marryin・mbill は暦の年。1 つの割り算の上と下は必ず同じ表から取る（1 人あたりの消費だけは nationgood÷nation＝どちらも同じ札）。
#   〈断面〉＝四半期 % 4 == 3＝その札の最初の四半期。表の畳み方と式は arms35/post*.py・arms34_read.py と同じ。
# 門（狙いの量）
#   W1 売れた町の労働 labor_s.plainSoldPerMonth（断面・全ての国の和）：1850 年の比の中央 1.3 倍以上、かつ 1940〜49 年の平均の比の中央が 1.0 倍を超える（25 回目の止2-1・止2-3）
#   W2 工場労働者 1 人の実質の労賃＝Σ(plainSoldPerMonth×plainRealPriceIndex)÷Σclass_s.sizeK〔工場労働者〕（断面）：1900 年の比の中央が 1.0 倍を超える（止2-2）
#   W3 1 人あたりの最終の消費＝Σ(demandQty−shortageQty)×固定の値段÷人口（nationgood_s の tier＝Staple・Daily・Luxury・材料にもなる 5 財は外す／nation_s.populationK の年の平均）：1900 年と 1913 年の比の中央が 1.0 倍以上（34 回目の消1）。固定の値段＝相手の 10 種の、その年の需要で重みを付けた金建ての値段
#   W4 全ての層の飢えの死 1851〜1913 年（clsflow_s の 400×ΣdeathsFamineK÷ΣsizeK）の減り（種の和）が、32 回目の商人の 4 本だけの得の 0.5 倍以上（34・35 回目の商3）
#   W5 商人の飢えの死 1784〜1913 年の減りが、同じく 0.5 倍以上（商3）
#   W6 使用人の飢えの死が、4 つの時期のどれでも増えない（増える向きで符号の入れ替えの両側 p<0.01 なら破れ・35 回目の使1）
# 止める線
#   T1 返し残しのうち覆えない分 mbill_s の ΣuncoverF÷ΣleftF（1851〜1913 年・種の平均）が 10% 未満（34 回目の商4 の後半・腕だけで読む）
#   T2 兵の食の充足 marryin_s〔class 5〕の Σ(foodFillSum÷months×popSumK)÷ΣpopSumK：組（清・ほかの本国格・植民地格）×4 つの時期のどれでも、差の平均が −0.02 以上（33 回目の S1・35 回目の兵1）
#   T3 使用人の人数 clsflow_s.sizeK が、4 つの時期のどれでも、比の中央 0.5 倍以上（33 回目の J4・35 回目の使2）
# 印：★＝前の回に〈採らない〉だった線を越えた・▲＝33 回目の渡す線（自動では採らず、訳を付けて渡す）を越えた。どちらも終了の値には入れず、最後の〈扱い〉の行にまとめて出す
import collections, itertools, json, math, os, statistics as st, sys
LAST = 667; VER = 2; MIX = {'紙', '石鹸', '防水布', '医薬品', '電化製品'}; TIER = ('Staple', 'Daily', 'Luxury'); UK, QN = 'イギリス', '清'
P4 = (('1784〜1809', 1784, 1810), ('1810〜49', 1810, 1850), ('1850〜99', 1850, 1900), ('1900〜49', 1900, 1950)); G3 = (QN, 'ほかの本国格', '植民地格')
YL = (1850, 1900, 1913, *range(1940, 1950)); YW = (1850, 1900, 1913, 1949); YF = (1850, 1900, 1913); YN = (1800, 1820, 1850, 1880, 1900, 1913, 1949); YS = (1820, 1850, 1900)
# 32 回目（out_arms32・同じ種）の、商人の 4 本だけの得＝Σ(土台の年率 % − 商人の 4 本の年率 %)。arms34/ref32_cls.tsv から数えた固定の数。相手の木が替わっても動かさない
GAIN32 = {'全ての層': {1: 0.60741, 11: 0.49462}, '商人': {1: 0.30091, 11: 0.27059}}
NEED = {'labor': ('quarter', 'year', 'plainSoldPerMonth', 'plainRealPriceIndex'), 'class': ('time', 'year', 'className', 'sizeK'), 'clsflow': ('phase', 'quarter', 'year', 'nation', 'className', 'sizeK', 'deathsFamineK'),
        'nation': ('quarter', 'year', 'nation', 'populationK', 'realGdpPerYear'), 'nationgood': ('year', 'nation', 'good', 'tier', 'demandQty', 'shortageQty', 'priceMeanGold'), 'marryin': ('year', 'nation', 'tier', 'class', 'months', 'popSumK', 'foodFillSum'),
        'factory': ('quarter', 'year', 'plainLaborNeedAtCapacityUnitsPerMonth', 'operatingScaleSum'), 'mbill': ('year', 'nation', 'tier', 'months', 'leftMonths', 'foodMonthsK', 'leftF', 'uncoverF', 'over6K', 'workerK')}
class Bad(Exception): pass
def num(x, what):
    try: v = float(x)
    except ValueError: v = math.nan
    if not math.isfinite(v) or abs(v) > 1e30: raise Bad(f'{what} に数でない値〈{x}〉')
    return v
def rows(d, t, s):
    p = f'{d}/{t}_s{s}.tsv'
    if not os.path.exists(p): raise Bad(f'{t}_s{s}.tsv が無い')
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); no = [c for c in NEED[t] if c not in h]
        if no: raise Bad(f'{t}_s の列が無い {no}')
        ix = [h.index(c) for c in NEED[t]]; m = max(ix) + 1
        for l in f:
            v = l.rstrip('\r\n').split('\t', m)
            if len(v) < m: raise Bad(f'{t}_s{s} に途中で切れた行')
            yield [v[i] for i in ix]
def fold(d, s, arm):
    """1 種の生を、小さい表へ畳む。鍵は字（JSON で置けるように）"""
    o = collections.defaultdict(float); G = {}; w = lambda t: f'種 {s} {t}_s'; last = lc = lb = lk = lf = yg = -1; ym, yb = set(), set()   # 途中で切れた表を見つける：最後の四半期と、在る年
    for q, y, n, r in rows(d, 'labor', s):
        lb = max(lb, int(q))
        if int(y) in YL:
            n = num(n, w('labor')); r = n * num(r, w('labor')) if n > 0 else 0.0; o[f'soldY {y}'] += n / 4; o[f'realY {y}'] += r / 4   # 4 つの四半期の平均（記録だけ。線は断面で読む）
            if int(q) % 4 == 3: o[f'sold {y}'] += n; o[f'real {y}'] += r
    for q, y, c, k in rows(d, 'class', s):
        if q[0] != 'q': continue
        lk = max(lk, int(q[1:]))
        if c == '工場労働者' and int(y) in YL:
            o[f'workerY {y}'] += num(k, w('class')) / 4
            if int(q[1:]) % 4 == 3: o[f'worker {y}'] += num(k, w('class'))
    for q, y, k, z in rows(d, 'factory', s):
        lf = max(lf, int(q))
        if int(q) % 4 == 3 and int(y) in YW: o[f'need {y}'] += num(k, w('factory')); o[f'slots {y}'] += num(z, w('factory'))
    for ph, q, y, n, c, k, f in rows(d, 'clsflow', s):
        y = int(y); lc = max(lc, int(q))
        if ph == '1' or q == '-1' or not 1784 <= y < 1950: continue
        k, f = num(k, w('clsflow')), num(f, w('clsflow')); p = next(a for a, b, e in P4 if b <= y < e)
        for g in (c, '全ての層'):
            for z in ([p] + (['1851〜1913'] if 1851 <= y < 1914 else []) + (['1784〜1913'] if y < 1914 else [])): o[f'size {g} {z}'] += k; o[f'fam {g} {z}'] += f
        if y in YN:
            o[f'n {c} {y}'] += k
            if n in (UK, QN): o[f'n {n} {c} {y}'] += k
    for q, y, n, p, r in rows(d, 'nation', s):
        last = max(last, int(q)); y = int(y)
        if y not in YN: continue
        p, r = num(p, w('nation')), num(r, w('nation')); o[f'popY {y}'] += p / 4; o[f'gdp {y}'] += r / 4
        if n in (UK, QN): o[f'popY {n} {y}'] += p / 4; o[f'gdp {n} {y}'] += r / 4
    for t, z in (('nation', last), ('clsflow', lc), ('labor', lb), ('class', lk), ('factory', lf)):
        if z != LAST: raise Bad(f'{w(t)} の最後の四半期が {z}（要るのは {LAST}）')
    for y, n, g, ti, dq, sh, pg in rows(d, 'nationgood', s):
        y = int(y); yg = max(yg, y)
        if ti in TIER and y in YF and g not in MIX:
            dq, sh = num(dq, w('nationgood')), num(sh, w('nationgood')); a = G.setdefault(f'{y} {g}', [0.0, 0.0, 0.0]); a[0] += max(0.0, dq - sh); a[1] += dq
            if dq > 0: a[2] += dq * num(pg, w('nationgood'))
        if g == '行政' and y in YS:
            dq, sh = num(dq, w('nationgood')), num(sh, w('nationgood'))
            for z in ('世界', n) if n == UK else ('世界',): o[f'admD {z} {y}'] += dq; o[f'admG {z} {y}'] += max(0.0, dq - sh)
    if yg <= max(YF): raise Bad(f'{w("nationgood")} が {yg} 年で終わる')
    gr = lambda n, ti: '植民地格' if ti == 'Colonial' else QN if n == QN else 'ほかの本国格'
    for y, n, ti, c, m, p, f in rows(d, 'marryin', s):
        ym.add(int(y))
        if c not in ('2', '5') or not 1784 <= int(y) < 1950: continue
        z = next(a for a, b, e in P4 if b <= int(y) < e); m, p = num(m, w('marryin')), num(p, w('marryin')); q = num(f, w('marryin')) / m if m > 0 else 0.0
        o[f'dN {c} {gr(n, ti)} {y[:3]}0'] += p; o[f'dF {c} {gr(n, ti)} {y[:3]}0'] += q * p   # 年代ごと（渡す線）
        if c != '5': continue
        o[f'solN {gr(n, ti)} {z}'] += p; o[f'solF {gr(n, ti)} {z}'] += q * p
    if arm:
        for y, n, ti, mo, lm, fm, lf, uf, o6, wk in rows(d, 'mbill', s):
            y = int(y); yb.add(y)
            if 1851 <= y < 1914:
                if ti != 'Colonial' and num(mo, w('mbill')) >= 12: o['fullY'] += 1; o['leftY'] += num(lm, w('mbill')) >= 12
                for k, v in (('foodM', fm), ('left', lf), ('uncover', uf), ('mbWorker', wk)): o[k] += num(v, w('mbill'))
            if 1901 <= y < 1914: o['over6'] += num(o6, w('mbill')); o['foodM01'] += num(fm, w('mbill'))
    for t, z in (('marryin', ym), *((('mbill', yb),) if arm else ())):
        no = [y for y in range(1784, 1950) if y not in z]
        if no: raise Bad(f'{w(t)} に無い年 {len(no)}（はじめ {no[:3]}）')
    return {'o': dict(o), 'good': G, 'v': VER, 'arm': arm}
def load(d, s, arm, cache):
    raw = f'{d}/clsflow_s{s}.tsv'; mt = os.path.getmtime(raw) if os.path.exists(raw) else None   # 同じ置き場へ回し直した生を、古い畳みで読まない
    if cache:
        p = os.path.join(cache, f'{"arm" if arm else "base"}_s{s}.json')
        if os.path.exists(p):
            r = json.load(open(p, encoding='utf-8'))
            if r.get('src') == os.path.abspath(d) and (mt is None or mt == r.get('mt') and r.get('v') == VER): return r   # 畳み方が変わる前の畳みも読まない
    if not arm and os.path.exists(f'{d}/mbill_s{s}.tsv'): raise Bad('相手の置き場に mbill_s が在る＝腕と相手の取り違えか、もうこの線が入った基線')
    r = fold(d, s, arm); r['src'] = os.path.abspath(d); r['mt'] = mt
    if cache: os.makedirs(cache, exist_ok=True); json.dump(r, open(p, 'w', encoding='utf-8'), ensure_ascii=False)
    return r
def check(r, s, arm):
    """線を読む前：全部 0・母集合が空・表どうしの合わない所。門の片側が 0 だと〈良くなった〉と読んでしまうので、どの種の 0 も止める"""
    o = r['o']; who = f'{"腕" if arm else "相手"} 種 {s}'; g = lambda k: o.get(k, 0.0); PN = [p[0] for p in P4]
    want = [f'{k} {y}' for k in ('sold', 'real', 'worker') for y in YL] + [f'popY {y}' for y in YN] + [f'gdp {y}' for y in YN] + [f'{k} {c} {p}' for c in ('使用人', '全ての層', '兵士') for k in ('size', 'fam') for p in PN] + [f'{k} 全ての層 1851〜1913' for k in ('size', 'fam')] + [f'{k} 商人 1784〜1913' for k in ('size', 'fam')]
    want += [f'{k} {y}' for k in ('need', 'slots') for y in YW] + [f'{k} {z} {p}' for k in ('solN', 'solF') for z in G3[1:] for p in PN] + [f'{k} 世界 {y}' for k in ('admD', 'admG') for y in YS] + (['foodM', 'left', 'uncover', 'mbWorker', 'foodM01', 'fullY'] if arm else [])
    want = [k for k in want if not k.startswith('fam 兵士')]   # 兵の飢えの死は線に使わない（0 は在り得る）
    z = [k for k in want if not g(k) > 0]; e = [f'{who}：0 か空の母集合 {len(z)} 件（はじめ {z[:4]}）'] if z else []
    if any(not math.isfinite(v) for v in o.values()): e.append(f'{who}：数でない値')
    for y in YF:
        z = [t for t in ('d', 'q', 'p') if not sum(v['dqp'.index(t)] for k, v in r['good'].items() if k.startswith(f'{y} ')) > 0]
        if z: e.append(f'{who}：最終の財の表が 0 {y} 年')
    if e: return e
    for p in PN:   # 月の人数の和÷3 と、階級の表の四半期の人数の和（幅 15% は 35 回目と同じ）
        a, b = sum(g(f'solN {z} {p}') for z in G3) / 3, g(f'size 兵士 {p}')
        if not abs(a / b - 1) < .15: e.append(f'{who}：兵の人数が marryin_s と clsflow_s で合わない {p}（{a:.4g}・{b:.4g}）')
        if any(g(f'solF {z} {p}') > 1.5 * g(f'solN {z} {p}') for z in G3): e.append(f'{who}：兵の食の充足が大きすぎる {p}')
    for y in YN:
        a, b = g(f'popY {y}'), sum(v for k, v in o.items() if k.startswith('n ') and k.count(' ') == 2 and k.endswith(f' {y}')) / 4
        if not abs(a / b - 1) < .05: e.append(f'{who}：人口が nation_s と clsflow_s で合わない {y} 年（{a:.4g}・{b:.4g}）')
    return e
med = st.median; div = lambda a, b: a / b if b > 0 else math.nan   # 記録の量は 0 で割っても止めない（門の量は check が 0 を止める）
def perm(d):   # 同じ種の差の両側の p（符号の入れ替え・全通り）
    m = abs(sum(d)) - 1e-12; return sum(abs(sum(x * q for x, q in zip(d, z))) >= m for z in itertools.product((1, -1), repeat=len(d))) / 2 ** len(d)
def judge(A, B, s0):
    S = sorted(A); W = {}; gate = []; rec = []; a_ = lambda k: [A[s]['o'].get(k, math.nan) for s in S]; b_ = lambda k: [B[s]['o'].get(k, math.nan) for s in S]
    rel = lambda f: [f(A, s) / f(B, s) for s in S if f(B, s) == f(B, s) and f(A, s) == f(A, s) and f(B, s) > 0]; V = lambda X, s, k: X[s]['o'].get(k, math.nan); key = lambda k: lambda X, s: V(X, s, k)
    f3 = lambda v: f'{med(v):.3f}〔{min(v):.3f}〜{max(v):.3f}〕' if v else '—'; add = lambda n, ok, t: gate.append((n, ok, t))
    for X in (A, B):   # 固定の値段：相手の 10 種。相手に需要が無い財だけ腕から
        t = collections.defaultdict(lambda: [0.0, 0.0])
        for s in S:
            for k, v in X[s]['good'].items(): t[k][0] += v[2]; t[k][1] += v[1]
        W = {**W, **{k: v[0] / v[1] for k, v in t.items() if v[0] > 0 and v[1] > 0}}
    pc = lambda y: lambda X, s: sum(v[0] * W.get(k, 0.0) for k, v in X[s]['good'].items() if k.startswith(f'{y} ')) / V(X, s, f'popY {y}')
    wage = lambda y: lambda X, s: V(X, s, f'real {y}') / V(X, s, f'worker {y}'); m40 = lambda X, s: st.fmean(V(X, s, f'sold {y}') for y in range(1940, 1950)); fr = lambda c, p: lambda X, s: div(400 * V(X, s, f'fam {c} {p}'), V(X, s, f'size {c} {p}'))
    x, z = rel(key('sold 1850')), rel(m40); add('W1 売れた町の労働 1850 年 ≧1.3 倍・1940〜49 年の平均 ＞1.0 倍', med(x) >= 1.3 and med(z) > 1.0, f'{f3(x)}・{f3(z)}')
    x = rel(wage(1900)); add('W2 工場労働者 1 人の実質の労賃 1900 年 ＞1.0 倍', med(x) > 1.0, f3(x))
    x, z = rel(pc(1900)), rel(pc(1913)); add('W3 1 人あたりの最終の消費 1900 年と 1913 年 ≧1.0 倍', med(x) >= 1 and med(z) >= 1, f'{f3(x)}・{f3(z)}')
    for n, c, p in (('W4', '全ての層', '1851〜1913'), ('W5', '商人', '1784〜1913')):
        q = [fr(c, p)(B, s) - fr(c, p)(A, s) for s in S]; k = sum(q) / GAIN32[c][s0]; top = sum(fr(c, p)(B, s) for s in S) / GAIN32[c][s0]
        if top < .5: raise Bad(f'{n} 相手の{c}の飢えの死が低く、腕が 0 でも {top:.2f} で線 0.5 に届かない＝この相手では読めない（分母を設計へ戻す）')
        add(f'{n} {c}の飢えの死 {p} 年の減り÷32 回目の得 ≧0.5', k >= .5, f'{k:.2f}〔腕が 0 なら {top:.2f}〕（年% {med([fr(c, p)(B, s) for s in S]):.4f}→{med([fr(c, p)(A, s) for s in S]):.4f}・{f3(rel(fr(c, p)))} 倍・減った種 {sum(v > 0 for v in q)}/{len(q)}）')
    t = []; ok = True
    for p, *_ in P4:
        d = [fr('使用人', p)(A, s) - fr('使用人', p)(B, s) for s in S]; pv = perm(d); bad = sum(d) > 0 and pv < .01; ok &= not bad; t.append(f'{p} {f3(rel(fr("使用人", p)))} 倍（増えた種 {sum(v > 0 for v in d)}/{len(d)}・p={pv:.3f}）{"★" if bad else "悪い向き" if sum(d) > 0 else ""}')
    add('W6 使用人の飢えの死が 4 つの時期のどれでも増えない（p<0.01）', ok, '　'.join(t))
    x = [100 * V(A, s, 'uncover') / V(A, s, 'left') for s in S]; add('T1 返し残しのうち覆えない分 ＜10%', st.fmean(x) < 10, f'平均 {st.fmean(x):.2f}%〔{min(x):.2f}〜{max(x):.2f}〕・10% 以上の種 {sum(v >= 10 for v in x)}/{len(x)}')
    t = []; ok = True
    for g in G3:
        for p, *_ in P4:
            f = lambda X, s: X[s]['o'].get(f'solF {g} {p}', math.nan) / (X[s]['o'].get(f'solN {g} {p}') or math.nan); k = [s for s in S if f(A, s) == f(A, s) and f(B, s) == f(B, s)]
            if len(k) < 5: raise Bad(f'兵の食の充足を比べられる種が 5 に届かない {g} {p}（{len(k)}）')
            d = st.fmean(f(A, s) - f(B, s) for s in k); ok &= d >= -.02; t.append(f'{g} {p} {med([f(B, s) for s in k]):.4f}→{med([f(A, s) for s in k]):.4f}（差 {d:+.4f}{f"・種 {len(k)}" if len(k) < len(S) else ""}）{"★" if d < -.02 else ""}')
    add('T2 兵の食の充足の差 ≧−0.02（3 組×4 つの時期）', ok, '　'.join(t))
    x = {p: rel(key(f'size 使用人 {p}')) for p, *_ in P4}; add('T3 使用人の人数 ≧0.5 倍（4 つの時期）', all(med(v) >= .5 for v in x.values()), '　'.join(f'{p} {f3(v)}' for p, v in x.items()))
    adm = lambda z, y: lambda X, s: V(X, s, f'admG {z} {y}') / (X[s]['o'].get(f'admD {z} {y}') or math.nan)
    cnt = lambda k: lambda X, s: V(X, s, k) / 4   # 4 つの四半期の平均（千人）
    R = [(f'世界の人口 {y} 年', key(f'popY {y}')) for y in YN if y != 1880] + [(f'清の人口 {y} 年', key(f'popY 清 {y}')) for y in (1820, 1850, 1880, 1913)] + [(f'官僚の人数 {y} 年', cnt(f'n 官僚 {y}')) for y in (1800, 1820, 1850, 1900)] + [(f'行政の届き 世界 {y} 年', adm('世界', y)) for y in YS] + [(f'職人の人数 {y} 年', cnt(f'n 職人 {y}')) for y in (1820, 1850, 1900)] + [(f'職人の飢えの死 {p}', fr('職人', p)) for p, *_ in P4]
    R += [(f'使用人の人数 {y} 年', cnt(f'n 使用人 {y}')) for y in (1800, 1820, 1850, 1900)] + [(f'イギリスの人口 {y} 年', key(f'popY {UK} {y}')) for y in (1850, 1913)] + [('イギリスの行政の届き 1850 年', adm(UK, 1850)), ('イギリスの官僚 1850 年', cnt(f'n {UK} 官僚 1850')), ('イギリスの職人 1850 年', cnt(f'n {UK} 職人 1850'))]
    R += [('商人の人数 1900 年', cnt('n 商人 1900')), ('工場労働者の人数 1900 年', cnt('n 工場労働者 1900')), ('売れた町の労働 1900 年', key('sold 1900')), *((f'年の平均で：売れた町の労働 {y} 年', key(f'soldY {y}')) for y in (1850, 1900)), ('年の平均で：工場労働者 1 人の実質の労賃 1900 年', lambda X, s: V(X, s, 'realY 1900') / V(X, s, 'workerY 1900')), ('1 人あたりの最終の消費 1850 年', pc(1850)), ('世界の実質の産出 1850 年', key('gdp 1850')), ('世界の実質の産出 1913 年', key('gdp 1913'))] + [(f'工場労働者の飢えの死 {p}', fr('工場労働者', p)) for p, *_ in P4] + [(f'兵士の飢えの死 {p}', fr('兵士', p)) for p, *_ in P4]
    for n, f in R: rec.append((n, f, rel(f)))
    # 33〜35 回目に〈採らない〉だった線のうち、門と止める線に入れない物。越えたら★を付けるだけ（終了の値には入れない）＝記録の先頭
    own = []; old = lambda n, ok, x: own.append(f'{"  " if ok else "★"} {n}｜{x}'); m = lambda f: st.fmean(f(s) for s in S); L = lambda y: lambda X, s: V(X, s, f'slots {y}') / V(X, s, f'worker {y}'); fl = lambda y: lambda X, s: V(X, s, f'sold {y}') / V(X, s, f'need {y}')
    x, y, z = m(lambda s: V(A, s, 'left') / V(A, s, 'foodM')), m(lambda s: 100 * A[s]['o'].get('leftY', 0) / V(A, s, 'fullY')), m(lambda s: 100 * A[s]['o'].get('over6', 0) / V(A, s, 'foodM01')); old('商4 残りの借り ≦6 か月分・12 か月とも返し残す本国格の州 ≦20%・6 か月分を超える商人 ≦20%', x <= 6 and y <= 20 and z <= 20, f'{x:.3f} か月分・{y:.2f}%・{z:.2f}%')
    x, y = rel(fl(1850)), rel(fl(1900)); old('輪1 埋まり（売れた労働÷満席に要る労働）1850 年と 1900 年 ≧0.85 倍', med(x) >= .85 and med(y) >= .85, f'{f3(x)}・{f3(y)}')
    x, y = [L(1949)(A, s) for s in S], [L(1949)(A, s) / L(1913)(A, s) for s in S]; old('輪2 スロット÷工場労働者 1949 年 ≦4・1913→1949 年の伸び ≦1.25 倍', med(x) <= 4 and med(y) <= 1.25, f'{f3(x)}・{f3(y)}')
    # 33 回目の渡す線 S1・S4・S6（年代×組・種の中央。元の組は Core でない州＝〈海外〉、ここは植民地格の州。元の数え方の 1783 年は入れない）
    dv = lambda X, s, k, c, g, t: V(X, s, f'd{k} {c} {g} {t}'); DEC = [f'{t}0' for t in range(178, 195)]
    for n, c, ratio, lim in (('S1 兵の食の充足の差 ≧−0.02', '5', 0, -.02), ('S6 工場労働者の食の充足の差 ≧−0.02', '2', 0, -.02), ('S4 兵の人数の比 ≧0.8 倍', '5', 1, .8)):
        x = []
        for g in G3:
            for t in DEC:
                v = [(dv(A, s, 'N', c, g, t) / dv(B, s, 'N', c, g, t)) if ratio else dv(A, s, 'F', c, g, t) / dv(A, s, 'N', c, g, t) - dv(B, s, 'F', c, g, t) / dv(B, s, 'N', c, g, t) for s in S if dv(A, s, 'N', c, g, t) > 0 and dv(B, s, 'N', c, g, t) > 0]
                if len(v) >= 5: x.append((med(v), g, t, sum(z < (1 if ratio else 0) for z in v), len(v)))
        x.sort(); hit = [z for z in x if z[0] < lim]; own.append(f'{"▲" if hit else "  "} {n}（年代×組）｜' + ('　'.join(f'{g} {t} 年代 {m:.2f} 倍' if ratio else f'{g} {t} 年代 {m:+.4f}' for m, g, t, *_ in (hit or x[:1])) + f'（一番下 {x[0][1]} {x[0][2]} 年代 減った種 {x[0][3]}/{x[0][4]}）' if x else '数が無い（古い畳み）'))
    return gate, rec, own
def main(a):
    if a[:1] == ['tables']:
        t = {x.strip() for x in open(a[1], encoding='utf-8-sig').read().replace(',', '\n').split('\n')}; no = [k + '_s' for k in NEED if k + '_s' not in t]; print('名簿に無い表：' + ('・'.join(no) or 'なし')); return 2 if no else 0
    cache = a[a.index('--folds') + 1] if '--folds' in a else None; d, b, s0, s1 = a[0], a[1], int(a[2]), int(a[3])
    if (s0, s1) not in ((1, 10), (11, 20)): print('★★決められない：種は 1〜10 か 11〜20 だけ'); return 2
    print(f'腕 {d}・相手 {b}・種 {s0}〜{s1}'); why = []; X = {True: {}, False: {}}
    for arm, p in ((True, d), (False, b)):
        for s in range(s0, s1 + 1):
            try: r = load(p, s, arm, cache); X[arm][s] = r; why += check(r, s, arm)
            except (Bad, OSError, ValueError, StopIteration) as e: why.append(f'{"腕" if arm else "相手"} 種 {s}：{e}')
    if not why and all(X[True][s]['o'] == {**X[True][s]['o'], **X[False][s]['o']} for s in X[True]): why.append('腕と相手が全ての種で同じ数＝置き場の取り違えか、線が入っていない木')
    if why: print('★★決められない'); [print('  ・' + w) for w in why[:20]]; return 2
    try: gate, rec, own = judge(X[True], X[False], s0)
    except (Bad, ZeroDivisionError, OverflowError) as e: print(f'★★決められない\n  ・{e}'); return 2
    print('== 門と止める線（同じ種の比の中央〔最小〜最大〕）'); [print(f'  {"通る" if ok else "★破れ"} {n}｜{t}') for n, ok, t in gate]
    print('== 記録（止めない。相手→腕の中央・同じ種の比の中央〔最小〜最大〕・減った種）')
    for n, f, r in rec:
        p, q = ([f(X[k], s) for s in X[k]] for k in (False, True)); g = lambda v: (lambda z: f'{med(z):.4g}' if z else '—')([x for x in v if x == x]); print(f'  {n}｜{g(p)}→{g(q)}｜' + (f'{med(r):.3f}〔{min(r):.3f}〜{max(r):.3f}〕減 {sum(x < 1 for x in r)}/{len(r)}' if r else '—'))
    print('== 記録の先頭：前の回に〈採らない〉だった線（★＝越えた・終了の値には入れない）'); [print('  ' + x) for x in own]; bad = [n.split()[0] for n, ok, _t in gate if not ok]; print('== 門のまとめ：' + ('★破れ ' + '・'.join(bad) if bad else '全て通る'))
    no = [x for x in bad if x not in ('T1', 'T2')]; hand = [x for x in bad if x in ('T1', 'T2')]; star = [x[2:].split()[0] for x in own if x[0] == '★']; tri = [x[2:].split()[0] for x in own if x[0] == '▲']
    if 'T1' in hand and '商4' in star: hand.remove('T1'); no.append('T1（商4 の前半も★）')
    print(f'== 扱い：採らない＝{"・".join(no) or "なし"}／止めて読む・渡す＝{"・".join(hand) or "なし"}／★（M と S11 の両方なら採らない・片方なら止めて読む）＝{"・".join(star) or "なし"}／▲（訳を付けて渡す）＝{"・".join(tri) or "なし"}'); return 1 if bad else 0
if __name__ == '__main__':
    try: rc = main(sys.argv[1:])
    except Exception as e: print(f'★★決められない：読み手が落ちた {e!r}'); rc = 2
    sys.exit(rc)
