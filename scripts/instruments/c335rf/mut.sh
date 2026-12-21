#!/usr/bin/env bash
# (2183) c335rf 突然変異の台本：使い捨ての木で 1 つずつ当て、ビルドして門の試験を回し、クラスごとの赤と緑を表にする（(2144) c324rs/mut.sh の形）。
# 使い方: bash mut.sh <使い捨ての木（git worktree）> <成果物のフォルダ> <出力の tsv> [突然変異 ...]   終わると <出力の tsv>.done を書く（waitmark の印）。
set -u
T=$1; ART=$2; OUT=$3; shift 3
MUS=${*:-base M0 M1 M2 M3 M5}
HERE=$(cd "$(dirname "$0")" && pwd)
GATES='FullyQualifiedName~RefPriceOpenRecipeTests|FullyQualifiedName~OpenRecipeTableTests'
REWR='|FullyQualifiedName~FullChainTests.畳んだ中間財|FullyQualifiedName~FullChainTests.単離の前は樹皮の粉末|FullyQualifiedName~DiscoveryScoreTests.一七八〇年代の蒸気機関|FullyQualifiedName~SulfuricAcidSodaAshTests.費用中立|FullyQualifiedName~RecipeOrderLine1Tests|FullyQualifiedName~BuildingGoodBundleTests.段の参照|FullyQualifiedName~BuildingGoodBundleTests.建造物の組|FullyQualifiedName~IvfInitialValuesTests.鋳鉄の機械'
printf '突然変異\tクラス\t合格\t不合格\t赤か緑\t赤の試験\n' > "$OUT"
for mu in $MUS; do
  git -C "$T" checkout -q -- . || exit 2
  python -I -X utf8 "$HERE/mutate.py" "$T" "$mu" > "$OUT.$mu.log" 2>&1 || { printf '%s\t当てられない\t\t\t\t\n' "$mu" >> "$OUT"; continue; }
  if ! dotnet build "$T/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --artifacts-path "$ART" >> "$OUT.$mu.log" 2>&1; then printf '%s\tビルドの失敗\t\t\t\t\n' "$mu" >> "$OUT"; continue; fi
  F="$GATES$REWR"
  rm -rf "$ART/trx_$mu"
  dotnet test "$T/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --no-build --artifacts-path "$ART" --filter "$F" --logger "trx;LogFileName=$mu.trx" --results-directory "$ART/trx_$mu" >> "$OUT.$mu.log" 2>&1
  python -I -X utf8 "$HERE/trxsum.py" "$mu" "$ART/trx_$mu/$mu.trx" >> "$OUT" 2>> "$OUT.$mu.log" || printf '%s\ttrx が無い\t\t\t\t\n' "$mu" >> "$OUT"
done
git -C "$T" checkout -q -- .
echo "rc=0 $(date +%H:%M)" > "$OUT.done"
