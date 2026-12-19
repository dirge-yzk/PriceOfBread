# (2076) c307lm 突然変異を使い捨ての木の Simulation.cs に当てる（バイトで読み書き・1 か所だけ置き換えることを確かめる）。
# 呼び方：python -I -X utf8 scripts/instruments/c307lm/mutate_lm.py <木の Simulation.cs> <mu1|mu2|mu3>
#   mu1：HouseholdGoods から製材を外す
#   mu2：製材の家内工業の行の投入（財の表の分）を空にする（農業労働力だけが残る）
#   mu3：製材の家内工業の行の生産性を 0 にする
import sys

MU = {
    "mu1": ("Catalog.LeatherGoodsId, Catalog.LumberId,", "Catalog.LeatherGoodsId,"),
    "mu2": ("Inputs = [.. d.Inputs, new Input(Catalog.FarmLaborId", "Inputs = [.. d.Inputs.Where(_ => gid != Catalog.LumberId), new Input(Catalog.FarmLaborId"),
    "mu3": ("RecipeName = HouseholdRecipeName,\n                Productivity = d.Productivity * FullChainProductivityScale * HandcraftProductivityRatio,\n",
            "RecipeName = HouseholdRecipeName,\n                Productivity = gid == Catalog.LumberId ? 0.0 : d.Productivity * FullChainProductivityScale * HandcraftProductivityRatio,\n"),
}

p, k = sys.argv[1], sys.argv[2]
old, new = MU[k]
b = open(p, "rb").read()
o, n = old.encode("utf-8"), new.encode("utf-8")
if b.count(o) != 1:
    sys.exit(f"{k}: 置き換える字が {b.count(o)} か所（1 か所でない）")
open(p, "wb").write(b.replace(o, n))
print(f"{k}: 当てた")
