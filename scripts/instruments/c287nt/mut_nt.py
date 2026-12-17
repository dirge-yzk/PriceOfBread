# (1995) c287nt の突然変異：使い捨ての木の Simulation.cs を 1 つずつ書き換える（バイトで読み書き・行の数を変えない）。
# 呼び方：python -I -X utf8 scripts/instruments/c287nt/mut_nt.py <木の Simulation.cs> <M1〜M5>
import sys
ELSE = 'else { oldOut[pr.GoodId] += q; oldName[pr.GoodId] ??= Catalog.RecipeLabel(pr.GoodId, pr.RecipeName); }'
M = {
    'M1': (ELSE, 'else { oldOut[pr.GoodId] += q; oldName[pr.GoodId] ??= pr.RecipeName; }'),                       # 旧の名を口でなく鍵そのもの（空の字）
    'M2': ('if (pr.RecipeName == Improvement.ArtisanRecipeName) {', 'if (pr.RecipeName == "職人") {'),             # 1582 の比べを旧の字のまま
    'M3': ('GoodId = gid, RecipeName = Improvement.ArtisanRecipeName,', 'GoodId = gid, RecipeName = "職人",'),      # 1059 の作り手の鍵を旧の字のまま
    'M4': (ELSE, 'else { oldOut[pr.GoodId] += q; oldName[pr.GoodId] ??= (pr.RecipeName.Length > 0 ? pr.RecipeName : "従来の製法"); }'),   # 〈従来の製法〉の分かれを戻す
    'M5': ('newName[pr.GoodId] ??= Catalog.RecipeLabel(pr.GoodId, pr.RecipeName); }', 'newName[pr.GoodId] ??= pr.RecipeName; }'),   # 新の名を口でなく鍵そのもの
}
p, k = sys.argv[1], sys.argv[2]
a, b = (x.encode() for x in M[k])
s = open(p, 'rb').read()
assert s.count(a) == 1, f'{k}: 元の字が 1 か所でない'
n = s.count(b'\n')
s = s.replace(a, b)
assert s.count(b'\n') == n
open(p, 'wb').write(s)
print(f'{k} 書き換えた')
