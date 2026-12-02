"""(1545) c173un 突然変異を使い捨ての木に当てる（バイトで読み書き・1 か所だけ）。使い方: python mut_un.py <木> <μ1|μ2|μ3|μ4>"""
import sys
T, K = sys.argv[1], sys.argv[2]
F = f'{T}/PriceOfBread.SimCore/Formations.cs'
I = f'{T}/PriceOfBread.SimCore/Instruments/InstrumentsUnif.cs'
M = {
    'μ1': (F, '            if (!InUnificationScope(r, c)) continue;',
              '            if (System.Array.IndexOf(UnificationV1, r.NewName) < 0) continue;'),
    'μ2': (I, '                if (!Formations.InUnificationScope(rule, c) || rule.Tier <= p.FormationTier) continue;',
              '                if (System.Array.IndexOf(Formations.UnificationV1, rule.NewName) < 0 || rule.Tier <= p.FormationTier) continue;'),
    'μ3': (F, '=> !(c.UnificationV1Only > 0) || System.Array.IndexOf(UnificationV1, r.NewName) >= 0;', '=> true;'),
    'μ4': (F, 'c.UnificationNatioShare.Value)) return null;', 'c.UnificationNatioShare.Value)) { }'),
}
p, a, b = M[K]
s = open(p, 'rb').read(); a, b = a.encode('utf-8'), b.encode('utf-8')
assert s.count(a) == 1, (K, s.count(a))
open(p, 'wb').write(s.replace(a, b))
print(K, 'applied', p)
