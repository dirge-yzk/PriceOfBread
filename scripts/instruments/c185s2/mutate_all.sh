#!/usr/bin/env bash
# (1569) s2 の突然変異を順に：木を <コミット> に合わせ、1 本ずつ当ててビルドし門の試験を回し、戻す。出力 <出力>（1 本 1 行の要約＋失敗の名）。
# 使い方: bash mutate_all.sh <使い捨ての木> <コミット> <artifacts> <出力> [名 ...]
T=$1; C=$2; A=$3; O=$4; shift 4; NAMES=${*:-mu0 muF mu1 mu2 mu2p mu7 mu4 mu4p mu5 mu6}
S=$(cd "$(dirname "$0")" && pwd)
F='FullyQualifiedName~LaborPerOutputOfTests|FullyQualifiedName~BreakDetectionTests.埋め込みgoodsJsonはBuiltinGoodsと内容一致する|FullyQualifiedName~SulfuricAcidSodaAshTests.費用中立|FullyQualifiedName~FullChainTests.畳んだ中間財の下流は参照価格を保つ'
cd "$T" && git checkout -q --detach "$C" && git checkout -q -- . || exit 1
echo "# 木 $T コミット $C 門の試験の束 $F" > "$O"
for n in none $NAMES; do
  [ "$n" = none ] || python -I -X utf8 "$S/mutate.py" "$T" "$n" > /dev/null || { echo "$n APPLYFAIL" >> "$O"; git checkout -q -- .; continue; }
  if dotnet build PriceOfBread.Tests -c Release --artifacts-path "$A" -v q -nologo > "$A.build_$n.txt" 2>&1; then
    dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --no-build --filter "$F" > "$A.test_$n.txt" 2>&1
    sum=$(grep -E "^(成功|失敗)!" "$A.test_$n.txt" | sed -E 's/ - PriceOfBread.*//')
    red=$(grep -E "^  失敗 " "$A.test_$n.txt" | sed -E 's/^  失敗 PriceOfBread\.Tests\.//; s/ \[.*//' | tr '\n' ' ')
    echo "$n	$sum	赤: ${red:-なし}" >> "$O"
  else echo "$n	BUILDFAIL" >> "$O"; fi
  git checkout -q -- .
done
echo "# end" >> "$O"
