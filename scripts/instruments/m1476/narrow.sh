#!/usr/bin/env bash
# (1476) 合流：合わせた木の絞った試験（m1470/narrow.sh の写し・束は pob_filter〔fixed28・scan・ins〕＋入れる線〔ml・fin・pr・qc〕の差分で変えた名を Tests/ で grep して当たったクラス＋DiscoveryContactMechanismTests・GoodIdGuardTests・SaveRoundTripTests・ConservationTests）と savetest・leakhunt。
#   束の側は Category!=FullLength（InstrumentsTests の〈接触の内訳は…記帳される〉は外れる＝DiscoveryContactMechanismTests を足したクラスに入れた）・足したクラスは FullLength を含むまま（ConservationTests の 3 本）。
#   bash narrow.sh <作業フォルダ（D:/…）> <名>
WK=${1:?作業フォルダ}; N=${2:?名}; mkdir -p $WK/tmp
export TEMP=$WK/tmp TMP=$WK/tmp
cd "$(dirname "$0")/../../.."; A=$WK/art
. scripts/instruments/suite/filters.sh
dotnet build PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $WK/build_$N.txt 2>&1 || { echo BUILDFAIL; exit 1; }
C="RailPairedBuyTests RailBuyGateWorldTests RailProcureNationalTests TrRailNationalPhiTests RailByRegionTests RailNeedByOutputTests TransportInstrumentTests InstrumentColumnTests InstrumentHookClosureTests AiFirstWaveTests ImmigrationLawTargetTests ImmigrationPrefRoomCapTests ReceiveCapRoomTests InvfinInstrumentTests OnDoubleReadScanTests CapitalCouponWriteDownTests CapitalDividendHostRentTests CapitalReturnPolicyRateTests FiscalTests RefactorBundle1Tests CreditHoardGuardTests CreditTests PolicyPoliticsTests SatReadersToDiscontentTests InvariantTests CultureRealmTableTests CultureRealmTests FormationLabelTests CapitalMatchesReferenceTests LandmassTests RecipeCostTests OpeningBakeTests HistoricalReferenceTests DiscoveryContactMechanismTests GoodIdGuardTests SaveRoundTripTests ConservationTests"
F="$(pob_filter fixed28 scan ins)"; for c in $C; do F="$F|FullyQualifiedName~$c"; done
echo "$F" > $WK/filter_$N.txt
dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --list-tests --filter "$F" 2>/dev/null | grep -c "^    " > $WK/list_$N.txt
dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "$F" --logger "trx;LogFileName=$N.trx" --results-directory $WK/trx > $WK/t_$N.txt 2>&1
RC=$?; grep -E "合計|失敗 |Failed |成功:|失敗:" $WK/t_$N.txt | head -20
if [ "${NOSAVE:-}" != 1 ]; then
  dotnet build PriceOfBread.Runner -c Release --artifacts-path $A -v q -nologo > $WK/buildr_$N.txt 2>&1 || { echo RUNNERBUILDFAIL; exit 1; }
  R=$(ls $A/bin/PriceOfBread.Runner/release/PriceOfBread.Runner.exe 2>/dev/null | head -1)
  "$R" savetest > $WK/savetest_$N.txt 2>&1; echo "savetest rc=$? $(tail -1 $WK/savetest_$N.txt)"
  "$R" leakhunt > $WK/leakhunt_$N.txt 2>&1; echo "leakhunt rc=$? $(tail -1 $WK/leakhunt_$N.txt)"
fi
exit $RC
