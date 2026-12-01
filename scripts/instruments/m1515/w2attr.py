# (1515) 合流：tf の W2（需要<1 の行で |目標-需要|<=0.3*需要 の割合）が M で 0.70 を割った帰属の読み（門を替えない・読むだけ）。
#   需要の大きさの帯ごとに同じ割合を数え、需要>=1 の帯（新旧とも目標=需要の同じ式）から需要<1 の帯へ連続して下がるかを見る。
#   python -X utf8 -I w2attr.py <生> <種の起点> <種の数>
import sys, os
d, sb, n = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
EPS = 1e-9
B = [(1e3, 1e30), (100, 1e3), (10, 100), (3, 10), (2, 3), (1.5, 2), (1, 1.5), (0.7, 1), (0.5, 0.7), (0.3, 0.5), (0.1, 0.3), (0.03, 0.1), (0.01, 0.03), (EPS, 0.01), (0, EPS)]
cnt = [0] * len(B); hit = [0] * len(B); up = [0] * len(B); dn = [0] * len(B)
for s in range(sb, sb + n):
    p = os.path.join(d, f'sellr_s{s}.tsv')
    if not os.path.exists(p): continue
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); iD, iP, iT = h.index('lastDemand'), h.index('lastProduced'), h.index('targetStock'); mx = max(iD, iP, iT)
        for ln in f:
            c = ln.split('\t', mx + 1)
            try: dd = float(c[iD]); pp = float(c[iP]); ts = float(c[iT])
            except ValueError: continue
            if not (dd >= EPS or pp >= EPS): continue
            for k, (lo, hi) in enumerate(B):
                if lo <= dd < hi:
                    cnt[k] += 1
                    if abs(ts - dd) <= 0.3 * dd or (dd < EPS and 0 <= ts < EPS): hit[k] += 1
                    elif ts > dd: up[k] += 1
                    else: dn[k] += 1
                    break
print(f'# w2attr {d} seeds {sb}-{sb+n-1}')
print('band_lo\tband_hi\trows\tmatch03\tshare\ttarget_above\ttarget_below')
for k, (lo, hi) in enumerate(B):
    print(f'{lo:g}\t{hi:g}\t{cnt[k]}\t{hit[k]}\t{hit[k]/cnt[k] if cnt[k] else float("nan"):.4f}\t{up[k]}\t{dn[k]}')
