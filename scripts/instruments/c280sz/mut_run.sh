#!/bin/bash
# (1961) c280sz 突然変異の腕：使い捨ての木 <木> で m1〜m3 を 1 つずつ当て、ビルドして接収の 2 クラスを回し、元へ戻す。
# 使い方: bash mut_run.sh <木> <作業フォルダ> <成果物のフォルダ>   印＝<作業フォルダ>/mut.done（rc=0 で終わり）
T="$1"; W="$2"; A="$3"
S=$(cd "$(dirname "$0")" && pwd)
rm -f "$W/mut.done" "$W/mutation_raw.txt"
for m in m1 m2 m3; do
  git -C "$T" checkout -q -- PriceOfBread.SimCore/World.cs
  python -I -X utf8 "$S/mut.py" "$T" $m >> "$W/mutation_raw.txt" 2>&1 || { echo "$m apply-failed" >> "$W/mutation_raw.txt"; continue; }
  (cd "$T" && dotnet build PriceOfBread.Tests -c Release --artifacts-path "$A" -v q -nologo > "$W/mut_$m.build.log" 2>&1)
  (cd "$T" && dotnet test PriceOfBread.Tests -c Release --no-build --artifacts-path "$A" --filter "FullyQualifiedName~StateBuildOrderTests.TR2|FullyQualifiedName~StateFactoryTests.接収は" --logger "trx;LogFileName=$W/mut_$m.trx" > "$W/mut_$m.log" 2>&1)
  echo "$m exit=$?" >> "$W/mutation_raw.txt"
  grep -E "^\s+(失敗|Failed) |Assert|前提|起きた|売り|拒|Expected|Actual" "$W/mut_$m.log" | head -12 | sed "s/^/$m   /" >> "$W/mutation_raw.txt"
done
git -C "$T" checkout -q -- PriceOfBread.SimCore/World.cs
echo "rc=0 mut" > "$W/mut.done"
