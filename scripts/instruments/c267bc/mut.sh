#!/bin/bash
# 突然変異 M1〜M7：旧の道を戻して名指しの試験が赤になるかを見る（コミット済みの木に対し・各回 git checkout で戻す）
cd D:/PoB_work/wt_c267bc
OUT=D:/PoB_work/c267bc_work/mut_result.txt; : > $OUT
D=PriceOfBread.SimCore/Diplomacy.cs; F=PriceOfBread.SimCore/Formations.cs
run() { # name file old new filter
  python -I -X utf8 D:/PoB_work/c267bc_work/mrep.py "$2" "$3" "$4" || { echo "$1 REPFAIL" >> $OUT; return; }
  dotnet build PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c267bc_art -v q > D:/PoB_work/c267bc_work/mb.log 2>&1
  r=$(dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c267bc_art --no-build --filter "$5" 2>&1 | grep -E "成功!|失敗!" | head -1)
  echo "$1 $r" >> $OUT
  git checkout -- "$2"
}
run M1 $D "bool noContactBlank = (aCollapse || bCollapse) && war.PushA + war.PushB <= 1e-12;" "bool noContactBlank = false;" "FullyQualifiedName~NoContactWarExitTests|FullyQualifiedName~CollapseEndsWarTests"
run M2 $D "|| noContactBlank || (aCollapse || bCollapse)))" "|| noContactBlank))" "FullyQualifiedName~CollapseReachTests|FullyQualifiedName~NoContactWarExitTests"
run M3 $D "if (collapseLoser is not null && !noContactBlank" "if (false && collapseLoser is not null && !noContactBlank" "FullyQualifiedName~CollapseLoserFullWearyTests"
run M4 $F "if (!(win > 0.5 && worth == 1)) b = UnificationBlock.Hopeless;" "if (false) b = UnificationBlock.Hopeless;" "FullyQualifiedName~UnificationWarOutlookTests"
run M5 $D "(!_tensionWhy.TryGetValue(Key(a, b), out var gw)" "(true || !_tensionWhy.TryGetValue(Key(a, b), out var gw)" "FullyQualifiedName~WarGateSkipsThreatTests"
run M6 $D "!(ceded = CedeTerritoryOnce(cg, c, dw, winner, loser.Name, ref budget, cessReach, takePrize: true))" "!(ceded = false)" "FullyQualifiedName~UnificationPeaceAnnexTests"
run M7 $D "!AtWar(greatPower, refuser) && !HasAlliance(greatPower, refuser)" "!AtWar(greatPower, refuser)" "FullyQualifiedName~MediationSparesAllyTests"
echo ALLDONE >> $OUT
