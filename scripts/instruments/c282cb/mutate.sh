# (1970) c282cb 突然変異の台本：使い捨ての木 <木> に m1〜m5 を 1 つずつ当て、ビルドして単体の門（T1〜T3・T1m・T4・合わせの番人）を回す。
# 使い方: bash mutate.sh <木> <成果物の道> <出力の道>
T=$1; A=$2; O=$3; S=$(dirname "$0")
F="FullyQualifiedName~ForeignClaimsAlignTests|FullyQualifiedName~FiscalTests.債権の合わせは|FullyQualifiedName~FiscalTests.外国から借りた四半期|FullyQualifiedName~FiscalTests.再併合_反乱国の与信"
: > "$O"
for m in m0 m1 m2 m3 m4 m5; do
  git -C "$T" checkout -q -- PriceOfBread.SimCore
  if [ "$m" != m0 ]; then PYTHONUTF8=1 python -I -X utf8 "$S/mutate.py" "$T" "$m" >> "$O.log" 2>&1 || { echo "$m	APPLY-FAIL" >> "$O"; continue; }; fi
  dotnet build "$T/PriceOfBread.Tests" -c Release --artifacts-path "$A" -v q -nologo > "$O.$m.build" 2>&1 || { echo "$m	BUILD-FAIL" >> "$O"; continue; }
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path "$A" --no-build --filter "$F" --logger "console;verbosity=normal" > "$O.$m.test" 2>&1
  red=$(grep -E "^\s+(失敗|Failed) " "$O.$m.test" | sed -E 's/^\s+(失敗|Failed) PriceOfBread\.Tests\.//; s/ \[.*//' | tr '\n' ',' )
  tot=$(grep -E "合計:|Total tests" "$O.$m.test" | tail -1 | tr -s ' ')
  echo "$m	red=[$red]	$tot" >> "$O"
done
git -C "$T" checkout -q -- PriceOfBread.SimCore
echo end >> "$O"
