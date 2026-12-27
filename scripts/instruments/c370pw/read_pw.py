# (2355) c370pw の読み手（世界の値段の平均）。読むだけ・エンジンの関数は呼ばない
# python -I -X utf8 read_pw.py <計器の生の置き場> [<もう 1 つ> …]   例: D:/PoB_work/keep_2349/base_ins D:/PoB_work/keep_2349/a11
# (1) trstat_s の P 行（12 の財・年 1 回）：世界の値段÷参照の値段。旧の切り（0.1 倍・10 倍）ちょうどの行・その外の行の数
# (2) pcost_s（10 年ごと）から紙で作る〈量で重くした平均〉＝(Σ需要×国の値段×為替＋Σ産出×産出で重くした金建ての値段)÷(Σ需要＋Σ産出)。
#     為替は同じ国×年の unitCostCapWGold÷unitCostCapW。道のつながらない州も入り、断面の時点も清算の前でない＝近い値
# (1b) 0.1 倍・10 倍・参照ちょうど（1.0 倍）の行を、財・年代と、直前の pcost_s の断面の世界の量（需要＋産出）が 0 か・1 未満か・1 以上かで分ける。
#     量の和が 0 の財は新しい形では前の値（1 度も量が無ければ参照の値段）で止まる＝〈0.1 倍ちょうど〉が〈参照ちょうど〉へ移っただけの行を、直ったと読まない
# (3) aib_s の国営の着工の数（種ごと・財ごと）
import sys, glob, re, collections, statistics as st


def seeds(d, t):
    return sorted(glob.glob(f'{d}/{t}_s*.tsv'), key=lambda x: int(re.search(r's(\d+)\.', x)[1]))


def fl(x):
    try:
        v = float(x)
    except ValueError:
        return None
    return v if v == v and abs(v) < 1e300 else None


def lines(f):
    for L in open(f, encoding='utf-8-sig'):
        yield L.rstrip('\r\n').split('\t')


