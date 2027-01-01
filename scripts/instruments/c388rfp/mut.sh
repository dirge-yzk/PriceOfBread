#!/usr/bin/env bash
# (2431) c388rfp 突然変異の台本：使い捨ての木に 1 つずつ当て、ビルドして、事前登録 [5] の表のクラスだけを回す。
# 使い方: bash mut.sh <使い捨ての木> <成果物のフォルダ> <出力の tsv> [突然変異 ...]   台本は使い捨ての木の外の写しから呼ぶ。終わりの印は bg.sh で付ける。
set -u
T=$1; ART=$2; OUT=$3; shift 3
HERE=$(cd "$(dirname "$0")" && pwd)
printf '突然変異\tクラス\t合格\t不合格\t赤か緑\t赤の試験\n' > "$OUT"
for mu in ${*:-base M0 M1 M2 M3 M5 M6 M7 M8}; do
  git -C "$T" checkout -q HEAD -- . || exit 2
  F='FullyQualifiedName~RefPriceOpenRecipeTests|FullyQualifiedName~OpenRecipeTableTests'
  R='FullyQualifiedName~FullChainTests.畳んだ中間財|FullyQualifiedName~FullChainTests.単離の前は樹皮の粉末|FullyQualifiedName~DiscoveryScoreTests.一七八〇年代の蒸気機関|FullyQualifiedName~SulfuricAcidSodaAshTests.費用中立|FullyQualifiedName~RecipeOrderLine1Tests|FullyQualifiedName~BuildingGoodBundleTests.建造物の組|FullyQualifiedName~BuildingGoodBundleTests.段の参照|FullyQualifiedName~IvfInitialValuesTests.鋳鉄の機械'
  [ "$mu" = base ] && F="$F|$R"; [ "$mu" = M5 ] && F="$R"
  python -I -X utf8 "$HERE/mutate.py" "$T" "$mu" > "$ART.$mu.log" 2>&1 || { printf '%s\t当てられない\t\t\t\t\n' "$mu" >> "$OUT"; continue; }
  rm -rf "$ART/trx_$mu"
  dotnet build "$T/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --artifacts-path "$ART" -v q >> "$ART.$mu.log" 2>&1 || { printf '%s\tビルドの失敗\t\t\t\t\n' "$mu" >> "$OUT"; continue; }
  dotnet test "$T/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --no-build --artifacts-path "$ART" --filter "$F" --logger "trx;LogFileName=$mu.trx" --results-directory "$ART/trx_$mu" >> "$ART.$mu.log" 2>&1
  python -I -X utf8 "$HERE/trxsum.py" "$mu" "$ART/trx_$mu/$mu.trx" >> "$OUT" || printf '%s\ttrx が無い\t\t\t\t\n' "$mu" >> "$OUT"
done
git -C "$T" checkout -q HEAD -- .
