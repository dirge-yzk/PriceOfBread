# (1758) c225pw 突然変異の台本：使い捨ての木に 1 つずつ変異を入れ、試験を名指しの --filter で回し、門ごとの赤と緑を表にする（mut_se.py の写し）。
# 使い方：python -I -X utf8 mut_pw.py <使い捨ての木> <成果物の置き場> <出力の表>
# 各変異はファイルの 1 か所の置き換え（置き換えの元が 1 回だけ現れることを確かめる）。回した後は元へ戻す。μ- は変異なし（全て緑の確かめ）。
import os, subprocess, sys, re

TREE, ART, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(os.path.dirname(OUT), exist_ok=True)
ES = 'PriceOfBread.SimCore/EconomyStep.cs'
CF = 'PriceOfBread.SimCore/Coefficients.p10_ai_silver_overrides.cs'
GATES = 'FullyQualifiedName~LaborRecipeCostPerHeadTests'
MUTS = [
    ('μ-', '変異なし', ES, 'own *= CoexistProductivityRatio(s, region);', 'own *= CoexistProductivityRatio(s, region);', ''),
    ('μ0', '旗の既定を 0（旧の道）', CF, 'public double LaborRecipeCostPerHead = 1;', 'public double LaborRecipeCostPerHead = 0;', ''),
    ('μ1', '比を外す', ES, 'own *= CoexistProductivityRatio(s, region);', 'own *= 1.0;', ''),
    ('μ2', '比でなく生産性の絶対値で割る', ES, 'own *= CoexistProductivityRatio(s, region);', 'own /= s.Productivity;', ''),
    ('μ3', '全ての名付きレシピに掛ける', ES,
     'internal static bool IsCoexistLaborRecipe(Producer s) => s.GoodId == Catalog.LaborId && s.RecipeName.Length > 0;',
     'internal static bool IsCoexistLaborRecipe(Producer s) => s.RecipeName.Length > 0;', ''),
    ('μ4', '頭数の配りを 1.0 に戻す', ES, '(headsOn && s.GoodId == Catalog.LaborId ? headsShare : 1.0)', '(headsOn && s.GoodId == Catalog.LaborId ? 1.0 : 1.0)', ''),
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
