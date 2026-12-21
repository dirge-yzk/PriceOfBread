#!/bin/bash
# (2156) c328sd 突然変異（(2133) c322sd の台本の写し・作業の道を c328sd へ・期待の側を壊す M5 を足した）：使い捨ての木の 1 か所を壊して MadeOutputClearingTests と SubsistenceFirstTests を回し、元へ戻す。
# 使い方：bash scripts/instruments/c328sd/mut.sh <使い捨ての木> <出力 tsv>   （隔離ビルド D:/PoB_work/c328sd_mutart・ログは D:/PoB_work/c328sd_work/mut_<名>.log）
set -u
T="$1"; OUT="$2"
cd "$T" || exit 1
ES=PriceOfBread.SimCore/EconomyStep.cs
UB=PriceOfBread.SimCore/UnionBargaining.cs
MT=PriceOfBread.Tests/MadeOutputClearingTests.cs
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
  dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c328sd_mutart --filter "FullyQualifiedName~MadeOutputClearingTests|FullyQualifiedName~SubsistenceFirstTests" > "D:/PoB_work/c328sd_work/mut_$name.log" 2>&1
  local rc=$?
  local failed
  failed=$(grep -E "^\s+(失敗|Failed) " "D:/PoB_work/c328sd_work/mut_$name.log" | sed -e 's/^ *//' -e 's/ \[.*//' -e 's/PriceOfBread.Tests.//' | tr '\n' ';' | cut -c1-400)
  if [ $rc -ne 0 ]; then printf '%s\t%s\tRED\t%s\n' "$name" "$file" "$failed" >> "$OUT"; else printf '%s\t%s\tGREEN\t\n' "$name" "$file" >> "$OUT"; fi
  git checkout -- "$file"
}
run_one M0_none "$ES" '!(sum > 0) ? 0.0 : made / sum' '!(sum > 0) ? 0.0 : made / sum'
run_one M1a_zero_side_1 "$ES" '!(sum > 0) ? 0.0 : made / sum' '!(sum > 0) ? 1.0 : made / sum'
run_one M1b_call_heads_branch "$ES" 'double share = SalesShare(scratch.ActOut[pi], scratch.ActSum[gi]);' 'double share = scratch.ActSum[gi] > 0 ? scratch.ActOut[pi] / scratch.ActSum[gi] : 1.0 / producerCount[gi];'
run_one M2_merchant_widen_undone "$ES" 'makers == 0 || !(sum > 0);' 'makers == 0;'
run_one M3a_share_eps "$ES" '!(sum > 0) ? 0.0 : made / sum' '!(sum > 1e-9) ? 0.0 : made / sum'
run_one M3b_surplus_call_eps "$ES" 'revenue[gi] * SalesShare(f, scratch.ActSum[gi])' 'revenue[gi] * (scratch.ActSum[gi] > Eps ? f / scratch.ActSum[gi] : 0.0)'
run_one M4_union_heads_branch "$UB" 'EconomyStep.SalesShare(madeOut[pi], madeSum[gi])' '(madeSum[gi] > Eps ? madeOut[pi] / madeSum[gi] : 1.0 / producerCount[gi])'
run_one M5_expect_heads "$MT" 'double x = Rev * EconomyStep.SalesShare(act[i], sum); m += x;' 'double x = Rev * (sum > 0 ? act[i] / sum : 1.0 / cnt); m += x;'   # 期待の側を壊す：試験 F の分けの写しを旧の頭数の道へ（エンジンは変えない）
git status --short | head -5
echo done > "${OUT}.done"
