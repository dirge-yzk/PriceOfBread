# (1596) c181zs 工場の器の腕なしの読み。python -I -X utf8 read_fslot.py <生の木> <種の始め> <種の数> [出力]
# 生＝fslot_s<n>.tsv・cons_s<n>.tsv・factory_s<n>.tsv。列は頭の名で引く。標準ライブラリだけ。
import sys, csv, math, statistics as st, collections
root = sys.argv[1]; s0 = int(sys.argv[2]); ns = int(sys.argv[3])
out = open(sys.argv[4], 'w', encoding='utf-8', newline='\n') if len(sys.argv) > 4 else sys.stdout
def P(*a): print(*a, file=out)
BUNDLE_REF = 3.71
def Bk(kappa): return kappa * 12 * (7 / 0.5) * (0.06 + 0.5 * 0.5) / (BUNDLE_REF * 1.67)
KAPPAS = (1.0, 1.5, 2.0)
DEP = 0.003
def fnum(x):
    try: return float(x)
    except: return float('nan')
def rows(path):
    with open(path, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); ix = {n: i for i, n in enumerate(h)}
        for row in r:
            yield ix, row
def med(v):
    v = [x for x in v if x == x]
    return st.median(v) if v else float('nan')
def rng(v):
    v = [x for x in v if x == x]
    return (min(v), max(v)) if v else (float('nan'), float('nan'))
def fm(v): return 'nan' if v != v else ('%.4g' % v)
def band(v): m = med(v); lo, hi = rng(v); return '%s[%s〜%s]' % (fm(m), fm(lo), fm(hi))
def pct(v, p):
    v = sorted(x for x in v if x == x)
    return v[min(len(v) - 1, int(p * len(v)))] if v else float('nan')

# ---- 1 種ぶんの集計 ----
def one(seed):
    path = '%s/fslot_s%d.tsv' % (root, seed)
    reg = collections.OrderedDict()   # (nation, region) -> 行の列
    nrows = 0
    for ix, r in rows(path):
        nrows += 1
        y = int(r[ix['year']]); q = int(r[ix['quarter']])
        d = dict(y=y, q=q, net=fnum(r[ix['netMean']]), built=fnum(r[ix['builtUnits']]), nf=fnum(r[ix['nFactories']]),
                 heads=fnum(r[ix['headsSum']]), slots=fnum(r[ix['slotsIfPlaced']]), layer=fnum(r[ix['factoryLayerSize']]),
                 pop=fnum(r[ix['regionPopK']]), inv=fnum(r[ix['investorPresent']]), months=int(r[ix['months']]))
        reg.setdefault((r[ix['nation']], r[ix['region']]), []).append(d)
    return nrows, reg

def simulate(rowsr, kappa, dep):
    """席の系列。S0＝最初に slots>0 の行。戻り＝各行の S（始まる前は nan）。"""
    B = Bk(kappa); S = None; res = []
    keep = (1 - dep) ** 3
    for d in rowsr:
        if S is None:
            if d['slots'] == d['slots'] and d['slots'] > 0: S = d['slots']
            res.append(S if S is not None else float('nan')); continue
        S = S * keep + (d['built'] / B if d['built'] == d['built'] else 0.0)
        res.append(S)
    return res

def decade(y): return y // 10 * 10
NATS_DIAG = None

