# (2382) c376hg の読み手：町の飢えの門と主食の買い占めの倍の廃止。読むだけ。
#   python -I -X utf8 read_hg.py ext <生の置き場> <出力.tsv>              種ごとの量を 1 行ずつ書く（POST_POOL＝同時の数・既定 3）
#   python -I -X utf8 read_hg.py cmp <基線M> <基線S11> <線M> <線S11>      ext の出力 4 本を比べ、門と予言を読む（終了 0＝門を通る・1＝破れた・2＝決められない）
# 読む表：nation_s・popclose_s・mbill_s・region_s（4 つとも S11 の表の名簿に在る）。年は四半期の番号から（1783＋番号÷4）、mbill の年の札は本当の年。量の決めは設計 §15-7 の 4 の予言の台本と同じ。
import collections as C, glob, math, os, re, statistics as st, sys
from multiprocessing import Pool
RATE = 0.9 / 12   # FamineExcessMortality（年率）÷12。mbill の workerStarve は飢えの深さの 4 乗×人数の月の和
NINE = '清,ロシア,オスマン,フランス,イギリス,プロイセン,オーストリア,日本,アメリカ'.split(',')
K = ['植民地の工場労働者の飢えの死 1784〜1815', '同 1816〜1949', '植民地の工場労働者の人数 1784〜1815', '植民地のほかの階級の飢えの死 1784〜1815', '世界の飢えの死 1783〜1815', '世界の飢えの死 1816〜1949', '本国の飢えの死 1783〜1815', '清の本国の飢えの死 1783',
     'プロイセンの本国の飢えの死 1784〜1819', 'ベンガル 2 州の飢えの死 1783〜1815', '世界の産出 1784〜1815', '世界の産出 1880〜1949', '人口 1949', '主食の輸入 9 国 1816〜1949', '主食の輸入 9 国 1783〜1815', '主食の産出 9 国 1816〜1949', '数でない値']
