#!/usr/bin/env bash
# (1474) 突然変異 M0〜M3 を使い捨ての木で：ファイルを基 e0ce3b159 の版へ戻し、4 クラスを回して結果を残す。
#   bash mut1474.sh <使い捨ての木> <作業フォルダ（E:/…）> <出力フォルダ>
SD=$(cd "$(dirname "$0")" && pwd); T=${1:?木}; WK=${2:?作業}; OUT=${3:?出力}; BASE=e0ce3b1593c5f1a0f9e54ca6b28b912f224493a2
mkdir -p $WK/tmp $OUT; export TEMP=$WK/tmp TMP=$WK/tmp AVALONIA_TELEMETRY_OPTOUT=1
cd $T; HEADC=$(git rev-parse HEAD)
F="FullyQualifiedName~CapitalMatchesReferenceTests|FullyQualifiedName~HistoricalReferenceTests|FullyQualifiedName~CultureRealmTableTests|FullyQualifiedName~OpeningBakeTests"
W=PriceOfBread.SimCore/world.json; C=PriceOfBread.SimCore/CultureRealms.cs; H=PriceOfBread.SimCore/HistoricalReference.cs
for M in M0 M1 M2 M3; do
  git checkout -q $HEADC -- $W $C $H
  case $M in M0) FILES="$W $C $H";; M1) FILES="$W";; M2) FILES="$H";; M3) FILES="$C";; esac
  git checkout -q $BASE -- $FILES
  O=$OUT/mut_$M.txt; echo "# $M 基へ戻した=$FILES 木=$HEADC $(date '+%F %T')" > $O
  dotnet build PriceOfBread.Tests -c Release --artifacts-path $WK/mart -v q -nologo > $WK/mbuild_$M.txt 2>&1 || { echo BUILDFAIL >> $O; continue; }
  dotnet test PriceOfBread.Tests -c Release --artifacts-path $WK/mart --no-build --filter "$F" --logger "trx;LogFileName=mut_$M.trx" --results-directory $WK/mtrx > $WK/mt_$M.txt 2>&1
  echo "rc=$? $(grep -E '合計|Total' $WK/mt_$M.txt | tail -1)" >> $O
  python "$SD/trx_list.py" $WK/mtrx/mut_$M.trx >> $O
done
git checkout -q $HEADC -- $W $C $H
echo "MUTDONE $(date '+%F %T')" >> $OUT/mut_M3.txt
