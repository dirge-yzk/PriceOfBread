# (1806) c240cr 突然変異：使い捨ての木の Meritocracy.cs に 1 つの変異を当てる（バイトで読み書き）。
# 呼び方: python -I -X utf8 mutants_cr.py <木の根> <m1|m2|m3|m4>
import sys

root, mid = sys.argv[1], sys.argv[2]
P = f"{root}/PriceOfBread.SimCore/Meritocracy.cs"
CALL = "RiseFlow(riseRate, t.Size, AssetPerCap(t), capitalist.Size, capitalist.Savings.Value + seatWorth)"
MUT = {
    # μ1 閾値 8 の if を戻す（専門職と商人・職人の 3 か所＝呼び出しは 2 つの式）
    "m1": [
        ("Move(t, capitalist, " + CALL + ", c);",
         "if (AssetPerCap(t) > 8.0 * FallAnchor(t, fallAvg, c)) Move(t, capitalist, riseRate * t.Size, c);", 1),
        ("double riseFlow = " + CALL + ";",
         "double riseFlow = AssetPerCap(t) > 8.0 * FallAnchor(t, fallAvg, c) ? riseRate * t.Size : 0;", 1),
    ],
    # μ2 分母から昇る層の人数を外す
    "m2": [("double an = assetPerCap * (capitalistSize + size);", "double an = assetPerCap * capitalistSize;", 1)],
    # μ3 物差しを席 1 つの値段にする（x＝a÷P＝N を 1・W を P にして呼ぶ）
    "m3": [
        ("double riseRate = c.CapitalRiseRatePerQuarter.Value;",
         "double riseRate = c.CapitalRiseRatePerQuarter.Value; double seatPriceM = FactoryEquipment.SlotBundleCount(c) * (1.0 + c.ConstructionLaborWageFrac) * EconomyStep.BundleCost(r, c);", 1),
        (CALL, "RiseFlow(riseRate, t.Size, AssetPerCap(t), 1.0 - t.Size, seatPriceM)", 2),
    ],
    # μ4 x を掛けない
    "m4": [("return rate * size * share;", "return rate * size;", 1)],
    # (1806) 腕の前の反証 所見 2・1 の反映で足した変異（木 cbf93db07 以降）
    # μ5 専門職の輪（targets）だけ閾値 8 の if を戻す
    "m5": [("Move(t, capitalist, " + CALL + ", c);",
            "if (AssetPerCap(t) > 8.0 * FallAnchor(t, fallAvg, c)) Move(t, capitalist, riseRate * t.Size, c);", 1)],
    # μ6 職人の道だけ席の値打ちを落とす
    "m6": [("double riseFlow = " + CALL + ";",
            "double riseFlow = RiseFlow(riseRate, t.Size, AssetPerCap(t), capitalist.Size, capitalist.Savings.Value + (pi == 1 ? 0.0 : seatWorth));", 1)],
    # μ7 席の条件を Eligible に戻す（置きの前も取り分×P を数える）
    "m7": [("!FactoryEquipment.SeatUnits(p, c, r.SlotsPlaced)", "!FactoryEquipment.Eligible(p)", 1)],
}
b = open(P, "rb").read()
for old, new, n in MUT[mid]:
    o, w = old.encode("utf-8"), new.encode("utf-8")
    assert b.count(o) == n, (mid, old, b.count(o))
    b = b.replace(o, w)
open(P, "wb").write(b)
print("applied", mid)
