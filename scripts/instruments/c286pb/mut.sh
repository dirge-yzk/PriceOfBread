#!/usr/bin/env bash
# (1990) c286pb 突然変異の台本：使い捨ての木 <木> の EconomyStep.cs を 1 つずつ書き換えて組み、AbsenteeReignitionTests を回して赤と緑を表にする。
# 呼び方：bash mut.sh <使い捨ての木> <組みの出力> <表の出力>
# 木は書き換えの前に毎回 git checkout で戻す（元の形は線のコミット）。置き換えは scripts/instruments/tools/replace1.py（1 箇所）。
T="${1:?木}"; ART="${2:?組みの出力}"; OUT="${3:?表の出力}"
F=PriceOfBread.SimCore/EconomyStep.cs
R="python -I -X utf8 $T/scripts/instruments/tools/replace1.py"
: > "$OUT"
run() {
  name="$1"; shift
  ( cd "$T" && git checkout -q -- "$F" )
  while [ $# -ge 2 ]; do $R "$T/$F" "$1" "$2" > /dev/null || { echo "$name	置き換えに失敗" >> "$OUT"; return; }; shift 2; done
  ( cd "$T" && dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path "$ART" --filter "FullyQualifiedName~AbsenteeReignitionTests" --logger "console;verbosity=normal" ) > "$ART.$name.log" 2>&1
  pass=$(grep -oE "成功 PriceOfBread.Tests.AbsenteeReignitionTests.[^ ]+" "$ART.$name.log" | sed 's/.*Tests\.//' | sort | tr '\n' ' ')
  fail=$(grep -oE "失敗 PriceOfBread.Tests.AbsenteeReignitionTests.[^ ]+" "$ART.$name.log" | sed 's/.*Tests\.//' | sort | tr '\n' ' ')
  echo "$name	赤：${fail:-なし}	緑：${pass:-なし}" >> "$OUT"
}
run m0_元の形
run m1_正味から引かない \
  "double rentOwn = absBill is not null && Colonial.AbsenteeRgo(region, s) ? rent - absBill[pi] : rent;" "double rentOwn = rent;"
run m2_充足を常に1 \
  "double absFill = absOrder > 0 ? Math.Min(1.0, absHeld / absOrder) : 0;" "double absFill = absOrder > 0 ? 1.0 : 0;"
run m3_Bプライムを外す \
  "if (absOwner is not null && Colonial.AbsenteeRgo(region, region.Producers[pi])) absOrder += trickleFill[pi];" "if (absOwner is null && absOwner is not null) absOrder += trickleFill[pi];"
run m4_不在地主でない作り手も首都で払う \
  "Pop? absOwner = world is not null && region.Tier == RegionTier.Colonial ? Colonial.AbsenteeOwner(world, region) : null;" "Pop? absOwner = world is not null ? Colonial.AbsenteeOwner(world, region) : null;" \
  "if (absOwner is not null && Colonial.AbsenteeRgo(region, region.Producers[pi])) absOrder += trickleFill[pi];" "if (absOwner is not null) absOrder += trickleFill[pi];" \
  "(absBill is not null && Colonial.AbsenteeRgo(region, s) ? absFill : trickleOwner[oi])" "(absBill is not null ? absFill : trickleOwner[oi])"
run m5_請求を在地の支払いに載せる前の形 \
  "if (absBill is not null && Colonial.AbsenteeRgo(region, s)) absBill[pi] = trickleBill;" "if (absBill is not null && Colonial.AbsenteeRgo(region, s)) { absBill[pi] = trickleBill; region.Pops[s.OwnerPopIndex].PaidPerMonth += new MoneyPerMonth(trickleBill); }" \
  "PayOwnerRent(world, region, s, rentOwn, coef);" "PayOwnerRent(world, region, s, rent, coef);"
( cd "$T" && git checkout -q -- "$F" )
