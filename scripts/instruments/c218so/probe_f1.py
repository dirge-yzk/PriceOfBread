# (1734) c218so §0 の再生の探りの読み（記録）：使い捨ての探り（ZzProbe1734・コミットしない）の表＝スペイン 種 1805・手なし・56 四半期の首都州の主食の
#   quarter good price stock demand produced j rec2 stock2（j＝四半期の最後の月の 2 回目の順の位置・-1 は籠の外／rec2＝2 回目に記した需要の和／stock2＝2 回目の初めの在庫）。
#   [1] tp20 F1 の数え（count_f1.py と同じ規則＝前の四半期の 8 倍以上か 1/8 以下・前が 0 で今が正も数える・両方 0 は数えない）。
#   [2] 件ごとに、大きい側の四半期でその財が 2 回目の最初の財（j＝0）か・最初の財が前の四半期から入れ替わったか・その四半期の LastDemand のうち
#       最初の財に記した超過（rec2−min(rec2, stock2)＝F2W[0]＝1 で記した届かない残りと後の財で届く分）の割合。
#   [3] 同じ盤面の旧÷新の見積もり（記録・軌道は回し直さない）：2 回目の残り Rc を最初の財の rec2 とし、在庫を安い順に詰めた q と届かない残り U を出し、
#       新の形（q＋ω×U・ω＝1 回目の需要 demand−rec2 の籠の中の割合）で記したときの LastDemand で [1] を数え直す。
#   使い方: python -I -X utf8 probe_f1.py <探りの表>
import sys

rows = [l.rstrip("\r\n").split("\t") for l in open(sys.argv[1], "rb").read().decode("utf-8").splitlines()[1:] if l.strip()]
G = ["パン", "ジャガイモ", "トウモロコシ", "野菜"]
qs, d = [], {}
for q, g, pr, st, dm, pdc, j, rec, s2 in rows:
    if q not in qs:
        qs.append(q)
    d[(q, g)] = dict(dem=float(dm), j=int(j), rec=float(rec), s2=float(s2))
goods = sorted({g for (_, g) in d})


def first(q):
    for g in goods:
        if d[(q, g)]["j"] == 0:
            return g
    return None


def count(series):
    n, ev = 0, []
    for i in range(1, len(qs)):
        for g in G:
            a, b = series[(qs[i - 1], g)], series[(qs[i], g)]
            a, b = round(a), round(b)   # count_f1.py は F0 で丸めた値を読む
            if a == 0 and b == 0:
                continue
            if (a == 0 and b > 0) or b >= 8 * a or b * 8 <= a:
                n += 1
                ev.append((i, g, a, b))
    return n, ev


old = {k: v["dem"] for k, v in d.items()}
n, ev = count(old)
print(f"[1] 四半期 {len(qs) - 1}・件数 {n}")
hi_first = sw = 0
shares = []
for i, g, a, b in ev:
    hq = qs[i] if b > a else qs[i - 1]
    if d[(hq, g)]["j"] == 0:
        hi_first += 1
    if first(qs[i]) != first(qs[i - 1]):
        sw += 1
    x = d[(hq, g)]
    if x["j"] == 0 and x["dem"] > 0:
        shares.append(max(x["rec"] - min(x["rec"], x["s2"]), 0.0) / x["dem"])
shares.sort()
med = shares[len(shares) // 2] if shares else float("nan")
print(f"[2] 大きい側でその財が 2 回目の最初の財 {hi_first}/{n}・最初の財が前の四半期から入れ替わった {sw}/{n}")
print(f"    大きい側が最初の財の件 {len(shares)}：LastDemand のうち最初の財に記した超過の割合 中央 {med:.3f}・最小 {min(shares) if shares else float('nan'):.3f}・最大 {max(shares) if shares else float('nan'):.3f}")
new = dict(old)
for q in qs:
    bk = sorted([g for g in goods if d[(q, g)]["j"] >= 0], key=lambda g: d[(q, g)]["j"])
    if not bk:
        continue
    rc = d[(q, bk[0])]["rec"]
    rest, qq = rc, {}
    for g in bk:
        x = min(max(d[(q, g)]["s2"], 0.0), rest)
        qq[g] = x
        rest -= x
    c1 = {g: max(d[(q, g)]["dem"] - d[(q, g)]["rec"], 0.0) for g in bk}
    cs = sum(c1.values())
    for g in bk:
        om = c1[g] / cs if cs > 0 else 1.0 / len(bk)
        new[(q, g)] = d[(q, g)]["dem"] - d[(q, g)]["rec"] + qq[g] + om * rest
n2, ev2 = count(new)
print(f"[3] 同じ盤面の新の形の見積もり（記録・軌道は回し直さない）：件数 {n2}（旧 {n}）・例 " + " ".join(f"{qs[i]}:{g}:{a}->{b}" for i, g, a, b in ev2[:6]))
