# (2384) 線 c376hg の新しい門が世界で働いたか：urxpd_s の fedBound（養える人数で決まった州×月）の割合と、農村→町の入りと戻り（1 種の和・千人）。結果を見た後に組んだ・記録だけ。読むだけ。基線の urxpd_s には列が無い。
#   python -I -X utf8 urx_fed.py <線 M の生> <線 S11 の生>
import collections as C, sys
P = ((1783, 1783), (1784, 1815), (1816, 1849), (1850, 1899), (1900, 1949)); N = '計 イギリス フランス オーストリア プロイセン ロシア オスマン 日本 アメリカ 清'.split(); K = ('regionMonths', 'fedBound', 'sumFlowPos', 'sumFlowNeg'); R = []
for D, S in zip(sys.argv[1:3], (range(1, 11), range(11, 21))):
    A = C.defaultdict(C.Counter); R.append(A)
    for s in S:
        with open(f'{D}/urxpd_s{s}.tsv', encoding='utf-8-sig') as f:
            h = f.readline().rstrip('\r\n').split('\t'); iy, i_n = h.index('year'), h.index('nation'); I = [h.index(c) for c in K]
            for l in f:
                x = l.rstrip('\r\n').split('\t'); y = int(x[iy]); p = next((q for q in P if q[0] <= y <= q[1]), None)
                if p is None: continue
                for k in ('計', x[i_n]):
                    for c, i in zip(K, I): A[p, k][c] += float(x[i])
print('年', '国', '養える人数で決まった州×月の割合 種 1〜10／11〜20', '農村→町の入り（1 種・千人）', '町→農村の戻り', sep='\t')
for p in P:
    for k in N:
        a = [r[p, k] for r in R]
        if all(x['regionMonths'] for x in a): print('%d〜%d' % p, k, '／'.join(f"{x['fedBound'] / x['regionMonths']:.3f}" for x in a), '／'.join(f"{x['sumFlowPos'] / 10:.4g}" for x in a), '／'.join(f"{x['sumFlowNeg'] / 10:.4g}" for x in a), sep='\t')
