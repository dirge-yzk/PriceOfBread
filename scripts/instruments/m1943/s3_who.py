# (1943) 合流の記録：stop_pf.py の S3（物価 2.5 倍超の国×四半期で日用品の充足が基線の最小より下）の内訳を国×種で出す。
# 使い方：python -I -X utf8 s3_who.py <基線の生> <腕の生> <種の起点>
# stop_pf.py と同じ表（nation_s の priceLevel・satneeds_s の dailyFill）と同じ比べ方（基線の国×10 年の全ての種と四半期の最小）。
import os, sys
from collections import Counter

base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3])
seeds = range(sb, sb + 10)


def rows(d, t, s):
    p = os.path.join(d, f'{t}_s{s}.tsv')
    if not os.path.exists(p):
        return
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\r\n').split('\t')
        ix = {c: i for i, c in enumerate(h)}
        for line in f:
            yield ix, line.rstrip('\r\n').split('\t')


def fnum(x):
    try:
        v = float(x)
    except ValueError:
        return None
    return v if v == v and abs(v) != float('inf') else None


bmin = {}
for s in seeds:
    for ix, r in rows(base, 'satneeds', s):
        v = fnum(r[ix['dailyFill']])
        if v is None:
            continue
        k = (r[ix['nation']], int(r[ix['year']]) // 10 * 10)
        bmin[k] = min(v, bmin.get(k, v))
hit, tot = Counter(), Counter()
for s in seeds:
    pl = {}
    for ix, r in rows(arm, 'nation', s):
        v = fnum(r[ix['priceLevel']])
        if v is not None:
            pl[(r[ix['nation']], r[ix['quarter']])] = v
    for ix, r in rows(arm, 'satneeds', s):
        p = pl.get((r[ix['nation']], r[ix['q']]))
        if p is None or p <= 2.5:
            continue
        v = fnum(r[ix['dailyFill']])
        c = (r[ix['nation']], int(r[ix['year']]) // 10 * 10)
        if v is None or c not in bmin:
            continue
        key = (r[ix['nation']], s, c[1])
        tot[key] += 1
        hit[key] += v < bmin[c]
print(f'# s3_who base={base} arm={arm} seeds={sb}-{sb + 9}')
print('国\t種\t10年\t物価2.5倍超の四半期\tうち充足が基線の最小より下')
for k in sorted(tot):
    print(f'{k[0]}\t{k[1]}\t{k[2]}\t{tot[k]}\t{hit[k]}')
