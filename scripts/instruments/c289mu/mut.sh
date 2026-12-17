#!/usr/bin/env bash
# (2008) c289mu 突然変異：使い捨ての木 <木> で M1〜M3 を 1 つずつ入れて単体の門（OpportunityUnempOnceTests の 4 本）を回し、
# 結果を <出力フォルダ>/mut_<名>.txt に書く（使い捨ての木の Territory.cs は回すごとに git checkout で戻す）
# 使い方: bash mut.sh <木> <出力フォルダ> <成果物のフォルダ>
set -u
T="$1"; O="$2"; A="$3"; F="$T/PriceOfBread.SimCore/Territory.cs"
REPL="$(cd "$(dirname "$0")" && pwd)/mut_repl.py"
run() {  # $1 名・$2 説明
  python -I -X utf8 "$REPL" "$F" "$1" || { echo "$1 置き換え失敗" > "$O/mut_$1.txt"; return; }
  ( cd "$T" && timeout 900 dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --filter "FullyQualifiedName~OpportunityUnempOnceTests" --logger "trx;LogFileName=mut_$1.trx" --results-directory "$O" > "$O/mut_$1.log" 2>&1 )
  python -I -X utf8 - "$O/mut_$1.trx" "$1" "$2" > "$O/mut_$1.txt" <<'PY'
import sys, re
t = open(sys.argv[1], encoding='utf-8').read()
print(f'突然変異 {sys.argv[2]}：{sys.argv[3]}')
for name, outcome in re.findall(r'testName="[^"]*?\.([^".]+)"[^>]*?outcome="(\w+)"', t):
    print(f'{name}\t{"赤" if outcome == "Failed" else "緑" if outcome == "Passed" else outcome}')
PY
  git -C "$T" checkout -q -- PriceOfBread.SimCore/Territory.cs
}
run M0 "何も入れない（新の形そのもの＝対照）"
run M1 "(1−失業÷人口) を戻す（旧の形）"
run M2 "押しの項 max(床,1−D−κC) を外す"
run M3 "稼ぎの項 wagePull を外す"
touch "$O/mut.done"
