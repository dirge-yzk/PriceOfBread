#!/usr/bin/env bash
# (1498) c164dm 突然変異を回す。使い方：bash mut_all.sh <使い捨ての木> <art> <出力の txt>
#   使い捨ての木は線の頭から git worktree add --detach で作る。DiscontentReaderTests だけを回す。
W=${1:?木}; A=${2:?art}; O=${3:?出力}
export AVALONIA_TELEMETRY_OPTOUT=1
HERE="$(cd "$(dirname "$0")" && pwd)"
F="FullyQualifiedName~DiscontentReaderTests"
echo "# (1498) c164dm 突然変異 木=$W HEAD=$(git -C "$W" rev-parse --short HEAD) $(date '+%F %T')" > "$O"
echo "# 回す試験：$F" >> "$O"
run1() {
  echo "## $1" >> "$O"
  ( cd "$W" && dotnet build PriceOfBread.Tests -c Release --artifacts-path "$A" -v q -nologo > "$A.build_$1.txt" 2>&1 ) || { echo "BUILDFAIL $1" >> "$O"; return; }
  ( cd "$W" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --no-build --filter "$F" 2>&1 ) | grep -E "^\s+失敗 |^(成功|失敗)!|Assert.Equal|Expected|Actual|期待|実際" | cut -c1-200 >> "$O"
}
run1 none
for m in mu1; do
  python "$HERE/mut.py" $m "$W" >> "$O" 2>&1
  run1 $m
  git -C "$W" checkout -q -- PriceOfBread.SimCore
done
echo "# 終わり $(date '+%F %T') 木の差=$(git -C "$W" status --short | wc -l)" >> "$O"
