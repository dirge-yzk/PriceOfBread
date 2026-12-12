# -*- coding: utf-8 -*-
"""(1805) 記録だけ：株式会社の発見（disc_s の kind=E・行〈株式会社〉）の needTerm を基線と腕で並べる（c239sw の腕の前の反証役の中2 への材料）。
使い方: python -I -X utf8 jsneed.py <基線の生> <腕の生> <種の起点> <種の数>
開幕の四半期（quarter 0）に持つ国は除く。種ごとに件数・needTerm の中央・最初の年を、終わりに全ての種を合わせた中央を印字する。
"""
import csv, os, sys, statistics as st

csv.field_size_limit(1 << 30)


def read(d, s):
    p = os.path.join(d, f'disc_s{s}.tsv')
    if not os.path.exists(p):
        return None
    out = []
    with open(p, encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t')
        h = next(rd); ix = {k: i for i, k in enumerate(h)}
        for r in rd:
            if r[ix['kind']] != 'E' or r[ix['row']] != '株式会社' or r[ix['quarter']] == '0':
                continue
            out.append((int(r[ix['year']]), float(r[ix['needTerm']])))
    return out


def main():
    base, arm, sb, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    allv = {'base': [], 'arm': []}
    print('seed\tbaseN\tbaseNeedMed\tbaseFirst\tarmN\tarmNeedMed\tarmFirst')
    for s in range(sb, sb + n):
        row = [str(s)]
        for tag, d in (('base', base), ('arm', arm)):
            v = read(d, s)
            if not v:
                row += ['-', '-', '-']
                continue
            allv[tag] += [x for _, x in v]
            row += [str(len(v)), f'{st.median(x for _, x in v):.4g}', str(min(y for y, _ in v))]
        print('\t'.join(row))
    for tag in ('base', 'arm'):
        v = allv[tag]
        print(f'{tag}\tall\tN={len(v)}\tmed={st.median(v) if v else float("nan"):.4g}\tmin={min(v) if v else float("nan"):.4g}\tmax={max(v) if v else float("nan"):.4g}')


if __name__ == '__main__':
    main()
