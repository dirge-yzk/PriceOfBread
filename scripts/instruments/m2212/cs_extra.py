"""(2212) 反証役 2 人の中への補い（記録・門でない）。python -I -X utf8 cs_extra.py <基準の生> <腕の生> <種の起点> [種の数]
1 自然増（出生−死亡）の貴族との差（‰/年・1825〜49 年と 1825〜99 年）＝W2・W4 は出生の比だけなので死亡を含めて見る
2 資本家と使用人の人数と割合の、腕の種の中央÷基準の種の中央（1816・1850・1900 年）＝線 cs の予言 [6] と並べる
3 使用人 1 人の月の稼ぎ÷工場労働者の同・雇い手の所得の総額・労働力の失業の割合"""
import sys, os, statistics as st
N = ['フランス', 'イギリス', 'プロイセン', 'オーストリア', '日本']; YQ = {1816: 135, 1850: 271, 1900: 471}
def rd(d, t, s, w):
    p = f'{d}/{t}_s{s}.tsv'
    if not os.path.exists(p): return
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(x) for x in w]; m = max(ix)
        for l in f:
            v = l.rstrip('\r\n').split('\t')
            if len(v) > m: yield [v[i] for i in ix]
def load(d, SD):
    A, Z, E, U = {}, {}, {}, {}
    for s in SD:
        z, bi, de = {}, {}, {}
        for q, n, c, x, b, e, ph in rd(d, 'clsflow', s, ['quarter', 'nation', 'classId', 'sizeK', 'birthsK', 'deathsK', 'phase']):
            if ph == '0' and n in N: k = (n, int(q), int(c)); z[k] = float(x); bi[k] = float(b); de[k] = float(e)
        for n in N:
            for c in (3, 12):
                for nm, a, b in (('1825-49', 168, 268), ('1825-99', 168, 468)):
                    g = [4000 * ((bi.get((n, q, c), 0) - de.get((n, q, c), 0)) / z[n, q-1, c] - (bi[n, q, 0] - de[n, q, 0]) / z[n, q-1, 0]) for q in range(a, b)
                         if z.get((n, q-1, c), 0) > 1e-9 and z.get((n, q-1, 0), 0) > 1e-9 and bi.get((n, q, 0), 0) > 0]
                    if g: A.setdefault((n, c, nm), []).append(st.mean(g))
            for y, q in YQ.items():
                t = sum(z.get((n, q, c), 0) for c in range(14))
                if t > 0:
                    for c in (3, 12): Z.setdefault((n, c, y), []).append((z.get((n, q, c), 0), 100 * z.get((n, q, c), 0) / t))
        inc = {(n, int(t[1:]), int(c)): (float(x), float(e)) for t, n, c, x, e in rd(d, 'class', s, ['time', 'nation', 'classId', 'sizeK', 'earnedPerMonth']) if n in N and t[0] == 'q' and int(t[1:]) in YQ.values()}
        for n in N:
            for y, q in YQ.items():
                g = lambda c: inc.get((n, q, c), (0, 0))
                if g(12)[0] > 0 and g(2)[0] > 0 and g(2)[1] > 0: E.setdefault((n, y, 'w'), []).append(g(12)[1] / g(12)[0] / (g(2)[1] / g(2)[0]))
                em = g(0)[1] + g(3)[1]
                if em > 0: E.setdefault((n, y, 'e'), []).append(em); E.setdefault((n, y, 'pe'), []).append(g(12)[0] / em)
        for q, n, u in rd(d, 'labor', s, ['quarter', 'nation', 'plainUnemploymentShare']):
            if n in N and int(q) in YQ.values(): U.setdefault((n, int(q)), []).append(float(u))
    return A, Z, E, U
if __name__ == '__main__':
    SB = int(sys.argv[3]); SD = range(SB, SB + (int(sys.argv[4]) if len(sys.argv) > 4 else 10))
    b, a = load(sys.argv[1], SD), load(sys.argv[2], SD); M = lambda v: st.median(v) if v else float('nan'); NM = {3: '資本家', 12: '使用人'}
    print('## 1 自然増の貴族との差（‰/年・種の中央〔最小〜最大〕）\n国\t階級\t窓\t基準\t腕')
    for k in b[0]: print(k[0], NM[k[1]], k[2], *('%+.1f〔%+.1f〜%+.1f〕' % (M(v), min(v), max(v)) if (v := x[0].get(k, [])) else '-' for x in (b, a)), sep='\t')
    print('\n## 2 人数と割合（種の中央の比＝腕÷基準）\n国\t階級\t年\t基準 千人\t腕 千人\t人数の比\t基準 %\t腕 %\t割合の比')
    for k in b[1]:
        p, r = [[M([x[i] for x in y[1].get(k, [])]) for i in (0, 1)] for y in (b, a)]
        print(k[0], NM[k[1]], k[2], '%.1f' % p[0], '%.1f' % r[0], '%.3f' % (r[0] / p[0] if p[0] else float('nan')), '%.2f' % p[1], '%.2f' % r[1], '%.3f' % (r[1] / p[1] if p[1] else float('nan')), sep='\t')
    print('\n## 3 使用人の稼ぎと雇い手（種の中央・基準→腕）\n国\t年\t使用人 1 人÷工場労働者 1 人\t雇い手の月の所得の総額\t使用人の人数÷雇い手の所得\t労働力の失業の割合')
    for n in N:
        for y, q in YQ.items(): print(n, y, *('%.4g→%.4g' % (M(b[2].get((n, y, w), [])), M(a[2].get((n, y, w), []))) for w in ('w', 'e', 'pe')), '%.3f→%.3f' % (M(b[3].get((n, q), [])), M(a[3].get((n, q), []))), sep='\t')
