#!/usr/bin/env bash
cd D:/PoB_work/c173pd_work/mut2 || exit 9
OUT=D:/PoB_work/c173pd_work/mutres2
mkdir -p $OUT
for k in none m4 m5; do
  python D:/PoB_work/c173pd_work/mutate2.py $k > $OUT/$k.txt
  dotnet build PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path D:/PoB_work/c173pd_art2 -v q -nologo > $OUT/$k.build.txt 2>&1 || { echo "build fail $k" >> $OUT/$k.txt; continue; }
  F="FullyQualifiedName~DistributeCumShareTests|FullyQualifiedName~EmptyPopEstateTests"
  dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --no-build --artifacts-path D:/PoB_work/c173pd_art2 --filter "$F" --logger "trx;LogFileName=$k.trx" --results-directory $OUT -v q -nologo > $OUT/$k.test.txt 2>&1
  echo "rc=$?" >> $OUT/$k.txt
done
python D:/PoB_work/c173pd_work/mutate2.py none > /dev/null
