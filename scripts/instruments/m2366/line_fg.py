# (2361) 合流（波371）の足しの読み（線 c371fg・全て記録だけ＝門ではない・腕の前に固定）。読むだけ・エンジンの関数は呼ばない。
#   same <腕を畳んだ置き場〔goods_a・goods_b〕> <Linux の下見の表〔goods_a〜d〕>：種 1〜20 の行が 1 字も違わないか、表ごとに
#   rec <畳んだ置き場> <基線 M> <基線 S11> <腕 M> <腕 S11>：①大衆の不満度と闘争度（大衆の人数で割った物） ②内陸と中核ベンガルの職人の人数（merch_s） ③ゴムの産業が立った種と立たない種を分けた産出
# 比は同じ種どうしの幾何平均・t は種ごとの比の対数。
import csv, math, os, sys
S20 = range(1, 21); PER = ((1784, 1815), (1816, 1849), (1850, 1899), (1900, 1949))
f = lambda x: float(x) if x and x.lower() != 'nan' else 0.0


def rows(p):
    with open(p, encoding='utf-8') as h: k = h.readline(); return k, [l for l in h]


def line(nm, X, Y):
    l = [math.log(Y[s] / X[s]) for s in S20 if X.get(s) and Y.get(s) and X[s] > 0 and Y[s] > 0]; n = len(l)
    if n < 2: return print(f'  {nm}：比の出る種 {n}')
    m = sum(l) / n; sd = (sum((x - m) ** 2 for x in l) / (n - 1)) ** .5; g = [math.exp(sum(z) / len(z)) if z else float('nan') for z in (l[:10], l[10:])] if n == 20 else (float('nan'),) * 2
    print(f'  {nm}：{g[0]:.3f}／{g[1]:.3f} 倍・束 {math.exp(m):.3f}・増えた種 {sum(x > 0 for x in l)}/{n}・t={m / (sd / n ** .5) if sd else 0:.1f}・20 種の平均 {sum(X[s] for s in X) / len(X):.5g}→{sum(Y[s] for s in Y) / len(Y):.5g}')


def same(D, L):
    bad = 0; ts = sorted(x[8:-4] for x in os.listdir(D) if x.startswith('goods_a_') and x.endswith('.tsv'))
    for t in ts:
        out = []
        for g, z in (('a', 'ab'), ('b', 'cd')):
            k, r = rows(f'{D}/goods_{g}_{t}.tsv'); q = []; ks = set()
            for x in z: h, w = rows(f'{L}/goods_{x}_{t}.tsv'); ks.add(h); q += w
            n = sum(a != b for a, b in zip(r, q)) + abs(len(r) - len(q)); out.append(f'{len(r)}/{len(q)} 行・違う行 {n}{"" if ks == {k} else "・見出しが違う"}'); bad += n > 0 or ks != {k}
        print(f'  {t}\t種 1〜10 {out[0]}\t種 11〜20 {out[1]}')
    print(f'== 下見と手元：表 {len(ts)}・違う組 {bad}')


def rec(D, *ins):
    print('== ① 大衆の不満度・闘争度（1 人あたり・期の人年の重み）')
    T = {}
    for a in ('base', 'goods'):
        for g in 'ab':
            for r in csv.DictReader(open(f'{D}/{a}_{g}_dis.tsv', encoding='utf-8'), delimiter='\t'):
                y = int(r['year']); p = next((p for p in PER if p[0] <= y <= p[1]), None)
                if p:
                    t = T.setdefault((a, p, int(r['seed'])), [0.0] * 3)
                    for i, c in enumerate(('massK', 'discontent', 'militancy')): t[i] += f(r[c])
    for i, nm in ((1, '不満度'), (2, '闘争度')):
        for p in PER: line(f'{nm} {p[0]}〜{p[1]} 年', *({s: T[a, p, s][i] / T[a, p, s][0] for s in S20} for a in ('base', 'goods')))
    print('== ② ベンガルの職人の人数（千人・期の平均・merch_s）'); A = {}; R = {}
    for a, (m, s11) in (('base', ins[:2]), ('goods', ins[2:])):
        for s in S20:
            d = m if s <= 10 else s11
            with open(f'{d}/merch_s{s}.tsv', encoding='utf-8-sig') as h:
                k = h.readline().rstrip('\r\n').split('\t'); iy, ir, ia = k.index('year'), k.index('region'), k.index('artisanK')
                for l in h:
                    if 'ベンガル' not in l: continue
                    c = l.rstrip('\r\n').split('\t'); p = next((p for p in PER if p[0] <= int(c[iy]) <= p[1]), None)
                    if p and c[ir] in ('内陸ベンガル', '中核ベンガル'): t = A.setdefault((a, c[ir], p, s), [0.0, 0]); t[0] += f(c[ia]); t[1] += 1
            with open(f'{d}/pcost_s{s}.tsv', encoding='utf-8-sig') as h:
                k = h.readline().rstrip('\r\n').split('\t'); ig, iy, iq = k.index('good'), k.index('year'), k.index('srcProdQty')
                for l in h:
                    c = l.rstrip('\r\n').split('\t')
                    if c[ig] == 'ゴム' and int(c[iy]) >= 1840: R[a, s] = R.get((a, s), 0.0) + f(c[iq])
    for n in ('内陸ベンガル', '中核ベンガル'):
        for p in PER: line(f'{n} {p[0]}〜{p[1]} 年', *({s: A[a, n, p, s][0] / A[a, n, p, s][1] for s in S20 if (a, n, p, s) in A} for a in ('base', 'goods')))
    print('== ③ ゴムの産業（ゴムの産出 1840 年から後の和が 100 を超えた種）と世界の産出'); N = {}
    for a in ('base', 'goods'):
        for g in 'ab':
            for r in csv.DictReader(open(f'{D}/{a}_{g}_nat.tsv', encoding='utf-8'), delimiter='\t'):
                if r['year'] in ('1850', '1900', '1949'): N[a, r['year'], int(r['seed'])] = N.get((a, r['year'], int(r['seed'])), 0.0) + f(r['realGdp'])
        up = [s for s in S20 if R.get((a, s), 0) > 100]; dn = [s for s in S20 if s not in up]; print(f'  {a}：立った種 {up}（{len(up)}/20）')
        for y in ('1850', '1900', '1949'): print(f'    {y} 年 載っている国の産出の平均：立った種 {sum(N[a, y, s] for s in up) / max(1, len(up)):.5g}・立たない種 {sum(N[a, y, s] for s in dn) / max(1, len(dn)):.5g}')


if __name__ == '__main__': {'same': same, 'rec': rec}[sys.argv[1]](*sys.argv[2:])
