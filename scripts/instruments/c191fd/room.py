# (1634) c191fd §0 の頭の読み：aib_s の roomEntryPerMonthMean÷(0.10×bufferEntryMean)＝入口の月の枠の空きの割合（国×四半期の平均の、種の中央値・10 年ごと）。エンジンの関数は呼ばない。
# 使い方: python -I -X utf8 room.py <ins> [<ins> ...]
import csv, sys, statistics as st
csv.field_size_limit(10**9)
def fl(x):
    try: return float(x)
    except Exception: return float('nan')
for ins in sys.argv[1:]:
    print('#', ins)
    for a in range(1880, 1950, 10):
        per = []
        for s in range(1, 11):
            rs = bs = n = 0
            with open(f'{ins}/aib_s{s}.tsv', encoding='utf-8', newline='') as f:
                for r in csv.DictReader(f, delimiter='\t'):
                    if a <= int(r['year']) <= a + 9:
                        x, b = fl(r['roomEntryPerMonthMean']), fl(r['bufferEntryMean'])
                        if x == x and b == b and b > 0: rs += x / (0.10 * b); n += 1
            per.append(rs / n if n else float('nan'))
        print(a, f'{st.median(per):.3f}')
