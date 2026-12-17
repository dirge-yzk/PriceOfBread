#!/usr/bin/env bash
# (2001) c288sk 突然変異の束：使い捨ての木 <木> に M1〜M5 を 1 つずつ当て、試験を建てて LiquorFoldTests（と M4・M5 は GoodDurabilityTests）を回し、
# 試験ごとの合否を <出力>/mut_table.tsv に書く。木は各回の後に git checkout で戻す。終わりの印 <出力>/mut.done。
# 使い方：bash mut_sk.sh <木> <出力> <台本の置き場>
set -u
T=$1; O=$2; S=$3
mkdir -p "$O"
printf 'mut\ttest\toutcome\n' > "$O/mut_table.tsv"
for M in ${MUTS:-M0 M1 M2 M3 M4 M5 M6}; do   # 追記 2：MUTS で回す突然変異を選べる
  ( cd "$T" && git checkout -q -- PriceOfBread.SimCore )
  if [ "$M" != M0 ]; then python -I -X utf8 "$S/mut_sk.py" "$T" "$M" > "$O/$M.apply.txt" 2>&1 || { printf '%s\tAPPLY\tFAIL\n' "$M" >> "$O/mut_table.tsv"; continue; }; fi
  ( cd "$T" && dotnet build PriceOfBread.Tests -c Release --artifacts-path "$O/art" > "$O/$M.build.log" 2>&1 ) || { printf '%s\tBUILD\tFAIL\n' "$M" >> "$O/mut_table.tsv"; continue; }
  ( cd "$T" && dotnet test PriceOfBread.Tests -c Release --no-build --artifacts-path "$O/art" --filter "FullyQualifiedName~LiquorFoldTests|FullyQualifiedName~GoodDurabilityTests|FullyQualifiedName~BreakDetectionTests.埋め込み" --logger "trx;LogFileName=$O/$M.trx" > "$O/$M.test.log" 2>&1 )
  python -I -X utf8 - "$O/$M.trx" "$M" >> "$O/mut_table.tsv" <<'PY'
import re, sys
b = open(sys.argv[1], encoding='utf-8').read()
for m in re.finditer(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="([^"]+)"', b):
    print(f'{sys.argv[2]}\t{m.group(1)}\t{m.group(2)}')
PY
done
( cd "$T" && git checkout -q -- PriceOfBread.SimCore )
echo done > "$O/mut.done"
