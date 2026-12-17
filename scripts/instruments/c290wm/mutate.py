# 使い捨ての木で突然変異を入れる（バイトで読み書き・改行を保つ）。使い方: python -I -X utf8 mutate.py <木> <m1|m2>
# m1/m2 共通：StateBuildSignalTests.SteerNonSeatSet をロンドンの州だけで何もしない形にする。m2 はさらに VaLimit を 0 にする。
import sys
tree, m = sys.argv[1], sys.argv[2]
def sub(rel, old, new):
    p = tree + '/' + rel
    b = open(p, 'rb').read()
    o = old.encode('utf-8'); n = new.encode('utf-8')
    assert b.count(o) == 1, (rel, old, b.count(o))
    open(p, 'wb').write(b.replace(o, n))
sub('PriceOfBread.Tests/StateBuildSignalTests.cs',
    '        var c = w.Coef;\n        double h = HMonth(w);\n        const double eps = 1e-9;',
    '        if (rg.Name == "ロンドン") return;\n        var c = w.Coef;\n        double h = HMonth(w);\n        const double eps = 1e-9;') if False else None
b = open(tree + '/PriceOfBread.Tests/StateBuildSignalTests.cs', 'rb').read()
crlf = b'\r\n' in b
nl = '\r\n' if crlf else '\n'
sub('PriceOfBread.Tests/StateBuildSignalTests.cs',
    'IReadOnlyList<(Producer P, double Rate)> set)' + nl + '    {' + nl,
    'IReadOnlyList<(Producer P, double Rate)> set)' + nl + '    {' + nl + '        if (rg.Name == "ロンドン") return;' + nl)
if m == 'm2':
    sub('PriceOfBread.Tests/BuildFillOutsideTests.cs', 'private const double VaLimit = 1e12;', 'private const double VaLimit = 0.0;')
