#!/usr/bin/env bash
# (2098) c312dr 絞った試験を 1 回（使い捨ての木の数えの盤・突然変異の盤）。印 $W/$TAG.done。c309ds/t.sh の写し。
#   呼び方：TREE=<木> ART=<成果物> TAG=<名> F=<filter> bash t.sh
W=${W:-D:/PoB_work/c312dr_work}
cd "${TREE:?木}"
A=${ART:?成果物}
TAG=${TAG:?名}
F=${F:?filter}
mkdir -p $W/tmp_$TAG; export TEMP=$W/tmp_$TAG TMP=$W/tmp_$TAG
rm -f $W/$TAG.done
if dotnet build PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $W/$TAG.build 2>&1; then
  dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "$F" --logger "trx;LogFileName=$TAG.trx" --logger "console;verbosity=detailed" --results-directory $W > $W/$TAG.log 2>&1
  echo "rc=0 test_rc=$? $(date +%T)" > $W/$TAG.done
else echo "BUILDFAIL $(date +%T)" > $W/$TAG.done; fi
