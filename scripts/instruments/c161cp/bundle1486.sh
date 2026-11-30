#!/usr/bin/env bash
# (1486) ㉘ の束（filters.sh の FIXED28_CLASSES）＋足した試験と ㉜ で当たったクラスを隔離ビルドで回し、trx を残す。続けて savetest と leakhunt。
#   bash scripts/instruments/c161cp/bundle1486.sh <作業フォルダ（E:/…）> [skipsl]
WK=${1:?作業フォルダ}; mkdir -p $WK/tmp $WK/trx
export TEMP=$WK/tmp TMP=$WK/tmp AVALONIA_TELEMETRY_OPTOUT=1
cd "$(dirname "$0")/../../.."; R=$(pwd); A=$WK/art; O=$WK/bundle.txt
. scripts/instruments/suite/filters.sh
EXTRA="${BUNDLE_EXTRA:-CapitalMatchesReferenceTests HistoricalReferenceTests GeographyCoverageTests OpeningBakeTests FormationLabelTests CaInstruments1206Tests CessionInstrumentTests ClearingLowerBoundTests ColonyPromotionTests ConservationTests DependencyCycleTests DestFoodSymmetryTests ForcedPeaceBlankTests HungerFlightTests ImmigrationPrefRoomCapTests InitialDefaultsTests LandOwnershipDataTests LiteracyTests MilitaryTests NationBriefTests PoliticsUnificationC148poTests ProtectorTests ReceiveCapRoomTests RecruitVacancyTests RegionLabelInvariantTests RouteTensionTests ScalarDeletionTests SerfInitialDataTests StartWarmupTests WarExitFromCapacityTests WarsVerdictColumnTests WarThemeTests}"
F="($(for c in $FIXED28_CLASSES $EXTRA; do printf 'FullyQualifiedName~%s|' $c; done | sed 's/|$//'))"
echo "# (1486) bundle 木=$R HEAD=$(git rev-parse --short HEAD) $(date '+%F %T')" > $O
echo "filter=$F" >> $O
dotnet build PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $WK/build_t.txt 2>&1 || { echo "BUILDFAIL" >> $O; tail -20 $WK/build_t.txt >> $O; exit 1; }
dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "$F" --logger "trx;LogFileName=bundle_$(git rev-parse --short HEAD).trx" --results-directory $WK/trx > $WK/t_bundle.txt 2>&1; R1=$?
echo "bundle rc=$R1 $(grep -E '合計|Total' $WK/t_bundle.txt | tail -1)" >> $O
grep -E "^\s+失敗 |^\s+Failed " $WK/t_bundle.txt >> $O
if [ "$2" != skipsl ]; then
  POB_WORK=$WK SAVELEAK_SRC=$R bash $R/scripts/instruments/saveleak.sh > /dev/null 2>&1
  echo "savetest: $(tail -2 $WK/savetest.txt 2>/dev/null | tr '\n' ' ')" >> $O
  echo "leakhunt: $(tail -3 $WK/leakhunt.txt 2>/dev/null | tr '\n' ' ')" >> $O
fi
echo "BUNDLEDONE $(date '+%F %T')" >> $O
