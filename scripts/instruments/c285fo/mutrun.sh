#!/bin/bash
# (1985) c285fo 突然変異の腕：使い捨ての木 $1 で mu1・mu2・mu0 を順に掛け、ビルドして番人の束を回す。出力 $2/<mu>.log・要約 $2/mutation.txt・終わりの印 $2/mut.done
T="$1"; O="$2"; A="$3"
S="$(cd "$(dirname "$0")" && pwd)"
F="FullyQualifiedName~BuildFillSignalTests|FullyQualifiedName~BuildSeesVacancyTests|FullyQualifiedName~BuildFillOutsideTests|FullyQualifiedName~InstrumentsViTests"
mkdir -p "$O"; : > "$O/mutation.txt"
for mu in mu1 mu2 mu0; do
  git -C "$T" checkout -q -- PriceOfBread.SimCore/SelfPlay.cs
  python -I -X utf8 "$S/mutate.py" "$T" "$mu" > /dev/null
  echo "== $mu  差分 $(git -C "$T" diff --stat | tail -1)" >> "$O/mutation.txt"
  if dotnet build "$T/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --artifacts-path "$A" > "$O/$mu.build.log" 2>&1; then
    dotnet test "$T/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --no-build --artifacts-path "$A" --filter "$F" > "$O/$mu.log" 2>&1
    grep -E "^  失敗 " "$O/$mu.log" | sed -E 's/ \[[^]]*\]$//' >> "$O/mutation.txt"
    grep -E "失敗!|成功!" "$O/$mu.log" | sed -E 's/、期間.*//' >> "$O/mutation.txt"
  else
    echo "ビルド失敗" >> "$O/mutation.txt"
  fi
done
git -C "$T" checkout -q -- PriceOfBread.SimCore/SelfPlay.cs
echo done > "$O/mut.done"
