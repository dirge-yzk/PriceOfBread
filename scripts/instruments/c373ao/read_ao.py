# (2367) c373ao 世界の数の読み手（事前登録 [10]）。新旧どちらの生も同じ母集合・同じ式で読む。
# 使い方：python -I -X utf8 read_ao.py <生のフォルダ> <種の始> <種の終> <old|new|sim>
#   old＝着手前の生・new＝この線を入れた生・sim＝着手前の生の注文と割りの列を新しい形の紙の値へ差し替えて new として読む（読み手の確かめ）
# 予算＝budgetCeilingQty÷nation 表の priceLevel（両方の生に在る列）。割りからは戻さない（分母が新旧で違う）。
# 母集合〈必要の費用に届かない行〉＝予算 < 必要の費用＋上乗せの費用（値段の門の前）＝着手前の割りが 1 に届かない行と同じ定義。新しい生でも着手前の定義のまま選ぶ。
# 注文＝OrderQty を直に読む。使い残し＝1−Σ注文×値段÷予算。
# 確かめの列〈予算の戻し〉＝割りが足りない行で、割りの列から戻した予算÷上の予算（old は必要の費用・new は望む量の費用で戻す）の中央・5%・95%。1 から離れたら読まない。
# (2377) 足した列（末尾の〈足した列〉の段・事前登録 m2377_20261229_prereg_ao.txt [2]）：
#   銃と大砲の届き＝注文×配り率÷必要（1 で止めた行の平均）・払いで数えた使い残し＝1−Σ注文×配り率×値段÷Σmin(予算, 値段の門の前の必要の費用＋上乗せ)（全ての行の金額の比）・
#   装備の充足＝engineEquipFillShare（sim では着手前の値のまま＝読まない）・労働力の値段の水準＝labor_s の plainRealPriceIndex（値段÷物価）の能力の重みの平均（全ての国）・
#   調停を断って始まった戦争＝wars_s の entryCode が mediation・接触の無い長い戦争＝wexit_s で両側の累計の押しが 0 のまま 36 か月以上（同じ組が続く月のかたまりを 1 つの戦争と数える）。
#   行を選ぶ条件は 年の帯と、戦時の規模（m＞1）と、必要が在る事だけ＝注文・充足・値段・予算では選ばない。
import sys, collections
D, a, b, mode = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), sys.argv[4]
assert mode in ('old', 'new', 'sim')
REF = {'rifle': 1.9834, 'ammo': 1.486, 'artillery': 4.077345, 'horse': 0.894}; WEAR = {'rifle': .02, 'artillery': .02, 'ammo': 1.0, 'horse': 1.0}
G = list(REF); PER = [(1783, 1816), (1816, 1850), (1850, 1900), (1900, 1951)]
def f(x):
    try: return float(x)
    except ValueError: return float('nan')
