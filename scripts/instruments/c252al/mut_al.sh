#!/usr/bin/env bash
# (1849) c252al 突然変異の腕：使い捨ての worktree に mu1〜mu3 を 1 本ずつ当て、BundleAlphaRemovalTests を回す（名指しの --filter）。
# 使い方: bash mut_al.sh <使い捨ての木> <作業フォルダ> <要約の出力>
T=${1:?tree}; W=${2:?work}; OUT=${3:?out}
S="$(cd "$(dirname "$0")" && pwd -W)"
: > "$OUT"
for mu in mu1 mu2 mu3; do
  git -C "$T" checkout -q -- .
  python -I -X utf8 "$S/mut_al.py" "$T" $mu >> "$OUT" 2>&1
  git -C "$T" diff > "$W/mut_$mu.diff"
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path "$W/../c252al_mutart" --filter "FullyQualifiedName~BundleAlphaRemovalTests" > "$W/mut_$mu.log" 2>&1
  echo "== $mu rc=$?" >> "$OUT"
  grep -E "^\s+(失敗|合格) PriceOfBread" "$W/mut_$mu.log" | sed 's/\r$//; s/^ *//; s/ \[.*//; s/PriceOfBread.Tests.BundleAlphaRemovalTests.//' >> "$OUT"
  grep "合計:" "$W/mut_$mu.log" | sed 's/\r$//' >> "$OUT"
done
git -C "$T" checkout -q -- .
echo "rc=0 done" > "$W/mut.done"
