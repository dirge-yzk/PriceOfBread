# (2223) c343cg の読み手：清の開幕の聖職者を約 100 万人にした後の、清の世界の数（種 1〜10）。
# 使い方：python -I -X utf8 read_cg.py <腕の生> <基準の生> [<腕の木> <基準の木>]（基準だけを見る時は同じ道を 2 回）
# 終了：0＝読めた／2＝決められない（線の量が 0 種なら何も印字せず 2・十分の一税の受け取りの行だけが 0 本ならほかの線と記録を印字してから 2）。自己試験は selftest_cg.py。
# 十分の一税の受け取り：flow_s の聖職者（classId 6）の Fiscal.cs の行のうち、sourceLine がその生を作った木の Fiscal.cs の十分の一税の移し方の行に当たる物だけ（kind は give か giveIncome＝(2401) より前は giveIncome・後は give）。
#   木は省くとこのリポジトリの今の木＝m2405 以降の生。それより前の生は、その回の Fiscal.cs を含む木（git show で取り出した写しの根）を渡す。
# 年の値＝その年の最初の四半期の末（人数・貯蓄・稼ぎ・識字・就学）か、その年の値（教育の作った量・値段・教える割合）。
# 種は対にしない。種ごとの値と、差÷幅（両側 5%・自由度 18・t＝2.101）を並べる。
# 世界の数の線（10 種だけ・腕の前に決めた・破れても記録の先頭に書いて採る）は LINES。ほかは記録。
import sys, math, collections
A, B = sys.argv[1], sys.argv[2]
import os
_HERE = os.path.dirname(os.path.abspath(__file__))
_ROOT = os.path.normpath(os.path.join(_HERE, '..', '..', '..'))
SRC = {A: sys.argv[3] if len(sys.argv) > 3 else _ROOT, B: sys.argv[4] if len(sys.argv) > 4 else (sys.argv[3] if len(sys.argv) > 3 and A == B else _ROOT)}
def tithe_line(root):
    # 十分の一税の移し方の行（その木の Fiscal.cs でただ 1 本・route_anchors.tsv の〈十分の一税(大衆→聖職者)〉と同じ行）
    ls = open(os.path.join(root, 'PriceOfBread.SimCore', 'Fiscal.cs'), encoding='utf-8-sig').read().split('\n')
    hit = [i + 1 for i, x in enumerate(ls) if 'titheCollected = World.Transfer(' in x and 'fromWeights: titheClaim' in x]
    if len(hit) != 1: raise SystemExit(f'十分の一税の移し方の行が {len(hit)} 本（{root}）')
    return hit[0]
SD = range(1, 11); QN = '清'
YS = [1783, 1790, 1800, 1820, 1830, 1840, 1850, 1870, 1900]
LINES = [('聖職者（千人）', 1800, 0.45), ('聖職者（千人）', 1830, 0.60), ('教育の作った量・計', 1800, 0.70)]   # 10 種の平均が基準の平均のこの倍を下回る
def fl(x):
    try: return float(x)
    except ValueError: return float('nan')