ex = collections.defaultdict(lambda: collections.defaultdict(float))   # (種, 年の帯, 戦時) → 足した列
acc = collections.defaultdict(lambda: collections.defaultdict(float)); back = collections.defaultdict(list); drop = collections.Counter(); seed = {}
for s in range(a, b + 1):
    pl = {}
    with open(f'{D}/nation_s{s}.tsv', encoding='utf-8') as fh:
        ix = {n: i for i, n in enumerate(fh.readline().rstrip('\n').split('\t'))}
        for l in fh:
            c = l.rstrip('\n').split('\t'); k = ('q' + c[ix['quarter']], c[ix['nation']]); drop['nation の鍵の重なり'] += k in pl; pl[k] = f(c[ix['priceLevel']])
    S = collections.defaultdict(float)
    with open(f'{D}/armsfill_s{s}.tsv', encoding='utf-8') as fh:
        ix = {n: i for i, n in enumerate(fh.readline().rstrip('\n').split('\t'))}
        for l in fh:
            c = l.rstrip('\n').split('\t'); v = lambda n: f(c[ix[n]]); y = v('year')
            p = next((i for i, (lo, hi) in enumerate(PER) if lo <= y < hi), None)
            if p is None: continue
            peace = {g: v(g + 'ArmoryTargetQty') * WEAR[g] for g in G}
            if not all(peace[g] > 0 for g in G): drop['必要 0 の財'] += 1; continue
            L = pl.get((c[ix['quarter']], c[ix['nation']]), 0.0)
            if not L > 0: drop['物価なし'] += 1; continue
            want = {g: v(g + 'WantQty') for g in G}; gate = {g: v(g + 'PriceGateShare') for g in G}; pr = {g: v(g + 'CapitalPriceOverRefLevelRatio') * REF[g] for g in G}
            m = want['rifle'] / peace['rifle']; war = m > 1 + 1e-9; B = v('budgetCeilingQty') / L
            n = sum(peace[g] * pr[g] for g in G); x = sum((m - 1) * peace[g] * pr[g] for g in G if WEAR[g] < 1)
            nd = sum(peace[g] * pr[g] * gate[g] for g in G); xd = sum((m - 1) * peace[g] * pr[g] * gate[g] for g in G if WEAR[g] < 1)
            order = {g: v(g + 'OrderQty') for g in G}
            f1 = v('ammoAffordShare') * want['ammo'] / peace['ammo']; f2 = (v('rifleAffordShare') * m - f1) / (m - 1) if war else 0.0
            if mode == 'sim':
                b0 = f1 * n if f1 < 1 - 1e-6 else n + f2 * x if war and f2 < 1 - 1e-6 else None   # 着手前の割りから戻す（満額の行は新旧で同じ）
                if b0 is not None: f1 = min(1.0, b0 / nd); f2 = min(1.0, max(0.0, b0 - nd) / xd) if xd > 0 else 0.0
                for g in G: order[g] = gate[g] * peace[g] * (f1 + ((m - 1) * f2 if WEAR[g] < 1 else 0.0))
            k = (p, war); A = acc[k]; A['行'] += 1
            cn, cx = (n, x) if mode == 'old' else (nd, xd)
            if B > 0:
                if f1 < 1 - 1e-6: back[k].append(f1 * cn / B)
                elif war and f2 < 1 - 1e-6: back[k].append((cn + f2 * cx) / B)
            for g in G:
                d = want[g] if WEAR[g] < 1 else peace[g]; A[g] += order[g] / d
                if WEAR[g] == 1: A[g + '届'] += min(1.0, order[g] * v(g + 'RationShare') / d)
                A[g + '値'] += v(g + 'CapitalPriceOverRefLevelRatio')
            if B > 0 and B < n + x:
                u = 1 - sum(order[g] * pr[g] for g in G) / B; A['母'] += 1; A['残'] += u
                if p == 0 and war: S['母'] += 1; S['残'] += u
            X = ex[(s, p, war)]; X['行'] += 1; X['充足'] += v('engineEquipFillShare')
            for g in ('rifle', 'artillery'): X[g] += min(1.0, order[g] * v(g + 'RationShare') / want[g])
            if B > 0: X['払い'] += sum(order[g] * v(g + 'RationShare') * pr[g] for g in G); X['払えた'] += min(B, n + x)
            if p == 0 and war: S['行'] += 1; S['銃'] += order['rifle'] / want['rifle']; S['砲'] += order['artillery'] / want['artillery']
    seed[s] = S
print(f'# {D} 種 {a}〜{b} {mode}・飛ばした行 {dict(drop)}')
q = lambda z, t: sorted(z)[int(t * (len(z) - 1))] if z else float('nan')
for k in sorted(acc):
    A = acc[k]; N = A['行']; z = back[k]
    print(f"{PER[k[0]][0]}〜{PER[k[0]][1] - 1} {'戦時' if k[1] else '平時'} 行 {N:.0f}｜必要の費用に届かない {A['母'] / N:.3f}・その使い残し {A['残'] / A['母'] if A['母'] else float('nan'):.3f}｜注文÷必要 " + ' '.join(f"{g} {A[g] / N:.3f}" for g in G)
          + '｜届き ' + ' '.join(f"{g} {A[g + '届'] / N:.3f}" for g in ('ammo', 'horse')) + '｜値段の比 ' + ' '.join(f"{g} {A[g + '値'] / N:.2f}" for g in G) + f"｜予算の戻し {q(z, .5):.4f}（{q(z, .05):.3f}〜{q(z, .95):.3f}・{len(z)} 行）")
