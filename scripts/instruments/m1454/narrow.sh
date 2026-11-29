#!/usr/bin/env bash
# (1454) 合流：合わせた木の絞った試験（c156fx/narrow.sh の写し・束を fx と mp の絞った試験の当たったクラスと rb・sp の試験と ㉘ の束の和へ替えた・
#   DiscoveryContactMechanismTests を入れたので InstrumentsTests の〈接触の内訳は…記帳される〉を外す）と savetest・leakhunt。
#   bash narrow.sh <作業フォルダ（D:/…）> <名>
WK=${1:?作業フォルダ}; N=${2:?名}; mkdir -p $WK/tmp
export TEMP=$WK/tmp TMP=$WK/tmp
cd "$(dirname "$0")/../../.."; A=$WK/art
dotnet build PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $WK/build_$N.txt 2>&1 || { echo BUILDFAIL; exit 1; }
C="AgeLayoutTests AiFirstWaveTests CapitalCouponWriteDownTests CapitalDividendHostRentTests ClearingLowerBoundTests ClearingScopeTests CoefficientRelationTests ConservationTests DerivedValueRatchetTests DestFoodSymmetryTests DevaluationCapReliefTests DiscoveryContactMechanismTests DiscoveryScoreTests DissolveNationTests DormantIdentityTests FiscalTests FsxTests FxPolicyRateTests GenderTests HungerFlightTests ImmigrationPrefRoomCapTests IndustrializationReaderTests InitialDefaultsTests InstrumentColumnTests InstrumentHookClosureTests InstrumentsTests LuxuryIncomeTests MilitaryTests MultiNationTests NationModelTests PriceLevelCeilFreeTests PriceLevelPressureTests RailByRegionTests RailInfraTransportTests RailNeedByOutputTests RailProcureNationalTests ReceiveCapRoomTests RefactorBundle1Tests SaveRoundTripTests SmallFixes471Tests StartWarmupTests TerritoryTests TradeClearingTests TransportInstrumentTests UnitTypeTests ValueCountRatchetTests WarThemeTests WriterRatchetTests"
F=""; for c in $C; do F="$F${F:+|}FullyQualifiedName~$c"; done
F="($F)&FullyQualifiedName!~接触の内訳は売り手の解禁済みと買い手の未解禁にだけ記帳される"
dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "$F" --logger "trx;LogFileName=$N.trx" --results-directory $WK/trx > $WK/t_$N.txt 2>&1
RC=$?; grep -E "合計|失敗 |Failed |成功:|失敗:" $WK/t_$N.txt | head -20
if [ "${NOSAVE:-}" != 1 ]; then
  dotnet build PriceOfBread.Runner -c Release --artifacts-path $A -v q -nologo > $WK/buildr_$N.txt 2>&1 || { echo RUNNERBUILDFAIL; exit 1; }
  R=$(ls $A/bin/PriceOfBread.Runner/release/PriceOfBread.Runner.exe 2>/dev/null | head -1)
  "$R" savetest > $WK/savetest_$N.txt 2>&1; echo "savetest rc=$? $(tail -1 $WK/savetest_$N.txt)"
  "$R" leakhunt > $WK/leakhunt_$N.txt 2>&1; echo "leakhunt rc=$? $(tail -1 $WK/leakhunt_$N.txt)"
fi
exit $RC
