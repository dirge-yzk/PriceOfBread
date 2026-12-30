# 52 回目の読み：専門職（技師・教師・官僚・医者）の入りを、職人・商人と同じ 1 本の式（読める工場労働者が、稼ぎの比 x が 1 を超える分だけ入る。席の数は入る人数の大きさを決めるだけ＝x が 1 に近ければ、席が空いていても入りは 0 に近い）にした枝（job＝fx/jobrule2）を、枝を切った main（base）と比べる。
#   予言と止める線は走りの前に固定（2026-12-28）。決めは全て〈AI の推奨・確認待ち〉。設計＝D:/PoB_work/spare_1205/root1228_jobrule2.md §13。線の数は結果を見て動かさない。
#   python -I -X utf8 arms52_read.py <pv-out/arms52 を開いた置き場> [--sha=<sha.json>]
#   終了コード：0＝止める線に当たらない・1＝止める線に当たった（働きの外れも）・2＝決められない（表の欠け・違う木・base の側の数でない値）
# 比べ方：同じ種どうしの比（job÷base）の中央を、種 1〜10 と 11〜20 の 2 組で別に出す。止める線は両方の組で越えた時に当たる（壊れだけは 1 件で当たる）。
# この世界の読みの但し書き：役務の値段の帯が在り、学費が無い世界の数。
import collections as C, json, math, os, re, statistics as st, sys
HERE = os.path.dirname(os.path.abspath(__file__)); ARMS = ('base', 'job'); GP = (('1〜10', range(1, 11)), ('11〜20', range(11, 21)))
N9 = ('フランス', 'イギリス', '清', '日本', 'ロシア', 'プロイセン', 'アメリカ', 'オーストリア', 'オスマン'); N8 = N9[:-1]; JOB = ('技師', '教師', '官僚', '医者')
COL = {'wld': ('realGdp', 'popK', 'foodMet', 'famineK', 'famineColK', 'nations'), 'nat': ('realGdp', 'popK', 'foodMet', 'adminFill', 'revenue', 'soldierK', 'warMonths', 'deathK', 'deathColK', 'shortMonths'), 'cls': ('sizeK', 'lit', 'earn'),
       'mov': ('proInK', 'promoOutK', 'sideOutK', 'sideMidK'), 'svc': ('made', 'lack'), 'job': ('workerK', 'workerLit', 'menShare', 'laborLack', *(f'{j}{x}' for j in ('eng', 'tea', 'bur', 'doc') for x in ('K', 'OpenK')), 'noBurPopK', 'popK', 'adminFill'),
       'col': ('regions', 'meanFill', 'medianFill', 'below02', 'noBur'), 'close': ('lastQ', 'rows', 'maxRel', 'over', 'nonfinite', 'jobRows')}
KEY = {'wld': ('year',), 'nat': ('year', 'nation'), 'cls': ('year', 'nation', 'cls'), 'mov': ('year', 'nation'), 'svc': ('year', 'nation', 'good'), 'job': ('year', 'group'), 'col': ('age',), 'close': ()}
LP = ((1800, 1809), (1840, 1849), (1890, 1899)); FP = ((1784, 1815), (1816, 1949)); GY = (1820, 1850, 1900, 1949); HF = 1949
# 名 → (数, 向き)。数は走りの前に固定（鳴る率＝arms52/null52.txt）
TH = {'産下': .90, '産上': 1.20, '食': .995, '人下49': .985, '人下': .97, '行': .8, '行読': .9, '役': .7, '識': .8, '識読': .9, '兵': .8, '歳': .8, '頂12': .5, '頂': 1.5, '職和': .8, '人上': 1.05, '飢上': 1.25, '開': .10}
BAD = []; BROKE = []; bad = lambda t: BAD.append(t)
def table(p, t):
    out = C.defaultdict(dict)
    with open(p, encoding='utf-8') as f:
        hd = f.readline().rstrip('\n').split('\t'); lack = [k for k in ('seed', *KEY[t], *COL[t]) if k not in hd]
        if lack: bad(f'{os.path.basename(p)} に列が無い {lack}'); return out
        ik = [hd.index(x) for x in KEY[t]]; ic = [hd.index(x) for x in COL[t]]; i0 = hd.index('seed')
        for l in f:
            c = l.rstrip('\n').split('\t')
            if len(c) != len(hd): bad(f'{os.path.basename(p)} に欠けた行 {l[:60]!r}'); continue
            s = int(c[i0]); k = tuple(int(c[i]) if x in ('year', 'age') else c[i] for x, i in zip(KEY[t], ik))
            try: v = {x: float(c[i]) for x, i in zip(COL[t], ic)}
            except ValueError: bad(f'{os.path.basename(p)} 種 {s} {k} に字の値'); continue
            if any(not math.isfinite(x) for x in v.values()): bad(f'{os.path.basename(p)} 種 {s} {k} に数でない値'); continue
            if k in out[s]: bad(f'{os.path.basename(p)} 種 {s} {k} が 2 行在る')
            out[s][k] = v
    return out
