#!/usr/bin/env bash
# (2036) c296pg 突然変異 M1〜M6：使い捨ての木（git worktree --detach）に 1 つずつ当て、試験 ProdGuardInstrumentTests の赤い名前を書く。印は <出力>/mut.done
#   bash mut.sh <使い捨ての木> <出力フォルダ> <artifacts>
T=${1:?木}; O=${2:?出力}; A=${3:?artifacts}; SP=$(cd "$(dirname "$0")" && pwd)
mkdir -p $O; rm -f $O/mut.done
for M in M1 M2 M3 M4 M5 M6; do
  git -C $T checkout -q -- PriceOfBread.SimCore
  python -I -X utf8 $SP/mut_patch.py $T $M || { echo "$M patch失敗" >> $O/mut_summary.txt; continue; }
  dotnet test $T/PriceOfBread.Tests -c Release --artifacts-path $A --filter "FullyQualifiedName~ProdGuardInstrumentTests" -nologo > $O/$M.log 2>&1
  echo "$M: $(grep -c '^  失敗 ' $O/$M.log) 本赤 [$(grep '^  失敗 ' $O/$M.log | sed 's/.*ProdGuardInstrumentTests\.\(G[0-9]\)[^ ]*.*/\1/' | tr '\n' ' ')]  $(grep -E '^(成功|失敗)!' $O/$M.log | head -1 | cut -c1-80)" >> $O/mut_summary.txt
done
git -C $T checkout -q -- PriceOfBread.SimCore
echo done > $O/mut.done
