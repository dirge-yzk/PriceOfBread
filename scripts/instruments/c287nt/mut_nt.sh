#!/usr/bin/env bash
# (1995) c287nt の突然変異の束：使い捨ての木（git worktree・detached）で M1〜M5 を 1 つずつ入れ、RecipeOvertakeNameTests を回して赤と緑を表にする。
# 呼び方：bash scripts/instruments/c287nt/mut_nt.sh <コミット> <使い捨ての木の道> <成果物の道> <出力の表>
# 終わりの印：<出力の表>.done
set -u
C=$1; T=$2; A=$3; OUT=$4
REPO=$(cd "$(dirname "$0")/../../.." && pwd)
git -C "$REPO" worktree add --detach "$T" "$C" > /dev/null 2>&1 || { echo "木を作れない $T"; exit 2; }
mkdir -p "$A"; : > "$OUT"
for k in M1 M2 M3 M4 M5; do
  git -C "$T" checkout -q -- PriceOfBread.SimCore/Simulation.cs
  python -I -X utf8 "$REPO/scripts/instruments/c287nt/mut_nt.py" "$T/PriceOfBread.SimCore/Simulation.cs" "$k" > /dev/null || { echo "$k 書き換えられない" >> "$OUT"; continue; }
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path "$A" --filter "FullyQualifiedName~RecipeOvertakeNameTests" --logger "trx;LogFileName=$A/mut_$k.trx" > "$A/mut_$k.log" 2>&1
  for n in N1 N2 N3 N4; do
    r=$(python -I -X utf8 -c "import sys,re;t=open(sys.argv[1],encoding='utf-8').read();m=re.search(r'testName=\"[^\"]*\.'+sys.argv[2]+r'_[^\"]*\"[^>]*outcome=\"(\w+)\"',t);print(m.group(1) if m else 'なし')" "$A/mut_$k.trx" "$n")
    printf '%s\t%s\t%s\n' "$k" "$n" "$r" >> "$OUT"
  done
done
git -C "$T" checkout -q -- PriceOfBread.SimCore/Simulation.cs
git -C "$REPO" worktree remove --force "$T"
echo done > "$OUT.done"
