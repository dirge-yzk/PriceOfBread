# (2093) 絞った試験 1 回。TREE=<木> TAG=<名> W=<作業フォルダ> F=<絞り> bash scripts/instruments/c310pq/t1.sh
W=${W:-D:/PoB_work/c310pq_work}; cd ${TREE:-D:/PoB_work/wt_c310pq}; A=D:/PoB_work/c310pq_art; TAG=${TAG:-t}
F=${F:-"FullyQualifiedName~HouseholdPaperTests|FullyQualifiedName~HouseholdProductionTests|FullyQualifiedName~HouseholdLumberRingTests"}
mkdir -p $W/tmp_$TAG; export TEMP=$W/tmp_$TAG TMP=$W/tmp_$TAG; rm -f $W/$TAG.done
if dotnet build PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $W/$TAG.build 2>&1; then
  dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "$F" --logger "trx;LogFileName=$TAG.trx" --results-directory $W > $W/$TAG.log 2>&1
  echo "rc=$? $(date +%T)" > $W/$TAG.done
else echo "BUILDFAIL $(date +%T)" > $W/$TAG.done; fi
