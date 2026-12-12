import sys
root, mu = sys.argv[1], sys.argv[2]
E = root + '/PriceOfBread.SimCore/EconomyStep.cs'
s = open(E, 'rb').read().decode('utf-8')
def rep(a, b):
    global s
    assert s.count(a) == 1, a[:50]; s = s.replace(a, b)
A130 = '倍率は消した（台帳 A075・名簿 57・234・235）＝支えられた工場も能力は同じ。〔履歴 EconomyStep.cs#130〕\n'
A335 = '補助の払いと国営の肩代わりは上の行のまま。〔履歴 EconomyStep.cs#335〕\n'
if mu == 'mu1':
    rep(A130, A130 + '            boost *= 1.0 - 0.4 * System.Math.Min(1.0, MutDep.Get(s) * 0.007);\n')
    rep(A335, A335 + '            if (valueAdded < 0 && (stateCover > Eps || subRate > Eps)) MutDep.Inc(s);\n')
elif mu == 'mu2':
    rep('double subRate = s.SubsidyRate.Value * payRate;', 'double subRate = s.SubsidyRate.Value * payRate * 0.5;')
elif mu == 'mu3':
    rep(A130, A130 + '            if (MutDep.Get(s) > 0) boost *= 0.9;\n')
    rep(A335, A335 + '            MutDep.Set(s, valueAdded < 0 && stateCover > Eps ? 1 : 0);\n')
open(E, 'wb').write(s.encode('utf-8'))
if mu in ('mu1', 'mu3'):
    open(root + '/PriceOfBread.SimCore/MutDep.cs', 'wb').write(b'''namespace PriceOfBread.SimCore;
internal static class MutDep
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Producer, System.Runtime.CompilerServices.StrongBox<int>> T = new();
    public static int Get(Producer p) => T.TryGetValue(p, out var b) ? b.Value : 0;
    public static void Inc(Producer p) => T.GetValue(p, _ => new(0)).Value++;
    public static void Set(Producer p, int v) => T.GetValue(p, _ => new(0)).Value = v;
}
''')
