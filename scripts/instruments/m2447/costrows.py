# (2441) m2437/costrows.py の写し：S11 の 2 つの引数は無くてよい。
# (2433) .cost の清算の行（着値の充填・下界・A-1 の評価・先読みの 2 行）と推定の合計を、基線と腕で並べる（記録だけ。c388sho の反証役が腕の前に求めた読み）：
#   python -I -X utf8 costrows.py <基線 M.cost> <腕 M.cost> <基線 S11.cost> <腕 S11.cost>
import re, sys
K = ('清算：着値の充填', '清算：着値の下界を評価した売り手', '清算：A-1 の生産者の一覧', '清算：来月の値段の先読みの刻み', '清算：来月の値段の先読みで止まる在庫')
def rd(p):
    o = {}
    for l in open(p, 'rb').read().decode('utf-8', 'replace').splitlines():
        c = l.strip().split('\t')
        for k in K:
            if c[0].startswith(k): o[k] = (int(c[1]), float(c[3]))
        m = re.search(r'推定の計算量（1試合）: ([0-9.]+) 秒', l)
        if m: o['推定の合計'] = (0, float(m.group(1)))
    return o
for nm, a, b in [('M', *sys.argv[1:3])] + ([('S11', *sys.argv[3:5])] if len(sys.argv) > 4 else []):
    A, X = rd(a), rd(b); print(nm, '基線の件数', '腕の件数', '比', '基線の秒', '腕の秒', '差', sep='\t')
    for k in K + ('推定の合計',): print(k, A[k][0], X[k][0], f'{X[k][0] / A[k][0]:.3f}' if A[k][0] else '-', A[k][1], X[k][1], f'{X[k][1] - A[k][1]:+.2f}', sep='\t')
    s, t = (sum(z[k][1] for k in K) for z in (A, X)); print('5 行の和', '', '', f'{t / s:.3f}', f'{s:.2f}', f'{t:.2f}', f'{t - s:+.2f}', sep='\t')
