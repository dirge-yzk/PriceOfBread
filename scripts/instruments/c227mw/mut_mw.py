# (1766) c227mw 突然変異：python -I -X utf8 mut_mw.py apply <名> ／ python -I -X utf8 mut_mw.py trx <trx>（試験ごとの合否を 1 行で出す）
# 使い方は mut_mw.sh（自分の worktree で 1 つずつ当て、ビルドと名指しの試験のあと git checkout で戻す）。
import sys, re
M = {
    'mu1': ('PriceOfBread.SimCore/Territory.cs', "                output += s.Output;\n", "                if (EconomyStep.IsHumanLaborSupply(s)) output += s.Output;\n"),
    'mu1b': ('PriceOfBread.SimCore/MinimumWageFloor.cs', "BasketPerPerson(region, law) * heads / cap", "BasketPerPerson(region, law) * region.Pops[lp].Size / cap"),
    'mu2': ('PriceOfBread.SimCore/Territory.cs', "if (!seen[s.LaborPopIndex]) { seen[s.LaborPopIndex] = true; heads += r.Pops[s.LaborPopIndex].Size; }", "heads += r.Pops[s.LaborPopIndex].Size;"),
    'mu3': ('PriceOfBread.SimCore/MinimumWageFloor.cs', "if (s.LaborPopIndex == lp) { cap += s.Capacity; heads += s.HeadsLastMonth; }", "{ cap += s.Capacity; heads += s.HeadsLastMonth; }"),
    'mu4': ('PriceOfBread.SimCore/MinimumWageFloor.cs', "if (s.GoodId == laborGoodId && EconomyStep.IsHumanLaborSupply(s) && !s.Bankrupt)", "if (s.GoodId == laborGoodId && EconomyStep.IsHumanLaborSupply(s))"),
    'mu5': ('PriceOfBread.SimCore/MinimumWageFloor.cs', "BasketPerPerson(r, level) * h.Heads[i] / h.Cap[i]", "BasketPerPerson(r, level) * r.Pops[h.Lp[i]].Size / h.Cap[i]"),
    'mu6': ('PriceOfBread.SimCore/Territory.cs', "if (c.LaborRecipeHeadsShare > 0)\n        {   // (1766)", "if (c.LaborRecipeHeadsShare > -1)\n        {   // (1766)"),
}
if sys.argv[1] == 'apply':
    p, old, new = M[sys.argv[2]]
    b = open(p, 'rb').read().decode('utf-8')
    assert b.count(old) == 1, (sys.argv[2], b.count(old))
    open(p, 'wb').write(b.replace(old, new).encode('utf-8'))
    print('applied', sys.argv[2], p)
elif sys.argv[1] == 'list':
    print(' '.join(M))
else:
    t = open(sys.argv[2], 'rb').read().decode('utf-8')
    res = {}
    for m in re.finditer(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="(\w+)"', t):
        name = m.group(1).split('.')[-1].split('_')[0]
        res[name] = '赤' if m.group(2) != 'Passed' else '緑'
    print(' '.join(f'{k}={res[k]}' for k in sorted(res)))
