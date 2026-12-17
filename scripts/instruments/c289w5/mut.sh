#!/bin/bash
# (2009) c289w5 突然変異の腕：使い捨ての木 $1 で m0・mu2・m2・m3 を順に掛け、W5 を回す。出力 $2/<mu>.log・要約 $2/mutation.txt・印 $2/mut.done。$3 は隔離ビルドの置き場
T="$1"; O="$2"; A="$3"
S="$(cd "$(dirname "$0")" && pwd)"
F="FullyQualifiedName~BuildFillOutsideTests"
mkdir -p "$O"; : > "$O/mutation.txt"
for mu in ${4:-m0 mu2 m2 m3 m4}; do
  git -C "$T" checkout -q -- .
  python -I -X utf8 "$S/mutate.py" "$T" "$mu" > /dev/null
  echo "== $mu  差分 $(git -C "$T" diff --stat | tail -1)" >> "$O/mutation.txt"
  if dotnet build "$T/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --artifacts-path "$A" > "$O/$mu.build.log" 2>&1; then
    dotnet test "$T/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --no-build --artifacts-path "$A" --filter "$F" --logger "console;verbosity=detailed" > "$O/$mu.log" 2>&1
    grep -E "^  失敗 |W5 選ばれた|前提：" "$O/$mu.log" | cut -c1-240 >> "$O/mutation.txt"
    grep -E "失敗!|成功!|合計数|成功:|失敗:" "$O/$mu.log" >> "$O/mutation.txt"
  else
    echo "ビルド失敗" >> "$O/mutation.txt"
  fi
done
git -C "$T" checkout -q -- .
echo done > "$O/mut.done"