for t, u, w in (('使い残し', '残', '母'), ('銃の注文÷必要', '銃', '行'), ('大砲の注文÷必要', '砲', '行')):
    print(f'種ごと 1783〜1815 年の戦時の{t}：' + ' '.join(f"{s}:{d[u] / d[w]:.3f}" for s, d in seed.items() if d[w]))

# ---- (2377) 足した列 ----
lab = collections.defaultdict(lambda: [0.0, 0.0]); med = collections.Counter(); cold = collections.Counter(); nwar = collections.Counter()
band = lambda y: next((i for i, (lo, hi) in enumerate(PER) if lo <= y < hi), None)
for s in range(a, b + 1):
    with open(f'{D}/labor_s{s}.tsv', encoding='utf-8') as fh:
        ix = {n: i for i, n in enumerate(fh.readline().rstrip('\n').split('\t'))}
        for l in fh:
            c = l.rstrip('\n').split('\t'); p = band(f(c[ix['year']])); w, x = f(c[ix['plainCapPerMonth']]), f(c[ix['plainRealPriceIndex']])
            if p is not None and w > 0 and x == x: lab[(s, p)][0] += w * x; lab[(s, p)][1] += w
    with open(f'{D}/wars_s{s}.tsv', encoding='utf-8') as fh:
        ix = {n: i for i, n in enumerate(fh.readline().rstrip('\n').split('\t'))}
        for l in fh:
            c = l.rstrip('\n').split('\t'); p = band(f(c[ix['startYear']])); nwar[(s, p)] += 1; med[(s, p)] += c[ix['entryCode']] == 'mediation'
    run = {}   # 組 → [始めの年の帯, 最後の月, 押し 0 の月の数, 数えたか]
    with open(f'{D}/wexit_s{s}.tsv', encoding='utf-8') as fh:
        ix = {n: i for i, n in enumerate(fh.readline().rstrip('\n').split('\t'))}
        for l in fh:
            c = l.rstrip('\n').split('\t')
            if c[ix['civilFlag']] == '1': continue
            k = (c[ix['powerIdA']], c[ix['powerIdB']]); m = int(c[ix['month']]); o = run.get(k)
            if o is None or m - o[1] > 1: o = run[k] = [band(f(c[ix['year']])), m, 0, False]
            o[1] = m; o[2] += f(c[ix['cumPushA']]) + f(c[ix['cumPushB']]) <= 0
            if o[2] >= 36 and not o[3]: o[3] = True; cold[(s, o[0])] += 1
R = range(a, b + 1); dv = lambda x, y: x / y if y else float('nan')
def line(t, g, d=3):
    z = [g(s) for s in R]; y = sorted(v for v in z if v == v); mid = (y[len(y) // 2] + y[(len(y) - 1) // 2]) / 2 if y else float('nan')
    print(f"{t}：平均 {dv(sum(y), len(y)):.{d}f}・中央 {mid:.{d}f}｜種ごと " + ' '.join(f'{v:.{d}f}' for v in z))
print('# 足した列（種ごとの値は種の番号の順）')
for p, (lo, hi) in enumerate(PER):
    for war in (True, False):
        t = f"{lo}〜{hi - 1} {'戦時' if war else '平時'}"; q = lambda n, d: (lambda s: dv(ex[(s, p, war)][n], ex[(s, p, war)][d]))
        line(f'{t} 銃の届き÷必要', q('rifle', '行')); line(f'{t} 大砲の届き÷必要', q('artillery', '行'))
        line(f'{t} 払いで数えた使い残し', lambda s: 1 - dv(ex[(s, p, war)]['払い'], ex[(s, p, war)]['払えた'])); line(f'{t} 装備の充足', q('充足', '行'))
    t = f'{lo}〜{hi - 1}'
    line(f'{t} 労働力の値段の水準', lambda s: dv(*lab[(s, p)])); line(f'{t} 戦争の数', lambda s: nwar[(s, p)], 0)
    line(f'{t} 調停を断って始まった戦争の数', lambda s: med[(s, p)], 0); line(f'{t} 接触の無い長い戦争の数（36 か月以上）', lambda s: cold[(s, p)], 0)
