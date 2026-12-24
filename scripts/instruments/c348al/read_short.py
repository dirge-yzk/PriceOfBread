# (2247) c348al 盤を直す前の短い腕（計器つき・種 1 と 2・80 四半期＝1783〜1802 年）の読み手。エンジンを呼ばない。
# 使い方: python -I -X utf8 read_short.py <基線 ins> <基線の種 例 1-10> [<腕 ins> <腕の種 例 1-2>]
# 量（種ごと・事前登録 measurements/m2247_20261224_prereg_al.txt §5 で腕の前に決めた）：
#   空腹 <層> <期>  cpop_s の〈失業率＞0 かつ 自給の割合 0 の層〉の人のうち、食の充足 foodFill が 0 の人の割合（%・人×四半期の重み）
#   食充足 <層> <期>  同じ人の食の充足の平均
#   地代 <年の範囲>  absrent_s の billLocal の年の和の平均（世界）
#   行政 <国>  admrule_s の adminFillShare の平均（1784〜1802 年）・全国＝州の数の重み
# 判定（腕を渡した時）：悪い側の量で、腕の 2 種とも同じ種の基線より悪く、かつ腕の 2 種の平均が基線 10 種の一番悪い値より悪い＝〈世界でも悪い〉。
import sys, os, math
from collections import defaultdict
P = {'1784-89': (1784, 1789), '1790-1802': (1790, 1802)}
CLS = ('工場労働者', '使用人')
NAT = ('イギリス', 'フランス', '日本')
def rows(d, t, s, cols, last=1802):
    with open(os.path.join(d, f'{t}_s{s}.tsv'), encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = [h.index(c) for c in cols]; iy = h.index('year')
        for l in f:
            v = l.rstrip('\n').split('\t')
            if int(v[iy]) > last: break
            yield [v[i] for i in ix]
def q(x):
    try: v = float(x)
    except ValueError: return float('nan')
    return v
def one(d, s):
    z = defaultdict(float); o = {}
    for y, c, k, u, sub, ff in rows(d, 'cpop', s, ('year', 'className', 'popK', 'unemploymentRate', 'subsistenceRate', 'foodFill')):
        if c not in CLS: continue
        k, u, sub, ff = q(k), q(u), q(sub), q(ff)
        if not (k > 0 and u > 0 and sub == 0 and ff == ff): continue
        for p, (a, b) in P.items():
            if a <= int(y) <= b: z['w', c, p] += k; z['0', c, p] += k * (ff == 0); z['f', c, p] += k * ff
    for c in CLS:
        for p in P:
            w = z['w', c, p]; o[f'空腹 {c} {p}'] = 100 * z['0', c, p] / w if w else float('nan'); o[f'食充足 {c} {p}'] = z['f', c, p] / w if w else float('nan')
    Y = defaultdict(float)
    for y, b in rows(d, 'absrent', s, ('year', 'billLocal')): Y[int(y)] += q(b)
    o['地代 1784'] = Y[1784]; o['地代 1790'] = Y[1790]; o['地代 1784-1802'] = sum(Y[y] for y in range(1784, 1803)) / 19
    n = defaultdict(lambda: [0.0, 0.0])
    for y, nat, a, pc in rows(d, 'admrule', s, ('year', 'nation', 'adminFillShare', 'provincesCount')):
        if int(y) < 1784: continue
        a, pc = q(a), q(pc)
        if a != a: continue
        for k, w in ((nat, 1.0), ('全国', pc)): n[k][0] += a * w; n[k][1] += w
    for k in NAT + ('全国',): o[f'行政 {k}'] = n[k][0] / n[k][1] if n[k][1] else float('nan')
    return o
def rng(x): a, _, b = x.partition('-'); return list(range(int(a), int(b or a) + 1))
if __name__ == '__main__':
    B = {s: one(sys.argv[1], s) for s in rng(sys.argv[2])}
    A = {s: one(sys.argv[3], s) for s in rng(sys.argv[4])} if len(sys.argv) > 3 else {}
    keys = list(next(iter(B.values())))
    print('量\t基線の平均\t標準偏差\t最小\t最大\t' + '\t'.join(f'基線 s{s}' for s in B) + ''.join(f'\t腕 s{s}' for s in A) + ('\t判定' if A else ''))
    bad = []
    for k in keys:
        v = [B[s][k] for s in B]; m = sum(v) / len(v); sd = math.sqrt(sum((i - m) ** 2 for i in v) / max(1, len(v) - 1))
        line = f'{k}\t{m:.5g}\t{sd:.3g}\t{min(v):.5g}\t{max(v):.5g}\t' + '\t'.join(f'{i:.5g}' for i in v)
        if A:
            w = [A[s][k] for s in A]; am = sum(w) / len(w); up = k.startswith('空腹')
            worse = all((A[s][k] > B[s][k]) if up else (A[s][k] < B[s][k]) for s in A) and (am > max(v) if up else am < min(v))
            if worse: bad.append(k)
            line += ''.join(f'\t{i:.5g}' for i in w) + '\t' + ('世界でも悪い' if worse else '―')
        print(line)
    if A: print('まとめ\t' + ('世界でも悪い：' + '・'.join(bad) if bad else '世界でも悪い量は 0'))
