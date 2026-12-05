# (1634) c191fd 事前登録 §0 の頭の読み（腕なし・既にある生だけ）。エンジンの関数は呼ばない。表だけを読む。
#   aib_s：10 年ごとの calls・returnFundingCount・returnRoomCount・startedCount・refusedCount・skipRoomCount・bestRegionCount（種の中央値）。
#   fslot_s：10 年ごとに、置き済みの州の四半期の行のうち stateUnderHalf＞0（国営の待ちが 1 つ以上）の割合と、待ちの数の和（列が無い生は nan）。
# 使い方: python -I -X utf8 head_read.py <ins> <種の起点> <種の終わり>
import csv, sys, statistics as st
csv.field_size_limit(10**9)
ins, s0, s1 = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
PER = [(y, y + 9) for y in range(1780, 1950, 10)] + [(1950, 1950)]
def per(y):
    for a, b in PER:
        if a <= y <= b: return a
def fl(x):
    try: return float(x)
    except Exception: return float('nan')
AK = ['calls', 'returnFundingCount', 'returnRoomCount', 'startedCount', 'refusedCount', 'skipRoomCount', 'bestRegionCount']
res = []
for s in range(s0, s1 + 1):
    d = {}
    with open(f'{ins}/aib_s{s}.tsv', encoding='utf-8', newline='') as f:
        for r in csv.DictReader(f, delimiter='\t'):
            a = per(int(r['year']))
            for k in AK: d[(k, a)] = d.get((k, a), 0) + fl(r.get(k, 'nan'))
    with open(f'{ins}/fslot_s{s}.tsv', encoding='utf-8', newline='') as f:
        for r in csv.DictReader(f, delimiter='\t'):
            a = per(int(r['year']))
            h = fl(r.get('stateUnderHalf', 'nan'))
            d[('rows', a)] = d.get(('rows', a), 0) + 1
            d[('pendRows', a)] = d.get(('pendRows', a), 0) + (1 if h > 0 else 0 if h == h else float('nan'))
            d[('pendSum', a)] = d.get(('pendSum', a), 0) + h
    res.append(d)
def med(k, a):
    xs = [d[(k, a)] for d in res if (k, a) in d and d[(k, a)] == d[(k, a)]]
    return st.median(xs) if xs else float('nan')
print(f'# {ins} 種 {s0}〜{s1}（種の中央値）')
print('期間\t' + '\t'.join(AK) + '\t待ちのある州の行の割合\t待ちの数の和')
for a, b in PER:
    rows = med('rows', a)
    print(f'{a}〜{b}\t' + '\t'.join(f'{med(k, a):.4g}' for k in AK) + f'\t{med("pendRows", a) / rows if rows == rows and rows else float("nan"):.3f}\t{med("pendSum", a):.4g}')
