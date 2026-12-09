# (1740) c220tp 突然変異：使い捨ての木に 1 つの変異を当てる／trx から門ごとの赤と緑を数える。
# 使い方: python -X utf8 -I mut_tp.py apply <木> <変異>     変異＝m1〜m7（事前登録 measurements/m1740_20261209_prereg_tp.txt §4 の表）
#         python -X utf8 -I mut_tp.py table <trx> <変異の名>   門（T1〜T6・AI の移民の理論・名簿）ごとに 赤／緑 を 1 行で出す
# 置き換えはバイトで読み書き（CR と BOM を保つ）・当たる場所がちょうど 1 つでなければ止める。置き換えは 1 行の中だけ（改行を足さない）。
import sys, os, re

D = "PriceOfBread.SimCore/Diplomacy.cs"
MUT = {
    # μ1 距離の門を戻す（勝者と敗者の首都が 6000 km 以下なら港の持分を足さない）
    "m1": [(D, "        double amount = c.ForeignRuleFromTreaty * saPay * reach;",
            "        double amount = Geo.DistanceKm(ww.Latitude, ww.Longitude, dw.Latitude, dw.Longitude) > 6000 ? c.ForeignRuleFromTreaty * saPay * reach : 0.0;")],
    # μ2 遠い圧勝の賠償に ×2.5 を戻す
    "m2": [(D, "        double repBase = (c.ReparationGdpFraction.Value * loser.GdpPerMonth * saPay).Value;",
            "        double repBase = (c.ReparationGdpFraction.Value * loser.GdpPerMonth * saPay * (Math.Abs(war.Score) >= c.VassalizeWinScore && winner.Nation is { } wfM && loser.Nation is { } lfM && Geo.DistanceKm(wfM.Latitude, wfM.Longitude, lfM.Latitude, lfM.Longitude) > 6000 ? 2.5 : 1.0)).Value;")],
    # μ3 閾値 0.5 と Clamp01 を戻す（比→Clamp01(比÷0.5)）
    "m3": [(D, "if (den > 0 && double.IsFinite(den)) ratio = PoliticalQuantities.Clamp01(host / den);",
            "if (den > 0 && double.IsFinite(den)) ratio = PoliticalQuantities.Clamp01(host / den / 0.5);")],
    # μ4 AI だけの移民の法の特例を戻す
    "m4": [("PriceOfBread.SimCore/SelfPlay.cs", "            StepLawToward(w, PolicyAxis.ImmigrationRestriction, (int)p.ImmigrationRestriction, immWant,",
            "            if (w.UnequalTreatyInForce) immWant = (int)ImmigrationLaw.Open; StepLawToward(w, PolicyAxis.ImmigrationRestriction, (int)p.ImmigrationRestriction, immWant,")],
    # μ5 屈辱を真偽に戻す
    "m5": [("PriceOfBread.SimCore/PoliticalQuantities.cs", "+ Politics.ForeignPortShare(w));", "+ (w.UnequalTreatyInForce ? 1.0 : 0.0));")],
    # μ6 届きを外す（持分＝付与×戦勝点の取り分）
    "m6": [(D, "        double amount = c.ForeignRuleFromTreaty * saPay * reach;", "        double amount = c.ForeignRuleFromTreaty * saPay;")],
    # μ7 風化が持ち主を見ない（比＝1）
    "m7": [(D, "if (den > 0 && double.IsFinite(den)) ratio = PoliticalQuantities.Clamp01(host / den);",
            "if (den > 0 && double.IsFinite(den)) ratio = 1.0;")],
}

GATES = [("T1", "ForeignShareTreatyTests.T1_"), ("T2", "ForeignShareTreatyTests.T2_"), ("T3", "ForeignShareTreatyTests.T3_"),
         ("T4", "ForeignShareTreatyTests.T4_"), ("T5", "ForeignShareTreatyTests.T5_"), ("T6", "ForeignShareTreatyTests.T6_"),
         ("AI移民", "AiFirstWaveTests.移民制限法のAIは"), ("名簿", "RetiredNameRosterTests.")]


def apply(tree, name):
    for rel, old, new in MUT[name]:
        p = os.path.join(tree, rel)
        b = open(p, "rb").read()
        o, n = old.encode("utf-8"), new.encode("utf-8")
        c = b.count(o)
        if c != 1:
            sys.exit(f"{name}: {rel} に当たる場所が {c}")
        open(p, "wb").write(b.replace(o, n))
        print(f"{name}: {rel} 置き換えた")


def table(trx, name):
    s = open(trx, encoding="utf-8-sig").read()
    res = re.findall(r'<UnitTestResult [^>]*?testName="([^"]+)"[^>]*?outcome="([^"]+)"', s)
    out = []
    for g, key in GATES:
        hit = [o for t, o in res if key in t]
        if not hit:
            out.append(f"{g}=無し")
        else:
            red = sum(1 for o in hit if o != "Passed")
            out.append(f"{g}={'赤' if red else '緑'}({red}/{len(hit)})")
    print(f"{name}\t" + "\t".join(out))


if __name__ == "__main__":
    if sys.argv[1] == "apply":
        apply(sys.argv[2], sys.argv[3])
    else:
        table(sys.argv[2], sys.argv[3])
