#!/bin/bash
# (2109) c316mo 突然変異：作業木の 1 行を壊して MadeOutputClearingTests を回し、元へ戻す。結果は measurements/m2109_mut_mo.tsv。
# 使い方：bash scripts/instruments/c316mo/mut.sh <出力 tsv>   （作業木の根で・隔離ビルド D:/PoB_work/c316mo_art）
set -u
OUT="$1"
ES=PriceOfBread.SimCore/EconomyStep.cs
IS=PriceOfBread.SimCore/Instruments/InstrumentsSalesplit.cs
printf 'mutation\tfile\tresult\tfailed_tests\n' > "$OUT"
run_one() {
  local name="$1" file="$2" old="$3" new="$4"
  python -I -X utf8 -c "
import sys
p,o,n=sys.argv[1:4]
b=open(p,'rb').read().decode('utf-8')
assert b.count(o)==1,'pattern count '+str(b.count(o))
open(p,'wb').write(b.replace(o,n).encode('utf-8'))
" "$file" "$old" "$new" || { printf '%s\t%s\tAPPLY_FAIL\t\n' "$name" "$file" >> "$OUT"; return; }
  dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c316mo_art --filter "FullyQualifiedName~MadeOutputClearingTests" > "D:/PoB_work/c316mo_work/mut_$name.log" 2>&1
  local rc=$?
  local failed
  failed=$(grep -E "^\s+(失敗|Failed) " "D:/PoB_work/c316mo_work/mut_$name.log" | sed -e 's/^ *//' | tr '\n' ';' | cut -c1-300)
  if [ $rc -ne 0 ]; then printf '%s\t%s\tRED\t%s\n' "$name" "$file" "$failed" >> "$OUT"; else printf '%s\t%s\tGREEN\t\n' "$name" "$file" >> "$OUT"; fi
  git checkout -- "$file"
}
run_one M1_FillP_x0.5 "$ES" 'scratch.FillP[pi] : 1.0, mfill' '0.5 * scratch.FillP[pi] : 1.0, mfill'
run_one M2_LastRation_for_FillP "$ES" 'scratch.FillP[pi] : 1.0, mfill' 'region.Markets[s.Inputs[0].GoodId].LastRation.Value : 1.0, mfill'
run_one M3_headsPath_flag_inverted "$IS" '(a <= 1e-9 ? "1" : "0")' '(a <= 1e-9 ? "0" : "1")'
git status --short | head -5
echo done > "${OUT}.done"
