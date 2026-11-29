#!/usr/bin/env bash
# (1466) c158ro：㉘ の束（ソースを走査する番人）と RailOpsFromTrackTests を隔離ビルドで回す。bash scan.sh <木> <出力フォルダ> <タグ> [追加のフィルタ]
T="${1:?木}"; O="${2:?出力}"; TAG="${3:?タグ}"; EXTRA="${4:-}"
mkdir -p "$O"; export PYTHONUTF8=1
F="FullyQualifiedName~IndustrializationReaderTests|FullyQualifiedName~UnitTypeTests|FullyQualifiedName~InstrumentsTests|FullyQualifiedName~WriterRatchetTests|FullyQualifiedName~DormantIdentityTests|FullyQualifiedName~ValueCountRatchetTests|FullyQualifiedName~GoodIdGuardTests|FullyQualifiedName~RailOpsFromTrackTests"
[ -n "$EXTRA" ] && F="$F|$EXTRA"
cd "$T" || exit 9
dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c158ro_work/art --filter "$F" --logger "trx;LogFileName=$TAG.trx" --results-directory "$O" > "$O/$TAG.log" 2>&1
RC=$?
grep -E "合計|成功:|失敗:|Total|Passed!|Failed!|error CS" "$O/$TAG.log" | tail -5
exit $RC
