# (2089) c309hr 突然変異を使い捨ての木に当てる（バイトで読み書き・1 か所だけ置き換えることを確かめる）。元は (2076) c307lm の mutate_lm.py。
# 呼び方：python -I -X utf8 scripts/instruments/c309hr/mutate_lm.py <使い捨ての木の根> <mu1|mu2|mu3|mu4>
#   mu1：HouseholdGoods から製材を外す（効きの無い形）
#   mu2：製材の家内工業の行の投入（財の表の分）を空にする（農業労働力だけが残る）
#   mu3：製材の家内工業の行の投入の充足を 0（EconomyStep.cs の LastInputFill を書く所・行と能力は残る）＝事前登録の (d)
#   mu4：製材の家内工業の行の生産性を 0（(2076) の μ3）
import sys

SIM = "PriceOfBread.SimCore/Simulation.cs"
ECO = "PriceOfBread.SimCore/EconomyStep.cs"
TST = "PriceOfBread.Tests/HouseholdLumberRingTests.cs"
MU = {
    "mu1": (SIM, "Catalog.LeatherGoodsId, Catalog.LumberId,", "Catalog.LeatherGoodsId,"),
    "mu2": (SIM, "Inputs = [.. d.Inputs, new Input(Catalog.FarmLaborId", "Inputs = [.. d.Inputs.Where(_ => gid != Catalog.LumberId), new Input(Catalog.FarmLaborId"),
    "mu3": (ECO, "            s.LastInputFill = fill;\n",
            "            if (s.GoodId == Catalog.LumberId && s.RecipeName == Simulation.HouseholdRecipeName) fill = 0;\n            s.LastInputFill = fill;\n"),
    "mu4": (SIM, "RecipeName = HouseholdRecipeName,\n                Productivity = d.Productivity * FullChainProductivityScale * HandcraftProductivityRatio,\n",
            "RecipeName = HouseholdRecipeName,\n                Productivity = gid == Catalog.LumberId ? 0.0 : d.Productivity * FullChainProductivityScale * HandcraftProductivityRatio,\n"),
    # mu4b：μ4 に重ねて Capacity>0 の Assert を外す（今の形で穴があるかの確かめ）
    "mu4b": (TST, "        Assert.True(home.Capacity > 0,", "        if (false) Assert.True(home.Capacity > 0,"),
    # mu3c1・mu3c2：μ3c（追記2 (3)）＝μ3 に重ねて盤 1 の (d) の 2 つの Assert を外し、建造物の Assert の赤を見る
    "mu3c1": (TST, "        Assert.True(homeMade > 0,", "        if (false) Assert.True(homeMade > 0,"),
    "mu3c2": (TST, "        Assert.True(outsideMade > seatCap,", "        if (false) Assert.True(outsideMade > seatCap,"),
}

root, k = sys.argv[1], sys.argv[2]
rel, old, new = MU[k]
p = f"{root}/{rel}"
b = open(p, "rb").read()
o, n = old.encode("utf-8"), new.encode("utf-8")
if b.count(o) != 1:
    sys.exit(f"{k}: 置き換える字が {b.count(o)} か所（1 か所でない）")
open(p, "wb").write(b.replace(o, n))
print(f"{k}: {rel} に当てた")