for d in sys.argv[1:]:
    print('##', d)
    P = {}; by = collections.defaultdict(list); ref = {}; n = lo = hi = below = above = one = 0; hits = []
    for f in seeds(d, 'trstat'):
        s = int(re.search(r's(\d+)\.', f)[1])
        for c in lines(f):
            if c[0] != 'P' or c[17] in ('労働力', '高度労働力'):
                continue
            p, r = fl(c[18]), fl(c[19])
            if p is None or not r:
                continue
            x = p / r; ref[c[17]] = r; P[s, int(c[1]), c[17]] = x; by[c[17]].append(x); n += 1
            if abs(x / 0.1 - 1) < 1e-8: lo += 1
            elif abs(x / 10 - 1) < 1e-8: hi += 1
            elif x < 0.1: below += 1
            elif x > 10: above += 1
            k = '0.1 倍' if abs(x / 0.1 - 1) < 1e-8 else '10 倍' if abs(x / 10 - 1) < 1e-8 else '参照' if abs(x - 1) < 1e-8 else ''
            if k: hits.append((k, c[17], s, int(c[1]))); one += k == '参照'
    print(f'(1) 財×年 {n}・0.1 倍ちょうど {lo}・10 倍ちょうど {hi}・0.1 倍より下 {below}・10 倍より上 {above}・参照ちょうど {one}')
    for g, v in by.items():
        v.sort(); print(f'    {g}\t最小 {v[0]:.4g}\t中央 {v[len(v)//2]:.4g}\t最大 {v[-1]:.4g}')
    v = sorted(x for (_, y, g), x in P.items() if g == '機関車' and y >= 1840)   # (1c) 量の在る年代だけ＝参照の値段で止まった行を混ぜない
    if v: print(f'(1c) 機関車 1840 年から後 {len(v)} 行・中央 {v[len(v)//2]:.4g}・下から 1 割 {v[len(v)//10]:.4g}・上から 1 割 {v[-1-len(v)//10]:.4g}')
    ratio = collections.defaultdict(list); out = collections.Counter(); tot = 0; Q = {}
    for f in seeds(d, 'pcost'):
        s = int(re.search(r's(\d+)\.', f)[1]); fx = {}; rows = []; h = None
        for c in lines(f):
            if h is None:
                h = {k: i for i, k in enumerate(c)}; continue
            v = {k: fl(c[h[k]]) for k in ('demandQty', 'unitCostCapW', 'unitCostCapWGold', 'priceDemW', 'srcProdQty', 'srcPriceProdWGold')}
            k = (c[0], c[1]); rows.append((k, c[2], v))
            if v['unitCostCapW'] and v['unitCostCapWGold']:
                fx.setdefault(k, v['unitCostCapWGold'] / v['unitCostCapW'])
        A = collections.defaultdict(lambda: [0.0, 0.0])
        for k, g, v in rows:
            a = A[int(k[0]), g]; e = fx.get(k)
            if v['demandQty'] and v['priceDemW'] and e:
                a[0] += v['demandQty'] * v['priceDemW'] * e; a[1] += v['demandQty']
            if v['srcProdQty'] and v['srcPriceProdWGold']:
                a[0] += v['srcProdQty'] * v['srcPriceProdWGold']; a[1] += v['srcProdQty']
        for (y, g), (a, b) in A.items():
            Q[s, y, g] = b
            if b > 0 and g in ref:
                x = a / b / ref[g]; tot += 1; out['下' if x < 0.1 else '上' if x > 10 else '内'] += 1
                if (s, y, g) in P: ratio[g].append((P[s, y, g], x))
    ys = sorted({y for _, y, _ in Q}); cls = collections.defaultdict(collections.Counter); dec = collections.defaultdict(collections.Counter)
    for k, g, s, y in hits:
        b = [z for z in ys if z <= y]; q = Q.get((s, b[-1], g), 0.0) if b else None
        cls[k, g]['断面なし' if q is None else '量 0' if q <= 0 else '量 1 未満' if q < 1 else '量 1 以上'] += 1; dec[k, g][y // 10 * 10] += 1
    print(f'(1b) 断面の年 {ys[0]}〜{ys[-1]}（{len(ys)} 個）')
    for k in sorted(cls):
        print(f'    {k[0]}ちょうど\t{k[1]}\t{sum(cls[k].values())}\t' + '・'.join(f'{a} {b}' for a, b in cls[k].most_common()) + '\t' + ' '.join(f'{a}年代 {b}' for a, b in sorted(dec[k].items())))
    print(f'(2) 紙の平均（10 年ごと・同じ 12 の財）財×年 {tot}・0.1 倍より下 {out["下"]}・10 倍より上 {out["上"]}')
    for g, v in ratio.items():
        q = sorted(b / a for a, b in v)
        print(f'    {g}\t本 {len(v)}\t紙÷表 下から 1 割 {q[len(q)//10]:.3g}・中央 {q[len(q)//2]:.3g}・上から 1 割 {q[-1-len(q)//10]:.3g}\t紙の÷参照の中央 {st.median(b for a, b in v):.3g}')
    per = []; goods = collections.Counter()
    for f in seeds(d, 'aib'):
        h = None; t = 0
        for c in lines(f):
            if h is None:
                h = (c.index('startedCount'), c.index('startedGoods')); continue
            t += fl(c[h[0]]) or 0
            for q in c[h[1]].split(';'):
                if ':' in q:
                    a, b = q.rsplit(':', 1); goods[a] += int(b)
        per.append(int(t))
    print('(3) 国営の着工（種ごと）', per, f'平均 {sum(per)/max(1, len(per)):.1f}')
    print('    財ごと（多い順）', '・'.join(f'{a} {b}' for a, b in goods.most_common(20)))
    print('    旧の切りに張り付いていた財', '・'.join(f'{g} {goods[g]}' for g in ('原油', '線路', '機関車', '帆船')))
