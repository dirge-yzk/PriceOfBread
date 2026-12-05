#!/usr/bin/env bash
# (1463) c158fe 突然変異 μ1・μ2・μ4：使い捨ての木で CultureRealmTableTests と CultureRealmTests だけを回し、赤になった試験の名を書く。
#   bash mut.sh <使い捨ての木> <作業フォルダ>     出力＝<作業フォルダ>/mut_result.txt
set -u
T=${1:?木}; W=${2:?作業フォルダ}; HERE="$(cd "$(dirname "$0")" && pwd)"
: > "$W/mut_result.txt"
for m in mu0 mu1 mu2 mu4; do
  ( cd "$T" && git checkout -q -- PriceOfBread.SimCore ) || exit 9
  python -X utf8 -I "$HERE/mut_apply.py" "$T" $m || { echo "$m 当たらない" >> "$W/mut_result.txt"; continue; }
  ( cd "$T" && dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path "$W/art_mut" --filter "FullyQualifiedName~CultureRealm" --logger "trx;LogFileName=$m.trx" --results-directory "$W/trx_mut" > "$W/mut_$m.log" 2>&1 )
  python -X utf8 -I "$HERE/trx_red.py" "$W/trx_mut/$m.trx" $m >> "$W/mut_result.txt"
done
( cd "$T" && git checkout -q -- PriceOfBread.SimCore )
