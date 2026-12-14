#!/usr/bin/env bash
# (1889) c262eb 突然変異の束：使い捨ての木で M1〜M5 を 1 本ずつ当て、EmbargoExitTests を名指しで回す。
# 使い方: bash mut_eb.sh <使い捨ての木> <出力のフォルダ>（木は線の頭で git worktree add --detach 済み）
T="${1:?木}"; O="${2:?出力}"; S="$(cd "$(dirname "$0")" && pwd)"
mkdir -p "$O"
for m in ${MUTS:-M1 M2 M3 M4 M5}; do
  git -C "$T" checkout -q -- PriceOfBread.SimCore/Diplomacy.cs
  python -I -X utf8 "$S/mut_eb.py" "$T/PriceOfBread.SimCore/Diplomacy.cs" $m > "$O/$m.log" 2>&1 || { echo "$m 当てられない" >> "$O/sum.txt"; continue; }
  git -C "$T" diff -- PriceOfBread.SimCore/Diplomacy.cs > "$O/$m.diff"
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path "$O/../mutart" --filter "FullyQualifiedName~EmbargoExitTests" -nologo >> "$O/$m.log" 2>&1
  echo "$m rc=$? $(grep -o '失敗 PriceOfBread.Tests.EmbargoExitTests\.[A-Z0-9]*' "$O/$m.log" | sed 's/.*\.//' | tr '\n' ' ')$(grep -o '合計: *[0-9]*' "$O/$m.log" | tail -1)" >> "$O/sum.txt"
done
git -C "$T" checkout -q -- PriceOfBread.SimCore/Diplomacy.cs