def summary(T, s):
    """1 種の物差し。無い物（その年に国が無い・0 人）は入れない"""
    W, N, K, V = T['wld'][s], T['nat'][s], T['cls'][s], T['svc'][s]; o = {}; Z = {'sizeK': 0, 'lit': 0, 'earn': 0}
    def put(k, v):
        if v > 0: o[k] = v
    for y in GY: put(('産', y), W[y,]['realGdp'])
    for y in (1849, 1899, 1913, 1949): put(('食', y), W[y,]['foodMet']); put(('人', y), W[y,]['popK'])
    for p, (a, b) in enumerate(FP): put(('飢', p), sum(W[y,]['famineK'] for y in range(a, b + 1))); put(('飢植', p), sum(W[y,]['famineColK'] for y in range(a, b + 1)))
    for n in N9:
        put(('産国', n), N[1783, n]['realGdp']); put(('歳', n, 1783), N[1783, n]['revenue'])
        for y in (1820, 1850, 1900): put(('行', n, y), N[y, n]['adminFill']); put(('歳', n, y), N[y, n]['revenue'])
        for y in (1850, 1900):
            for g in ('教育', '医療'):
                if (y, n, g) in V: put(('役', g, n, y), V[y, n, g]['made'])
        for p, (a, b) in enumerate(LP):
            u = [K.get((y, n, c), Z) for y in range(a, b + 1) for c in ('工員', '農民')]; h = sum(x['sizeK'] for x in u); put(('識', n, p), sum(x['sizeK'] * x['lit'] for x in u) / h if h > 0 else 0)
        for c in JOB:
            z = [K.get((y, n, c), Z)['sizeK'] for y in range(1783, 1901)]; i = max(range(len(z) - 12), key=lambda j: z[j]); put(('頂', c, n), z[i])
            if z[i] > 0: o['頂12', c, n] = z[i + 12] / z[i]
            for y in (1783, 1790, 1800, 1820, 1840, 1850): o['人数', c, n, y] = K.get((y, n, c), Z)['sizeK']
        for y in (1800, 1820, 1840): o['読工', n, y] = K.get((y, n, '工員'), Z)['sizeK'] * K.get((y, n, '工員'), Z)['lit']; o['工', n, y] = K.get((y, n, '工員'), Z)['sizeK']
    for y in (1850, 1900): put(('兵', y), sum(N[y, n]['soldierK'] for n in ('イギリス', 'アメリカ', 'オスマン')))
    for c in JOB:
        for p, (a, b) in enumerate(LP): put(('職和', c, p), sum(K.get((y, n, c), Z)['sizeK'] for y in range(a, b + 1) for n in N9))
    o['払'] = sum(v['shortMonths'] for (y, n), v in N.items() if y >= 1784) > 0; k = 0; o['長名'] = []
    for n in N9:
        for c in JOB:
            best = cur = 0
            for y in range(1783, 1950):
                a, w = K.get((y, n, c), Z), K.get((y, n, '工員'), Z); cur = cur + 1 if a['sizeK'] > 1e-3 and w['earn'] > 0 and a['earn'] / (1.5 * w['earn']) > 2 else 0; best = max(best, cur)
            if best >= 20: k += 1; o['長名'].append(n + c)
    o['長'] = k
    return o
