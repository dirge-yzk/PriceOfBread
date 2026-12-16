# (1971) c282ns 突然変異の当て手：python -I -X utf8 mut.py <木> <名>（SelfPlay.cs の 1 か所を置き換える・見つからなければ止まる）
import sys, os
tree, name = sys.argv[1], sys.argv[2]
p = os.path.join(tree, 'PriceOfBread.SimCore', 'SelfPlay.cs')
s = open(p, 'rb').read().decode('utf-8')
NS = "if (!FactoryEquipment.SeatUnits(pr, c, rg.SlotsPlaced)) return NonSeatMarginalRate(w, rg, pr, seatP, hMonth, popW);"
M = {
 'm1': (NS, "if (!FactoryEquipment.SeatUnits(pr, c, rg.SlotsPlaced)) { double sp = 0, se = 0; foreach (var q in rg.Producers) if (q.GoodId == pr.GoodId && BuildSignalCounts(q) && !FactoryEquipment.SeatUnits(q, c, rg.SlotsPlaced)) { sp += q.LastRevenue - q.LastCost; se += q.Scale * FactoryEquipment.SeatsOfBundles(c, c.FactoryMaterialFrac.Value * Catalog.FactorySpec(q.GoodId).Cost / EconomyStep.BundleRef(c)) / FactoryEquipment.UnitSeats(q, c, rg.SlotsPlaced); } return se > 0 ? (sp - hMonth * (se * seatP)) / (se * seatP) : -hMonth; }"),
 'm2': ("if (den > 0) df =", "if (den > 0 && pr.Scale > 0) df ="),
 'm3': ("return (dq * (price - mc) - hMonth * unitP) / unitP;", "return (dq * (price - mc)) / unitP;"),
 'm4': ("double sig = BuildSignalRate(w, rg, pr, in cell, pw);", "double sig = 1.0;"),
 'm5': (NS, "return NonSeatMarginalRate(w, rg, pr, seatP, hMonth, popW);"),
}
a, b = M[name]
assert s.count(a) == 1, (name, s.count(a))
open(p, 'wb').write(s.replace(a, b).encode('utf-8'))
print('applied', name)
