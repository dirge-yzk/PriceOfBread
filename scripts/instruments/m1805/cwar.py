# -*- coding: utf-8 -*-
"""(1805) 記録だけ（結果の後の読み・門にしない）：c239sw の紙の数え C（大恐慌の後 5 年の席の比）を、窓 [q, q+20] に戦争の州（region_s の warIntensity>0）が
1 つでもある国と無い国に分けて数える。C が予言（基線より上）と逆に下がった理由が戦災の席の削り（同じ線の別の機構）かを読む。
C の定義は scripts/instruments/c239sw/paper_sw.py と同じ（国の名目 GDP が自分のそれまでの最大の 0.8 倍を下回った最初の四半期から 20 四半期後の fslot_s の scaleSum の国の和の比）。
使い方: python -I -X utf8 cwar.py <生> <種の起点> <種の終わり> <名札>
"""
import csv, os, sys, collections, statistics as st

csv.field_size_limit(1 << 30)


def rows(p):
    f = open(p, encoding='utf-8', newline='')
    r = csv.reader(f, delimiter='\t')
    h = next(r)
    return {k: i for i, k in enumerate(h)}, r


def fl(x):
    try:
        v = float(x)
        return v if v == v else None
    except ValueError:
        return None


def main():
    d, s0, s1, tag = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), sys.argv[4]
    allw, allc = [], []
    print('tag\tseed\twarN\twarMed\tcalmN\tcalmMed')
    for s in range(s0, s1 + 1):
        P = lambda t: os.path.join(d, f'{t}_s{s}.tsv')
        if not all(os.path.exists(P(t)) for t in ('fslot', 'nation', 'region')):
            continue
        seat = collections.defaultdict(float)
        ix, r = rows(P('fslot'))
        for row in r:
            v = fl(row[ix['scaleSum']])
            if v is not None:
                seat[(row[ix['nation']], int(row[ix['quarter']]))] += v
        warq = collections.defaultdict(set)
        ix, r = rows(P('region'))
        for row in r:
            w = fl(row[ix['warIntensity']])
            if w is not None and w > 0:
                warq[row[ix['nation']]].add(int(row[ix['quarter']]))
        gdp = collections.defaultdict(dict)
        ix, r = rows(P('nation'))
        for row in r:
            g = fl(row[ix['nominalGdpPerYear']])
            if g is not None:
                gdp[row[ix['nation']]][int(row[ix['quarter']])] = g
        w_, c_ = [], []
        for n, ser in gdp.items():
            peak = 0.0; inDep = False
            for q in sorted(ser):
                g = ser[q]
                if g >= peak:
                    peak = g; inDep = False; continue
                if not inDep and g < 0.8 * peak:
                    inDep = True
                    a, b = seat.get((n, q)), seat.get((n, q + 20))
                    if a and b is not None and a > 0:
                        hit = any(x in warq[n] for x in range(q, q + 21))
                        (w_ if hit else c_).append(b / a)
        allw += w_; allc += c_
        md = lambda v: f'{st.median(v):.4f}' if v else '-'
        print(f'{tag}\t{s}\t{len(w_)}\t{md(w_)}\t{len(c_)}\t{md(c_)}')
    md = lambda v: f'{st.median(v):.4f}' if v else '-'
    print(f'{tag}\tall\t{len(allw)}\t{md(allw)}\t{len(allc)}\t{md(allc)}')


if __name__ == '__main__':
    main()