def analyze(seed):
    nrows, reg = one(seed)
    R = dict(nrows=nrows)
    nets = collections.defaultdict(lambda: collections.defaultdict(list))   # (nation, dec) -> [(net, layer)] 四半期の国平均用
    qnet = collections.defaultdict(lambda: [0.0, 0.0])                        # (nation, y, q) -> sum net*layer, sum layer
    lowshare = collections.defaultdict(lambda: [0.0, 0.0, 0.0, 0.0])          # (nation, dec) -> [layer<0.28, layer in .15-.2, layer 有効, layer 全]
    for (nat, rg), L in reg.items():
        for d in L:
            w = d['layer'] if d['layer'] == d['layer'] else 0.0
            if d['net'] == d['net'] and w > 0:
                k = (nat, d['y'], d['q']); qnet[k][0] += d['net'] * w; qnet[k][1] += w
                a = lowshare[(nat, decade(d['y']))]
                a[2] += w
                if d['net'] < 0.28: a[0] += w
                if 0.15 <= d['net'] <= 0.2: a[1] += w
            if w > 0: lowshare[(nat, decade(d['y']))][3] += w
    netq = collections.defaultdict(list)
    for (nat, y, q), (a, b) in qnet.items():
        if b > 0: netq[(nat, decade(y))].append(a / b)
    R['net'] = {k: sum(v) / len(v) for k, v in netq.items()}
    R['netlow'] = {k: (a[0] / a[2] if a[2] > 0 else float('nan'), a[1] / a[2] if a[2] > 0 else float('nan')) for k, a in lowshare.items()}
    # 席の系列と州×10 年の量
    dec = {}   # (kappa, dep_flag) -> {(nat,rg,dec): dict}
    grow = []  # 四半期あたりの席の伸びの比（傷まない・κ=1.5）
    cnt_inv0 = collections.defaultdict(lambda: [0, 0, 0.0])   # (nat, dec) -> [州数, inv0 州数, inv0 の人口]
    zero_heads = collections.defaultdict(lambda: [0.0, 0.0])  # (dec)-> [heads=0 州の nFactories, 全 nFactories]
    for key, L in reg.items():
        nat, rg = key
        # 10 年の終わりの四半期の行
        last = {}
        for i, d in enumerate(L): last[decade(d['y'])] = i
        first = {}
        for i, d in enumerate(L): first.setdefault(decade(d['y']), i)
        for i in last.values():
            d = L[i]; c = cnt_inv0[(nat, decade(d['y']))]; c[0] += 1
            if d['inv'] == 0: c[1] += 1; c[2] += d['pop'] if d['pop'] == d['pop'] else 0
        for dd, i in last.items():
            d = L[i]
            if dd >= 1850 and d['nf'] == d['nf'] and d['nf'] > 0:
                z = zero_heads[dd]; z[1] += d['nf']
                if d['heads'] == d['heads'] and d['heads'] <= 0: z[0] += d['nf']
        for kappa in KAPPAS:
            for dep in (DEP, 0.0):
                S = simulate(L, kappa, dep)
                if kappa == 1.5 and dep == 0.0:
                    for j in range(1, len(S)):
                        if S[j - 1] == S[j - 1] and S[j - 1] > 1.0: grow.append(S[j] / S[j - 1])
                B = Bk(kappa)
                dm = dec.setdefault((kappa, dep), {})
                for dd in last:
                    i0, i1 = first[dd], last[dd]
                    if S[i1] != S[i1] : continue
                    # 10 年の初め＝その 10 年の最初の行の「更新前」の席＝直前の行の S（無ければ S0＝最初の行の S）
                    s_start = S[i0 - 1] if i0 > 0 and S[i0 - 1] == S[i0 - 1] else S[i0]
                    yrs = (L[i1]['y'] + L[i1]['q'] / 4 + 0.25) - (L[i0]['y'] + L[i0]['q'] / 4)
                    if yrs <= 0: continue
                    A = sum(L[j]['built'] / B for j in range(i0, i1 + 1) if L[j]['built'] == L[j]['built']) / yrs
                    # 傷み：各行の更新前の S×(1−(1−d)^3)
                    Lo = 0.0
                    for j in range(i0, i1 + 1):
                        Sp = S[j - 1] if j > 0 and S[j - 1] == S[j - 1] else None
                        if Sp is not None: Lo += Sp * (1 - (1 - dep) ** 3)
                    Lo /= yrs
                    lay0 = L[i0]['layer']; lay1 = L[i1]['layer']
                    G = ((lay1 / lay0 - 1) / yrs) if lay0 == lay0 and lay0 >= 1.0 and lay1 == lay1 else float('nan')   # 読みの約束：10 年の初めの層が 1 千人未満の州は G を nan（比が暴れる）
                    d1 = L[i1]
                    dm[(nat, rg, dd)] = dict(A=A, L=Lo, G=G, S0=s_start, S1=S[i1], slots=d1['slots'], layer=d1['layer'], pop=d1['pop'], inv=d1['inv'],
                                             built=sum(L[j]['built'] for j in range(i0, i1 + 1) if L[j]['built'] == L[j]['built']), nf=d1['nf'], heads=d1['heads'])
    R['dec'] = dec; R['grow'] = grow; R['inv0'] = cnt_inv0; R['zh'] = zero_heads
    return R

