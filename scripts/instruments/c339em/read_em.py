"""(2204) c339em 記録する世界の数の読み手（門ではない）。
使い方：python -I -X utf8 read_em.py <計器の生のフォルダ> [種の番号,…]
計器の列だけから作る（エンジンの関数を呼ばない）。
推し＝禁輸の印の計器は無いので、〈挑発の内訳が前の四半期より増えた時に印が付き、終戦と従属の成立で消える〉を tensionwhy・wars・dep から組む。
      挑発の内訳は冷めた分だけ減るので、同じ四半期に冷めた分に隠れた挑発は落ちる＝下の側の推し。印を消した後の生では〈挑発の組〉と読む。
母集合の限り：tensionwhy は〈片方が列強で、緊張 1 以上の組〉しか書かない＝中堅どうし・小国どうしの挑発は 1 件も数えていない（組と国の数は少ない側、印ありの率は高い側に出る）。
      順位が動いて表から消えた組が戻ると、前の値が無いので新しい挑発と数える（多い側の誤り）。落ちた大きさは生から分からない。世界全体の数として引かない。
      〈交戦だけ〉の列は wars と trroute からこの台本が組む＝エンジンの率ではない。印が残っていても同じ値になるので、線が効いた証拠に使わない（交戦の重みの記録）。
率の推し：国の比重＝0.15＋0.10×(国境越えの額÷世界平均)（trroute・10 年おき・上位の組だけ）。失う分＝交戦または印の相手の比重の割合。封じ込めと 0.1 の守りは入れない。"""
import sys, os, re, collections as C
d = sys.argv[1]
def rd(t, s):
    with open(os.path.join(d, f'{t}_s{s}.tsv'), encoding='utf-8') as f:
        h = {k: i for i, k in enumerate(f.readline().rstrip('\r\n').split('\t'))}
        for l in f: yield h, l.rstrip('\r\n').split('\t')
def F(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if v == v else 0.0
seeds = sorted(int(m[1]) for m in (re.fullmatch(r'tensionwhy_s(\d+)\.tsv', f) for f in os.listdir(d)) if m)
if len(sys.argv) > 2: seeds = [s for s in seeds if s in {int(x) for x in sys.argv[2].split(',')}]
if not seeds: print('tensionwhy の生が無い'); sys.exit(2)
key = lambda a, b: (a, b) if a < b else (b, a)
YS = list(range(1790, 1951, 10)); pairs = C.defaultdict(list); acc = C.defaultdict(list); epi = {}; tot = C.defaultdict(list); wn = []
for s in seeds:
    wars = [(key(r[h['sideA']], r[h['sideB']]), int(r[h['q']]), int(r[h['q']]) + F(r[h['months']]) / 3) for h, r in rd('wars', s)]
    wn.append(len(wars))
    clr = C.defaultdict(list)
    for p, a, z in wars: clr[int(z)].append(p)
    for h, r in rd('dep', s):
        if r[0] == '1' and r[h['dependent']]: clr[int(r[h['month']]) // 3].append(key(r[h['suzerain']], r[h['dependent']]))
    prov = C.defaultdict(dict)
    for h, r in rd('tensionwhy', s): prov[(int(r[0]) - 1783) * 4 + int(r[1])][key(r[2], r[3])] = F(r[h['Provocation']])
    val = C.defaultdict(C.Counter); cross = C.Counter()
    for h, r in rd('trroute', s):
        if r[3] != r[4]:
            v = F(r[h['valueGoldPerYear']]); val[int(r[0])][r[3]] += v; val[int(r[0])][r[4]] += v; cross[int(r[0])] += v
    nat = C.defaultdict(set)
    for h, r in rd('scalars', s): nat[int(r[0])].add(r[h['nation']])
    last = max(nat); at_q = {min((y - 1783) * 4 + 3, last): y for y in YS}   # 年の末の四半期（走りの終わりは最後の四半期）
    mark = set(); prev = {}
    for q in range(0, last + 1):
        cur = prov.get(q, {})
        for p, v in cur.items():
            if v > prev.get(p, 0.0) + 0.05: mark.add(p)
        for p in clr.get(q, ()): mark.discard(p)
        prev = cur
        if q in at_q:
            y = at_q[q]
            N = nat[q]; at = {p for p, a, z in wars if a <= q < z}
            live = {p for p in mark if p[0] in N and p[1] in N and p not in at}
            t = sum(val[y].values()); w = {n: 0.15 + (0.10 * val[y][n] / t * len(N) if t else 0) for n in N}; S = sum(w.values())
            lw = C.Counter(); lm = C.Counter()
            for a, b in at:
                if a in N and b in N: lw[a] += w[b]; lw[b] += w[a]
            for a, b in live: lm[a] += w[b]; lm[b] += w[a]
            pairs[y].append(len(live)); hit = [n for n in N if lm[n] > 0]
            acc[y].append((sum(1 - (lw[n] + lm[n]) / (S - w[n]) for n in N) / len(N), sum(1 - lw[n] / (S - w[n]) for n in N) / len(N), min((1 - (lw[n] + lm[n]) / (S - w[n]) for n in N)), min(1 - lw[n] / (S - w[n]) for n in N), len(hit)))
            tot[y].append(cross[y])
    e = C.Counter(); dk = 0.0
    for h, r in rd('epi', s): e[(r[h['quarter']], r[h['nation']], r[h['origin']])] += 1; dk += F(r[h['deadK']])
    o = C.Counter(k[2] for k in e); epi[s] = (dict(sorted(o.items())), dk / 1000)
m = lambda v: sum(v) / len(v)
print('年\t印のある組（平時・平均）\t種ごと\t率の平均（印あり）\t率の平均（交戦だけ）\t最も低い国の率（印あり）\t同（交戦だけ）\t印に当たる国の数\t国境越えの額（平均）')
for y in YS:
    if pairs[y]: a = acc[y]; print(y, '%.1f' % m(pairs[y]), '・'.join(map(str, pairs[y])), *('%.4f' % m([x[i] for x in a]) for i in range(4)), '%.1f' % m([x[4] for x in a]), '%.0f' % m(tot[y]), sep='\t')
for y in (1850, 1900, 1950): print('国境越えの額（種ごと・万）', y, '・'.join('%.1f' % (x / 1e4) for x in tot[y]))
print('戦争の数', '・'.join(map(str, wn)))
print('疫病（国×四半期の件数を起こりの別に・死者 百万人）')
for s, (o, k) in epi.items(): print(s, o, '%.2f' % k, sep='\t')
