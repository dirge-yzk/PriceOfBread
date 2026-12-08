# (1728) 合流：組合の交渉の表 sbu_s の kappaSum・wageGain・ownerLoss を基線の生と腕の生で同じ定義で足して並べる（記録・門にしない＝(1727) mg の反証役 v2 の中の申し送り）。
#   呼び方：python -X utf8 -I sbu_cmp.py <基線の生> <腕の生> <種の起点 1|11> [種の数=10]
#   種ごとに全ての行の和（国×四半期）・kappaSum が正の行の数・kappaSum が正の (国, 州の欄が無いので国) の数。両方にある種だけで比べる。
import sys, os, csv
csv.field_size_limit(1 << 30)
B, A, SB = sys.argv[1], sys.argv[2], int(sys.argv[3]); N = int(sys.argv[4]) if len(sys.argv) > 4 else 10
COLS = ('kappaSum', 'wageGain', 'ownerLoss')
def read(d, s):
    p = os.path.join(d, f'sbu_s{s}.tsv')
    if not os.path.exists(p): return None
    with open(p, 'r', encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); ix = {c: h.index(c) for c in COLS}
        tot = {c: 0.0 for c in COLS}; pos = 0; rows = 0
        for row in r:
            rows += 1
            for c in COLS:
                try: tot[c] += float(row[ix[c]])
                except (ValueError, IndexError): pass
            try:
                if float(row[ix['kappaSum']]) > 0: pos += 1
            except (ValueError, IndexError): pass
        return tot, pos, rows
print('種\t基線 kappaSum\t腕 kappaSum\t基線 wageGain\t腕 wageGain\t基線 ownerLoss\t腕 ownerLoss\t基線 κ>0 の行\t腕 κ>0 の行')
S = {c: [0.0, 0.0] for c in COLS}; P = [0, 0]; n = 0; miss = []
for s in range(SB, SB + N):
    b, a = read(B, s), read(A, s)
    if b is None or a is None: miss.append(s); continue
    n += 1
    for c in COLS: S[c][0] += b[0][c]; S[c][1] += a[0][c]
    P[0] += b[1]; P[1] += a[1]
    print(f'{s}\t{b[0]["kappaSum"]:.4g}\t{a[0]["kappaSum"]:.4g}\t{b[0]["wageGain"]:.4g}\t{a[0]["wageGain"]:.4g}\t{b[0]["ownerLoss"]:.4g}\t{a[0]["ownerLoss"]:.4g}\t{b[1]}\t{a[1]}')
def rat(x, y): return f'{y / x:.3f}' if x else '―'
print(f'和（両方にある {n} 種・欠け {miss}）：kappaSum {S["kappaSum"][0]:.4g}→{S["kappaSum"][1]:.4g}（{rat(*S["kappaSum"])} 倍）・wageGain {S["wageGain"][0]:.4g}→{S["wageGain"][1]:.4g}（{rat(*S["wageGain"])} 倍）・ownerLoss {S["ownerLoss"][0]:.4g}→{S["ownerLoss"][1]:.4g}（{rat(*S["ownerLoss"])} 倍）・κ>0 の行 {P[0]}→{P[1]}（{rat(*P)} 倍）')
