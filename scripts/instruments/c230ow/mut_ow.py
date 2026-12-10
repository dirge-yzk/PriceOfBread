# (1776) c230ow 突然変異（使い捨ての木で Discovery.cs を書き換える・バイトで読み書き）。
# 使い方：python -I -X utf8 mut_ow.py <木> <μ の名＝mu1..mu5>
import sys
tree, mu = sys.argv[1], sys.argv[2]
p = f'{tree}/PriceOfBread.SimCore/Discovery.cs'
s = open(p, 'rb').read().decode('utf-8')
M = {
    # μ1 a÷labN に戻す（labN を常に数え、世界の和の代わりに自国の全ての労働を分母に）
    'mu1': [("                if (engineerOut is not null) labN += LaborUse(p);", "                labN += LaborUse(p);"),
            ("OwnWorldShare(row, aRow, aWorldRow, c)", "OwnWorldShare(row, aRow, labN, c)")],
    # μ2 分母を自国の a にする（s＝1）
    'mu2': [("        double sh = a / aWorld;", "        double sh = a / a;")],
    # μ3 世界の和を g0 の財だけで数える
    'mu3': [("(stockOn || worldOut is not null) ? ParentEngineers(row, rp!, engW) : double.NaN;",
             "(stockOn || worldOut is not null) ? engW[d.Replaces >= 0 ? d.Replaces : d.Good] : double.NaN;")],
    # μ4 世界の和を Step の中で国ごとに数える（見え方の世界の和を読まず自国の eng）
    'mu4': [("        double[]? engW = view?.EngWorld ?? eng;", "        double[]? engW = eng;")],
    # μ6 世界の和を Nations の逆の順に積む（足し順が決定的でも Nations の順でない）
    'mu6': [("        foreach (var w in worlds)\n            foreach (var r in w.Regions)\n            {\n                foreach (var p in r.Producers)   // 州の State は見ない",
             "        foreach (var w in worlds.Reverse())\n            foreach (var r in w.Regions)\n            {\n                foreach (var p in r.Producers)   // 州の State は見ない")],
    # μ5 世界の和 0 で 1 を返す
    'mu5': [("        if (!(a > 0) || !(aWorld > 0) || ", "        if (!(aWorld > 0)) return 1.0;\n        if (!(a > 0) || ")],
}
for old, new in M[mu]:
    n = s.count(old)
    if n != 1: sys.exit(f'{mu}: 置き換える文が {n} 件（1 件のはず）: {old[:50]}')
    s = s.replace(old, new)
open(p, 'wb').write(s.encode('utf-8'))
print(f'{mu}: 書き換えた')
