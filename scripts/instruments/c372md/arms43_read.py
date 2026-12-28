# 43 回目の読み：base（枝の元の main）と med（医療の材料から石鹸を外した枝 fx/medprice）。線・予言・読み方は走りの前に固定（2026-12-28）。決めは全て〈AI の推奨・確認待ち〉。元の決め＝D:/PoB_work/spare_1205/root1228_medprice.md §6・§7
#   python -I -X utf8 arms43_read.py <pv-out/arms43 を開いた置き場>
#   終了コード：0＝止める線は鳴らない・1＝採らない・2＝決められない（表の欠け・違う木・数でない値）・3＝止めて読む（片方の組だけで鳴った・読む線が鳴った）
# 【腕】種 1〜20・668 四半期・同じ計器の表。種 1〜10 と 11〜20 を別々に、同じ種の比（med÷base）の中央で判じる。線は両方の組で越えたら〈採らない〉。片方の組だけなら〈止めて読む〉。
# 【揺れでは鳴らない線】完走しない種・異常・デッドロック・人口の帳の残差 1e-6 超が 1 件でも・例外の名簿の外の空洞化が base より多い・推定の計算量が 280 秒を超える＝どちらかの組で当たれば〈採らない〉。
# 【線の数】決め方＝効きが無い時に 1 組で鳴る率が約 1% 以下（使用人 1900〜49 年は数え方で 1.0〜1.2%）。設計の数（基線 m2349）を、枝の元の新しい基線 m2357 で数え直し、1% を超えた線だけを新しい 99% 点の外側へ置き直した（結果の前・2026-12-28）。基線 m2357 の 20 種を同じ台本 arms43/post.py で畳み、違う種どうしの 10 対の中央を 4,000 回組み直した幅（arms43/noise43.txt）の外側に置いた。違う種の対は同じ種の対より揺れが広い側＝鳴る率は多めに出る。
#   1 組で全部の線のどれかが偶然に鳴る率は noise43.txt の末尾＝〈片方の組だけ〉は、効きが無くてもその率の約 2 倍で起きる。両方の組で同じ線が偶然に鳴る率も末尾に在る。
# 【線 9 の置き直し】走りの前（2026-12-28・反証を受けて）：初めの畳む台本は、作り手の表の output（その月に作った量）へ届いた比をもう 1 回掛けていた。基線の 20 種の中央は 1790 年 .382→本当は .493・1800 年 .620→.704。線は前と同じ倍率（基線の 1.10 倍・1.08 倍）で .42→.54・.67→.76。予言も倍率を変えずに基線だけ替えた（1.22〜1.76 倍・1.13〜1.40 倍）。石鹸を外した世界はこの時まだ走らせていない。
# 【外した線】線 4 のうち工場労働者 1850〜99 年と医者 1816〜49 年の 2 本は、設計では線だったが、新しい基線で率が千人年 .0361・.0395（境 .04 のすぐ下）になったので記録だけへ替えた（走りの前）。医者はこの線が動かす当の階級なので、判じの後に【必ず読む】として書き出す。
# 【年】表の年は、四半期の番号から出した本当の年（生の表の第 4 四半期の行には翌年の札が付く）。断面だけは生の札の年で呼ぶ（1790＝1789 年の末）。
# 【滅んだ国】国の表の alive 0 は滅んだ国＝表の欠けではない。比は、両方の腕でその年を通して在った種だけで取り、種の数を並べて書く。行そのものが無い時だけ〈決められない〉。
# 【弱い所】種 1〜20 は設計の数を読んだ種と同じ（石鹸を外した世界は、この走りより前に誰も見ていない）。4 階級の死の率は人の少ない層で揺れが大きく、線もゆるい。
import collections as C, json, math, os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__)); NAN = float('nan'); GP = (('1〜10', range(1, 11)), ('11〜20', range(11, 21))); ARMS = ('base', 'med'); QN = 668
N9 = ('イギリス', 'フランス', 'プロイセン', 'オーストリア', 'ロシア', '日本', 'アメリカ', '清', 'オスマン')
CLS = ('貴族', '農民', '工場労働者', '資本家', '技師', '兵士', '聖職者', '教師', '官僚', '医者', '商人', '職人', '使用人'); P4 = ('1784-1815', '1816-1849', '1850-1899', '1900-1949')
NY = (1789, 1799, 1809, 1819, 1829, 1839, 1849, 1899, 1949); SNAP = (1784, 1790, 1800, 1810, 1820, 1830, 1840, 1850, 1900, 1950)
KEY = {'wld': ('year',), 'cls': ('period', 'class'), 'nat': ('year', 'nation'), 'doc': ('snap', 'scope'), 'mat': ('snap', 'good'), 'close': (), 'hol': ('region',)}
MUST = {'wld': ('realGdp', 'popK', 'famineK', 'dailyMet', 'dailyTotal', 'foodMetPop', 'doctorK', 'payBelowMonths', 'nationMonths', 'nations', 'bankrupt'), 'cls': ('personYearsK', 'famineK'), 'nat': ('alive', 'popK', 'doctorK', 'famineK', 'realGdp'),
        'doc': ('sites', 'capacity', 'made', 'capFill', 'demand', 'met', 'pinned', 'priced', 'fillDemand', 'soapShort', 'medShort'), 'mat': ('demand', 'made', 'capacity', 'makers', 'stopped'), 'close': ('lastQ', 'rows', 'maxRel', 'over', 'regions', 'hollow', 'hollowOut', 'half', 'nonfinite', 'famineGap'), 'hol': ('firstK', 'peakK', 'lastK', 'hollow', 'exempt')}
