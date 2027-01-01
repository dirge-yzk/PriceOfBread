# (2430) c388sho 紙の台本：食 2 財（パンと芋・同じ値段・必要は 100 ずつ・お金は足りる）の 1 か月を手の式で解き、
# 〈届かなかった量〉の今の式（着手前）と直した式を並べる。エンジンは呼ばない。
#   python -I -X utf8 scripts/instruments/c388sho/paper_sho.py
def month(want, stock):
    n = len(want)
    sold1 = [min(w, s) for w, s in zip(want, stock)]
    left = [s - x for s, x in zip(stock, sold1)]
    miss = [w - x for w, x in zip(want, sold1)]
    rc = rest = sum(miss)
    w2 = []
    for s in left:                       # 2 回目：残りの棚へ安い順に詰める（同じ値段は財の番号の順）
        q = min(s, rest); rest -= q; w2.append(q)
    if rest > 0:                         # 届かない残りは、1 回目に足りなかった量の比で記す
        for j in range(n): w2[j] += rest * miss[j] / rc
    out = []
    for j in range(n):
        dem = want[j] * (sold1[j] / want[j]) + w2[j]        # LastDemand（家計だけの盤）
        first = max(0.0, want[j] - stock[j])
        old = max(0.0, dem - stock[j])
        out.append((want[j], stock[j], w2[j], sold1[j] + min(left[j], w2[j]), dem, old, max(first, dem - stock[j]), first + old))
    return out
print("盤\t財\t1 回目の注文\t在庫\t2 回目の注文\t売れた\t需要の欄\t足りない（着手前）\t足りない（直した形）\t足し算の形")
for name, st in [("S1 芋が厚い", (20, 1000)), ("S2 芋が 50 だけ余る", (20, 150)), ("S4 パンの棚が空・芋が厚い", (0, 1000)), ("S6 どちらも余る", (150, 150)), ("S7 どちらも足りない", (20, 30))]:
    for g, r in zip(("パン", "芋"), month((100.0, 100.0), st)): print(name, g, *(f"{x:g}" for x in r), sep="\t")
print("S3（関数だけ）1 回目 100・在庫 120・2 回目 50：1 回目の分", max(0, 100 - 120), "→ 2 回目の後", max(max(0, 100 - 120), 150 - 120))
print("S5 食でない財 100・在庫 20：", max(0, 100 - 20))