def med(A, B, k):
    r = [a[k] / b[k] for a, b in zip(A, B) if k in a and b.get(k, 0) > 0]; return st.median(r) if len(r) >= 5 else None
def lines(A, B):
    """1 つの組の線：名 → (種類〈止〉か〈読〉, 当たったか, 数の字)。A＝job・B＝base の種ごとの物差し（同じ並び）"""
    L = {}; m = lambda *k: med(A, B, k if len(k) > 1 else k[0]); sh = lambda v: '無し' if v is None else f'{v:.3f}'
    def low(name, kind, vals, t): h = [(k, v) for k, v in vals if v is not None and v < t]; w = min((v for _, v in vals if v is not None), default=None); L[name] = (kind, bool(h), f'一番低い {sh(w)}（線 {t}）' + ''.join(f' {k}' for k, _ in h[:6]))
    n3, n0 = (sum(a['払'] for a in Q) for Q in (A, B)); L['払いが足りない月の在る種'] = ('止', n3 - n0 >= 3, f'{n0} → {n3} 種（線：3 種以上の増え）')
    for y in GY: v = m('産', y); L[f'世界の産出 下 {y}'] = ('止', v is not None and v < TH['産下'], f'{sh(v)}（線 {TH["産下"]}）'); L[f'世界の産出 上 {y}'] = ('読', v is not None and v > TH['産上'], f'{sh(v)}（線 {TH["産上"]}）')
    low('世界の食の届き', '止', [(y, m('食', y)) for y in (1849, 1899, 1913, 1949)], TH['食'])
    low('世界の人口 1849 年', '止', [(1849, m('人', 1849))], TH['人下49']); low('世界の人口 1899・1913・1949 年', '止', [(y, m('人', y)) for y in (1899, 1913, 1949)], TH['人下'])
    v = m('人', 1849); L['世界の人口が増えすぎ 1849 年'] = ('読', v is not None and v > TH['人上'], f'{sh(v)}（線 {TH["人上"]}）')
    R = {(n, y): m('行', n, y) for n in N9 for y in (1820, 1850, 1900)}; hit = lambda n, y: R[n, y] is not None and R[n, y] < TH['行']; cnt = {y: [n for n in N9 if hit(n, y)] for y in (1820, 1850, 1900)}
    two = [n for n in N9 if hit(n, 1820) and hit(n, 1850)]; L['行政の足り具合（2 国以上か、1 国が 1820 と 1850 の両方）'] = ('止', any(len(x) >= 2 for x in cnt.values()) or bool(two), f'0.8 倍未満の国 {cnt} 両方 {two}')
    low('行政の足り具合 1820 年 どれか 1 国', '読', [(n, R[n, 1820]) for n in N9], TH['行'])
    for y in (1850, 1900):
        for g in ('教育', '医療'): z = [n for n in N8 if (lambda v: v is not None and v < TH['役'])(m('役', g, n, y))]; L[f'{g}の作る量 {y}（3 国以上）'] = ('止', len(z) >= 3, f'{TH["役"]} 倍未満 {z}')
    for p, (a, b) in enumerate(LP):
        u = [(n, m('識', n, p)) for n in N9]; low(f'下の層の識字 {a}〜{b}', '止', u, TH['識']); low(f'下の層の識字 {a}〜{b}（0.9）', '読', u, TH['識読'])
    for y in (1850, 1900): low(f'英米オスマンの兵の和 {y}', '止', [(y, m('兵', y))], TH['兵'])
    for y in (1820, 1850, 1900): low(f'歳入 {y}', '読', [(n, m('歳', n, y)) for n in N9], TH['歳'])
    for k, nm in ((('産国',), '産出'), (('歳',), '歳入')):
        u = [(n, m('産国', n) if nm == '産出' else m('歳', n, 1783)) for n in N9]; h = [f'{n} {v:.2f}' for n, v in u if v is not None and abs(v - 1) > TH['開']]; L[f'開幕の年の {nm}'] = ('読', bool(h), ('・'.join(h) or f'どの国も {TH["開"]:.0%} 以内'))
    for p, (a, b) in enumerate(FP):
        for k, nm in (('飢', '世界'), ('飢植', 'うち植民地')): v = m(k, p); L[f'飢えの死 {nm} {a}〜{b}'] = ('読', v is not None and v > TH['飢上'], f'{sh(v)}（線 {TH["飢上"]}）')
    for c in JOB:
        w = [(n, st.median(x)) for n in N9 if len(x := [a['頂12', c, n] for a in A if ('頂12', c, n) in a]) >= 5]; low(f'{c}：頂の 12 年後÷頂', '読', w, TH['頂12'])
        low(f'{c}：9 国の和', '読', [(LP[p][0], m('職和', c, p)) for p in range(3)], TH['職和'])
        u = [(n, m('頂', c, n)) for n in N9]; h = [f'{n} {v:.2f}' for n, v in u if v is not None and v > TH['頂']]; L[f'{c}：頂の大きさ'] = ('読', bool(h), f'今の頂の {TH["頂"]} 倍を超える国 {h}')
    return L
