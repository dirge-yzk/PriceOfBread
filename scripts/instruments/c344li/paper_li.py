# (2228) c344li の紙の台本：基線 M の生に新しい式を当てる（読むだけ・波及は入れない）。
# 使い方：python -I -X utf8 paper_li.py <base_ins>
# 助走の後は全ての国が公教育（EducationLaw=2）＝経路の比 1 ＝旧の吸収＝min(1, 識字÷0.5)×報道の倍。だから 新の吸収＝旧÷報道の倍（計器の absorb＝0.5＋0.5×吸収 から戻す）。
import csv, sys, collections
B = sys.argv[1]
PRESS = {0: 0.5, 1: 0.75, 2: 1.0}
BUCK = [(1783, 1787), (1788, 1799), (1800, 1849), (1850, 1899), (1900, 1950)]
def bk(y):
    for i, (a, b) in enumerate(BUCK):
        if a <= y <= b: return i
def rows(t, s):
    with open(f"{B}/{t}_s{s}.tsv", encoding="utf-8") as f:
        yield from csv.DictReader(f, delimiter="\t")
edu = collections.Counter(); press = collections.Counter()
def last(t, s):   # (2231) 四半期 0 の助走の行を除く＝四半期×国の最後の 1 行だけ
    return {(r['quarter'], r['nation']): r for r in rows(t, s)}.values()
ret = collections.defaultdict(list)
D = collections.defaultdict(lambda: [0.0, 0.0]); P = collections.defaultdict(lambda: [0.0, 0.0]); miss = 0
perseed = collections.defaultdict(lambda: [0.0, 0.0])
for s in range(1, 11):
    law = {}
    for r in rows("monlaw", s):
        k = (r["quarter"], r["nation"]); law[k] = int(float(r["Censorship"]))
        y = int(r["year"]); edu[(bk(y), r["EducationLaw"])] += 1; press[(bk(y), r["Censorship"])] += 1
    fac = {}
    for r in last('hdroom', s):
        k = (r["quarter"], r["nation"])
        if k not in law: miss += 1; continue
        f0 = float(r["absorb"]); a0 = (f0 - 0.5) / 0.5; a1 = min(1.0, a0 / PRESS[law[k]]); f1 = 0.5 + 0.5 * a1
        fac[k] = f1 / f0
        x0 = float(r["ret"]) ; x1 = float(r["headroomUsedAbs"]) * f1 / f0 * float(r["gate"]) + float(r["policyTerm"])
        ret[bk(int(r["year"]))].append(x1 / x0 if x0 > 1e-12 else 1.0)
    for r in rows("nation", s):
        k = (r["quarter"], r["nation"])
        if k not in fac: continue
        d = float(r["constructionDesiredMoneyPerMonth"] or 0); i = bk(int(r["year"]))
        for key in ((i, "全ての国"), (i, r["nation"])):
            D[key][0] += d; D[key][1] += d * fac[k]
        perseed[(s, i)][0] += d; perseed[(s, i)][1] += d * fac[k]
    for r in rows("cons", s):
        k = (r["quarter"], r["nation"])
        if k not in fac: continue
        d = float(r["desiredMoneyPerMonth"] or 0); b = float(r["budgetMoneyPerMonth"] or 0); i = bk(int(r["year"]))
        for key in ((i, "計"), (i, r["nation"])):
            P[key][0] += min(d, b); P[key][1] += min(d * fac[k], b)
name = lambda i: f"{BUCK[i][0]}-{BUCK[i][1]}"
print("生に無い組", miss)
print("教育の法の段（国×四半期の数）", {f"{name(i)}:{c}": n for (i, c), n in sorted(edu.items())})
print("報道の法の段（国×四半期の数）", {f"{name(i)}:{c}": n for (i, c), n in sorted(press.items())})
print("外国資本の収益の倍（国の単純平均）", {name(i): round(sum(v) / len(v), 3) for i, v in sorted(ret.items())})
print("民間の建設の望みの額の倍（nation_s・全ての国・値段と予算は基線のまま）")
for i in range(5): print(" ", name(i), "計", round(D[(i, "全ての国")][1] / D[(i, "全ての国")][0], 3), " 種ごと", [round(perseed[(s, i)][1] / perseed[(s, i)][0], 3) for s in range(1, 11)])
big = ["イギリス", "フランス", "プロイセン", "オーストリア", "ロシア", "清", "日本", "オスマン", "アメリカ"]
for g in sorted({k[1] for k in P if k[1] != "計"} | set(big)): print("  望み", g, [round(D[(i, g)][1] / D[(i, g)][0], 3) if D[(i, g)][0] > 0 else None for i in range(5)])
print("民間の建設の計画の額（望みと予算の小さい方・cons_s の国・1849 年まで）の倍")
for g in ["計"] + sorted({k[1] for k in P if k[1] != "計"}): print("  計画", g, [round(P[(i, g)][1] / P[(i, g)][0], 3) if P[(i, g)][0] > 0 else None for i in range(3)])
