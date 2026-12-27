# (2353) 合流（波369）の足し（反証役の読みを腕の前に足した物・全て〈世界の数〉＝採否に使わない）：python -I -X utf8 nf_extra.py <c369nf/fold_nf.py の出力> [c369nf の台本の置き場]
#  ① 9 国の給付（社会保障）の請求の額と、請求の在る月の数（fis 表の claimWelfare・claimMonths・自国の通貨の名目）：同じ種の比の幾何平均（両方が正の種だけ）と、月の和。予言は〈減る〉
#  ② 止める線 9 本を、種 11〜20 から種 14（恒等の線 dp も動かした見込みの種）を抜いた 9 種で並べた幾何平均。判じは 10 種のまま（read_nf.py）
import os, sys
D = sys.argv[1]; H = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'c369nf')
sys.argv = [sys.argv[0], 'food', D]; sys.path.insert(0, H); import read_nf as R
T, _ = R.load(D, ('base', 'food')); gm, pair, cell = R.gm, R.pair, R.cell
if R.WHY: sys.exit(2)
print('\n== ① 給付の請求（腕÷基線・同じ種の比の幾何平均〔両方が正の種の数〕／請求の在る月の和 基線→腕）')
for p in R.P5:
    for gn, S in R.GP:
        o = []
        for n in R.N9:
            r = pair(T, 'food', lambda T, a, s: cell(T, a, 'fis', s, (p, n), 'claimWelfare'), S)
            m = [sum(x for s in S if (x := cell(T, a, 'fis', s, (p, n), 'claimMonths')) == x) for a in ('base', 'food')]
            o.append(f'{n} {gm(r) if r else float("nan"):.2f}〔{len(r)}〕{m[0]:.0f}→{m[1]:.0f}')
        print(f'  {p} 種{gn}：' + '・'.join(o))
print('\n== ② 止める線 9 本・種 11〜20 から種 14 を抜いた 9 種（記録・判じではない）')
for L in R.LINES:
    a, b, c = (pair(T, 'food', L[1], S) for S in (range(11, 21), [s for s in range(11, 21) if s != 14], [14]))
    print(f'  {L[0]}：10 種 {gm(a):.3f}・9 種 {gm(b):.3f}・種 14 だけ {c[0] if c else float("nan"):.3f}　線 {L[2]} {L[3]}')