def works(A, B, CA):
    """働きの線（種の数）：名 → (外れたか, 字)。20 種を合わせて読む"""
    W = {}
    for n, t in (('清', 10), ('ロシア', 3), ('日本', 3)): k = sum(a['人数', '官僚', n, 1800] >= t * b['人数', '官僚', n, 1800] > 0 for a, b in zip(A, B)); W[f'ア {n} の官僚が 1800 年に {t} 倍以上'] = (k < 18, f'{k} 種（線 18）')
    k = sum(a['長'] <= 3 for a in A); W['イ 稼ぎが下の層の 3 倍を超えたまま 20 年続く組が 3 以下'] = (k < 18, f'{k} 種（線 18）・組の数 {[a["長"] for a in A]}（base {[b["長"] for b in B]}）')
    for g, t in ((20, .2), (40, .35)):
        for i, (nm, _) in enumerate(GP): v = [c[g,]['meanFill'] for c in CA[i] if c[g,]['regions'] > 0]; m = st.median(v) if v else 0; W[f'ウ 取った植民地の州の {g} 年目の行政の足り具合 種 {nm}'] = (not m >= t, f'{m:.3f}（線 {t}）・州の数 {[int(c[g,]["regions"]) for c in CA[i]]}')
    return W
def load(D):
    sp = next((a[6:] for a in sys.argv if a.startswith('--sha=')), os.path.join(HERE, 'arms52', 'sha.json')); J = json.load(open(sp, encoding='utf-8')); T = {a: {t: {} for t in KEY} for a in ARMS}
    for a in ARMS:
        for i, g in enumerate('abcd'):
            n = f'{a}_{g}'; e = f'{D}/{n}_error.txt'
            if os.path.exists(e): bad(f'{n}_error.txt：' + open(e, encoding='utf-8').read()[:200].replace('\n', '／'))
            lost = [x for x in (*(f'{t}.tsv' for t in KEY), 'b.txt', 'info.txt') if not os.path.exists(f'{D}/{n}_{x}')]
            if lost: bad(f'{n} の表が無い {lost}'); continue
            j = open(f'{D}/{n}_info.txt', encoding='utf-8').readline().strip(); h = re.search(r'head=([0-9a-f]{40})', j); b = open(f'{D}/{n}_b.txt', encoding='utf-8').read(); put = BROKE.append if a == 'job' else bad
            if not h or h[1] != J[a]: bad(f'{n} は違う木の走り（{h[1][:9] if h else "sha が無い"}・要るのは {J[a][:9]}）')
            if '係数の上書き（POB_COEF）' in b: bad(f'{n} に係数の上書きが在る')
            if not re.search(r'\brc=[01]\b', j): bad(f'{n} の走りの終了の番号が 0 でも 1 でもない（{j[:40]}）')
            for k, r in (('完走しない種', r'破綻（未完走）: (\d+)/'), ('異常', r'異常総数: (\d+)')):
                m = re.search(r, b)
                if not m: bad(f'{n} の報告に〈{k}〉の行が無い')
                elif int(m[1]): put(f'{n}：{k} {m[1]} 件 ' + '／'.join(re.findall(r'^異常の行 (.*)$', b, re.M)[:3])[:200])
            for t in KEY:
                x = table(f'{D}/{n}_{t}.tsv', t)
                for s in x:
                    if s in T[a][t]: bad(f'{n} の {t} に種 {s} が重なる')
                    T[a][t][s] = x[s]
            for s in range(1 + 5 * i, 6 + 5 * i):
                k = T[a]['close'].get(s, {}).get(())
                if not k: bad(f'{a} 種 {s} が無い'); continue
                if k['lastQ'] != 667: bad(f'{a} 種 {s} の最後の四半期が {k["lastQ"]:g}（要るのは 667）')
                if k['nonfinite'] or k['over']: put(f'{a} 種 {s}：数でない値 {k["nonfinite"]:g}・人口の帳の残差の超過 {k["over"]:g}（一番大きい {k["maxRel"]:.2g}）')
                if not k['jobRows'] > 1000: bad(f'{a} 種 {s} に専門職の席の表の行が無い（{k["jobRows"]:g}）')
                Y = range(1783, 1950); lost = [t for t, ks in (('wld', [(y,) for y in Y]), ('nat', [(y, x) for y in Y for x in N9]), ('mov', [(y, x) for y in Y for x in N9]), ('col', [(20,), (40,)])) if any(q not in T[a][t].get(s, {}) for q in ks)]
                if lost: bad(f'{a} 種 {s} の {lost} に行の欠け')
                elif not all((y, n_, '工員') in T[a]['cls'].get(s, {}) for y in (1800, 1849) for n_ in N9[:3]) or not T[a]['svc'].get(s): bad(f'{a} 種 {s} の階級か役務の表に欠け')
    return T
