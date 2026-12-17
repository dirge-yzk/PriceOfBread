#!/usr/bin/env bash
# (2022) c292rk の突然変異の束：使い捨ての木（git worktree・detached）で M1〜M4 を 1 つずつ入れ、RecipeKeyRenameTests と LiquorFoldTests を回して赤と緑を表にする。
# 呼び方：bash scripts/instruments/c292rk/mut_rk.sh <コミット> <使い捨ての木の道> <成果物の道> <出力の表>
# 終わりの印：<出力の表>.done
set -u
C=$1; T=$2; A=$3; OUT=$4
REPO=$(cd "$(dirname "$0")/../../.." && pwd)
git -C "$REPO" worktree add --detach "$T" "$C" > /dev/null 2>&1 || { echo "木を作れない $T"; exit 2; }
mkdir -p "$A"; : > "$OUT"
for k in M0 M1 M2 M3 M4; do
  git -C "$T" checkout -q -- PriceOfBread.SimCore/Catalog.cs PriceOfBread.SimCore/Simulation.cs
  if [ "$k" != M0 ]; then
    python -I -X utf8 "$REPO/scripts/instruments/c292rk/mut_rk.py" "$T" "$k" > /dev/null || { echo "$k 書き換えられない" >> "$OUT"; continue; }
  fi
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path "$A" --filter "FullyQualifiedName~RecipeKeyRenameTests|FullyQualifiedName~LiquorFoldTests" --logger "trx;LogFileName=$A/mut_$k.trx" > "$A/mut_$k.log" 2>&1
  for n in RecipeKeyRenameTests.K1 RecipeKeyRenameTests.K2 LiquorFoldTests.S1; do
    r=$(python -I -X utf8 -c "import sys,re;t=open(sys.argv[1],encoding='utf-8').read();m=re.search(r'testName=\"[^\"]*'+re.escape(sys.argv[2])+r'_[^\"]*\"[^>]*outcome=\"(\w+)\"',t);print(m.group(1) if m else 'なし')" "$A/mut_$k.trx" "$n")
    printf '%s\t%s\t%s\n' "$k" "$n" "$r" >> "$OUT"
  done
done
git -C "$T" checkout -q -- PriceOfBread.SimCore/Catalog.cs PriceOfBread.SimCore/Simulation.cs
git -C "$REPO" worktree remove --force "$T"
echo done > "$OUT.done"
