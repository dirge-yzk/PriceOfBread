#!/usr/bin/env bash
# (1503) c165sf：突然変異の台本（使い捨ての木・触れた 2 クラスだけ）。
#   bash scripts/instruments/c165sf/mut_sf.sh <線の木> <使い捨ての木> <作業フォルダ> <結果のファイル>
# μ0＝変えない（緑の対照）・μ1＝SetFactoryTarget の役務の行を外す・μ2＝その行の比べを GoodTier.Producer にする。
SRC=${1:?線の木}; MT=${2:?使い捨ての木}; WK=${3:?作業フォルダ}; OUT=${4:?結果}
mkdir -p $WK/mut; export AVALONIA_TELEMETRY_OPTOUT=1
H=$(git -C $SRC rev-parse HEAD)
[ -d $MT ] || git -C $SRC worktree add --detach $MT $H > $WK/mut/wt.txt 2>&1 || { echo "STOP 木が作れない" > $OUT; exit 1; }
git -C $MT checkout -q --detach $H
echo "# (1503) c165sf 突然変異 HEAD=$(git -C $SRC rev-parse --short HEAD) $(date '+%F %T')" > $OUT
F="FullyQualifiedName~FactoryCounterTests|FullyQualifiedName~FactoryTierTests"
for m in mu0 mu1 mu2; do
  git -C $MT checkout -q -- PriceOfBread.SimCore/World.cs
  python $SRC/scripts/instruments/c165sf/mut_apply.py $MT/PriceOfBread.SimCore/World.cs $m > $WK/mut/apply_$m.txt 2>&1 || { echo "$m STOP 置き換えが当たらない" >> $OUT; continue; }
  (cd $MT && dotnet test PriceOfBread.Tests -c Release --artifacts-path $WK/art_mut --filter "$F" -v q -nologo > $WK/mut/t_$m.txt 2>&1); RC=$?
  echo "$m $(cat $WK/mut/apply_$m.txt) rc=$RC $(grep -E '合計|成功|失敗 -|Passed!|Failed!' $WK/mut/t_$m.txt | tail -1)" >> $OUT
  grep -o "PriceOfBread\.Tests\.[^ ]* \[FAIL\]" $WK/mut/t_$m.txt | sort -u >> $OUT
done
git -C $MT checkout -q -- PriceOfBread.SimCore/World.cs
echo "END" >> $OUT
