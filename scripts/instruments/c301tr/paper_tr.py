# (2052) c301tr 紙の台本：州が移った四半期の受け手の行（nationgood_s の eventRegions>0）を数える。記録だけ（門ではない）。
# 使い方：python -I -X utf8 paper_tr.py <基線の生> [<腕の生>] [種の起点=1] [種の数=10]
# 基線の生（outputSum の列がある旧の表）では、eventRegions>0 の行のうち outputSum と producedQty が食い違う行
#   （＝旧の 0 戻しで移した州の産出が producedQty から抜けた行）を数える。直しが消す食い違いの上界。
# 腕の生（outputSum の列を消した新の表）では、eventRegions>0 の行の数だけを数える（州が移る頻度の記録）。
import os, sys


def read(path):
    with open(path, 'rb') as f:
        lines = f.read().decode('utf-8').splitlines()
    h = lines[0].split('\t')
    return h, [l.split('\t') for l in lines[1:] if l]


def one(d, seed):
    p = os.path.join(d, f'nationgood_s{seed}.tsv')
    if not os.path.exists(p):
        return None
    h, rows = read(p)
    iev = h.index('eventRegions')
    ipq = h.index('producedQty')
    ios = h.index('outputSum') if 'outputSum' in h else -1
    ev = mis = misAmt = 0
    keys = set()
    for r in rows:
        if int(r[iev]) <= 0:
            continue
        ev += 1
        keys.add((r[0], r[1]))
        if ios >= 0:
            os_, pq = float(r[ios]), float(r[ipq])
            if abs(os_ - pq) > 1e-6 * max(1.0, abs(pq)):
                mis += 1
                misAmt += os_ - pq
    return len(rows), ev, len(keys), (mis if ios >= 0 else None), (misAmt if ios >= 0 else None)


def main():
    a = sys.argv[1:]
    base = a[0]
    arm = a[1] if len(a) > 1 and a[1] != '-' else None
    s0 = int(a[2]) if len(a) > 2 else 1
    n = int(a[3]) if len(a) > 3 else 10
    for nm, d in (('基線', base), ('腕', arm)):
        if d is None:
            continue
        tot = [0, 0, 0, 0, 0.0]
        print(f'[{nm}] {d}')
        for s in range(s0, s0 + n):
            x = one(d, s)
            if x is None:
                print(f'  種 {s}：表なし')
                continue
            rows, ev, keys, mis, amt = x
            tot[0] += rows; tot[1] += ev; tot[2] += keys
            if mis is not None:
                tot[3] += mis; tot[4] += amt
            print(f'  種 {s}：行 {rows}・移した四半期の受け手の行 {ev}（年×国 {keys}）' + (f'・食い違い {mis} 行（outputSum−producedQty の和 {amt:.6g}）' if mis is not None else '・outputSum の列なし'))
        print(f'  計：行 {tot[0]}・受け手の行 {tot[1]}（{tot[1] / max(tot[0], 1):.4%}）・年×国 {tot[2]}・食い違い {tot[3]} 行・和 {tot[4]:.6g}')


main()
