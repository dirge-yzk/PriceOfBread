# (2162) c330um 突然変異の置き換え。使い方：python -I -X utf8 mut.py <M1|M2> <apply|revert>
import sys
M = {
 "M1": ("PriceOfBread.SimCore/UnionBargaining.cs", b"EconomyStep.SalesShare(madeOut[pi], madeSum[gi])", b"madeOut[pi] / madeSum[gi]"),
 "M2": ("PriceOfBread.Tests/SbBargainTests.cs", b"sm[k] > 0 ? mk[k] / sm[k] : 0.0;", b"sm[k] > 0 ? hd[k] / 6.0 : 0.0;"),
}
name, mode = sys.argv[1], sys.argv[2]
path, a, b = M[name]
if mode == "revert": a, b = b, a
d = open(path, "rb").read()
assert d.count(a) == 1, (name, mode, d.count(a))
open(path, "wb").write(d.replace(a, b))
print(name, mode, "ok")
