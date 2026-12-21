# (2154) c328tg 使い捨ての木へ 4 つのソースの突然変異（旗つき）を書く。使い方：python -I -X utf8 mkmut.py <木の根>
#   MutNoPay＝Fiscal.cs の税の Transfer を外す／MutNoBudget＝月初の予算を手元から外す（RemainingBudget を直に書く＝同語反復の写し・回帰用）
#   MutNoBuyCap＝記帳（RemainingBudget -= pay）は残し、買いの上限（予算で切る 3 か所）だけを外す／MutNoTithe＝Fiscal.TitheClaim の戻りを 0 にする（査定の側）
import sys
root = sys.argv[1]
def patch(path, old, new):
    b = open(path, 'rb').read().decode('utf-8')
    assert b.count(old) == 1, (path, old[:50], b.count(old))
    open(path, 'wb').write(b.replace(old, new).encode('utf-8'))
F = root + '/PriceOfBread.SimCore/Fiscal.cs'; E = root + '/PriceOfBread.SimCore/EconomyStep.cs'
patch(F, 'revenue = World.Transfer((w, taxPayers), (w, null, null), revenue, TreasuryCat.Tax, fromWeights: taxClaim);',
         'revenue = EconomyStep.MutNoPay ? 0 : World.Transfer((w, taxPayers), (w, null, null), revenue, TreasuryCat.Tax, fromWeights: taxClaim);')
patch(F, '=> Politics.IsMassPop(p) && p.LastEarnedPerMonth.Value > 0 ? (titheRate * p.LastEarnedPerMonth).Value : 0;',
         '=> EconomyStep.MutNoTithe ? 0 : Politics.IsMassPop(p) && p.LastEarnedPerMonth.Value > 0 ? (titheRate * p.LastEarnedPerMonth).Value : 0;')
patch(E, 'p.RemainingBudget = p.Savings.Value; p.NeedMet = 0;', 'p.RemainingBudget = MutNoBudget ? p.Savings.Value + 1e15 : p.Savings.Value; p.NeedMet = 0;')
patch(E, 'double affordable = (resOn ? p.RemainingBudget - scratch.Res[pIdx] : p.RemainingBudget) / buyerPrice;',
         'double affordable = MutNoBuyCap ? 1e15 : (resOn ? p.RemainingBudget - scratch.Res[pIdx] : p.RemainingBudget) / buyerPrice;')
patch(E, 'double afford = p.RemainingBudget / buyerPrice;   // 払いは持つお金を超えない',
         'double afford = MutNoBuyCap ? 1e15 : p.RemainingBudget / buyerPrice;   // 払いは持つお金を超えない')
patch(E, 'double q = !(r > Eps * sc.F2M[i]) ? 0 : region.Pops[i].RemainingBudget > 0 ?',
         'double q = !(r > Eps * sc.F2M[i]) ? 0 : (MutNoBuyCap || region.Pops[i].RemainingBudget > 0) ?')
patch(E, '(p > 0 ? Math.Min(r, region.Pops[i].RemainingBudget / p) : r) : 0; sc.F2Q[i] = q;',
         '(p > 0 && !MutNoBuyCap ? Math.Min(r, region.Pops[i].RemainingBudget / p) : r) : 0; sc.F2Q[i] = q;')
b = open(E, 'rb').read().decode('utf-8'); i = b.index('public static class EconomyStep\n{'); j = b.index('{', i) + 1
b = b[:j] + '\n    public static bool MutNoPay, MutNoBudget, MutNoBuyCap, MutNoTithe;' + b[j:]
open(E, 'wb').write(b.encode('utf-8'))
print('ok')
