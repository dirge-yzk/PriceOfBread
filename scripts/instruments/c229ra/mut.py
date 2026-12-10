# 突然変異の適用（使い捨ての木）：python mut.py <木> <番号>
import sys
root, k = sys.argv[1], sys.argv[2]
W = root + '/PriceOfBread.SimCore/World.cs'
I = root + '/PriceOfBread.SimCore/Instruments/InstrumentsWar.cs'
M = {
 'm1': [(W, 'internal static bool IsRationGood(Good g) => g.Nutrition > 0 && !g.NonTradeable;', 'internal static bool IsRationGood(Good g) => g.Id == Catalog.CannedFoodId;')],
 'm2': [(W, '=> DetMath.Pow(1.0 - g.WearRatePerMonth, months);', '=> 1.0;')],
 'm3': [(W, 'order.Add((Math.Max(Region.Markets[g.Id].Price, 1e-9) / per, g.Id, per))', 'order.Add((Math.Max(Region.Markets[g.Id].Price, 1e-9), g.Id, per))')],
 'm4': [(I, '{ var rr = gw.InvadeRations(t); if (!(rr.Holdable >= rr.Req)) return 11; }', 'if (gw.Region.Markets[Catalog.CannedFoodId].Stock < gw.InvadeRationReq(t)) return 11;')],
 'm5': [(W, 'internal static bool IsRationGood(Good g) => g.Nutrition > 0 && !g.NonTradeable;', 'internal static bool IsRationGood(Good g) => !g.NonTradeable;'),
        (W, 'hold += Region.Markets[g.Id].Stock * g.Nutrition * RationSurvival(g, months);', 'hold += Region.Markets[g.Id].Stock * RationSurvival(g, months);'),
        (W, 'double per = g.Nutrition * RationSurvival(g, months);', 'double per = RationSurvival(g, months);')],
 'm6': [(W, 'internal static bool IsRationGood(Good g) => g.Nutrition > 0 && !g.NonTradeable;', 'internal static bool IsRationGood(Good g) => g.Nutrition > 0;')],
}
for p, old, new in M[k]:
    b = open(p, 'rb').read().decode('utf-8')
    assert b.count(old) == 1, (k, old)
    open(p, 'wb').write(b.replace(old, new).encode('utf-8'))
print('applied', k)
