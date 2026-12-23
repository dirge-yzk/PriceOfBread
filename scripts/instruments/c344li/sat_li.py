# (2228) c344li：吸収＝識字÷0.5 が 1 に張り付く割合（基線 M の生・読むだけ・1 段目）。使い方：python -I -X utf8 sat_li.py <base_ins>
# 新しい吸収＝min(1, 旧の吸収÷報道の倍)。望みの重み＝民間の建設の望みの額（constructionDesiredMoneyPerMonth）。
import csv, sys, collections
B = sys.argv[1]; PRESS = {0: 1.0, 1: 1.0, 2: 1.0} if sys.argv[2:] == ["new"] else {0: 0.5, 1: 0.75, 2: 1.0}   # (2231) new＝線を入れた後の生（吸収に報道の倍が掛かっていない）
PER = [(1783, 1787), (1788, 1799), (1800, 1849), (1850, 1899), (1900, 1950)]
def rows(t, s):
    with open(f"{B}/{t}_s{s}.tsv", encoding="utf-8") as f: yield from csv.DictReader(f, delimiter="\t")
def last(t, s):   # (2231) 四半期 0 の助走の行を除く＝四半期×国の最後の 1 行だけ
    return {(r['quarter'], r['nation']): r for r in rows(t, s)}.values()
C = collections.defaultdict(lambda: [0, 0, 0.0, 0.0]); N = collections.defaultdict(lambda: [0, 0])
for s in range(1, 11):
    law = {(r["quarter"], r["nation"]): int(float(r["Censorship"])) for r in rows("monlaw", s)}
    want = {(r["quarter"], r["nation"]): float(r["constructionDesiredMoneyPerMonth"] or 0) for r in rows("nation", s)}
    for r in last("hdroom", s):
        k = (r["quarter"], r["nation"])
        if k not in law: continue
        i = next(j for j, (a, z) in enumerate(PER) if a <= int(r["year"]) <= z)
        sat = min(1.0, (float(r["absorb"]) - 0.5) / 0.5 / PRESS[law[k]]) >= 0.9999; d = want.get(k, 0.0)
        c = C[i]; c[0] += 1; c[1] += sat; c[2] += d; c[3] += d * sat
        if i == 2: N[r["nation"]][0] += 1; N[r["nation"]][1] += sat
for i in sorted(C): c = C[i]; print(f"{PER[i][0]}-{PER[i][1]}｜国×四半期 {c[0]}｜張り付き {100*c[1]/c[0]:.1f}%｜望みの額の重み {100*c[3]/c[2]:.1f}%")
print("1800-1849 の国ごと（四半期が 200 以上の国）", " ".join(f"{n} {100*v[1]/v[0]:.0f}%" for n, v in sorted(N.items(), key=lambda x: -x[1][1] / x[1][0]) if v[0] >= 200))
