#!/usr/bin/env bash
# (1917) c269mt の突然変異：使い捨ての木 <木> で、変異ごとに置き換え→ビルド→絞った試験（trx）→赤の試験の名を <出力> へ。
# 使い方: bash scripts/instruments/c269mt/mutants.sh <使い捨ての木> <作業フォルダ> <出力>   （終わると <作業フォルダ>/mutants.done に rc=…）
T="${1:?木}"; W="${2:?作業フォルダ}"; OUT="${3:?出力}"
HERE="$(cd "$(dirname "$0")" && pwd)"
F='FullyQualifiedName~MeatPriceDataTests|FullyQualifiedName~NutritionTests|FullyQualifiedName~BreakDetectionTests|FullyQualifiedName~HouseholdProductionTests|FullyQualifiedName~LaborPerOutputOfTests|FullyQualifiedName~SulfuricAcidSodaAshTests|FullyQualifiedName~SecondRecipeContentsTests|FullyQualifiedName~FullChainTests.畳んだ中間財'
[ -n "$MUTS" ] || : > "$OUT"
for M in ${MUTS:-none flag0 MD1 MD2 MD3 MD4 MD5}; do
  git -C "$T" checkout -q HEAD -- . || exit 2
  python -I -X utf8 "$HERE/mutate.py" "$T" "$M" >> "$OUT" 2>&1 || { echo "$M 置き換えの失敗" >> "$OUT"; continue; }
  dotnet build "$T/PriceOfBread.Tests" -c Release --artifacts-path "$W/mutart" > "$W/mut_build_$M.log" 2>&1 || { echo "$M ビルドの失敗" >> "$OUT"; continue; }
  rm -rf "$W/mut_trx_$M"
  dotnet test "$T/PriceOfBread.Tests" -c Release --no-build --artifacts-path "$W/mutart" --filter "$F" --logger "trx;LogFileName=$M.trx" --results-directory "$W/mut_trx_$M" > "$W/mut_test_$M.log" 2>&1
  python -I -X utf8 "$HERE/trx_red.py" "$W/mut_trx_$M/$M.trx" "$M" >> "$OUT" 2>&1
done
git -C "$T" checkout -q HEAD -- .
echo "rc=0 mutants" > "$W/mutants.done"