PRED = (('清', '官僚', (1783, 660, 1500), (1800, 4500, 6300), (1820, 5500, 9600)), ('清', '技師', (1800, 1400, 4700), (1820, 2600, 6300)), ('清', '教師', (1800, 48, 70), (1820, 1800, 2500)), ('ロシア', '官僚', (1800, 137, 191), (1820, 360, 580), (1840, 600, 780)),
        ('ロシア', '技師', (1800, 400, 470),), ('日本', '官僚', (1800, 140, 451), (1840, 520, 720)), ('日本', '技師', (1800, 690, 800),))
RY = (1790, 1800, 1820, 1850, 1900)
def record(T):
    """記録だけ（採否の線ではない・終了コードを動かさない）：9 国の人口と産出と工員・兵と戦争の月・ふつうの死、世界の産出の増えの分かれ道（設計 §6-1）"""
    v = lambda a, t, y, n, k: [T[a][t][s].get((y, n) if t == 'nat' else (y, n, '工員'), {}).get(k, 0) for s in range(1, 21)]
    g = lambda x: f'{st.median(x):.4g}'; two = lambda t, y, n, k: '→'.join(g(v(a, t, y, n, k)) for a in ARMS)
    print('\n== 記録：9 国の人口・産出・工場労働者（20 種の中央・base → job・千人）')
    for n in N9: print(n + '：' + '｜'.join(f'{y} 人口 {two("nat", y, n, "popK")} 産出 {two("nat", y, n, "realGdp")} 工員 {two("cls", y, n, "sizeK")}' for y in RY))
    print('\n== 記録：医療の作る量（20 種の中央・base → job・表の札の年）')
    for n in N9: print(n + '：' + '｜'.join(f'{y} ' + '→'.join(g([T[a]['svc'][s].get((y, n, '医療'), {}).get('made', 0) for s in range(1, 21)]) for a in ARMS) for y in RY))
    print('\n== 記録：9 国の兵（千人・20 種の中央・base → job）と、base の中央の 0.5 倍より少ない種の数・1784 年からその年までの戦争の月の和')
    for n in N9:
        o = []
        for y in RY:
            b, j = (v(a, 'nat', y, n, 'soldierK') for a in ARMS); h = st.median(b) / 2; w = '→'.join(g([sum(T[a]['nat'][s][z, n]['warMonths'] for z in range(1784, y + 1)) for s in range(1, 21)]) for a in ARMS)
            o.append(f'{y} {g(b)}→{g(j)}（半分より少ない種 {sum(x < h for x in b)}→{sum(x < h for x in j)}・戦争の月 {w}）')
        print(n + '：' + '｜'.join(o))
    print('\n== 記録：ふつうの死（年に人口 1,000 人あたり・10 年の平均・9 国・本国と植民地の和）と、本国・植民地の人数（千人・10 年の和）。出生から純増を引いた残り＝医療のほか、食・都市化・土地の空きでも動く（土地の空いた国は 0）')
    for n in N9:
        o = []
        for a0 in (1784, 1800, 1840, 1890):
            Y = range(a0, a0 + 10); S = lambda a, k: [sum(T[a]['nat'][s][y, n][k] for y in Y) for s in range(1, 21)]; q = lambda k: '→'.join(g(S(a, k)) for a in ARMS)
            r = '→'.join(g([1000 * (d + c) / p for d, c, p in zip(S(a, 'deathK'), S(a, 'deathColK'), S(a, 'popK')) if p > 0] or [0]) for a in ARMS); o.append(f'{a0}〜{a0 + 9} 率 {r} 本国 {q("deathK")} 植民地 {q("deathColK")}')
        print(n + '：' + '｜'.join(o))
    print('\n== 記録：世界の産出が 1.20 倍を超えた時の分かれ道（読み方は設計 §6-1・同じ種どうしの比の中央・20 種）')
    def ratio(t, y, n, k, c='工員'):
        x = [T['job'][t][s].get((y, n) if t == 'nat' else (y, n, c), {}).get(k, 0) / b for s in range(1, 21) if (b := T['base'][t][s].get((y, n) if t == 'nat' else (y, n, c), {}).get(k, 0)) > 0]; return st.median(x) if len(x) >= 5 else float('nan')
    for y in GY:
        o = []
        for n in N9:
            p = ratio('nat', y, n, 'realGdp')
            if p > TH['産上']: z = (('技師', ratio('cls', y, n, 'sizeK', '技師')), ('工員', ratio('cls', y, n, 'sizeK')), ('人口', ratio('nat', y, n, 'popK'))); why = [c for c, x in z if x > TH['産上']]; o.append(f'{n} 産出 {p:.2f}（' + '・'.join(f'{c} {x:.2f}' for c, x in z) + '）＝' + ('・'.join(why) if why else '★訳の付かない増え'))
        print(f'{y}：' + ('｜'.join(o) or '1.20 倍を超える国は無い'))
