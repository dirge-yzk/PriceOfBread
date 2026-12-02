#!/usr/bin/env bash
# (1550) 合流（m1533 の写し）：合わせた木（ry・zn・zj・zp・pd・lk・un）で WriterRatchetTests のクラスだけを回す（⓪ の前に赤の行を取り直すため・★(749)）。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1550_work/wr.mark bash scripts/instruments/m1550/wr.sh <作業フォルダ（D:/…）>   （run_in_background で起こす）
WK=${1:?作業フォルダ}; mkdir -p $WK/tmp
export AVALONIA_TELEMETRY_OPTOUT=1 TEMP=$WK/tmp TMP=$WK/tmp MSBUILDDISABLENODEREUSE=1
cd "$(dirname "$0")/../../.."
echo "HEAD=$(git rev-parse --short=9 HEAD) $(date '+%F %T')"
dotnet build PriceOfBread.Tests -c Release --artifacts-path $WK/art -v q -nologo > $WK/build.txt 2>&1 || { echo BUILDFAIL; exit 1; }
dotnet test PriceOfBread.Tests -c Release --artifacts-path $WK/art --no-build --filter "FullyQualifiedName~WriterRatchetTests" > $WK/t_wr.txt 2>&1
RC=$?
echo "rc=$RC $(grep -E '合計' $WK/t_wr.txt | tail -1) $(date '+%F %T')"
exit $RC
