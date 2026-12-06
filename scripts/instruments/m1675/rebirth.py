# (1675) 合流：同じ名の国が建ち直した回数（nationUid が違い名が同じ国の数−1 の和）を種ごとに数える（記録・採否に使わない）。
# M の種 4 で清の植民地が独立→約 4 四半期で清へ戻る→翌四半期にまた独立、の輪が 1830 年代に続いた（国の数 62→170）のを数えるために書いた。
# 使い方：python -I -X utf8 rebirth.py <生のフォルダ> <種の起点> <種の数> [<州を追う種> <州の名,...>]
import sys, collections

def reborn(d, sd):
    try:
        L = open(f'{d}/nation_s{sd}.tsv', 'rb').read().decode('utf-8').splitlines()
    except FileNotFoundError:
        return None
    h = L[0].split('\t'); ix = {n: i for i, n in enumerate(h)}
    first = {}
    for l in L[1:]:
        if not l: continue
        a = l.split('\t'); u = a[ix['nationUid']]
        if u not in first: first[u] = a[ix['nation']]
    c = collections.Counter(first.values())
    return sum(v - 1 for v in c.values() if v > 1)

d, sb, n = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
r = [reborn(d, sd) for sd in range(sb, sb + n)]
print(d, 'rebirths per seed', r, 'sum', sum(x for x in r if x))
if len(sys.argv) > 5:
    sd = int(sys.argv[4]); names = sys.argv[5].split(',')
    L = open(f'{d}/region_s{sd}.tsv', 'rb').read().decode('utf-8').splitlines()
    h = L[0].split('\t'); ix = {k: i for i, k in enumerate(h)}
    own = collections.defaultdict(list)
    for l in L[1:]:
        if not l: continue
        a = l.split('\t')
        if a[ix['region']] in names:
            v = (a[ix['nation']], a[ix['tier']]); s = own[a[ix['region']]]
            if not s or s[-1][1:] != v: s.append((int(a[ix['quarter']]),) + v)
    for k in names: print(k, own[k][:14])
