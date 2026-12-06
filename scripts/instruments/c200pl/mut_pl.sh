#!/usr/bin/env bash
# (1672) c200pl 突然変異の回し方：bash mut_pl.sh <使い捨ての木（線の頭の detached worktree）> <出力フォルダ> [名,...]
#   名ごとに 3 つのファイルを HEAD へ戻し、mut_pl.py で 1 つ当て、隔離ビルドで RegionPriceLevelOwnerTests を回して <名>.trx を書く。
#   最後に表を <出力>/mut_table.txt へ書き、印 <出力>/mut.done（rc=0 …）を置く。
T="${1:?木}"; O="${2:?出力}"; NAMES="${3:-old,mu1,mu2,mu3,mu4,mu5}"
HERE="$(cd "$(dirname "$0")" && pwd)"
mkdir -p "$O"; ART="$O/art"
for nm in ${NAMES//,/ }; do
  git -C "$T" checkout -q HEAD -- PriceOfBread.SimCore/Simulation.cs PriceOfBread.SimCore/Territory.cs PriceOfBread.SimCore/MultiNationSim.cs
  python -I -X utf8 "$HERE/mut_pl.py" "$T" "$nm" >> "$O/mut.log" 2>&1 || { echo "当て損ね $nm" >> "$O/mut.log"; continue; }
  dotnet build "$T/PriceOfBread.Tests" -c Release --artifacts-path "$ART" > "$O/build_$nm.log" 2>&1 || { echo "ビルド失敗 $nm" >> "$O/mut.log"; continue; }
  dotnet test "$T/PriceOfBread.Tests" -c Release --no-build --artifacts-path "$ART" --filter "FullyQualifiedName~RegionPriceLevelOwnerTests" --logger "trx;LogFileName=$nm.trx" --results-directory "$O" > "$O/test_$nm.log" 2>&1
  echo "$nm test rc=$?" >> "$O/mut.log"
done
git -C "$T" checkout -q HEAD -- PriceOfBread.SimCore/Simulation.cs PriceOfBread.SimCore/Territory.cs PriceOfBread.SimCore/MultiNationSim.cs
python -I -X utf8 "$HERE/mut_pl.py" --table "$O" "$NAMES" > "$O/mut_table.txt" 2>&1
echo "rc=0 mut done" > "$O/mut.done"
