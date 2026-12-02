#!/usr/bin/env bash
cd D:/PoB_work/c173pd_work/mut || exit 9
OUT=D:/PoB_work/c173pd_work/mutres
mkdir -p $OUT
for k in none m1 m2 m3; do
  python D:/PoB_work/c173pd_work/mutate.py $k > $OUT/$k.txt
  dotnet build PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path D:/PoB_work/c173pd_art -v q -nologo > $OUT/$k.build.txt 2>&1 || { echo "build fail $k" >> $OUT/$k.txt; continue; }
  F="FullyQualifiedName~DistributeCumShareTests"
  if [ $k = none ] || [ $k = m1 ]; then F="$F|FullyQualifiedName~EmptyPopEstateTests|FullyQualifiedName~ConservationTests.按分|FullyQualifiedName~InvariantTests"; fi
  dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --no-build --artifacts-path D:/PoB_work/c173pd_art --filter "$F" --logger "trx;LogFileName=$k.trx" --results-directory $OUT -v q -nologo > $OUT/$k.test.txt 2>&1
  echo "rc=$?" >> $OUT/$k.txt
done
python D:/PoB_work/c173pd_work/mutate.py none > /dev/null
rm -f D:/PoB_work/c173pd_work/mut/PriceOfBread.SimCore/Model.cs.orig.unused
