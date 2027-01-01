# (2431) c388rfp 実質の産出を、旧の重み（1 段目＝m2429 の参照の値段）と新の重み（2 段目）の両方で数え直す台本。記録だけ（門でない）。
# 使い方: python -I -X utf8 reweight.py <参照の表 refprice_paper.tsv> <基線の重み old|new> <基線 M> <基線 S11> [<腕の重み old|new> <腕 M> <腕 S11>]
#   重み＝その生の nation_s.realGdpPerYear を書いた木の参照の値段（m2429＝old・この線の入った腕＝new）。[1] の突き合わせだけが使う。
# 量：recipeout_s の outputSum（役務を除く・作った量・その年の印の前の年の第 4 四半期の終わりの月）×参照×12。年の印 Y＝四半期 (Y−1783)×4−1。
# [1] 突き合わせ：国×年の行ごとに、書いた木の重みの和÷同じ四半期の nation_s.realGdpPerYear。0.01% を超えて外れた行が全体の 1% を超えたら終了コード 3（重みを取り違えるとほぼ全ての行が外れる）。
#   m2429 で外れるのは四半期の境で州の持ち主が動いた国の行だけ〈推測〉（世界の和で最大 0.14%）。
# [2] 換え率：新の重み÷旧の重み（同じ量）。10 年ごとの年の外の実質の産出を換える時は、腕の値÷(その生の換え率) を〈旧の重みに直した近似〉として使う。
# [3] 腕があれば、旧どうし・新どうしの腕÷基線（20 種対 20 種・両側 5% の幅・組の対にしない）。
import collections, csv, math, os, statistics as st, sys
from concurrent.futures import ProcessPoolExecutor
sys.stdout.reconfigure(newline='\n')
N = 'イギリス 清 フランス オーストリア プロイセン ロシア オスマン 日本 アメリカ'.split()
def one(a):
    ref, d, s = a
    with open(ref, encoding='utf-8', newline='') as f: p = {r['good']: (float(r['stage1']), float(r['stage2'])) for r in csv.DictReader(f, delimiter='\t') if r['tier'] != 'Service'}
    V = collections.defaultdict(lambda: [0.0, 0.0])
    with open(f'{d}/recipeout_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\n').split('\t'); iy, inn, ig, io = (h.index(c) for c in ('year', 'nation', 'good', 'outputSum'))
        for l in f:
            c = l.rstrip('\n').split('\t')
            if c[ig] not in p: continue
            q = float(c[io]) * 12
            for k in ('世界', c[inn]):
                v = V[k, int(c[iy])]; v[0] += q * p[c[ig]][0]; v[1] += q * p[c[ig]][1]
    want = {(y - 1783) * 4 - 1: y for _, y in V}; G = collections.defaultdict(float)
    with open(f'{d}/nation_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\n').split('\t'); iq, ig = h.index('quarter'), h.index('realGdpPerYear'); jn = h.index('nation')
        for l in f:
            if int(l[:l.index('\t')]) in want:
                c = l.split('\t'); G[c[jn], want[int(c[iq])]] += float(c[ig] or 0)
    return {k: tuple(v) for k, v in V.items()}, dict(G)
def load(ref, m, s11):
    jobs = [(ref, m, s) for s in range(1, 11)] + [(ref, s11, s) for s in range(11, 21)]
    miss = [f'{d}/recipeout_s{s}.tsv' for _, d, s in jobs if not os.path.exists(f'{d}/recipeout_s{s}.tsv')]
    if miss: print('欠け：' + '・'.join(miss)); jobs = [j for j in jobs if f'{j[1]}/recipeout_s{j[2]}.tsv' not in miss]
    with ProcessPoolExecutor(5) as ex: return list(ex.map(one, jobs))
def check(tag, w, R):
    tot = off = 0; wmax = 0.0
    for V, G in R:
        W = collections.defaultdict(float)
        for (n, y), g in G.items():
            W[y] += g
            if g > 0: tot += 1; off += not abs(V.get((n, y), (0, 0))[w] / g - 1) <= 1e-4
        wmax = max([wmax] + [abs(V['世界', y][w] / g - 1) for y, g in W.items()])
    print(f'[1] {tag}（重み {("旧", "新")[w]}）：種 {len(R)}・国×年の行 {tot}・0.01% を超えて外れた行 {off}・世界の和の最大の外れ {wmax:.2e}')
    return off > 0.01 * tot
if __name__ == '__main__':
    a = sys.argv[1:]
    if len(a) not in (4, 7) or a[1] not in ('old', 'new') or (len(a) == 7 and a[4] not in ('old', 'new')): sys.exit('使い方は先頭の注')
    B = load(a[0], a[2], a[3]); X = load(a[0], a[5], a[6]) if len(a) == 7 else None
    bad = check('基線', a[1] == 'new', B) + (check('腕', a[4] == 'new', X) if X else 0)
    ys = sorted({y for k, y in B[0][0] if k == '世界'})
    print('[2] 換え率（新の重み÷旧の重み・種の平均）'); print('国', *ys, sep='\t')
    for tag, R in [('基線', B)] + ([('腕', X)] if X else []):
        for n in ['世界'] + N:
            row = []
            for y in ys:
                z = [V[n, y][1] / V[n, y][0] for V, _ in R if V.get((n, y), (0, 0))[0] > 0]
                row.append(f'{st.mean(z):.4f}' if z else '-')
            print(tag + ' ' + n, *row, sep='\t')
    if X:
        print('[3] 腕÷基線（*＝両側 5% の幅の外）'); print('国', '重み', '年', '基線の平均', '腕の平均', '腕÷基線', '幅%', sep='\t')
        for n in ['世界'] + N:
            for y in ys:
                for w, wn in ((0, '旧'), (1, '新')):
                    u = [V.get((n, y), (0, 0))[w] for V, _ in B]; v = [V.get((n, y), (0, 0))[w] for V, _ in X]; m = st.mean(u)
                    if m <= 0: continue
                    hw = 2.024 * math.sqrt(st.variance(u) / len(u) + st.variance(v) / len(v))
                    print(n, wn, y, f'{m:.4g}', f'{st.mean(v):.4g}', f'{st.mean(v) / m:.3f}' + ('*' if abs(st.mean(v) - m) > hw else ''), f'{hw / m * 100:.1f}', sep='\t')
    sys.exit(3 if bad else 0)
