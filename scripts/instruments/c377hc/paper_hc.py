# (2385) c377hc の紙の台本：扶養力から社会保障の項と頭打ちを消した時の大きさ。基線の生を読むだけ・エンジンの関数は呼ばない。
#   python -I -X utf8 paper_hc.py <基線の生 base_ins> <基線の生 a11>
# ① κ＝線の扶養力÷基線の扶養力＝1−1.2×(医療の値−0.5×医者の役務の充足)×掛ける前の扶養力÷扶養力（労働時間の倍は 1 と置く）
# ② 人口（紙）＝d ln ρ/dt＝月率 0.006×(人口÷扶養力)×(1−ρ÷κ) を 1783 年から毎月足す（食・賃金・医者・移民・出生・領土の戻りは入れない）。ρ＝線÷基線
# ③ 悪い側：純増が負（人口が扶養力を超える）の国×年の、人口の重みの割合（基線と線）
# ④ 社会保障が 0 でない最初の四半期（種ごと）と、それより前の国×年で医療の値＝0.5×充足 か（最大の差。0 でない分は、法を上げた四半期の内に併合されて nation_s に残らない国）
# ⑤ 止めて読む線が読む値（中央の比）の紙の予言と、線が空振りする率・当たる率（引き直し 4,000 回）
import os, random, statistics as S, sys
A = ('日本', 'アメリカ', '清', 'ロシア', 'イギリス', 'フランス', 'スペイン', 'プロイセン', 'オーストリア', 'オスマン'); Y = (1800, 1850, 1880, 1913, 1930, 1949); STOP = A[:6] + ('世界',)


def tab(p, cols):
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(c) for c in cols]
        for l in f:
            c = l.rstrip('\r\n').split('\t'); yield [c[i] for i in ix]


def one(d, s):
    first, ever = None, {}
    for y, q, n, ss in tab(f'{d}/nation_s{s}.tsv', ('year', 'quarter', 'nation', 'socialSecurityEndShare')):
        if float(ss) > 0:
            t = (int(y), int(q)); first = min(first or t, t); ever[n] = min(ever.get(n, t), t)
    kap, rho, pops, cur, w, neg, gap = {}, {}, {}, {}, {}, {}, 0.0
    for y, n, q, pop, cap, base, dc, hc in tab(f'{d}/mbilln_s{s}.tsv', ('year', 'nation', 'quarters', 'popK', 'capacityQ', 'capacityBaseQ', 'doctorCareQ', 'healthcareQ')):
        y, q, pop, cap, base, dc, hc = int(y), float(q), float(pop), float(cap), float(base), float(dc), float(hc)
        if not (q > 0 and cap > 0): continue
        if first and y < first[0]: gap = max(gap, abs(hc - 0.5 * dc) / q)
        k = 1 - 1.2 * (hc - 0.5 * dc) / q * base / cap; r = cur.get(n, 1.0)
        for _ in range(int(round(q)) * 3): r *= 1 + 0.006 * (pop / cap) * (1 - r / k)
        cur[n] = r; kap[n, y] = k; rho[n, y] = r; pops[n, y] = pop / q
        a = w.setdefault(y, [0.0, 0.0]); a[0] += pop / q; a[1] += r * pop / q
        b = neg.setdefault(next(e for e in (1799, 1849, 1899, 1999) if y <= e), [0.0, 0.0, 0.0]); b[0] += pop; b[1] += pop * (pop > cap); b[2] += pop * (r * pop > k * cap)
    for y, (a, b) in w.items(): rho['世界', y] = b / a; pops['世界', y] = a
    return kap, rho, pops, neg, first, gap


def cell(v, f='{:.3f}'): return (f + '〔' + f + '〜' + f + '〕').format(S.median(v), min(v), max(v)) + (f'・{len(v)} 種' if len(v) < 10 else '') if v else '無し'


ALL = {}
for lab, d, seeds in (('種 1〜10', sys.argv[1], range(1, 11)), ('種 11〜20', sys.argv[2], range(11, 21))):
    R = [one(d, s) for s in seeds if os.path.isfile(f'{d}/mbilln_s{s}.tsv')]; ALL[lab] = R
    print(f'== {lab}（{len(R)} 種・中央〔最小〜最大〕）')
    for t, k, g in (('① κ＝扶養力の比', 0, A), ('② 人口の比（紙）', 1, A + ('世界',))):
        print(t); print('国\t' + '\t'.join(map(str, Y)))
        for n in g: print(n + '\t' + '\t'.join(cell([r[k][n, y] for r in R if (n, y) in r[k]]) for y in Y))
    print('③ 純増が負の国×年（人口の重み・%・種の中央）\t基線\t線（紙）')
    for e, t in ((1799, '1783〜99'), (1849, '1800〜49'), (1899, '1850〜99'), (1999, '1900〜49')):
        print(f'{t}\t{cell([100 * r[3][e][1] / r[3][e][0] for r in R], "{:.1f}")}\t{cell([100 * r[3][e][2] / r[3][e][0] for r in R], "{:.1f}")}')
    print('④ 社会保障が 0 でない最初の四半期（種の順）：' + ' '.join(f'{r[4][0]}Q{r[4][1]}' if r[4] else '無し' for r in R)); print(f'   それより前の |医療の値−0.5×充足| の最大：{max(r[5] for r in R):.2e}')
def med(R, n, y, line): return S.median([r[2][n, y] * (r[1][n, y] if line else 1) for r in R if (n, y) in r[2]])


print('⑤ 止めて読む線が読む値＝10 種の人口の中央の比（線の中央÷基線の中央・種を対にしない）。紙の予言（種 1〜10・種 11〜20）')
REF = {}
for y in (1913, 1949):
    for n in STOP: REF[n, y] = [med(R, n, y, 1) / med(R, n, y, 0) for R in ALL.values()]
    print(f'{y}\t' + '\t'.join(f'{n} {REF[n, y][0]:.3f}・{REF[n, y][1]:.3f}' for n in STOP))
# 空振り：紙がちょうど当たっている世界（線＝20 種の人口×ρ から 10 種ずつ重ねて引く・種は国をまたいで一緒に引く）で、同じ量が M と S11 の両方で〈紙−0.05〉を割る率。効きが倍（ρ−1 が 2 倍）の世界でも同じに数える
P = [r for R in ALL.values() for r in R]; rnd = random.Random(1); N = 4000; QS = [(n, y) for y in (1913, 1949) for n in STOP]; B = [{q: med(R, *q, 0) for q in QS} for R in ALL.values()]
for lab, k in (('紙がちょうど当たる世界', 1), ('効きが紙の 1.5 倍の世界', 1.5), ('効きが紙の 2 倍の世界', 2)):
    hit = dict.fromkeys(QS, 0); anyh = 0
    L = [{q: r[2][q] * (1 + k * (r[1][q] - 1)) for q in QS if q in r[2]} for r in P]
    for _ in range(N):
        D = [rnd.choices(L, k=10) for _ in range(2)]
        h = [q for q in QS if all(S.median([x[q] for x in D[i] if q in x]) / B[i][q] < REF[q][i] - 0.05 for i in (0, 1))]
        for q in h: hit[q] += 1
        anyh += bool(h)
    print(f'{lab}：どれか {100 * anyh / N:.1f}%（' + '・'.join(f'{y} {n} {100 * hit[n, y] / N:.1f}' for n, y in QS if hit[n, y] >= N / 200) + '）')
