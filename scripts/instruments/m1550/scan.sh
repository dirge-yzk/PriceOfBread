#!/usr/bin/env bash
# (1550) 合流（m1533 の写し）：最後の頭（m1523/scan.sh の写し）の走査の番人（pob_filter scan・隔離ビルド）。結果は <作業フォルダ>/scan.txt。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1550_work/scan.mark bash scripts/instruments/m1550/scan.sh <作業フォルダ（D:/…）>   （run_in_background で起こす）
WK=${1:?作業フォルダ}; mkdir -p $WK/tmp
export AVALONIA_TELEMETRY_OPTOUT=1 TEMP=$WK/tmp TMP=$WK/tmp MSBUILDDISABLENODEREUSE=1
cd "$(dirname "$0")/../../.."
. scripts/instruments/suite/filters.sh
F=$(pob_filter scan) || exit 2
echo "HEAD=$(git rev-parse --short HEAD) $(date '+%F %T')" > $WK/scan.txt
dotnet build PriceOfBread.Tests -c Release --artifacts-path $WK/art -v q -nologo -nodeReuse:false > $WK/build.txt 2>&1 || { echo "BUILDFAIL" >> $WK/scan.txt; exit 1; }
dotnet test PriceOfBread.Tests -c Release --artifacts-path $WK/art --no-build --filter "$F" >> $WK/scan.txt 2>&1
RC=$?; echo "scan rc=$RC $(date '+%F %T')" >> $WK/scan.txt; exit $RC
