#!/bin/bash
# 使い捨ての突然変異：1 本ずつ当てて名指しの試験を回し、戻す。出力は $1。
O=$1; : > $O
for k in mu1 mu2 mu3 mu4; do
  python -I -X utf8 scripts/instruments/c206pr/mut.py $k
  echo "== $k" >> $O
  dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c206pr_work/art --filter "FullyQualifiedName~PlayTextTests" 2>&1 | grep -E "^\s+X |\[FAIL\]|成功!|失敗!|error CS" | cut -c1-200 >> $O
  dotnet test PriceOfBread.Tests.Ui -c Release --artifacts-path D:/PoB_work/c206pr_work/art --filter "FullyQualifiedName~PlayHarnessTp1674Tests" 2>&1 | grep -E "^\s+X |\[FAIL\]|成功!|失敗!|error CS" | cut -c1-200 >> $O
  git checkout PriceOfBread.SimCore/PlayText.cs
done
echo "rc=0 " > $O.mark
