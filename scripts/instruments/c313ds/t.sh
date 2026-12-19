#!/usr/bin/env bash
# (2100) c313ds 絞った試験を 1 回（(2086) c309ds の t.sh の写し・作業フォルダを c313ds_work へ）。印 $W/$TAG.done。
#   呼び方：TREE=<木> ART=<成果物> TAG=<名> F=<filter> bash t.sh
W=${W:-D:/PoB_work/c313ds_work}
cd "${TREE:?木}"
A=${ART:?成果物}
TAG=${TAG:?名}
F=${F:-"FullyQualifiedName~OpeningTransportTests"}
mkdir -p $W/tmp_$TAG; export TEMP=$W/tmp_$TAG TMP=$W/tmp_$TAG
rm -f $W/$TAG.done
if dotnet build PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $W/$TAG.build 2>&1; then
  dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "$F" --logger "trx;LogFileName=$TAG.trx" --logger "console;verbosity=detailed" --results-directory $W > $W/$TAG.log 2>&1
  echo "rc=0 test_rc=$? $(date +%T)" > $W/$TAG.done
else echo "BUILDFAIL $(date +%T)" > $W/$TAG.done; fi
