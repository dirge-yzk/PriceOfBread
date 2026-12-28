# (2376) 薬の側の読み（線 c374lc の ①・反証の中への直し＝腕の前に値と組を固定・全て〈世界の数〉＝記録だけ・門ではない）。読むだけ・エンジンの関数は呼ばない。
#   python -I -X utf8 read_med.py <基線 M> <基線 S11> <線 M> <線 S11>
# 値（種ごと・1783〜1849 年〔値段と需要の表は 1790 年から〕・1850〜1899 年・1900〜1949 年）：nationgood_s の財〈医薬品〉の 需要＝demandQty の和・産出＝producedQty の和・不足÷需要・値段＝priceMeanGold の需要の重みの平均。mbilln_s の 医者の役務の充足＝doctorCareQ÷quarters の人口の重みの平均・医療の値＝healthcareQ÷quarters（同じ重み）。
# 比＝20 種の平均の比・M だけ・S11 だけ。幅＝基線 20 種を 10 対 10 へ 4,000 回割り直した比の両側 5%。M と S11 の両方が幅の外で同じ向きの時だけ〈動いた〉。
import collections as C, random, statistics as st, sys
P = ((1783, 1849), (1850, 1899), (1900, 1949)); K = ('需要', '産出', '不足÷需要', '値段', '医者の役務の充足', '医療の値')
pi = lambda y: next((i for i, (a, b) in enumerate(P) if a <= y <= b), None)


def one(d, s):
    A = C.Counter()
    with open(f'{d}/nationgood_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) for c in ('year', 'good', 'producedQty', 'demandQty', 'shortageQty', 'priceMeanGold')]
        for l in f:
            if '医薬品' not in l: continue
            t = l.rstrip('\r\n').split('\t')
            if t[I[1]] != '医薬品': continue
            p = pi(int(t[I[0]]))
            if p is None: continue
            q, D, sh, px = (float(t[i]) for i in I[2:]); A[p, 'q'] += q; A[p, 'd'] += D; A[p, 's'] += sh
            if px == px: A[p, 'pd'] += px * D; A[p, 'pw'] += D   # 市場に無い国の値段は NaN＝重みごと外す
    with open(f'{d}/mbilln_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) for c in ('year', 'quarters', 'popK', 'doctorCareQ', 'healthcareQ')]
        for l in f:
            t = l.rstrip('\r\n').split('\t'); y, n, k, c, m = (float(t[i]) for i in I); p = pi(int(y))
            if p is None or n <= 0: continue
            A[p, 'w'] += k; A[p, 'c'] += c / n * k; A[p, 'm'] += m / n * k
    return {(p, k): v for p in range(3) for k, v in zip(K, (A[p, 'd'], A[p, 'q'], A[p, 's'] / A[p, 'd'], A[p, 'pd'] / A[p, 'pw'], A[p, 'c'] / A[p, 'w'], A[p, 'm'] / A[p, 'w']))}


a = sys.argv[1:]; B = [one(a[0], s) for s in range(1, 11)] + [one(a[1], s) for s in range(11, 21)]; L = [one(a[2], s) for s in range(1, 11)] + [one(a[3], s) for s in range(11, 21)] if len(a) > 3 else None
print('値', '年', '基線の平均', '最小', '最大', '10 対 10 の幅', *(('比 20 対 20', '比 M', '比 S11', '読み') if L else ()), sep='\t'); rnd = random.Random(1)
for k in K:
    for p in range(3):
        b = [r[p, k] for r in B]; v = b[:]; w = []
        for _ in range(4000): rnd.shuffle(v); w.append(st.mean(v[:10]) / st.mean(v[10:]))
        w.sort(); lo, hi = w[100], w[3899]; o = [k, f'{P[p][0]}〜{P[p][1]}', f'{st.mean(b):.5g}', f'{min(b):.5g}', f'{max(b):.5g}', f'{lo:.3f}〜{hi:.3f}']
        if L:
            l = [r[p, k] for r in L]; m, s = st.mean(l[:10]) / st.mean(b[:10]), st.mean(l[10:]) / st.mean(b[10:])
            o += [f'{st.mean(l) / st.mean(b):.3f}', f'{m:.3f}', f'{s:.3f}', '動いた' if (m < lo and s < lo) or (m > hi and s > hi) else '幅の内か片方だけ']
        print(*o, sep='\t')
