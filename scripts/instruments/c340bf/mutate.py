# (2208) c340bf 突然変異を使い捨ての木に 1 つ当てる。使い方: python -I -X utf8 mutate.py <木> <M1|M2|M2b|M3>
import sys
root, mu = sys.argv[1], sys.argv[2]
M = {
    # 信号 s から産出の効きを外す（儲けを能力で数える）
    'M1': ('PriceOfBread.SimCore/FactoryEquipment.cs', 'a.Profit += profit; a.Seats += p.Scale;', 'a.Profit += p.MadeOutput > 0 ? profit * p.Capacity / p.MadeOutput : profit; a.Seats += p.Scale;'),
    # 国営の点数に埋まりの掛けを戻す（本線・上流の口）
    'M2': ('PriceOfBread.SimCore/SelfPlay.cs', 'double score = sig * (1.0 + FacilityBuildIdleWeight * idle);', 'double score = sig * (1.0 + FacilityBuildIdleWeight * idle); if (score > 0) score *= FactoryEquipment.FillOf(pr);'),
    'M2b': ('PriceOfBread.SimCore/SelfPlay.cs', 'Consider(ri, starved, us);', 'Consider(ri, starved, us * FactoryEquipment.FillOf(upstream));'),
    # 電動機の親に蒸気機関の財を足す
    'M3': ('PriceOfBread.SimCore/Discovery.cs', '        double a = g0 >= 0 && g0 < eng.Length ? eng[g0] : 0;\n', '        double a = g0 >= 0 && g0 < eng.Length ? eng[g0] : 0;\n        if (d.Name == "電動機") a += eng[Catalog.SteamEngineId];\n'),
}
f, a, b = M[mu]
p = root + '/' + f
t = open(p, 'rb').read().decode('utf-8')
assert t.count(a) == 1, f'{mu}: 置き換える行が {t.count(a)} 件'
open(p, 'wb').write(t.replace(a, b).encode('utf-8'))
print(mu, f, '当てた')
