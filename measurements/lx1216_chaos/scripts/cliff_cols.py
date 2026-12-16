#!/usr/bin/env python3
"""長い走りの nation 表で、主要 8 国の整数の列（ずらさない腕の全ての行で整数の列）が 2 つの腕で初めて違った四半期を列ごとに。
使い方：cliff_cols.py <runs> <出力のフォルダ> <腕…>
出す物：列ごとに、種×腕の組で初めて違った四半期の中央値・最小と、違った組の数。国の数（行の数）の違いも「国の数」として。
注意：長い走りでは 2 つの腕が 1783 年の頭にもう 1e-2 ほど違うので、ここに出るのは「開いた後に最初に分かれた離散の仕組み」の順。"""
import csv, glob, math, os, re, statistics, sys

RUNS, OUT = sys.argv[1], sys.argv[2]
ARMS = sys.argv[3:]
MAJ = ['フランス', '日本', 'イギリス', 'アメリカ', 'ロシア', 'プロイセン', 'オーストリア', 'サルデーニャ＝ピエモンテ']
csv.field_size_limit(10 ** 9)
INT = re.compile(r'-?\d+')


def load(p):
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        hdr = next(r)
        return hdr, [x for x in r]


first = {}   # 列 -> [(四半期, 種, 腕, 国)]
for bd in sorted(glob.glob(os.path.join(RUNS, 'base', 's*'))):
    s = os.path.basename(bd)[1:]
    if not os.path.exists(os.path.join(bd, 'done.txt')):
        continue
    hdr, ra = load(os.path.join(bd, 'ins', f'nation_s{s}.tsv'))
    iq, iu, inm = hdr.index('quarter'), hdr.index('nationUid'), hdr.index('nation')
    majors = {x[iu] for x in ra if x[iq] == '0' and x[inm] in MAJ}
    intcols = [i for i, c in enumerate(hdr) if i not in (iq, iu) and all(INT.fullmatch(x[i]) for x in ra if i < len(x))]
    A = {(int(x[iq]), x[iu]): x for x in ra}
    na = {}
    for x in ra:
        na[int(x[iq])] = na.get(int(x[iq]), 0) + 1
    for arm in ARMS:
        ad = os.path.join(RUNS, arm, f's{s}')
        if not os.path.exists(os.path.join(ad, 'done.txt')):
            continue
        hb, rb = load(os.path.join(ad, 'ins', f'nation_s{s}.tsv'))
        if hb != hdr:
            continue
        B = {(int(x[iq]), x[iu]): x for x in rb}
        nb = {}
        for x in rb:
            nb[int(x[iq])] = nb.get(int(x[iq]), 0) + 1
        k = next((q for q in sorted(na) if na.get(q) != nb.get(q)), None)
        if k is not None:
            first.setdefault('国の数（全ての国・行の数）', []).append((k, s, arm, ''))
        seen = set()
        for (q, u) in sorted(A, key=lambda t: t[0]):
            if u not in majors:
                continue
            x, y = A[(q, u)], B.get((q, u))
            if y is None:
                if '主要国が片方で消えた' not in seen:
                    seen.add('主要国が片方で消えた'); first.setdefault('主要国が片方で消えた', []).append((q, s, arm, x[inm]))
                continue
            for i in intcols:
                c = hdr[i]
                if c in seen or i >= len(y):
                    continue
                if x[i] != y[i]:
                    seen.add(c)
                    first.setdefault(c, []).append((q, s, arm, x[inm]))
out = []
for c, lst in first.items():
    qs = [q for q, *_ in lst]
    e = min(lst)
    out.append([c, len(lst), statistics.median(qs), min(qs), f'種{e[1]}・{e[2]}・{e[3]}', ' '.join(f'{q}' for q in sorted(qs))])
out.sort(key=lambda r: (r[2], r[3]))
os.makedirs(OUT, exist_ok=True)
with open(os.path.join(OUT, '3a_first_discrete_columns.tsv'), 'w', encoding='utf-8', newline='\n') as f:
    f.write('列（nation 表の整数の列）\t違った組の数\t初めて違った四半期の中央値\t最も早い四半期\t最も早い組の種・腕・国\t全ての組の四半期\n')
    for r in out:
        f.write('\t'.join(str(x) for x in r) + '\n')
print(len(out))
