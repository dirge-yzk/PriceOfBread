# -*- coding: utf-8 -*-
"""(1810) c241js 紙の台本：株式会社の必要性の比を〈新しい作り方の席の割合〉へ付け替える線の予言と記録の数え。
使い方: python -I -X utf8 paper_js.py <Catalog.cs> <基線の生> <腕の生 または -> <種の起点> <種の数>
A 新しい比の紙の時系列：recipeout_s（10 年ごと・国×財×作り方の scaleSum）から、席の道の作り手（class F・役務でない財）の席のうち、
  1780 年代より後の発見（Catalog の発見の表＝財と作り方が一致・年代＞1780）の作り方の席の割合 x を国ごとに数え、
  1790・1800・1850・1900 年の国の中央（席が正の国）と、x≧0.5（半分点の上）の国の割合を書く。州の束の費用の重みは掛けない（紙の近似）。
B 株式会社の最初の年（disc_s の kind=E・行〈株式会社〉・開幕の四半期を除く）の分布〈1785 まで・1786〜1800・1801〜1830・1830 より後〉と needTerm の中央。基線と腕。
C 旧の比（sw の形＝席の値打ち÷年の所得）は生に直の列が無い＝紙では数えない（腕の後に B で読む）。
エンジンの関数は呼ばない（Catalog.cs の字を読むだけ）。
"""
import csv, os, re, sys, statistics as st, collections

csv.field_size_limit(1 << 30)


def catalog(path):
    src = open(path, encoding='utf-8').read()
    ids = {m.group(1): int(m.group(2)) for m in re.finditer(r'const int (\w+Id) = (\d+);', src)}
    gname, gtier = {}, {}
    for m in re.finditer(r'new\((\w+Id), "([^"]+)",\s*GoodTier\.(\w+)', src):
        gname[m.group(1)] = m.group(2); gtier[m.group(2)] = m.group(3)
    newrec = set()
    for m in re.finditer(r'new\("([^"]+)", (\w+), "([^"]*)", DiscoveryField\.(\w+), (\d+)', src):
        sym, rec, dec = m.group(2), m.group(3), int(m.group(5))
        if sym in gname and dec > 1780:
            newrec.add((gname[sym], rec if rec else '(既定)'))
    return gtier, newrec


def shares(d, s, gtier, newrec):
    p = os.path.join(d, f'recipeout_s{s}.tsv')
    if not os.path.exists(p):
        return None
    tot = collections.defaultdict(float); new = collections.defaultdict(float)
    with open(p, encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
        for r in rd:
            if r[ix['class']] != 'F' or gtier.get(r[ix['good']]) == 'Service':
                continue
            sc = float(r[ix['scaleSum']])
            if not sc > 0:
                continue
            k = (r[ix['nation']], int(r[ix['year']]))
            tot[k] += sc
            if (r[ix['good']], r[ix['recipe']]) in newrec:
                new[k] += sc
    return {k: new[k] / tot[k] for k in tot if tot[k] > 0}


def firsts(d, s, q0=False):
    p = os.path.join(d, f'disc_s{s}.tsv')
    if not os.path.exists(p):
        return None
    out = []
    with open(p, encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
        for r in rd:
            if r[ix['kind']] == 'E' and r[ix['row']] == '株式会社' and (r[ix['quarter']] != '0') != q0:
                out.append((int(r[ix['year']]), float(r[ix['needTerm']])))
    return out


def bins(v):
    b = [0, 0, 0, 0]
    for y, _ in v:
        b[0 if y <= 1785 else 1 if y <= 1800 else 2 if y <= 1830 else 3] += 1
    return b


def main():
    cat, base, arm, sb, n = sys.argv[1], sys.argv[2], sys.argv[3], int(sys.argv[4]), int(sys.argv[5])
    gtier, newrec = catalog(cat)
    print(f'# 新しい作り方（年代＞1780 の発見）の組 {len(newrec)} 個')
    for tag, d in (('base', base), ('arm', arm)):
        if d == '-':
            continue
        by = collections.defaultdict(list)
        for s in range(sb, sb + n):
            x = shares(d, s, gtier, newrec)
            if x is None:
                continue
            for (nat, y), v in x.items():
                by[y].append(v)
        for y in (1790, 1800, 1830, 1850, 1870, 1900):
            v = by.get(y, [])
            if v:
                print(f'A\t{tag}\t{y}\tn={len(v)}\tmed={st.median(v):.4g}\tp90={sorted(v)[int(0.9 * (len(v) - 1))]:.4g}\tge0.5={sum(1 for t in v if t >= 0.5) / len(v):.3f}')
        allv = []; b = [0, 0, 0, 0]
        for s in range(sb, sb + n):
            v = firsts(d, s)
            if v is None:
                continue
            allv += [x for _, x in v]; bb = bins(v); b = [i + j for i, j in zip(b, bb)]
        # B2（(1810) 腕の前の反証 中 1）：全ての国の最初の年の needTerm を年代ごとに：n・35 以上（s≧0.5）・70 に張り付いた（≧69.99）。q0 は開幕の四半期の E 行（開幕から持つ国）。記録だけ（門にしない）。
        for lab, q0 in (('first', False), ('q0', True)):
            g = [[0, 0, 0, 0] for _ in range(4)]
            for s in range(sb, sb + n):
                v = firsts(d, s, q0)
                if v is None:
                    continue
                for y, x in v:
                    k = 0 if y <= 1785 else 1 if y <= 1800 else 2 if y <= 1830 else 3
                    g[k][0] += 1; g[k][1] += x >= 35; g[k][2] += x >= 69.99; g[k][3] += x >= 60
            print(f'B2\t{tag}\t{lab}\t' + '\t'.join(f'{nm} n={a} ge35={b_} ge60={d_} pin70={c_}' for nm, (a, b_, c_, d_) in zip(('<=1785', '1786-1800', '1801-1830', '>1830'), g)))
        print(f'B\t{tag}\t<=1785 {b[0]}\t1786-1800 {b[1]}\t1801-1830 {b[2]}\t>1830 {b[3]}\tN={len(allv)}\tneedMed={st.median(allv) if allv else float("nan"):.4g}')


if __name__ == '__main__':
    main()
