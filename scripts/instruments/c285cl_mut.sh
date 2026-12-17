#!/usr/bin/env bash
# (1986) c285cl 突然変異 M1〜M4（SelfPlay.cs を 1 か所ずつ壊して C1 が赤になるかを見る・毎回元へ戻す）
cd "$(dirname "$0")/../.." || exit 1
F=PriceOfBread.SimCore/SelfPlay.cs
run() {  # $1=名 $2=旧 $3=新 $4=期待の試験
  python -I -X utf8 scripts/instruments/tools/replace1.py $F "$2" "$3" > /dev/null || { echo "$1 置き換え失敗"; return; }
  r=$(dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c285cl_art --filter "FullyQualifiedName~NonSeatCostLedgerTests" 2>&1 | grep -E "^\s*失敗 |成功!|失敗!" | cut -c1-120 | tr '\n' '|')
  echo "$1: $r"
  git checkout -q -- $F
}
run M1 "NonSeatPoolAdd(ref pools[q.LaborPopIndex], w, rg, q); nAdd++;" "NonSeatPoolAdd(ref pools[q.LaborPopIndex], w, rg, q);"
run M2 "NonSeatPoolAdd(ref p, w, rg, q); nAdd++;" "NonSeatPoolAdd(ref p, w, rg, q);"
run M3 "cost[CostLedger.NonSeatPoolAdds] += nAdd; cost[CostLedger.NonSeatPoolScans] += rg.Producers.Count;
        return p;" "cost[CostLedger.NonSeatPoolAdds] += nAdd;
        return p;"
run M4 "cost[CostLedger.NonSeatPoolScans] += rg.Producers.Count;   // (1986) c285cl 計算量の台帳（診断）
    }" "   // (1986) c285cl 計算量の台帳（診断）
    }"
