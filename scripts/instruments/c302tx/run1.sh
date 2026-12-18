#!/usr/bin/env bash
# (2057) c302tx 1 回目の確かめ：ビルド・対象の試験（呼び手を含む）・走査の束（fixed28）。
# 使い方：bash run1.sh <木> <出力フォルダ>   隔離ビルド D:/PoB_work/c302tx_art
T="${1:?木}"; O="${2:?出力}"; mkdir -p "$O"
cd "$T" || exit 2
source scripts/instruments/suite/filters.sh
ART=D:/PoB_work/c302tx_art
if ! dotnet build PriceOfBread.Tests -c Release --artifacts-path "$ART" > "$O/build.log" 2>&1; then echo "BUILD FAILED"; tail -30 "$O/build.log"; echo fail > "$O/run1.done"; exit 3; fi
F="FullyQualifiedName~RehomeKeepProducedTests|FullyQualifiedName~NationgoodOutputEventTests|FullyQualifiedName~FiscalTests|FullyQualifiedName~TransportInstrumentTests|FullyQualifiedName~RevoltIgnitionTests|FullyQualifiedName~InstrumentsTests|FullyQualifiedName~InvariantTests|FullyQualifiedName~StateProcureLedgerTests"
dotnet test PriceOfBread.Tests -c Release --no-build --artifacts-path "$ART" --filter "$F" --logger "trx;LogFileName=target.trx" --results-directory "$O" > "$O/target.log" 2>&1
R1=$?
echo "target rc=$R1" > "$O/target.done"
dotnet test PriceOfBread.Tests -c Release --no-build --artifacts-path "$ART" --filter "$(pob_filter fixed28)" --logger "trx;LogFileName=fixed28.trx" --results-directory "$O" > "$O/fixed28.log" 2>&1
R2=$?
echo "target rc=$R1 fixed28 rc=$R2" | tee "$O/run1.done"
