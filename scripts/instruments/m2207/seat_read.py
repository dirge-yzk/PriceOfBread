"""(2207) 国営の席と席の不足を〈種×時代〉と〈床で待っていた国の群〉で読む（記録だけ・門ではない）。線 c339sb の反証役 2 人の中〈席の減りの読みが緩い〉への答え。
使い方：python -I -X utf8 seat_read.py <基線の生> <群の表> [腕の生]
腕の生を渡さない時：基線だけを読み、群の表を書く（腕の前に 1 回だけ）。渡した時：群の表を読み、基線と腕を並べる。
席＝fslot_s の builtScaleSum・不足＝stateSeatGap（州×年の和）。群＝基線の 1783〜1819 年に、床で待つ数（aib_s の pendAffordLowCount）÷(工事中＋床で待つ数) が 10% 以上だった国。
幅＝2 つの 10 種の組の平均の差の両側 5%（t 2.101・自由度 18・分散は 2 組の平均）。〈減〉は差が負で幅を超えた時だけ。同じ番号の種を対にしない。"""
import sys, os, math
from collections import defaultdict
B, G = sys.argv[1:3]; A = sys.argv[3] if len(sys.argv) > 3 else None
ERA = [(1783, 1819), (1820, 1849), (1850, 1879), (1880, 1913), (1914, 1950)]; EN = [f'{a}〜{b}' for a, b in ERA] + ['全期間']
era = lambda y: next(i for i, (a, b) in enumerate(ERA) if y <= b)
def fl(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if math.isfinite(v) else 0.0
def rows(d, t, s, cols):
    with open(os.path.join(d, f'{t}_s{s}.tsv'), encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(c) for c in cols]
        for l in f:
            v = l.rstrip('\r\n').split('\t'); yield [v[i] for i in ix]
def load(d):
    a = {'席': defaultdict(float), '不足': defaultdict(float)}
    for s in range(1, 11):
        for y, n, bs, sg in rows(d, 'fslot', s, ['year', 'nation', 'builtScaleSum', 'stateSeatGap']):
            for e in (era(int(y)), 5): a['席'][(n, e, s)] += fl(bs) / 1000; a['不足'][(n, e, s)] += fl(sg) / 1000
    return a
ms = lambda v: (sum(v) / len(v), sum((x - sum(v) / len(v)) ** 2 for x in v) / (len(v) - 1))
if not A:
    w, b = defaultdict(float), defaultdict(float)
    for s in range(1, 11):
        for y, n, lo, bl in rows(B, 'aib', s, ['year', 'nation', 'pendAffordLowCount', 'stateProdBuildingCount']):
            if int(y) <= 1819: w[n] += fl(lo); b[n] += fl(bl)
    with open(G, 'w', encoding='utf-8', newline='\n') as o:
        o.write('# 群＝基線の 1783〜1819 年に〈床で待つ数÷(工事中＋床で待つ数)〉が 10% 以上だった国（腕の前に固定）\n国\t床で待つ数\t工事中\t割合\n')
        for n in sorted(w, key=lambda n: -w[n]):
            if w[n] > 0 and w[n] / (w[n] + b[n]) >= 0.10: o.write(f'{n}\t{w[n]:.0f}\t{b[n]:.0f}\t{w[n] / (w[n] + b[n]):.3f}\n')
grp = {l.split('\t')[0] for l in open(G, encoding='utf-8').read().split('\n')[2:] if l}
base = load(B); arm = load(A) if A else None
nat = sorted({k[0] for q in (base, arm) if q for k in q['席']})
def vec(q, m, ns, e): return [sum(q[m].get((n, e, s), 0.0) for n in ns) for s in range(1, 11)]
SETS = [('世界', nat), ('床で待った国の群', [n for n in nat if n in grp]), ('それ以外の群', [n for n in nat if n not in grp])]
print(f'# 基線 {B}・腕 {A or "なし"}・群 {len(SETS[1][1])} か国・単位 千席（州×年の和・種の平均）')
print('母集合\t量\t時代\t基線の平均\t基線の幅%' + ('\t腕の平均\t差%\t幅%（2 組）\t読み' if A else ''))
def cmp(ns, m, e):
    v = vec(base, m, ns, e); mb, vb = ms(v); out = [f'{mb:,.1f}', f'{2.101 * math.sqrt(vb * .2) / mb * 100:.1f}' if mb else '-']
    if A:
        ma, va = ms(vec(arm, m, ns, e)); w = 2.101 * math.sqrt((va + vb) / 10); d = ma - mb
        out += [f'{ma:,.1f}', f'{d / mb * 100:+.1f}' if mb else '-', f'{w / mb * 100:.1f}' if mb else '-', '減' if d < -w else '増' if d > w else '見分けられない']
    return out
for lab, ns in SETS:
    for m in ('席', '不足'):
        for e in range(6): print('\t'.join([lab, m, EN[e]] + cmp(ns, m, e)))
print('\n## 種×時代（世界）')
for tag, q in (('基線', base), ('腕', arm)):
    if q:
        for m in ('席', '不足'):
            for s in range(1, 11): print('\t'.join([tag, m, f'種 {s}'] + [f'{sum(q[m].get((n, e, s), 0.0) for n in nat):,.1f}' for e in range(6)]))
if A:
    print('\n## 国ごとの席（差が幅を超えた国・1783〜1819 年と全期間。国は多数なので、幅を超える国は偶然でも約 5% 出る）')
    for e in (0, 5):
        for n in nat:
            r = cmp([n], '席', e)
            if r[-1] in ('減', '増'): print('\t'.join([EN[e], n, '群' if n in grp else '外'] + r))
