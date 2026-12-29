# (2366) 飢えの死を州・国・時代へ割る（記録だけ・腕の後に足した読み＝門ではない）。読むだけ。
#   python -I -X utf8 fam.py <基線 M> <基線 S11> <線 M> <線 S11> <年の始> <年の終> [上位の数]
# 値＝種ごとの和（千人）の 10 種の平均。2 組とも同じ向きの州だけを、束の差の大きい順に並べる。率＝飢えの死÷人口の四半期の和（千人年あたり）。
import collections as C, csv, sys
b1, b2, l1, l2, y0, y1 = sys.argv[1:7]; y0, y1 = int(y0), int(y1); N = int(sys.argv[7]) if len(sys.argv) > 7 else 14
f = lambda x: float(x) if x and x.lower() != 'nan' else 0.0
R = {}
for a, (m, s) in (('基', (b1, b2)), ('線', (l1, l2))):
    for g, d, S in (('M', m, range(1, 11)), ('S', s, range(11, 21))):
        T = R[a, g] = C.defaultdict(lambda: [0.0, 0.0])
        for k in S:
            with open(f'{d}/popclose_s{k}.tsv', encoding='utf-8-sig') as h:
                H = h.readline().rstrip('\r\n').split('\t'); iy, i_n, ir, it, ip, idd = (H.index(c) for c in ('year', 'nation', 'region', 'tier', 'populationK', 'deathsFamineK'))
                for l in h:
                    c = l.rstrip('\r\n').split('\t')
                    if not y0 <= int(c[iy]) <= y1: continue
                    v, p = f(c[idd]) / 10, f(c[ip]) / 40
                    for key in (('州', c[ir]), ('国', c[i_n]), ('格', c[it]), ('計', '世界'), ('計', 'ベンガル 2 州' if c[ir] in ('内陸ベンガル', '中核ベンガル') else 'ベンガルの外')):
                        t = T[key]; t[0] += v; t[1] += p
print(f'== {y0}〜{y1} 年の飢えの死（千人・10 種の平均・基→線 種 1〜10／11〜20〔率 千人年あたり〕）')
for kind in ('計', '格', '国', '州'):
    ks = sorted({k for T in R.values() for k in T if k[0] == kind}, key=lambda k: -abs(sum(R['線', g][k][0] - R['基', g][k][0] for g in 'MS'))); n = 0
    print('--', kind)
    for k in ks:
        d = [R['線', g][k][0] - R['基', g][k][0] for g in 'MS']
        if kind in ('州', '国') and d[0] * d[1] <= 0: continue
        n += 1
        if n > N: break
        r = lambda a, g: 1000 * R[a, g][k][0] / R[a, g][k][1] if R[a, g][k][1] else 0
        print(' ', k[1], '　'.join(f'{R["基", g][k][0]:.1f}→{R["線", g][k][0]:.1f}（{d[i]:+.1f}）〔{r("基", g):.3f}→{r("線", g):.3f}〕' for i, g in enumerate('MS')), sep='\t')