# ---- 全体 ----
seeds = list(range(s0, s0 + ns))
res = {}
P('# (1596) c181zs read_fslot 結果  生=%s 種=%d〜%d' % (root, s0, s0 + ns - 1))
# 行数の門
import re
ks = {}
for l in open('%s/../keepsum_insraw1591.tsv' % '/'.join([] ) if False else sys.argv[5], encoding='utf-8') if len(sys.argv) > 5 else []:
    c = l.rstrip('\n').split('\t')
    if len(c) > 3 and re.match(r'fslot_s\d+\.tsv$', c[0]): ks[c[0]] = int(c[3])
for s in seeds:
    res[s] = analyze(s)
    exp = ks.get('fslot_s%d.tsv' % s)
    P('rowgate seed %d rows=%d keepsum_newlines-1=%s %s' % (s, res[s]['nrows'], (exp - 1) if exp else 'n/a', 'OK' if exp and exp - 1 == res[s]['nrows'] else ('NG' if exp else '-')))
nat_all = sorted({k[0] for r in res.values() for k in r['net']})
DIAG = ['イギリス', 'フランス', 'プロイセン', 'ドイツ', 'アメリカ', 'ロシア', '日本', '清', 'オスマン']
def nat_match(n):
    return n
P('国の名（fslot_s に居る）:', ' '.join(nat_all))
P('B(κ)＝' + '・'.join('κ=%g:%.3f' % (k, Bk(k)) for k in KAPPAS) + '（BundleRef=%.2f の近似）' % BUNDLE_REF)
decs = sorted({k[1] for r in res.values() for k in r['net']})
def pickn(names):
    return [n for n in nat_all if any(n.startswith(x) or x in n for x in names)]
SEL = pickn(['イギリス', '英', 'フランス', 'プロイセン', 'ドイツ', 'アメリカ', '米', 'ロシア', '露', '日本', '清', 'オスマン'])
P('読む国:', ' '.join(SEL))

P('\n## 問い 1：netMean（工場の層で重み付けした州の平均・10 年の平均）種の中央[最小〜最大]')
P('国\t' + '\t'.join(str(d) for d in decs))
for n in SEL:
    P(n + '\t' + '\t'.join(band([res[s]['net'].get((n, d), float('nan')) for s in seeds]) for d in decs))
P('\n## 問い 1 続き：工場の層の重みで 純収益<0.28 の割合（種の中央）／0.15〜0.2 の割合')
P('国\t' + '\t'.join(str(d) for d in decs))
for n in SEL:
    P(n + '\t' + '\t'.join('%s/%s' % (fm(med([res[s]['netlow'].get((n, d), (float('nan'),) * 2)[0] for s in seeds])), fm(med([res[s]['netlow'].get((n, d), (float('nan'),) * 2)[1] for s in seeds]))) for d in decs))

