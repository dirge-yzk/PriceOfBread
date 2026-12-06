#!/usr/bin/env bash
# (1664) c198mx の突然変異の台本。使い捨ての木 D:/PoB_work/c198mx_work/mt（git worktree add --detach）で、μ ごとに当てて・ビルドして・絞った試験を回し・木を戻す。
# 呼び方：bash mut.sh <木> <作業フォルダ> <出力>
T=${1:?木}; WK=${2:?作業フォルダ}; OUT=${3:?出力}
HERE="$(cd "$(dirname "$0")" && pwd)"
FILTER="FullyQualifiedName~RetiredNameRosterTests|FullyQualifiedName~SbBargainTests|FullyQualifiedName~DiscoveredFollowsOwnerTests|FullyQualifiedName~DiscoveryParallelTests"
mkdir -p $WK; : > $OUT
for m in mu0 mu1 mu1b mu2 mu3 mu4; do
  ( cd $T && git checkout -q -- . )
  python -I -X utf8 $HERE/mut.py $T $m >> $OUT 2>&1 || { echo "STOP $m 当たらない" >> $OUT; continue; }
  ( cd $T && dotnet test PriceOfBread.Tests -c Release --artifacts-path $WK/art -v q -nologo --filter "$FILTER" > $WK/mut_$m.log 2>&1 )
  red=$(grep -oE "^\s+失敗 [^ ]+" $WK/mut_$m.log | sed 's/^ *失敗 //' | sort -u | tr '\n' ' ')
  tot=$(grep -E "(失敗|成功)!" $WK/mut_$m.log | tail -1)
  echo "RESULT $m 赤：${red:-なし} ｜ $tot" >> $OUT
done
( cd $T && git checkout -q -- . )
echo done >> $OUT
