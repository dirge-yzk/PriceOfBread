#!/usr/bin/env bash
cd "$(dirname "$0")/../.." || exit 1
F=PriceOfBread.SimCore/SelfPlay.cs
python -I -X utf8 scripts/instruments/tools/replace1.py $F "cost[CostLedger.NonSeatPoolScans] += rg.Producers.Count;   // (1986) c285cl 計算量の台帳（診断）
        return p;" "   // (1986) c285cl 計算量の台帳（診断）
        return p;" > /dev/null || { echo "M3 置き換え失敗"; exit 0; }
r=$(dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c285cl_art --filter "FullyQualifiedName~NonSeatCostLedgerTests" 2>&1 | grep -E "^\s*失敗 |成功!|失敗!" | cut -c1-120 | tr '\n' '|')
echo "M3: $r"
git checkout -q -- $F
