# (2183) c335rf 突然変異を使い捨ての木に当てる（事前登録 measurements/m2183_20261222_prereg_rf.txt の突然変異の表）。
# 使い方: python -I -X utf8 mutate.py <木> <base|M0|M1|M2|M3|M5>
#   M0 旗 0 に当たる形＝2 段目を捨てて 1 段目を返す（旧の式）／M1 閉じた既定も候補に戻す（門を読まない・最小は残す）／M2 作り方の表を空で渡す
#   M3 最小をやめて〈既定が開いていれば既定〉／M5 書き換えた 8 本の試験の書き換えを外す（試験のファイルを 295d292da の物へ戻す）
import os, sys, subprocess
tree, mu = sys.argv[1], sys.argv[2]
cat = os.path.join(tree, 'PriceOfBread.SimCore', 'Catalog.cs')
def rd(p): return open(p, 'rb').read().decode('utf-8')
def wr(p, s): open(p, 'wb').write(s.encode('utf-8'))
def sub(p, a, c):
    s = rd(p); assert s.count(a) == 1, (p, a[:60], s.count(a)); wr(p, s.replace(a, c, 1))
if mu == 'base':
    pass
elif mu == 'M0':
    sub(cat, '        var open = OpenGoods1783(goods, openRecipes);', '        return rp;\n        var open = OpenGoods1783(goods, openRecipes);')
elif mu == 'M1':
    sub(cat, '                if (DefaultOpen1783(g.Id) && MaterialsOpen(g.Inputs, open)) best = RecipeRefCost(g.Id, g.Inputs, rp2);',
             '                best = RecipeRefCost(g.Id, g.Inputs, rp2);')
elif mu == 'M2':
    sub(cat, 'public static readonly double[] RefPrices = ComputeRefPrices(Goods, OpenRecipes);', 'public static readonly double[] RefPrices = ComputeRefPrices(Goods, []);')
elif mu == 'M3':
    sub(cat, '                    if (double.IsNaN(best) || c < best) best = c;', '                    if (double.IsNaN(best)) best = c;')
elif mu == 'M5':
    for f in ['FullChainTests.cs', 'DiscoveryScoreTests.cs', 'SulfuricAcidSodaAshTests.cs', 'RecipeOrderLine1Tests.cs', 'BuildingGoodBundleTests.cs', 'IvfInitialValuesTests.cs']:
        subprocess.check_call(['git', '-C', tree, 'checkout', '295d292da', '--', 'PriceOfBread.Tests/' + f])
else:
    sys.exit(f'知らない突然変異 {mu}')
print('applied', mu)
