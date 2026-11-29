#!/usr/bin/env bash
# (1448) c156sp：突然変異 1 本を使い捨ての木（D:/PoB_work/wt_c156sp_mut）に入れ、絞った試験を回して戻す。  mut.sh <m1|m2|m3|m0>
#   m1＝年齢の組の境を 1 つずらす（Child10To15 の下限 10→11）／m2＝需要の門の GoodGates へ、産地の発見で計算した gateOf を渡す（known が別）
#   m3＝下界の距離の表を前の行（t−1）で読む／m0＝変異なし（対照）。結果は D:/PoB_work/c156sp_work/mut_<名>.txt
M=$1; T=/d/PoB_work/wt_c156sp_mut; W=/d/PoB_work/c156sp_work; A=D:/PoB_work/c156sp_work/art_mut
export AVALONIA_TELEMETRY_OPTOUT=1 PYTHONUTF8=1
cd $T || exit 2
rep() { python - "$1" "$2" "$3" <<'PY'
import sys
p,a,b=sys.argv[1],sys.argv[2].encode('utf-8'),sys.argv[3].encode('utf-8')
s=open(p,'rb').read(); n=s.count(a)
if n!=1: print('当たりが',n,'件＝入れない'); sys.exit(3)
open(p,'wb').write(s.replace(a,b))
PY
}
case $M in
  m1) F=PriceOfBread.SimCore/AgeLayout.cs; rep $F 'AgeSpan.Child10To15 => (10, 15),' 'AgeSpan.Child10To15 => (11, 15),' || exit 3
      FILTER="FullyQualifiedName~AgeLayoutTests" ;;
  m2) F=PriceOfBread.SimCore/EconomyStep.cs; rep $F 'Discovery.GoodGates(region, demandGate, ng, world?.WorldDiscovered ?? region.Discovered);' 'Discovery.GoodGates(region, demandGate, ng, world?.WorldDiscovered ?? region.Discovered, gateOf);' || exit 3
      FILTER="FullyQualifiedName~Discovery|FullyQualifiedName~DemandGate|FullyQualifiedName~GoodGate" ;;
  m3) F=PriceOfBread.SimCore/BilateralMarket.cs; rep $F 'double kmL = lbTabL[lbRow + sNat];' 'double kmL = lbTabL[(t > 0 ? lbRow - nnLb : lbRow) + sNat];' || exit 3
      FILTER="FullyQualifiedName~Clearing" ;;
  m0) F=""; FILTER="FullyQualifiedName~AgeLayoutTests|FullyQualifiedName~Discovery|FullyQualifiedName~DemandGate|FullyQualifiedName~GoodGate|FullyQualifiedName~Clearing" ;;
esac
git diff --stat | tail -1 > $W/mut_$M.txt
dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --logger "trx;LogFileName=mut_$M.trx" --results-directory D:/PoB_work/c156sp_work/trx --filter "($FILTER)&Category!=FullLength" > $W/mut_$M.log 2>&1
echo "rc=$?" >> $W/mut_$M.txt
grep -a "失敗:\|error CS" $W/mut_$M.log | head -3 >> $W/mut_$M.txt
grep -a "\[FAIL\]" $W/mut_$M.log | cut -c1-200 | head -12 >> $W/mut_$M.txt
[ -n "$F" ] && git checkout -- $F
git status --short | head -3 >> $W/mut_$M.txt
cat $W/mut_$M.txt
