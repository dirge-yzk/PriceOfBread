# (2087) c309wp 門の試験の束を 1 本の木で回す（隔離ビルド・結果は作業フォルダへ）。
# 呼び方：bash scripts/instruments/c309wp/t.sh <木> <札>  → D:/PoB_work/c309wp_work/t_<札>.{log,build,trx,done}
T=$1; TAG=$2
W=D:/PoB_work/c309wp_work
rm -f $W/t_$TAG.done
mkdir -p $W/tmp_t$TAG; export TEMP=$W/tmp_t$TAG TMP=$W/tmp_t$TAG
F="FullyQualifiedName~HouseholdProductionTests|FullyQualifiedName~HouseholdPaperTests|FullyQualifiedName~FullChainTests.全50財|FullyQualifiedName~LiquorFoldTests|FullyQualifiedName~MeatPriceDataTests|FullyQualifiedName~RagPaperRecipeTests|FullyQualifiedName~DiscoveryScoreTests|FullyQualifiedName~BreakDetectionTests|FullyQualifiedName~SulfuricAcidSodaAshTests|FullyQualifiedName~HouseholdLumberRingTests"
cd $T
A=$W/art_t$TAG
if dotnet build PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $W/t_$TAG.build 2>&1; then
  dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "$F" --logger "trx;LogFileName=t_$TAG.trx" --results-directory $W > $W/t_$TAG.log 2>&1
  echo "rc=$? $(date +%T)" > $W/t_$TAG.done
else
  echo "BUILDFAIL $(date +%T)" > $W/t_$TAG.done
fi
