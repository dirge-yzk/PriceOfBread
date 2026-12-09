# (1737) c219tl 突然変異：使い捨ての木に 1 つの変異を当てる／trx から門ごとの赤と緑を数える。
# 使い方: python -X utf8 -I mut_tl.py apply <木> <変異>     変異＝m1〜m5（事前登録 measurements/m1737_20261209_prereg_tl.txt §4 の表）
#         python -X utf8 -I mut_tl.py table <trx> <変異の名>   門（T1〜T5・名簿）ごとに 赤／緑 を 1 行で出す
# 置き換えはバイトで読み書き（CR と BOM を保つ）・当たる場所がちょうど 1 つでなければ止める。
import sys, os, re

MUT = {
    # μ1 括弧を戻す
    "m1": [("PriceOfBread.SimCore/World.cs",
            "        return whOut * union;   // (1737)",
            "        return (1.0 + Math.Min(TechLevel, 2.0) + Math.Max(0.0, TechLevel - 2.0) * 0.3) * whOut * union;   // (1737)")],
    # μ2 梃子を戻す（AI の信号と外資の余地が通る ModernizeReturnShare の持ち分へ ×(1＋2.4×min(TL,2)) を粗の収益に）
    "m2": [("PriceOfBread.SimCore/World.cs",
            "            double share = EconomyStep.ReturnShare(r, Coef);",
            "            var (_, gMu, hMu) = EconomyStep.InvestmentReturn(r, Coef); gMu *= 1.0 + 2.4 * Math.Min(TechLevel, 2.0); double share = !(gMu > 0) ? 0 : PoliticalQuantities.Clamp01(1.0 - hMu / gMu);")],
    # μ3 計器 Hdroom の写しを旧のまま（梃子つき）
    "m3": [("PriceOfBread.SimCore/Instruments/InstrumentsHdroom.cs",
            "            double gross = c.IndProductivityGain / (sat * sat);",
            "            double gross = c.IndProductivityGain / (sat * sat) * (1.0 + 2.4 * System.Math.Min(w.TechLevel, 2.0));")],
    # μ4 whOut を外す
    "m4": [("PriceOfBread.SimCore/World.cs",
            "        return whOut * union;   // (1737)",
            "        return union;   // (1737)")],
    # μ5 名簿の許可の行数を戻さない
    "m5": [("PriceOfBread.Tests/RetiredNameRosterTests.cs",
            '        ("TechLevel", "SimCore", "World.cs", 1),',
            '        ("TechLevel", "SimCore", "World.cs", 2),')],
}

GATES = [("T1", "TechBracketRemovalTests.T1_"), ("T2", "TechBracketRemovalTests.T2_"), ("T3", "TechBracketRemovalTests.T3_"),
         ("T4", "TechBracketRemovalTests.T4_"), ("T5", "TechBracketRemovalTests.T5_"), ("名簿", "RetiredNameRosterTests.")]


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