# 予言（線÷基線・事前登録 [6]）。門は K[0] だけ
PRED = {K[0]: (0.10, 0.35), K[4]: (0.20, 0.36), K[5]: (0.47, 0.67), K[6]: (0.35, 0.65), K[7]: (1.2, 4.0), K[8]: (0.6, 3.0), K[10]: (0.968, 0.982), K[11]: (0.95, 1.01), K[12]: (0.96, 1.02), K[13]: (0.42, 0.58), K[15]: (0.94, 0.99)}
GATE = 0.6
def rows(D, t, s, need):
    with open(f'{D}/{t}_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) for c in need]
        for l in f:
            v = l.rstrip('\r\n').split('\t'); yield [v[i] for i in I]
def one(a):
    D, s = a; M = C.Counter()
    def f(x):
        try: v = float(x)
        except ValueError: v = math.nan
        if v == v and abs(v) < 1e30: return v
        M[K[16]] += 1; return 0.0
    uid = {}; at = {}
    for q, n, u, g, p in rows(D, 'nation', s, ('quarter', 'nation', 'nationUid', 'realGdpPerYear', 'populationK')):
        q = int(q)
        if q < 0: continue
        if q == 0 and n in NINE: uid[u] = n
        if u in uid: at[q, n] = uid[u]
        y = 1783 + q // 4; g = f(g); p = f(p)
        if 1784 <= y <= 1815: M[K[10]] += g / 4
        if 1880 <= y <= 1949: M[K[11]] += g / 4
        if y == 1949: M[K[12]] += p / 4
    assert len(uid) == 9, uid
    for q, n, r, t, d in rows(D, 'popclose', s, ('quarter', 'nation', 'region', 'tier', 'deathsFamineK')):
        q = int(q)
        if q < 0: continue
        y = 1783 + q // 4; d = f(d); home = t != 'Colonial'; o = at.get((q, n), n)
        M[K[4] if y <= 1815 else K[5]] += d
        if y <= 1815 and home: M[K[6]] += d
        if y == 1783 and home and o == '清': M[K[7]] += d
        if 1784 <= y <= 1819 and home and o == 'プロイセン': M[K[8]] += d
        if y <= 1815 and r in ('内陸ベンガル', '中核ベンガル'): M[K[9]] += d
        if 1784 <= y <= 1815 and not home: M[K[3]] += d
    for y, t, k, w in rows(D, 'mbill', s, ('year', 'tier', 'workerK', 'workerStarve')):
        y = int(y)
        if t != 'Colonial': continue
        if 1784 <= y <= 1815: x = f(w) * RATE; M[K[0]] += x; M[K[3]] -= x; M[K[2]] += f(k) / 12 / 32
        elif 1816 <= y <= 1949: M[K[1]] += f(w) * RATE
    for q, n, a_, b in rows(D, 'region', s, ('quarter', 'nation', 'stapleImportPerMonth', 'stapleProducedPerMonth')):
        q = int(q)
        if q < 0 or (q, n) not in at: continue
        if q >= 132: M[K[13]] += f(a_); M[K[15]] += f(b)
        else: M[K[14]] += f(a_)
    return s, [M[k] for k in K]
def table(p):
    L = open(p, encoding='utf-8').read().splitlines(); assert L[0].split('\t')[1:] == K, p
    return {int(l.split('\t')[0]): [float(x) for x in l.split('\t')[1:]] for l in L[1:]}
def pval(a, b):   # 並べ替えの両側 p（平均の差・20,000 回・種の番号を対にしない）
    import random
    R = random.Random(1); z = a + b; n = len(a); d = abs(st.mean(a) - st.mean(b)); c = 0
    for _ in range(20000): R.shuffle(z); c += abs(st.mean(z[:n]) - st.mean(z[n:])) >= d - 1e-12
    return c / 20000
if __name__ == '__main__':
    if sys.argv[1] == 'ext':
        D, O = sys.argv[2:4]; S = sorted(int(re.search(r'_s(\d+)\.tsv$', p)[1]) for p in glob.glob(D + '/nation_s*.tsv')); assert S, '生が無い'
        with Pool(int(os.environ.get('POST_POOL', '3'))) as p: X = p.map(one, [(D, s) for s in S], chunksize=1)
        open(O, 'w', encoding='utf-8', newline='\n').write('\t'.join(['seed'] + K) + '\n' + ''.join('\t'.join([str(s)] + ['%.10g' % v for v in V]) + '\n' for s, V in X)); sys.exit(0)
    T = list(map(table, sys.argv[2:6])); bm, bs, lm, ls = T; G = (('種 1〜10', bm, lm), ('種 11〜20', bs, ls)); bad = 0
    # (2387) 数でない値（nan・inf・ext が 0 に置いて数えた K[16] の件数）が 1 件でもあれば、件数と場所を書いて決められない（終了 2）
    NB = [f'{sys.argv[2 + j]} 種 {s} {K[i]}={x}' for j, t in enumerate(T) for s, v in t.items() for i, x in enumerate(v) if not math.isfinite(x) or (i == 16 and x > 0)]
    if NB: print(f'数でない値が {len(NB)} 件：決められない' + chr(10) + chr(10).join(NB[:20])); sys.exit(2)
    if any(len(t) != 10 for t in (bm, bs, lm, ls)): print('種の数が 10 でない：決められない'); sys.exit(2)
    for i, k in enumerate(K):
        o = [k]
        for nm, b, l in G:
            x, y = [v[i] for v in b.values()], [v[i] for v in l.values()]; mx, my = st.mean(x), st.mean(y); r = my / mx if mx else math.nan
            t = f'{nm} {mx:.5g}→{my:.5g}（{r:.3f} 倍・p {pval(x, y):.3f}）'
            if k in PRED: t += '' if PRED[k][0] <= r <= PRED[k][1] else '＝予言の外'
            if i == 0 and not r <= GATE: bad = 1; t += f'＝門 {GATE} 倍以下 が破れた'
            o.append(t)
        if k in PRED: o.append(f'予言 {PRED[k][0]}〜{PRED[k][1]}')
        print('\t'.join(o))
    # 記録だけの行（反証の点検で足した・門ではない・事前登録 [12]）：町が残ったか、死がほかへ移ったか
    for nm, b, l in G:
        B, L = ([st.mean(v[i] for v in t.values()) for i in range(len(K))] for t in (b, l)); cut = B[0] - L[0]
        f = lambda x: '決められない（工場労働者の死が減っていない）' if cut <= 0 else f'{x / cut:+.1%}' + ('＝2 割を超えた：記録の先頭に書く' if x / cut > 0.2 else '')
        print(f'記録 {nm}\t工場労働者の人数 {L[2] / B[2]:.3f} 倍\t死÷人数 {L[0] / L[2] / (B[0] / B[2]):.3f} 倍\t本国の死の増え÷工場労働者の死の減り {f(L[6] - B[6])}\tほかの階級の死の増え÷同じ減り {f(L[3] - B[3])}')
    print('判定: 狙いの量の門（植民地の工場労働者の飢えの死 1784〜1815 年が両方の組で 0.6 倍以下）', '破れた' if bad else '通る'); sys.exit(bad)
