#!/usr/bin/env bash
# (2159) c329rs 突然変異の台本（事前登録 m2159 4 節・c324rs/mut.sh の写し・μ8 を足し trxsum は c324rs の物を使う）：使い捨ての木で 1 つずつ当て、ビルドして門の試験を回し、クラスごとの赤と緑を表にする。
# 使い方: bash mut.sh <使い捨ての木（git worktree）> <成果物のフォルダ> <出力の tsv> <旧の Catalog.cs の写し> [突然変異 ...]
# 終わると <出力の tsv>.done を書く（waitmark の印）。
set -u
T=$1; ART=$2; OUT=$3; OLDCAT=$4; shift 4
MUS=${*:-base μ0 μ1 μ2 μ3 μ5 μ6 μ7 μ8}
HERE=$(cd "$(dirname "$0")" && pwd)
GATES='FullyQualifiedName~RecipeStepGridTests|FullyQualifiedName~RecipeOrderLine1Tests|FullyQualifiedName~BreakDetectionTests|FullyQualifiedName~SulfuricAcidSodaAshTests|FullyQualifiedName~HydroMachineMidLifeTests'
# 対照（base）だけ、書き換えた番人の試験も回す（事前登録 7 節の 1〜9）
REWR='|FullyQualifiedName~IvfInitialValuesTests.鋳鉄の機|FullyQualifiedName~DiscoveryScoreTests.一七八〇年代の蒸気機関|FullyQualifiedName~ElecInfraRemovalHydroTests.G4|FullyQualifiedName~EconomyTests.原油の採掘|FullyQualifiedName~FullChainTests.畳んだ中間財|FullyQualifiedName~MeatPriceDataTests.TD1|FullyQualifiedName~BuildingGoodBundleTests.段の参照|FullyQualifiedName~RetiredNameRosterTests'
printf '突然変異\tクラス\t合格\t不合格\t赤か緑\t赤の試験\n' > "$OUT"
for mu in $MUS; do
  git -C "$T" checkout -q -- . || exit 2
  python -I -X utf8 "$HERE/mutate.py" "$T" "$mu" "$OLDCAT" > "$OUT.$mu.log" 2>&1 || { printf '%s\t当てられない\t\t\t\t\n' "$mu" >> "$OUT"; continue; }
  if ! dotnet build "$T/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --artifacts-path "$ART" >> "$OUT.$mu.log" 2>&1; then printf '%s\tビルドの失敗\t\t\t\t\n' "$mu" >> "$OUT"; continue; fi
  F=$GATES; [ "$mu" = base ] && F="$GATES$REWR"
  rm -rf "$ART/trx_$mu"
  dotnet test "$T/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --no-build --artifacts-path "$ART" --filter "$F" --logger "trx;LogFileName=$mu.trx" --results-directory "$ART/trx_$mu" >> "$OUT.$mu.log" 2>&1
  python -I -X utf8 "$HERE/../c324rs/trxsum.py" "$mu" "$ART/trx_$mu/$mu.trx" >> "$OUT" 2>> "$OUT.$mu.log" || printf '%s\ttrx が無い\t\t\t\t\n' "$mu" >> "$OUT"
done
git -C "$T" checkout -q -- .
echo "rc=0 $(date +%H:%M)" > "$OUT.done"
