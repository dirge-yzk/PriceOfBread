#!/usr/bin/env bash
# (1450) c156fx：係数 0 の木の絞った試験（㉜：差分で変えた名 PolicyRateFxWeight を Tests/ で grep＝0 件・為替と政策金利を読む試験のクラス・新しい試験・㉘ の束・
#   DiscoveryContactMechanismTests を入れたので InstrumentsTests の〈接触の内訳は…記帳される〉を外す）と savetest・leakhunt。
#   bash narrow.sh <作業フォルダ（D:/…）> <名>
WK=${1:?作業フォルダ}; N=${2:?名}; mkdir -p $WK/tmp
export TEMP=$WK/tmp TMP=$WK/tmp
cd "$(dirname "$0")/../../.."; A=$WK/art
dotnet build PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $WK/build_$N.txt 2>&1 || { echo BUILDFAIL; exit 1; }
C="FxPolicyRateTests DormantIdentityTests CoefficientRelationTests CapitalCouponWriteDownTests CapitalDividendHostRentTests ConservationTests DevaluationCapReliefTests DissolveNationTests FiscalTests LuxuryIncomeTests MultiNationTests PriceLevelPressureTests FsxTests RefactorBundle1Tests SmallFixes471Tests TradeClearingTests WarThemeTests InitialDefaultsTests PriceLevelCeilFreeTests StartWarmupTests IndustrializationReaderTests UnitTypeTests InstrumentsTests WriterRatchetTests ValueCountRatchetTests DerivedValueRatchetTests DiscoveryContactMechanismTests"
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