P('\n## 問い 2：州×10 年の A＝年あたりの席の増え（builtUnits÷B）・L＝年あたりの傷み（傷む場合）・G＝工場の層の年あたりの伸び。国ごとに州の中央値→種の中央')
for kappa in KAPPAS:
    P('\n### κ=%g（傷む場合の A と L・G）  国×10 年  A/L/G（種の中央）' % kappa)
    P('国\t' + '\t'.join(str(d) for d in decs))
    for n in SEL:
        cells = []
        for d in decs:
            vals = []
            for s in seeds:
                dm = res[s]['dec'][(kappa, DEP)]
                xs = [(v['A'], v['L'], v['G'], v['layer']) for (nn, rg, dd), v in dm.items() if nn == n and dd == d and v['layer'] == v['layer'] and v['layer'] > 0 and v['G'] == v['G']]
                if not xs: vals.append((float('nan'),) * 3); continue
                W = sum(x[3] for x in xs)
                vals.append(tuple(sum(x[i] * x[3] for x in xs) / W for i in range(3)))   # 工場の層の重み付き平均
            cells.append('%s/%s/%s' % (fm(med([v[0] for v in vals])), fm(med([v[1] for v in vals])), fm(med([v[2] for v in vals]))))
        P(n + '\t' + '\t'.join(cells))

P('\n## 問い 3：縮む州（傷む場合：10 年の終わりの席＜初めの席）の数と人口（千人）と工場の層・席が人の 3 倍を超える州・投資家の居ない州')
def shrink_stats(kappa, dep, sel=None):
    out = {}
    for d in decs:
        per = []
        for s in seeds:
            dm = res[s]['dec'][(kappa, dep)]
            xs = [v for (nn, rg, dd), v in dm.items() if dd == d and (sel is None or nn in sel)]
            n = len(xs); nsh = [v for v in xs if v['S1'] < v['S0'] - 1e-12]
            lay = sum(v['layer'] for v in xs if v['layer'] == v['layer']); layshr = sum(v['layer'] for v in nsh if v['layer'] == v['layer'])
            pop = sum(v['pop'] for v in nsh if v['pop'] == v['pop'])
            t3 = [v for v in xs if v['slots'] == v['slots'] and v['slots'] > 0 and v['S1'] > 3 * v['slots']]
            t3lay = sum(v['layer'] for v in t3 if v['layer'] == v['layer'])
            stag = [v for v in xs if v['A'] <= 1e-12]
            per.append(dict(n=n, nsh=len(nsh), lay=lay, layshr=layshr, pop=pop, t3=len(t3), t3lay=t3lay, stag=len(stag)))
        out[d] = per
    return out
for kappa in KAPPAS:
    for dep, nm in ((DEP, '傷む'), (0.0, '傷まない')):
        so = shrink_stats(kappa, dep)
        P('\n### κ=%g・%s（全国・種の中央[範囲]）' % (kappa, nm))
        P('10年\t州数\t縮む州数\t縮む州の人口K\t縮む州の工場の層÷全体\t席>3×人 の州数\t席>3×人 の層割合\t席の伸び0の州数')
        for d in decs:
            p = so[d]
            P('%d\t%s\t%s\t%s\t%s\t%s\t%s\t%s' % (d, band([x['n'] for x in p]), band([x['nsh'] for x in p]), band([x['pop'] for x in p]),
                band([x['layshr'] / x['lay'] if x['lay'] > 0 else float('nan') for x in p]),
                band([x['t3'] for x in p]), band([x['t3lay'] / x['lay'] if x['lay'] > 0 else float('nan') for x in p]), band([x['stag'] for x in p])))
P('\n### 国別の縮む州（κ=1.5・傷む場合）：縮む州の工場の層の割合 種の中央／縮む州数 種の中央')
P('国\t' + '\t'.join(str(d) for d in decs))
for n in SEL:
    so = shrink_stats(1.5, DEP, {n})
    P(n + '\t' + '\t'.join('%s/%s' % (fm(med([x['layshr'] / x['lay'] if x['lay'] > 0 else float('nan') for x in so[d]])), fm(med([x['nsh'] for x in so[d]])))  for d in decs))
