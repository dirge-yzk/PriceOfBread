# (2089) c309hr 絞った試験を 1 回（隔離ビルド・trx）。呼び方：TREE=<木> ART=<成果物> TAG=<名> F=<絞り> W=<作業フォルダ> bash scripts/instruments/c309hr/t1.sh
W=${W:-D:/PoB_work/c309hr_work}
cd ${TREE:-D:/PoB_work/wt_c309hr}
A=${ART:-D:/PoB_work/c309hr_art}
TAG=${TAG:-impl}
F=${F:-"FullyQualifiedName~HouseholdLumberRingTests|FullyQualifiedName~HouseholdProductionTests|FullyQualifiedName~FullChainTests|FullyQualifiedName~LiquorFoldTests|FullyQualifiedName~MeatPriceDataTests"}
mkdir -p $W/tmp_$TAG; export TEMP=$W/tmp_$TAG TMP=$W/tmp_$TAG
rm -f $W/$TAG.done
if dotnet build PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $W/$TAG.build 2>&1; then
  dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "$F" --logger "trx;LogFileName=$TAG.trx" --results-directory $W > $W/$TAG.log 2>&1
  echo "rc=$? $(date +%T)" > $W/$TAG.done
else echo "BUILDFAIL $(date +%T)" > $W/$TAG.done; fi
