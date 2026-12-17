#!/bin/bash
# (1957) c279fb 突然変異を使い捨ての木で順に当て、機構の試験の赤と緑を数える。使い方: bash mut_run.sh <木> <作業フォルダ> <μ...>
# 木は線の実装のコミットの worktree（変更は各回の前に git checkout で戻す）。出力は <作業フォルダ>/mut_<μ>.trx と mut_<μ>.log・終わりの印 mut.done。
T=$1; W=$2; shift 2
F="(FullyQualifiedName~PriceOfBread.Tests.StateBuildOrderTests.|FullyQualifiedName~PriceOfBread.Tests.StateFractionalBuildTests.|FullyQualifiedName~PriceOfBread.Tests.StateFactoryTests.接収は抑圧力)&Category!=FullLength"
for m in "$@"; do
  git -C "$T" checkout -q HEAD -- PriceOfBread.SimCore   # 索引ごと戻す（m0 の checkout は索引も書き換える）
  if [ "$m" = none ]; then
    echo "none（実装の形のまま）"
  elif [ "$m" = m0 ]; then
    git -C "$T" checkout -q c4892bfdd -- PriceOfBread.SimCore/World.cs PriceOfBread.SimCore/SelfPlay.cs PriceOfBread.SimCore/FactoryEquipment.cs PriceOfBread.SimCore/Territory.cs
    echo "m0 applied（origin/c278fb のエンジン 4 ファイル）"
  else
    python -I -X utf8 "$T/scripts/instruments/c279fb/mut.py" "$T" "$m" || continue
  fi
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path "$W/mut_art" --filter "$F" --logger "trx;LogFileName=$W/mut_$m.trx" -nologo > "$W/mut_$m.log" 2>&1
  echo "$m exit=$?" >> "$W/mut_summary.txt"
  grep -E "^\s*失敗 PriceOfBread" "$W/mut_$m.log" | sed "s/^/$m /" >> "$W/mut_summary.txt"
done
git -C "$T" checkout -q HEAD -- PriceOfBread.SimCore
touch "$W/mut.done"
