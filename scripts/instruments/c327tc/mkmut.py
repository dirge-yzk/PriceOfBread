# (2151) c327tc 使い捨ての木へ 2 つのソースの突然変異（旗つき）を書く。使い方：python -I -X utf8 mkmut.py <木の根>
#   Fiscal.cs の税の Transfer（revenue = World.Transfer((w, taxPayers)…）を旗 MutNoPay で外す／EconomyStep.cs の月初の予算 p.RemainingBudget = p.Savings.Value; を旗 MutNoBudget で手元から外す（+1e15）。
import sys
root = sys.argv[1]
def patch(path, old, new, flagline):
    b = open(path, 'rb').read().decode('utf-8')
    assert b.count(old) == 1, (path, old[:40], b.count(old))
    b = b.replace(old, new)
    i = b.index('public static class EconomyStep\n{') if 'EconomyStep.cs' in path else -1
    if i >= 0:
        j = b.index('{', i) + 1
        b = b[:j] + '\n    ' + flagline + b[j:]
    open(path, 'wb').write(b.encode('utf-8'))
patch(root + '/PriceOfBread.SimCore/Fiscal.cs',
      'revenue = World.Transfer((w, taxPayers), (w, null, null), revenue, TreasuryCat.Tax, fromWeights: taxClaim);',
      'revenue = EconomyStep.MutNoPay ? 0 : World.Transfer((w, taxPayers), (w, null, null), revenue, TreasuryCat.Tax, fromWeights: taxClaim);', '')
patch(root + '/PriceOfBread.SimCore/EconomyStep.cs',
      'p.RemainingBudget = p.Savings.Value; p.NeedMet = 0;',
      'p.RemainingBudget = MutNoBudget ? p.Savings.Value + 1e15 : p.Savings.Value; p.NeedMet = 0;',
      'public static bool MutNoPay, MutNoBudget;')
print('ok')
