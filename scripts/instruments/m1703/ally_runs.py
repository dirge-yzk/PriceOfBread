# (1703) 合流の記録だけ（門にしない）：c207ca の warentry_s の新しい列を、反証役の求めた形で数え足す。
#   v の低 1／pv の低 2：allyOldOk＞0 の国×四半期の行の数と warentry_s の行の数を並べる。
#   v2 の中 (b)：r_ally＞0 が同じ国で途切れずに続く四半期の長さ（最長と、走りの最後の四半期まで続く国の数）。
# 呼び方：python -X utf8 -I ally_runs.py <腕の生> <種の起点 1|11> [種の数=10]
import sys, os

def main():
    d = sys.argv[1]; sb = int(sys.argv[2]); n = int(sys.argv[3]) if len(sys.argv) > 3 else 10
    tot = dict(rows=0, okRows=0, allyRows=0, r_ally=0, allyOldOk=0, allyInvades=0, allySubmits=0)
    runs = []; tail = 0; seeds = 0
    for s in range(sb, sb + n):
        p = os.path.join(d, f'warentry_s{s}.tsv')
        if not os.path.exists(p): print(f'種 {s}: 表なし'); continue
        L = open(p, 'rb').read().decode('utf-8').replace('\r', '').split('\n')
        h = L[0].split('\t')
        if 'r_ally' not in h: print(f'種 {s}: 列なし'); continue
        seeds += 1
        ix = {c: h.index(c) for c in ('quarter', 'nation', 'r_ally', 'allyOldOk', 'allyInvades', 'allySubmits')}
        byNat = {}; qmax = -1
        for l in L[1:]:
            if not l: continue
            f = l.split('\t'); q = int(f[ix['quarter']]); qmax = max(qmax, q)
            ra = int(float(f[ix['r_ally']])); ok = int(float(f[ix['allyOldOk']]))
            tot['rows'] += 1; tot['r_ally'] += ra; tot['allyOldOk'] += ok
            tot['allyInvades'] += int(float(f[ix['allyInvades']])); tot['allySubmits'] += int(float(f[ix['allySubmits']]))
            if ok > 0: tot['okRows'] += 1
            if ra > 0: tot['allyRows'] += 1; byNat.setdefault(f[ix['nation']], []).append(q)
        for nat, qs in byNat.items():
            qs = sorted(set(qs)); st = qs[0]; pv = qs[0]
            for q in qs[1:] + [None]:
                if q is not None and q == pv + 1: pv = q; continue
                runs.append((pv - st + 1, s, nat, st, pv))
                if pv == qmax: tail += 1
                if q is not None: st = pv = q
    print(f'種 {seeds}・warentry_s の行 {tot["rows"]}・allyOldOk＞0 の行 {tot["okRows"]}・r_ally＞0 の行 {tot["allyRows"]}')
    print(f'和：r_ally {tot["r_ally"]}・allyOldOk {tot["allyOldOk"]}・allyInvades {tot["allyInvades"]}・allySubmits {tot["allySubmits"]}')
    runs.sort(reverse=True)
    if runs:
        ls = sorted(r[0] for r in runs)
        print(f'r_ally＞0 の続き：走り {len(runs)}・中央値 {ls[len(ls)//2]} 四半期・最長 {runs[0][0]} 四半期・最後の四半期まで続く走り {tail}')
        for r in runs[:8]: print(f'  長さ {r[0]}・種 {r[1]}・{r[2]}・q{r[3]}〜q{r[4]}')

main()
