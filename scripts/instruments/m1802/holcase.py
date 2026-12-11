# -*- coding: utf-8 -*-
"""(1802) 空洞化 1/10 の件ごとの振り分けの材料（読むだけ）：region_s の州の人口（千人）を 10 年ごとと、ピーク・ピーク後の底で印字する。
使い方: python -I -X utf8 holcase.py <生のフォルダ> <種> <州の名> [<州の名> ...]
基線と腕に同じ台本で掛け、基線の同じ種で同じ州がピークの 1/4 未満だったかを読む（〈元からの弱さ〉／〈線が原因〉）。
"""
import csv, os, sys

csv.field_size_limit(1 << 30)


def main():
    d, s = sys.argv[1], int(sys.argv[2])
    names = set(sys.argv[3:])
    ser = {}
    with open(os.path.join(d, f'region_s{s}.tsv'), encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t')
        h = next(rd); ix = {k: i for i, k in enumerate(h)}
        for r in rd:
            n = r[ix['region']]
            if n not in names:
                continue
            try:
                v = float(r[ix['populationK']]); q = int(r[ix['quarter']]); y = int(r[ix['year']])
            except ValueError:
                continue
            ser.setdefault((n, r[ix['nation']]), []).append((q, y, v))
    for (n, nat), xs in sorted(ser.items()):
        xs.sort()
        pk = max(xs, key=lambda t: t[2])
        after = [t for t in xs if t[0] >= pk[0]]
        lo = min(after, key=lambda t: t[2])
        dec = {}
        for q, y, v in xs:
            if y % 10 == 0 and y not in dec:
                dec[y] = v
        last = xs[-1]
        dec_s = ' '.join(f'{y}:{v:.2f}' for y, v in sorted(dec.items()))
        print(f's{s} {n}（{nat}）peak {pk[2]:.2f}({pk[1]}) 底 {lo[2]:.2f}({lo[1]}) 底÷ピーク {lo[2] / pk[2] if pk[2] > 0 else float("nan"):.3f} 最後 {last[2]:.2f}({last[1]})')
        print(f'   {dec_s}')


if __name__ == '__main__':
    main()
