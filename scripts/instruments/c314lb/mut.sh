# (2102) c314lb 突然変異の台本：使い捨ての木で 1 つずつ当て、機構の試験を回し、落ちた試験の名を表に書く。
# 使い方：bash mut.sh <使い捨ての木> <出力の表> <成果物のフォルダ>
T=$1; OUT=$2; ART=$3
cd "$T" || exit 1
P=scripts/instruments/c314lb/mut_patch.py
B=PriceOfBread.Tests
FIL="FullyQualifiedName~$B.ProduceAtClearingTests|FullyQualifiedName~$B.BuyShadowInstrumentTests.T1_|FullyQualifiedName~$B.PaySalesProducerBookTests"
: > "$OUT"
for M in ${MUTS:-BASE M1 M2 M3 M4 M5 M6 M7 M8 M9}; do   # MUTS で回す名を選べる
  git checkout -q -- PriceOfBread.SimCore PriceOfBread.Tests
  if [ "$M" != BASE ]; then python -I -X utf8 $P "$M" > /dev/null || { echo "$M PATCHFAIL" >> "$OUT"; continue; }; fi
  dotnet build $B -c Release --artifacts-path "$ART" > "$OUT.$M.build" 2>&1 || { echo "$M BUILDFAIL" >> "$OUT"; continue; }
  dotnet test $B -c Release --no-build --artifacts-path "$ART" --filter "$FIL" > "$OUT.$M.log" 2>&1
  RED=$(grep -E '^\s+失敗 ' "$OUT.$M.log" | sed -E 's/^\s+失敗 PriceOfBread\.Tests\.//; s/ \[.*$//' | sort | tr '\n' ' ')
  SUM=$(grep -E '合格:' "$OUT.$M.log" | tail -1 | sed -E 's/^.*(失敗:[^、]*、合格:[^、]*).*$/\1/')
  echo "$M | $SUM | 赤: ${RED:-なし}" >> "$OUT"
done
git checkout -q -- PriceOfBread.SimCore PriceOfBread.Tests
echo done > "$OUT.done"
