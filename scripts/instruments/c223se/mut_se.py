# (1750) c223se 突然変異の台本：使い捨ての木に 1 つずつ変異を入れ、試験を名指しの --filter で回し、門ごとの赤と緑を表にする。
# 使い方：python -I -X utf8 mut_se.py <使い捨ての木> <成果物の置き場> <出力の表>
# 各変異はファイルの 1 か所の置き換え（置き換えの元が 1 回だけ現れることを確かめる）。回した後は元へ戻す。
import os, subprocess, sys, re

TREE, ART, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(os.path.dirname(OUT), exist_ok=True)
ES = 'PriceOfBread.SimCore/EconomyStep.cs'
GATES = 'FullyQualifiedName~PowerByRecipeTests'
MUTS = [
    ('μ1', '能力に値段で決まる (1＋0.3) を戻す', ES,
     'productivityMultiplier * region.ProductivityBonus * (1.0 + coef.EffBoost * s.EffFill)\n',
     'productivityMultiplier * region.ProductivityBonus * (1.0 + coef.EffBoost * s.EffFill) * (1.0 + 0.3 * (s.BuysLabor && 0.3 * region.Markets[s.GoodId].Price > 0.05 * region.Markets[Catalog.CoalId].Price ? 1.0 : 0.0))\n',
     ''),
    ('μ2', 'InputCostPerUnit の労働の投入に 0.6', ES,
     'c += market.Markets[inp.GoodId].Price * inp.QtyPerOutput;',
     'c += market.Markets[inp.GoodId].Price * inp.QtyPerOutput * (inp.GoodId == Catalog.LaborId && s.BuysLabor ? 0.6 : 1.0);',
     ''),
    ('μ3', 'PowerShare を 0 に固定', ES,
     'double m = powered / all;',
     'double m = 0.0 * powered / all;',
     '|FullyQualifiedName~LaborWeightTests.T5_'),
    ('μ8', '既定でないレシピを全て動力に数える', ES,
     'if (s.RecipeName is "蒸気機関" or "電動") powered += s.Output;',
     'if (s.RecipeName.Length != 0) powered += s.Output;',
     '|FullyQualifiedName~LaborWeightTests.T5_'),
    ('μ4', 'SteamBoost を係数へ戻す', 'PriceOfBread.SimCore/Coefficients.p02_borrow_polity_epidemic.cs',
     '    public double EffPerOutput',
     '    public double SteamBoost = 0.3;\n    public double EffPerOutput',
     '|FullyQualifiedName~DormantIdentityTests.削除した休眠の係数は戻っていない|FullyQualifiedName~DormantIdentityTests.係数は全て本体のどこかで読まれる'),
    ('μ5', 'Region.GridCapacity を戻し 1 行で読む', 'PriceOfBread.SimCore/Model.cs',
     '    public double RailTrack;\n',
     '    public double RailTrack;\n    public double GridCapacity;\n    public double GridCapacityRead => GridCapacity;\n',
     '|FullyQualifiedName~RetiredNameRosterTests'),
    ('μ6', 'InputCostPerUnit で電力の投入を数えない', ES,
     '            c += market.Markets[inp.GoodId].Price * inp.QtyPerOutput;',
     '            if (inp.GoodId != Catalog.ElectricityId) c += market.Markets[inp.GoodId].Price * inp.QtyPerOutput;',
     ''),
    ('μ7', '工場の投入の決済で売り手の売上を落とす', ES,
     '                ic += pay;\n                revenue[inp.GoodId] += pay;\n',
     '                ic += pay;\n',
     ''),
]


def run(cmd, log):
    with open(log, 'wb') as f:
        return subprocess.run(cmd, cwd=TREE, stdout=f, stderr=subprocess.STDOUT).returncode


rows = []
for key, desc, rel, old, new, extra in MUTS:
    p = os.path.join(TREE, rel)
    orig = open(p, 'rb').read()
    s = orig.decode('utf-8')
    n = s.count(old)
    if n != 1:
        rows.append((key, desc, f'置き換えの元が {n} 回', '', '')); continue
    open(p, 'wb').write(s.replace(old, new).encode('utf-8'))
    try:
        log = os.path.join(os.path.dirname(OUT), f'mut_{key}.log')
        rc = run(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART], log + '.build')
        if rc != 0:
            rows.append((key, desc, 'ビルドの失敗', '', '')); continue
        run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', ART, '--filter', GATES + extra], log)
        txt = open(log, 'rb').read().decode('utf-8', 'replace')
        fails = sorted(set(re.findall(r'^\s+失敗 PriceOfBread\.Tests\.([^\s\[]+)', txt, re.M)))
        summ = re.findall(r'失敗:\s+(\d+)、合格:\s+(\d+)', txt)
        rows.append((key, desc, '赤 ' + ('・'.join(fails) if fails else 'なし'), f'失敗 {summ[-1][0]}・合格 {summ[-1][1]}' if summ else '集計なし', log))
    finally:
        open(p, 'wb').write(orig)

with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
    f.write('変異\t中身\t赤になった試験\t件数\tログ\n')
    for r in rows:
        f.write('\t'.join(r) + '\n')
print(open(OUT, encoding='utf-8').read())
