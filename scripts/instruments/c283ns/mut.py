# (1975) c283ns 突然変異の当て手：python -I -X utf8 mut.py <木> <名>（SelfPlay.cs の 1 か所を置き換える・見つからなければ止まる）。表は事前登録 measurements/m1975_20261217_prereg_ns.txt §4。
import sys, os
tree, name = sys.argv[1], sys.argv[2]
p = os.path.join(tree, 'PriceOfBread.SimCore', 'SelfPlay.cs')
s = open(p, 'rb').read().decode('utf-8')
NS = "if (!FactoryEquipment.SeatUnits(pr, c, rg.SlotsPlaced)) return NonSeatMarginalRate(w, rg, pr, seatP, hMonth, popW);"
M = {
 'm1': (NS, "if (!FactoryEquipment.SeatUnits(pr, c, rg.SlotsPlaced)) { double sp = 0, se = 0; foreach (var q in rg.Producers) if (q.GoodId == pr.GoodId && BuildSignalCounts(q) && !FactoryEquipment.SeatUnits(q, c, rg.SlotsPlaced)) { sp += q.LastRevenue - q.LastCost; se += q.Scale * FactoryEquipment.SeatsOfBundles(c, c.FactoryMaterialFrac.Value * Catalog.FactorySpec(q.GoodId).Cost / EconomyStep.BundleRef(c)) / FactoryEquipment.UnitSeats(q, c, rg.SlotsPlaced); } return se > 0 ? (sp - hMonth * (se * seatP)) / (se * seatP) : -hMonth; }"),
 'm2': ("if (df > 0) dv =", "if (df > 0 && pr.Scale > 0) dv ="),
 'm3': ("return (dv - hMonth * unitP) / unitP;", "return dv / unitP;"),
 'm4': ("var (_, f1, t0, k) = NonSeatScaleTarget(w, rg, pr, u);", "var (f0m, f1, t0x, k) = NonSeatScaleTarget(w, rg, pr, u); double t0 = f0m;"),
 'm5': ("(margin - q.SmoothedMargin) : 0.0), f0, catMax);", "(margin - q.SmoothedMargin) : 0.0), double.NegativeInfinity, catMax);"),
 'm6': ("rk = k + hMonth > 0 ? k / (k + hMonth) : 0.0;", "rk = 1.0;"),
 'm7': ("ds = Math.Max(0.0, f1 - t0); s0 = t0;", "ds = Math.Max(0.0, f1 - pr.Scale); s0 = pr.Scale;"),
 'm8': ("double sig = BuildSignalRate(w, rg, pr, in cell, pw);", "double sig = 1.0;"),
 'm9': (NS, "return NonSeatMarginalRate(w, rg, pr, seatP, hMonth, popW);"),
 'm10': ("double subEff = q.SubsidyRate.Value * w.FiscalFundingRatio.Value * (1.0 - World.StateProfitShare(q));", "double subEff = 0.0;"),
}
a, b = M[name]
assert s.count(a) == 1, (name, s.count(a))
open(p, 'wb').write(s.replace(a, b).encode('utf-8'))
print('applied', name)
