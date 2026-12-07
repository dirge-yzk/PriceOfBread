# (1690) c204fj 注：旗 EquipFillPeaceNeed は (1690) で焼き込んだ（定義と旗 0 の道は消えた）＝この台本は過去の記録で、今の木では当てる字が無い。字は変えていない。
# (1650) c195vc 突然変異（使い捨ての木で 1 本ずつ当て、EquipFillPeaceNeedTests を回して門ごとの赤と緑を書く）
#   python -I -X utf8 mutants.py <使い捨ての木> <成果物の置き場> <出力>
import os, sys, subprocess, re
T, ART, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
E, M = 'PriceOfBread.SimCore/EconomyStep.cs', 'PriceOfBread.SimCore/Military.cs'
MU = [
 ('元', '突然変異なし（元の形）', E, '(coef.EquipFillPeaceNeed > 0 ? region.MilitaryScalePeace : region.MilitaryScale) * milRates[b] * mul;', '(coef.EquipFillPeaceNeed > 0 ? region.MilitaryScalePeace : region.MilitaryScale) * milRates[b] * mul;'),
 ('μ0', '旗 0（何もしない実装＝エンジンが旗を読まない）', E, '(coef.EquipFillPeaceNeed > 0 ? region.MilitaryScalePeace : region.MilitaryScale) * milRates[b] * mul;', '(false ? region.MilitaryScalePeace : region.MilitaryScale) * milRates[b] * mul;'),
 ('μ1', '旗 1 の枝で旧の分母へ戻す（平時の必要×戦時の倍率）', E, '(coef.EquipFillPeaceNeed > 0 ? region.MilitaryScalePeace : region.MilitaryScale) * milRates[b] * mul;', '(coef.EquipFillPeaceNeed > 0 ? region.MilitaryScalePeace * region.MilitaryWarMultLast : region.MilitaryScale) * milRates[b] * mul;'),
 ('μ2', '薄めを 2 回（耐久品の持ち分を 2 乗）', E, 'return want * (target > Eps ? PoliticalQuantities.Clamp01(a / target) : 1.0);', 'return want * (target > Eps ? PoliticalQuantities.Clamp01(a / target) * PoliticalQuantities.Clamp01(a / target) : 1.0);'),
 ('μ3', '平時と戦時の目標を取り違える（装備の決済の目標に MilitaryScale を渡す）', E, 'milRates[b], region.MilitaryScalePeace, mul, region.ArmsStock, opening)', 'milRates[b], region.MilitaryScale, mul, region.ArmsStock, opening)'),
 ('μ4', '首都州でない州の充足を読む（Military.Step）', M, 'double equipFillEff = w.Region.MilitaryEquipFill;', 'double equipFillEff = w.Regions[w.Regions.Count - 1].MilitaryEquipFill;'),
]
def sh(args):
    return subprocess.run(args, cwd=T, capture_output=True, text=True, encoding='utf-8', errors='replace')
lines = ['(1650) c195vc 突然変異の表（使い捨ての木 %s・試験 EquipFillPeaceNeedTests）' % T, '突然変異\t中身\t門ごとの結果（T1・T1z・T2・T3・T4）\tビルド']
names = {'旗1では': 'T1', '旗0では': 'T1z', '武器も予算も0': 'T2', '平時は': 'T3', '計器equipden': 'T4'}
for key, what, f, old, new in MU:
    p = os.path.join(T, f); b = open(p, 'rb').read()
    o, n = old.encode('utf-8'), new.encode('utf-8')
    assert b.count(o) == 1, (key, b.count(o))
    open(p, 'wb').write(b.replace(o, n))
    try:
        bd = sh(['dotnet', 'build', 'PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '--artifacts-path', ART])
        if bd.returncode != 0: lines.append('%s\t%s\tビルドの失敗\t%d' % (key, what, bd.returncode)); continue
        tr = sh(['dotnet', 'test', 'PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '--no-build', '--artifacts-path', ART,
                 '--filter', 'FullyQualifiedName~EquipFillPeaceNeedTests', '--logger', 'console;verbosity=normal'])
        res = {}
        for l in tr.stdout.splitlines():
            m = re.search(r'(成功|失敗|Passed|Failed)\s+PriceOfBread\.Tests\.EquipFillPeaceNeedTests\.(\S+)', l)
            if m:
                tag = next((v for k, v in names.items() if m.group(2).startswith(k)), m.group(2))
                res[tag] = '緑' if m.group(1) in ('成功', 'Passed') else '赤'
        lines.append('%s\t%s\t%s\t0' % (key, what, '・'.join('%s %s' % (t, res.get(t, '?')) for t in ('T1', 'T1z', 'T2', 'T3', 'T4'))))
    finally:
        open(p, 'wb').write(b)
open(OUT, 'wb').write(('\n'.join(lines) + '\n').encode('utf-8'))
