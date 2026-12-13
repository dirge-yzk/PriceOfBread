# (1849) c252al 突然変異：使い捨ての木 <tree> に 1 本だけ当てる（バイトで読み書き・改行は LF）。
# 使い方: python -I -X utf8 mut_al.py <tree> <mu1|mu2|mu3>
#   mu1＝窃盗の移しを戻す（Crime.Step）・mu2＝罷業の乗数を戻す（TechProductivity・係数は直書き 0.5 と 0.25）・
#   mu3＝困窮の門を戻す（阿片の GoodNeed を BaseNeed×Clamp01(2×(1−充足))×人数へ・所得の弾力の除外も戻す）。
import sys, os
tree, mu = sys.argv[1], sys.argv[2]
def sub(rel, old, new):
    p = os.path.join(tree, rel); s = open(p, 'rb').read().decode('utf-8')
    assert s.count(old) == 1, (rel, old[:60], s.count(old))
    open(p, 'wb').write(s.replace(old, new).encode('utf-8'))
if mu == 'mu1':
    a = '            worstRate = Math.Max(worstRate, crimeRate);\n'
    sub('PriceOfBread.SimCore/Crime.cs', a, a +
        '            if (crimeRate <= 1e-9 || criminal <= 1e-9) continue;\n'
        '            double pool = 0; var stolen = new List<double>(r.Pops.Count);\n'
        '            foreach (var p in r.Pops) { double steal = Math.Min(Math.Max(0, Calendar.OneMonthOf(p.LastEarnedPerMonth).Value) * crimeRate, Math.Max(0, p.Savings.Value)); stolen.Add(steal); pool += steal; }\n'
        '            if (pool > 1e-12) { var poor = new List<Pop>(); var need = new List<double>(); foreach (var p in r.Pops) { double wt = Politics.IsMassPop(p) ? p.Size * p.Militancy : 0; if (wt > 0) { poor.Add(p); need.Add(wt); } } World.Transfer((w, r.Pops), (w, poor, need), pool, fromWeights: stolen); }\n')
elif mu == 'mu2':
    sub('PriceOfBread.SimCore/World.cs', '        return whOut;   // (1737)',
        '        double union = 1.0;\n'
        '        if (LaborUnion != LaborUnionLaw.Illegal) { double rmil = 0, rsz = 0; foreach (var mp in r.Pops) { rmil += mp.Size * mp.Militancy; rsz += mp.Size; } double avgMil = rsz > 1e-9 ? rmil / rsz : 0; union *= PoliticalQuantities.Clamp01(1.0 - Math.Max(0, avgMil - 0.5) * 0.25); }\n'
        '        return whOut * union;   // (1737)')
elif mu == 'mu3':
    sub('PriceOfBread.SimCore/EconomyStep.cs', '(good.Tier == GoodTier.Luxury && !isService[gi])', '(good.Tier == GoodTier.Luxury && !isService[gi] && gi != Catalog.OpiumId)')
    a = '                if (gi == Catalog.NewspaperId) p.GoodNeed = effBaseNeed * p.Size * p.Literacy;'
    sub('PriceOfBread.SimCore/EconomyStep.cs', a, a + '\n                if (gi == Catalog.OpiumId) p.GoodNeed = good.BaseNeed * PoliticalQuantities.Clamp01(2.0 * (1.0 - lastSupply[pIdx])) * p.Size;')
else:
    raise SystemExit('unknown ' + mu)
print('applied', mu)
