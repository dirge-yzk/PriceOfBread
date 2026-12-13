cd D:/PoB_work/wt_c251rt
k=$1
python -I -X utf8 - $k <<'PY'
import sys
k=sys.argv[1]
p='PriceOfBread.SimCore/EconomyStep.cs'
o=open(p,'rb').read()
m={'mu6':(b"coef.ReignitionDemandFrac.Value * ReignitionBase(s, seatZero[pi]) - s.Output) * inp.QtyPerOutput * fill;",b"coef.ReignitionDemandFrac.Value * s.DesiredOutput - s.Output) * inp.QtyPerOutput * fill;"),
 'mu7':(b"Math.Max(0, coef.ReignitionDemandFrac.Value * reigBase - s.Output) * eq * trickleFill[pi] * ration[inp.GoodId];",b"Math.Max(0, coef.ReignitionDemandFrac.Value * s.DesiredOutput - s.Output) * eq * trickleFill[pi] * ration[inp.GoodId];")}
a,b=m[k]; assert o.count(a)==1
open(p,'wb').write(o.replace(a,b))
PY
git diff -U0 -- PriceOfBread.SimCore/EconomyStep.cs > measurements/m1847_20261213/$k.diff
dotnet build PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c251rt_art 2>&1 | grep -c " error "
dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c251rt_art --no-build --filter "FullyQualifiedName~ReignitionSeatZeroTests" 2>&1 | grep -E "^\s*失敗 |成功!|失敗!" | cut -c1-200 > measurements/m1847_20261213/${k}_result.txt
git checkout -- PriceOfBread.SimCore/EconomyStep.cs
cat measurements/m1847_20261213/${k}_result.txt
