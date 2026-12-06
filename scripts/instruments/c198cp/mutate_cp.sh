#!/usr/bin/env bash
# (1663) c198cp の突然変異：使い捨ての worktree に 1 本ずつ当て、Tests を隔離ビルドして門 G1〜G3 と書き換えた試験を回す。
# 呼び方: bash mutate_cp.sh <元のコミット> <使い捨ての木> <成果物の置き場> <出力のフォルダ>
#   出力: <出力>/mutation_<名>.txt（xunit の 1 行ずつの結果）と <出力>/mutation_table.txt（突然変異×試験の 赤／緑）
# 当て方は Python のバイトの置き換え（1 か所・件数を確かめる）。sed -i は使わない。
set -u
BASE="$1"; TREE="$2"; ART="$3"; OUT="$4"
mkdir -p "$OUT"
if [ ! -d "$TREE/.git" ] && [ ! -f "$TREE/.git" ]; then
  git -C D:/PoB_work/wt_c198cp worktree add --detach "$TREE" "$BASE" >/dev/null 2>&1 || { echo "worktree を作れない"; exit 2; }
fi
CRED="$TREE/PriceOfBread.SimCore/Credit.cs"
FILTER='FullyQualifiedName~CreditTests.不満度と景気後退と財政の不足と期待デフレでは信頼も与信も動かない|FullyQualifiedName~CreditTests.過熱の脆さと国債の評価損では信頼の目標が今どおり下がる|FullyQualifiedName~CreditTests.与信の実効の上限は取り付けで縮まず最後の貸し手は過熱だけで立つ|FullyQualifiedName~SatReadersToDiscontentTests.T7_|FullyQualifiedName~SatReadersToDiscontentTests.T8_|FullyQualifiedName~PolicyPoliticsTests.銀行の信頼は満足度も大衆の不満度も読まない|FullyQualifiedName~CreditTests.信用の旬次は'
apply() {  # $1=名 $2=旧 $3=新
  python -I -X utf8 - "$CRED" "$2" "$3" <<'PY'
import sys
p, a, b = sys.argv[1], sys.argv[2].encode(), sys.argv[3].encode()
s = open(p, 'rb').read()
assert s.count(a) == 1, ("当てる所が 1 か所でない", s.count(a))
open(p, 'wb').write(s.replace(a, b))
PY
}
run() {  # $1=名
  git -C "$TREE" checkout -q -- PriceOfBread.SimCore/Credit.cs
  case "$1" in
    m0) ;;
    m1) apply m1 'double targetConf = PoliticalQuantities.Clamp01(1.0 - bondLoss - overheatFragility);' 'double targetConf = PoliticalQuantities.Clamp01(1.0 - 2.5 * Politics.AvgMassDiscontent(w) - bondLoss - overheatFragility);' ;;
    m2) apply m2 'double effMaxLoans = maxLoans * (1.0 + lolrBoost);' 'double effMaxLoans = maxLoans * (1.0 - Math.Min(0.5, 1.16 * Politics.AvgMassDiscontent(w))) * (1.0 + lolrBoost);' ;;
    m3) apply m3 'bool crisis = bank.Heat > c.LolrHeatTrigger;' 'bool crisis = false;' ;;
    m4) apply m4 'bool crisis = bank.Heat > c.LolrHeatTrigger;' 'bool crisis = bank.Heat > c.LolrHeatTrigger || w.GdpDrawdown.Value > 0.10;' ;;
    m6) apply m6 'double targetConf = PoliticalQuantities.Clamp01(1.0 - bondLoss - overheatFragility);' 'double targetConf = PoliticalQuantities.Clamp01(1.0 - (w.FiscalEnabled ? 0.8 * Math.Max(0, 1.0 - w.FiscalFundingRatio.Value) : 0) - bondLoss - overheatFragility);' ;;
    m7) apply m7 'double targetConf = PoliticalQuantities.Clamp01(1.0 - bondLoss - overheatFragility);' 'double targetConf = PoliticalQuantities.Clamp01(1.0 - (w.MonetaryEnabled ? 4.0 * Math.Max(0, (-w.ExpectedInflationPerYear).Value) * bank.Heat : 0) - bondLoss - overheatFragility);' ;;
    m8) apply m8 'double targetConf = PoliticalQuantities.Clamp01(1.0 - bondLoss - overheatFragility);' 'double targetConf = PoliticalQuantities.Clamp01(1.0 - 3.0 * w.GdpDrawdown.Value - bondLoss - overheatFragility);' ;;
    m5) apply m5 'double overheatFragility = c.OverheatFragility * Math.Max(0, bank.Heat - c.OverheatFragilityThreshold);' 'double overheatFragility = 0;' ;;
  esac
  if ! dotnet build "$TREE/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --artifacts-path "$ART" -v q -nologo > "$OUT/mutation_$1.build.txt" 2>&1; then
    echo "$1 ビルドの失敗" >> "$OUT/mutation_table.txt"; return
  fi
  dotnet test "$TREE/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --artifacts-path "$ART" --no-build --filter "$FILTER" --logger "console;verbosity=normal" > "$OUT/mutation_$1.raw.txt" 2>&1
  grep -E '^\s+(Passed|Failed|成功|失敗) ' "$OUT/mutation_$1.raw.txt" | sed -E 's/^\s+//; s/ \[[^]]*\]$//' | sort > "$OUT/mutation_$1.txt"
  { echo "== $1"; cat "$OUT/mutation_$1.txt"; } >> "$OUT/mutation_table.txt"
}
: >> "$OUT/mutation_table.txt"
MUTS="${MUTS:-m0 m1 m2 m3 m4 m5}"   # 後半の追記（2026-12-06）：MUTS="m0 m6 m7 m8" で G1 の盤面の直しの後に回す
for m in $MUTS; do run "$m"; done
git -C "$TREE" checkout -q -- PriceOfBread.SimCore/Credit.cs
echo done
