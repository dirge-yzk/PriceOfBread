# (1971) c282ns 突然変異の当て手（腕の前の反証役の後に m6〜m9 を足し、m2〜m5 を新しい形へ当て直した）：python -I -X utf8 mut.py <木> <名>（SelfPlay.cs の 1 か所を置き換える・見つからなければ止まる）
import sys, os
tree, name = sys.argv[1], sys.argv[2]
p = os.path.join(tree, 'PriceOfBread.SimCore', 'SelfPlay.cs')
s = open(p, 'rb').read().decode('utf-8')
NS = "if (!FactoryEquipment.SeatUnits(pr, c, rg.SlotsPlaced)) return NonSeatMarginalRate(w, rg, pr, seatP, hMonth, popW);"
M = {
 'm1': (NS, "if (!FactoryEquipment.SeatUnits(pr, c, rg.SlotsPlaced)) { double sp = 0, se = 0; foreach (var q in rg.Producers) if (q.GoodId == pr.GoodId && BuildSignalCounts(q) && !FactoryEquipment.SeatUnits(q, c, rg.SlotsPlaced)) { sp += q.LastRevenue - q.LastCost; se += q.Scale * FactoryEquipment.SeatsOfBundles(c, c.FactoryMaterialFrac.Value * Catalog.FactorySpec(q.GoodId).Cost / EconomyStep.BundleRef(c)) / FactoryEquipment.UnitSeats(q, c, rg.SlotsPlaced); } return se > 0 ? (sp - hMonth * (se * seatP)) / (se * seatP) : -hMonth; }"),
 'm2': ("if (df > 0) dv =", "if (df > 0 && pr.Scale > 0) dv ="),
 'm3': ("return (dv - hMonth * unitP) / unitP;", "return dv / unitP;"),
 'm4': ("double sig = BuildSignalRate(w, rg, pr, in cell, pw);", "double sig = 1.0;"),
 'm5': (NS, "return NonSeatMarginalRate(w, rg, pr, seatP, hMonth, popW);"),
 'm6': ("&& !Catalog.IsLaborGood(q.GoodId)\n           && !FactoryEquipment.SeatUnits(q, c, rg.SlotsPlaced) && !(q.Bankrupt", "&& !(q.Bankrupt"),
 'm7': ("double v = perHead * EconomyStep.ProfitFactor(q, price, mc, c) * (price - mc);", "double v = perHead * (price - mc);"),
 'm8': ("double ds = FactoryEquipment.Eligible(pr) ? u", "double ds = true ? u"),
 'm9': ("q.HeadsLastMonth > 0 ? q.Capacity / q.HeadsLastMonth : ", "false ? 0.0 : "),
}
a, b = M[name]
assert s.count(a) == 1, (name, s.count(a))
open(p, 'wb').write(s.replace(a, b).encode('utf-8'))
print('applied', name)
