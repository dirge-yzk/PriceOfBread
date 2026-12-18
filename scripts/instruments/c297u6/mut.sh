#!/usr/bin/env bash
# (2040) c297u6 突然変異：使い捨ての木 <木> で M0・MB・MS・D0・D1 を 1 つずつ入れて OpportunityUnempOnceTests を回し <出力>/mut_<名>.txt へ書く
# 使い方: bash mut.sh <木> <出力フォルダ> <成果物のフォルダ>
set -u
T="$1"; O="$2"; A="$3"
REPL="$(cd "$(dirname "$0")" && pwd)/mut_repl.py"
run() {
  python -I -X utf8 "$REPL" "$T" "$1" || { echo "$1 置き換え失敗" > "$O/mut_$1.txt"; return; }
  ( cd "$T" && U6_OUT="$O/bits_$1.txt" timeout 900 dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --filter "FullyQualifiedName~OpportunityUnempOnceTests" --logger "trx;LogFileName=mut_$1.trx" --results-directory "$O" > "$O/mut_$1.log" 2>&1 )
  python -I -X utf8 - "$O/mut_$1.trx" "$1" "$2" > "$O/mut_$1.txt" <<'PY'
import sys, re
t = open(sys.argv[1], encoding='utf-8').read()
print(f'突然変異 {sys.argv[2]}：{sys.argv[3]}')
for name, outcome in re.findall(r'testName="[^"]*?\.([^".]+)"[^>]*?outcome="(\w+)"', t):
    print(f'{name}\t{"赤" if outcome == "Failed" else "緑" if outcome == "Passed" else outcome}')
for m in re.findall(r'<Message>(.*?)</Message>', t, flags=re.S)[:3]:
    print('  ' + m.strip().replace('\n', ' ')[:300])
PY
  git -C "$T" checkout -q -- PriceOfBread.SimCore/Model.cs PriceOfBread.SimCore/EconomyStep.cs PriceOfBread.Tests/OpportunityUnempOnceTests.cs
}
run M0 "何も入れない（対照）"
run MB "月初の RemainingBudget を貯蓄から取らず 0 にする（貯蓄→買いの入口を切る）"
run MS "精算で稼ぎを貯蓄へ足さない（稼ぎ→貯蓄の道を切る）"
run MS2 "精算で貯蓄を一切動かさない（貨幣保存を壊さない形）"
run D0 "充足のビット列を書くだけ（対照）"
run D1 "U5 の b の LastEarnedPerMonth の書き込みを消す（死んだ書き込みか）"
touch "$O/mut.done"