P('\n### 投資家の居ない州（10 年の終わりの四半期・種の中央[範囲]）：州数／居ない州数／居ない州の人口K')
P('国\t' + '\t'.join(str(d) for d in decs))
for n in SEL:
    P(n + '\t' + '\t'.join('%s/%s/%s' % (fm(med([res[s]['inv0'].get((n, d), [float('nan')] * 3)[0] for s in seeds])), fm(med([res[s]['inv0'].get((n, d), [float('nan')] * 3)[1] for s in seeds])), fm(med([res[s]['inv0'].get((n, d), [float('nan')] * 3)[2] for s in seeds]))) for d in decs))

# 規則 R1・R2
P('\n## 規則（事前登録 R1〜R3）の適用')
def r1(kappa):
    so = shrink_stats(kappa, DEP); vs = []
    for d in decs:
        if d < 1850: continue
        for s_i in range(len(seeds)): pass
    per_seed = []
    for i in range(len(seeds)):
        a = sum(so[d][i]['layshr'] for d in decs if d >= 1850); b = sum(so[d][i]['lay'] for d in decs if d >= 1850)
        per_seed.append(a / b if b > 0 else float('nan'))
    return per_seed
for kappa in KAPPAS:
    v = r1(kappa); P('R1 κ=%g：1850〜1950 の縮む州の工場の層の割合（層の重みでまとめた・種ごと）中央 %s 範囲 %s → %s' % (kappa, fm(med(v)), '〜'.join(fm(x) for x in rng(v)), '減価 0 で始める' if med(v) > 0.25 else '傷ませる'))
so = shrink_stats(1.5, 0.0)
v2 = []
for i in range(len(seeds)):
    a = sum(so[d][i]['t3lay'] for d in decs if d >= 1900); b = sum(so[d][i]['lay'] for d in decs if d >= 1900)
    v2.append(a / b if b > 0 else float('nan'))
P('R2 κ=1.5・傷まない・1900〜1950：席が人の 3 倍を超える州の工場の層の割合 中央 %s 範囲 %s → %s' % (fm(med(v2)), '〜'.join(fm(x) for x in rng(v2)), '見張りを記録で置く' if med(v2) > 0.10 else '見張りは置かない'))
gr = [x for s in seeds for x in res[s]['grow']]
P('R2 の見張りの値（傷まない・κ=1.5）：四半期あたりの席の伸びの比（州・S>1 の行）  p50=%s p99=%s p99.9=%s 最大=%s 件数=%d' % (fm(pct(gr, .5)), fm(pct(gr, .99)), fm(pct(gr, .999)), fm(max(gr) if gr else float('nan')), len(gr)))
# 問い 4
P('\n## 問い 4：頭数 0 の工場（数えられない）')
P('fslot_s は州の和＝nFactories と headsSum だけ。工場ごとの頭数の列は fslot_s にも factory_s にも無い → 頭数 0 の工場の割合は〈数えられない〉。')
P('下限（州の単位）：10 年の終わりの四半期の nFactories のうち headsSum≤0 の州にある工場の割合（1850〜・種の中央[範囲]）')
zs = [sum(res[s]['zh'][d][0] for d in res[s]['zh']) / max(1e-12, sum(res[s]['zh'][d][1] for d in res[s]['zh'])) for s in seeds]
P('  下限＝%s' % band(zs))
fi = []
for s in seeds:
    a = b = 0.0
    for ix, r in rows('%s/factory_s%d.tsv' % (root, s)):
        if int(r[ix['year']]) >= 1850 and int(r[ix['quarter']]) % 4 == 3:   # factory_s の quarter は通し番号（年の最後の四半期の行）
            a += fnum(r[ix['factoryIdleCount']]); b += fnum(r[ix['factoryCount']])
    fi.append(a / b if b > 0 else float('nan'))
