#!/bin/bash
# 使い捨ての木 T（HEAD を detached）に μ1〜μ3 を 1 本ずつ当てて番人を回す。出力は mutation.txt
T=D:/PoB_work/c177fb_work/mut; ART=D:/PoB_work/c177fb_work/mut_art; OUT=D:/PoB_work/c177fb_work/mutation.txt
: > $OUT
for m in mu0 mu1 mu2 mu3; do
  rm -rf $T; git -C D:/PoB_work/wt_c177fb worktree add -q --detach $T HEAD
  [ $m != mu0 ] && python -I -X utf8 D:/PoB_work/c177fb_work/mut.py $T $m
  echo "== $m" >> $OUT
  dotnet test $T/PriceOfBread.Tests -c Release --artifacts-path $ART --filter "FullyQualifiedName~StateInvestCapOffTests|FullyQualifiedName~IndustrializationReaderTests|FullyQualifiedName~ModernizeReturnAndScoreTests|FullyQualifiedName~BuildingGoodBundleTests" 2>&1 | grep -E "^  失敗|失敗!|成功!" | cut -c1-200 >> $OUT
  git -C D:/PoB_work/wt_c177fb worktree remove --force $T
done
echo done >> $OUT
