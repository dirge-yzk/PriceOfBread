# (1467) c158is 読むだけ：根の読み（ポンプの出どころ・時代・資本家の崩れとの前後）。引数 <raw（使わない）> <out> <種の始め> <種の終わり>
import sys, csv, os, collections, statistics as st
raw, out, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
def f(x):
    try: return float(x)
    except Exception: return float('nan')
W = collections.defaultdict(lambda: collections.defaultdict(float))     # 10 年ごとの世界の和（金建て）
D = collections.defaultdict(list)                                        # 不信の逆算（計器の 9 国）
NS = collections.defaultdict(lambda: collections.defaultdict(list))      # 国×種の年ごと
rep0 = collections.defaultdict(lambda: [0, 0])
for s in range(s0, s1 + 1):
    for x in csv.DictReader(open(os.path.join(out, f'join_s{s}.tsv'), encoding='utf-8', newline=''), delimiter='\t'):
        y = int(x['year']); dec = y // 10 * 10; fx = f(x['fx']); n = x['nation']
        a = W[dec]; a['nq'] += 1
        fci = f(x['fci']); g = f(x['gdpY']); inv = f(x['invSav']); aft = f(x['invSavAfter'])
        a['fci'] += fci * fx; a['gdpY'] += g * fx if g == g else 0
        a['divReq'] += f(x['divReq']) * fx; a['divPaid'] += f(x['divPaid']) * fx
        fr = f(x['flightReq']); a['flReq'] += (fr if fr == fr else 0) * fx
        wd = f(x['writeDown']); a['wd'] += (wd if wd == wd else 0) * fx
        if inv > 0: a['pos'] += 1; a['empt'] += 1 if aft <= 1e-9 * inv else 0
        ee = f(x['eliteEarnedM'])
        if ee == ee: a['eliteEarnQ'] += 3 * ee * fx; a['divReqCls'] += f(x['divReq']) * fx + (fr if fr == fr else 0) * fx
        if x['flow9'] == '1':
            v89 = f(x['fl_Cap89']); v105 = f(x['fl_Cap105']); v96 = f(x['fl_Cap96']); v157 = f(x['fl_Cap157'])
            a['f9_89'] += -3 * v89 * fx if v89 == v89 else 0
            a['f9_157'] += -3 * v157 * fx if v157 == v157 else 0
            if y >= 1870:
                t89 = -3 * v89 if v89 == v89 else 0.0
                base = inv + (-3 * v105 if v105 == v105 else 0) + t89          # 逃避の前の貯蓄の近似（:96 の受け取りの時点は分けられない）
                if base > 0: D[n].append(t89 / (0.05 * base))
        NS[(n, s)][y].append((inv, aft, f(x['capK']), fci, g))
        if y >= 1870:
            l = f(x['loans']); r = f(x['repCap'])
            if l == l: rep0[(n, s)][0] += 1; rep0[(n, s)][1] += 1 if (r == r and r <= 1e-9 and l > 1e-9) else 0
with open(os.path.join(out, 'q3_world_decade.tsv'), 'w', encoding='utf-8', newline='') as o:
    o.write('decade\tnationQuarters\tfciOverGdpY\tdivReqOverGdp\tdivPaidOverGdp\tflightReqOverGdp\twriteDownOverGdp\temptShareOfPos\tflow9_domFlight89_gold\tflow9_returnSupply157_gold\tsinkReqOverEliteEarn_classRows\n')
    for dec in sorted(W):
        a = W[dec]; gq = a['gdpY'] / 4
        o.write('\t'.join([str(dec), str(int(a['nq']))] + [f'{v:.4g}' for v in (a['fci'] / a['gdpY'] if a['gdpY'] else 0, a['divReq'] / gq if gq else 0, a['divPaid'] / gq if gq else 0, a['flReq'] / gq if gq else 0, a['wd'] / gq if gq else 0,
                                                                              a['empt'] / a['pos'] if a['pos'] else 0, a['f9_89'], a['f9_157'], a['divReqCls'] / a['eliteEarnQ'] if a['eliteEarnQ'] else 0)]) + '\n')
with open(os.path.join(out, 'q3_roots.txt'), 'w', encoding='utf-8') as o:
    o.write('不信の逆算（計器の 9 国・1870〜1950・:89 の額÷(0.05×逃避の前の貯蓄の近似)・1 が上限）\n')
    for n in sorted(D):
        v = sorted(D[n]); o.write(f'  {n}\tn={len(v)}\tmed={st.median(v):.3f}\tp90={v[int(0.9 * len(v))]:.3f}\tshare>0.5={sum(1 for z in v if z > 0.5) / len(v):.3f}\tshare=0={sum(1 for z in v if z <= 0) / len(v):.3f}\n')
    c = sum(1 for k, v in rep0.items() if v[0] >= 300); h = sum(1 for k, v in rep0.items() if v[0] >= 300 and v[1] >= 0.5 * v[0]); z = sum(1 for k, v in rep0.items() if v[0] >= 300 and v[1] > 0)
    o.write(f'返せる額の上限が 0 で与信の残高が正の四半期（1870〜1950）：国×種 {c} のうち、半分以上の四半期で起きる {h}・1 回でも起きる {z}\n')
    # 空になり始める年と資本家の崩れる年の前後
    first = []; both = 0; emptFirst = 0; collFirst = 0; same = 0; onlyE = 0; onlyC = 0; none = 0
    for (n, s), ys in NS.items():
        if 1850 not in ys or 1949 not in ys: continue
        c1850 = ys[1850][0][2]
        te = tc = None
        for y in sorted(ys):
            q = ys[y]
            if te is None and sum(1 for i, a, *_ in q if i > 0 and a <= 1e-9 * i) >= 3: te = y
            ck = q[0][2]
            if tc is None and y > 1850 and c1850 == c1850 and c1850 > 0 and ck == ck and ck < c1850 / 100: tc = y
        if te and tc:
            both += 1
            if te < tc - 2: emptFirst += 1
            elif tc < te - 2: collFirst += 1
            else: same += 1
            first.append((n, s, te, tc))
        elif te: onlyE += 1
        elif tc: onlyC += 1
        else: none += 1
    o.write(f'国×種（1850 と 1949 に在る）：空になり始める年 te（年に 3 四半期以上）と資本家が 1850 年の 1/100 未満になる年 tc（class_s の年の最初の行）\n')
    o.write(f'  両方あり {both}（te が 3 年以上先 {emptFirst}・tc が 3 年以上先 {collFirst}・±2 年 {same}）・te だけ {onlyE}・tc だけ {onlyC}・どちらも無い {none}\n')
    if first:
        o.write(f'  te の中央 {st.median([t[2] for t in first])}・tc の中央 {st.median([t[3] for t in first])}・tc−te の中央 {st.median([t[3] - t[2] for t in first])}\n')