P('factory_s の factoryIdleCount÷factoryCount（1850〜・各年の最後の四半期の行・休んでいる工場・頭数 0 と同じ物ではない）＝%s' % band(fi))
zlow = med(zs)
P('R3：下限 %s → %s' % (fm(zlow), '頭数 0 の Scale へ 0 を代入＋盤面の試験を挙動の線に入れる（優先）' if zlow >= 0.01 else '0 の代入を既定とする（試験の優先度は低い）'))

# 問い 5
P('\n## 問い 5：fslot_s の builtUnits と cons_s の builtUnitsPerMonth×monthsCount（州×四半期・tier を足す）')
for s in seeds:
    fs = {}
    for ix, r in rows('%s/fslot_s%d.tsv' % (root, s)):
        fs[(r[ix['nation']], r[ix['region']], int(r[ix['year']]), int(r[ix['quarter']]))] = fnum(r[ix['builtUnits']])
    cs = collections.defaultdict(float); ncs = 0
    for ix, r in rows('%s/cons_s%d.tsv' % (root, s)):
        k = (r[ix['nation']], r[ix['region']], int(r[ix['year']]), int(r[ix['quarter']]))
        v = fnum(r[ix['builtUnitsPerMonth']]) * fnum(r[ix['monthsCount']])
        if v == v: cs[k] += v
        ncs += 1
    both = [k for k in cs if k in fs and k[0] in SEL]
    mx = 0.0; nbad = 0; sf = sc = 0.0; only_f = sum(1 for k in fs if k not in cs and fs[k] > 0 and k[0] in SEL); only_c = sum(1 for k in cs if k not in fs and cs[k] > 0 and k[0] in SEL)
    for k in both:
        a, b = fs[k], cs[k]; sf += a; sc += b
        rel = abs(a - b) / max(1e-9, abs(a), abs(b)) if (a or b) else 0.0
        if rel > 1e-6: nbad += 1
        mx = max(mx, rel)
    P('seed %d：cons_s 行 %d・突き合わせた州×四半期 %d・相対差>1e-6 の件数 %d・最大の相対差 %s・Σfslot=%s Σcons=%s・fslot のみ(>0) %d・cons のみ(>0) %d' % (s, ncs, len(both), nbad, fm(mx), fm(sf), fm(sc), only_f, only_c))

P('\n## 予言の帯（挙動の線の事前登録の材料・記録＝門にしない）κ=1.5・傷む場合・10 年の終わり')
P('席÷人＝S1÷slotsIfPlaced（工場の層の重み付き平均）の種の中央[範囲]')
P('国\t' + '\t'.join(str(d) for d in decs if d >= 1800))
def ratio_band(n, d, kappa, dep):
    vs = []
    for s in seeds:
        xs = [v for (nn, rg, dd), v in res[s]['dec'][(kappa, dep)].items() if nn == n and dd == d and v['slots'] == v['slots'] and v['slots'] > 0 and v['layer'] == v['layer'] and v['layer'] > 0]
        W = sum(v['layer'] for v in xs)
        vs.append(sum(v['S1'] / v['slots'] * v['layer'] for v in xs) / W if W > 0 else float('nan'))
    return vs
for n in SEL:
    P(n + '\t' + '\t'.join(band(ratio_band(n, d, 1.5, DEP)) for d in decs if d >= 1800))
P('\n席の 10 年の伸び（S1÷S0−1・州の席の和でまとめる・傷む場合・κ=1.5・種の中央[範囲]）')
P('国\t' + '\t'.join(str(d) for d in decs if d >= 1800))
for n in SEL:
    cells = []
    for d in decs:
        if d < 1800: continue
        vs = []
        for s in seeds:
            xs = [v for (nn, rg, dd), v in res[s]['dec'][(1.5, DEP)].items() if nn == n and dd == d]
            a = sum(v['S0'] for v in xs); b = sum(v['S1'] for v in xs)
            vs.append(b / a - 1 if a > 0 else float('nan'))
        cells.append(band(vs))
    P(n + '\t' + '\t'.join(cells))
