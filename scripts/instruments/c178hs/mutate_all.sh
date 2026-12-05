#!/usr/bin/env bash
# (1575) c178hs の突然変異の台本：使い捨ての木 <木> に μ1〜μ11 を 1 本ずつ（MUS で選べる）当て、ReuseCacheGuardTests を回して赤の番人を書く。
# 使い方: bash mutate_all.sh <使い捨ての木> <出力の表> <隔離ビルドの置き場>
T="${1:?木}"; OUT="${2:?出力}"; ART="${3:?置き場}"
HERE="$(cd "$(dirname "$0")" && pwd)"
: > "$OUT"
echo "# (1575) c178hs 突然変異の表（木 $(git -C "$T" rev-parse --short HEAD)・ReuseCacheGuardTests を回して赤の番人を書く）" >> "$OUT"
for mu in ${MUS:-base mu1 mu2 mu3 mu4 mu5 mu6 mu7 mu8 mu9 mu10 mu11}; do
  git -C "$T" checkout -q -- PriceOfBread.SimCore
  if [ "$mu" != base ]; then python -I -X utf8 "$HERE/mutate.py" "$T" "$mu" >> "$OUT" 2>&1 || { echo "$mu 当て損ね" >> "$OUT"; continue; }; fi
  LOG="$OUT.$mu.log"
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path "$ART" --filter "FullyQualifiedName~ReuseCacheGuardTests" --logger "console;verbosity=normal" -nologo > "$LOG" 2>&1
  RC=$?
  RED=$(grep -aoE "失敗 PriceOfBread.Tests.ReuseCacheGuardTests.T[0-9]+_" "$LOG" | sed 's/.*\.//' | sort -u | tr '\n' ' ')
  GRN=$(grep -aoE "成功 PriceOfBread.Tests.ReuseCacheGuardTests.T[0-9]+_" "$LOG" | sed 's/.*\.//' | sort -u | tr '\n' ' ')
  BUILD=$(grep -ac " error " "$LOG")
  echo -e "$mu\trc=$RC\t赤: ${RED:-なし}\t緑: ${GRN:-なし}\tビルドの誤り: $BUILD" >> "$OUT"
done
git -C "$T" checkout -q -- PriceOfBread.SimCore
echo "終わり $(date '+%F %T')" >> "$OUT"
