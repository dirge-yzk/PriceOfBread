#!/usr/bin/env bash
# (1488) c162pc0：㉘ の固定の束・走査の束（GoodIdGuardTests・ScalarDeletionTests を含む）・足した試験と閉じの番人を 1 回で回す。
#   呼び方： bash scripts/instruments/tools/bg.sh D:/PoB_work/c162pc0_work/t28.done bash scripts/instruments/c162pc0/t28.sh
cd "$(dirname "$0")/../../.."
. scripts/instruments/suite/filters.sh
F="$(pob_filter fixed28 scan)|FullyQualifiedName~InstrumentsPricecostTests|FullyQualifiedName~InstrumentHookClosureTests"
dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c162pc0_work/art --filter "$F" --nologo -v q --logger "trx;LogFileName=D:/PoB_work/c162pc0_work/t28.trx" 2>&1 | grep -E "失敗|Failed|error|合格|Passed" | tail -40
exit ${PIPESTATUS[0]}
