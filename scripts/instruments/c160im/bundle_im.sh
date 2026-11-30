#!/usr/bin/env bash
# (1479) c160im 旗 1 の木で ㉘ の束（filters.sh の fixed28）＋㊴ の計器の束（ins）＋足した試験と ㉜ の一覧のクラスを隔離ビルドで回し、trx を残す。続けて savetest と leakhunt（saveleak.sh）。
#   bash scripts/instruments/c160im/bundle_im.sh <作業フォルダ（D:/…）>
WK=${1:?作業フォルダ}; mkdir -p $WK/tmp $WK/trx
export TEMP=$WK/tmp TMP=$WK/tmp AVALONIA_TELEMETRY_OPTOUT=1
cd "$(dirname "$0")/../../.."; R=$(pwd); A=$WK/art; O=$WK/bundle.txt
. scripts/instruments/suite/filters.sh
F="$(pob_filter fixed28 ins)"
for c in PriceSupplyImportOnceImTests ClearingFillInstrumentTests EconomyTests LaborClosedTests PriceStepDaysTests ServiceClosedTests StateEduDemandTests StateProcureLedgerTests TradeClearingTests MilitaryTests; do F="$F|FullyQualifiedName~$c"; done
H=$(git rev-parse --short HEAD)
echo "# (1479) bundle 木=$R HEAD=$H $(date '+%F %T')" > $O
echo "filter=$F" >> $O
dotnet build PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $WK/build_t.txt 2>&1 || { echo "BUILDFAIL" >> $O; tail -20 $WK/build_t.txt >> $O; exit 1; }
dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "$F" --logger "trx;LogFileName=bundle_$H.trx" --results-directory $WK/trx > $WK/t_bundle.txt 2>&1; R1=$?
echo "bundle rc=$R1 $(grep -E '合計|Total' $WK/t_bundle.txt | tail -1)" >> $O
grep -E "^\s+失敗 |^\s+Failed " $WK/t_bundle.txt >> $O
POB_WORK=$WK SAVELEAK_SRC=$R bash $R/scripts/instruments/saveleak.sh > /dev/null 2>&1
echo "savetest: $(tail -2 $WK/savetest.txt 2>/dev/null | tr '\n' ' ')" >> $O
echo "leakhunt: $(tail -3 $WK/leakhunt.txt 2>/dev/null | tr '\n' ' ')" >> $O
echo "BUNDLEDONE $(date '+%F %T')" >> $O
