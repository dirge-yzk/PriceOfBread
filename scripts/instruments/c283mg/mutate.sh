#!/usr/bin/env bash
# (1976) c283mg 突然変異：使い捨ての木 <木> で 1 つずつ入れ、ビルドして CrossBorderStageHeadTests を回し、どの門が赤かを書く。
# 使い方：bash mutate.sh <使い捨ての木> <成果物のフォルダ> <出力の表>
# 突然変異の置き換えは mutate_apply.py（バイトで読み書き・1 か所だけ一致することを確かめる）。
set -u
T="$1"; ART="$2"; OUT="$3"
F="$T/PriceOfBread.SimCore/MultiNationSim.cs"
HERE="$(cd "$(dirname "$0")" && pwd)"
cp "$F" "$F.orig"
printf '突然変異\tビルド\tG1\tG2\tG3a\tG3b\n' > "$OUT"
for m in m1 m1b m2 m3; do
  cp "$F.orig" "$F"
  if ! python -I -X utf8 "$HERE/mutate_apply.py" "$F" "$m"; then printf '%s\t置き換え失敗\n' "$m" >> "$OUT"; continue; fi
  LOG="$(dirname "$OUT")/mut_$m.log"
  if ! dotnet build "$T/PriceOfBread.Tests" -c Release --artifacts-path "$ART" > "$LOG.build" 2>&1; then printf '%s\tビルド失敗\n' "$m" >> "$OUT"; continue; fi
  dotnet test "$T/PriceOfBread.Tests" -c Release --no-build --artifacts-path "$ART" --filter "FullyQualifiedName~CrossBorderStageHeadTests" > "$LOG" 2>&1
  row="$m	ok"
  for g in G1_ G2_ G3a_ G3b_; do
    if grep -q "CrossBorderStageHeadTests\.${g}.*\[FAIL\]" "$LOG"; then row="$row	赤"; else row="$row	緑"; fi
  done
  printf '%s\n' "$row" >> "$OUT"
done
cp "$F.orig" "$F"; rm -f "$F.orig"
echo done > "$OUT.done"
