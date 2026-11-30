#!/usr/bin/env bash
# (1486) 突然変異 M0〜M3 を使い捨ての木で：M0・M2 はファイルを基 4c1bfd9a4 の版へ戻す・M1 は world.json を戻す・M3 はビルマだけ apply1486.py で戻す。4 クラスを回して結果を残す。
#   bash mut1486.sh <使い捨ての木> <作業フォルダ（E:/…）> <出力フォルダ>
SD=$(cd "$(dirname "$0")" && pwd); T=${1:?木}; WK=${2:?作業}; OUT=${3:?出力}; BASE=4c1bfd9a4dfa01bbb8585e3052c0cce4c2940a27
mkdir -p $WK/tmp $OUT; export TEMP=$WK/tmp TMP=$WK/tmp AVALONIA_TELEMETRY_OPTOUT=1
cd $T; HEADC=$(git rev-parse HEAD)
F="FullyQualifiedName~CapitalMatchesReferenceTests|FullyQualifiedName~HistoricalReferenceTests|FullyQualifiedName~GeographyCoverageTests|FullyQualifiedName~OpeningBakeTests"
W=PriceOfBread.SimCore/world.json; H=PriceOfBread.SimCore/HistoricalReference.cs
for M in M0 M1 M2 M3; do
  git checkout -q $HEADC -- $W $H
  case $M in M0) FILES="$W $H";; M1) FILES="$W";; M2) FILES="$H";; M3) FILES="$W のビルマ";; esac
  if [ $M = M3 ]; then python -I -X utf8 "$SD/apply1486.py" $W ビルマ > /dev/null; else git checkout -q $BASE -- $FILES; fi
  O=$OUT/mut_$M.txt; echo "# $M 基へ戻した=$FILES 木=$HEADC $(date '+%F %T')" > $O
  dotnet build PriceOfBread.Tests -c Release --artifacts-path $WK/mart -v q -nologo > $WK/mbuild_$M.txt 2>&1 || { echo BUILDFAIL >> $O; continue; }
  dotnet test PriceOfBread.Tests -c Release --artifacts-path $WK/mart --no-build --filter "$F" --logger "trx;LogFileName=mut_$M.trx" --results-directory $WK/mtrx > $WK/mt_$M.txt 2>&1
  echo "rc=$? $(grep -E '合計|Total' $WK/mt_$M.txt | tail -1)" >> $O
  python -I -X utf8 "$SD/../c159qc/trx_list.py" $WK/mtrx/mut_$M.trx >> $O
done
git checkout -q $HEADC -- $W $H
echo "MUTDONE $(date '+%F %T')" >> $OUT/mut_M3.txt
