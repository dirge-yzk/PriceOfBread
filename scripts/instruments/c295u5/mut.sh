#!/usr/bin/env bash
# (2033) c295u5 突然変異：使い捨ての木 <木> で M2・M4・M5・M6・MU を 1 つずつ入れて OpportunityUnempOnceTests を回し <出力>/mut_<名>.txt へ書く
# 使い方: bash mut.sh <木> <出力フォルダ> <成果物のフォルダ>
set -u
T="$1"; O="$2"; A="$3"
REPL="$(cd "$(dirname "$0")" && pwd)/mut_repl.py"
run() {
  python -I -X utf8 "$REPL" "$T" "$1" || { echo "$1 置き換え失敗" > "$O/mut_$1.txt"; return; }
  ( cd "$T" && timeout 900 dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --filter "FullyQualifiedName~OpportunityUnempOnceTests" --logger "trx;LogFileName=mut_$1.trx" --results-directory "$O" > "$O/mut_$1.log" 2>&1 )
  python -I -X utf8 - "$O/mut_$1.trx" "$1" "$2" > "$O/mut_$1.txt" <<'PY'
import sys, re
t = open(sys.argv[1], encoding='utf-8').read()
print(f'突然変異 {sys.argv[2]}：{sys.argv[3]}')
for name, outcome in re.findall(r'testName="[^"]*?\.([^".]+)"[^>]*?outcome="(\w+)"', t):
    print(f'{name}\t{"赤" if outcome == "Failed" else "緑" if outcome == "Passed" else outcome}')
for m in re.findall(r'<Message>(.*?)</Message>', t, flags=re.S)[:3]:
    print('  ' + m.strip().replace('\n', ' ')[:300])
PY
  git -C "$T" checkout -q -- PriceOfBread.SimCore/Territory.cs PriceOfBread.SimCore/Model.cs PriceOfBread.SimCore/EconomyStep.cs
}
run M0 "何も入れない（新の形＝対照）"
run M2 "押しの項（不満度の項）を外す"
run M4 "稼ぎ→充足の道を切る（NeedFill を 1 に固定）"
run M5 "失業のある層だけ NeedFill を 1 に固定（失業者の稼ぎ→充足の道だけを切る）"
run M6 "失業の無い層だけ NeedFill を 1 に固定（失業者以外の物価と品不足の道だけを切る）"
run MU "売れ残った労働を清算の値段で労働の層の稼ぎへ足す（払いは投資家）"
touch "$O/mut.done"
