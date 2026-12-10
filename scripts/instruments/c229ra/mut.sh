#!/bin/bash
# 突然変異 μ1〜μ6 を順に：適用→ビルド→名指しの試験→戻す。終わりに done の印。
T=D:/PoB_work/c229ra_work/mut
O=D:/PoB_work/c229ra_work/mutout
mkdir -p $O
cd $T
for k in m1 m2 m3 m4 m5 m6; do
  git checkout -q -- PriceOfBread.SimCore
  python -I -X utf8 D:/PoB_work/c229ra_work/mut.py $T $k > $O/$k.txt 2>&1
  dotnet build PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path D:/PoB_work/c229ra_mutart > $O/$k.build.log 2>&1
  grep -E " error " $O/$k.build.log | head -3 >> $O/$k.txt
  dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path D:/PoB_work/c229ra_mutart --no-build --filter "FullyQualifiedName~InvadeRationTests" --logger "console;verbosity=normal" > $O/$k.test.log 2>&1
  grep -E "^\s+(成功|失敗) |合計" $O/$k.test.log | sed 's/\[.*//' >> $O/$k.txt
done
git checkout -q -- PriceOfBread.SimCore
echo done > $O/done.mark
