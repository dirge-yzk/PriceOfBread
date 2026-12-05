#!/usr/bin/env bash
# (1478) 注：(1464) c158fb で係数 PolicyRateFxWeight を消した後は、この台本の M は今の木に当たらない＝同じ狙いの突然変異は scripts/instruments/c158fb/mut.py の μ3。
# (1450) c156fx：突然変異 M1〜M3 を使い捨ての木で回し、機構の試験 FxPolicyRateTests の赤と緑を数える（事前登録の表㉚）。
#   bash mut.sh <使い捨ての木（D:/…・係数 0 のコミットの写し）> <作業フォルダ（D:/…）> <出力フォルダ（リポジトリの measurements/…）>
T=${1:?木}; WK=${2:?作業}; O=${3:?出力}; mkdir -p $WK/tmp "$O"
export TEMP=$WK/tmp TMP=$WK/tmp
P=PriceOfBread.SimCore/Coefficients.p03_debt_money.cs; W=PriceOfBread.SimCore/World.cs; K=PriceOfBread.SimCore/CapitalMarket.cs
cd "$T" || exit 1
rep() { python -X utf8 -I - "$1" "$2" "$3" <<'PY'
import sys
p, a, b = sys.argv[1], sys.argv[2].encode('utf-8'), sys.argv[3].encode('utf-8')
t = open(p, 'rb').read(); n = t.count(a)
assert n == 1, f'{p}: {n} hits'
open(p, 'wb').write(t.replace(a, b))
PY
}
for M in M0 M1 M2 M3; do
  git checkout -q -- $P $W $K
  case $M in
    M0) true ;;
    M1) rep $P "public double PolicyRateFxWeight = 0.0; " "public double PolicyRateFxWeight = 0.2; " ;;
    M2) rep $W "Math.Clamp(tradeBal / Math.Max(1.0, gdp * PriceLevel) * c.ExchangeTradeAdjust + c.PolicyRateFxWeight * InterestRate, -0.2, 0.2)" "Math.Clamp(c.PolicyRateFxWeight * InterestRate, -0.2, 0.2)" ;;
    M3) rep $K "=> World.Transfer((w, Investors(w)), (null, null, null), amount, routeFile: routeFile, routeLine: routeLine);" "=> World.Transfer((w, Investors(w)), (null, null, null), amount, outside: World.Outside.Mint, routeFile: routeFile, routeLine: routeLine);" ;;
  esac || { echo "$M REPFAIL" | tee "$O/mut_$M.txt"; continue; }
  git diff --stat -- $P $W $K | tail -1 > "$O/mut_$M.txt"
  dotnet build PriceOfBread.Tests -c Release --artifacts-path $WK/art_mut -v q -nologo > $WK/mbuild_$M.txt 2>&1 || { echo "$M BUILDFAIL" | tee -a "$O/mut_$M.txt"; continue; }
  dotnet test PriceOfBread.Tests -c Release --artifacts-path $WK/art_mut --no-build --filter "FullyQualifiedName~FxPolicyRateTests" --logger "console;verbosity=normal" >$WK/mtest_$M.txt 2>&1
  echo "$M rc=$?" >> "$O/mut_$M.txt"
  grep -E "^\s+(失敗|成功|Failed|Passed) PriceOfBread|失敗:|成功:" $WK/mtest_$M.txt | sed 's/\[[0-9.]* m\?s\]//' >> "$O/mut_$M.txt"
done
git checkout -q -- $P $W $K
echo MUTDONE
