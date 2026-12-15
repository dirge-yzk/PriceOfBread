#!/usr/bin/env bash
# (1931) c272js 突然変異：使い捨ての木 <木> で μ1〜μ3 を 1 つずつ入れ、ビルドして門 G1〜G3 の試験を回す。
# 使い方：bash mut_js.sh <使い捨ての木> <artifacts の道> <出力>
T="$1"; A="$2"; OUT="$3"
F="FullyQualifiedName~DiscoveryScoreTests.望みは発見の2値を読まない|FullyQualifiedName~PatentTechCalcRemovedTests.発見の表に制度の分野と株式会社の行が無い|FullyQualifiedName~RetiredNameRosterTests|FullyQualifiedName~DiscoveryScoreTests.思想の到達は"
PY="python -I -X utf8"
SUB="$(dirname "$0")/mut_sub.py"
: > "$OUT"
for m in mu1 mu2 mu3 mu4; do
  git -C "$T" checkout -q -- PriceOfBread.SimCore
  $PY "$SUB" "$T" "$m" >> "$OUT" || { echo "$m 置き換えに失敗" >> "$OUT"; continue; }
  dotnet build "$T/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --artifacts-path "$A" > "$OUT.$m.build" 2>&1 || { echo "$m ビルド失敗" >> "$OUT"; continue; }
  dotnet test "$T/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --artifacts-path "$A" --no-build --filter "$F" --logger "trx;LogFileName=$m.trx" --results-directory "$(dirname "$OUT")/trx" > "$OUT.$m.test" 2>&1
  echo "== $m rc=$?" >> "$OUT"
  grep -E "^\s*(失敗|Failed|成功|Passed) " "$OUT.$m.test" | sed 's/\[[0-9.]* m\?s\]//' >> "$OUT"
  grep -E "合計|Total tests|失敗:|Failed:|成功:|Passed:" "$OUT.$m.test" | tail -4 >> "$OUT"
done
git -C "$T" checkout -q -- PriceOfBread.SimCore
