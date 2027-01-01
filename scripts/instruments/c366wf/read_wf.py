# (2336) c366wf 社会保障の額を足りない分から決める線の読み手。線と数は設計 root1225_welfareneed.md §5-2 のまま（走りの前に固定・動かさない）。
#   python -I -X utf8 read_wf.py base  <基線の ext.json>                      基線の側の値と、同じ木の種の対で鳴る率（種の対を引き直す・4,000 回）
#   python -I -X utf8 read_wf.py judge <基線の ext.json> <この線の ext.json>  止める線。終わりの符号 0＝鳴らない・1＝採らない・2＝決められない
#   python -I -X utf8 read_wf.py rec   <基線の M の生> <基線の S11 の生> <この線の M の生> <この線の S11 の生>   記録（払った額・借り・国庫の溜まり・飢えの死・受け手）
#   python -I -X utf8 read_wf.py land  <この線の生> <初めの種> <終わりの種>    国の無い土地の 5 年後の損の割りに、給付の払いを足した数（記録・c365el の申し送り）
#   ext.json は同じフォルダの ext.py が作る（種 1〜10＝M・種 11〜20＝S11 を 1 つのファイルへ）。
# 止める線：同じ線が両方の組（種 1〜10 と 11〜20）で鳴ったら採らない。ア（狙いの量 W1）だけは 20 対をまとめて 1 回。片方だけなら記録。
# 【払った額の読み方】計器 relief_s の askedTimesRate〔(2343) 前の名は paid・m2339 の生は旧の名＝読み手は両方を受ける〕は〈請求×支払い率〉で組んだ数＝fiscal_s の 請求×支払い率 と同じ式で、2 つが合っても払った証拠にならない。
#   払った額は国庫の台帳から読む：−（ledgerWelfare＋ledgerPension）−薬代。薬代＝翌月の claimLastMonthWelfareSubsidy×その月の支払い率（請求の側は率で割り戻して持ち越す）。
#   (2445) からの生はこの列が claimMedicineSubsidyPerMonth（先月に買った量×今の値段×今の割合）に替わった＝両方の名を受けるが、新しい生では薬代は〈翌月の値段と割合で見た近い値〉で、払った額ちょうどではない。
#   (2450) 新しい列の生では国庫の台帳÷請求の数を出さず〈この生では読めない〉と 1 行出す（relief_s の側は薬代を読まないので出す）。
import collections as C, csv, json, math, os, random, sys
from multiprocessing import Pool
NAN = float('nan'); GP = (('1〜10', range(1, 11)), ('11〜20', range(11, 21))); S20 = [str(s) for s in range(1, 21)]
N9 = ['イギリス', 'フランス', 'プロイセン', 'オーストリア', 'ロシア', '日本', 'アメリカ', '清', 'オスマン']; PER = ((1784, 1815), (1816, 1849), (1850, 1899), (1900, 1929), (1930, 1949))
fin = lambda x: x == x and abs(x) != math.inf
def med(l): l = sorted(x for x in l if x == x); n = len(l); return (l[n // 2] + l[(n - 1) // 2]) / 2 if n else NAN
g = lambda X, s, k: X[s].get(k, 0.0); fr = lambda u, n: lambda X, s: g(X, s, u) / g(X, s, n) if g(X, s, n) else NAN; on = lambda k: lambda X, s: g(X, s, k); s_ = lambda X, S, k: sum(g(X, s, k) for s in S)
def lines(A, B):
    """設計 §5-2 の線（preview_1223/arms36_read.py の lines の写し・同じ式・同じ数。変えたのは ク を止める側へ入れない事だけ）。返り＝（線の名→鳴った組, ア が鳴ったか, 予言と比べる値）"""
    def rat(f, S):
        o = []
        for s in S: x, y = f(A, s), f(B, s); o.append(math.log(y / x) if x > 0 and y > 0 else (0 if x == y else (9 if y > x else -9)))
        return o
    G = tuple((n, [str(s) for s in S]) for n, S in GP); cr = lambda f, S: math.exp(med(rat(f, S))); cd = lambda f, S: med([f(B, s) - f(A, s) for s in S]); hits = C.defaultdict(list); val = {}; S = G[0][1] + G[1][1]; aa = False
    def line(nm, fs, mode, X, up):
        for gn, S_ in G:
            v = [(k, (cr if mode == '比' else cd)(f, S_)) for k, f in fs]; h = any((x > X) if up else (x < X) for _k, x in v); val[nm, gn] = [x for _k, x in v]
            if h: hits[nm].append(gn)
            print(f'{nm:14s} 種{gn:6s}', ' '.join(f'{k}={x:.4f}' for k, x in v), '線', X, '★鳴る' if h else '')
        print(f'{"":14s} 20 対  ', ' '.join(f'{k}={(cr if mode == "比" else cd)(f, S):.4f}（増えた種 {sum(f(B, s) > f(A, s) for s in S)}/{len(S)}）' for k, f in fs))
    print('== ア（20 対をまとめて 1 回）')
    for t in (1784, 1816, 1850, 1900, 1930, '50-29'):
        f = fr(f'不足|{t}', f'必要|{t}'); a = cr(f, S)
        if t == '50-29': aa = not a <= .94; val['ア', '20 対'] = [a]
        print('ア', t, '比 %.3f' % a, '今→後 %.2f%%→%.2f%%' % (100 * med([f(A, s) for s in S]), 100 * med([f(B, s) for s in S])), ('★働いていない' if aa else '働いた') if t == '50-29' else '')
    line('ウ 飢えの死', [('1850〜1929', on('ウ 飢えの死'))], '比', 1.07, True); line('エ1 足りない月', [('列', on('足りない月|実'))], '比', 1.5, True); print('== エ2 借り÷歳入%')
    for n, p, L in (('オスマン', 1850, 12), ('ロシア', 1850, 12), ('イギリス', 1930, 10.5)):
        for gn, S_ in G:
            a, b = [s_(X, S_, f'借り|実|{n}|{p}') / max(1, s_(X, S_, f'月|{n}|{p}')) for X in (A, B)]; h = b > L; val['エ2 ' + n, gn] = [b]
            if h: hits['エ2 ' + n].append(gn)
            print('エ2', n, p, '種' + gn, '%.1f→%.1f' % (a, b), '線', L, '★鳴る' if h else '')
    print('== エ3 支払い率<1 の月')
    for n in ('オスマン', 'ロシア', 'イギリス', 'フランス', 'プロイセン', 'オーストリア', '日本', 'アメリカ', '清'):
        for gn, S_ in G:
            a, b = [s_(X, S_, '支払い率<1|' + n) for X in (A, B)]; h = (b > 60) if n == 'イギリス' else (b > 5 * a and b > 0) if n in ('オスマン', 'ロシア') else False
            if h: hits['エ3'].append(gn)
            print('エ3', n, '種' + gn, '%.0f→%.0f' % (a, b), '★鳴る' if h else '')
    print('== オ 労災の段（仏・墺）'); sh = lambda X, s, n: (g(X, s, f'段|{n}|1850') + g(X, s, f'段|{n}|1900')) / max(1, g(X, s, f'段n|{n}|1850') + g(X, s, f'段n|{n}|1900'))
    for gn, S_ in G:
        l = []; one = 0
        for s in S_:
            for n in ('フランス', 'オーストリア'):
                x, y = sh(A, s, n) >= .5, sh(B, s, n) >= .5; one += x != y
                if x and y:
                    f = fr(f'不足|{n}|50-29', f'必要|{n}|50-29'); u, v = f(A, s), f(B, s); l.append(math.log(v / u) if u > 0 and v > 0 else (0 if u == v else (9 if v > u else -9)))
        h = bool(l) and med(l) > math.log(1.7) and sum(x > 0 for x in l) >= 2 * len(l) / 3
        if h: hits['オ'].append(gn)
        print('オ 種' + gn, '組', len(l), '中央 %.2f' % (math.exp(med(l)) if l else NAN), '増えた', sum(x > 0 for x in l), '片方だけの組', one, '★鳴る' if h else '' if l else '（組が 0＝この線は読めない・記録）')
    line('カ 国営の損', [('50-29', fr('国営の損|50-29', '国営n|50-29'))], '比', 1.16, True); line('キ 不満度', [('9国', on('不満度|9国|50-29'))], '差', .01, True); print('== ク 上下（0 の月も数える・元の線 5% は記録だけ＝替えた 3 本は Linux の種 21〜40 で済み）')
    for gn, S_ in G:
        q = s_(B, S_, 'ク 給付の月') or 1; r = 100 * s_(B, S_, 'ク 上下 0も') / q; val['ク', gn] = [r]
        print('ク 種' + gn, '%.1f%%' % r, '元の線 5', '（元の線は超える・記録だけ＝止めない）' if r > 5 else '', '記録：0 を抜く %.1f%%' % (100 * s_(B, S_, 'ク 上下') / q))
    line('ケ 主食÷物価', [('〜1815', on('主食÷物価 国|84-15')), ('1816〜', on('主食÷物価 国|16-49'))], '比', 1.06, True); line('共2 清の実質', [(str(y), on(f'清の実質GDP|{y}')) for y in (1829, 1849)], '比', .90, False); line('共3 世界の実質', [(str(y), on(f'世界の実質GDP|{y}')) for y in (1829, 1849, 1913)], '比', .94, False)
    line('共4 兵 9国', [(str(y), on(f'兵 9国|{y}')) for y in (1800, 1829)], '比', .80, False); line('共4 兵 清', [(str(y), on(f'兵 清|{y}')) for y in (1800, 1829)], '比', .75, False); line('共5 食の届き', [(str(y), on(f'食の届き 人口|{y}')) for y in (1800, 1830, 1913)], '差', -.005, False)
    for gn, S_ in G:
        d = s_(B, S_, '12か月空|実') - s_(A, S_, '12か月空|実'); h = d >= 9; val['共6', gn] = [d]
        if h: hits['共6'].append(gn)
        print('共6 国庫が空 種' + gn, '%.0f→%.0f' % (s_(A, S_, '12か月空|実'), s_(B, S_, '12か月空|実')), '★鳴る' if h else '')
    print('== イ 現金の社会保障 %GDP')
    for p, X in ((1784, None), (1816, .5), (1850, 1.2), (1900, 2.0), (1930, 2.1)):
        for gn, S_ in G:
            v = {n: s_(B, S_, f'現金|{n}|{p}') / max(1, s_(B, S_, f'現金n|{n}|{p}')) for n in N9}; av = sum(v.values()) / 9; h = X is not None and (av > X or max(v.values()) > 3); val[f'イ {p}', gn] = [av]
            if h: hits['イ'].append(gn)
            print('イ', p, '種' + gn, '平均 %.2f' % av, '線', X, ' '.join(f'{n}{x:.2f}' for n, x in v.items()), '★鳴る' if h else '')
    return hits, aa, val

def load(p):
    X = json.load(open(p, encoding='utf-8')); lost = [s for s in S20 if not X.get(s)]
    pos = ['必要|50-29', '国営n|50-29', '主食÷物価 国|84-15', '主食÷物価 国|16-49', '不満度|9国|50-29', 'ウ 飢えの死', '不足|50-29', '清の実質GDP|1829', '清の実質GDP|1849', '兵 清|1800', '兵 清|1829', '世界の実質GDP|1913', '兵 9国|1800', '食の届き 人口|1913']
    bad = [(s, k) for s in S20 if s not in lost for k in pos if not X[s].get(k, 0) > 0] + [(s, k) for s in S20 if s not in lost for k, x in X[s].items() if not fin(float(x))]
    if lost or bad: print('★★決められない：', p, '無い種', lost, '無いか 0 か数でない値', bad[:6]); sys.exit(2)
    return X
def judge(a, b):
    A, B = load(a), load(b)
    if not any(k.startswith('現金|') and v > 0 for s in S20 for k, v in B[s].items()): print('★★決められない：この線の現金の社会保障が全部 0'); return 2
    hits, aa, _ = lines(A, B); both = {k: v for k, v in hits.items() if len(set(v)) == 2}; print('\n== まとめ（両方の組で鳴れば採らない・ア は 20 対をまとめて）')
    if aa: print('★★採らない ア＝狙いの量 W1 が 0.94 倍を超える')
    w1, mate = (math.exp(med([math.log(fn(B, s) / fn(A, s)) if fn(A, s) > 0 and fn(B, s) > 0 else (0 if fn(A, s) == fn(B, s) else (9 if fn(B, s) > fn(A, s) else -9)) for s in S20])) for fn in (fr('不足|50-29', '必要|50-29'), on('ウ 飢えの死')))
    print(f'相方（追記 2・終わりの符号は変えない）：W1 {w1:.3f} 倍は、効きが無い時の幅 0.854〜1.173 の' + ('内＝揺れと見分けられない' if .854 <= w1 <= 1.173 else '外') + f'。飢えの死（全ての国・1850〜1929 年・20 対の中央）{mate:.3f} 倍は、幅 0.924〜1.081 の' + ('下＝減った' if mate < .924 else '上＝増えた' if mate > 1.081 else '内＝読めない'))
    for k in both: print('★★採らない', k)
    for k, v in hits.items():
        if k not in both: print('記録', k, 'は種' + v[0], 'だけで鳴った＝止めない')
    if not aa and not hits: print('どの線も鳴らない')
    return 1 if aa or both else 0
def base(p):
    """基線の側の値（線の横に並べる数）と、違う種の対から引いた〈差が無くても鳴る率〉"""
    A = load(p); so = sys.stdout; print('== 基線の側の値（A＝B＝基線。比は 1・差は 0 になる）'); lines(A, A); G = [[str(s) for s in S] for _n, S in GP]
    print('\n== 種の中央〔最小〜最大〕と散らばり')
    for k in ('ウ 飢えの死', '足りない月|実', '12か月空|実', '不満度|9国|50-29', '主食÷物価 国|84-15', '主食÷物価 国|16-49', '清の実質GDP|1829', '清の実質GDP|1849', '世界の実質GDP|1829', '世界の実質GDP|1849', '世界の実質GDP|1913', '兵 9国|1800', '兵 9国|1829', '兵 清|1800', '兵 清|1829', '食の届き 人口|1800', '食の届き 人口|1830', '食の届き 人口|1913'):
        print(k, '　'.join(f'{med(v):.5g}〔{min(v):.5g}〜{max(v):.5g}〕' for v in ([A[s].get(k, 0) for s in S] for S in G)))
    rnd = random.Random(2336); n = 4000; one, two, na = C.Counter(), C.Counter(), 0; dn = open(os.devnull, 'w', encoding='utf-8'); spread = C.defaultdict(list)
    for _ in range(n):
        q = [rnd.sample(S20, 2) for _i in S20]; X = {s: A[p_[0]] for s, p_ in zip(S20, q)}; Y = {s: A[p_[1]] for s, p_ in zip(S20, q)}
        sys.stdout = dn
        try: h, aa, _v = lines(X, Y)
        finally: sys.stdout = so
        for k, v in _v.items():
            for i, x in enumerate(v): spread[k[0], i, k[1]].append(x)
        na += not aa; b2 = {k for k, v in h.items() if len(set(v)) == 2}; one.update({(k, g_) for k, v in h.items() for g_ in set(v)}); two.update(b2); two['どれか 1 本'] += bool(b2)
    print(f'\n== 差の無い対（同じ木の違う種どうし・{n} 回）で鳴る率。本番は同じ種の対＝これと同じか小さい見込み〈推測〉'); print(f'ア：効きが無いのに〈働いた〉（0.94 倍以下）と出る率 {na / n:.1%}')
    for k in sorted({k for k, _g in one} | set(two)): print(k, '1 つの組', '・'.join(f'{one[k, gn] / n:.1%}' for gn, _S in GP), '両方の組', f'{two[k] / n:.2%}')
    print('\n== 同じ引き直しで、読む値（比か差）が入る幅＝両側 5%（この外へ出ない変化は、この世界では揺れと見分けられない）')
    for (k, i, g_), v in sorted(spread.items(), key=lambda t: (t[0][0], t[0][1], t[0][2])):
        if k.startswith(('イ ', 'ク', 'エ2')): continue
        v = sorted(x for x in v if x == x); print(f'{k}［{i + 1}］ {g_}：{v[int(.025 * len(v))]:.4g}〜{v[int(.975 * len(v)) - 1]:.4g}' if v else f'{k} {g_}：読めない')
    return 0
per = lambda y: next((a for a, b in PER if a <= y <= b), None)
def f(x):
    try: v = float(x); return v if v == v else 0.0
    except ValueError: return 0.0
HY = (1900, 1929, 1949)   # 国庫の溜まりを読む年（反証の指摘 12-27・記録だけ）
def med_col(I): I.setdefault('claimLastMonthWelfareSubsidyPerMonth', I.get('claimMedicineSubsidyPerMonth'))   # (2445) 新しい名も受ける
def rec1(a):
    d, s, new = a; O = C.defaultdict(float); R = C.defaultdict(list)
    with open(f'{d}/fiscal_s{s}.tsv', encoding='utf-8') as h:
        r = csv.reader(h, delimiter='\t'); I = {k: i for i, k in enumerate(next(r))}; med_col(I)
        if 'claimMedicineSubsidyPerMonth' in I: O['薬代が近い値', '', ''] = 1
        ix = [I[c] for c in ('monthIndex', 'year', 'claimWelfarePerMonth', 'claimPensionPerMonth', 'payRateShare', 'ledgerWelfarePerMonth', 'ledgerPensionPerMonth', 'claimLastMonthWelfareSubsidyPerMonth', 'ledgerBorrowPerMonth', 'revenueBasePerMonth', 'treasuryAtClaimStock')]
        for x in r: R[x[I['nation']]].append([f(x[i]) for i in ix])
    H = {(n, int(x[1])): x[10] for n, v in R.items() for x in v if int(x[1]) in HY}   # 年の最後の月の国庫（請求を立てる時）
    with open(f'{d}/nation_s{s}.tsv', encoding='utf-8') as h:
        r = csv.reader(h, delimiter='\t'); I = {k: i for i, k in enumerate(next(r))}
        for x in r:
            k = (x[I['nation']], int(x[I['year']]))
            if k in H and int(x[I['quarter']]) % 4 == 3 and (gdp := f(x[I['nominalGdpPerYear']])) > 0: O['国庫÷GDP', *k] = H[k] / gdp
    for n, v in R.items():
        for x, y in zip(v, v[1:]):
            p = per(int(x[1]))
            if p is None or y[0] != x[0] + 1: continue
            rate = min(1, x[4]); O['請求', n, p] += (x[2] + x[3]) * rate; O['台帳', n, p] += -x[5] - x[6] - y[7] * x[4]; O['借り', n, p] += x[8]; O['歳入', n, p] += x[9]
    with open(f'{d}/pop_s{s}.tsv', encoding='utf-8') as h:
        r = csv.reader(h, delimiter='\t'); I = {k: i for i, k in enumerate(next(r))}; ix = [I[c] for c in ('scope', 'year', 'nation', 'deathsFamineK')]
        for x in r:
            if x[ix[0]] == 'N' and (p := per(int(x[ix[1]]))): O['飢えの死', x[ix[2]], p] += f(x[ix[3]]); O['飢えの死', '全ての国', p] += f(x[ix[3]])
    if new:
        with open(f'{d}/relief_s{s}.tsv', encoding='utf-8') as h:
            for x in csv.DictReader(h, delimiter='\t'):
                p = per(int(x['year']))
                if p is None: continue
                for c in ('shortfall', 'askedTimesRate'): v = f(x['paid'] if c == 'askedTimesRate' and c not in x else x[c]); O[c, x['nation'], p] += v; O[c + '|' + x['className'], x['nation'], p] += v   # 旧の名 paid の生も読む
    return s, new, dict(O)
def rec(dirs):
    J = [(dirs[2 * n + i], s, n) for n in (0, 1) for i, (_g, S) in enumerate(GP) for s in S]; X = {0: {}, 1: {}}
    with Pool(4) as p:
        for s, n, o in p.imap_unordered(rec1, J): X[n][s] = o
    z = lambda n, S, *k: sum(X[n][s].get(k, 0) for s in S); q = lambda a, b: f'{100 * a / b:.2f}' if b > 0 else '—'
    near = any(('薬代が近い値', '', '') in X[1][s] for s in X[1])
    if near: print('== 払った額（この線）：国庫の台帳の側はこの生では読めない（薬代の列が先月の量×今の値段）。下は計器 relief_s の askedTimesRate÷請求×支払い率だけ（同じ式＝1 で当たり前）')
    else: print('== 払った額（この線・自国の通貨・種の和）：国庫の台帳÷請求×支払い率 ／ 計器 relief_s の askedTimesRate÷請求×支払い率（後ろは同じ式＝1 で当たり前）')
    for p, e in PER:
        for g_, S in GP: print(f'  {p}〜{e} 種{g_}：' + '　'.join(f'{n} ' + ('' if near else f'{z(1, S, "台帳", n, p) / c:.4f}／') + f'{z(1, S, "askedTimesRate", n, p) / c:.4f}' if (c := z(1, S, '請求', n, p)) > 0 else f'{n} 請求 0' for n in N9))
    print('== 借入÷歳入 %（和の比・基線→この線）')
    for p, e in PER:
        for g_, S in GP: print(f'  {p}〜{e} 種{g_}：' + '　'.join(f'{n} ' + '→'.join(q(z(m, S, '借り', n, p), z(m, S, '歳入', n, p)) for m in (0, 1)) for n in N9))
    print('== 国庫÷年の名目 GDP %（年の最後の月・種の中央・基線→この線。記録だけ＝線ではない）')
    for y in HY:
        for g_, S in GP: print(f'  {y} 種{g_}：' + '　'.join(f'{n} ' + '→'.join(f'{100 * med([X[m][s].get(("国庫÷GDP", n, y), NAN) for s in S]):.0f}' for m in (0, 1)) for n in N9))
    print('== 給付の請求×支払い率÷歳入 %（和の比・基線→この線・薬代は入らない）')
    for p, e in PER:
        for g_, S in GP: print(f'  {p}〜{e} 種{g_}：' + '　'.join(f'{n} ' + '→'.join(q(z(m, S, '請求', n, p), z(m, S, '歳入', n, p)) for m in (0, 1)) for n in N9))
    print('== 飢えの死（千人・種の和・基線→この線・増えた種の数）')
    for p, e in PER:
        for g_, S in GP: print(f'  {p}〜{e} 種{g_}：' + '　'.join(f'{n} {z(0, S, "飢えの死", n, p):.0f}→{z(1, S, "飢えの死", n, p):.0f}（{sum(X[1][s].get(("飢えの死", n, p), 0) > X[0][s].get(("飢えの死", n, p), 0) for s in S)}/10）' for n in ['全ての国', 'スペイン', *N9]))
    print('== 受け手の層（この線・20 種の和・国の中の割り %・上から 4 つ）と、届く前の不足のうち払えた割合')
    for p, e in PER:
        for n in N9:
            sh = z(1, range(1, 21), 'shortfall', n, p); pd = z(1, range(1, 21), 'askedTimesRate', n, p); d = C.Counter({k[0][len('askedTimesRate|'):]: 0 for s in X[1] for k in X[1][s] if k[0].startswith('askedTimesRate|') and k[1:] == (n, p)})
            for c in d: d[c] = z(1, range(1, 21), 'askedTimesRate|' + c, n, p)
            if pd > 0: print(f'  {p}〜{e} {n}：払い÷不足 {q(pd, sh)}%　' + ' '.join(f'{c} {100 * v / pd:.0f}%' for c, v in d.most_common(4)))
    return 0
def land(d, lo, hi):
    """国の無い土地の線（fx_emptyland2/emptyland2.py の W3 と同じ母集合・同じ損得）の損の割りを、給付を引いて並べる。給付＝relief_s の暦年の表の、取った年＋5 と＋6 の月平均（損得の窓は取った後 61〜72 か月）。門は動かさない"""
    T = {t['name']: [c['name'] for c in t['colonies']] for t in json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../PriceOfBread.SimCore/world.json'), encoding='utf-8-sig'))['abstractTargets']}
    F = lambda v: float(v) if v not in ('', 'nan', '-', None) else NAN; q = []; lost = 0
    for s in range(lo, hi + 1):
        P = C.defaultdict(float); M = {}
        for x in csv.DictReader(open(f'{d}/relief_s{s}.tsv', encoding='utf-8'), delimiter='\t'): k = (x['nation'], x['region'], int(x['year'])); P[k] += f(x['askedTimesRate'] if 'askedTimesRate' in x else x['paid']); M[k] = f(x['months'])
        for r in csv.DictReader(open(f'{d}/invade_s{s}.tsv', encoding='utf-8-sig'), delimiter='\t'):
            if r['targetIsNation'] != '0' or r['submitted'] != '1' or not F(r['land5yHeldCount']) == F(r['landCount']) > 0: continue
            v = lambda k: F(r[f'land5y{k}PerMonth']); net = v('Tax') + v('Monopoly') - v('Admin') - v('Public') - v('Ship'); y = int(r['year']); w = [(r['invader'], n, y + i) for n in T.get(r['target'], []) for i in (5, 6)]
            lost += not any(k in M for k in w); q.append((net, sum(P[k] / M[k] / 2 for k in w if M.get(k)), v('Tax'), v('Admin')))
    if not q: print('5 年後に読める行が無い'); return 2
    n = len(q); print(f'5 年後に読める行 {n}・給付の表に土地が無い行 {lost}・払った行政÷税の中央 {med([a / t for _n, _p, t, a in q if t > 0]):.3f}（0.10 を超えたら下の行を報告に並べる）')
    print(f'損の割り：今の読み {sum(not x > 0 for x, *_ in q)}/{n}・給付を引いた後 {sum(not x - p > 0 for x, p, *_ in q)}/{n}・給付÷税の中央 {med([p / t for _n, p, t, _a in q if t > 0]):.4f}・最大 {max((p / t for _n, p, t, _a in q if t > 0), default=NAN):.3f}'); return 0
if __name__ == '__main__':
    a = sys.argv[1:]
    if len(a) == 2 and a[0] == 'base': sys.exit(base(a[1]))
    if len(a) == 3 and a[0] == 'judge': sys.exit(judge(a[1], a[2]))
    if len(a) == 4 and a[0] == 'land': sys.exit(land(a[1], int(a[2]), int(a[3])))
    if len(a) == 5 and a[0] == 'rec': sys.exit(rec(a[1:]))
    print('使い方は頭の注'); sys.exit(2)