def main(D):
    T = load(D)
    if BAD:
        for x in BAD[:40]: print('★★決められない ' + x)
        print(f'## 決められない（{len(BAD)} 件）'); return 2
    S = {a: {s: summary(T[a], s) for s in range(1, 21)} for a in ARMS}; LL = [lines([S['job'][s] for s in g], [S['base'][s] for s in g]) for _, g in GP]; A, B = ([S[a][s] for s in range(1, 21)] for a in ('job', 'base'))
    W = works(A, B, [[T['job']['col'][s] for s in g] for _, g in GP]); hit = [n for n in LL[0] if LL[0][n][0] == '止' and all(L[n][1] for L in LL)]; miss = [n for n in W if W[n][0]]
    print('左＝種 1〜10・右＝種 11〜20（job÷base の中央）。値段の帯が在り、学費が無い世界の数'); print('\n== 止める線'); print('壊れ：' + ('★当たった ' + '／'.join(BROKE) if BROKE else '0 件'))
    for kind, title in (('止', None), ('読', '\n== 止めて読む線（当たっても採否は決めない・報告に書く）')):
        if title: print(title)
        for n in LL[0]:
            if LL[0][n][0] == kind: f = [L[n][1] for L in LL]; print(('★当たった ' if all(f) else '△片方だけ ' if any(f) else '') + n + '：' + ' ｜ '.join(L[n][2] for L in LL))
    print('\n== 働きの線（外れたら採らない）')
    for n, (x, t) in W.items(): print(('★外れた ' if x else '') + n + '：' + t)
    print('\n== 予言との比べ（外れは止める線ではない・千人・20 種の中央）')
    for n, c, *ys in PRED:
        for y, lo, hi in ys: a, b = (st.median(x['人数', c, n, y] for x in Q) for Q in (A, B)); print(f'{"" if lo <= a <= hi else "外れ "}{n} {c} {y} 年：{b:.4g} → {a:.4g}（予言 {lo}〜{hi}）')
    print('\n== 記録：4 職と工場労働者（千人・20 種の中央・base → job）')
    q = lambda Q, *k: st.median(x[k] for x in Q)
    for n in N9: print(n + '：' + '｜'.join(c + ' ' + ' '.join(f'{y}:{q(B, "人数", c, n, y):.3g}→{q(A, "人数", c, n, y):.3g}' for y in (1783, 1800, 1820, 1850)) for c in JOB) + '｜読める工員 ' + ' '.join(f'{y}:{q(B, "読工", n, y):.3g}→{q(A, "読工", n, y):.3g}' for y in (1800, 1820, 1840)))
    print('\n== 記録：工場労働者の男の割合・労働の足りない割合・空いている席（9 国の本国と植民地・base → job）')
    for g in (*N9, '植民地'):
        for y in (1790, 1800, 1820, 1850):
            z = [[T[a]['job'][s].get((y, g)) for s in range(1, 21)] for a in ('base', 'job')]
            if any(sum(x is not None for x in v) < 5 for v in z): continue
            f = lambda k: '→'.join(f'{st.median(x[k] for x in v if x):.3g}' for v in z); nb = '→'.join(f'{st.median(x["noBurPopK"] / x["popK"] for x in v if x and x["popK"] > 0):.3f}' for v in z)
            print(f'{g} {y}：男 {f("menShare")}・労働の足りない割合 {f("laborLack")}・席 技師 {f("engOpenK")} 教師 {f("teaOpenK")} 官僚 {f("burOpenK")} 医者 {f("docOpenK")}・官僚の居ない州の人口の割合 {nb}・行政 {f("adminFill")}')
    print('\n== 記録：入りの道（1784〜1819 年の和・千人・base → job）')
    for n in N9: print(n + '：' + '・'.join(nm + ' ' + '→'.join(f'{st.median(sum(T[a]["mov"][s][y, n][k] for y in range(1784, 1820)) for s in range(1, 21)):.4g}' for a in ARMS) for k, nm in (('promoOutK', '工場労働者から専門職'), ('proInK', '4 職の入りの全部'), ('sideOutK', '商人と職人の出'), ('sideMidK', 'うち中流へ'))))
    record(T)
    x = len(BROKE) > 0 or bool(hit) or bool(miss); print(f'\n## {"★止める：" + "／".join((["壊れ"] if BROKE else []) + hit + ["働き " + m for m in miss]) if x else "止める線に当たらない・働きの線は全部届いた"}'); return int(x)
if __name__ == '__main__': sys.exit(main(sys.argv[1]))
