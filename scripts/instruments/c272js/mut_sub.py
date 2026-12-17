# (1931) c272js 突然変異の置き換え（使い捨ての木に入れる）。使い方：python -I -X utf8 mut_sub.py <木> <mu1|mu2|mu3>
import sys, os
T, m = sys.argv[1], sys.argv[2]
MU = {
    # μ1：×1.6 を財を持たない行（思想の行）の有無で足し戻す
    'mu1': ('PriceOfBread.SimCore/EconomyStep.cs',
            'double desiredGrowth = coef.IndInvestmentSpeed * Math.Max(0, netReturn);',
            'double desiredGrowth = coef.IndInvestmentSpeed * (world is not null && System.Array.Exists(Discovery.SpreadRows, rr => Discovery.Known(world.Discovered, rr)) ? 1.6 : 1.0) * Math.Max(0, netReturn);'),
    # μ2：Catalog に〈株式会社〉の行を戻す（分野は Idea）
    'mu2': ('PriceOfBread.SimCore/Catalog.cs',
            '        new("社会主義", NoGood, "", DiscoveryField.Idea, 1830),',
            '        new("株式会社", NoGood, "", DiscoveryField.Idea, 1850),\n        new("社会主義", NoGood, "", DiscoveryField.Idea, 1830),'),
    # μ4：思想の種を自国の到達へ書き戻す（書き換えた伝わりの試験の確かめ）
    'mu4': ('PriceOfBread.SimCore/MultiNationSim.cs',
            '                if (src > prev[i2][k2]) prev[i2][k2] = src;',
            '                if (src > prev[i2][k2]) { prev[i2][k2] = src; wr.SpreadReach[k2] = src; }'),
    # μ3：Coefficients に JointStockInvestBonus の欄を戻す（読み手なし）
    'mu3': ('PriceOfBread.SimCore/Coefficients.p06_rank_discovery.cs',
            '    public double DiscoveryNeedHalfIdea = 0.2;',
            '    public double JointStockInvestBonus = 1.6;\n    public double DiscoveryNeedHalfIdea = 0.2;'),
}
f, old, new = MU[m]
p = os.path.join(T, f)
b = open(p, 'rb').read()
o, n = old.encode('utf-8'), new.encode('utf-8')
k = b.count(o)
if k != 1:
    print(m, '置き換えの元が', k, '件'); sys.exit(1)
open(p, 'wb').write(b.replace(o, n))
print(m, '入れた', f)