ZERO = {'payBelowMonths', 'maxRel', 'over', 'hollow', 'hollowOut', 'half', 'nonfinite', 'famineGap', 'soapShort', 'medShort', 'stopped', 'pinned'}; TEXT = {'nation', 'tier'}
FULL = {'wld': {(str(y),) for y in range(1783, 1950)}, 'cls': {(p, c) for p in P4 for c in CLS}, 'nat': {(str(y), n) for y in NY for n in N9}, 'doc': {(str(y), s) for y in SNAP for s in ('世界', *N9)}, 'mat': {(str(y), g) for y in SNAP[1:] for g in ('石鹸', '医薬品')}}   # 要る行の全部（滅んだ国も 0 の行が在る）
WHY = []   # （重さ・文）0＝採らない・1＝決められない・2＝止めて読む
def say(w, t): WHY.append((w, t)); print(('★★採らない ', '★★決められない ', '★止めて読む ')[w] + t)
def F(x):
    try: return float(x)
    except (TypeError, ValueError): return NAN
fin = lambda x: x == x and abs(x) != math.inf
def med(l): l = sorted(l); n = len(l); return (l[n // 2] + l[(n - 1) // 2]) / 2 if n else NAN
def table(p, t, T, a, bad):
    with open(p, encoding='utf-8') as f:
        hd = f.readline().rstrip('\n').split('\t'); lack = [k for k in ('seed', *KEY[t], *MUST[t]) if k not in hd]
        if lack: bad(f'{os.path.basename(p)} に列が無い {lack}'); return
        for l in f:
            c = l.rstrip('\n').split('\t')
            if len(c) != len(hd): bad(f'{os.path.basename(p)} に欠けた行 {l[:60]!r}'); continue
            r = dict(zip(hd, c)); s = int(r.pop('seed')); k = tuple(r.pop(x) for x in KEY[t]); v = {x: y if x in TEXT else F(y) for x, y in r.items()}
            if any(not fin(y) for x, y in v.items() if x not in TEXT): bad(f'{os.path.basename(p)} 種 {s} {k} に数でない値')
            if k in T[a][t][s]: bad(f'{os.path.basename(p)} 種 {s} {k} が 2 行在る')
            T[a][t][s][k] = v
def load(D):
    """走りの頭（表がそろうか・走った木・種・最後の四半期・行と列・数でない値）を確かめて、表を返す"""
    p = next((a[6:] for a in sys.argv if a.startswith('--sha=')), os.path.join(HERE, 'arms43', 'sha.json')); SHA = json.load(open(p, encoding='utf-8')); T = {a: {t: C.defaultdict(dict) for t in KEY} for a in ARMS}; H = {a: {} for a in ARMS}; bad = lambda t: say(1, t); print('== 0 走りの頭')
    for a in ARMS:
        for i, g in enumerate('abcd'):
            n = f'{a}_{g}'; e = f'{D}/{n}_error.txt'
            if os.path.exists(e): bad(f'{n}_error.txt：' + open(e, encoding='utf-8').read()[:200].replace('\n', '／'))
            lost = [t for t in KEY if not os.path.exists(f'{D}/{n}_{t}.tsv')] + [t for t in ('b', 'info', 'cost') if not os.path.exists(f'{D}/{n}_{t}.txt')]
            if lost: bad(f'{n} の表が無い {lost}'); continue
            j = open(f'{D}/{n}_info.txt', encoding='utf-8').readline().strip(); h = re.search(r'head=([0-9a-f]{40})', j); b = open(f'{D}/{n}_b.txt', encoding='utf-8').read(); c = open(f'{D}/{n}_cost.txt', encoding='utf-8').read()
            q = {k: F(m[1]) if (m := re.search(r, b)) else NAN for k, r in (('完走しない種', r'破綻（未完走）: (\d+)/'), ('異常', r'異常総数: (\d+)'), ('デッドロック', r'デッドロック発生: (\d+)/'), ('ハーネス不合格', r'ハーネス不合格を含む試合: (\d+)/'))}; q['計算量'] = F(m[1]) if (m := re.search(r'推定の計算量（1試合）: ([\d.]+)', c)) else NAN; H[a][g] = q; print(f'  {n}：{j[:110]}　{q}')
            for l in b.splitlines():
                if l.startswith('異常の行'): print('    ' + l[:240])
            if not h or h[1] != SHA.get(a): bad(f'{n} は違う木の走り（{h[1][:9] if h else "sha が無い"}・要るのは {str(SHA.get(a))[:9]}）')
            if not re.search(r'\brc=[01]\b', j): bad(f'{n} の走りの終了の番号が 0 でも 1 でもない（{j[:40]}）')
            if any(x != x for x in q.values()): bad(f'{n} の走りの報告か計算量が読めない {q}'); continue
            for t in KEY: table(f'{D}/{n}_{t}.tsv', t, T, a, bad)
            for s in range(1 + 5 * i, 6 + 5 * i):
                k = T[a]['close'].get(s, {}).get(())
                if not k: bad(f'{a} 種 {s} が無い'); continue
                if k['lastQ'] != QN - 1 and q['完走しない種'] == 0: bad(f'{a} 種 {s} が最後の四半期まで無い（{k["lastQ"]:g}）')
                if k['nonfinite']: bad(f'{a} 種 {s} の読む列に数でない値 {k["nonfinite"]:g} 件')
                if k['famineGap'] > 1e-4: bad(f'{a} 種 {s} の飢えの死が 2 つの表で合わない（{k["famineGap"]:.2g}）')
                for t, need in FULL.items():
                    v = T[a][t].get(s, {}); lost = need - set(v)
                    if lost: bad(f'{a} 種 {s} の表 {t} に行が無い {len(lost)} 件（例 {sorted(lost)[0]}）'); continue
                    z = [x for x in MUST[t] if x not in ZERO and not sum(r[x] for r in v.values()) > 0]
                    if z: bad(f'{a} 種 {s} の表 {t} の列が全部 0 {z}')
                for (y, n9), r in T[a]['nat'].get(s, {}).items():
                    if r['alive'] and not r['popK'] > 0 or not r['alive'] and (r['popK'] or r['doctorK']): bad(f'{a} 種 {s} の {n9} {y} 年：国の行の数と人口が合わない（滅んだ国の行ではなく表の誤り）')
                for (y, sc), r in T[a]['doc'].get(s, {}).items():   # 足りた量は州ごとの min(需要, 作った量) の和＝作った量を超えない。超えたら、畳む台本の作った量の数え方が違う（初めの版は届いた比を 2 回掛けて 1790 年に 1.24〜1.36 倍だった）
                    if r['met'] > r['made'] * (1 + 1e-6) + 1e-9: bad(f'{a} 種 {s} の {sc} {y} 年：足りた量 {r["met"]:g} が医者の作った量 {r["made"]:g} を超える＝作った量の数え方の誤り')
                h1 = list(T[a]['hol'].get(s, {}).values())
                if len(h1) != k['half'] or sum(r['hollow'] for r in h1) != k['hollow'] or sum(r['hollow'] and not r['exempt'] for r in h1) != k['hollowOut']: bad(f'{a} 種 {s} の空洞化した州の名の表と、数の表が合わない')
    return T, H
# ---- 物差し（1 種の表 → 数）
cell = lambda t, k, c: lambda S: S[t][k][c]
W = lambda y, c: cell('wld', (str(y),), c)
Ws = lambda a, b, c: lambda S: sum(S['wld'][(str(y),)][c] for y in range(a, b + 1))
div = lambda f, g: lambda S: f(S) / y if (y := g(S)) > 0 else NAN
rate = lambda a, b: div(Ws(a, b, 'famineK'), Ws(a, b, 'popK')); crate = lambda p, c: div(cell('cls', (p, c), 'famineK'), cell('cls', (p, c), 'personYearsK'))
doc = lambda y, a, b, sc='世界': div(cell('doc', (str(y), sc), a), cell('doc', (str(y), sc), b))
nat = lambda y, n, c: lambda S: S['nat'][str(y), n][c] if S['nat'][str(y), n]['alive'] == 4 else NAN   # その年を通して在った国だけ
class One:
    """腕 a・種 s の表の束"""
    def __init__(o, T, a, s): o.T, o.a, o.s = T, a, s
    def __getitem__(o, t): return o.T[o.a][t][o.s]
ratio = lambda x, y: y / x if x > 0 else 1.0 if y == 0 else 9.0   # base が 0 で腕が正＝9 倍（中央で読むので、大きい側に在る事だけが効く）
def pairs(T, f, R, op='r'): return [(ratio(x, y) if op == 'r' else y - x) for s in R if fin(x := f(One(T, 'base', s))) and fin(y := f(One(T, 'med', s)))]
def vals(T, a, f, R): return [x for s in R if fin(x := f(One(T, a, s)))]
#   （名・物差し・向き・線・予言）
WLD = [('線3 世界の飢えの死の率 1784〜99 年', rate(1784, 1799), '>', 1.15, (.85, 1.02)), ('線3 世界の飢えの死の率 1800〜15 年', rate(1800, 1815), '>', 1.40, (.75, 1.10)), ('線3 世界の飢えの死の率 1816〜49 年', rate(1816, 1849), '>', 1.25, (.85, 1.15)), ('線3 世界の飢えの死の率 1850〜99 年', rate(1850, 1899), '>', 1.30, (.85, 1.15)), ('線3 世界の飢えの死の率 1900〜49 年', rate(1900, 1949), '>', 1.35, (.80, 1.25)),
       ('線5 世界の実質の産出 1829 年', W(1829, 'realGdp'), '<', .97, (1.00, 1.03)), ('線5 世界の実質の産出 1849 年', W(1849, 'realGdp'), '<', .97, (.99, 1.03)), ('線5 世界の実質の産出 1899 年', W(1899, 'realGdp'), '<', .95, (.97, 1.04)), ('線5 世界の実質の産出 1949 年', W(1949, 'realGdp'), '<', .93, (.97, 1.04)),
       ('線6 世界の人口 1829 年', W(1829, 'popK'), '<', .985, (1.01, 1.04)), ('線6 世界の人口 1849 年', W(1849, 'popK'), '<', .985, (1.00, 1.03)), ('線6 世界の人口 1899 年', W(1899, 'popK'), '<', .96, (.98, 1.03)),
       ('線7 日用品の届き 1816〜49 年', div(Ws(1816, 1849, 'dailyMet'), Ws(1816, 1849, 'dailyTotal')), '<', .97, (.98, 1.02)), ('線7 日用品の届き 1850〜99 年', div(Ws(1850, 1899, 'dailyMet'), Ws(1850, 1899, 'dailyTotal')), '<', .965, (.98, 1.02))]
CL = {'使用人': (1.25, 1.50, 1.80, 1.60), '工場労働者': (1.25, 1.75, 1.85, 1.80), '職人': (1.35, 1.25, 1.30, 1.65), '医者': (3.0, 1.45, 1.55, 1.85), '教師': (1.80, 1.95, 1.60, 1.85)}   # 期は P4 の順
THIN = {('1850-1899', '工場労働者'), ('1900-1949', '工場労働者'), ('1816-1849', '医者'), ('1784-1815', '教師'), ('1816-1849', '教師')}   # 率が千人年 0.04 未満の層と期（記録だけ）＝基線の 20 種の中央で、走りの前に決めた（noise43.txt の先頭）
CLINE = [(f'線4 {c}の飢えの死の率 {p.replace("-", "〜")} 年', crate(p, c), '>', L, (p, c) in THIN) for c, v in CL.items() for p, L in zip(P4, v)]
MUSTREAD = ('線4 工場労働者の飢えの死の率 1850〜1899 年', '線4 医者の飢えの死の率 1816〜1849 年')
PAY = [(f'線8 支払い率が 1 を切る国の月の割合 {a}〜{b} 年', div(Ws(a, b, 'payBelowMonths'), Ws(a, b, 'nationMonths')), .02) for a, b in ((1784, 1815), (1816, 1849), (1850, 1899), (1900, 1949))]
WORK = [('線9 働いていない：医者の作った量÷診られる量 1790 年', doc(1790, 'made', 'capacity'), .54, (.60, .87)), ('線9 働いていない：医者の作った量÷診られる量 1800 年', doc(1800, 'made', 'capacity'), .76, (.80, .99))]
DOCN = ('線9 働いていない：医者の人数 1810 年', W(1810, 'doctorK'), 1.10, (1.3, 2.4))
READ = [('読1 世界の人口が増えすぎる 1849 年', W(1849, 'popK'), '>', 1.05), ('読1 世界の人口が増えすぎる 1899 年', W(1899, 'popK'), '>', 1.05), ('読1 世界の人口が増えすぎる 1949 年', W(1949, 'popK'), '>', 1.07),
        ('読3 石鹸の作った量が減る 1820 年', cell('mat', ('1820', '石鹸'), 'made'), '<', .90), ('読3 石鹸の作った量が減る 1850 年', cell('mat', ('1850', '石鹸'), 'made'), '<', .90), ('読3 石鹸の作った量が減る 1900 年', cell('mat', ('1900', '石鹸'), 'made'), '<', .90)]
READN = [(f'読2 {n}の医者が 1819 年に減る', nat(1819, n, 'doctorK'), '<', L) for n, L in (('清', .85), ('日本', .70), ('アメリカ', .55))]   # 滅んだ種を抜く。線は効きの無い時の 1% 点（清 .94・日 .73・米 .67）の外側
#   結ぶ線の全部（noise43.py が鳴る率を数える）
out = lambda m, pre: f'　予言 {pre[0]}〜{pre[1]}{"" if pre[0] <= m <= pre[1] else "＝外れ"}' if pre else ''
rng = lambda v: f'〔{min(v, default=NAN):.2f}〜{max(v, default=NAN):.2f}〕'
def line(T, nm, f, op, L, pre=None, w='both', rec=False, op2='r', gone=False):
    """w='both'＝両方の組で越えたら採らない・片方だけなら止めて読む／'read'＝どちらかの組で越えたら止めて読む。rec＝記録だけ。gone＝滅んだ国の種を抜いてよい線"""
    hit = []
    for gn, R in GP:
        v = pairs(T, f, R, op2); m = med(v); a, b = (med(vals(T, x, f, R)) for x in ARMS)
        if len(v) < 10 and not gone: say(1, f'{nm} 種{gn} は読めない（比か値が出た種が {len(v)}/10）')
        if gone and len(v) < 5: print(f'  {nm} 種{gn}：両方の腕に国が在る種が {len(v)} しか無い（滅んだ国）＝この組は読まない'); continue
        h = not rec and (m > L if op == '>' else m < L); print(f'  {nm} 種{gn}：{m:.3f} {"倍" if op2 == "r" else ""}{rng(v)}・増えた種 {sum(x > (op2 == "r") for x in v)}/{len(v)}（中央 {a:.4g}→{b:.4g}）' + ('　記録だけ（人が少なく揺れが大きい）' if rec else f'　線 {L}{"超" if op == ">" else "未満"}{out(m, pre)}' + ('　★鳴る' if h else '')))
        if h: hit.append((gn, m))
    if w == 'both' and len(hit) == 2: say(0, f'{nm}（種1〜10 {hit[0][1]:.3f}・種11〜20 {hit[1][1]:.3f}）')
    elif hit: say(2, f'{nm} 種{"・".join(g for g, _ in hit)} だけで越えた（{"・".join("%.3f" % m for _, m in hit)}）' if w == 'both' else f'{nm} 種{"・".join(g for g, _ in hit)}（{"・".join("%.3f" % m for _, m in hit)}）')
def common(T, H):
    print('\n== 線1・線2：揺れでは鳴らない線')
    for a in ARMS:
        q = {k: sum(x[k] for x in H[a].values()) for k in ('完走しない種', '異常', 'デッドロック')}; K = [T[a]['close'][s][()] for _g, R in GP for s in R]; ov = sum(r['over'] for r in K); t = f'{a}：' + '・'.join(f'{k} {v:g}' for k, v in q.items()) + f'・人口の帳の残差が 1e-6 を超える行 {ov:g}'; print(f'  {t}（最大 {max(r["maxRel"] for r in K):.2g}）')
        if any(q.values()) or ov: say(1 if a == 'base' else 0, '線1 ' + t)
    for gn, gg, R in (('1〜10', 'ab', GP[0][1]), ('11〜20', 'cd', GP[1][1])):
        v = [sum(H[a][g]['計算量'] for g in gg) / 2 for a in ARMS]; ho, hi, ha = ([sum(T[a]['close'][s][()][c] for s in R) for a in ARMS] for c in ('hollowOut', 'hollow', 'half')); hf = [sum(H[a][g]['ハーネス不合格'] for g in gg) for a in ARMS]
        print(f'  種{gn}：推定の計算量 {v[0]:.1f}→{v[1]:.1f} 秒（上限 280）・空洞化した州（名簿の外）{ho[0]:g}→{ho[1]:g}・名簿の内も入れて {hi[0]:g}→{hi[1]:g}・頂点の 1/2 を割った州 {ha[0]:g}→{ha[1]:g}・ハーネス不合格の種 {hf[0]:g}→{hf[1]:g}（記録）')
        if v[1] > 280: say(0, f'線2 推定の計算量が 280 秒を超える 種{gn}（{v[1]:.1f}）')
        if ho[1] > ho[0]: say(0, f'線1 例外の名簿の外の州の空洞化が増えた 種{gn}（{ho[0]:g}→{ho[1]:g}）')
    for a in ARMS:
        for _g, R in GP:
            for s in R:
                for (n,), h in T[a]['hol'].get(s, {}).items():
                    if h['hollow']: print(f'    空洞化 {a} 種 {s}：{n}（{h["nation"]}・{h["tier"]}）頂点 {h["peakK"]:,.1f}→終わり {h["lastK"]:,.2f} 千人・例外の名簿の{"内" if h["exempt"] else "外"}')
def lines(T, H):
    common(T, H); print('\n== 線3・5・6・7：世界の飢え・産出・人口・日用品（両方の組で越えたら採らない）')
    for n, f, op, L, pre in WLD: line(T, n, f, op, L, pre)
    print('\n== 線4：階級ごとの飢えの死の率')
    for n, f, op, L, rec in CLINE: line(T, n, f, op, L, rec=rec)
    print('\n== 線8：払えない月（割合の差）')
    for n, f, L in PAY: line(T, n, f, '>', L, op2='d')
    print('\n== 線9：狙いどおり働いたか（両方の組で外れたら採らずに直す）')
    for n, f, L, pre in WORK:
        hit = []
        for gn, R in GP:
            v = vals(T, 'med', f, R); m = med(v); print(f'  {n} 種{gn}（種の中央）：{med(vals(T, "base", f, R)):.3f}→{m:.3f}{rng(v)}　線 {L} 未満{out(m, pre)}' + ('　★鳴る' if m < L else ''))
            if len(v) < 10: say(1, f'{n} 種{gn} は読めない（{len(v)}/10）')
            if m < L: hit.append((gn, m))
        if hit: say(0 if len(hit) == 2 else 2, f'{n}（' + '・'.join(f'種{g} {m:.3f}' for g, m in hit) + '）')
    line(T, DOCN[0], DOCN[1], '<', DOCN[2], DOCN[3])
    print('\n== 止めて読む線（どちらかの組で越えたら、訳を読むまで進めない）')
    for n, f, op, L in READ: line(T, n, f, op, L, w='read')
    for n, f, op, L in READN: line(T, n, f, op, L, w='read', gone=True)
def record(T):
    print('\n== 記録（止めない）'); show = lambda v: f'{med(v):.3f}{rng(v)}' if v else '—'
    for nm, c in (('世界の人口', 'popK'), ('世界の実質の産出', 'realGdp'), ('世界の医者の人数', 'doctorK'), ('食の届き×人口', 'foodMetPop'), ('工場の倒産（年の末）', 'bankrupt')):
        for gn, R in GP: print(f'  {nm} 種{gn}：' + '　'.join(f'{y} 年 {show(pairs(T, W(y, c), R))}' for y in (1790, 1800, 1810, 1820, 1829, 1841, 1849, 1870, 1899, 1949)))
    pre = {('医者の人数', 1800): (1.3, 3.5), ('医者の人数', 1820): (1.15, 1.8), ('医者の人数', 1830): (1.05, 1.4), ('医者の人数', 1849): (.98, 1.1)}
    for (nm, y), p in pre.items():
        for gn, R in GP: m = med(pairs(T, W(y, 'doctorK'), R)); print(f'  予言の照らし {nm} {y} 年 種{gn}：{m:.3f}{out(m, p)}')
    print('  -- 断面：医者の作った量÷診られる量・材料の届き（能力の重み）・材料の届き（需要の重み）・足りた割合・張り付いた需要・石鹸の棚が 9 割未満の需要・薬の棚が 9 割未満の需要（種の中央・base→med）')
    for sc in ('世界', '清', '日本', 'ロシア', 'オスマン', 'イギリス', 'フランス', 'アメリカ'):
        for y in SNAP:
            for gn, R in GP: print(f'  {sc} {y} 種{gn}：' + '　'.join(f'{med(vals(T, "base", doc(y, a, b, sc), R)):.2f}→{med(vals(T, "med", doc(y, a, b, sc), R)):.2f}' for a, b in (('made', 'capacity'), ('capFill', 'capacity'), ('fillDemand', 'demand'), ('met', 'demand'), ('pinned', 'priced'), ('soapShort', 'demand'), ('medShort', 'demand'))))
    print('  -- 9 国の年ごと（両方の腕でその年を通して在った種だけ・かっこの数＝種の数）：人口・医者の人数・実質の産出')
    for n in N9:
        for y in NY:
            for gn, R in GP: v = [pairs(T, nat(y, n, c), R) for c in ('popK', 'doctorK', 'realGdp')]; print(f'  {n} {y} 種{gn}（{len(v[0])}）：' + '・'.join('%.3f' % med(x) if x else '—' for x in v))
    print('  -- 石鹸と医薬品の世界の 作った量・需要・能力（比）と、止まった作り手の割合（base→med）')
    for g in ('石鹸', '医薬品'):
        for y in SNAP[1:]:
            for gn, R in GP: print(f'  {g} {y} 種{gn}：' + '・'.join(f'{med(pairs(T, cell("mat", (str(y), g), c), R)):.3f}' for c in ('made', 'demand', 'capacity')) + '　' + '→'.join(f'{med(vals(T, a, div(cell("mat", (str(y), g), "stopped"), cell("mat", (str(y), g), "makers")), R)):.3f}' for a in ARMS))
    print('  -- 階級×期の飢えの死（千人年あたり・種の中央・base→med）')
    for c in CLS:
        for gn, R in GP: print(f'  {c} 種{gn}：' + '　'.join(f'{p} {1000 * med(vals(T, "base", crate(p, c), R)):.4f}→{1000 * med(vals(T, "med", crate(p, c), R)):.4f}' for p in P4))
def main():
    a = [x for x in sys.argv[1:] if not x.startswith('--')]
    if len(a) != 1: print('使い方：arms43_read.py <置き場>'); return 2
    try:
        T, H = load(a[0].rstrip('/\\'))
        if WHY: k = 1
        else: lines(T, H); w = len(WHY); record(T); assert len(WHY) == w, '記録の節が判じを変えた'; k = min((x for x, _t in WHY), default=3)
    except Exception as e: print(f'\n== 判じ：★★決められない　読み手が表を読めない：{type(e).__name__} {e}'); return 2   # 途中で止まった読みを、終了コード 1（採らない）と取り違えない
    print('\n== 判じ：' + ('★★採らない', '★★決められない', '★止めて読む', '止める線は鳴らない')[k]); print('   決め〈AI の推奨・確認待ち〉：' + ('設計へ戻す（線は動かさない）', '表をそろえて読み直す（線も種も動かさない）', '訳を読み切るまで先へ進めない。片方の組だけなら、効きが無くても起きる率を noise43.txt の末尾で見る', '手元の 20 種の採否へ進む')[k])
    for x, t in sorted(WHY): print('   ・', ('採らない', '決められない', '止めて読む')[x], t)
    if k != 1:   # 線から外した 2 本。判じには入れない
        print('   【必ず読む】走りの前に線から記録だけへ替えた飢えの死の率（医者は、この枝が動かす当の階級）')
        for n, f, _op, L, _r in CLINE:
            if n in MUSTREAD: print(f'     {n}：' + '・'.join(f'種{g} {med(pairs(T, f, R)):.3f} 倍' for g, R in GP) + f'（替える前の線 {L}）')
    return (1, 2, 3, 0)[k]
if __name__ == '__main__': sys.exit(main())
