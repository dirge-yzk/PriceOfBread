# (1723) tp20 F1 の数え方：首都州の市場のパン・ジャガイモ・トウモロコシ・野菜の需要（F0 で丸めた LastDemand）が前の四半期の 8 倍以上か 1/8 以下になった財×四半期（1783Q2〜1797Q1 の 56 四半期）。
# 前の四半期が 0 で今が正は 8 倍以上に数える・両方 0 は数えない。1787Q2 より前の件数も出す。
import sys
G = ["パン", "ジャガイモ", "トウモロコシ", "野菜"]
for p in sys.argv[1:]:
    rows = [l.rstrip("\r\n").split("\t") for l in open(p, "rb").read().decode("utf-8").splitlines()[1:]]
    qs = []
    d = {}
    for q, g, pr, st, dm, pdc in rows:
        if q not in qs: qs.append(q)
        d[(q, g)] = float(dm)
    n = early = 0; ex = []
    for i in range(1, len(qs)):
        for g in G:
            a, b = d[(qs[i-1], g)], d[(qs[i], g)]
            if a == 0 and b == 0: continue
            if (a == 0 and b > 0) or b >= 8 * a or b * 8 <= a:
                n += 1; ex.append(f"{qs[i]}:{g}:{a:.0f}->{b:.0f}")
                y, qq = qs[i].split("Q")
                if (int(y), int(qq)) < (1787, 2): early += 1
    print(f"{p}\t四半期 {len(qs)-1}\t件数 {n}\t1787Q2 より前 {early}\t例 {' '.join(ex[:6])}")
