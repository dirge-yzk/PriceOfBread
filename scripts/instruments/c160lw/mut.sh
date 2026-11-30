#!/usr/bin/env bash
# (1478) c160lw：突然変異を使い捨ての木で 1 本ずつ当て、触れた試験のクラスだけを回して赤と緑を数える。
#   bash mut.sh <使い捨ての木（D:/…）> <作業フォルダ（D:/…）> <出力（measurements/…/mutation.txt）>
T=${1:?木}; WK=${2:?作業}; O=${3:?出力}; HERE="$(cd "$(dirname "$0")" && pwd)"; mkdir -p $WK/mtmp $WK/mtrx "$(dirname "$O")"
export AVALONIA_TELEMETRY_OPTOUT=1 TEMP=$WK/mtmp TMP=$WK/mtmp
A=$WK/mart
echo "# (1478) c160lw 突然変異 木=$(git -C "$T" rev-parse --short HEAD) $(date '+%F %T')" > "$O"
one() {  # <名> <クラス>
  cd "$T" || exit 1
  git checkout -q -- PriceOfBread.SimCore || exit 1
  [ "$1" = base ] || python -X utf8 -I "$HERE/mut.py" "$T" "$1" || { echo "$1 当て損ね" >> "$O"; return; }
  dotnet build PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $WK/mbuild_$1.txt 2>&1 || { echo "$1 BUILDFAIL" >> "$O"; return; }
  dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "FullyQualifiedName~$2" --logger "trx;LogFileName=$1.trx" --results-directory $WK/mtrx > $WK/mt_$1.txt 2>&1
  echo "$1 [$2] rc=$? $(grep -E '合計|成功|失敗' $WK/mt_$1.txt | grep -vE '^\s+失敗 ' | tr -s ' \r\n' ' ')" >> "$O"
  grep -E "^\s+失敗 " $WK/mt_$1.txt | sed 's/\[[^]]*\]$//' | sort -u | head -8 >> "$O"
}
one base "InstrumentHookClosureTests|FullyQualifiedName~InvfinInstrumentTests|FullyQualifiedName~CapitalMatchesReferenceTests"
one μ1 InstrumentHookClosureTests
one μ1b InstrumentHookClosureTests
one μ2 InvfinInstrumentTests
one μ3 CapitalMatchesReferenceTests
cd "$T" && git checkout -q -- PriceOfBread.SimCore
echo "# 終わり $(date '+%F %T')" >> "$O"