def rows(d, t, s, want, key=QN):
    with open(f'{d}/{t}_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(w) for w in want]
        for l in f:
            if key in l:
                v = l.rstrip('\r\n').split('\t'); yield [v[i] if i < len(v) else '' for i in ix]
TL = {A: tithe_line(SRC[A]), B: tithe_line(SRC[B])}
def load(d):
    R = collections.defaultdict(dict)
    for s in SD:
        for t, n, y, c, z, sv, e in rows(d, 'class', s, ['time', 'nation', 'year', 'className', 'sizeK', 'savingsStock', 'earnedPerMonth']):
            if n != QN or t[0] != 'q' or int(t[1:]) % 4 or int(y) not in YS: continue
            y = int(y); z, sv, e = fl(z), fl(sv), fl(e); R['国の貯蓄（百万）', y][s] = R['国の貯蓄（百万）', y].get(s, 0) + sv / 1e6
            if c == '聖職者':
                R['聖職者（千人）', y][s] = z; R['聖職者の貯蓄（百万）', y][s] = sv / 1e6
                R['聖職者 1 人の月の稼ぎ（千人あたり）', y][s] = e / z if z > 0 else float('nan')
            if c == '教師': R['教師（千人）', y][s] = z; R['教師 1 人の月の稼ぎ（千人あたり）', y][s] = e / z if z > 0 else float('nan')
            if c == '商人': R['商人（千人）', y][s] = z
        for q, n, c, k, f, ln, v in rows(d, 'flow', s, ['quarter', 'nation', 'classId', 'kind', 'sourceFile', 'sourceLine', 'amountPerMonth'], '\tFiscal.cs\t'):
            y = 1783 + int(q) // 4   # 聖職者が受け取る十分の一税の行だけ（聖職者へのほかの払い＝給付・利子ほかを混ぜない）
            if n == QN and c == '6' and k in ('give', 'giveIncome') and ln == str(TL[d]) and int(q) % 4 == 0 and y in YS: R['十分の一税の受け取り（月）', y][s] = R['十分の一税の受け取り（月）', y].get(s, 0) + fl(v)
        ed = collections.defaultdict(float)
        for y, n, g, r, o, c in rows(d, 'recipeout', s, ['year', 'nation', 'good', 'recipe', 'outputSum', 'capacitySum']):
            if n == QN and g == '教育' and int(y) in YS:
                y = int(y); ed[y] += fl(o); church = r == '教会の学校'
                R['教育の作った量・聖職者' if church else '教育の作った量・教師', y][s] = fl(o)
                if fl(c) > 0: R['教える割合・聖職者' if church else '教える割合・教師', y][s] = fl(o) / fl(c)
        for y, v in ed.items(): R['教育の作った量・計', y][s] = v
        for y, n, g, p, m in rows(d, 'pcost', s, ['year', 'nation', 'good', 'priceDemW', 'demandQty']):
            if n == QN and g == '教育' and y.isdigit() and int(y) in YS: R['教育の値段', int(y)][s] = fl(p); R['教育の注文', int(y)][s] = fl(m)
        for sc, q, n, f, li in rows(d, 'pop', s, ['scope', 'quarter', 'nation', 'nEduFillShare', 'nEduLitShare']):
            y = 1783 + int(q) // 4
            if sc == 'N' and n == QN and int(q) % 4 == 0 and y in YS: R['就学（教育の充足）', y][s] = fl(f); R['識字', y][s] = fl(li)
        for q, y, n, g, r, p, dt, pk in rows(d, 'nation', s, ['quarter', 'year', 'nation', 'nominalGdpPerYear', 'realGdpPerYear', 'priceLevel', 'directTaxNetMeanPerMonth', 'totalPopulationK']):
            if n == QN and int(q) % 4 == 0 and int(y) in YS:
                y = int(y); R['年の名目 GDP（百万）', y][s] = fl(g) / 1e6; R['年の実質 GDP（百万）', y][s] = fl(r) / 1e6; R['物価', y][s] = fl(p)
                R['直接税÷年 GDP', y][s] = 12 * fl(dt) / fl(g) if fl(g) > 0 else float('nan'); R['総人口（百万人）', y][s] = fl(pk) / 1e3
        for m, n, t in rows(d, 'fiscal', s, ['monthIndex', 'nation', 'treasuryEndStock']):
            y = 1783 + (int(m) - 1) // 12
            if n == QN and (int(m) - 1) % 12 == 2 and y in YS: R['国庫（百万）', y][s] = fl(t) / 1e6
        for t, n, *v in rows(d, 'opening', s, ['time', 'nation'] + [f'classK{i}' for i in (0, 5, 6, 7, 12)] + ['popK', 'nominalGdpPerYear', 'treasuryOverRevenueMonth']):
            if n == QN and t in ('built', 'opened'):
                for k, x in zip(('貴族', '兵士', '聖職者', '教師', '使用人', '総人口', '年の名目 GDP', '国庫÷歳入（月）'), v): R[f'開幕 {k}', t][s] = fl(x)
    for y in YS:
        for s, v in R['十分の一税の受け取り（月）', y].items(): R['十分の一税の 1 人あたり（千人あたり・月）', y][s] = v / R['聖職者（千人）', y][s]
    for y in YS:
        for s, v in R['総人口（百万人）', y].items(): R['聖職者÷総人口（%）', y][s] = R['聖職者（千人）', y].get(s, float('nan')) / (v * 1e3) * 100
    for t in ('built', 'opened'):
        for s, v in R['開幕 総人口', t].items(): R['開幕 聖職者÷総人口（%）', t][s] = R['開幕 聖職者', t].get(s, float('nan')) / v * 100
    return R
def st(d):
    v = [x for x in d.values() if x == x]
    if not v: return float('nan'), float('nan'), 0
    m = sum(v) / len(v); return m, sum((x - m) ** 2 for x in v) / max(1, len(v) - 1), len(v)
a = load(A); b = a if A == B else load(B)
# (2411)(2415) 線の量（LINES）の行が 0 種なら、割れないので理由を書いて 2（決められない）で終わる。十分の一税の受け取りの行が 0 本の時は、ほかの線と記録を最後まで印字してから 2 で終わる（受け取りの行だけが欠けた生でも、ほかの数は読める）
_bad = [f'{w}の{k} {y} 年が 0 種' for w, r in (('腕', a), ('基準', b)) for k, y, _ in LINES if st(r[k, y])[2] == 0]
_tb = [f'{w}の十分の一税の受け取りの行が 0 本（Fiscal.cs の行 {TL[d]}・生 {d}）' for w, d, r in (('腕', A, a), ('基準', B, b)) if not r['十分の一税の受け取り（月）', YS[0]] and not any(r['十分の一税の受け取り（月）', y] for y in YS)]
if _bad:
    print('決められない：' + '／'.join(dict.fromkeys(_bad))); sys.exit(2)
print(f'腕 {A} 基準 {B} 種 1〜10・清')
for k, y, lim in LINES:
    ma, mb, vb = st(a[k, y])[0], *st(b[k, y])[:2]
    print(f'線（世界の数） {k} {y} 平均 {ma:.0f} 基準 {mb:.0f} 比 {ma/mb:.2f}（線 {lim} 倍未満・見分けられる最小の変化 {2.963*math.sqrt(vb/5)/mb:.3f} 倍）{"通る" if ma < lim * mb else "破れ"}・種ごと ' + ' '.join(f'{a[k, y].get(s, float("nan")):.0f}' for s in SD))
seen = []
for k, _ in list(a) + list(b):
    if k not in seen: seen.append(k)
for k in seen:
    for y in (('built', 'opened') if k.startswith('開幕') else YS):
        if (k, y) not in a and (k, y) not in b: continue
        ma, va, na = st(a.get((k, y), {})); mb, vb, nb = st(b.get((k, y), {}))
        w = 2.101 * math.sqrt(va / na + vb / nb) if na and nb else float('nan')
        v = [x for x in a.get((k, y), {}).values() if x == x]
        print(f'記録 {k} {y} {ma:.4g}/{mb:.4g} 比 {ma/mb if mb else float("nan"):.2f} 差 {ma-mb:.3g} 幅 {w:.3g}{" *" if abs(ma-mb) > w else ""}・種の幅 {min(v):.4g}〜{max(v):.4g}（{na} 種）' if v else f'記録 {k} {y} 行なし/{mb:.4g}')
if _tb:
    print('決められない：' + '／'.join(dict.fromkeys(_tb)) + '（ほかの線と記録は上に印字した）'); sys.exit(2)
